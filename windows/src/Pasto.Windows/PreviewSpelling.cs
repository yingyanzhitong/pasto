using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace Pasto.Windows;

internal readonly record struct PreviewSpellingRange(int Start, int Length)
{
    internal static PreviewSpellingRange? Next(IReadOnlyList<PreviewSpellingRange> ranges, int selectionEnd)
    {
        if (ranges.Count == 0) return null;
        foreach (var range in ranges)
            if (range.Start >= selectionEnd) return range;
        return ranges[0];
    }
}

internal static class PreviewSpelling
{
    internal static Task<PreviewSpellingRange[]> ReadAsync(string text, string language, CancellationToken token,
        int? selectionEnd = null, IReadOnlySet<string>? ignored = null) =>
        Task.Run(() => Read(text, language, token, selectionEnd, ignored), token);

    internal static Task<string[]> SuggestionsAsync(string word, string language, CancellationToken token) =>
        Task.Run(() => WithChecker(language, checker =>
        {
            token.ThrowIfCancellationRequested();
            return ReadStrings(checker.Suggest(word), StringComparer.Ordinal, token);
        }), token);

    internal static Task<string[]> InstalledLanguagesAsync(CancellationToken token) => Task.Run(() =>
    {
        ISpellCheckerFactory factory = (ISpellCheckerFactory)new SpellCheckerFactory();
        try { return ReadStrings(factory.GetSupportedLanguages(), StringComparer.OrdinalIgnoreCase, token); }
        finally { Marshal.ReleaseComObject(factory); }
    }, token);

    private static string[] ReadStrings(IEnumString values, StringComparer comparer, CancellationToken token)
    {
        try
        {
            var strings = new List<string>();
            var item = new string[1];
            while (!token.IsCancellationRequested)
            {
                var status = values.Next(1, item, IntPtr.Zero);
                Marshal.ThrowExceptionForHR(status);
                if (status != 0) break;
                if (!string.IsNullOrWhiteSpace(item[0])) strings.Add(item[0]);
            }
            token.ThrowIfCancellationRequested();
            return strings.Distinct(comparer).ToArray();
        }
        finally { Marshal.ReleaseComObject(values); }
    }

    internal static IEnumerable<PreviewSpellingRange> WithoutIgnored(IEnumerable<PreviewSpellingRange> ranges,
        string text, IReadOnlySet<string>? ignored) => ignored is { Count: > 0 }
        ? ranges.Where(range => !ignored.Contains(text.Substring(range.Start, range.Length))) : ranges;

    private static PreviewSpellingRange[] Read(string text, string language, CancellationToken token, int? selectionEnd,
        IReadOnlySet<string>? ignored)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        return WithChecker(language, checker =>
        {
            if (selectionEnd is not int position)
                return ReadDocument(checker, text, 0, token).ToArray();
            var start = Math.Clamp(position, 0, text.Length);
            while (start > 0 && start < text.Length && !char.IsWhiteSpace(text[start - 1]) && position - start < 128)
                start--;
            if (start < text.Length && char.IsLowSurrogate(text[start])) start--;
            var following = WithoutIgnored(ReadDocument(checker, text, Math.Max(0, start), token), text, ignored)
                .Where(range => range.Start >= position).Take(1).ToArray();
            return following.Length != 0 || start == 0
                ? following : WithoutIgnored(ReadDocument(checker, text, 0, token), text, ignored).Take(1).ToArray();
        });
    }

    private static T WithChecker<T>(string language, Func<ISpellChecker, T> read)
    {
        ISpellCheckerFactory factory = (ISpellCheckerFactory)new SpellCheckerFactory();
        try
        {
            if (!factory.IsSupported(language))
                throw new NotSupportedException("The selected Windows spell checker is unavailable.");
            var checker = factory.CreateSpellChecker(language);
            try { return read(checker); }
            finally { Marshal.ReleaseComObject(checker); }
        }
        finally { Marshal.ReleaseComObject(factory); }
    }

    private static IEnumerable<PreviewSpellingRange> ReadDocument(ISpellChecker checker, string text, int start, CancellationToken token)
    {
        const int chunkLength = 8192;
        var ranges = new List<PreviewSpellingRange>();
        while (start < text.Length)
        {
            token.ThrowIfCancellationRequested();
            var end = start + Math.Min(chunkLength, text.Length - start);
            if (end < text.Length)
            {
                for (var index = end - 1; index >= start + chunkLength / 2; index--)
                {
                    if (!char.IsWhiteSpace(text[index])) continue;
                    end = index + 1;
                    break;
                }
                if (char.IsLowSurrogate(text[end])) end--;
            }
            var chunk = text[start..end].Replace('\0', ' ');
            if (!string.IsNullOrWhiteSpace(chunk))
            {
                var results = checker.Check(chunk);
                ranges.Clear();
                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        var status = results.Next(out var issue);
                        Marshal.ThrowExceptionForHR(status);
                        if (issue is null) break;
                        try
                        {
                            var index = issue.GetStartIndex();
                            var length = issue.GetLength();
                            if (index < chunk.Length && length > 0 && length <= chunk.Length - index)
                                ranges.Add(new(start + (int)index, (int)length));
                        }
                        finally { Marshal.ReleaseComObject(issue); }
                        if (status != 0) break;
                    }
                }
                finally { Marshal.ReleaseComObject(results); }
                token.ThrowIfCancellationRequested();
                foreach (var range in ranges.Distinct().OrderBy(range => range.Start))
                    yield return range;
            }
            start = end;
        }
        token.ThrowIfCancellationRequested();
    }

    // Vtable members follow Windows SDK spellcheck.h.
    [ComImport, Guid("7AB36653-1796-484B-BDFA-E74F1DB7C1DC")]
    private class SpellCheckerFactory;

    [ComImport, Guid("8E018A9D-2415-4677-BF08-794EA61F94BB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpellCheckerFactory
    {
        IEnumString GetSupportedLanguages();
        [return: MarshalAs(UnmanagedType.Bool)]
        bool IsSupported([MarshalAs(UnmanagedType.LPWStr)] string languageTag);
        ISpellChecker CreateSpellChecker([MarshalAs(UnmanagedType.LPWStr)] string languageTag);
    }

    [ComImport, Guid("B6FD0B71-E2BC-4653-8D05-F197E412770B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpellChecker
    {
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetLanguageTag();
        IEnumSpellingError Check([MarshalAs(UnmanagedType.LPWStr)] string text);
        IEnumString Suggest([MarshalAs(UnmanagedType.LPWStr)] string word);
    }

    [ComImport, Guid("803E3BD4-2828-4410-8290-418D1D73C762"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IEnumSpellingError
    {
        [PreserveSig] int Next(out ISpellingError? value);
    }

    [ComImport, Guid("B7C82D61-FBE8-4B47-9B27-6C0D2E0DE0A3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpellingError
    {
        uint GetStartIndex();
        uint GetLength();
    }
}
