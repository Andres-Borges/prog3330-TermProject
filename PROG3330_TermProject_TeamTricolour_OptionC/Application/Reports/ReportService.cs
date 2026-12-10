//++ **Report Service**
// Created by Andres Borges on 2026-12-09
//
// This class builds the findings report from a session and writes it.

using Cca.Application.Import;
using Cca.Application.Services;
using Cca.Domain.Findings;
using Cca.Domain.Import;
using Cca.Domain.Rules.Creation;
using System.Globalization;
using System.Text;

namespace Cca.Application.Reports;

/// <summary>
/// Transforms the active session into a <see cref="ReportDocument"/> and saves it with the injected writer.
/// </summary>
public sealed class ReportService
{
    #region Constant Values...

    /// <summary>
    /// The metric formulas, as they are defined in GUIDE.md.
    /// </summary>
    private static readonly string[] Formulas =
    [
        "engagementRate = (likes + comments + shares) / views, per window (undefined when views = 0)",
        "retention = watchSeconds / (views * durationSeconds), summed per window (undefined when exposure = 0)",
        "viewsChange = (views - baselineViews) / baselineViews (relative change; undefined when baselineViews = 0)",
        "engagementChange = (engagementRate - baselineEngagementRate) / baselineEngagementRate (relative change)",
        "retentionChange = retention - baselineRetention (difference in percentage points)",
        "priorityScore = 100 * max(|viewsChange|, |engagementChange|, 1 - retention); undefined parts count as 0",
        "affectedCount = current-window views",
        "Rates are total numerator / total denominator, never averages of row rates. Thresholds use unrounded values."
    ];

    #endregion

    #region Fields...

    private readonly IReportWriter _writer;
    private readonly IPathResolver _paths;

    #endregion

    #region Constructors...

    public ReportService(IReportWriter writer, IPathResolver paths)
    {
        // Validates parameters...
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(paths);

        _writer = writer;
        _paths = paths;
    }

    #endregion

    #region Methods...

    /// <summary>
    /// Builds the report for <paramref name="session"/> and writes it to the output path specified.
    /// </summary>
    /// <param name="session">The dataset to report on.</param>
    /// <param name="sorterName">The name of the active sorting algorithm.</param>
    /// <param name="rankingName">The name of the active ranking mode.</param>
    /// <param name="path">The output path inputted by the user.</param>
    /// <returns>The result of the report export, including any errors.</returns>
    public ReportWriteResult Export(Session session, string sorterName, string rankingName, string? path)
    {
        ArgumentNullException.ThrowIfNull(session);

        ResolvedPath resolved = _paths.Resolve(path);
        if (resolved.Error is not null || resolved.FullPath is null)
            return ReportWriteResult.Failed(resolved.FullPath ?? path ?? "", resolved.Error ?? "the path couldn't be resolved");

        return _writer.Write(resolved.FullPath, Build(session, sorterName, rankingName));
    }

    /// <summary>
    /// Builds the report document.
    /// </summary>
    /// <remarks>
    /// Creates the report, but does not write it, as that is the responsibility of <see cref="Export(Session, string, string, string?)"/>.
    /// </remarks>
    /// <param name="session">The dataset to report on.</param>
    /// <param name="sorterName">The name of the active sorting algorithm.</param>
    /// <param name="rankingName">The name of the active ranking mode.</param>
    /// <returns>The generated <see cref="ReportDocument">.</returns>
    public ReportDocument Build(Session session, string sorterName, string rankingName)
    {
        // Validates parameters...
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(sorterName);
        ArgumentNullException.ThrowIfNull(rankingName);

        int decimals = session.Configuration.RoundingDecimalPlaces;

        return new ReportDocument("Creator Content Analyzer: Findings Report",
        [
            DatasetSection(session),
            ImportSection(session),
            ConfigurationSection(session, sorterName, rankingName),
            new ReportSection("Metric formulas", [new ReportList(Formulas)]),
            OutcomesSection(session),
            FindingsSection(session, sorterName, rankingName, decimals)
        ]);
    }

    #region Sections...

    /// <summary>
    /// Builds a dataset section.
    /// </summary>
    /// <param name="session">The dataset to report on.</param>
    /// <returns>A <see cref="ReportSection"/> containing dataset metadata.</returns>
    private static ReportSection DatasetSection(Session session)
    {
        DatasetIdentity identity = session.Identity;

        return new ReportSection("Dataset",
        [
            new ReportTable(["Field", "Value"],
            [
                ["Path", identity.Path],
                ["Schema version", identity.SchemaVersion],
                ["Option", identity.Option],
                ["Dataset version", identity.DatasetVersion],
                ["Evaluation time", UtcTimestamp.Format(identity.EvaluationTimeUtc)],
                ["SHA-256", identity.Sha256],
                ["Size (bytes)", identity.SizeBytes.ToString(CultureInfo.InvariantCulture)]
            ])
        ]);
    }

    /// <summary>
    /// Builds a dataset section.
    /// </summary>
    /// <param name="session">The dataset to report on.</param>
    /// <returns>A <see cref="ReportSection"/> containing import summaries and rejected records.</returns>
    private static ReportSection ImportSection(Session session)
    {
        var counts = new List<string>
        {
            $"Load: {session.Import.AcceptedCount} accepted, {session.Import.RejectedCount} rejected"
        };

        for (int i = 0; i < session.Appends.Count; i++)
            counts.Add($"Append {i + 1}: {session.Appends[i].AcceptedCount} accepted, {session.Appends[i].RejectedCount} rejected");

        counts.Add($"Total: {session.AcceptedCount} accepted, {session.RejectedCount} rejected");

        var blocks = new List<ReportBlock> { new ReportList(counts) };

        var rows = new List<string[]>();
        AddRejections(rows, "Load", session.Import);
        for (int i = 0; i < session.Appends.Count; i++)
            AddRejections(rows, $"Append {i + 1}", session.Appends[i]);

        if (rows.Count > 0)
            blocks.Add(new ReportTable(["Import", "Record index", "ID", "Reasons"], rows));

        return new ReportSection("Import", blocks);
    }

    /// <summary>
    /// Builds the configuration section.
    /// </summary>
    /// <param name="session">The dataset to report on.</param>
    /// <param name="sorterName">The name of the active sorting algorithm.</param>
    /// <param name="rankingName">The name of the active ranking mode.</param>
    /// <returns>A <see cref="ReportSection"/> containing configuration settings and rule definitions.</returns>
    private static ReportSection ConfigurationSection(Session session, string sorterName, string rankingName)
    {
        var settings = new List<string>
        {
            $"Baseline window: {Window(session.Configuration.Baseline.StartUtc, session.Configuration.Baseline.EndUtc)}",
            $"Current window: {Window(session.Configuration.Current.StartUtc, session.Configuration.Current.EndUtc)}",
            $"Rounding: {session.Configuration.RoundingDecimalPlaces} decimal places (midpoint to even), for display and priority scores",
            $"Sorting algorithm: {sorterName}"
        };

        settings.Add(session.Configuration.RankingModes.TryGetValue(rankingName, out FindingRanking? ranking) ? $"Ranking mode: {rankingName} ({string.Join(", ", ranking.Keys)})" : $"Ranking mode: {rankingName}");

        var trees = new StringBuilder();
        trees.AppendLine("```text");
        foreach (RuleRootSpec root in session.CheckedConfiguration.RuleTrees)
        {
            trees.AppendLine($"{root.Id} (severity {root.Severity})");
            AppendNode(trees, root.Tree, depth: 1);
        }
        trees.Append("```");

        return new ReportSection("Configuration",
        [
            new ReportList(settings),
            new ReportParagraph("Rule trees, with their thresholds:"),
            new ReportParagraph(trees.ToString())
        ]);
    }

    /// <summary>
    /// Builds the outcomes section.
    /// </summary>
    /// <param name="session">The dataset to report on.</param>
    /// <returns>A <see cref="ReportSection"/> containing rule outcomes, or a message when the analysis is empty.</returns>
    private static ReportSection OutcomesSection(Session session)
    {
        AnalysisResult analysis = session.Analysis;

        if (analysis.IsEmpty)
            return new ReportSection("Rule outcomes", [new ReportParagraph(AnalysisResult.EmptyMessage)]);

        var rows = new List<string[]>();
        foreach (RootOutcome outcome in analysis.Outcomes)
            rows.Add([outcome.GroupKey, outcome.Root.Id, outcome.Result.Outcome.ToString()]);

        return new ReportSection("Rule outcomes",
        [
            new ReportParagraph($"{analysis.Outcomes.Count} outcomes for {analysis.Groups.Count} groups; "
                + $"{analysis.InsufficientCount} with insufficient data."),
            new ReportTable(["Group", "Rule", "Outcome"], rows)
        ]);
    }

    /// <summary>
    /// Builds the findings section.
    /// </summary>
    /// <param name="session">The dataset to report on.</param>
    /// <param name="sorterName">The name of the active sorting algorithm.</param>
    /// <param name="rankingName">The name of the active ranking mode.</param>
    /// <param name="decimals">The number of decimal places used to format priority scores.</param>
    /// <returns>A <see cref="ReportSection"/> containing findings and their supporting information, or a message when no findings exist.</returns>
    private static ReportSection FindingsSection(Session session, string sorterName, string rankingName, int decimals)
    {
        var rows = new List<string[]>();
        int position = 0;

        foreach (Finding finding in session.Findings)
        {
            position++;
            rows.Add(
            [
                position.ToString(CultureInfo.InvariantCulture),
                finding.Id,
                finding.Severity.ToString(CultureInfo.InvariantCulture),
                Math.Round(finding.PriorityScore, decimals, MidpointRounding.ToEven).ToString("F" + decimals, CultureInfo.InvariantCulture),
                finding.AffectedCount.ToString(CultureInfo.InvariantCulture),
                string.Join(", ", finding.SupportingRecordIds),
                finding.Explanation
            ]);
        }

        if (rows.Count == 0)
            return new ReportSection("Findings", [new ReportParagraph("No findings: empty or insufficient data.")]);

        return new ReportSection("Findings",
        [
            new ReportParagraph($"{rows.Count} findings, sorted by {sorterName} with the {rankingName} ranking."),
            new ReportTable(["#", "Finding", "Severity", "Priority", "Affected views", "Supporting record IDs", "Explanation"], rows)
        ]);
    }

    #endregion

    #region Helpers...

    /// <summary>
    /// Adds rejected records to the output rows.
    /// </summary>
    /// <param name="rows">The rows to add to.</param>
    /// <param name="label">The label that identifies the import.</param>
    /// <param name="report">The import report containing rejected records.</param>
    private static void AddRejections(List<string[]> rows, string label, ImportReport report)
    {
        foreach (Rejection rejection in report.Rejections)
        {
            rows.Add(
            [
                label,
                rejection.RecordIndex.ToString(CultureInfo.InvariantCulture),
                rejection.RecordId?.ToString(CultureInfo.InvariantCulture) ?? "(none)",
                string.Join("; ", rejection.Reasons)
            ]);
        }
    }

    /// <summary>
    /// Appends a rule node and its descendants to a formatted text.
    /// </summary>
    /// <param name="text">The string builder used to construct the text.</param>
    /// <param name="node">The rule node to append.</param>
    /// <param name="depth">The nesting depth used to determine indentation.</param>
    private static void AppendNode(StringBuilder text, RuleNodeSpec node, int depth)
    {
        string indent = new(' ', depth * 2);

        switch (node)
        {
            case GroupRuleSpec group:
                text.Append(indent).AppendLine(group.Type);
                foreach (RuleNodeSpec child in group.Children)
                    AppendNode(text, child, depth + 1);
                break;

            case LeafRuleSpec leaf:
                text.Append(indent).AppendLine($"{leaf.Type}: {leaf.Metric} {leaf.Operator} "
                    + leaf.Threshold.ToString("0.######", CultureInfo.InvariantCulture));
                break;
        }
    }

    /// <summary>
    /// Formats a time window using UTC timestamps.
    /// </summary>
    /// <remarks>
    /// This method uses an inclusive start and exclusive end implementation.
    /// </remarks>
    /// <param name="startUtc">The start of the time window (inclusive).</param>
    /// <param name="endUtc">The end of the time window (exclusive).</param>
    /// <returns>The formatted time window.</returns>
    private static string Window(DateTime startUtc, DateTime endUtc)
        => $"[{UtcTimestamp.Format(startUtc)}, {UtcTimestamp.Format(endUtc)}) (start included, end excluded)";

    #endregion

    #endregion
}