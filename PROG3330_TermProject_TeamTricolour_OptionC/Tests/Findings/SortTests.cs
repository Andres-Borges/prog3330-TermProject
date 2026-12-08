using Cca.Domain.Findings;
using Cca.Tests.Runner;
using Cca.Tests.Support;
using System.Text.Json;

// Sort Tests
// Created by Aden Hirdes on 2026-12-07
//
// Tests for the two sorters, the rankings, and FindingsArray(SORT01 to SORT10).
// TODO: Write docu comments

namespace Cca.Tests.Findings;

public static class SortTests
{
    private static readonly int[] Sizes = [100, 1_000, 10_000];

    public static IReadOnlyList<TestCase> All() => [
        new("SORT01", "both sorters on an empty array and on a single item", Sort01EmptyAndSingle),
        new("SORT02", "findings_{n}_sorted.json ends up in the expected order, in both modes", () => FileMatchesExpectedOrder("sorted")),
        new("SORT03", "findings_{n}_reversed.json ends up in the expected order, in both modes", () => FileMatchesExpectedOrder("reversed")),
        new("SORT04", "findings_{n}_shuffled.json at 100, 1,000 and 10,000 matches expected_order_{n}.json", () => FileMatchesExpectedOrder("shuffled")),
        new("SORT05", "with lots of ties, both algorithms give exactly the same array, and rankings must end with the tie-breakers", Sort05TiesSameArray),
        new("SORT06", "nothing gets lost: same count and same IDs before and after", Sort06NothingLost),
        new("SORT07", "the template method rejects bad arguments, reports comparisons and moves, and 0 or 1 items cost nothing", Sort07TemplateChecks),
        new("SORT08", "updates.json: the append and the priority update each end up first", Sort08Updates),
        new("SORT09", "FindingsArray stays sorted after every public operation, and each one uses the right sorter", Sort09ArrayStaysSorted),
        new("SORT10", "the FindingSorter contract holds for both sorters", Sort10Contract)
    ];

    private static void Sort01EmptyAndSingle()
    {
        FindingRanking ranking = DomainData.RankingModes["severity"];
        Finding only = DomainData.ReadFindings("findings_100_sorted.json")[0];

        foreach (FindingSorter sorter in Sorters())
        {
            Check.Equal(0L, sorter.Sort([], 0, ranking).Comparisons, $"{sorter.Name} comparisons on an empty array");

            Finding[] one = [only];
            Check.Equal(0L, sorter.Sort(one, 1, ranking).Comparisons, $"{sorter.Name} comparisons on one item");
            Check.True(ReferenceEquals(only, one[0]), $"{sorter.Name} should leave a single item where it is");

            var array = new FindingsArray(sorter, new InsertionSorter(), ranking);
            array.ReplaceAll([]);
            Check.Equal(0, array.Count, $"{sorter.Name} FindingsArray count after an empty ReplaceAll");
        }
    }

    private static void FileMatchesExpectedOrder(string kind)
    {
        foreach (int n in Sizes)
        {
            string file = $"findings_{n}_{kind}.json";
            Finding[] original = DomainData.ReadFindings(file);
            string orderFile = DomainData.SortingFile($"expected_order_{n}.json");
            JsonElement expected = DomainData.ReadJson(orderFile);
            Check.Equal(n, original.Length, $"findings in {file}");

            foreach (string mode in DomainData.ModeNames)
            {
                List<string> want = DomainData.ReadStrings(expected.GetProperty(mode));

                foreach (FindingSorter sorter in Sorters())
                {
                    Finding[] items = [.. original];
                    long comparisons = sorter.Sort(items, items.Length, DomainData.RankingModes[mode]).Comparisons;

                    Check.SequenceEqual(want, DomainData.Ids(items), $"{sorter.Name}, {mode} mode, {file}");
                    Check.True(comparisons >= n - 1, $"{sorter.Name} should compare at least n - 1 times, got {comparisons}");
                }
            }
        }
    }

    private static void Sort05TiesSameArray()
    {
        Finding[] original = DomainData.ReadFindings("findings_10000_shuffled.json");

        foreach (string mode in DomainData.ModeNames)
        {
            FindingRanking ranking = DomainData.RankingModes[mode];

            // Make sure file ties on everything but ID
            Finding[] merged = [.. original];
            new MergeSorter().Sort(merged, merged.Length, ranking);
            Check.True(CountTiesbeforeId(merged, mode) > 100, $"findings_10000_shuffled.json should have lots of ties in {mode} mode");

            Finding[] inserted = [.. original];
            new InsertionSorter().Sort(inserted, inserted.Length, ranking);

            for (int i = 0; i < merged.Length; i++)
            {
                if (!ReferenceEquals(merged[i], inserted[i]))
                {
                    Check.True(false, $"{mode} mode: item {i} is {merged[i].Id} after merge sort but {inserted[i].Id} after insertion sort");
                }
            }
        }

        // The tie-breakers are what make both agree, so a ranking without them is refused
        Check.Throws<ArgumentException>(() => FindingRanking.FromKeys(["severity DESC", "id ORDINAL ASC"]), "a ranking with no timestamp");
        Check.Throws<ArgumentException>(() => FindingRanking.FromKeys(["timestampUtc DESC", "severity DESC", "id ORDINAL ASC"]), "a ranking with the timestamp too early");
        Check.Throws<ArgumentException>(() => FindingRanking.FromKeys(["severity DESC", "timestampUtc DESC"]), "a ranking that doesn't end with id");
        Check.Throws<ArgumentException>(() => FindingRanking.FromKeys(["severity DESC", "timestampUtc DESC", "id DESC"]), "id without ORDINAL ASC");
        Check.Throws<ArgumentException>(() => FindingRanking.FromKeys(["severity DESC", "timestampUtc DESC", "id ORDINAL DESC"]), "id ORDINAL DESC");
        Check.Throws<ArgumentException>(() => FindingRanking.FromKeys(["severity ORDINAL DESC", "timestampUtc DESC", "id ORDINAL ASC"]), "ORDINAL on a key that isn't id");
    }

    private static void Sort06NothingLost()
    {
        foreach (string kind in new[] { "sorted", "reversed", "shuffled" })
        {
            string file = $"findings_1000_{kind}.json";
            Finding[] original = DomainData.ReadFindings(file);
            var before = new SortedSet<string>(DomainData.Ids(original), StringComparer.Ordinal);
            Check.Equal(original.Length, before.Count, $"{file} should have no duplicate IDs to start with");

            foreach (FindingSorter sorter in Sorters())
            {
                foreach (string mode in DomainData.ModeNames)
                {
                    Finding[] items = [.. original];
                    sorter.Sort(items, items.Length, DomainData.RankingModes[mode]);

                    var after = new SortedSet<string>(DomainData.Ids(items), StringComparer.Ordinal);
                    string what = $"{sorter.Name}, {mode}, {file}";
                    Check.Equal(original.Length, items.Length, $"{what}: count");
                    Check.Equal(before.Count, after.Count, $"{what}: distinct IDs");
                    Check.True(before.SetEquals(after), $"{what}: the same IDs should come out as went in");
                }
            }
        }
    }

    private static void Sort07TemplateChecks()
    {
        FindingRanking ranking = DomainData.RankingModes["severity"];
        Finding[] items = DomainData.ReadFindings("findings_100_shuffled.json");

        foreach (FindingSorter sorter in Sorters())
        {
            string name = sorter.Name;
            Check.Throws<ArgumentNullException>(() => sorter.Sort(null, 0, ranking), $"{name} with a null array");
            Check.Throws<ArgumentNullException>(() => sorter.Sort(items, items.Length, null), $"{name} with a null comparer");
            Check.Throws<ArgumentOutOfRangeException>(() => sorter.Sort(items, -1, ranking), $"{name} with a count of -1");
            
            int pastEnd = items.Length + 1;
            Check.Throws<ArgumentOutOfRangeException>(() => sorter.Sort(items, pastEnd, ranking), $"{name} with a count past the end");

            Finding[] withHole = [items[0], null!, items[1]];
            Check.Throws<ArgumentException>(() => sorter.Sort(withHole, 3, ranking), $"{name} with a null item");

            // 0 or 1 items, already sorted so the comparer never is called
            var counter = new CallCounter(ranking);
            SortResult none = sorter.Sort([.. items], 0, counter);
            SortResult single = sorter.Sort([.. items], 1, counter);
            Check.Equal(0L, none.Comparisons + single.Comparisons, $"{name} comparisons for counts of 0 and 1");
            Check.Equal(0L, none.Moves + single.Moves, $"{name} moves for counts of 0 and 1");
            Check.Equal(0L, counter.Calls, $"{name} comparer calls for counts of 0 and 1");

            // With 2 or more it reports real comparisons and never more than the comparer actually took in
            var counted = new CallCounter(ranking);
            SortResult result = sorter.Sort([.. items], items.Length, counted);
            Check.Equal(name, result.Algorithm, $"{name} should put its name on the result");
            Check.Equal(items.Length, result.Count, $"{name} items sorted");
            Check.True(result.Comparisons > 0, $"{name} should report its comparisons");
            Check.True(result.Comparisons <= counted.Calls, $"{name} reported {result.Comparisons} comparisons but the comparer only saw {counted.Calls}");
            Check.True(result.Moves > 0, $"{name} should report its moves on a shuffled array");
        }
    }

    private static void Sort08Updates()
    {
        JsonElement updates = DomainData.ReadJson(DomainData.SortingFile("updates.json"));
        JsonElement update = updates.GetProperty("priorityUpdate");
        string firstAfterAppend = updates.GetProperty("expectedFirstAfterAppend").GetString()!;
        string firstAfterUpdate = updates.GetProperty("expectedFirstAfterPriorityUpdate").GetString()!;
        FindingRanking ranking = DomainData.RankingModes["severity"];
 
        foreach (FindingSorter sorter in Sorters())
        {
            string name = sorter.Name;
            var array = new FindingsArray(sorter, new InsertionSorter(), ranking);
            array.ReplaceAll(DomainData.ReadFindings("findings_100_sorted.json"));
            Check.Sorted(Items(array), ranking, $"{name}: findings_100_sorted.json after ReplaceAll", f => f.Id);
 
            // Append first
            array.Add(DomainData.ReadFinding(updates.GetProperty("append")));
            List<Finding> afterAppend = Items(array);
            Check.Equal(101, array.Count, $"{name}: count after the append");
            Check.Equal(firstAfterAppend, afterAppend[0].Id, $"{name}: first after the append");
            Check.Sorted(afterAppend, ranking, $"{name}: after the append", f => f.Id);
 
            // Then priority update
            bool found = array.UpdatePriority(update.GetProperty("id").GetString()!, update.GetProperty("severity").GetInt32(), update.GetProperty("priorityScore").GetDouble());
 
            List<Finding> afterUpdate = Items(array);
            Check.True(found, $"{name}: the finding to update should be found");
            Check.Equal(101, array.Count, $"{name}: count after the update");
            Check.Equal(firstAfterUpdate, afterUpdate[0].Id, $"{name}: first after the update");
            Check.Equal(update.GetProperty("priorityScore").GetDouble(), afterUpdate[0].PriorityScore, $"{name}: the updated score");
            Check.Sorted(afterUpdate, ranking, $"{name}: after the update", f => f.Id);
        }
    }

    private static void Sort09ArrayStaysSorted()
    {
        Finding[] findings = DomainData.ReadFindings("findings_1000_shuffled.json");
        FindingRanking severity = DomainData.RankingModes["severity"];
        FindingRanking impact = DomainData.RankingModes["impact"];
        int total = findings.Length;
 
        var merge = new MergeSorter();
        var insertion = new InsertionSorter();
        var array = new FindingsArray(merge, insertion, severity);

        array.ReplaceAll(findings);
        CheckArray(array, total, "after ReplaceAll");
        Check.Equal(merge.Name, array.LastSort?.Algorithm, "ReplaceAll is a bulk rebuild, so merge sort");

        // The 16 starting slots get outgrown one Add at a time
        var small = new FindingsArray(merge, insertion, severity);
        
        for (int i = 0; i < 40; i++)
            small.Add(findings[i]);
        
        CheckArray(small, 40, "after 40 Adds");
 
        var extra = new Finding("finding-extra", "benchmark", "entity-extra", findings[0].TimestampUtc, severity: 1, priorityScore: 0, affectedCount: 0, explanation: "extra", supportingRecordIds: [1]);
        array.Add(extra);
        CheckArray(array, total + 1, "after Add");
        Check.Equal(insertion.Name, array.LastSort?.Algorithm, "Add puts one into a sorted array, so insertion sort");

        // A duplicate ID is refused and nothing changes
        Check.Throws<ArgumentException>(() => array.Add(findings[5]), "adding a finding that's already there");
        CheckArray(array, total + 1, "after a refused Add");
 
        Check.True(array.UpdatePriority(findings[10].Id, 3, 1_000), "UpdatePriority should find an existing ID");
        CheckArray(array, total + 1, "after UpdatePriority");
        Check.Equal(findings[10].Id, Items(array)[0].Id, "the boosted finding should be first");
        Check.Equal(insertion.Name, array.LastSort?.Algorithm, "UpdatePriority moves one finding, so insertion sort");
 
        Check.False(array.UpdatePriority("no-such-finding", 3, 1), "UpdatePriority on a missing ID");
        CheckArray(array, total + 1, "after a missed UpdatePriority");
 
        string group = findings[20].EntityId;
        int inGroup = 0;

        foreach (Finding finding in Items(array))
            if (finding.EntityId == group) inGroup++;
 
        Check.Equal(inGroup, array.RemoveGroup(group), $"findings removed for {group}");
        CheckArray(array, total + 1 - inGroup, "after RemoveGroup");
 
        // Changing the ranking re-sorts everything under the new one, with the picked sorter
        array.SetRanking(impact);
        Check.True(ReferenceEquals(impact, array.Ranking), "the new ranking should be in use");
        CheckArray(array, total + 1 - inGroup, "after SetRanking(impact)");
        Check.Equal(merge.Name, array.LastSort?.Algorithm, "SetRanking re-sorts with the picked sorter");

        // Changing the sorter re-sorts with it straight away, and the order stays the same
        List<string> beforeSorterChange = DomainData.Ids(array);
        array.SetSorter(insertion);
        Check.True(ReferenceEquals(insertion, array.Sorter), "the picked sorter should be in use");
        Check.Equal(insertion.Name, array.LastSort?.Algorithm, "SetSorter re-sorts with the picked sorter");
        Check.SequenceEqual(beforeSorterChange, DomainData.Ids(array), "order after SetSorter");

        // Bulk rebuilds stay on merge sort, whatever got picked
        array.ReplaceAll(findings);
        CheckArray(array, total, "after ReplaceAll with insertion picked");
        Check.Equal(merge.Name, array.LastSort?.Algorithm, "ReplaceAll with insertion picked");
 
        // Changing the array mid-loop is caught instead of giving a half-old, half-new list
        Check.Throws<InvalidOperationException>(() =>
        {
            foreach (Finding finding in array)
                array.RemoveGroup(finding.EntityId);
        }, "changing the findings during a foreach");
 
        void CheckArray(FindingsArray target, int expectedCount, string step)
        {
            List<Finding> items = Items(target);
            Check.Equal(expectedCount, target.Count, $"count {step}");
            Check.Equal(expectedCount, items.Count, $"items enumerated {step}");
            Check.Sorted(items, target.Ranking, step, f => f.Id);
        }
    }

    private static void Sort10Contract()
    {
        var random = new Random(3330);
 
        foreach (FindingSorter sorter in Sorters())
        {
            Check.False(string.IsNullOrWhiteSpace(sorter.Name), "a sorter needs a name for the menu");
 
            foreach (string mode in DomainData.ModeNames)
            {
                FindingRanking ranking = DomainData.RankingModes[mode];
 
                for (int round = 0; round < 25; round++)
                {
                    Finding[] original = RandomFindings(random, random.Next(2, 60));
                    Finding[] items = [.. original];
                    long comparisons = sorter.Sort(items, items.Length, ranking).Comparisons;
                    string what = $"{sorter.Name}, {mode}, round {round}";
                    long n = items.Length;
 
                    // Sorted, nothing gets lost and a believable comparison count
                    Check.Sorted(items, ranking, what, f => f.Id);
                    Check.True(new HashSet<Finding>(original).SetEquals(items), $"{what}: same findings in and out");
                    Check.True(comparisons >= n - 1, $"{what}: at least n - 1 comparisons");
                    Check.True(comparisons <= n * (n - 1) / 2, $"{what}: at most n(n - 1) / 2 comparisons");
 
                    // Sorting something already sorted changes nothing
                    Finding[] again = [.. items];
                    sorter.Sort(again, again.Length, ranking);
                    Check.SequenceEqual(DomainData.Ids(items), DomainData.Ids(again), $"{what}: sorting twice");
 
                    // Only the first count items get touched
                    Finding[] partial = [.. original];
                    int count = partial.Length / 2;
                    sorter.Sort(partial, count, ranking);
                    Check.Sorted(partial[..count], ranking, $"{what}: the sorted part", f => f.Id);
 
                    for (int i = count; i < partial.Length; i++)
                    {
                        Check.True(ReferenceEquals(original[i], partial[i]), $"{what}: item {i} is past the count and shouldn't move");
                    }
                }
            }
        }
    }

    private static FindingSorter[] Sorters() => [new MergeSorter(), new InsertionSorter()];

    private static List<Finding> Items(FindingsArray array) => [.. array];

    private static int CountTiesbeforeId(Finding[] sorted, string mode)
    {
        int ties = 0;

        for (int i = 1; i < sorted.Length; i++)
        {
            Finding a = sorted[i - 1], b = sorted[i];
            bool sameTime = a.TimestampUtc == b.TimestampUtc && a.Severity == b.Severity;
            bool tied = mode == "severity"
                ? sameTime && a.PriorityScore == b.PriorityScore
                : sameTime && a.AffectedCount == b.AffectedCount;
            
            if (tied) ties++;
        }

        return ties;
    }

    private static Finding[] RandomFindings(Random random, int count)
    {
        var findings = new Finding[count];
        var start = new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Utc);

        for (int i = 0; i < count; i++)
        {
            findings[i] = new Finding($"f-{random.Next(100_000):D6}-{i}", "contract", 
                $"entity-{random.Next(4)}", start.AddDays(random.Next(3)), random.Next(1, 4), 
                random.Next(5), random.Next(10), "Contract test finding", [i]
            );
        }

        return findings;
    }

    // Comparer that ocunts how often it gets called then passes on the real ranking
    private sealed class CallCounter(IComparer<Finding> inner) : IComparer<Finding>
    {
        public long Calls { get; private set; }

        public int Compare(Finding? x, Finding? y)
        {
            Calls++;

            return inner.Compare(x, y);
        }
    }
}