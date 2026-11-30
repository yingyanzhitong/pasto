using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Threading;

namespace Pasto.Windows;

internal sealed partial class PanelWindow
{
    private IntPtr _groupKeyHook;
    private NativeMethods.KeyboardHook? _groupKeyCallback;
    private int _handledGroupArrows;

    private bool CanCycleGroupsFromKeyboard => !_searchToolbarExpanded &&
        _cards.IsKeyboardFocusWithin;

    private int GroupDirection(Key key, ModifierKeys modifiers)
    {
        if (modifiers == ModifierKeys.Windows && key is (Key.Left or Key.Right)) modifiers = ModifierKeys.Control;
        if (Shortcuts.NextGroup?.Matches(key, modifiers) == true) return 1;
        if (Shortcuts.PreviousGroup?.Matches(key, modifiers) == true) return -1;
        return 0;
    }

    private void StartGroupKeyHook(IntPtr panelHandle)
    {
        if (_groupKeyHook != IntPtr.Zero) return;
        // A remote Mac keyboard may deliver Command as Win. Handle the two group
        // chords before the guest shell can use them to snap the panel.
        _groupKeyCallback ??= (code, message, data) => HandleGroupKey(panelHandle, code, message, data);
        const int keyboardLowLevel = 13;
        _groupKeyHook = NativeMethods.SetWindowsHookEx(keyboardLowLevel, _groupKeyCallback, NativeMethods.GetModuleHandle(null), 0);
    }

    private IntPtr HandleGroupKey(IntPtr panelHandle, int code, UIntPtr message, IntPtr data)
    {
        if (code == 0)
        {
            var virtualKey = Marshal.ReadInt32(data);
            var arrow = virtualKey switch { 0x25 => 1, 0x27 => 2, _ => 0 };
            if (arrow != 0)
            {
                var released = message.ToUInt32() is 0x101 or 0x105;
                if (released && (_handledGroupArrows & arrow) != 0)
                {
                    _handledGroupArrows &= ~arrow;
                    return new IntPtr(1);
                }
                if (!released && NativeMethods.GetForegroundWindow() == panelHandle && CanHandleGuestGroupChord &&
                    (NativeMethods.IsKeyDown(0x5B) || NativeMethods.IsKeyDown(0x5C)) &&
                    !NativeMethods.IsKeyDown(0x10) && !NativeMethods.IsKeyDown(0x11) && !NativeMethods.IsKeyDown(0x12))
                {
                    var direction = GroupDirection(KeyInterop.KeyFromVirtualKey(virtualKey), ModifierKeys.Windows);
                    if (direction == 0) return NativeMethods.CallNextHookEx(IntPtr.Zero, code, message, data);
                    if ((_handledGroupArrows & arrow) == 0)
                    {
                        // The swallowed arrow is invisible to the shell. Mark Win as a
                        // modifier so releasing it does not open the Start menu.
                        const ushort unassignedKey = 0xE8;
                        NativeMethods.SendInput(2, [NativeMethods.Key(unassignedKey, false),
                            NativeMethods.Key(unassignedKey, true)], Marshal.SizeOf<NativeMethods.Input>());
                    }
                    _handledGroupArrows |= arrow;
                    _ = Dispatcher.InvokeAsync(() =>
                    {
                        if (NativeMethods.GetForegroundWindow() == panelHandle && CanHandleGuestGroupChord)
                            _ = CycleGroupAsync(direction);
                    }, DispatcherPriority.Input);
                    return new IntPtr(1);
                }
            }
        }
        return NativeMethods.CallNextHookEx(IntPtr.Zero, code, message, data);
    }

    private bool CanHandleGuestGroupChord => IsPanelOpen && CanCycleGroupsFromKeyboard && !_composing && !HasDeletionConfirmation &&
        _groupEditor?.IsKeyboardFocusWithin != true && _cardTitleEditor?.IsKeyboardFocusWithin != true &&
        !_previewTitleEditor.IsEditing && !SearchFilterPopup.IsOpen &&
        _groupMenu?.IsOpen != true && _cardMenu?.IsOpen != true && MenuButton.ContextMenu?.IsOpen != true;

    private void StopGroupKeyHook()
    {
        if (_groupKeyHook == IntPtr.Zero) return;
        NativeMethods.UnhookWindowsHookEx(_groupKeyHook);
        _groupKeyHook = IntPtr.Zero;
        _handledGroupArrows = 0;
    }
}
