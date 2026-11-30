using System.IO;
using System.Media;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    private async Task OpenSelectedCardsAsync()
    {
        if (!await CompletePendingSelectionAsync() || _search.IsKeyboardFocusWithin) return;
        var ids = _selectedCards.Where(card => card.Entry.Kind is ClipboardKind.Link or ClipboardKind.Files)
            .Select(card => card.Entry.Id).ToArray();
        if (ids.Length == 0) { SystemSounds.Beep.Play(); return; }
        var scope = CurrentCardScope;
        var gesture = ++_selectionGesture;
        bool StillCurrent() => IsPanelOpen && SelectionMatchesQuery && !_search.IsKeyboardFocusWithin &&
            gesture == _selectionGesture && scope == CurrentCardScope;
        try
        {
            var targets = await _repository.ReadOpenTargetsAsync(ids);
            var paths = await Task.Run(() => targets.Where(target => target.Kind == ClipboardKind.Link ||
                (Path.IsPathFullyQualified(target.Value) && (File.Exists(target.Value) || Directory.Exists(target.Value))))
                .Select(target => target.Value).ToArray());
            if (!StillCurrent()) return;
            if (paths.Length == 0) { SystemSounds.Beep.Play(); return; }
            Dismiss();
            OpenTargetsRequested?.Invoke(paths);
        }
        catch (Exception error) { if (StillCurrent()) SetStatus("打开失败。" + error.Message); }
    }
}
