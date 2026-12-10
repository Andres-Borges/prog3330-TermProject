//++ **Experiment Service**
// Created by Andres Borges on 2026-12-09
//
// This class runs the scalability experiment, which includes AVL vs linear lookup, merge vs insertion sort, and single updates.

using Cca.Application.Import;
using Cca.Application.Reports;
using Cca.Application.Services;
using Cca.Application.Settings;
using Cca.Domain.Findings;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Cca.Application.Experiment;


/// <summary>
/// The experiment's report, how many problems it found, and where it was written.
/// </summary>
public sealed class ExperimentResult
{
    #region Properties...

    public ReportDocument Document { get; }
    public int Problems { get; }
    public ReportWriteResult Written { get; }
    public bool Succeeded => Problems == 0 && Written.Succeeded;

    #endregion

    #region Constructors...

    public ExperimentResult(ReportDocument document, int problems, ReportWriteResult written)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(written);

        Document = document;
        Problems = problems;
        Written = written;
    }

    #endregion
}

/// <summary>
/// Runs the scalability experiment.
/// </summary>
/// <remarks>
/// A missing file, an exception or a wrong result is shown in its row and counted as a problem, but do not stop the rest of the experiment to still run.
/// </remarks>
public sealed class ExperimentService
{
    #region Constant Values...

    /// <summary>
    /// The ranking mode for the single updates.
    /// </summary>
    private const string UpdatesRankingMode = "severity";

    /// <summary>
    /// The build configuration currently being used.
    /// </summary>
    /// <remarks>
    /// Let's the user know that Debug builds may take more time if Debug is selected.
    /// </remarks>
#if DEBUG
    private const string BuildConfiguration = "Debug (may take more time than a release build)";
#else
    private const string BuildConfiguration = "Release";
#endif

    #endregion

    #region Fields...

    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    private readonly Func<Workspace> _newWorkspace;
    private readonly Func<Workspace, DatasetService> _newDatasets;
    private readonly IExperimentReader _reader;
    private readonly IReportWriter _writer;
    private readonly IPathResolver _paths;

    // Experiment headers divided by their section
    private static readonly string[] LookupHeaders = ["Size", "Order", "Algorithm", "Records", "Load ms", "Height", "Comparisons", "Found as expected", "Median (microseconds)"];
    private static readonly string[] SortHeaders = ["Size", "Ranking", "Algorithm", "Findings", "Comparisons", "Moves", "Matches expected order", "Median ms"];
    private static readonly string[] UpdateHeaders = ["Step", "Expected first", "Actual first", "Comparisons", "Moves", "Result"];
    
    #endregion

    #region Constructors...

    public ExperimentService(Func<Workspace> newWorkspace, Func<Workspace, DatasetService> newDatasets, IExperimentReader reader, IReportWriter writer, IPathResolver paths)
    {
        // Validates parameters...
        ArgumentNullException.ThrowIfNull(newWorkspace);
        ArgumentNullException.ThrowIfNull(newDatasets);
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(paths);

        _newWorkspace = newWorkspace;
        _newDatasets = newDatasets;
        _reader = reader;
        _writer = writer;
        _paths = paths;
    }

    #endregion

    #region Methods...

    /// <summary>
    /// Runs every part of the experiment, then writes the report to <c>output.experimentFile</c>.
    /// </summary>
    /// <param name="settings">The <see cref="AppSettings"/> that contains all values from cca.settings.json.</param>
    /// <returns>A <see cref="ExperimentResult"/> object, containing the experiment's report, how many problems it found, and where it was written.</returns>
    public ExperimentResult Run(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        ExperimentSettings ex = settings.Experiment;
        List<string[]> lookupRows = new();
        List<string[]> sortRows = new();
        List<string[]> updateRows = new();
        List<string> notes = new();

        int problems = RunLookups(ex, lookupRows, notes);

        // Runs the million entries test (if available)
        List<string> million = new();
        problems += RunMillion(ex, lookupRows, million, notes);

        // The ranking modes are supplied in configuration
        IReadOnlyDictionary<string, FindingRanking>? modes = LoadRankingModes(settings.SampleFile, notes);
        if (modes is null)
            problems++;
        else
        {
            problems += RunSorting(ex, modes, sortRows);
            problems += RunUpdates(ex, modes, updateRows, notes);
        }

        ReportDocument document = Build(ex, lookupRows, sortRows, updateRows, million, notes);

        ReportWriteResult written;
        ResolvedPath resolved = _paths.Resolve(settings.ExperimentFile);
        if (settings.ExperimentFile is null)
            written = ReportWriteResult.Failed("", "output.experimentFile isn't set in the settings");
        else if (resolved.Error is not null || resolved.FullPath is null)
            written = ReportWriteResult.Failed(settings.ExperimentFile, resolved.Error ?? "the path couldn't be resolved");
        else
            written = _writer.Write(resolved.FullPath, document);

        return new ExperimentResult(document, problems, written);
    }

    #region Lookup...

    /// <summary>
    /// Runs the lookup experiment across the configured dataset sizes and insertion orders.
    /// </summary>
    /// <remarks>
    /// Compares AVL and linear search performance.
    /// </remarks>
    /// <param name="ex">The experiment settings containing dataset sizes, insertion orders, and file paths.</param>
    /// <param name="rows">The list containing the lookup experiment results.</param>
    /// <param name="notes">The list that records why the lookup experiment was skipped.</param>
    /// <returns>The number of problems encountered while running the experiment.</returns>
    private int RunLookups(ExperimentSettings ex, List<string[]> rows, List<string> notes)
    {
        IReadOnlyDictionary<int, LookupQuerySet> queries;
        try
        {
            queries = _reader.ReadLookupQueries(Required(ex.LookupQueriesFile, "experiment.lookupQueries"));
        }
        catch (Exception e)
        {
            notes.Add($"Lookup skipped, the queries file couldn't be read: {Describe(e)}");
            return 1;
        }

        int problems = 0;
        foreach (int size in ex.Sizes)
        {
            foreach (string order in ex.InsertionOrders)
            {
                string sizeText = Number(size);
                if (!queries.TryGetValue(size, out LookupQuerySet? set))
                {
                    rows.Add(Pad(LookupHeaders.Length, sizeText, order, "no queries for this size"));
                    problems++;
                    continue;
                }

                try
                {
                    // Each file gets its own workspace.
                    // This is because the scale files reuse IDs 1..N. By giving each its own workspace, we ensure that they never clash and mix with each other
                    DatasetService datasets = _newDatasets(_newWorkspace());

                    long started = Stopwatch.GetTimestamp();
                    LoadResult load = datasets.Load(Required(ex.ScaleFile(size, order), "experiment.scaleFilePattern"));
                    TimeSpan loadTime = Stopwatch.GetElapsedTime(started);

                    if (!load.Succeeded)
                    {
                        string status = load.Failure is ImportFailure.FileNotFound ? "missing" : "error";
                        rows.Add(Pad(LookupHeaders.Length, sizeText, order, $"{status}: {load.Message}"));
                        problems++;
                        continue;
                    }

                    Session session = load.Session!;
                    var lookup = new LookupService(session.Store.Index, session.Store.Records);
                    string records = Number(session.AcceptedCount);
                    string loadMs = Milliseconds(loadTime);

                    problems += LookupRow(rows, ex, set, lookup.FindById, [sizeText, order, "AVL", records, loadMs, Number(session.Store.Index.Height)]);
                    problems += LookupRow(rows, ex, set, lookup.FindLinear, [sizeText, order, "Linear", records, loadMs, "-"]);
                }
                catch (Exception e)
                {
                    rows.Add(Pad(LookupHeaders.Length, sizeText, order, Describe(e)));
                    problems++;
                }
            }
        }

        return problems;
    }

    /// <summary>
    /// Evaluates and benchmarks a lookup algorithm against the expected results for a set of queries.
    /// </summary>
    /// <param name="rows">The list containing the lookup experiment results.</param>
    /// <param name="ex">The experiment settings controlling the warm-up and measured runs.</param>
    /// <param name="set">The lookup queries and their expected found/not-found results.</param>
    /// <param name="find">The lookup operation to evaluate and benchmark.</param>
    /// <param name="start">The initial result columns identifying the dataset and lookup algorithm.</param>
    /// <returns>1 if any query result differs from its expected result. Otherwise, 0.</returns>
    private static int LookupRow(List<string[]> rows, ExperimentSettings ex, LookupQuerySet set, Func<long, LookupResult> find, string[] start)
    {
        long comparisons = 0;
        int asExpected = 0;
        for (int i = 0; i < set.Queries.Length; i++)
        {
            LookupResult result = find(set.Queries[i]);
            comparisons += result.Comparisons;
            if (result.Found == set.ExpectedFound[i])
                asExpected++;
        }

        TimeSpan median = Median(ex, () =>
        {
            long started = Stopwatch.GetTimestamp();
            foreach (long id in set.Queries)
                find(id);
            return Stopwatch.GetElapsedTime(started);
        });

        bool ok = asExpected == set.Queries.Length;
        rows.Add([.. start, Number(comparisons), $"{asExpected}/{set.Queries.Length}{(ok ? "" : " NO")}", Microseconds(median)]);
        return ok ? 0 : 1;
    }

    /// <summary>
    /// Loads the one-million-record file once, records the time and memory, then runs the same AVL and linear lookups.
    /// </summary>
    /// <remarks>
    /// The dataset file is too large to include in the GitHub repo. If it is missing, the test is skipped and a note is added instead of counting it as a problem.
    /// </remarks>
    /// <param name="ex">The experiment settings containing the dataset and lookup query file paths.</param>
    /// <param name="rows">The collection used to store the lookup results.</param>
    /// <param name="million">The collection used to record dataset size, load time, and memory usage details.</param>
    /// <param name="notes">The list used to record why the experiment was skipped.</param>
    /// <returns>The number of problems encountered while running the experiment.</returns>
    private int RunMillion(ExperimentSettings ex, List<string[]> rows, List<string> million, List<string> notes)
    {
        if (ex.MillionFile is null)
            return 0; // Million file is missing, nothing to run

        IReadOnlyDictionary<int, LookupQuerySet> queries;
        try
        {
            queries = _reader.ReadLookupQueries(Required(ex.LookupQueriesFile, "experiment.lookupQueries"));
        }
        catch (Exception e)
        {
            notes.Add($"Million-record test skipped, the queries file couldn't be read: {Describe(e)}");
            return 1;
        }

        try
        {
            DatasetService datasets = _newDatasets(_newWorkspace());

            long memoryBefore = GC.GetTotalMemory(forceFullCollection: true);
            long started = Stopwatch.GetTimestamp();
            LoadResult load = datasets.Load(ex.MillionFile);
            TimeSpan loadTime = Stopwatch.GetElapsedTime(started);

            if (load.Failure is ImportFailure.FileNotFound)
            {
                million.Add($"Skipped: {ex.MillionFile} isn't there.");
                return 0;
            }

            if (!load.Succeeded)
            {
                rows.Add(Pad(LookupHeaders.Length, "1,000,000", "shuffled", $"error: {load.Message}"));
                return 1;
            }

            Session session = load.Session!;
            long memoryAfter = GC.GetTotalMemory(forceFullCollection: true);
            long peak = Process.GetCurrentProcess().PeakWorkingSet64;

            million.Add($"File: {ex.MillionFile}");
            million.Add($"Records: {Number(session.AcceptedCount)} accepted, {Number(session.RejectedCount)} rejected");
            million.Add($"Load, validation and analysis: {(loadTime.TotalSeconds).ToString("0.0", Invariant)} s");
            million.Add($"Managed memory: {Megabytes(memoryBefore)} before the load, {Megabytes(memoryAfter)} after (records, list, AVL index and analysis)");
            million.Add($"Peak working set of the process: {Megabytes(peak)}");

            int size = session.Import.TotalCount;
            if (!queries.TryGetValue(size, out LookupQuerySet? set))
            {
                rows.Add(Pad(LookupHeaders.Length, Number(size), "shuffled", "no queries for this size"));
                return 1;
            }

            var lookup = new LookupService(session.Store.Index, session.Store.Records);
            string sizeText = Number(size);
            string records = Number(session.AcceptedCount);
            string loadMs = Milliseconds(loadTime);

            return LookupRow(rows, ex, set, lookup.FindById, [sizeText, "shuffled", "AVL", records, loadMs, Number(session.Store.Index.Height)])
                 + LookupRow(rows, ex, set, lookup.FindLinear, [sizeText, "shuffled", "Linear", records, loadMs, "-"]);
        }
        catch (Exception e)
        {
            rows.Add(Pad(LookupHeaders.Length, "1,000,000", "shuffled", Describe(e)));
            return 1;
        }
    }

    #endregion

    #region Sorting...

    /// <summary>
    /// Benchmarks the bulk and insertion sorters across the configured dataset sizes and ranking modes.
    /// </summary>
    /// <param name="ex">The experiment settings containing dataset sizes, file paths, and run counts.</param>
    /// <param name="modes">The ranking modes used to sort and evaluate the findings.</param>
    /// <param name="rows">The list containing the sorting results.</param>
    /// <returns>The number of problems encountered while running the experiment.</returns>
    private int RunSorting(ExperimentSettings ex, IReadOnlyDictionary<string, FindingRanking> modes, List<string[]> rows)
    {
        Workspace workspace = _newWorkspace();
        FindingSorter[] sorters = [workspace.BulkSorter, workspace.InsertSorter];

        int problems = 0;
        foreach (int size in ex.Sizes)
        {
            string sizeText = Number(size);
            Finding[] findings;
            IReadOnlyDictionary<string, string[]> expected;
            try
            {
                findings = _reader.ReadFindings(Required(ex.SortingFile(size), "experiment.sortingFilePattern"));
                expected = _reader.ReadExpectedOrder(Required(ex.ExpectedOrderFile(size), "experiment.expectedOrderPattern"));
            }
            catch (Exception e)
            {
                rows.Add(Pad(SortHeaders.Length, sizeText, "-", Describe(e)));
                problems++;
                continue;
            }

            foreach ((string mode, FindingRanking ranking) in modes)
            {
                foreach (FindingSorter sorter in sorters)
                {
                    try
                    {
                        // Each run sorts a fresh copy so previous sorting operations don't affect the measurements that come after.
                        Finding[] copy = [];
                        SortResult last = null!;
                        TimeSpan median = Median(ex, () =>
                        {
                            copy = [.. findings];
                            last = sorter.Sort(copy, copy.Length, ranking);
                            return last.Elapsed;
                        });

                        string match = expected.TryGetValue(mode, out string[]? order) ? (SameOrder(copy, order) ? "yes" : "NO") : "no expected order";
                        if (match != "yes")
                            problems++;

                        rows.Add([sizeText, mode, sorter.Name, Number(findings.Length), Number(last.Comparisons), Number(last.Moves), match, Milliseconds(median)]);
                    }
                    catch (Exception e)
                    {
                        rows.Add(Pad(SortHeaders.Length, sizeText, mode, sorter.Name, Describe(e)));
                        problems++;
                    }
                }
            }
        }

        return problems;
    }

    #endregion

    #region Updates...

    /// <summary>
    /// Runs the append and priority update experiments using the <see cref="FindingsArray"/>.
    /// </summary>
    /// <param name="ex">The experiment settings containing the dataset and update file paths.</param>
    /// <param name="modes">The configured ranking modes used to select the update experiment's ranking.</param>
    /// <param name="rows">The list containing the update results.</param>
    /// <param name="notes">The list used to record the reasons of why the update experiment could not run.</param>
    /// <returns>The number of problems encountered while running the experiment.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the experiment has no dataset sizes or the required ranking mode is not configured, or when the priority update cannot be applied.</exception>
    private int RunUpdates(ExperimentSettings ex, IReadOnlyDictionary<string, FindingRanking> modes, List<string[]> rows, List<string> notes)
    {
        try
        {
            if (ex.Sizes.Count == 0)
                throw new InvalidOperationException("experiment.sizes is empty");
            if (!modes.TryGetValue(UpdatesRankingMode, out FindingRanking? ranking))
                throw new InvalidOperationException($"the configuration has no \"{UpdatesRankingMode}\" ranking mode");

            FindingUpdates updates = _reader.ReadUpdates(Required(ex.UpdatesFile, "experiment.updates"));
            Finding[] findings = _reader.ReadFindings(Required(ex.SortingFile(ex.Sizes[0]), "experiment.sortingFilePattern"));

            // FindingsArray uses bulk sorting for the initial load and insertion sorting for subsequent changes.
            Workspace workspace = _newWorkspace();
            var array = new FindingsArray(workspace.BulkSorter, workspace.InsertSorter, ranking);
            array.ReplaceAll(findings);

            array.Add(updates.Append);
            int problems = UpdateRow(rows, array, $"Append {updates.Append.Id}", updates.ExpectedFirstAfterAppend);

            if (!array.UpdatePriority(updates.PriorityId, updates.PrioritySeverity, updates.PriorityScore))
                throw new InvalidOperationException($"finding {updates.PriorityId} isn't in the array");
            problems += UpdateRow(rows, array, $"Priority update {updates.PriorityId}", updates.ExpectedFirstAfterPriorityUpdate);

            return problems;
        }
        catch (Exception e)
        {
            notes.Add($"Single updates: {Describe(e)}");
            return 1;
        }
    }

    /// <summary>
    /// Records the first finding after an update and checks it against the expected result.
    /// </summary>
    /// <param name="rows">The list containing the update results.</param>
    /// <param name="array">The findings array after the update.</param>
    /// <param name="step">The name of the update being evaluated.<</param>
    /// <param name="expectedFirst">The ID of the finding expected to appear first.</param>
    /// <returns>1 if the first finding does not match the expected ID. Otherwise, 0.</returns>
    private static int UpdateRow(List<string[]> rows, FindingsArray array, string step, string expectedFirst)
    {
        string actual = "(empty)";
        foreach (Finding finding in array)
        {
            actual = finding.Id;
            break;
        }

        bool ok = actual == expectedFirst;
        rows.Add([step, expectedFirst, actual, Number(array.LastSort?.Comparisons ?? 0), Number(array.LastSort?.Moves ?? 0), ok ? "yes" : "NO"]);
        return ok ? 0 : 1;
    }

    #endregion

    #region Report...

    /// <summary>
    /// Builds the scalability experiment report with machine details, methodology, results, and any recorded problems.
    /// </summary>
    /// <param name="ex">The experiment settings used to describe the test configuration.</param>
    /// <param name="lookupRows">The lookup experiment results.</param>
    /// <param name="sortRows">The sorting experiment results.</param>
    /// <param name="updateRows">The single-update experiment results.</param>
    /// <param name="million">Details about the one-million-record experiment, including load time and memory usage.</param>
    /// <param name="notes">Additional problems encountered during the experiment.</param>
    /// <returns>The completed scalability experiment report.</returns>
    private static ReportDocument Build(ExperimentSettings ex, List<string[]> lookupRows, List<string[]> sortRows, List<string[]> updateRows, List<string> million, List<string> notes)
    {
        var sections = new List<ReportSection>
        {
            new("Machine",
            [
                new ReportList(
                [
                    $"OS: {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})",
                    $".NET: {RuntimeInformation.FrameworkDescription}",
                    $"Logical processors: {Environment.ProcessorCount}",
                    $"Build: {BuildConfiguration}",
                    $"Timer: Stopwatch, {(Stopwatch.IsHighResolution ? "high resolution" : "low resolution")}, {Number(Stopwatch.Frequency)} ticks per second",
                ]),
            ]),
            new("Method",
            [
                new ReportList(
                [
                    $"Sizes: {string.Join(", ", ex.Sizes)}; insertion orders: {string.Join(", ", ex.InsertionOrders)}",
                    $"Each measurement: {ex.WarmupRuns} warm-up run(s), then the median of {Math.Max(1, ex.MeasuredRuns)} measured run(s)",
                    "Loading is timed separately from the algorithms",
                    "Lookup times are for the whole batch of queries. Comparisons are added up over the batch",
                    "Sorting times cover the sort only. It uses a fresh copy of the shuffled findings every run",
                ]),
            ]),
            new("Lookup: AVL index vs linear search", [new ReportTable(LookupHeaders, lookupRows)]),
            new("Sorting: merge sort vs insertion sort", [new ReportTable(SortHeaders, sortRows)]),
            new("Single updates through FindingsArray", [new ReportTable(UpdateHeaders, updateRows)]),
        };

        if (million.Count > 0)
            sections.Insert(3, new ReportSection("Million-record load", [new ReportList(million)]));

        if (notes.Count > 0)
            sections.Add(new ReportSection("Problems", [new ReportList(notes)]));

        return new ReportDocument("Scalability Experiment (UC12)", sections);
    }

    #endregion

    #region Helpers...

    /// <summary>
    /// Loads the sample in a temporary workspace to retrieve its configured ranking modes.
    /// </summary>
    /// <param name="sampleFile">The path to the sample file.</param>
    /// <param name="notes">The list used to record why sorting was skipped.</param>
    /// <returns>The ranking modes defined in the sample configuration, or <see langword="null"/> if the sample is not configured or cannot be loaded.</returns>
    private IReadOnlyDictionary<string, FindingRanking>? LoadRankingModes(string? sampleFile, List<string> notes)
    {
        if (sampleFile is null)
        {
            notes.Add("Sorting skipped: ranking modes come from the sample's configuration, and the sample file isn't set in the settings.");
            return null;
        }

        LoadResult load = _newDatasets(_newWorkspace()).Load(sampleFile);
        if (!load.Succeeded)
        {
            notes.Add($"Sorting skipped: sample couldn't be loaded for its ranking modes ({load.Message}).");
            return null;
        }

        return load.Session!.Configuration.RankingModes;
    }

    /// <summary>
    /// Runs the configured warm-up runs, then returns the median duration of the measured runs.
    /// </summary>
    /// <param name="ex">The experiment settings containing the warm-up and measured run counts.</param>
    /// <param name="run">The operation to execute and time.</param>
    /// <returns>The median duration of the measured runs as <see cref="TimeSpan"/>.</returns>
    private static TimeSpan Median(ExperimentSettings ex, Func<TimeSpan> run)
    {
        for (int i = 0; i < ex.WarmupRuns; i++)
            run();

        int count = Math.Max(1, ex.MeasuredRuns);
        var times = new TimeSpan[count];
        for (int i = 0; i < count; i++)
        {
            // Each time is inserted in order as it comes in, so no built-in sort is needed
            TimeSpan time = run();
            int j = i;
            while (j > 0 && times[j - 1] > time)
            {
                times[j] = times[j - 1];
                j--;
            }
            times[j] = time;
        }

        return count % 2 == 1 ? times[count / 2] : (times[count / 2 - 1] + times[count / 2]) / 2;
    }

    /// <summary>
    /// Determines whether the sorted findings match the expected ID order.
    /// </summary>
    /// <param name="sorted">The findings in their resulting sort order.</param>
    /// <param name="expectedIds">The expected finding IDs in order.</param>
    /// <returns><see langword="true"/> if the findings have the expected IDs in the same order. Otherwise, <see langword="false"/>.</returns>
    private static bool SameOrder(Finding[] sorted, string[] expectedIds)
    {
        if (sorted.Length != expectedIds.Length)
            return false;

        for (int i = 0; i < sorted.Length; i++)
            if (!string.Equals(sorted[i].Id, expectedIds[i], StringComparison.Ordinal))
                return false;

        return true;
    }

    /// <summary>
    /// Gets a required setting value.
    /// </summary>
    /// <param name="value">The setting value.</param>
    /// <param name="setting">The setting name.</param>
    /// <returns>The configured value.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the setting value is <see langword="null"/>.</exception>
    private static string Required(string? value, string setting)
        => value ?? throw new InvalidOperationException($"{setting} isn't set in the settings");

    /// <summary>
    /// Formats an exception into a concise description.
    /// </summary>
    /// <remarks>
    /// Distinguishes missing files and directories from other errors.
    /// </remarks>
    /// <param name="e">The exception to describe.</param>
    /// <returns>A formatted description of the exception.</returns>
    private static string Describe(Exception e) => e switch
    {
        FileNotFoundException f => $"missing: {f.FileName ?? f.Message}",
        DirectoryNotFoundException d => $"missing: {d.Message}",
        _ => $"error ({e.GetType().Name}): {e.Message}"
    };

    /// <summary>
    /// Creates a row with the specified starting cells and pads the remaining columns with "-".
    /// </summary>
    /// <param name="columns">The total number of columns in the row.</param>
    /// <param name="start">The values to place at the beginning of the row.</param>
    /// <returns>An array containing exactly the specified number of columns.</returns>
    private static string[] Pad(int columns, params string[] start)
    {
        var row = new string[columns];
        for (int i = 0; i < columns; i++)
            row[i] = i < start.Length ? start[i] : "-";
        return row;
    }

    /// <summary>
    /// Formats an integer with thousands separators.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <returns>The formatted number.</returns>
    private static string Number(long value) => value.ToString("N0", Invariant);

    /// <summary>
    /// Formats a duration in milliseconds with three decimal places.
    /// </summary>
    /// <param name="time">The duration to format.</param>
    /// <returns>The formatted duration in milliseconds.</returns>
    private static string Milliseconds(TimeSpan time) => time.TotalMilliseconds.ToString("0.000", Invariant);

    /// <summary>
    /// Formats a duration in microseconds with one decimal place.
    /// </summary>
    /// <param name="time">The duration to format.</param>
    /// <returns>The formatted duration in microseconds.</returns>
    private static string Microseconds(TimeSpan time) => time.TotalMicroseconds.ToString("0.0", Invariant);

    /// <summary>
    /// Formats a byte count as megabytes.
    /// </summary>
    /// <param name="bytes">The size in bytes.</param>
    /// <returns>The formatted size in megabytes.</returns>
    private static string Megabytes(long bytes) => $"{(bytes / 1024.0 / 1024.0).ToString("N0", Invariant)} MB";

    #endregion

    #endregion
}