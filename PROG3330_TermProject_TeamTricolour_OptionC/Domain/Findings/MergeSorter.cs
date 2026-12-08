// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Findings;

public sealed class MergeSorter : FindingSorter
{
    public override string Name => "Merge sort";

    protected override void SortRange(Finding[] items, int count, Counter counter)
    {
        var buffer = new Finding[count];
        SortPart(items, buffer, 0, count, counter);
    }

    private static void SortPart(Finding[] items, Finding[] buffer, int start, int end, Counter counter)
    {
        if (end - start < 2) return;

        int middle = start + (end - start) / 2;
        SortPart(items, buffer, start, middle, counter);
        SortPart(items, buffer, middle, end, counter);

        int left = start, right = middle, next = start;

        while (left < middle && right < end)
            counter.Move(buffer, next++, counter.Compare(items[right], items[left]) < 0
                ? items[right++]
                : items[left++]);

        while (left < middle) counter.Move(buffer, next++, items[left++]);
        while (right < end) counter.Move(buffer, next++, items[right++]);

        // Copied back one at a time so the moves get counted
        for (int i = start; i < end; i++) counter.Move(items, i, buffer[i]);
    }
}
