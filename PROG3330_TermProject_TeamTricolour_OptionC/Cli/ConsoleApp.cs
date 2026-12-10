//++ **Console App**
// Created by Andres Borges on 2026-12-08
//
// This class handles the menu loop, the header and the menu items.

using Cca.Application.Import;
using Cca.Application.Services;
using Cca.Application.Settings;
using Cca.Cli.Presenters;
using Cca.Domain.Findings;
using Cca.Infrastructure.Composition;
using Cca.Tests;
using Cca.Tests.Runner;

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
        _datasets = AppComposer.CreateDatasetService(_workspace);
    }

    #endregion

    #region Methods...

    #region Entry Point...

    /// <summary>
    /// Runs the menu, or one command if arguments are provided.
    /// </summary>
    /// <param name="args"></param>
    /// <returns>The process exit code.</returns>
    public int Run(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        // Prints the loaded settings, and any warnings received during load
        _output.WriteLine(_settings.SettingsPath is null ? "Settings: none found" : $"Settings: {_settings.SettingsPath}");
        foreach (string warning in _settings.Warnings)
            _output.WriteLine($"Warning: {warning}");

        RunMenu();
        return 0;
    }

    #endregion

    #region Menu...

    /// <summary>
    /// Builds and runs the menu. Keeps running until the user chooses to exit the appliaction (chooses option 0).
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
    /// Handles the valid choice the user inputed in the console.
    /// </summary>
    /// <param name="choice">The user's choice, validated by <see cref="ReadMenuChoice"/>.</param>
    private void Handle(string choice)
    {
        switch (choice)
        {
            case "1":
                LoadDataset();
                break;
            case "4":
                RunAllTests();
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
    /// Inputs the user to provide the dataset path, and loads it once given.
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
    private void RunAllTests()
    {
        _output.WriteLine("The app is running all tests...");
        TestRunSummary summary = TestRunner.Run(TestProgram.AllTests());
        TestRunner.Print(summary, _output);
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

    #endregion

    #endregion
}