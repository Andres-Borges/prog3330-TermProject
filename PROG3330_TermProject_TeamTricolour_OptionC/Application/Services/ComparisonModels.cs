using Cca.Domain.Analysis;

// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Application.Services;

public enum ComparisonLevel
{
    TopicAndFormat,
    Topic,
    Format
}

public sealed record ComparisonRow(MetricContext Group)
{
    public string Key => Group.GroupKey;
    public Ratio BaselineEngagement => Group.Baseline.Engagement;
    public Ratio CurrentEngagement => Group.Current.Engagement;
    public Ratio BaselineRetention => Group.Baseline.Retention;
    public Ratio CurrentRetention => Group.Current.Retention;
    public double? ViewsChange => Group.Get(MetricNames.ViewsChange);
    public double? EngagementChange => Group.Get(MetricNames.EngagementChange);
    public double? RetentionChange => Group.Get(MetricNames.RetentionChange);
}

public sealed class ComparisonResult
{
    public const string EmptyMessage = "Empty or insufficient data: there are no groups to compare.";

    public ComparisonLevel Level { get; }

    public IReadOnlyList<ComparisonRow> Rows { get; }

    public string? Warning { get; }

    public bool IsEmpty => Rows.Count == 0;

    public ComparisonResult(ComparisonLevel level, IReadOnlyList<ComparisonRow> rows, string? warning)
    {
        ArgumentNullException.ThrowIfNull(rows);

        Level = level;
        Rows = rows;
        Warning = warning;
    }
}