//++ **Configuration Validator**
// Created by Andres Borges on 2026-12-03
//
// This class checks and validates the configuration object's shape and types, turning them into typed values.

using Cca.Domain.Configuration;
using Cca.Domain.Rules;
using Cca.Domain.Rules.Creation;

namespace Cca.Domain.Import;

/// <summary>
/// This class represents the configuration's checked values.
/// </summary>
public sealed class CheckedConfiguration
{
    #region Properties...

    /// <summary>
    /// The dataset version.
    /// </summary>
    public string DatasetVersion { get; }

    /// <summary>
    /// The generator seed.
    /// </summary>
    public long Seed { get; }

    /// <summary>
    /// <see langword="true"/> when the data is systhetic.
    /// </summary>
    public bool Synthetic { get; }

    /// <summary>
    /// The grouping description from the pack.
    /// </summary>
    public string Grouping { get; }

    /// <summary>
    /// The priority definition text from the pack.
    /// </summary>
    public string PriorityDefinition { get; }

    /// <summary>
    /// The baseline window.
    /// </summary>
    public AnalysisWindow Baseline { get; }

    /// <summary>
    /// The current window.
    /// </summary>
    public AnalysisWindow Current { get; }

    /// <summary>
    /// The decimal places for displayed values and priority scores.
    /// </summary>
    /// <remarks>
    /// Must be from 0 to 15.
    /// </remarks>
    public int RoundingDecimalPlaces { get; }

    /// <summary>
    /// The rule trees, checked for their shape.
    /// </summary>
    public IReadOnlyList<RuleRootSpec> RuleTrees { get; }

    /// <summary>
    /// Each ranking mode's name and its keys.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> RankingModes { get; }

    #endregion

    #region Constructors...

    public CheckedConfiguration(string datasetVersion, long seed, bool synthetic, string grouping, string priorityDefinition, AnalysisWindow baseline, AnalysisWindow current, 
        int roundingDecimalPlaces, IReadOnlyList<RuleRootSpec> ruleTrees, IReadOnlyDictionary<string, IReadOnlyList<string>> rankingModes)
    {
        // Validates arguments...
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(ruleTrees);
        ArgumentNullException.ThrowIfNull(rankingModes);

        DatasetVersion = datasetVersion;
        Seed = seed;
        Synthetic = synthetic;
        Grouping = grouping;
        PriorityDefinition = priorityDefinition;
        Baseline = baseline;
        Current = current;
        RoundingDecimalPlaces = roundingDecimalPlaces;
        RuleTrees = [.. ruleTrees];
        RankingModes = new Dictionary<string, IReadOnlyList<string>>(rankingModes, StringComparer.Ordinal);
    }

    #endregion
}

/// <summary>
/// Checks a dataset's configuration against schema.json and GUIDE.md.
/// </summary>
/// <remarks>
/// Every error is collected, with their corresponding path.
/// </remarks>
public sealed class ConfigurationValidator
{
    #region Constant values...

    /// <summary>
    /// The only window convention this app supports.
    /// </summary>
    public const string EndpointConvention = "start-inclusive,end-exclusive";

    /// <summary>
    /// Math.Round throws above 15 decimal places.
    /// </summary>
    public const int MaxRoundingDecimalPlaces = 15;

    private const string Root = "configuration";

    private static readonly string[] RequiredKeys =
    [
        "datasetVersion", "seed", "synthetic", "windows", "grouping", "featureRange", "sensorRanges",
        "sensorCadenceHours", "staleAfterHours", "sustainedIncreaseThreshold", "dailyCompletenessMinimum",
        "positiveClass", "roundingDecimalPlaces", "ruleTrees", "rankingModes", "priorityDefinition"
    ];

    private static readonly string[] WindowsKeys = ["baseline", "current", "endpointConvention"];
    private static readonly string[] WindowKeys = ["startUtc", "endUtc"];
    private static readonly string[] RangeKeys = ["minimum", "maximum"];
    private static readonly string[] RootKeys = ["id", "severity", "tree"];
    private static readonly string[] GroupKeys = ["type", "children"];
    private static readonly string[] LeafKeys = ["type", "metric", "operator", "threshold"];

    #endregion

    #region Methods...

    /// <summary>
    /// Checks and validates the configuration.
    /// </summary>
    /// <param name="configuration">The raw configuration object from the envelope.</param>
    /// <returns>A valid <see cref="CheckResult{T}"/> with the values, or an invalid <see cref="CheckResult{T}"/> with a list of all the errors.</returns>
    public CheckResult<CheckedConfiguration> Validate(RawValue configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        List<string> errors = new();

        // Validates the keys
        if (!CheckKeys(configuration, RequiredKeys, Root, errors))
            return CheckResult<CheckedConfiguration>.Invalid(errors);

        // Validates the sections from the envelope
        string datasetVersion = ReadString(configuration, "datasetVersion", Root, errors);
        string grouping = ReadString(configuration, "grouping", Root, errors);
        string priorityDefinition = ReadString(configuration, "priorityDefinition", Root, errors);
        long seed = ReadWhole(configuration, "seed", Root, errors) ?? 0;
        ReadWhole(configuration, "positiveClass", Root, errors);
        bool synthetic = ReadBool(configuration, "synthetic", Root, errors);
        int rounding = ReadRounding(configuration, errors);

        (AnalysisWindow? baseline, AnalysisWindow? current) = ReadWindows(configuration, errors);
        CheckOtherOptionKeys(configuration, errors);
        List<RuleRootSpec> ruleTrees = ReadRuleTrees(configuration, errors);
        Dictionary<string, IReadOnlyList<string>> rankingModes = ReadRankingModes(configuration, errors);

        if (errors.Count > 0 || baseline is null || current is null)
            return CheckResult<CheckedConfiguration>.Invalid(errors.Count > 0 ? errors : [$"{Root}.windows is invalid"]);

        return CheckResult<CheckedConfiguration>.Valid(new CheckedConfiguration(datasetVersion, seed, synthetic, grouping, priorityDefinition, baseline, current, rounding, ruleTrees, rankingModes));
    }

    #region Section Validation...

    /// <summary>
    /// Validates the "roundingDecimalPlaces" section.
    /// </summary>
    /// <remarks>
    /// Valid if a whole number between 0 and 15.
    /// </remarks>
    /// <param name="configuration">The configuration to validate.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    /// <returns>The valid rouding decimal places, or 0 if invalid.</returns>
    private static int ReadRounding(RawValue configuration, List<string> errors)
    {
        long? decimalPlaces = ReadWhole(configuration, "roundingDecimalPlaces", Root, errors);

        if (decimalPlaces is null) return 0;
        if (decimalPlaces < 0 || decimalPlaces > MaxRoundingDecimalPlaces)
        {
            errors.Add($"{Root}.roundingDecimalPlaces must be 0 to {MaxRoundingDecimalPlaces}, got {decimalPlaces}");
            return 0;
        }

        return (int)decimalPlaces.Value;
    }

    /// <summary>
    /// Validates both the baseline and current <see cref="AnalysisWindow"/> objects.
    /// </summary>
    /// <remarks>
    /// Valid if both windows are valid, with the correct convention, and there are no overlaps.
    /// </remarks>
    /// <param name="configuration">The configuration to validate.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    /// <returns>A tuple object containing both valid <see cref="AnalysisWindow"/> objects, or <see langword="null"/> if invalid.</returns>
    private static (AnalysisWindow? Baseline, AnalysisWindow? Current) ReadWindows(RawValue configuration, List<string> errors)
    {
        const string path = Root + ".windows";

        if (!configuration.TryGet("windows", out RawValue windows) || !CheckKeys(windows, WindowsKeys, path, errors))
            return (null, null);

        if (windows.TryGet("endpointConvention", out RawValue convention) && !(convention.TryGetString(out string text) && text == EndpointConvention))
            errors.Add($"{path}.endpointConvention must be \"{EndpointConvention}\", got {convention.Describe()}");

        // Validates each analysis window individually
        AnalysisWindow? baseline = ReadWindow(windows, "baseline", path, errors);
        AnalysisWindow? current = ReadWindow(windows, "current", path, errors);

        // Checks if both analysis windows overlap
        if (baseline is not null && current is not null && baseline.StartUtc < current.EndUtc && current.StartUtc < baseline.EndUtc)
            errors.Add($"{path}: baseline and current overlap");

        return (baseline, current);
    }

    /// <summary>
    /// Validates a singular <see cref="AnalysisWindow"/> object.
    /// </summary>
    /// <remarks>
    /// Valid if it has exact values for startUtc and endUtc, both in UTC, and endUtc is after start.
    /// </remarks>
    /// <param name="windows">The raw value to validate.</param>
    /// <param name="name">Which window is being checked (baseline or current).</param>
    /// <param name="parentPath">The parent path.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    /// <returns>The valid <see cref="AnalysisWindow"/>, or <see langword="null"/> if invalid.</returns>
    private static AnalysisWindow? ReadWindow(RawValue windows, string name, string parentPath, List<string> errors)
    {
        string path = $"{parentPath}.{name}";

        if (!windows.TryGet(name, out RawValue window) || !CheckKeys(window, WindowKeys, path, errors))
            return null;

        DateTime? start = ReadTimestamp(window, "startUtc", path, errors);
        DateTime? end = ReadTimestamp(window, "endUtc", path, errors);

        if (start is null || end is null)
            return null;

        if (end <= start)
        {
            errors.Add($"{path}: endUtc must be after startUtc");
            return null;
        }

        return new AnalysisWindow(start.Value, end.Value);
    }

    /// <summary>
    /// Validates keys that belong to other options.
    /// </summary>
    /// <param name="configuration">The configuration to validate.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    private static void CheckOtherOptionKeys(RawValue configuration, List<string> errors)
    {
        if (configuration.TryGet("featureRange", out RawValue featureRange))
            CheckRange(featureRange, $"{Root}.featureRange", errors);

        if (configuration.TryGet("sensorRanges", out RawValue sensorRanges))
        {
            if (sensorRanges.Kind is not RawKind.Object)
                errors.Add($"{Root}.sensorRanges must be an object, got {sensorRanges.Describe()}");
            else
                foreach (KeyValuePair<string, RawValue> sensor in sensorRanges.Properties)
                    CheckRange(sensor.Value, $"{Root}.sensorRanges.{sensor.Key}", errors);
        }

        long? cadence = ReadWhole(configuration, "sensorCadenceHours", Root, errors);
        if (cadence is <= 0)
            errors.Add($"{Root}.sensorCadenceHours must be more than 0, got {cadence}");

        long? staleAfter = ReadWhole(configuration, "staleAfterHours", Root, errors);
        if (staleAfter is < 0)
            errors.Add($"{Root}.staleAfterHours must be 0 or more, got {staleAfter}");

        ReadNumber(configuration, "sustainedIncreaseThreshold", Root, errors);
        ReadNumber(configuration, "dailyCompletenessMinimum", Root, errors);
    }

    /// <summary>
    /// Validates a range object.
    /// </summary>
    /// <remarks>
    /// Valid if finite minimum and maximum, and the minimum is not above the maximum.
    /// </remarks>
    /// <param name="range">The range to validate.</param>
    /// <param name="path">The path name.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    private static void CheckRange(RawValue range, string path, List<string> errors)
    {
        if (range.Kind is not RawKind.Object)
        {
            errors.Add($"{path} must be an object, got {range.Describe()}");
            return;
        }

        foreach (string key in RangeKeys)
            if (!range.TryGet(key, out _))
                errors.Add($"{path}: missing '{key}'");

        double? minimum = ReadNumber(range, "minimum", path, errors);
        double? maximum = ReadNumber(range, "maximum", path, errors);

        if (minimum > maximum)
            errors.Add($"{path}: minimum ({minimum}) is greater than maximum ({maximum})");
    }

    /// <summary>
    /// Validates and gets the value of the rule trees.
    /// </summary>
    /// <remarks>
    /// Valid if it is a non-empty array of roots.
    /// </remarks>
    /// <param name="configuration">The configuration to validate.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    /// <returns>A list of all the valid <see cref="RuleRootSpec"/> objects.</returns>
    private static List<RuleRootSpec> ReadRuleTrees(RawValue configuration, List<string> errors)
    {
        const string path = Root + ".ruleTrees";
        List<RuleRootSpec> roots = new();

        if (!configuration.TryGet("ruleTrees", out RawValue trees))
            return roots;

        if (trees.Kind is not RawKind.Array)
        {
            errors.Add($"{path} must be an array, got {trees.Describe()}");
            return roots;
        }

        if (trees.Items.Count == 0)
        {
            errors.Add($"{path} needs at least one rule tree");
            return roots;
        }

        for (int i = 0; i < trees.Items.Count; i++)
        {
            RuleRootSpec? root = ReadRoot(trees.Items[i], $"{path}[{i}]", errors);
            if (root is not null)
                roots.Add(root);
        }

        return roots;
    }

    /// <summary>
    /// Validates and gets the value of a singular root. 
    /// </summary>
    /// <remarks>
    /// Valid if contains exactly id, severity, and tree, and are all valid.
    /// </remarks>
    /// <param name="raw">The raw value to validate.</param>
    /// <param name="path">The path name.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    /// <returns>A valid <see cref="RuleRootSpec"/>, or <see langword="null"/> if invalid.</returns>
    private static RuleRootSpec? ReadRoot(RawValue raw, string path, List<string> errors)
    {
        int currentErrorsCount = errors.Count; // Gets the amount of errors before going through validation

        if (!CheckKeys(raw, RootKeys, path, errors)) return null;

        string id = ReadString(raw, "id", path, errors);
        long? severity = ReadWhole(raw, "severity", path, errors);

        if (severity is < int.MinValue or > int.MaxValue)
            errors.Add($"{path}.severity is out of range, got {severity}");

        RuleNodeSpec? tree = raw.TryGet("tree", out RawValue rawTree) ? ReadNode(rawTree, $"{path}.tree", errors) : null;

        if (errors.Count > currentErrorsCount || severity is null || tree is null)
            return null;

        return new RuleRootSpec(id, (int)severity.Value, tree);
    }

    /// <summary>
    /// Validates and gets the value of a singular tree node.
    /// </summary>
    /// <remarks>
    /// Validates as a group or leaf accordingly.
    /// </remarks>
    /// <param name="raw">The raw value to validate.</param>
    /// <param name="path">The path name.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    /// <returns>A valid <see cref="RuleRootSpec"/>, or <see langword="null"/> if invalid.</returns>
    private static RuleNodeSpec? ReadNode(RawValue raw, string path, List<string> errors)
    {
        if (raw.Kind is not RawKind.Object)
        {
            errors.Add($"{path} must be an object, got {raw.Describe()}");
            return null;
        }

        if (!raw.TryGet("type", out RawValue typeValue) || !typeValue.TryGetNonEmptyString(out string type))
        {
            errors.Add($"{path} needs a \"type\" string");
            return null;
        }

        return type is AndRule.RuleType or OrRule.RuleType
            ? ReadGroup(raw, type, path, errors)
            : ReadLeaf(raw, type, path, errors);
    }

    /// <summary>
    /// Validates and gets the value of a group tree node.
    /// </summary>
    /// <remarks>
    /// Valid if contains excatly type and children.
    /// </remarks>
    /// <param name="raw">The raw value to validate.</param>
    /// <param name="type">The group's type (AND or OR).</param>
    /// <param name="path">The path name.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    /// <returns>A valid <see cref="GroupRuleSpec"/>, or <see langword="null"/> if invalid.</returns>
    private static GroupRuleSpec? ReadGroup(RawValue raw, string type, string path, List<string> errors)
    {
        int currentErrorsCount = errors.Count; // Gets the amount of errors before going through validation
        bool hasChildrenConfig = raw.TryGet("children", out RawValue children);

        if (!CheckKeys(raw, GroupKeys, path, errors) || !hasChildrenConfig)
            return null;

        if (children.Kind is not RawKind.Array)
        {
            errors.Add($"{path}.children must be an array, got {children.Describe()}");
            return null;
        }

        List<RuleNodeSpec> specs = new();
        for (int i = 0; i < children.Items.Count; i++)
        {
            RuleNodeSpec? child = ReadNode(children.Items[i], $"{path}.children[{i}]", errors);
            if (child is not null)
                specs.Add(child);
        }

        return errors.Count > currentErrorsCount ? null : new GroupRuleSpec(type, specs);
    }

    /// <summary>
    /// Validates and gets the value of a leaf tree node.
    /// </summary>
    /// <remarks>
    /// Valid if it has exactly type, metric, operator and threshold, with correct JSON types.
    /// </remarks>
    /// <param name="raw">The raw value to validate.</param>
    /// <param name="type">The type.</param>
    /// <param name="path">The path name.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    /// <returns>A valid <see cref="LeafRuleSpec"/>, or <see langword="null"/> if invalid.</returns>
    private static LeafRuleSpec? ReadLeaf(RawValue raw, string type, string path, List<string> errors)
    {
        int currentErrorsCount = errors.Count; // Gets the amount of errors before going through validation

        if (!CheckKeys(raw, LeafKeys, path, errors)) return null;

        string metric = ReadString(raw, "metric", path, errors);
        string op = ReadString(raw, "operator", path, errors);
        double? threshold = ReadNumber(raw, "threshold", path, errors);

        if (errors.Count > currentErrorsCount || threshold is null) return null;

        return new LeafRuleSpec(type, metric, op, threshold.Value);
    }

    /// <summary>
    /// Validates and gets the value of the ranking modes.
    /// </summary>
    /// <remarks>
    /// Valid if it is a non-empty object, and if each mode contains a non-empty array of key strings.
    /// </remarks>
    /// <param name="configuration">The configuration to validate.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    /// <returns>A dictionary of all valid ranking modes.</returns>
    private static Dictionary<string, IReadOnlyList<string>> ReadRankingModes(RawValue configuration, List<string> errors) 
    {
        const string path = Root + ".rankingModes";
        var modes = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);

        if (!configuration.TryGet("rankingModes", out RawValue raw))
            return modes;

        if (raw.Kind is not RawKind.Object)
        {
            errors.Add($"{path} must be an object, got {raw.Describe()}");
            return modes;
        }

        if (raw.Properties.Count == 0)
        {
            errors.Add($"{path} needs at least one ranking mode");
            return modes;
        }

        // Checks each mode in the raw value's properties
        foreach (KeyValuePair<string, RawValue> mode in raw.Properties)
        {
            string modePath = $"{path}.{mode.Key}";

            if (modes.ContainsKey(mode.Key))
            {
                errors.Add($"{path}: '{mode.Key}' appears more than once");
                continue;
            }

            if (mode.Value.Kind is not RawKind.Array || mode.Value.Items.Count == 0)
            {
                errors.Add($"{modePath} must be a non-empty array of keys, got {mode.Value.Describe()}");
                continue;
            }

            var keys = new List<string>();
            for (int i = 0; i < mode.Value.Items.Count; i++)
            {
                if (mode.Value.Items[i].TryGetNonEmptyString(out string key))
                    keys.Add(key);
                else
                    errors.Add($"{modePath}[{i}] must be a string, got {mode.Value.Items[i].Describe()}");
            }

            modes[mode.Key] = keys;
        }

        return modes;
    }

    #endregion

    #region Helpers...

    /// <summary>
    /// Checks if the envelope's keys are valid.
    /// </summary>
    /// <param name="value">The raw value to check.</param>
    /// <param name="expectedKeys">The keys that are expected to be present.</param>
    /// <param name="path">The path name.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    /// <returns><see langword="true"/> if all keys were found. <see langword="false"/> if there are missing, unknown or duplicate keys, or if the raw value is not an object.</returns>
    private static bool CheckKeys(RawValue value, string[] expectedKeys, string path, List<string> errors)
    {
        // Checks if the raw value is of kind object
        if (value.Kind is not RawKind.Object)
        {
            errors.Add($"{path} must be an object, got {value.Describe()}");
            return false;
        }

        // Checks that the raw value contains all the expected keys
        foreach (string key in expectedKeys)
            if (!value.TryGet(key, out _))
                errors.Add($"{path}: missing '{key}'");

        // Checks if there are no unknown or duplicate keys
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, RawValue> property in value.Properties)
        {
            if (!seen.Add(property.Key))
                errors.Add($"{path}: '{property.Key}' appears more than once");
            else if (Array.IndexOf(expectedKeys, property.Key) < 0)
                errors.Add($"{path}: unknown property '{property.Key}'");
        }

        return true;
    }

    /// <summary>
    /// Validates and gets the string value of a given key.
    /// </summary>
    /// <param name="obj">The object to check and validate.</param>
    /// <param name="key">The key to retrieve.</param>
    /// <param name="path">The path name.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    /// <returns>The string value of the given key if valid, or "" if invalid.</returns>
    private static string ReadString(RawValue obj, string key, string path, List<string> errors)
    {
        if (!obj.TryGet(key, out RawValue value))
            return "";

        if (value.TryGetString(out string text))
            return text;

        errors.Add($"{path}.{key} must be a string, got {value.Describe()}");
        return "";
    }

    /// <summary>
    /// Validates and gets whole number value of a given key.
    /// </summary>
    /// <param name="obj">The object to check and validate.</param>
    /// <param name="key">The key to retrieve.</param>
    /// <param name="path">The path name.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    /// <returns>The whole number value of the given key if valid, or <see langword="null"/> if invalid.</returns>
    private static long? ReadWhole(RawValue obj, string key, string path, List<string> errors)
    {
        if (!obj.TryGet(key, out RawValue value))
            return null;

        if (value.TryGetWholeNumber(out long number))
            return number;

        errors.Add($"{path}.{key} must be a whole number, got {value.Describe()}");
        return null;
    }

    /// <summary>
    /// Validates and gets the number value of a given key.
    /// </summary>
    /// <param name="obj">The object to check and validate.</param>
    /// <param name="key">The key to retrieve.</param>
    /// <param name="path">The path name.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    /// <returns>The number value of the given key, or <see langword="null"/> if invalid.</returns>
    private static double? ReadNumber(RawValue obj, string key, string path, List<string> errors)
    {
        if (!obj.TryGet(key, out RawValue value))
            return null;

        if (value.TryGetDouble(out double number))
            return number;

        errors.Add($"{path}.{key} must be a finite number, got {value.Describe()}");
        return null;
    }

    /// <summary>
    /// Validates and gets the boolean value of a given key.
    /// </summary>
    /// <param name="obj">The object to check and validate.</param>
    /// <param name="key">The key to retrieve.</param>
    /// <param name="path">The path name.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    /// <returns>The boolean value of the given key, or <see langword="false"/> if invalid.</returns>
    private static bool ReadBool(RawValue obj, string key, string path, List<string> errors)
    {
        if (!obj.TryGet(key, out RawValue value))
            return false;

        if (value.TryGetBool(out bool flag))
            return flag;

        errors.Add($"{path}.{key} must be true or false, got {value.Describe()}");
        return false;
    }

    /// <summary>
    /// Validates and gets the Timestamp value of a given key.
    /// </summary>
    /// <param name="obj">The object to check and validate.</param>
    /// <param name="key">The key to retrieve.</param>
    /// <param name="path">The path name.</param>
    /// <param name="errors">The list of errors to add to (if validation fails).</param>
    /// <returns>The timestamp value of the given key, or <see langword="null"/> if invalid.</returns>
    private static DateTime? ReadTimestamp(RawValue obj, string key, string path, List<string> errors)
    {
        if (!obj.TryGet(key, out RawValue value))
            return null;

        if (value.TryGetString(out string text) && UtcTimestamp.TryParse(text, out DateTime instant))
            return instant;

        errors.Add($"{path}.{key} must be a UTC timestamp ending in Z, got {value.Describe()}");
        return null;
    }

    #endregion

    #endregion
}