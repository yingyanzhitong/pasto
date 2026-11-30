using System.Windows.Input;
using System.Windows.Interop;

namespace Pasto.Windows;

internal sealed record KeyChord(ModifierKeys Modifiers, Key Key)
{
    private const ModifierKeys Supported = ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift;
    internal const string InvalidMessage = "请选择功能键，或使用 Ctrl、Shift、Alt 与其他键组合。";

    internal bool IsValid => Key != Key.None && KeyInterop.VirtualKeyFromKey(Key) > 0 &&
        (Modifiers != ModifierKeys.None || Key is >= Key.F1 and <= Key.F24) && (Modifiers & ~Supported) == 0 &&
        Key is not (Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift
            or Key.LWin or Key.RWin or Key.Escape or Key.Tab or Key.Enter);

    internal static string ModifierLabel(ModifierKeys modifiers) => string.Join("+", new[]
    {
        modifiers.HasFlag(ModifierKeys.Control) ? "Ctrl" : null,
        modifiers.HasFlag(ModifierKeys.Shift) ? "Shift" : null,
        modifiers.HasFlag(ModifierKeys.Alt) ? "Alt" : null
    }.OfType<string>());

    internal string Label => (Modifiers == ModifierKeys.None ? "" : ModifierLabel(Modifiers) + "+") +
        (Key switch { Key.Left => "←", Key.Right => "→", Key.Up => "↑", Key.Down => "↓", _ => KeyLabel(Key) });

    private static string KeyLabel(Key key)
    {
        var code = (uint)KeyInterop.VirtualKeyFromKey(key);
        // Main-row numbers and OEM keys can produce different legends on different layouts.
        if (code is >= 0x30 and <= 0x39 or >= 0xBA and <= 0xC0 or >= 0xDB and <= 0xDF or 0xE2)
        {
            const uint virtualKeyToCharacter = 2;
            // The low word holds the character even when Windows sets the dead-key flag.
            var character = (char)NativeMethods.MapVirtualKey(code, virtualKeyToCharacter);
            if (!char.IsControl(character) && !char.IsWhiteSpace(character) && !char.IsSurrogate(character))
                return char.ToUpperInvariant(character).ToString();
            if (code is >= 0x30 and <= 0x39) return ((char)code).ToString();
        }
        return key.ToString();
    }

    internal bool Matches(Key key, ModifierKeys modifiers) => Key == key && Modifiers == modifiers;
}

internal sealed record ShortcutPreferences
{
    public KeyChord? History { get; init; } = new(ModifierKeys.Shift | ModifierKeys.Alt, Key.V);
    public KeyChord? Stack { get; init; } = new(ModifierKeys.Shift | ModifierKeys.Alt, Key.C);
    public KeyChord? NextGroup { get; init; } = new(ModifierKeys.Control, Key.Right);
    public KeyChord? PreviousGroup { get; init; } = new(ModifierKeys.Control, Key.Left);
    public ModifierKeys QuickPaste { get; init; } = ModifierKeys.Control;
    public ModifierKeys PlainText { get; init; } = ModifierKeys.Shift;

    internal bool UsesPlainText(ModifierKeys modifiers) =>
        PlainText != ModifierKeys.None && (modifiers & PlainText) == PlainText;

    internal string? ValidationError()
    {
        var chords = Chords();
        return ValidateFields(chords) ?? (chords.Any(ConflictsWithPanel) ? "此快捷键已用于 Pasto 面板中的其他操作。" : null);
    }

    internal ShortcutPreferences RestorePersisted()
    {
        if (ValidateFields(Chords()) is not null) return new();
        KeyChord? Restore(KeyChord? chord) => chord is not null && ConflictsWithPanel(chord) ? null : chord;
        return this with { History = Restore(History), Stack = Restore(Stack),
            NextGroup = Restore(NextGroup), PreviousGroup = Restore(PreviousGroup) };
    }

    private KeyChord[] Chords() => new[] { History, Stack, NextGroup, PreviousGroup }.OfType<KeyChord>().ToArray();

    private string? ValidateFields(KeyChord[] chords)
    {
        if (chords.Any(chord => !chord.IsValid)) return KeyChord.InvalidMessage;
        if (chords.Distinct().Count() != chords.Length) return "此快捷键已用于其他 Pasto 命令。";
        if (!IsSingleModifier(QuickPaste) || !IsSingleModifier(PlainText) ||
            (QuickPaste != ModifierKeys.None && QuickPaste == PlainText)) return "快速粘贴和纯文本模式需要不同的修饰键。";
        return null;
    }

    private bool ConflictsWithPanel(KeyChord chord) =>
        chord is { Modifiers: ModifierKeys.Control, Key: Key.E or Key.F or Key.OemComma or Key.G or Key.N or Key.O or Key.R or Key.V }
            or { Modifiers: ModifierKeys.Control | ModifierKeys.Shift, Key: Key.N } ||
        IsSelectAllChord(chord.Key, chord.Modifiers) || IsBoundaryChord(chord.Key, chord.Modifiers) ||
        IsRelativeChord(chord.Key, chord.Modifiers) || IsCopyChord(chord.Key, chord.Modifiers) ||
        IsSearchHistoryChord(chord.Key, chord.Modifiers) ||
        QuickIndex(chord.Key) >= 0 && IsQuickPasteModifier(chord.Modifiers);

    internal bool IsQuickPasteModifier(ModifierKeys modifiers) =>
        QuickPaste != ModifierKeys.None && (modifiers == QuickPaste || modifiers == (QuickPaste | PlainText));

    internal bool IsCopyChord(Key key, ModifierKeys modifiers) =>
        key == Key.C && (modifiers == ModifierKeys.Control || modifiers == (ModifierKeys.Control | PlainText));

    internal static bool IsSelectAllChord(Key key, ModifierKeys modifiers) =>
        key == Key.A && modifiers is ModifierKeys.Control or (ModifierKeys.Control | ModifierKeys.Shift);

    internal static bool IsBoundaryChord(Key key, ModifierKeys modifiers) =>
        (key is Key.Home or Key.End && modifiers is ModifierKeys.None or ModifierKeys.Shift) ||
        (key is Key.Up or Key.Down && modifiers is ModifierKeys.Control or (ModifierKeys.Control | ModifierKeys.Shift));

    internal static bool IsRelativeChord(Key key, ModifierKeys modifiers) =>
        key is Key.Left or Key.Right && modifiers is ModifierKeys.None or ModifierKeys.Shift;

    internal static bool IsSearchHistoryChord(Key key, ModifierKeys modifiers) =>
        key == Key.Z && modifiers is ModifierKeys.Control or (ModifierKeys.Control | ModifierKeys.Shift) ||
        key == Key.Y && modifiers == ModifierKeys.Control;

    private static bool IsSingleModifier(ModifierKeys value) =>
        value is ModifierKeys.None or ModifierKeys.Control or ModifierKeys.Shift or ModifierKeys.Alt;

    internal static int QuickIndex(Key key) => key switch
    {
        >= Key.D1 and <= Key.D9 => key - Key.D1,
        >= Key.NumPad1 and <= Key.NumPad9 => key - Key.NumPad1,
        _ => -1
    };
}

internal sealed class GlobalShortcuts : IDisposable
{
    private readonly HwndSource _source;
    private readonly Action _history;
    private readonly Action _stack;
    private Dictionary<KeyChord, int> _ids = [];
    private ShortcutPreferences? _preferences;
    private int _nextId = 0x5041;

    internal GlobalShortcuts(HwndSource source, Action history, Action stack)
    {
        _source = source;
        _history = history;
        _stack = stack;
        _source.AddHook(HandleMessage);
    }

    internal void Apply(ShortcutPreferences preferences, Action<string>? startupConflict = null)
    {
        var next = new Dictionary<KeyChord, int>();
        try
        {
            foreach (var (configured, previous) in new[]
            {
                (preferences.History, _preferences?.History),
                (preferences.Stack, _preferences?.Stack)
            })
            {
                if (configured is not { } key) continue;
                if (_ids.TryGetValue(key, out var oldId)) { next.Add(key, oldId); continue; }
                var id = Register(key);
                if (id > 0) next.Add(key, id);
                else if (startupConflict is not null) startupConflict(key.Label + " 已被占用，请从托盘打开 Pasto。");
                else if (key != previous) throw new InvalidOperationException(key.Label + " 已被系统或其他应用占用。");
            }
        }
        catch
        {
            foreach (var key in next.Keys.Except(_ids.Keys)) NativeMethods.UnregisterHotKey(_source.Handle, next[key]);
            throw;
        }
        foreach (var key in _ids.Keys.Except(next.Keys)) NativeMethods.UnregisterHotKey(_source.Handle, _ids[key]);
        _ids = next;
        _preferences = preferences;
    }

    internal bool IsRegistered(KeyChord key) => _ids.ContainsKey(key);

    internal void RetryUnavailable()
    {
        if (_preferences is not { } preferences) return;
        if (preferences.History is { } history && !IsRegistered(history) ||
            preferences.Stack is { } stack && !IsRegistered(stack))
            Apply(preferences);
    }

    private int Register(KeyChord key)
    {
        var id = _nextId;
        _nextId = _nextId == 0xBFFF ? 0x5041 : _nextId + 1;
        return NativeMethods.RegisterHotKey(_source.Handle, id, (uint)key.Modifiers | 0x4000,
            (uint)KeyInterop.VirtualKeyFromKey(key.Key)) ? id : 0;
    }

    private IntPtr HandleMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != NativeMethods.HotKey) return IntPtr.Zero;
        var id = wParam.ToInt32();
        if (_preferences?.History is { } history && _ids.TryGetValue(history, out var historyId) && historyId == id) _history();
        else if (_preferences?.Stack is { } stack && _ids.TryGetValue(stack, out var stackId) && stackId == id) _stack();
        else return IntPtr.Zero;
        handled = true;
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        foreach (var id in _ids.Values) NativeMethods.UnregisterHotKey(_source.Handle, id);
        _source.RemoveHook(HandleMessage);
    }
}
