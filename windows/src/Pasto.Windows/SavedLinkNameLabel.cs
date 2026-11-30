using System.Windows;
using System.Windows.Controls;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class SavedLinkNameLabel : TextBlock
{
    private SavedLinkPreview.Key? _loaded;
    private CancellationTokenSource? _pending;

    public static readonly DependencyProperty EntryProperty = DependencyProperty.Register(
        nameof(Entry), typeof(ClipboardEntry), typeof(SavedLinkNameLabel),
        new PropertyMetadata(null, (sender, _) => ((SavedLinkNameLabel)sender).Refresh()));

    public ClipboardEntry? Entry
    {
        get => (ClipboardEntry?)GetValue(EntryProperty);
        set => SetValue(EntryProperty, value);
    }

    static SavedLinkNameLabel() => TextProperty.OverrideMetadata(typeof(SavedLinkNameLabel),
        new FrameworkPropertyMetadata("", (sender, args) => ((SavedLinkNameLabel)sender).Visibility =
            args.NewValue is string { Length: > 0 } ? Visibility.Visible : Visibility.Collapsed));

    public SavedLinkNameLabel()
    {
        Visibility = Visibility.Collapsed;
        Loaded += (_, _) => Refresh();
        Unloaded += (_, _) => Reset();
    }

    private void Reset()
    {
        CancelRead();
        _loaded = null;
        Text = "";
    }

    private void CancelRead()
    {
        _pending?.Cancel();
        _pending?.Dispose();
        _pending = null;
    }

    private async void Refresh()
    {
        if (!IsLoaded) return;
        var key = SavedLinkPreview.KeyFor(Entry);
        if (_loaded == key) return;
        CancelRead();
        _loaded = key;
        if (key is not { } link)
        {
            Text = "";
            return;
        }
        if (SavedLinkPreview.FindLinks(link.Path) is { } cached)
        {
            SetName(cached, link.Address);
            return;
        }
        Text = "";
        var cancellation = _pending = new CancellationTokenSource();
        try
        {
            var metadata = await SavedLinkPreview.ReadLinksAsync(link.Path, cancellation.Token);
            if (ReferenceEquals(_pending, cancellation)) SetName(metadata, link.Address);
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (ReferenceEquals(_pending, cancellation))
            {
                _pending = null;
                cancellation.Dispose();
            }
        }
    }

    private void SetName(IReadOnlyList<LinkClipboardMetadata.StoredLink>? metadata, string address) =>
        Text = metadata?.FirstOrDefault(candidate => candidate.Address.AbsoluteUri == address && candidate.Name is not null)?.Name ?? "";
}
