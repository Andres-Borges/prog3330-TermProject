using System.Globalization;
using Cca.Domain.Analysis;
using Cca.Domain.Configuration;
using Cca.Domain.Records;

// Created by Aden Hirdes on 2026-12-07

// TODO: Write docu comments

namespace Cca.Application.Services;

public sealed class ComparisonService
{
    public ComparisonResult Compare(IRecordSource records, AnalysisConfiguration config, ComparisonLevel level = ComparisonLevel.TopicAndFormat)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(config);

        Func<ContentRecord, string> keyOf = level switch
        {
            ComparisonLevel.TopicAndFormat => GroupAggregator.ByTopicAndFormat,
            ComparisonLevel.Topic => GroupAggregator.ByTopic,
            ComparisonLevel.Format => GroupAggregator.ByFormat,
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, null)
        };

        MetricContext[] groups = GroupAggregator.Build(records, config.Baseline, config.Current, keyOf);

        var rows = new ComparisonRow[groups.Length];

        for (int i = 0; i < groups.Length; i++)
            rows[i] = new ComparisonRow(groups[i]);
        
        return new ComparisonResult(level, rows, WindowWarning(config));
    }

    private static string? WindowWarning(AnalysisConfiguration config)
    {
        TimeSpan baseline = config.Baseline.Length;
        TimeSpan current = config.Current.Length;

        if (baseline == current) return null;

        return $"The windows aren't the same length ({Days(baseline)} vs {Days(current)} days), so this can't be a like-for-like comparison. Comparing is still performed anyway.";
    }

    private static string Days(TimeSpan span) => span.TotalDays.ToString("0.##", CultureInfo.InvariantCulture);
}