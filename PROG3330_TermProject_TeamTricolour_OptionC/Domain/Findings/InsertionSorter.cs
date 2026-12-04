// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Findings;

public sealed class InsertionSorter : FindingSorter
{
    public override string Name => "Insertion sort";

    protected override void SortRange(Finding[] items, int count, IComparer<Finding> comparer)
    {
        for (int i = 1; i < count; i++)
        {
            Finding current = items[i];
            int j = i - 1;

            while (j >= 0 && comparer.Compare(items[j], current) > 0)
            {
                items[j + 1] = items[j];
                j--;
            }

            items[j + 1] = current;
        }
    }
}