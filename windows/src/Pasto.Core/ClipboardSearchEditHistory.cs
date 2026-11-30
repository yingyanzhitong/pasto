namespace Pasto.Core;

public sealed class ClipboardSearchEditHistory<TSnapshot> where TSnapshot : class
{
    private static readonly TimeSpan TypingInterval = TimeSpan.FromMilliseconds(400);
    private readonly Stack<TSnapshot> _undo = new();
    private readonly Stack<TSnapshot> _redo = new();
    private TimeSpan? _lastTypingEdit;

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public void Record(TSnapshot before, TimeSpan now, bool atomic)
    {
        if (atomic || _lastTypingEdit is not { } previous || now - previous >= TypingInterval)
            _undo.Push(before);
        _redo.Clear();
        _lastTypingEdit = atomic ? null : now;
    }

    public TSnapshot? Undo(TSnapshot current) => Move(_undo, _redo, current);
    public TSnapshot? Redo(TSnapshot current) => Move(_redo, _undo, current);

    private TSnapshot? Move(Stack<TSnapshot> from, Stack<TSnapshot> to, TSnapshot current)
    {
        if (!from.TryPop(out var snapshot)) return null;
        to.Push(current);
        _lastTypingEdit = null;
        return snapshot;
    }

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
        _lastTypingEdit = null;
    }
}
