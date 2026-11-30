using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Pasto.Windows;

internal static class PreviewSpellingLanguage
{
    internal static string? Choose(IReadOnlyList<string> installed, IReadOnlyList<string> detected, string keyboard)
    {
        foreach (var language in detected)
        {
            var exact = FindInstalled(installed, language);
            if (exact != null) return exact;
            var matches = installed.Where(tag => MatchesLanguage(tag, language)).ToArray();
            if (matches.Length != 0)
                return FindInstalled(matches, keyboard) ?? matches[0];
        }
        return FindInstalled(installed, keyboard) ?? FindInstalled(installed, "en-US") ?? installed.FirstOrDefault();
    }

    private static string? FindInstalled(IReadOnlyList<string> installed, string tag) =>
        installed.FirstOrDefault(value => value.Equals(tag, StringComparison.OrdinalIgnoreCase));

    private static bool MatchesLanguage(string tag, string language)
    {
        if (tag.StartsWith(language + "-", StringComparison.OrdinalIgnoreCase)) return true;
        try
        {
            for (var parent = CultureInfo.GetCultureInfo(tag).Parent; parent.Name.Length != 0; parent = parent.Parent)
                if (parent.Name.Equals(language, StringComparison.OrdinalIgnoreCase)) return true;
        }
        catch (CultureNotFoundException) { }
        return false;
    }

    internal static Task<string[]> DetectAsync(string text, CancellationToken token) =>
        Task.Run(() =>
        {
            const int sampleLength = 4096;
            var end = Math.Min(text.Length, sampleLength);
            if (end < text.Length && char.IsLowSurrogate(text[end])) end--;
            var sample = text[..end].Replace('\0', ' ');
            if (!sample.Any(char.IsLetter)) return [];
            try { return Detect(sample.Normalize(NormalizationForm.FormC)); }
            catch (ArgumentException) { return []; } // An unpaired surrogate can be present in clipboard text.
            catch (DllNotFoundException) { return []; }
            catch (EntryPointNotFoundException) { return []; }
        }, token);

    private static string[] Detect(string text)
    {
        const uint offlineServices = 2;
        var guid = Marshal.AllocHGlobal(Marshal.SizeOf<Guid>());
        try
        {
            Marshal.StructureToPtr(new Guid("CF7E00B1-909B-4D95-A8F4-611F7C377702"), guid, false);
            var options = new EnumOptions { Size = (nuint)Marshal.SizeOf<EnumOptions>(), Guid = guid, Flags = offlineServices };
            if (MappingGetServices(ref options, out var services, out var count) < 0 || services == 0) return [];
            try { return count == 0 ? [] : ReadLanguages(services, text); }
            finally { MappingFreeServices(services); }
        }
        finally { Marshal.FreeHGlobal(guid); }
    }

    private static string[] ReadLanguages(nint service, string text)
    {
        // ELS can retain the input pointer until the property bag is freed.
        var input = Marshal.StringToHGlobalUni(text);
        try
        {
            var bag = new PropertyBag { Size = (nuint)Marshal.SizeOf<PropertyBag>() };
            if (MappingRecognizeText(service, input, (uint)text.Length, 0, 0, ref bag) < 0) return [];
            try
            {
                if (bag.Ranges == 0 || bag.RangeCount > text.Length) return [];
                var languages = new List<(uint Length, string[] Tags)>();
                for (var i = 0; i < bag.RangeCount; i++)
                {
                    var range = Marshal.PtrToStructure<DataRange>(bag.Ranges + i * Marshal.SizeOf<DataRange>());
                    if (range.Start > range.End || range.End >= text.Length || range.Data == 0 ||
                        range.DataSize < 4 || range.DataSize > 65536 || range.DataSize % 2 != 0) continue;
                    var names = Marshal.PtrToStringUni(range.Data, (int)range.DataSize / 2)!;
                    languages.Add((range.End - range.Start + 1, names.Split('\0', StringSplitOptions.RemoveEmptyEntries)));
                }
                return languages.OrderByDescending(range => range.Length).SelectMany(range => range.Tags)
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            }
            finally { MappingFreePropertyBag(ref bag); }
        }
        finally { Marshal.FreeHGlobal(input); }
    }

    // Layouts follow the Windows SDK ElsCore.h. Flags holds the unsigned bit fields of MAPPING_ENUM_OPTIONS.
    [StructLayout(LayoutKind.Sequential)]
    private struct EnumOptions
    {
        public nuint Size;
        public nint Category, InputLanguage, OutputLanguage, InputScript, OutputScript, InputContentType, OutputContentType, Guid;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyBag
    {
        public nuint Size;
        public nint Ranges;
        public uint RangeCount;
        public nint ServiceData;
        public uint ServiceDataSize;
        public nint CallerData;
        public uint CallerDataSize;
        public nint Context;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DataRange
    {
        public uint Start, End;
        public nint Description;
        public uint DescriptionLength;
        public nint Data;
        public uint DataSize;
        public nint ContentType, ActionIds;
        public uint ActionsCount;
        public nint ActionDisplayNames;
    }

    [DllImport("elscore.dll", ExactSpelling = true)]
    private static extern int MappingGetServices(ref EnumOptions options, out nint services, out uint count);

    [DllImport("elscore.dll", ExactSpelling = true)]
    private static extern int MappingFreeServices(nint services);

    [DllImport("elscore.dll", ExactSpelling = true)]
    private static extern int MappingRecognizeText(nint service, nint text, uint length, uint index,
        nint options, ref PropertyBag bag);

    [DllImport("elscore.dll", ExactSpelling = true)]
    private static extern int MappingFreePropertyBag(ref PropertyBag bag);
}
