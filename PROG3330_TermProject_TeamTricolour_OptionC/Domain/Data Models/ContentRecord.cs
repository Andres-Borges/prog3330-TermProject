// Created by Jess Nguyen 2026-12-01

using System;

// Represents one accepted record from the content creator dataset.
// Combines the record's basic information, metrics and tags.
//
// The same ContentRecord object is stored in both RecordList
// and AvlIndex, so we do not need to create two copies.
//
// Andres creates the record after validation.
// RecordStore manages its storage.
// Aden uses the record for analysis.

namespace Cca.Domain.Records;

public sealed class ContentRecord
{
    // Unique record ID used by the AVL index.
    // Uses long because the dataset requires 64-bit IDs.
    public long Id { get; }

    public DateTime TimestampUtc { get; }
    public string EntityId { get; }
    public string Kind { get; }

    public ContentMetrics Metrics { get; }
    public ContentTags Tags { get; }

    // Combines topic and format into one group key.
    // Example: topic-0/format-0
    // Used to group records for analysis.
    public string GroupKey => $"{Tags.Topic}/{Tags.Format}";

    public ContentRecord(
        long id,
        DateTime timestampUtc,
        string entityId,
        string kind,
        ContentMetrics metrics,
        ContentTags tags)
    {
        Id = id;
        TimestampUtc = timestampUtc;
        EntityId = entityId;
        Kind = kind;

        // Every record must have metrics and tags.
        Metrics = metrics
            ?? throw new ArgumentNullException(nameof(metrics));

        Tags = tags
            ?? throw new ArgumentNullException(nameof(tags));
    }
}