//++ **Console App**
// Created by Andres Borges on 2026-12-08
// Edited by Aden Hirdes on 2026-12-12
//
// This class handles the menu loop, the header and the menu items.

using Cca.Application.Experiment;
using Cca.Application.Import;
using Cca.Application.Reports;
using Cca.Application.Runner;
using Cca.Application.Services;
using Cca.Application.Settings;
using Cca.Cli.Presenters;
using Cca.Domain.Findings;
using Cca.Infrastructure.Composition;
using Cca.Tests;
using Cca.Tests.Runner;
using System.Globalization;

namespace Cca.Cli;

/// <summary>
/// The console menu of the application.
/// </summary>
/// <remarks>
/// This class reads from and writes to a given stream, making it also driven by tests.
/// </remarks>
public sealed class ConsoleApp
{
    #region Fields...

    private readonly TextReader _input;
    private readonly TextWriter _output;
    private readonly Workspace _workspace;
    private readonly DatasetService _datasets;
    private readonly AppSettings _settings;
    private readonly ReportService _reports;
    private readonly UseCaseRunner _runner;
    private readonly ExperimentService _experiment;

    /// <summary>
    /// List of all use cases, with a short name.
    /// </summary>
    private static readonly (string Id, string Name)[] UseCases =
    [
        ("UC01", "Set and load a dataset"),
        ("UC02", "Validate records (import report)"),
        ("UC03", "Traverse records"),
        ("UC04", "Find a record by ID"),
        ("UC05", "Show and evaluate a rule"),
        ("UC06", "Run C1 to C4 in order"),
        ("C1", "Calculate content metrics"),
        ("C2", "Detect changes"),
        ("C3", "Compare content groups"),
        ("C4", "Prioritize review"),
        ("UC07", "Sort findings"),
        ("UC08", "Append records"),
        ("UC09", "Export a findings report"),
        ("UC10", "Reset or reload"),
        ("UC11", "Run all tests"),
        ("UC12", "Run the scalability experiment"),
    ];

    /// <summary>
    /// The valid menu choices.
    /// </summary>
    private static readonly string[] MenuChoices = ["1", "2", "3", "4", "5", "6", "7", "0"];

    #endregion

    #region Constructors...

    public ConsoleApp(TextReader input, TextWriter output, AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(settings);

        _input = input;
        _output = output;
        _settings = settings;
        _workspace = AppComposer.CreateWorkspace();
        _datasets = AppComposer.CreateDatasetService(_workspace, _settings.ExtensionRuleFile);
        _reports = AppComposer.CreateReportService();
        _runner = AppComposer.CreateUseCaseRunner(_settings.ExtensionRuleFile);
        _experiment = AppComposer.CreateExperimentService();
    }

    #endregion

    #region Methods...

    #region Entry Point...

    /// <summary>
    /// Runs the menu, or one command if arguments are provided.
    /// </summary>
    /// <param name="args">The command to run (<c>test</c>, <c>run-all</c> or <c>experiment</c>), or none for the menu.</param>
    /// <returns>The process exit code.</returns>
    public int Run(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        // Prints the loaded settings, and any warnings received during load
        _output.WriteLine(_settings.SettingsPath is null ? "Settings: none found" : $"Settings: {_settings.SettingsPath}");
        foreach (string warning in _settings.Warnings)
            _output.WriteLine($"Warning: {warning}");

        // If no command, run menu normally 
        if (args.Length == 0)
        {
            RunMenu();
            return 0;
        }

        if (args.Length > 1)
            return Usage($"only one command can be given, but got {args.Length}");

        try
        {
            return args[0].Trim().ToLowerInvariant() switch
            {
                "test" => RunAllTests() ? 0 : 1,
                "run-all" => RunAllUseCases() ? 0 : 1,
                "experiment" => RunExperiment() ? 0 : 1,
                _ => Usage($"\"{args[0]}\" isn't a command")
            };
        }
        catch (Exception ex)
        {
            // An unexpected error in a command is a failure, never a success
            _output.WriteLine($"Unexpected error ({ex.GetType().Name}): {ex.Message}");
            return 1;
        }
    }

    #endregion

    #region Menu...

    /// <summary>
    /// Builds and runs the menu. Keeps running until the user chooses to exit the application (chooses option 0).
    /// </summary>
    private void RunMenu()
    {
        while (true)
        {
            PrintHeader();
            PrintMenu();

            string? choice = ReadMenuChoice();
            if (choice is null || choice == "0") return;

            try
            {
                Handle(choice);
            }
            catch (Exception ex)
            {
                // Shows unexpected errors (bugs) clearly and returns to the menu
                _output.WriteLine($"Unexpected error ({ex.GetType().Name}): {ex.Message}");
            }

            _output.WriteLine();
        }
    }

    /// <summary>
    /// Asks the user for a valid menu choice.
    /// </summary>
    /// <remarks>
    /// Keeps asking until the user inputs a valid choice.
    /// </remarks>
    /// <returns>The user's choice, or <see langword="null"/> if the stream got interrupted or ended.</returns>
    private string? ReadMenuChoice()
    {
        while (true)
        {
            string? input = Prompt("Please choose an option");
            if (input is null) return null;

            string choice = input.Trim().ToLowerInvariant();
            if (Array.IndexOf(MenuChoices, choice) >= 0)
                return choice;

            _output.WriteLine($"\"{input.Trim()}\" isn't a valid option. Please choose one of: 1, 2, 3, 4, 5, 6, 7 or 0.");
        }
    }

    /// <summary>
    /// Handles the valid choice the user inputted in the console.
    /// </summary>
    /// <param name="choice">The user's choice, validated by <see cref="ReadMenuChoice"/>.</param>
    private void Handle(string choice)
    {
        switch (choice)
        {
            case "1":
                LoadDataset();
                break;
            case "2":
                RunOneUseCase();
                break;
            case "3":
                RunAllUseCases();
                break;
            case "4":
                RunAllTests();
                break;
            case "5":
                ChooseSortingAndRanking();
                break;
            case "6":
                RunExperiment();
                break;
            case "7":
                ResetOrReload();
                break;
            default:
                _output.WriteLine("This feature is not available yet.");
                break;
        }
    }

    /// <summary>
    /// Prints all of the menu options to the console.
    /// </summary>
    private void PrintMenu()
    {
        _output.WriteLine();
        _output.WriteLine(" 1  Set or load a dataset");
        _output.WriteLine(" 2  Run one use case");
        _output.WriteLine(" 3  Run all use cases");
        _output.WriteLine(" 4  Run all tests");
        _output.WriteLine(" 5  Choose sorting and ranking");
        _output.WriteLine(" 6  Run the performance comparison");
        _output.WriteLine(" 7  Reset or reload");
        _output.WriteLine(" 0  Exit");
    }

    /// <summary>
    /// Prints the header shown above every menu, indicating the dataset path, counts and the active options.
    /// </summary>
    private void PrintHeader()
    {
        _output.WriteLine("=== Creator Content Analyzer | Option C ===");

        if (_settings.ExtensionRuleFile is not null)
            _output.WriteLine($"Extra rule file: {_settings.ExtensionRuleFile}");

        Session? session = _workspace.Active;
        if (session is null)
        {
            _output.WriteLine("Dataset: (none, choose 1 to load one)");
            _output.WriteLine($"Sorting: {_workspace.Sorter.Name} | Ranking: (dataset default)");
            return;
        }

        _output.WriteLine($"Dataset: {session.Identity.Path}");
        _output.WriteLine($"Records: {session.AcceptedCount} accepted, {session.RejectedCount} rejected | {session.Analysis.Groups.Count} groups | {session.Findings.Count} findings");
        _output.WriteLine($"Sorting: {_workspace.Sorter.Name} | Ranking: {ActiveRankingName(session)}");
    }

    #endregion

    #region Menu Items...

    /// <summary>
    /// Asks the user for the dataset path, and loads it once given.
    /// </summary>
    private void LoadDataset()
    {
        string? path = Prompt("Please enter the dataset path (it can be the relative or absolute path)");
        if (path is null) return;

        ImportPresenter.PrintLoad(_datasets.Load(path), _output);
    }

    /// <summary>
    /// Runs all the application tests and prints the summary of the results.
    /// </summary>
    /// <returns><see langword="true"/> if no test failed.</returns>
    private bool RunAllTests()
    {
        _output.WriteLine("The app is running all tests...");
        TestRunSummary summary = TestRunner.Run(TestProgram.AllTests());
        TestRunner.Print(summary, _output);
        return summary.Failed == 0;
    }

    /// <summary>
    /// Runs every use case on a fresh workspace and prints PASS or FAIL for each step.
    /// </summary>
    /// <returns><see langword="true"/> if every step passed, else <see langword="false"/>.</returns>
    private bool RunAllUseCases()
    {
        _output.WriteLine("Run all use cases (uses a fresh workspace)");
        RunAllResult result = _runner.RunAll(_settings);

        foreach (StepResult step in result.Steps)
            _output.WriteLine($" {(step.Passed ? "PASS" : "FAIL")} {step.Id} {step.Name}: {step.Detail}");

        _output.WriteLine($"{result.Steps.Count} steps, {result.Passed} passed, {result.Failed} failed");
        return result.AllPassed;
    }

    /// <summary>
    /// Runs the scalability experiment, prints it, and writes it to the experiment file from settings.
    /// </summary>
    /// <returns><see langword="true"/> if every row ran and matched, and the file was written. Otherwise, <see langword="false"/>.</returns>
    private bool RunExperiment()
    {
        _output.WriteLine("UC12  Run the scalability experiment (this may take a while)...");
        ExperimentResult result = _experiment.Run(_settings);

        _output.WriteLine();
        DocumentPresenter.Print(result.Document, _output);
        _output.WriteLine();

        _output.WriteLine(result.Written.Succeeded ? $"The experiment was written to {result.Written.FullPath}" : $"The experiment couldn't be written: {result.Written.Error}");
        _output.WriteLine(result.Problems == 0 ? "No problems. Everything succeeded." : $"{result.Problems} problem(s): look for rows marked missing, error or NO.");

        return result.Succeeded;
    }

    /// <summary>
    /// Prints what went wrong with the given arguments, and displays a list of valid ones.
    /// </summary>
    /// <param name="problem">What was wrong.</param>
    /// <returns>Returns 1, which for main means a bad argument.</returns>
    private int Usage(string problem)
    {
        _output.WriteLine($"Invalid arguments: {problem}.");
        _output.WriteLine("Usage: Cli [--settings <path>] [test | run-all | experiment]");
        _output.WriteLine("  (no command)  opens the menu");
        _output.WriteLine("  test          runs all tests; exit code 0 if none failed, 1 otherwise");
        _output.WriteLine("  run-all       runs all use cases; exit code 0 if every step passed, 1 otherwise");
        _output.WriteLine("  experiment    runs the performance comparison; exit code 0, or 1 on an error");
        return 1; // Bad Argument
    }

    /// <summary>
    /// Resets or reloads the current dataset.
    /// </summary>
    private void ResetOrReload()
    {
        while (true)
        {
            string? choice = Prompt("Type R to reload the current dataset, X to reset, or press Enter to go back");
            if (choice is null || string.IsNullOrWhiteSpace(choice)) return;

            switch (choice.Trim().ToLowerInvariant())
            {
                case "r":
                    ImportPresenter.PrintLoad(_datasets.Reload(), _output);
                    return;
                case "x":
                    _datasets.Reset();
                    _output.WriteLine("Reset complete. No dataset is currently loaded.");
                    return;
                default:
                    _output.WriteLine("Invalid input. Please type either R or X. Pressing Enter will return you to the menu.");
                    break;
            }
        }
    }

    /// <summary>
    /// Prompts the user to pick one use case, and runs it.
    /// </summary>
    private void RunOneUseCase()
    {
        string[] ids = new string[UseCases.Length];
        string[] names = new string[UseCases.Length];
        for (int i = 0; i < UseCases.Length; i++)
        {
            ids[i] = UseCases[i].Id;
            names[i] = UseCases[i].Name;
        }

        string? id = PromptChoice("Use cases", ids, names, numbered: false); // We want the name, and not a number
        if (id is null)
            return;

        RunUseCase(id);
    }

    /// <summary>
    /// Runs one use case by its ID.
    /// </summary>
    /// <param name="id">The use case ID to run.</param>
    private void RunUseCase(string id)
    {
        switch (id)
        {
            case "UC01":
                LoadDataset();
                break;
            case "UC02":
                ShowImportReport();
                break;
            case "UC03":
                TraverseRecords();
                break;
            case "UC04":
                FindRecordById();
                break;
            case "UC05":
                ShowAndEvaluateRule();
                break;
            case "UC06":
                RunDomainUseCases();
                break;
            case "UC07":
                ChooseSortingAndRanking();
                break;
            case "UC08":
                AppendRecords();
                break;
            case "UC09":
                ExportReport();
                break;
            case "UC10":
                ResetOrReload();
                break;
            case "UC11":
                RunAllTests();
                break;
            case "UC12":
                RunExperiment();
                break;
            case "C1":
                ShowMetrics();
                break;
            case "C2":
                ShowChanges();
                break;
            case "C3":
                ShowComparison(level: null);
                break;
            case "C4":
                ReviewFindings();
                break;
            default:
                _output.WriteLine($"{id} isn't available yet.");
                break;
        }
    }

    #region Use Case Methods...

    #region UC02 - UC12...

    /// <summary>
    /// Shows the import report, with every rejection's location and reasons.
    /// </summary>
    private void ShowImportReport()
    {
        Session? session = EnsureDataset();
        if (session is null)
            return;

        DataPresenter.PrintImportReport(session, _output);
    }

    /// <summary>
    /// Traverses the records through the custom iterator, in file order.
    /// </summary>
    private void TraverseRecords()
    {
        Session? session = EnsureDataset();
        if (session is null)
            return;

        DataPresenter.PrintTraversal(session.Store.Records, _output);
    }

    /// <summary>
    /// Finds a record by ID through the AVL index.
    /// </summary>
    /// <remarks>
    /// This method asks again if the ID is invalid.
    /// </remarks>
    private void FindRecordById()
    {
        Session? session = EnsureDataset();
        if (session is null)
            return;

        var lookup = new LookupService(session.Store.Index, session.Store.Records);

        while (true)
        {
            string? input = Prompt("Record ID to find (or press Enter to go back)");
            if (input is null || string.IsNullOrWhiteSpace(input))
                return;

            if (!TryParseId(input, out long id))
            {
                _output.WriteLine("IDs are whole numbers from 1 to 9223372036854775807.");
                continue;
            }

            DataPresenter.PrintLookup(lookup.FindById(id), lookup.FindLinear(id), session.Store.Index.Height, _output);
            return;
        }
    }

    /// <summary>
    /// Picks a rule and a group, then shows the tree and how each node evaluated.
    /// </summary>
    private void ShowAndEvaluateRule()
    {
        Session? session = EnsureDataset();
        if (session is null)
            return;

        if (session.Analysis.IsEmpty)
        {
            _output.WriteLine(AnalysisResult.EmptyMessage);
            return;
        }

        var rootIds = new List<string>();
        var rootNames = new List<string>();
        foreach (var root in session.Configuration.Roots)
        {
            rootIds.Add(root.Id);
            rootNames.Add($"severity {root.Severity}");
        }

        string? rootId = PromptChoice("Rules", rootIds, rootNames);
        if (rootId is null)
            return;

        var groupKeys = new List<string>();
        foreach (var group in session.Analysis.Groups)
            groupKeys.Add(group.GroupKey);

        string? groupKey = PromptChoice("Groups", groupKeys);
        if (groupKey is null)
            return;

        InspectionResult result = new RuleInspector().Inspect(session.Configuration.Roots, session.Analysis.Groups, rootId, groupKey);
        DataPresenter.PrintInspection(result, _output);
    }

    /// <summary>
    /// Picks the sorting algorithm and the ranking mode. After that, shows the findings re-sorted.
    /// </summary>
    /// <remarks>
    /// Pressing the Enter key keeps the current choice.
    /// </remarks>
    private void ChooseSortingAndRanking()
    {
        Session? session = EnsureDataset();
        if (session is null)
            return;

        _output.WriteLine("UC07  Sort findings");
        _output.WriteLine($"Current choices: {_workspace.Sorter.Name}, ranking {ActiveRankingName(session)}");

        FindingSorter[] sorters = [_workspace.BulkSorter, _workspace.InsertSorter];
        string[] sorterNames = [sorters[0].Name, sorters[1].Name];

        string? sorterName = PromptChoice("Sorting algorithms", sorterNames, enterMeans: "keep the current one");
        FindingSorter? sorter = sorterName is null ? null : (sorterName == sorters[0].Name ? sorters[0] : sorters[1]);

        var modeNames = new List<string>(session.Configuration.RankingModes.Keys);
        var modeKeys = new List<string>();
        foreach (string name in modeNames)
            modeKeys.Add(string.Join(", ", session.Configuration.RankingModes[name].Keys));

        string? mode = PromptChoice("Ranking modes", modeNames, modeKeys, enterMeans: "keep the current one");

        // We do the sorter first, so that a ranking change is sorted by the newly chosen algorithm.
        if (sorter is not null)
            _workspace.SelectSorter(sorter);
        if (mode is not null)
            _workspace.SelectRankingMode(mode);

        DomainPresenter.PrintSortedFindings(session.Findings, $"{_workspace.Sorter.Name}, ranking {ActiveRankingName(session)}",
            session.Configuration.RoundingDecimalPlaces, _output);
    }

    /// <summary>
    /// Appends the records from the dataset file to the active dataset. After that, displays what changed.
    /// </summary>
    private void AppendRecords()
    {
        Session? session = EnsureDataset();
        if (session is null)
            return;

        _output.WriteLine("UC08  Append records");

        string? path = PromptPathWithDefault("file to append", _settings.AppendValidFile);
        if (path is null)
            return;

        int findingsBefore = session.Findings.Count;
        AppendResult result = _datasets.Append(path);
        ImportPresenter.PrintAppend(result, _output);

        if (!result.Succeeded)
            return;

        _output.WriteLine($"Records now: {session.AcceptedCount}, in the record list and the AVL index together.");
        _output.WriteLine($"Findings: {findingsBefore} before, {session.Findings.Count} now.");
        DomainPresenter.PrintSortedFindings(session.Findings, $"{_workspace.Sorter.Name}, ranking {ActiveRankingName(session)}",
            session.Configuration.RoundingDecimalPlaces, _output);
    }

    /// <summary>
    /// Writes the findings report to a path picked by the user.
    /// </summary>
    /// <remarks>
    /// Pressing the Enter key uses one from settings.
    /// </remarks>
    private void ExportReport()
    {
        Session? session = EnsureDataset();
        if (session is null)
            return;

        _output.WriteLine("UC09  Export a findings report");

        string? path = PromptPathWithDefault("report file", _settings.ReportFile);
        if (path is null)
            return;

        ReportWriteResult result = _reports.Export(session, _workspace.Sorter.Name, ActiveRankingName(session), path);

        _output.WriteLine(result.Succeeded ? $"The report was written to {result.FullPath}" : $"The report couldn't be written: {result.Error}. Nothing was left behind. Please try another path.");
    }

    /// <summary>
    /// Runs C1 to C4, in order, with a PASS or FAIL line for each. A failing step doesn't stop the rest.
    /// </summary>
    /// <remarks>
    /// Runs C3 comparing by topic/format, so as to not ask the user.
    /// </remarks>
    private void RunDomainUseCases()
    {
        _output.WriteLine("UC06  Run C1 to C4 in order");

        (string Id, Action Body)[] steps =
        [
            ("C1", ShowMetrics),
            ("C2", ShowChanges),
            ("C3", () => ShowComparison(ComparisonLevel.TopicAndFormat)),
            ("C4", ReviewFindings),
        ];

        int passed = 0;
        foreach ((string id, Action body) in steps)
        {
            try
            {
                body();
                _output.WriteLine($"PASS {id}");
                passed++;
            }
            catch (Exception ex)
            {
                _output.WriteLine($"FAIL {id}: unexpected {ex.GetType().Name}: {ex.Message}");
            }

            _output.WriteLine();
        }

        _output.WriteLine($"UC06: {steps.Length} steps, {passed} passed, {steps.Length - passed} failed");
    }

    #endregion

    #region C1 - C4...

    /// <summary>
    /// Displays the metrics for each topic/format group in each window.
    /// </summary>
    private void ShowMetrics()
    {
        Session? session = EnsureDataset();
        if (session is null)
            return;

        _output.WriteLine("C1  Calculate content metrics");
        DomainPresenter.PrintMetrics(session.Analysis, session.Configuration.RoundingDecimalPlaces, _output);
    }

    /// <summary>
    /// Displays every rule tree's outcome for every group.
    /// </summary>
    /// <remarks>
    /// After that, displays the findings they produced.
    /// </remarks>
    private void ShowChanges()
    {
        Session? session = EnsureDataset();
        if (session is null)
            return;

        _output.WriteLine("C2  Detect changes");
        DomainPresenter.PrintOutcomes(session.Analysis, session.Findings, session.Configuration.RoundingDecimalPlaces, _output);
    }

    /// <summary>
    /// Compares the baseline and the current windows with explicit denominators.
    /// </summary>
    /// <param name="level">The grouping to compare by, or <see langword="null"/> to ask the user.</param>
    private void ShowComparison(ComparisonLevel? level)
    {
        Session? session = EnsureDataset();
        if (session is null)
            return;

        if (level is null)
        {
            // Asks the user for the level
            string? choice = PromptChoice("Compare by", ["topic/format", "topic", "format"]);
            if (choice is null)
                return;

            level = choice switch
            {
                "topic" => ComparisonLevel.Topic,
                "format" => ComparisonLevel.Format,
                _ => ComparisonLevel.TopicAndFormat
            };
        }

        _output.WriteLine($"C3  Compare content groups (by {level})");
        ComparisonResult result = new ComparisonService().Compare(session.Store.Records, session.Configuration, level.Value);
        DomainPresenter.PrintComparison(result, session.Configuration.RoundingDecimalPlaces, _output);
    }

    /// <summary>
    /// Displays ranked findings, and then the supporting records of the one the user picked.
    /// </summary>
    /// <remarks>
    /// User choice is looked up through the AVL index.
    /// </remarks>
    private void ReviewFindings()
    {
        Session? session = EnsureDataset();
        if (session is null)
            return;

        _output.WriteLine("C4  Prioritize review");
        var review = new ReviewService();
        int decimals = session.Configuration.RoundingDecimalPlaces;

        RankedFindings ranked = review.Rank(session.Findings, session.Analysis);
        DomainPresenter.PrintRankedFindings(ranked, decimals, _output);

        if (ranked.Items.Count == 0)
            return;

        while (true)
        {
            string? selection = Prompt("Please pick a finding by number or ID (or press Enter to go back)");
            if (selection is null || string.IsNullOrWhiteSpace(selection))
                return;

            ReviewResult result = review.Review(session.Findings, session.Store.Index, selection);
            if (!result.Succeeded)
            {
                _output.WriteLine(result.Message);
                continue; // asks the user again
            }

            DomainPresenter.PrintReview(result, decimals, _output);
            return;
        }
    }

    #endregion

    #endregion

    #endregion

    #region Helpers...

    /// <summary>
    /// Displays a prompt in the console, and reads the user's input.
    /// </summary>
    /// <param name="message">The message to display in the console before reading the input.</param>
    /// <returns>The user's input, or <see langword="null"/> if the stream is interrupted or ends.</returns>
    private string? Prompt(string message)
    {
        _output.Write($"{message}: ");
        return _input.ReadLine();
    }

    /// <summary>
    /// Gets the name of the ranking mode that is currently being used to sort the findings.
    /// </summary>
    /// <param name="session">The active session.</param>
    /// <returns>The name of the active ranking mode at the moment, else custom if it cannot be found.</returns>
    private static string ActiveRankingName(Session session)
    {
        foreach (KeyValuePair<string, FindingRanking> mode in session.Configuration.RankingModes)
            if (ReferenceEquals(mode.Value, session.Findings.Ranking))
                return mode.Key;

        return "(custom)";
    }

    /// <summary>
    /// Gets a path from settings or prompts the user to provide one.
    /// </summary>
    /// <param name="what">The description of the requested path.</param>
    /// <param name="configured">The path configured in settings, if available.</param>
    /// <returns>The configured or user-provided path, or <see langword="null"/> when no path is provided.</returns>
    private string? PathFromSettingsOrPrompt(string what, string? configured)
    {
        if (configured is not null)
        {
            _output.WriteLine($"Using {what} from settings: {configured}");
            return configured;
        }

        string? typed = Prompt($"Path to {what} (not in settings)");
        return string.IsNullOrWhiteSpace(typed) ? null : typed;
    }

    /// <summary>
    /// Makes sure that a dataset is loaded.
    /// </summary>
    /// <remarks>
    /// If nothing is loaded, it loads the sample from settings, or asks the user for a path.
    /// </remarks>
    /// <returns>The active session, or <see langword="null"/> when nothing could be loaded.</returns>
    private Session? EnsureDataset()
    {
        if (_workspace.Active is not null)
            return _workspace.Active;

        _output.WriteLine("No dataset is loaded, so this use case loads one first.");

        string? path = PathFromSettingsOrPrompt("the sample dataset", _settings.SampleFile);
        if (path is null)
        {
            _output.WriteLine("No path was given, so the use case was skipped.");
            return null;
        }

        ImportPresenter.PrintLoad(_datasets.Load(path), _output);
        return _workspace.Active;
    }

    /// <summary>
    /// Prompts the user to select an option from a numbered list.
    /// </summary>
    /// <param name="title">The title that is displayed above the choices.</param>
    /// <param name="choices">The available choices.</param>
    /// <param name="descriptions">Optional set of descriptions that are displayed alongside each choice.</param>
    /// <param name="numbered">Whether to display choices with numbers and accept numeric selection.</param>
    /// <param name="enterMeans">What the Enter key means for the current choice prompt. Go Back by default.</param>
    /// <returns>The selected choice, or <see langword="null"/> if the user presses Enter or the input ends.</returns>
    private string? PromptChoice(string title, IReadOnlyList<string> choices, IReadOnlyList<string>? descriptions = null, bool numbered = true, string enterMeans = "go back")
    {
        _output.WriteLine($"{title}:");
        for (int i = 0; i < choices.Count; i++)
        {
            string description = descriptions is null ? "" : $"  {descriptions[i]}";
            string prefix = numbered ? $" {i + 1,2}  " : "  ";
            _output.WriteLine($"{prefix}{choices[i]}{description}");
        }

        string prompt = numbered ? $"Please choose a number or name (or press Enter to {enterMeans})" : $"Please choose a name from the list (or press Enter to {enterMeans})";

        while (true)
        {
            string? input = Prompt(prompt);
            if (input is null || string.IsNullOrWhiteSpace(input))
                return null;

            string text = input.Trim();

            if (numbered
                && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int number)
                && number >= 1 && number <= choices.Count)
            {
                return choices[number - 1];
            }

            foreach (string choice in choices)
                if (string.Equals(choice, text, StringComparison.OrdinalIgnoreCase))
                    return choice;

            _output.WriteLine(numbered
                ? $"\"{text}\" isn't in the list. Type a number from 1 to {choices.Count}, or a name from the list."
                : $"\"{text}\" isn't in the list. Type one of: {string.Join(", ", choices)}.");
        }
    }

    /// <summary>
    /// Attempts to parse the input as a positive ID.
    /// </summary>
    /// <param name="input">The input string to parse.</param>
    /// <param name="id">The parsed ID, if successful.</param>
    /// <returns><see langword="true"/> if the input is a valid positive ID; otherwise, <see langword="false"/>.</returns>
    private static bool TryParseId(string input, out long id)
    => long.TryParse(input.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out id) && id >= 1;

    /// <summary>
    /// Prompts the user for a path, offering a configured fallback.
    /// </summary>
    /// <param name="what">The description of the requested path.</param>
    /// <param name="fallback">The default path for an empty answer, if given.</param>
    /// <returns>The inputted or fallback path, or <see langword="null"/> if the user decided to go back or the input ends.</returns>
    private string? PromptPathWithDefault(string what, string? fallback)
    {
        string message = fallback is null ? $"Path to the {what} (or press Enter to go back)" : $"Path to the {what} (press Enter for {fallback})";

        string? typed = Prompt(message);
        if (typed is null)
            return null;

        return string.IsNullOrWhiteSpace(typed) ? fallback : typed;
    }

    #endregion

    #endregion
}