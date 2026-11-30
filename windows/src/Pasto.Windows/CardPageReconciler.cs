using System.Collections.ObjectModel;
using Pasto.Core;

namespace Pasto.Windows;

internal static class CardPageReconciler
{
    internal static ObservableCollection<CardSlot> Apply(ObservableCollection<CardSlot> slots,
        IReadOnlyList<ClipboardEntry> cards, bool replace)
    {
        var existing = slots.ToDictionary(slot => slot.Entry.Id);
        if (replace) return new ObservableCollection<CardSlot>(cards.Select(card => Bind(existing, card)));

        // Let removal shift retained cards before comparing their order. Otherwise a removed
        // leading card makes each following card look like an independent move to the left.
        var incoming = cards.Select(card => card.Id).ToHashSet();
        for (var index = slots.Count - 1; index >= 0; index--)
            if (!incoming.Contains(slots[index].Entry.Id)) slots.RemoveAt(index);

        for (var index = 0; index < cards.Count; index++)
        {
            var card = cards[index];
            if (!existing.TryGetValue(card.Id, out var slot))
            {
                slots.Insert(index, new CardSlot(card));
                continue;
            }
            slot.Entry = card;
            if (!ReferenceEquals(slot, slots[index]))
                slots.Move(slots.IndexOf(slot), index);
        }
        return slots;
    }

    internal static void RebindGroupPage(ObservableCollection<CardSlot> slots, IReadOnlyList<ClipboardEntry> cards)
    {
        var existing = slots.ToDictionary(slot => slot.Entry.Id);
        var next = cards.Select(card => Bind(existing, card)).ToArray();
        var needed = next.ToHashSet();
        while (slots.Count > next.Length) slots.RemoveAt(slots.Count - 1);

        // WPF can relink a realized container on a single-item Replace. Release
        // unneeded slots first, so a retained slot never appears at two indices.
        var bound = slots.ToHashSet();
        for (var index = 0; index < slots.Count; index++)
        {
            if (bound.Contains(next[index])) continue;
            bound.Remove(slots[index]);
            slots[index] = next[index];
            bound.Add(next[index]);
        }

        for (var index = 0; index < next.Length; index++)
        {
            var target = next[index];
            if (index == slots.Count)
            {
                slots.Add(target);
                continue;
            }
            if (ReferenceEquals(slots[index], target)) continue;
            var previousIndex = slots.IndexOf(target);
            if (previousIndex >= 0) slots.Move(previousIndex, index);
            else if (needed.Contains(slots[index])) slots.Insert(index, target);
            else slots[index] = target;
        }
        while (slots.Count > next.Length) slots.RemoveAt(slots.Count - 1);
    }

    private static CardSlot Bind(Dictionary<long, CardSlot> existing, ClipboardEntry card)
    {
        if (!existing.TryGetValue(card.Id, out var slot)) return new CardSlot(card);
        slot.Entry = card;
        return slot;
    }
}
