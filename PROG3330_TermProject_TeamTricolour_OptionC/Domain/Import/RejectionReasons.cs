//++ **Reject Reasons**
// Created by Andres Borges on 2026-12-01
//
// This static class provides exact reason strings for rejected records.

namespace Cca.Domain.Import;

/// <summary>
/// This static class provides exact reason strings for rejected records.
/// </summary>
/// <remarks>
/// Copied from expected_import_results.json and build_datasets.py (record_errors).
/// </remarks>
public static class RejectionReasons
{
    #region Stage 1: Shape...

    /// <summary>
    /// The record doesn't have exactly id, timestampUtc, entityId, kind, metrics and tags.
    /// </summary>
    public const string RequiredOrUnknownFields = "required record fields or unknown fields";

    #endregion

    #region Stage 2: Fields...

    /// <summary>
    /// The id isn't an integer literal from 1 to 9223372036854775807.
    /// </summary>
    public const string InvalidId = "id must be positive Int64";

    /// <summary>
    /// timestampUtc doesn't end in Z or isn't a real instant.
    /// </summary>
    public const string InvalidTimestamp = "invalid UTC timestamp";

    /// <summary>
    /// kind isn't "content-period". Validation stops after this one.
    /// </summary>
    public const string UnknownKind = "unknown kind";

    /// <summary>
    /// entityId is empty or not a string.
    /// </summary>
    public const string EmptyEntityId = "empty entityId";

    /// <summary>
    /// metrics is missing a field, has an extra one, or isn't an object.
    /// </summary>
    public const string InvalidMetricFields = "invalid metric fields";

    /// <summary>
    /// tags isn't exactly the six tags, or a tag is empty or not a string.
    /// </summary>
    public const string InvalidTagFields = "invalid tag fields";

    #endregion

    #region Stage 3: Metric values...

    /// <summary>
    /// A metric isn't a finite JSON number.
    /// </summary>
    public const string NonNumericMetric = "non-numeric metric";

    /// <summary>
    /// A metric is below 0.
    /// </summary>
    public const string NegativeMetric = "negative metric";

    /// <summary>
    /// views, likes, comments or shares has a fractional part.
    /// Ours, not the generator's: schema.json says counts are integers, but the generator never checks.
    /// </summary>
    public const string NonIntegerCount = "non-integer count";

    #endregion

    #region Stage 4: Semantics...

    /// <summary>
    /// cohort isn't "baseline" or "current".
    /// </summary>
    public const string UnknownCohort = "unknown cohort";

    /// <summary>
    /// cohort doesn't agree with the window the timestamp falls in.
    /// </summary>
    public const string CohortTimestampMismatch = "cohort/timestamp mismatch";

    /// <summary>
    /// timestampUtc is at or after evaluationTimeUtc.
    /// </summary>
    public const string TimestampAtOrAfterEvaluation = "timestamp at or after evaluation";

    /// <summary>
    /// durationSeconds is 0 or less, or watchSeconds is more than views * durationSeconds.
    /// </summary>
    public const string InvalidWatchTime = "invalid watch time";

    /// <summary>
    /// likes, comments or shares is more than views.
    /// </summary>
    public const string InteractionsExceedViews = "interactions exceed views";

    /// <summary>
    /// periodStartUtc isn't timestampUtc, periodEndUtc isn't after it, or either doesn't parse.
    /// </summary>
    public const string InvalidPeriod = "invalid period";

    #endregion

    #region Stage 5: Duplicates...

    /// <summary>
    /// The ID was already accepted, earlier in the file or before an append. Checked through the AVL index.
    /// </summary>
    public const string DuplicateId = "duplicate id";

    #endregion
}