// created by Jess Nguyen 2026-12-01

using System;

namespace Cca.Domain.Records;

// Separates records into two periods for comparison.
// Baseline represents the earlier period.
// Current represents the more recent period.

public enum Cohort
{
    Baseline,
    Current
}

// Stores information that describes the content record.
// Topic and Format allow Aden to group similar content together.
// PeriodStartUtc and PeriodEndUtc describe the reporting period.

public sealed class ContentTags
{
    public string ContentId { get; }
    public string Topic { get; }
    public string Format { get; }

    public DateTime PeriodStartUtc { get; }
    public DateTime PeriodEndUtc { get; }

    public Cohort Cohort { get; }

    public ContentTags(
        string contentId,
        string topic,
        string format,
        DateTime periodStartUtc,
        DateTime periodEndUtc,
        Cohort cohort)
    {
        ContentId = contentId;
        Topic = topic;
        Format = format;
        PeriodStartUtc = periodStartUtc;
        PeriodEndUtc = periodEndUtc;
        Cohort = cohort;
    }
}