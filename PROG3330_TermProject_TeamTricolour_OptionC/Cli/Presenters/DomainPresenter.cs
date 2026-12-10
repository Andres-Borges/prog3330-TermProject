//++ **Domain Presenter**
// Created by Andres Borges on 2026-12-09
//
// This class formats the domain use cases for the console (C1, C2, C3, C4).

using Cca.Application.Services;
using Cca.Domain.Analysis;
using Cca.Domain.Findings;
using Cca.Domain.Import;
using Cca.Domain.Records;
using System.Globalization;

namespace Cca.Cli.Presenters;

/// <summary>
/// prints the metrics, rule outcomes, comparisons, ranked findings, and a finding's evidence.
/// </summary>
/// <remarks>
/// This class is only responsible for formatting, and does not handle any service logic.
/// </remarks>
public static class DomainPresenter
{
    #region Constant Values...

    /// <summary>
    /// Represents how many supporting records to list for one finding before shortening.
    /// </summary>
    private const int MaxRecordsShown = 20;

    /// <summary>
    /// Message that is shown instead of a rate when its denominator is 0.
    /// </summary>
    private const string Undefined = "undefined (0 views)";

    #endregion

    #region Methods...

    /// <summary>
    /// Prints engagement and retention metrics for each group, comparing baseline and current values.
    /// </summary>
    /// <param name="analysis">The analysis result containing group metrics.</param>
    /// <param name="decimals">The number of decimal places used to format rates.</param>
    /// <param name="output">The writer used to display the metrics.</param>
    public static void PrintMetrics(AnalysisResult analysis, int decimals, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(analysis);
        ArgumentNullException.ThrowIfNull(output);

        if (analysis.IsEmpty)
        {
            output.WriteLine("No groups: empty or insufficient data.");
            return;
        }

        foreach (MetricContext group in analysis.Groups)
        {
            WindowTotals baseline = group.Baseline;
            WindowTotals current = group.Current;

            output.WriteLine(group.GroupKey);
            output.WriteLine($"  rows: baseline {baseline.Rows}, current {current.Rows}, all {group.AllCount}");
            output.WriteLine($"  current totals: views {current.Views}, likes {current.Likes}, comments {current.Comments}, "
                + $"shares {current.Shares}, watch {Number(current.WatchSeconds)} s");
            output.WriteLine($"  engagement: baseline {Rate(baseline.Engagement.Value, decimals)}, current {Rate(current.Engagement.Value, decimals)}");
            output.WriteLine($"  retention:  baseline {Rate(baseline.Retention.Value, decimals)}, current {Rate(current.Retention.Value, decimals)}");
        }
    }

    /// <summary>
    /// Prints rule evaluation outcomes and the resulting findings.
    /// </summary>
    /// <param name="analysis">The analysis result containing rule outcomes.</param>
    /// <param name="findings">The findings to display.</param>
    /// <param name="decimals">The number of decimal places used to format priority scores.</param>
    /// <param name="output">The writer used to display the results.</param>
    public static void PrintOutcomes(AnalysisResult analysis, IFindingsView findings, int decimals, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(analysis);
        ArgumentNullException.ThrowIfNull(findings);
        ArgumentNullException.ThrowIfNull(output);

        if (analysis.IsEmpty)
        {
            output.WriteLine(AnalysisResult.EmptyMessage);
            return;
        }

        output.WriteLine($"Rule outcomes ({analysis.Outcomes.Count}: {analysis.InsufficientCount} with insufficient data):");
        foreach (RootOutcome outcome in analysis.Outcomes)
            output.WriteLine($"  {outcome.GroupKey,-28} {outcome.Root.Id,-22} {outcome.Result.Outcome}");

        output.WriteLine();
        output.WriteLine($"Findings ({findings.Count}):");
        PrintFindingList(findings, decimals, output);
    }

    /// <summary>
    /// Prints a comparison of baseline and current metrics, including relative changes and rate differences.
    /// </summary>
    /// <param name="result">The comparison result containing metrics and changes.</param>
    /// <param name="decimals">The number of decimal places used to format rates.</param>
    /// <param name="output">The writer used to display the comparison.</param>
    public static void PrintComparison(ComparisonResult result, int decimals, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(output);

        if (result.Warning is not null)
            output.WriteLine($"Warning: {result.Warning}");

        if (result.IsEmpty)
        {
            output.WriteLine(ComparisonResult.EmptyMessage);
            return;
        }

        foreach (ComparisonRow row in result.Rows)
        {
            output.WriteLine(row.Key);
            output.WriteLine($"  views:      baseline {row.Group.Baseline.Views}, current {row.Group.Current.Views}, "
                + $"change {Percent(row.ViewsChange)}");
            output.WriteLine($"  engagement: {Fraction(row.BaselineEngagement, decimals)} (baseline) vs "
                + $"{Fraction(row.CurrentEngagement, decimals)} (current), change {Percent(row.EngagementChange)}");
            output.WriteLine($"  retention:  {Fraction(row.BaselineRetention, decimals)} (baseline) vs "
                + $"{Fraction(row.CurrentRetention, decimals)} (current), change {Points(row.RetentionChange)}");
        }
    }

    /// <summary>
    /// Prints findings in their ranked order.
    /// </summary>
    /// <param name="ranked">The ranked findings and any associated message.</param>
    /// <param name="decimals">The number of decimal places used to format priority scores.</param>
    /// <param name="output">The writer used to display the findings.</param>
    public static void PrintRankedFindings(RankedFindings ranked, int decimals, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(ranked);
        ArgumentNullException.ThrowIfNull(output);

        if (ranked.Message is not null)
        {
            output.WriteLine(ranked.Message);
            return;
        }

        output.WriteLine($"Findings in ranked order ({ranked.Items.Count}):");
        PrintFindingList(ranked.Items, decimals, output);
    }

    /// <summary>
    /// Prints the details of a finding and its supporting records.
    /// </summary>
    /// <param name="result">The review result containing the finding and supporting records.</param>
    /// <param name="decimals">The number of decimal places used to format priority scores.</param>
    /// <param name="output">The writer used to display the review.</param>
    public static void PrintReview(ReviewResult result, int decimals, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(output);

        if (!result.Succeeded)
        {
            output.WriteLine(result.Message);
            return;
        }

        Finding finding = result.Finding!;
        output.WriteLine($"Finding {finding.Id}");
        output.WriteLine($"  rule {finding.RuleId}, group {finding.EntityId}, severity {finding.Severity}, "
            + $"priority {Fixed(finding.PriorityScore, decimals)}, affected views {finding.AffectedCount}");
        output.WriteLine($"  why: {finding.Explanation}");
        output.WriteLine($"  supporting records ({result.Records.Count}, found through the AVL index in {result.Comparisons} key comparisons):");

        for (int i = 0; i < result.Records.Count && i < MaxRecordsShown; i++)
        {
            ContentRecord record = result.Records[i];
            output.WriteLine($"    id {record.Id,-8} {UtcTimestamp.Format(record.TimestampUtc)}  {record.Tags.Cohort,-8} "
                + $"views {record.Metrics.Views}, likes {record.Metrics.Likes}, watch {Number(record.Metrics.WatchSeconds)} s");
        }

        if (result.Records.Count > MaxRecordsShown)
            output.WriteLine($"    ... and {result.Records.Count - MaxRecordsShown} more.");
    }

    /// <summary>
    /// Prints findings sorted by the specified criteria, including details of the last sorting operation.
    /// </summary>
    /// <param name="findings">The findings to display.</param>
    /// <param name="choices">The sorting criteria used to order the findings.</param>
    /// <param name="decimals">The number of decimal places used to format priority scores.</param>
    /// <param name="output">The writer used to display the findings and sorting details.</param>
    public static void PrintSortedFindings(FindingsArray findings, string choices, int decimals, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(findings);
        ArgumentNullException.ThrowIfNull(output);

        output.WriteLine($"Findings sorted by {choices} ({findings.Count}):");
        PrintFindingList(findings, decimals, output);

        if (findings.LastSort is SortResult sort)
        {
            string milliseconds = sort.Elapsed.TotalMilliseconds.ToString("0.###", CultureInfo.InvariantCulture);
            output.WriteLine($"Last sort: {sort.Algorithm} on {sort.Count} findings, "
                + $"{sort.Comparisons} comparisons, {sort.Moves} moves, {milliseconds} ms");
        }
    }

    #region Helpers...

    /// <summary>
    /// Prints a list of findings, including their severity, priority, and affected view counts.
    /// </summary>
    /// <param name="findings">The findings to display.</param>
    /// <param name="decimals">The number of decimal places used to format priority scores.</param>
    /// <param name="output">The writer used to display the findings.</param>
    private static void PrintFindingList(IEnumerable<Finding> findings, int decimals, TextWriter output)
    {
        int position = 0;
        foreach (Finding finding in findings)
        {
            position++;
            output.WriteLine($"  {position,2}. {finding.Id,-46} severity {finding.Severity}, "
                + $"priority {Fixed(finding.PriorityScore, decimals)}, affected views {finding.AffectedCount}");
        }

        if (position == 0)
            output.WriteLine("  (none)");
    }

    /// <summary>
    /// Formats a rate to the specified decimal places.
    /// </summary>
    /// <param name="value">The rate to format, if defined.</param>
    /// <param name="decimals">The number of decimal places.</param>
    /// <returns>The formatted rate or the undefined indicator.</returns>
    private static string Rate(double? value, int decimals)
        => value is double rate ? Fixed(rate, decimals) : Undefined;

    /// <summary>
    /// Formats a ratio as a numerator divided by a denominator, followed by its calculated rate.
    /// </summary>
    /// <param name="ratio">The ratio containing the numerator, denominator, and calculated value.</param>
    /// <param name="decimals">The number of decimal places used for the rate.</param>
    /// <returns>The formatted fraction and rate.</returns>
    private static string Fraction(Ratio ratio, int decimals)
        => $"{Number(ratio.Numerator)} / {Number(ratio.Denominator)} = {Rate(ratio.Value, decimals)}";

    /// <summary>
    /// Formats a relative change as a percentage with one decimal place.
    /// </summary>
    /// <param name="change">The relative change to format.</param>
    /// <returns>The formatted percentage, or "undefined" when not available.</returns>
    private static string Percent(double? change)
        => change is double value ? (value * 100).ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + "%" : "undefined";

    /// <summary>
    /// Formats a rate difference as percentage points with one decimal place.
    /// </summary>
    /// <param name="change">The rate difference to format.</param>
    /// <returns>The formatted percentage-point difference, or "undefined" when not available.</returns>
    private static string Points(double? change)
        => change is double value ? (value * 100).ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + " points" : "undefined";

    /// <summary>
    /// Formats a number to a fixed number of decimal places.
    /// </summary>
    /// <param name="value">The number to format.</param>
    /// <param name="decimals">The number of decimal places.</param>
    /// <returns>The formatted number.</returns>
    private static string Fixed(double value, int decimals)
        => Math.Round(value, decimals, MidpointRounding.ToEven).ToString("F" + decimals, CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats a number without unnecessary trailing zeros.
    /// </summary>
    /// <param name="value">The number to format.</param>
    /// <returns>The formatted number.</returns>
    private static string Number(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);

    #endregion

    #endregion
}