//++ **Settings Loader**
// Created by Andres Borges on 2026-12-09
// Edited by Aden Hirdes on 2026-12-12
//
// This class reads/loads the cca.settings.json file, and resolves every path in it.

using Cca.Application.Settings;
using System.Text.Json;

namespace Cca.Infrastructure.Settings;

/// <summary>
/// Reads/loads the cca.settings.json file, and resolves every path in it.
/// </summary>
public static class SettingsLoader
{
    #region Constant Values...

    public const string FileName = "cca.settings.json";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    #endregion

    #region Methods...

    /// <summary>
    /// Loads the settings.
    /// </summary>
    /// <param name="explicitPath">A path from --settings, or <see langword="null"/> to search for cca.settings.json.</param>
    /// <returns>The loaded <see cref="AppSettings"/>.</returns>
    public static AppSettings Load(string? explicitPath = null)
    {
        // If explicitPath is null, we search for the cca.settings.json file.
        string? path = explicitPath is not null ? Path.GetFullPath(explicitPath.Trim().Trim('"')) : Find();

        // Checks if the file was found and if it exists. If not found, demo steps asks for the file paths, and the user has to manually provide them.
        if (path is null)
            return AppSettings.None($"{FileName} wasn't found. Demo steps will ask for file paths.");

        if (!File.Exists(path))
            return AppSettings.None($"No settings file at {path}. Demo steps will ask for file paths.");

        // Tries to deserialize the json file into a SettingsFile.
        SettingsFile? file;
        try
        {
            file = JsonSerializer.Deserialize<SettingsFile>(File.ReadAllText(path), Options);
        }
        catch (JsonException ex)
        {
            return AppSettings.None($"{path} isn't valid JSON ({ex.Message}). Demo steps will ask for file paths.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return AppSettings.None($"Couldn't read {path} ({ex.Message}). Demo steps will ask for file paths.");
        }

        if (file is null)
            return AppSettings.None($"{path} is empty. Demo steps will ask for file paths.");

        string settingsFolder = Path.GetDirectoryName(path)!;
        string? packRoot = Under(settingsFolder, file.PackRoot);

        // Tries to resolve relative paths in the Pack and Output directories
        string? Pack(string? relative) => packRoot is null ? null : Under(packRoot, relative);
        string? Output(string? relative) => Under(settingsFolder, relative);

        var warnings = new List<string>();
        if (packRoot is not null && !Directory.Exists(packRoot))
            warnings.Add($"The data pack folder {packRoot} doesn't exist.");

        return new AppSettings
        {
            SettingsPath = path,
            PackRoot = packRoot,
            SampleFile = Pack(file.Demo?.Sample),
            MixedInvalidFile = Pack(file.Demo?.MixedInvalid),
            MalformedFile = Pack(file.Demo?.Malformed),
            EmptyFile = Pack(file.Demo?.Empty),
            AppendValidFile = Pack(file.Demo?.AppendValid),
            AppendDuplicateFile = Pack(file.Demo?.AppendDuplicate),
            ExtensionRuleFile = Pack(file.Demo?.ExtensionRule),
            ReportFile = Output(file.Output?.ReportFile),
            ExperimentFile = Output(file.Output?.ExperimentFile),
            Experiment = new ExperimentSettings
            {
                Sizes = file.Experiment?.Sizes ?? [],
                InsertionOrders = file.Experiment?.InsertionOrders ?? [],
                LookupQueriesFile = Pack(file.Experiment?.LookupQueries),
                ScaleFilePattern = Pack(file.Experiment?.ScaleFilePattern),
                SortingFilePattern = Pack(file.Experiment?.SortingFilePattern),
                ExpectedOrderPattern = Pack(file.Experiment?.ExpectedOrderPattern),
                UpdatesFile = Pack(file.Experiment?.Updates),
                MillionFile = Pack(file.Experiment?.MillionFile),
                WarmupRuns = Math.Max(0, file.Experiment?.WarmupRuns ?? 1),
                MeasuredRuns = Math.Max(1, file.Experiment?.MeasuredRuns ?? 3)
            },
            Warnings = warnings
        };
    }

    #region Helpers...

    /// <summary>
    /// Tries to find the cca.settings.json file in the working folder and its parents.
    /// </summary>
    /// <remarks>If it still cannot find it, it tries to locate it next to the program and its parents.</remarks>
    /// <returns>The path of the cca.settings.json, or <see langword="null"/> if it cannot be found.</returns>
    private static string? Find()
    {
        foreach (string start in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory })
        {
            for (DirectoryInfo? folder = new(start); folder is not null; folder = folder.Parent)
            {
                string candidate = Path.Combine(folder.FullName, FileName);
                if (File.Exists(candidate))
                    return candidate;
            }
        }

        return null;
    }

    /// <summary>
    /// Resolves a relative path against the specified folder.
    /// </summary>
    /// <param name="folder">The base folder.</param>
    /// <param name="relative">The relative path to resolve.</param>
    /// <returns>The absolute path, or <see langword="null"/> if the relative path is empty or whitespace.</returns>
    private static string? Under(string folder, string? relative)
        => string.IsNullOrWhiteSpace(relative) ? null : Path.GetFullPath(Path.Combine(folder, relative));

    #endregion

    #region Shape of the files...

    // All of the plain classes that System.Text.Json fills in.
    // Note that every value is optional, and having one as null just means that the app needs to ask for it.

    private sealed class SettingsFile
    {
        public string? PackRoot { get; set; }
        public DemoSection? Demo { get; set; }
        public ExperimentSection? Experiment { get; set; }
        public OutputSection? Output { get; set; }
    }

    private sealed class DemoSection
    {
        public string? Sample { get; set; }
        public string? MixedInvalid { get; set; }
        public string? Malformed { get; set; }
        public string? Empty { get; set; }
        public string? AppendValid { get; set; }
        public string? AppendDuplicate { get; set; }
        public string? ExtensionRule { get; set; }
    }

    private sealed class ExperimentSection
    {
        public int[]? Sizes { get; set; }
        public string[]? InsertionOrders { get; set; }
        public string? LookupQueries { get; set; }
        public string? ScaleFilePattern { get; set; }
        public string? SortingFilePattern { get; set; }
        public string? ExpectedOrderPattern { get; set; }
        public string? Updates { get; set; }
        public string? MillionFile { get; set; }
        public int? WarmupRuns { get; set; }
        public int? MeasuredRuns { get; set; }
    }

    private sealed class OutputSection
    {
        public string? ReportFile { get; set; }
        public string? ExperimentFile { get; set; }
    }

    #endregion

    #endregion
}