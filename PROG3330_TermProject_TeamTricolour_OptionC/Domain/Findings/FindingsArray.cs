using System.Collections;

// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Findings;

public sealed class FindingsArray : IFindingsView
{
    // Merge sort for bulk rebuilds, insertion sort for adding one to an already sorted array
    private readonly FindingSorter bulk;
    private readonly FindingSorter oneAtATime;
    private Finding[] items = new Finding[16];
    private int count;
    private int version;

    // The algorithm the user picked, used when the sorter or ranking changes
    public FindingSorter Sorter { get; private set; }

    public FindingRanking Ranking { get; private set; }

    public SortResult? LastSort { get; private set; }

    public int Count => count;

    public FindingsArray(FindingSorter bulkSorter, FindingSorter insertSorter, FindingRanking ranking)
    {
        ArgumentNullException.ThrowIfNull(bulkSorter);
        ArgumentNullException.ThrowIfNull(insertSorter);
        ArgumentNullException.ThrowIfNull(ranking);

        bulk = bulkSorter;
        oneAtATime = insertSorter;
        Sorter = bulkSorter;
        Ranking = ranking;
    }

    public void ReplaceAll(IEnumerable<Finding> findings)
    {
        ArgumentNullException.ThrowIfNull(findings);

        var fresh = new Finding[Math.Max(16, items.Length)];
        var ids = new HashSet<string>(StringComparer.Ordinal);
        int added = 0;

        foreach (Finding finding in findings)
        {
            ArgumentNullException.ThrowIfNull(finding, nameof(findings));

            if(!ids.Add(finding.Id)) throw new ArgumentException($"Finding {finding.Id} is in there twice.", nameof(findings));

            if (added == fresh.Length) Array.Resize(ref fresh, fresh.Length * 2);

            fresh[added++] = finding;
        }

        LastSort = bulk.Sort(fresh, added, Ranking);
        items = fresh;
        count = added;
        version++;
    }

    public void Add(Finding finding)
    {
        ArgumentNullException.ThrowIfNull(finding);

        if(IndexOf(finding.Id) >= 0) throw new ArgumentException($"Finding {finding.Id} is already in the array.", nameof(finding));

        if (count == items.Length) Array.Resize(ref items, items.Length * 2);
        items[count++] = finding;

        LastSort = oneAtATime.Sort(items, count, Ranking);
        version++;
    }

    public int RemoveGroup(string groupKey)
    {
        ArgumentNullException.ThrowIfNull(groupKey);

        int kept = 0;

        for (int i = 0; i < count; i++)
        {
            if (!string.Equals(items[i].EntityId, groupKey, StringComparison.Ordinal)) items[kept++] = items[i];
        }

        int removed = count - kept;
        Array.Clear(items, kept, removed);
        count = kept;

        if (removed > 0) version++;

        return removed;
    }

    public bool UpdatePriority(string id, int severity, double priorityScore)
    {
        ArgumentNullException.ThrowIfNull(id);

        int index = IndexOf(id);
        if (index < 0) return false;

        items[index] = items[index].WithRanking(severity, priorityScore);
        LastSort = oneAtATime.Sort(items, count, Ranking);
        version++;

        return true;
    }

    public void SetRanking(FindingRanking ranking)
    {
        ArgumentNullException.ThrowIfNull(ranking);

        Ranking = ranking;
        LastSort = Sorter.Sort(items, count, Ranking);
        version++;
    }

    public void SetSorter(FindingSorter sorter)
    {
        ArgumentNullException.ThrowIfNull(sorter);

        // Same ranking so the order won't change, but the user should see the picked algorithm run
        Sorter = sorter;
        LastSort = Sorter.Sort(items, count, Ranking);
        version++;
    }

    public IEnumerator<Finding> GetEnumerator()
    {
        int expected = version;

        for (int i = 0; i < count; i++)
        {
            if (version != expected) throw new InvalidOperationException("The findings changed during the loop.");

            yield return items[i];
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private int IndexOf(string id)
    {
        for (int i = 0; i < count; i++) if (string.Equals(items[i].Id, id, StringComparison.Ordinal)) return i;

        return -1;
    }
}
