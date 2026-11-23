using Cca.Domain.Records;

namespace Cca.Domain.Analysis;

// Created by Aden Hirdes on 2026-11-23

// TODO: Write docu comments

public readonly record struct WindowTotals(long Rows, long Views, long Likes, long Comments, long Shares, double WatchSeconds, double Exposure)
{
    public static WindowTotals Empty => default;

    public long Interactions => Likes + Comments + Shares;

    public Ratio Engagement => new(Interactions, Views);

    public Ratio Retention => new(WatchSeconds, Exposure);

    public WindowTotals Add(ContentRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        ContentMetrics metrics = record.Metrics;

        return new WindowTotals(Rows + 1, Views + metrics.Views, Likes + metrics.Likes,
            Comments + metrics.Comments, Shares + metrics.Shares, WatchSeconds + metrics.WatchSeconds,
            Exposure + metrics.Views * metrics.DurationSeconds
        );
    }

    public static WindowTotals operator +(WindowTotals a, WindowTotals b) => new(
        a.Rows + b.Rows, a.Views + b.Views, a.Likes + b.Likes, a.Comments + b.Comments,
        a.Shares + b.Shares, a.WatchSeconds + b.WatchSeconds, a.Exposure + b.Exposure
    );
}