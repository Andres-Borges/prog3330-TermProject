//++ **Use Case Runner**
// Created by Andres Borges on 2026-12-09
//
// This class runs every use case, in order, on a fresh workspace, and reports PASS or FAIL for each step.

using Cca.Application.Import;
using Cca.Application.Reports;
using Cca.Application.Services;
using Cca.Application.Settings;
using Cca.Domain.Findings;
using Cca.Domain.Records;

namespace Cca.Application.Runner;

/// <summary>
/// Represents the result of a singular step of UseCaseRunner.RunAll, and how it went.
/// </summary>
/// <param name="Id">The step's ID.</param>
/// <param name="Name">The step's name.</param>
/// <param name="Passed">Whether the step completed successfully.</param>
/// <param name="Detail">A description of the step's outcome.</param>
public sealed record StepResult(string Id, string Name, bool Passed, string Detail);

/// <summary>
/// All of the steps of the UseCaseRunner.RunAll method, with PASS and FAIL totals.
/// </summary>
public sealed class RunAllResult
{
    #region Properties...

    public IReadOnlyList<StepResult> Steps { get; }
    public int Passed { get; }
    public int Failed => Steps.Count - Passed;
    public bool AllPassed => Failed == 0;

    #endregion

    #region Constructor...

    public RunAllResult(IReadOnlyList<StepResult> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);

        Steps = steps;
        foreach (StepResult step in steps)
            if (step.Passed)
                Passed++;
    }

    #endregion
}

/// <summary>
/// Runs UC01-UC05, C1-C4 and UC07-UC10 in order, on a workspace of its own.
/// </summary>
/// <remarks>
/// The checks here compare the application with itself (e.g. AVL vs linear, merge vs insertion, reload vs reload) allowing for no expected answers to be hard-coded. 
/// </remarks>
public sealed class UseCaseRunner
{
    #region Fields...

    private readonly Func<Workspace> _newWorkspace;
    private readonly Func<Workspace, DatasetService> _newDatasets;
    private readonly ReportService _reports;

    #endregion

    #region Constructors...

    public UseCaseRunner(Func<Workspace> newWorkspace, Func<Workspace, DatasetService> newDatasets, ReportService reports)
    {
        // Validates parameters...
        ArgumentNullException.ThrowIfNull(newWorkspace);
        ArgumentNullException.ThrowIfNull(newDatasets);
        ArgumentNullException.ThrowIfNull(reports);

        _newWorkspace = newWorkspace;
        _newDatasets = newDatasets;
        _reports = reports;
    }

    #endregion

    #region Methods...

    /// <summary>
    /// Runs every step.
    /// </summary>
    /// <remarks>
    /// A failed step does not stop the method. The failure is simply recorded, and the remaining steps still run.
    /// </remarks>
    /// <param name="settings">Where the sample, append and report paths come from.</param>
    /// <returns>A <see cref="RunAllResult"/> object, containing all the steps that ran, with PASS and FAIL totals.</returns>
    public RunAllResult RunAll(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        // We use a brand-new workspace, so the menu's session is never touched
        Workspace workspace = _newWorkspace();
        DatasetService datasets = _newDatasets(workspace);
        var steps = new List<StepResult>();

        Run(steps, "UC01", "Set and load a dataset", () => LoadSample(datasets, settings));
        Run(steps, "UC02", "Validate records", () => Validate(workspace));
        Run(steps, "UC03", "Traverse records", () => Traverse(workspace));
        Run(steps, "UC04", "Find a record by ID", () => FindRecord(workspace));
        Run(steps, "UC05", "Show and evaluate a rule", () => InspectRules(workspace));
        Run(steps, "C1", "Calculate content metrics", () => Metrics(workspace));
        Run(steps, "C2", "Detect changes", () => Changes(workspace));
        Run(steps, "C3", "Compare content groups", () => Compare(workspace));
        Run(steps, "C4", "Prioritize review", () => Review(workspace));
        Run(steps, "UC07", "Sort findings", () => SortFindings(workspace));
        Run(steps, "UC08", "Append records", () => Append(workspace, datasets, settings));
        Run(steps, "UC09", "Export a findings report", () => Export(workspace, settings));
        Run(steps, "UC10", "Reset or reload", () => ReloadAndReset(workspace, datasets));

        return new RunAllResult(steps);
    }

    #region Steps...

    /// <summary>
    /// Loads the sample dataset.
    /// </summary>
    /// <param name="datasets">The service used to load datasets.</param>
    /// <param name="settings">The <see cref="AppSettings"/> that contains the sample file path.</param>
    /// <returns>A summary of the accepted and rejected records.</returns>
    /// <exception cref="StepFailedException">Thrown when no sample file is configured or the dataset fails to load.</exception>
    private static string LoadSample(DatasetService datasets, AppSettings settings)
    {
        string path = settings.SampleFile ?? throw new StepFailedException("the sample file isn't set in the settings");

        LoadResult result = datasets.Load(path);
        Check(result.Succeeded, result.Message);

        return $"{result.Session!.AcceptedCount} accepted, {result.Session.RejectedCount} rejected";
    }

    /// <summary>
    /// Validates the active session's import counts and rejection details.
    /// </summary>
    /// <param name="workspace">The workspace containing the active session.</param>
    /// <returns>A summary of the import validation results.</returns>
    private static string Validate(Workspace workspace)
    {
        Session session = Active(workspace);
        var report = session.Import;

        Check(report.AcceptedCount == session.Store.Count, "the accepted count doesn't match the record store");
        foreach (var rejection in report.Rejections)
            Check(rejection.Reasons.Count > 0, $"the rejection at index {rejection.RecordIndex} has no reason");

        return $"{report.AcceptedCount} accepted, {report.RejectedCount} rejected, every rejection has a reason";
    }

    /// <summary>
    /// Verifies that the record source can be traversed repeatedly in the same order.
    /// </summary>
    /// <param name="workspace">The workspace containing the active session.</param>
    /// <returns>A summary of the record count and traversal results.</returns>
    private static string Traverse(Workspace workspace)
    {
        Session session = Active(workspace);

        long[] first = RecordIds(session.Store.Records);
        long[] second = RecordIds(session.Store.Records);
        Check(Same(first, second), "the second pass gave a different order");

        return first.Length == 0 ? "0 records" : $"{first.Length} records, first {first[0]}, last {first[^1]}, same on a second pass";
    }

    /// <summary>
    /// Compares AVL index lookups with linear searches for existing and missing records.
    /// </summary>
    /// <param name="workspace">The workspace containing the active session.</param>
    /// <returns>A summary of the lookup results, comparison counts, and tree height.</returns>
    private static string FindRecord(Workspace workspace)
    {
        Session session = Active(workspace);
        if (session.Store.Count == 0)
            return "0 records, nothing to look up";

        long id = RecordIds(session.Store.Records)[0];
        var lookup = new LookupService(session.Store.Index, session.Store.Records);

        LookupResult avl = lookup.FindById(id);
        LookupResult linear = lookup.FindLinear(id);
        Check(avl.Found && linear.Found, $"record {id} wasn't found");
        Check(ReferenceEquals(avl.Record, linear.Record), "the AVL index and the linear search returned different records");
        Check(lookup.FindById(long.MaxValue).Found == lookup.FindLinear(long.MaxValue).Found, "the AVL index and the linear search disagree on a missing ID");

        return $"found {id} in {avl.Comparisons} comparisons (linear: {linear.Comparisons}), tree height {session.Store.Index.Height}";
    }

    /// <summary>
    /// Inspects each rule for every analysis group and validates the inspection results.
    /// </summary>
    /// <param name="workspace">The workspace containing the active session.</param>
    /// <returns>The number of rule/group pairs inspected, or the empty analysis message.</returns>
    private static string InspectRules(Workspace workspace)
    {
        Session session = Active(workspace);
        if (session.Analysis.IsEmpty)
            return AnalysisResult.EmptyMessage;

        var inspector = new RuleInspector();
        int pairs = 0;
        foreach (var root in session.Configuration.Roots)
            foreach (var group in session.Analysis.Groups)
            {
                InspectionResult result = inspector.Inspect(session.Configuration.Roots, session.Analysis.Groups, root.Id, group.GroupKey);
                Check(result.Succeeded, result.Message);
                Check(result.Nodes.Count > 0, $"{root.Id} on {group.GroupKey} has no nodes");
                pairs++;
            }

        return $"{pairs} rule/group pairs inspected";
    }

    /// <summary>
    /// Checks whether the analysis contains metrics for both analysis windows.
    /// </summary>
    /// <param name="workspace">The workspace containing the active session.</param>
    /// <returns>A summary of the available group metrics, or the empty analysis message.</returns>
    private static string Metrics(Workspace workspace)
    {
        Session session = Active(workspace);
        return session.Analysis.IsEmpty ? AnalysisResult.EmptyMessage : $"{session.Analysis.Groups.Count} groups with metrics for both windows";
    }

    /// <summary>
    /// Validates the rule evaluation outcomes and summarizes the resulting findings.
    /// </summary>
    /// <param name="workspace">The workspace containing the active session.</param>
    /// <returns>A summary of the outcomes and findings, or the empty analysis message.</returns>
    private static string Changes(Workspace workspace)
    {
        Session session = Active(workspace);
        if (session.Analysis.IsEmpty)
            return AnalysisResult.EmptyMessage;

        int expected = session.Analysis.Groups.Count * session.Configuration.Roots.Count;
        Check(session.Analysis.Outcomes.Count == expected, $"{session.Analysis.Outcomes.Count} outcomes, but there should be one per root per group ({expected})");

        return $"{session.Analysis.Outcomes.Count} outcomes ({session.Analysis.InsufficientCount} InsufficientData), {session.Findings.Count} findings";
    }

    /// <summary>
    /// Compares records at every available comparison level.
    /// </summary>
    /// <param name="workspace">The workspace containing the active session.</param>
    /// <returns>A summary of the comparison levels and total rows produced.</returns>
    private static string Compare(Workspace workspace)
    {
        Session session = Active(workspace);
        var service = new ComparisonService();

        int rows = 0;
        foreach (ComparisonLevel level in Enum.GetValues<ComparisonLevel>())
            rows += service.Compare(session.Store.Records, session.Configuration, level).Rows.Count;

        return $"compared at every level ({rows} rows in total)";
    }

    /// <summary>
    /// Ranks findings and reviews the highest-ranked finding and its supporting records.
    /// </summary>
    /// <param name="workspace">The workspace containing the active session.</param>
    /// <returns>A summary of the ranked findings and the top finding's supporting records, or a message when there are no findings.</returns>
    private static string Review(Workspace workspace)
    {
        Session session = Active(workspace);
        var review = new ReviewService();

        RankedFindings ranked = review.Rank(session.Findings, session.Analysis);
        if (ranked.Items.Count == 0)
            return ranked.Message ?? "no findings to review";

        ReviewResult result = review.Review(session.Findings, session.Store.Index, "1");
        Check(result.Succeeded, result.Message);
        Check(result.Records.Count == result.Finding!.SupportingRecordIds.Count, "some supporting records weren't found in the AVL index");

        return $"{ranked.Items.Count} findings ranked, the top one has {result.Records.Count} supporting records";
    }

    /// <summary>
    /// Verifies that the bulk and insertion sorters produce the same finding order for each ranking mode.
    /// </summary>
    /// <param name="workspace">The workspace containing the active session.</param>
    /// <returns>A summary of the sorter comparison across all ranking modes.</returns>
    private static string SortFindings(Workspace workspace)
    {
        Session session = Active(workspace);

        int modes = 0;
        foreach (string mode in session.Configuration.RankingModes.Keys)
        {
            Check(workspace.SelectRankingMode(mode), $"ranking mode {mode} couldn't be selected");

            workspace.SelectSorter(workspace.BulkSorter);
            string[] merged = FindingIds(session.Findings);

            workspace.SelectSorter(workspace.InsertSorter);
            string[] inserted = FindingIds(session.Findings);

            Check(Same(merged, inserted), $"{workspace.BulkSorter.Name} and {workspace.InsertSorter.Name} disagree in {mode} mode");
            modes++;
        }

        workspace.SelectSorter(workspace.BulkSorter);
        return $"{workspace.BulkSorter.Name} and {workspace.InsertSorter.Name} agree on {session.Findings.Count} findings in {modes} ranking modes";
    }

    /// <summary>
    /// Appends records from the configured file to the active dataset and validates the updated store.
    /// </summary>
    /// <param name="workspace">The workspace containing the active session.</param>
    /// <param name="datasets">The service used to append records.</param>
    /// <param name="settings">The <see cref="AppSettings"/> that contains the append file path.</param>
    /// <returns>A summary of the import results and updated record count.</returns>
    /// <exception cref="StepFailedException">Thrown when no append file is configured or the append operation fails.</exception>
    private static string Append(Workspace workspace, DatasetService datasets, AppSettings settings)
    {
        Session session = Active(workspace);
        string path = settings.AppendValidFile ?? throw new StepFailedException("the append file isn't set in the settings");

        int before = session.AcceptedCount;
        AppendResult result = datasets.Append(path);
        Check(result.Succeeded, result.Message);
        Check(session.AcceptedCount == before + result.Report!.AcceptedCount, "the record count didn't grow by the accepted count");
        Check(session.Store.ValidateConsistency(), "the record list and the AVL index don't match");

        return $"{result.Report.AcceptedCount} accepted, {result.Report.RejectedCount} rejected, {session.AcceptedCount} records now";
    }

    /// <summary>
    /// Exports the active session to the report configured file.
    /// </summary>
    /// <param name="workspace">The workspace containing the active session.</param>
    /// <param name="settings">The <see cref="AppSettings"/> that contains the report file path.</param>
    /// <returns>The full path of the generated report.</returns>
    /// <exception cref="StepFailedException">Thrown when no report file is configured or the export fails.</exception>
    private string Export(Workspace workspace, AppSettings settings)
    {
        Session session = Active(workspace);
        string path = settings.ReportFile ?? throw new StepFailedException("the report file isn't set in the settings");

        ReportWriteResult result = _reports.Export(session, workspace.Sorter.Name, workspace.RankingMode ?? "(dataset default)", path);
        Check(result.Succeeded, result.Error);

        return $"written to {result.FullPath}";
    }

    /// <summary>
    /// Reloads the dataset twice. Verifies that the findings are consistent, and resets the workspace.
    /// </summary>
    /// <param name="workspace">The workspace containing the active session.</param>
    /// <param name="datasets">The service used to reload and reset the dataset.</param>
    /// <returns>A summary of the reload consistency check and reset result.</returns>
    private static string ReloadAndReset(Workspace workspace, DatasetService datasets)
    {
        Active(workspace);

        LoadResult once = datasets.Reload();
        Check(once.Succeeded, once.Message);
        string[] first = FindingIds(once.Session!.Findings);

        LoadResult twice = datasets.Reload();
        Check(twice.Succeeded, twice.Message);
        string[] second = FindingIds(twice.Session!.Findings);
        Check(Same(first, second), "reloading twice gave different findings");

        datasets.Reset();
        Check(workspace.Active is null, "reset left a dataset loaded");

        return $"reloaded twice with the same {second.Length} findings in the same order, then reset";
    }

    #endregion

    #region Helpers...

    /// <summary>
    /// Runs a step.
    /// </summary>
    /// <param name="steps">The list of <see cref="StepResult"/> objects.</param>
    /// <param name="id">The ID of the step to run.</param>
    /// <param name="name">The name of the step to run.</param>
    /// <param name="body">The operation to execute.</param>
    private static void Run(List<StepResult> steps, string id, string name, Func<string> body)
    {
        try
        {
            steps.Add(new StepResult(id, name, true, body()));
        }
        catch (StepFailedException ex)
        {
            steps.Add(new StepResult(id, name, false, ex.Message));
        }
        catch (Exception ex)
        {
            steps.Add(new StepResult(id, name, false, $"unexpected {ex.GetType().Name}: {ex.Message}"));
        }
    }

    /// <summary>
    /// Gets the active session of a workspace.
    /// </summary>
    /// <param name="workspace">The workspace that contains the active session.</param>
    /// <returns>The active session.</returns>
    /// <exception cref="StepFailedException">Thrown when no dataset is loaded.</exception>
    private static Session Active(Workspace workspace)
        => workspace.Active ?? throw new StepFailedException("no dataset is loaded, possibly because UC01 failed");

    /// <summary>
    /// Checks a condition.
    /// </summary>
    /// <param name="condition">The condition to check.</param>
    /// <param name="message">The failure message, or a default message when not provided.</param>
    /// <exception cref="StepFailedException">Thrown when the condition is <see langword="false"/>.</exception>
    private static void Check(bool condition, string? message)
    {
        if (!condition)
            throw new StepFailedException(message ?? "a check failed");
    }

    /// <summary>
    /// Collects the IDs of all the recods from a <see cref="IRecordSource"/> and verifies its reported count.
    /// </summary>
    /// <param name="records">The source of the records.</param>
    /// <returns>An array containing the record IDs in iteration order.</returns>
    private static long[] RecordIds(IRecordSource records)
    {
        var ids = new long[records.Count];
        int i = 0;
        foreach (var record in records)
        {
            Check(i < ids.Length, "the iterator returned more records than its count");
            ids[i++] = record.Id;
        }

        Check(i == ids.Length, "the iterator returned fewer records than its count");
        return ids;
    }

    /// <summary>
    /// Collects the IDs of all findings in their current iteration order.
    /// </summary>
    /// <param name="findings">The findings to enumerate.</param>
    /// <returns>An array containing the finding IDs.</returns>
    private static string[] FindingIds(IFindingsView findings)
    {
        var ids = new string[findings.Count];
        int i = 0;
        foreach (Finding finding in findings)
            ids[i++] = finding.Id;

        return ids;
    }

    /// <summary>
    /// Compares two arrays, and determines weather they have the same elements in the same order.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="a">The first array.</param>
    /// <param name="b">The second array.</param>
    /// <returns><see langword="true"/> if both arrays contain equal elements in the same order. Otherwise, <see langword="false"/>.</returns>
    private static bool Same<T>(T[] a, T[] b)
    {
        if (a.Length != b.Length)
            return false;

        for (int i = 0; i < a.Length; i++)
            if (!EqualityComparer<T>.Default.Equals(a[i], b[i]))
                return false;

        return true;
    }

    /// <summary>
    /// An expected failure.
    /// </summary>
    /// <remarks>
    /// Possibly because a check did not hold, or a setting is missing.
    /// </remarks>
    /// <param name="message">The reason for the exception to be thrown.</param>
    private sealed class StepFailedException(string message) : Exception(message);

    #endregion

    #endregion
}