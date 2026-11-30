using System.ComponentModel;
using Pasto.Core;

namespace Pasto.Windows;

internal sealed class CardSlot(ClipboardEntry entry) : INotifyPropertyChanged
{
    private ClipboardEntry _entry = entry;
    public event PropertyChangedEventHandler? PropertyChanged;

    public ClipboardEntry Entry
    {
        get => _entry;
        set
        {
            if (_entry == value) return;
            _entry = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Entry)));
        }
    }
}
