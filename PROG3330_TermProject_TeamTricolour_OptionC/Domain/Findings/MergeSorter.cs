// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Findings;

public sealed class MergeSorter : FindingSorter
{
    public override string Name => "Merge sort";

    protected override void SortRange(Finding[] items, int count, IComparer<Finding> comparer)
    {
        var buffer = new Finding[count];
        SortPart(items, buffer, 0, count, comparer);
    }

    private static void SortPart(Finding[] items, Finding[] buffer, int start, int end, IComparer<Finding> comparer)
    {
        if (end - start < 2) return;

        int middle = start + (end - start) / 2;
        SortPart(items, buffer, start, middle, comparer);
        SortPart(items, buffer, middle, end, comparer);

        int left = start, right = middle, next = start;

        while (left < middle && right < end)
            buffer[next++] = comparer.Compare(items[right], items[left]) < 0
                ? items[right++]
                : items[left++];
        
        while (left < middle) buffer[next++] = items[left++];
        while (right < end) buffer[next++] = items[right++];

        Array.Copy(buffer, start, items, start, end - start);
    }
}