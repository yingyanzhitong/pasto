using System.Windows;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class ClipboardDragData : IDataObject
{
    private readonly DataObject _metadata;
    private readonly Lazy<Task<(DataObject? Data, string? Error)>> _prepared;
    private readonly string[] _formats;
    private readonly string[] _convertedFormats;

    internal ClipboardDragData(string marker, IReadOnlyList<ClipboardEntry> entries, bool plainText, Func<Task<DataObject>> prepare)
    {
        _metadata = new DataObject(marker, "1", autoConvert: false);
        _prepared = new(() => ObservePreparationAsync(prepare));
        var available = OfferedFormats(entries, plainText);
        var formats = new List<string>();
        if (available.HasFlag(ClipboardFormats.UnicodeText)) formats.Add(DataFormats.UnicodeText);
        if (available.HasFlag(ClipboardFormats.Rtf)) formats.Add(DataFormats.Rtf);
        if (available.HasFlag(ClipboardFormats.Html)) formats.Add(DataFormats.Html);
        if (available.HasFlag(ClipboardFormats.Image)) formats.Add(DataFormats.Bitmap);
        if (available.HasFlag(ClipboardFormats.Files)) formats.Add(DataFormats.FileDrop);
        _formats = formats.ToArray();
        if (available.HasFlag(ClipboardFormats.UnicodeText))
        {
            formats.Add(DataFormats.Text);
            formats.Add(DataFormats.StringFormat);
        }
        _convertedFormats = formats.ToArray();
    }

    internal string? RequestedDataError { get; private set; }

    internal void BeginPreparation() => _ = _prepared.Value;

    private Task<(DataObject? Data, string? Error)>? Ready => _prepared.IsValueCreated && _prepared.Value.IsCompletedSuccessfully
        ? _prepared.Value : null;

    private static ClipboardFormats OfferedFormats(IReadOnlyList<ClipboardEntry> entries, bool plainText)
    {
        if (entries.Count == 1)
        {
            var entry = entries[0];
            return plainText && entry.Kind is (ClipboardKind.Text or ClipboardKind.Link or ClipboardKind.Color)
                ? entry.StoredFormats & ClipboardFormats.UnicodeText : entry.StoredFormats;
        }
        var formats = ClipboardFormats.None;
        var hasText = entries.Any(entry => entry.Kind is ClipboardKind.Text or ClipboardKind.Link or ClipboardKind.Color);
        foreach (var entry in entries) formats |= entry.StoredFormats;
        if (hasText)
        {
            if (plainText) return formats & ClipboardFormats.UnicodeText;
            return (formats & (ClipboardFormats.UnicodeText | ClipboardFormats.Rtf)) != 0
                ? ClipboardFormats.UnicodeText | ClipboardFormats.Rtf : ClipboardFormats.None;
        }
        var imageCount = entries.Count(entry => entry.StoredFormats.HasFlag(ClipboardFormats.Image) &&
            !entry.StoredFormats.HasFlag(ClipboardFormats.Files));
        if (imageCount == 0) return formats & ClipboardFormats.Files;
        return imageCount == 1 && !formats.HasFlag(ClipboardFormats.Files) ? ClipboardFormats.Image : ClipboardFormats.None;
    }

    private static async Task<(DataObject? Data, string? Error)> ObservePreparationAsync(Func<Task<DataObject>> prepare)
    {
        try { return (await prepare().ConfigureAwait(false), null); }
        catch (OperationCanceledException) { return (null, null); }
        catch (Exception error) { return (null, error.Message); }
    }

    public object? GetData(string format, bool autoConvert)
    {
        if (_metadata.GetDataPresent(format, autoConvert)) return _metadata.GetData(format, autoConvert);
        if (!(autoConvert ? _convertedFormats : _formats).Contains(format, StringComparer.Ordinal) &&
            !GetDataPresent(format, autoConvert)) return null;
        // OLE requests bytes synchronously. Format discovery and internal drops never wait for them.
        var result = _prepared.Value.GetAwaiter().GetResult();
        RequestedDataError = result.Error;
        return result.Data?.GetData(format, autoConvert);
    }

    public bool GetDataPresent(string format, bool autoConvert) => _metadata.GetDataPresent(format, autoConvert) ||
        (Ready is { } ready ? ready.Result.Data?.GetDataPresent(format, autoConvert) == true :
            (autoConvert ? _convertedFormats : _formats).Contains(format, StringComparer.Ordinal));

    public string[] GetFormats(bool autoConvert)
    {
        var formats = Ready is { } ready ? ready.Result.Data?.GetFormats(autoConvert) ?? [] :
            autoConvert ? _convertedFormats : _formats;
        return _metadata.GetFormats(autoConvert).Concat(formats).Distinct(StringComparer.Ordinal).ToArray();
    }

    public object? GetData(string format) => GetData(format, autoConvert: true);
    public object? GetData(Type format) => GetData(format.FullName!);
    public bool GetDataPresent(string format) => GetDataPresent(format, autoConvert: true);
    public bool GetDataPresent(Type format) => GetDataPresent(format.FullName!);
    public string[] GetFormats() => GetFormats(autoConvert: true);
    public void SetData(string format, object? data, bool autoConvert) => _metadata.SetData(format, data, autoConvert);
    public void SetData(string format, object? data) => _metadata.SetData(format, data);
    public void SetData(Type format, object? data) => _metadata.SetData(format, data);
    public void SetData(object? data) => _metadata.SetData(data);
}
