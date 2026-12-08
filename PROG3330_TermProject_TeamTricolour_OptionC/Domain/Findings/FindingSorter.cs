using System.Diagnostics;

// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Findings;

public abstract class FindingSorter
{
    public abstract string Name { get; }

    public SortResult Sort(Finding[] items, int count, IComparer<Finding> comparer)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(comparer);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, items.Length);

        if (count < 2) return new SortResult(Name, count, 0, 0, TimeSpan.Zero);

        for (int i = 0; i < count; i++)
        {
            if (items[i] is null) throw new ArgumentException($"items[{i}] is null.", nameof(items));
        }

        // Only the sorting step gets timed and counted, not the checks around it
        var counter = new Counter(comparer);
        long started = Stopwatch.GetTimestamp();
        SortRange(items, count, counter);
        TimeSpan elapsed = Stopwatch.GetElapsedTime(started);

        for (int i = 1; i < count; i++)
        {
            if (comparer.Compare(items[i - 1], items[i]) > 0) throw new InvalidOperationException($"{Name} left items[{i - 1}] and items[{i}] out of order.");
        }

        return new SortResult(Name, count, counter.Comparisons, counter.Moves, elapsed);
    }

    protected abstract void SortRange(Finding[] items, int count, Counter counter);

    // Subclasses compare and write through this so the template can report what they did
    protected sealed class Counter(IComparer<Finding> comparer)
    {
        public long Comparisons { get; private set; }
        public long Moves { get; private set; }

        public int Compare(Finding x, Finding y)
        {
            Comparisons++;
            return comparer.Compare(x, y);
        }

        public void Move(Finding[] target, int index, Finding value)
        {
            Moves++;
            target[index] = value;
        }
    }
}
