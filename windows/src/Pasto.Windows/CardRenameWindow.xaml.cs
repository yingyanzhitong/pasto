using System.Windows;

namespace Pasto.Windows;

internal sealed partial class CardRenameWindow : Window
{
    internal CardRenameWindow(string title, Style buttonStyle)
    {
        InitializeComponent();
        TitleInput.Text = title;
        CancelRename.Style = ConfirmRename.Style = buttonStyle;
        ConfirmRename.Click += (_, _) => DialogResult = true;
        Loaded += (_, _) =>
        {
            TitleInput.Focus();
            TitleInput.SelectAll();
        };
    }

    internal string Input => TitleInput.Text;
}
