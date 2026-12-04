//++ **Record Validator**
// Created by Andres Borges on 2026-12-04
//
// This class checks and validates a record from the dataset's records array.

using Cca.Domain.Configuration;
using Cca.Domain.Records;

namespace Cca.Domain.Import;

/// <summary>
/// The result of a record check.
/// </summary>
/// <remarks>
/// If valid, contains the built record. If invalid, all the reasons that it got rejected.
/// </remarks>
public sealed class RecordCheck
{
    #region Properties...

    /// <summary>
    /// The accepted record, or <see langword="null"/> if rejected.
    /// </summary>
    public ContentRecord? Record { get; }

    /// <summary>
    /// The ID of the record.
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> if invalid.
    /// </remarks>
    public long? RecordId { get; }

    /// <summary>
    /// A list of all the reasons the record got reject.
    /// </summary>
    /// <remarks>
    /// Comes from strings provided by <see cref="RejectionReasons"/>.
    /// </remarks>
    public IReadOnlyList<string> Reasons { get; }

    /// <summary>
    /// <see langword="true"/> if record passed every validation stage, else <see langword="false"/>.
    /// </summary>
    public bool IsValid => Record is not null;

    #endregion

    #region Constructors...

    // Private to ensure the use of the factory methods
    private RecordCheck(ContentRecord? record, long? recordId, IReadOnlyList<string> reasons)
    {
        Record = record;
        RecordId = recordId;
        Reasons = reasons;
    }

    #endregion

    #region Factory Methods...

    /// <summary>
    /// Represents a record that got accepted.
    /// </summary>
    /// <param name="record">The record checked.</param>
    /// <returns>The accepted <see cref="RecordCheck"/> object.</returns>
    public static RecordCheck Accepted(ContentRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return new RecordCheck(record, record.Id, []);
    }

    /// <summary>
    /// Represents a record that got rejected.
    /// </summary>
    /// <param name="recordId">The ID of the record that got rejected.</param>
    /// <param name="reasons">The read-only list of reasons for rejection.</param>
    /// <returns>The accepted <see cref="RecordCheck"/> object, with a list of all the reasons for rejection.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="reasons"/> is empty.</exception>
    public static RecordCheck Rejected(long? recordId, IReadOnlyList<string> reasons)
    {
        ArgumentNullException.ThrowIfNull(reasons);

        if (reasons.Count == 0)
            throw new ArgumentException("A rejected record needs at least one reason.", nameof(reasons));

        // We use a copy of the reasons list to ensure immutability
        return new RecordCheck(null, recordId, [.. reasons]);
    }

    #endregion
}

/// <summary>
/// Checks and validates one content-period record in four stages.
/// </summary>
public sealed class RecordValidator
{
    #region Constant values...

    /// <summary>
    /// This is the only record kind for Option C.
    /// </summary>
    public const string ContentPeriodKind = "content-period";

    private const string BaselineCohort = "baseline";
    private const string CurrentCohort = "current";

    private static readonly string[] RecordKeys = ["id", "timestampUtc", "entityId", "kind", "metrics", "tags"];
    private static readonly string[] MetricKeys = ["views", "likes", "comments", "shares", "watchSeconds", "durationSeconds"];
    private static readonly string[] CountMetrics = ["views", "likes", "comments", "shares"];
    private static readonly string[] TagKeys = ["contentId", "topic", "format", "periodStartUtc", "periodEndUtc", "cohort"];

    #endregion

    #region Fields...

    private readonly DateTime _currentStartUtc;
    private readonly DateTime _evaluationTimeUtc;

    #endregion

    #region Constructors...

    public RecordValidator(AnalysisWindow current, DateTime evaluationTimeUtc)
    {
        ArgumentNullException.ThrowIfNull(current);

        _currentStartUtc = current.StartUtc;
        _evaluationTimeUtc = evaluationTimeUtc;
    }

    #endregion

    #region Methods...

    /// <summary>
    /// Validates a record.
    /// </summary>
    /// <param name="raw">The raw record to validate.</param>
    /// <returns>A <see cref="RecordCheck"/> object containing the built record, if valid, or the record ID and a list of reasons it got rejected.</returns>
    public RecordCheck Validate(RawValue raw)
    {
        ArgumentNullException.ThrowIfNull(raw);
        long? id = raw.TryGet("id", out RawValue rawId) && rawId.TryGetInt64(out long parsedId) ? parsedId : null;

        // NOTE: After each stage, we check if there were any rejections. If so, we return without going through the remaining stages.
        // This ensures that a stage fully completes before we return, so that the user has all the reasons for rejection, but also prevents records from
        // going through all stages if they failed early.

        // Stage 1: SHAPE
        if (!raw.HasExactly(RecordKeys))
            return RecordCheck.Rejected(id, [RejectionReasons.RequiredOrUnknownFields]);

        List<string> reasons = new();

        // Stage 2: FIELDS
        if (id is null or < 1)
            reasons.Add(RejectionReasons.InvalidId);

        DateTime timestampUtc = default;
        bool hasTimestamp = Get(raw, "timestampUtc").TryGetString(out string timestampText)
            && UtcTimestamp.TryParse(timestampText, out timestampUtc);

        if (!hasTimestamp)
            reasons.Add(RejectionReasons.InvalidTimestamp);

        // An exception to the stage rule is an unknown kind, since the metric and tag names depend on it.
        if (!(Get(raw, "kind").TryGetString(out string kind) && kind == ContentPeriodKind))
        {
            reasons.Add(RejectionReasons.UnknownKind);
            return RecordCheck.Rejected(id, reasons);
        }

        if (!Get(raw, "entityId").TryGetNonEmptyString(out string entityId))
            reasons.Add(RejectionReasons.EmptyEntityId);

        RawValue metrics = Get(raw, "metrics");
        if (!metrics.HasExactly(MetricKeys))
            reasons.Add(RejectionReasons.InvalidMetricFields);

        RawValue tags = Get(raw, "tags");
        if (!HasValidTags(tags))
            reasons.Add(RejectionReasons.InvalidTagFields);

        if (reasons.Count > 0)
            return RecordCheck.Rejected(id, reasons);

        // Stage 3: METRIC VALUES
        foreach (KeyValuePair<string, RawValue> metric in metrics.Properties)
        {
            if (!metric.Value.TryGetDouble(out double value))
            {
                reasons.Add(RejectionReasons.NonNumericMetric);
                continue;
            }

            if (value < 0)
                reasons.Add(RejectionReasons.NegativeMetric);
            else if (Array.IndexOf(CountMetrics, metric.Key) >= 0 && !metric.Value.TryGetWholeNumber(out _))
                reasons.Add(RejectionReasons.NonIntegerCount);
        }

        if (reasons.Count > 0)
            return RecordCheck.Rejected(id, reasons);

        // Ensures every metric is a valid number, and every count a whole number
        long views = WholeMetric(metrics, "views");
        long likes = WholeMetric(metrics, "likes");
        long comments = WholeMetric(metrics, "comments");
        long shares = WholeMetric(metrics, "shares");
        double watchSeconds = NumberMetric(metrics, "watchSeconds");
        double durationSeconds = NumberMetric(metrics, "durationSeconds");

        // Stage 4: SEMANTICS
        string cohortText = TagText(tags, "cohort");
        Cohort? cohort = cohortText switch
        {
            BaselineCohort => Cohort.Baseline,
            CurrentCohort => Cohort.Current,
            _ => null
        };

        if (cohort is null)
            reasons.Add(RejectionReasons.UnknownCohort);

        string expectedCohort = timestampUtc < _currentStartUtc ? BaselineCohort : CurrentCohort;
        if (cohortText != expectedCohort)
            reasons.Add(RejectionReasons.CohortTimestampMismatch);

        if (timestampUtc >= _evaluationTimeUtc)
            reasons.Add(RejectionReasons.TimestampAtOrAfterEvaluation);

        if (durationSeconds <= 0 || watchSeconds > views * durationSeconds)
            reasons.Add(RejectionReasons.InvalidWatchTime);

        if (Math.Max(likes, Math.Max(comments, shares)) > views)
            reasons.Add(RejectionReasons.InteractionsExceedViews);

        bool hasPeriodStart = UtcTimestamp.TryParse(TagText(tags, "periodStartUtc"), out DateTime periodStartUtc);
        bool hasPeriodEnd = UtcTimestamp.TryParse(TagText(tags, "periodEndUtc"), out DateTime periodEndUtc);

        if (!(hasPeriodStart && hasPeriodEnd && periodStartUtc == timestampUtc && timestampUtc < periodEndUtc))
            reasons.Add(RejectionReasons.InvalidPeriod);

        if (reasons.Count > 0)
            return RecordCheck.Rejected(id, reasons);

        // ALL STAGES PASSED

        // We build the record and return it inside a valid RecordCheck object
        var validMetrics = new ContentMetrics(views, likes, comments, shares, watchSeconds, durationSeconds);
        var validTags = new ContentTags(TagText(tags, "contentId"), TagText(tags, "topic"), TagText(tags, "format"), periodStartUtc, periodEndUtc, cohort.GetValueOrDefault());
        var record = new ContentRecord(id.GetValueOrDefault(), timestampUtc, entityId, ContentPeriodKind, validMetrics, validTags);

        return RecordCheck.Accepted(record);
    }

    #region Helpers...

    /// <summary>
    /// Checks if the raw value has exactly the six tags, each with a non-empty string.
    /// </summary>
    /// <param name="tags">The tags to check.</param>
    /// <returns><see langword="true"/> if all the expected tags are present and have string values, else <see langword="false"/></returns>
    private static bool HasValidTags(RawValue tags)
    {
        if (!tags.HasExactly(TagKeys))
            return false;

        // Checks each property for a non-empty string value
        foreach (KeyValuePair<string, RawValue> tag in tags.Properties)
            if (!tag.Value.TryGetNonEmptyString(out _))
                return false;

        return true;
    }

    /// <summary>
    /// Gets a property that stage 1 and 2 proved is there.
    /// </summary>
    /// <param name="obj">The object that contains the property.</param>
    /// <param name="key">The property's key.</param>
    /// <returns>The wanted property, or JSON <see langword="null"/> if not found.</returns>
    private static RawValue Get(RawValue obj, string key)
        => obj.TryGet(key, out RawValue value) ? value : RawValue.FromNull();

    /// <summary>
    /// Retrieves the tag texts from a raw value.
    /// </summary>
    /// <param name="tags">The object that contains the tags.</param>
    /// <param name="key">The property's key.</param>
    /// <returns>The tag text, or "" if it cannot be found.</returns>
    private static string TagText(RawValue tags, string key)
        => Get(tags, key).TryGetString(out string text) ? text : "";

    /// <summary>
    /// Retrieves the whole metric values from a raw value.
    /// </summary>
    /// <param name="metrics">The object that contains the metrics.</param>
    /// <param name="key">The property's key.</param>
    /// <returns>The whole number metric values, or 0 if they cannot be found.</returns>
    private static long WholeMetric(RawValue metrics, string key)
        => Get(metrics, key).TryGetWholeNumber(out long value) ? value : 0;

    /// <summary>
    /// Retrieves the number values from a raw value.
    /// </summary>
    /// <param name="metrics">The object that contains the numbers.</param>
    /// <param name="key">The property's key.</param>
    /// <returns>The number values, or 0 if they cannot be found.</returns>
    private static double NumberMetric(RawValue metrics, string key)
        => Get(metrics, key).TryGetDouble(out double value) ? value : 0;

    #endregion

    #endregion
}