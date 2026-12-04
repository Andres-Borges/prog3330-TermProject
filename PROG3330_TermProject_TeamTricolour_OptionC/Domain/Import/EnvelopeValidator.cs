//++ **Envelope Validator**
// Created by Andres Borges on 2026-12-03
//
// This class checks the outer object of a dataset file.

namespace Cca.Domain.Import;

/// <summary>
/// This class represents the envelope's checked values.
/// </summary>
/// <remarks>
/// At this moment, configuration is still raw.
/// </remarks>
public sealed class EnvelopeInfo
{
    #region Properties...

    /// <summary>
    /// The schema version of the envelope.
    /// </summary>
    /// <remarks>
    /// Always "1.0" once checked.
    /// </remarks>
    public string SchemaVersion { get; }

    /// <summary>
    /// The option of the envelope.
    /// </summary>
    /// <remarks>
    /// Always "C" once checked.
    /// </remarks>
    public string Option { get; }

    /// <summary>
    /// The time of the evaluation in UTC.
    /// </summary>
    public DateTime EvaluationTimeUtc { get; }

    /// <summary>
    /// The raw configuration.
    /// </summary>
    public RawValue Configuration { get; }

    #endregion

    #region Constructors...

    public EnvelopeInfo(string schemaVersion, string option, DateTime evaluationTimeUtc, RawValue configuration)
    {
        // Validates arguments...
        ArgumentNullException.ThrowIfNull(schemaVersion);
        ArgumentNullException.ThrowIfNull(option);
        ArgumentNullException.ThrowIfNull(configuration);

        SchemaVersion = schemaVersion;
        Option = option;
        EvaluationTimeUtc = evaluationTimeUtc;
        Configuration = configuration;
    }

    #endregion
}

/// <summary>
/// Checks a dataset's envelope against schema.json.
/// </summary>
/// <remarks>
/// This validator collects every problem instead of stopping at the first one, so that users can fix the file in one go.
/// </remarks>
public sealed class EnvelopeValidator
{
    // We use constant values to ensure consistency in this file
    #region Constant values...

    /// <summary>
    /// This is the only schema version this app reads.
    /// </summary>
    public const string SupportedSchemaVersion = "1.0";

    /// <summary>
    /// This is the only option this app reads.
    /// </summary>
    public const string SupportedOption = "C";

    private const string SchemaVersionKey = "schemaVersion";
    private const string OptionKey = "option";
    private const string EvaluationTimeKey = "evaluationTimeUtc";
    private const string ConfigurationKey = "configuration";
    private const string RecordsKey = "records";

    private static readonly string[] RequiredKeys =
        [SchemaVersionKey, OptionKey, EvaluationTimeKey, ConfigurationKey, RecordsKey];

    #endregion

    #region Methods...

    /// <summary>
    /// Checks and validates the envelope.
    /// </summary>
    /// <param name="envelope">The file's top-level JSON value.</param>
    /// <returns>The checked values, or every problem found.</returns>
    public CheckResult<EnvelopeInfo> Validate(RawValue envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        if (envelope.Kind is not RawKind.Object)
            return CheckResult<EnvelopeInfo>.Invalid([$"the file must contain a JSON object, not {envelope.Describe()}"]);

        var errors = new List<string>();
        CheckKeys(envelope, errors);

        string schemaVersion = CheckExactString(envelope, SchemaVersionKey, SupportedSchemaVersion, errors);
        string option = CheckExactString(envelope, OptionKey, SupportedOption, errors);

        DateTime evaluationTimeUtc = default;
        if (envelope.TryGet(EvaluationTimeKey, out RawValue time)
            && !(time.TryGetString(out string text) && UtcTimestamp.TryParse(text, out evaluationTimeUtc)))
        {
            errors.Add($"{EvaluationTimeKey} must be a UTC timestamp ending in Z, got {time.Describe()}");
        }

        if (envelope.TryGet(ConfigurationKey, out RawValue configuration) && configuration.Kind is not RawKind.Object)
            errors.Add($"{ConfigurationKey} must be an object, got {configuration.Describe()}");

        if (envelope.TryGet(RecordsKey, out RawValue records) && records.Kind is not RawKind.Array)
            errors.Add($"{RecordsKey} must be an array, got {records.Describe()}");

        if (errors.Count > 0)
            return CheckResult<EnvelopeInfo>.Invalid(errors);

        return CheckResult<EnvelopeInfo>.Valid(new EnvelopeInfo(schemaVersion, option, evaluationTimeUtc, configuration));
    }

    /// <summary>
    /// This method reports every missing, unknown or repeated top-level key.
    /// </summary>
    /// <param name="envelope">The envelope to check.</param>
    /// <param name="errors">The list of errors to add to (if any validation fails).</param>
    private static void CheckKeys(RawValue envelope, List<string> errors)
    {
        // Checks if all required keys are present
        foreach (string key in RequiredKeys)
        {
            if (!envelope.TryGet(key, out _))
                errors.Add($"missing '{key}'");
        }

        // Checks if keys do not appear more than once, and there are not unknown keys
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, RawValue> property in envelope.Properties)
        {
            if (!seen.Add(property.Key))
                errors.Add($"'{property.Key}' appears more than once");
            else if (Array.IndexOf(RequiredKeys, property.Key) < 0)
                errors.Add($"unknown property '{property.Key}'");
        }
    }

    /// <summary>
    /// This method checks a key that must be one exact string value.
    /// </summary>
    /// <param name="envelope">The envelope to check.</param>
    /// <param name="key">The key.</param>
    /// <param name="expectedValue">The string value that is expected.</param>
    /// <param name="errors">The list of errors to add to (if any validation fails).</param>
    /// <returns>The valid value, or "" when missing or wrong.</returns>
    private static string CheckExactString(RawValue envelope, string key, string expectedValue, List<string> errors)
    {
        if (!envelope.TryGet(key, out RawValue value))
            return "";

        if (value.TryGetString(out string text) && text == expectedValue)
            return text;

        errors.Add($"unsupported {key}: expected \"{expectedValue}\", got {value.Describe()}");
        return "";
    }

    #endregion
}