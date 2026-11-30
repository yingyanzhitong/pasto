using System.Windows;
using System.Windows.Interop;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed partial class CardEditorWindow : Window
{
    private bool _exiting;

    internal CardEditorWindow(ClipboardRepository repository, ClipboardEntry? entry, Style buttonStyle,
        Func<bool> showDuringCapture, Func<long?>? destinationGroup = null, Action<string>? openLink = null)
    {
        InitializeComponent();
        if (entry is null)
        {
            Title = "新建文本";
            Width = 500;
            Height = 360;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
        EditorView = new CardEditorView(this, repository, entry, buttonStyle, showDuringCapture, destinationGroup, openLink);
        Content = EditorView;
        EditorView.Finished += saved =>
        {
            if (saved) Saved?.Invoke();
            Close();
        };
        Closing += (_, args) => args.Cancel = EditorView.IsSaving && !_exiting;
        Closed += (_, _) => EditorView.Stop();
    }

    internal event Action? Saved;
    internal CardEditorView EditorView { get; }

    internal bool ApplyCaptureVisibility(bool show) =>
        NativeMethods.SetWindowDisplayAffinity(new WindowInteropHelper(this).EnsureHandle(), show ? 0u : 0x11u);

    internal void CloseForExit()
    {
        _exiting = true;
        Close();
    }
}
