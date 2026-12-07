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
        // Rates come totals (sum over sum, divided once)
        double? engagementRate = Current.Engagement.Value;
        double? baselineEngagementRate = Baseline.Engagement.Value;
        double? retention = Current.Retention.Value;
        double? baselineRetention = Baseline.Retention.Value;

        // -1 (down 100%) is an acceptabl value (no current views with some baseline views)
        double? viewsChange = Baseline.Views == 0
            ? null
            : (double)(Current.Views - Baseline.Views) / Baseline.Views;
        
        double? engagementChange = engagementRate is null || baselineEngagementRate is null || baselineEngagementRate == 0
            ? null
            : (engagementRate - baselineEngagementRate) / baselineEngagementRate;
        
        // Rate difference in percentage points - not relative change.
        double? retentionChange = retention is null || baselineRetention is null
            ? null
            : retention - baselineRetention;
        
        // Undefined stuff counts as 0 so that the score itself never becomes undefined.
        double priorityScore = 100 * Math.Max(Math.Abs(viewsChange ?? 0), Math.Max(Math.Abs(engagementChange ?? 0), 1 - (retention ?? 1)));

        return new Dictionary<string, double?>(StringComparer.Ordinal)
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
            [MetricNames.AffectedCount] = Current.Views,
            [MetricNames.EngagementRate] = engagementRate,
            [MetricNames.BaselineEngagementRate] = baselineEngagementRate,
            [MetricNames.Retention] = retention,
            [MetricNames.BaselineRetention] = baselineRetention,
            [MetricNames.ViewsChange] = viewsChange,
            [MetricNames.EngagementChange] = engagementChange,
            [MetricNames.RetentionChange] = retentionChange,
            [MetricNames.PriorityScore] = priorityScore
        };
    }
}