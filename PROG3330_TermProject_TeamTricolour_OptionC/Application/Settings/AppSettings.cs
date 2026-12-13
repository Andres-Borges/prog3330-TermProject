//++ **App Settings**
// Created by Andres Borges on 2026-12-09
// Edited by Aden Hirdes on 2026-12-12
//
// This class contains all the values from cca.settings.json resolved to an absolute path, so that no file names are hard-coded in the application code.

using System.Globalization;

namespace Cca.Application.Settings;

/// <summary>
/// All the values from cca.settings.json resolved to an absolute path.
/// </summary>
/// <remarks>
/// Important so that no file names are hard-coded in the application code.
/// </remarks>
public sealed class AppSettings
{
    #region Properties...

    /// <summary>
    /// The settings file these came from, or <see langword="null"/> when none was found.
    /// </summary>
    public string? SettingsPath { get; init; }

    /// <summary>
    /// The data pack's folder.
    /// </summary>
    public string? PackRoot { get; init; }

    /// <summary>
    /// The sample_verified.json file.
    /// </summary>
    public string? SampleFile { get; init; }

    /// <summary>
    /// The fixture with rejected records.
    /// </summary>
    public string? MixedInvalidFile { get; init; }

    /// <summary>
    /// The broken-JSON fixture.
    /// </summary>
    public string? MalformedFile { get; init; }

    /// <summary>
    /// The empty fixture.
    /// </summary>
    /// <remarks>
    /// Although it is empty, it is valid.
    /// </remarks>
    public string? EmptyFile { get; init; }

    /// <summary>
    /// The append fixture with one new record.
    /// </summary>
    public string? AppendValidFile { get; init; }

    /// <summary>
    /// The append fixture with a duplicate ID.
    /// </summary>
    public string? AppendDuplicateFile { get; init; }

    public string? ExtensionRuleFile { get; init; }

    /// <summary>
    /// The location where the demo writes the findings report.
    /// </summary>
    public string? ReportFile { get; init; }

    /// <summary>
    /// The location where the experiment writes its table.
    /// </summary>
    public string? ExperimentFile { get; init; }

    /// <summary>
    /// The scalability experiment's settings.
    /// </summary>
    public ExperimentSettings Experiment { get; init; } = new();

    /// <summary>
    /// Problems found while loading the settings, to show the user once at startup.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    #endregion

    #region Methods...

    /// <summary>
    /// Settings with nothing configured, and the reason why.
    /// </summary>
    /// <param name="warning">The reason why there is nothing configured.</param>
    /// <returns>A instance of <see cref="AppSettings"/> with only the warnings.</returns>
    public static AppSettings None(string warning) => new() { Warnings = [warning] };

    #endregion
}

/// <summary>
/// The scalability experiment's settings.
/// </summary>
public sealed class ExperimentSettings
{
    #region Properties...

    /// <summary>
    /// The dataset and findings sizes to measure.
    /// </summary>
    /// <remarks>
    /// Example: 100, 1000, 10000.
    /// </remarks>
    public IReadOnlyList<int> Sizes { get; init; } = [];

    /// <summary>
    /// ID insertion orders of the scale files.
    /// </summary>
    public IReadOnlyList<string> InsertionOrders { get; init; } = [];

    /// <summary>
    /// The lookup queries fixture.
    /// </summary>
    public string? LookupQueriesFile { get; init; }

    /// <summary>
    /// Absolute pattern for scale datasets, with {size} and {order}.
    /// </summary>
    public string? ScaleFilePattern { get; init; }

    /// <summary>
    /// Absolute pattern for shuffled findings arrays, with {size}.
    /// </summary>
    public string? SortingFilePattern { get; init; }

    /// <summary>
    /// Absolute pattern for the expected sort orders, with {size}.
    /// </summary>
    public string? ExpectedOrderPattern { get; init; }

    /// <summary>
    /// The append/priority-update fixture for the sorting experiment.
    /// </summary>
    public string? UpdatesFile { get; init; }

    /// <summary>
    /// The one-million-record file.
    /// </summary>
    /// <remarks>
    /// [Optional] If the file is missing, the test is skipped.
    /// </remarks>
    public string? MillionFile { get; init; }

    /// <summary>
    /// Unmeasured runs before timing starts.
    /// </summary>
    public int WarmupRuns { get; init; } = 1;

    /// <summary>
    /// The measured runs.
    /// </summary>
    public int MeasuredRuns { get; init; } = 3;

    #endregion

    #region Methods...

    /// <summary>
    /// Generates the scale file path for the specified size and order.
    /// </summary>
    /// <param name="size">The dataset size.</param>
    /// <param name="order">The scale order.</param>
    /// <returns>, or null when not configured, or <see langword="null"/> when not configured.</returns>
    public string? ScaleFile(int size, string order) => Fill(ScaleFilePattern, size, order);

    /// <summary>
    /// Generates the sorting file path for the specified size.
    /// </summary>
    /// <param name="size">The dataset size.</param>
    /// <returns>The formatted sorting file path, or <see langword="null"/> when not configured.</returns>
    public string? SortingFile(int size) => Fill(SortingFilePattern, size, "");

    /// <summary>
    /// Generates the expected order file path for the specified size.
    /// </summary>
    /// <param name="size">The dataset size.</param>
    /// <returns>The formatted expected order file path, or <see langword="null"/> when not configured.</returns>
    public string? ExpectedOrderFile(int size) => Fill(ExpectedOrderPattern, size, "");

    /// <summary>
    /// Replaces the size and order placeholders in a file path pattern.
    /// </summary>
    /// <param name="pattern">The file path pattern to format.</param>
    /// <param name="size">The dataset size.</param>
    /// <param name="order">The scale order.</param>
    /// <returns>The formatted file path, or <see langword="null"/> when the pattern is not configured.</returns>
    private static string? Fill(string? pattern, int size, string order)
        => pattern?.Replace("{size}", size.ToString(CultureInfo.InvariantCulture)).Replace("{order}", order);

    #endregion
}