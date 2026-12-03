using Cca.Domain.Analysis;
using Cca.Domain.Configuration;
using Cca.Domain.Records;

// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments
// Note: This is going to need some stuff (specifically AnalysisWindow from Andres) before it compiles, I wrote it based on the documentation.
// Comment out if trying to test.

public static class GroupAggregator
{
    public static Func<ContentRecord, string> ByTopicAndFormat { get; } = r => r.GroupKey;

    public static Func<ContentRecord, string> ByTopic { get; } = r => r.Tags.Topic;

    public static Func<ContentRecord, string> ByFormat { get; } = r => r.Tags.Format;

    public static MetricContext[] Build(IRecordSource records, AnalysisWindow baseline, AnalysisWindow current, Func<ContentRecord, string>? keyOf = null, IReadOnlySet<string>? onlyGroups = null)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(current);

        keyOf ??= ByTopicAndFormat;

        var groups = new Dictionary<string, GroupAccumulator>(StringComparer.Ordinal);

        foreach (ContentRecord record in records)
        {
            string key = keyOf(record);

            if (onlyGroups is not null && !onlyGroups.Contains(key)) continue;

            if (!groups.TryGetValue(key, out GroupAccumulator? acc))
            {
                acc = new GroupAccumulator();
                groups.Add(key, acc);
            }

            acc.AllCount++;
            acc.Ids.Add(record.Id);

            if (baseline.Contains(record.TimestampUtc)) acc.Baseline = acc.Baseline.Add(record);

            if (current.Contains(record.TimestampUtc)) acc.Current = acc.Current.Add(record);
        }

        string[] keys = new string[groups.Count];
        groups.Keys.CopyTo(keys, 0);
        Array.Sort(keys, StringComparer.Ordinal);
        var contexts = new MetricContext[keys.Length];

        for (int i = 0; i < keys.Length; i++)
        {
            GroupAccumulator acc = groups[keys[i]];

            // Iterator should give file order, supporting IDs have to be increasing
            long[] ids = acc.Ids.ToArray();
            Array.Sort(ids);

            contexts[i] = new MetricContext(keys[i], acc.Baseline, acc.Current, acc.AllCount, ids);
        }

        return contexts;
    }

    private sealed class GroupAccumulator
    {
        public WindowTotals Baseline = WindowTotals.Empty;
        public WindowTotals Current = WindowTotals.Empty;
        public long AllCount = 0;
        public List<long> Ids = [];
    }
}