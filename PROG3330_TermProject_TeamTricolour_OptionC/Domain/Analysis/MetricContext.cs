namespace Cca.Domain.Analysis;

// TODO: Write docu comments for this file

public sealed class MetricContext
{
    private readonly Dictionary<string, double?> values;

    public string GroupKey { get; }

    public WindowTotals Baseline { get; }

    public WindowTotals Current { get; }

    public long AllCount { get; }

    public IReadOnlyList<long> SupportingRecordIds { get; }

    public double PriorityScore => Get(MetricNames.PriorityScore) ?? 0;

    public long AffectedCount => (long)(Get(MetricNames.AffectedCount) ?? 0);

    public MetricContext(string groupKey, WindowTotals baseline, WindowTotals current, long allCount, IReadOnlyList<long> supportingRecordIds)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(groupKey);
        ArgumentNullException.ThrowIfNull(supportingRecordIds);

        GroupKey = groupKey;
        Baseline = baseline;
        Current = current;
        AllCount = allCount;
        SupportingRecordIds = [.. supportingRecordIds];
        values = ComputeValues();
    }

    private MetricContext(string groupKey, Dictionary<string, double?> values, IReadOnlyList<long> supportingRecordIds)
    {
        GroupKey = groupKey;
        SupportingRecordIds = [.. supportingRecordIds];
        this.values = values;
    }

    public static MetricContext FromValues(string groupKey, IReadOnlyDictionary<string, double?> values, IReadOnlyList<long>? supportingRecordIds = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(groupKey);
        ArgumentNullException.ThrowIfNull(values);

        var copy = new Dictionary<string, double?>(values, StringComparer.Ordinal);

        return new MetricContext(groupKey, copy, supportingRecordIds ?? []);
    }

    public double? Get(string metric)
    {
        ArgumentNullException.ThrowIfNull(metric);

        return values.TryGetValue(metric, out double? value) ? value : null;
    }

    private Dictionary<string, double?> ComputeValues()
    {
        var v = new Dictionary<string, double?>(StringComparer.Ordinal)
        {
            [MetricNames.BaselineCount] = Baseline.Rows,
            [MetricNames.CurrentCount] = Current.Rows,
            [MetricNames.AllCount] = AllCount,
            [MetricNames.Views] = Current.Views,
            [MetricNames.Likes] = Current.Likes,
            [MetricNames.Comments] = Current.Comments,
            [MetricNames.Shares] = Current.Shares,
            [MetricNames.WatchSeconds] = Current.WatchSeconds,
            [MetricNames.BaselineViews] = Baseline.Views,
            [MetricNames.AffectedCount] = Current.Views
        };

        return v;
    }

    // TODO: There's going to be more here, just getting the minimal amount done so that everyone has access to this.
}