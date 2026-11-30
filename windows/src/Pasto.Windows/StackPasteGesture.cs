namespace Pasto.Windows;

internal readonly record struct StackPasteGesture(PasteTarget Target, uint StartedAt)
{
    // Both native event timestamps are 32-bit milliseconds since boot.
    internal bool Predates(uint? foregroundChangedAt) => foregroundChangedAt is uint changed &&
        unchecked((int)(changed - StartedAt)) > 0;
}
