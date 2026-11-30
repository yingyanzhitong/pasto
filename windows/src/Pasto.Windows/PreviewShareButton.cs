using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class PreviewShareButton : Button
{
    private ClipboardEntry? _entry;
    private CancellationTokenSource? _fileCheck;

    public PreviewShareButton()
    {
        var icon = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M 4,6 H 2 Q 1.2,6 1.2,7 V 14 Q 1.2,15 2,15 H 11 Q 11.8,15 11.8,14 V 7 Q 11.8,6 11,6 H 9 M 6.5,9.5 V 1 M 3.6,3.7 L 6.5,1 L 9.4,3.7"),
            Width = 13, Height = 16, StrokeThickness = 1.2, StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Stretch = Stretch.None
        };
        icon.SetBinding(System.Windows.Shapes.Path.StrokeProperty, new Binding(nameof(Foreground)) { Source = this });
        Content = icon;
        IsEnabled = false;
        Unloaded += (_, _) => SetEntry(null, null);
    }

    internal void SetEntry(ClipboardRepository? repository, ClipboardEntry? entry)
    {
        if (entry?.Id == _entry?.Id && entry?.Kind == _entry?.Kind && entry?.StoredFormats == _entry?.StoredFormats)
            return;
        _fileCheck?.Cancel();
        _fileCheck = null;
        _entry = entry;
        IsEnabled = entry is not null && entry.Kind != ClipboardKind.Files && PreviewShareContent.HasShareFormat(entry);
        if (entry is { Kind: ClipboardKind.Files } && repository is not null && PreviewShareContent.HasShareFormat(entry))
        {
            var check = new CancellationTokenSource();
            _fileCheck = check;
            _ = CheckFilesAsync(repository, entry, check);
        }
    }

    private async Task CheckFilesAsync(ClipboardRepository repository, ClipboardEntry entry, CancellationTokenSource check)
    {
        try
        {
            var enabled = await PreviewShareContent.CanShareFilesAsync(repository, entry, check.Token);
            if (ReferenceEquals(check, _fileCheck)) IsEnabled = enabled;
        }
        catch (Exception error) when (error is OperationCanceledException or IOException or UnauthorizedAccessException or
            Microsoft.Data.Sqlite.SqliteException) { }
        finally
        {
            if (ReferenceEquals(check, _fileCheck)) _fileCheck = null;
            check.Dispose();
        }
    }
}
