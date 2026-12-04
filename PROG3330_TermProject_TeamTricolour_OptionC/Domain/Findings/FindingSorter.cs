// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Findings;

public abstract class FindingSorter
{
    public abstract string Name { get; }

    public long Sort(Finding[] items, int count, IComparer<Finding> comparer)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(comparer);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, items.Length);

        if (count < 2) return 0;

        for (int i = 0; i < count; i++)
        {
            if (items[i] is null) throw new ArgumentException($"items[{i}] is null.", nameof(items));
        }

        var counting = new CountingComparer(comparer);
        SortRange(items, count, counting);

        for (int i = 1; i < count; i++)
        {
            if (comparer.Compare(items[i - 1], items[i]) > 0) throw new InvalidOperationException($"{Name} left items[{i - 1}] and items[{i}] out of order.");
        }

        return counting.Comparisons;
    }

    protected abstract void SortRange(Finding[] items, int count, IComparer<Finding> comparer);

    private sealed class CountingComparer(IComparer<Finding> inner) : IComparer<Finding>
    {
        public long Comparisons { get; private set; }
        public int Compare(Finding? x, Finding? y)
        {
            Comparisons++;
            return inner.Compare(x, y);
        }
    }
}