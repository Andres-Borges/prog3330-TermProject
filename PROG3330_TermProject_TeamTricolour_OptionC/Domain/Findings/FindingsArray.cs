using System.Collections;
using System.Collections.Concurrent;

// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Findings;

public sealed class FindingsArray : IFindingsView
{
    private readonly FindingSorter oneAtATime = new InsertionSorter();
    private Finding[] items = new Finding[16];
    private int count;
    private int version;

    public FindingSorter Sorter { get; private set; }

    public FindingRanking Ranking { get; private set; }

    public int Count => count;

    public FindingsArray(FindingSorter sorter, FindingRanking ranking)
    {
        ArgumentNullException.ThrowIfNull(sorter);
        ArgumentNullException.ThrowIfNull(ranking);

        Sorter = sorter;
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

        Sorter.Sort(fresh, added, Ranking);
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

        oneAtATime.Sort(items, count, Ranking);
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
        oneAtATime.Sort(items, count, Ranking);
        version++;

        return true;
    }

    public void SetRanking(FindingRanking ranking)
    {
        ArgumentNullException.ThrowIfNull(ranking);

        Ranking = ranking;
        Sorter.Sort(items, count, Ranking);
        version++;
    }

    public void SetSorter(FindingSorter sorter)
    {
        ArgumentNullException.ThrowIfNull(sorter);
        Sorter = sorter;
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