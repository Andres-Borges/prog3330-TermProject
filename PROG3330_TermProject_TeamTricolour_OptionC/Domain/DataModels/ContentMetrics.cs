// created by Jess Nguyen 2026-12-01

using System;
namespace Cca.Domain.Records;
// Stores the numerical metrics of a content record.
// Andres reads these values from the JSON dataset.
// Aden uses them to calculate engagement, retention and other metrics.
//
// Properties are read-only because accepted records should not
// be modified after being added to the collection and AVL index.

public sealed class ContentMetrics
{
    public long Views { get; }
    public long Likes { get; }
    public long Comments { get; }
    public long Shares { get; }
    public double WatchSeconds { get; }
    public double DurationSeconds { get; }

    public ContentMetrics(
        long views,
        long likes,
        long comments,
        long shares,
        double watchSeconds,
        double durationSeconds)
    {
        Views = views;
        Likes = likes;
        Comments = comments;
        Shares = shares;
        WatchSeconds = watchSeconds;
        DurationSeconds = durationSeconds;
    }
}