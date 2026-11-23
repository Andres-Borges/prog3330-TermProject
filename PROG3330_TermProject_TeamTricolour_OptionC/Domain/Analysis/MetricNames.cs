namespace Cca.Domain.Analysis;

// Created by Aden Hirdes on 2026-11-23

// TODO: Create the docu comments.

public static class MetricNames
{
    public const string BaselineCount = "baselineCount";

    public const string CurrentCount = "currentCount";

    public const string AllCount = "allCount";

    public const string Views = "views";

    public const string Likes = "likes";

    public const string Comments = "comments";

    public const string Shares = "shares";

    public const string WatchSeconds = "watchSeconds";

    public const string Shares = "shares";

    public const string BaselineViews = "baselineViews";

    public const string AffectedCount = "affectedCount";

    public const string EngagementRate = "engagementRate";

    public const string BaselineEngagementRate = "baselineEngagementRate";

    public const string Retention = "retention";

    public const string BaselineRetention = "baselineRetention";

    public const string ViewsChange = "viewsChange";
    
    public const string EngagementChange = "engagementChange";

    public const string RetentionChange = "retentionChange";

    public const string PriorityScore = "priorityScore";

    private static readonly HashSet<string> Known = new(StringComparer.Ordinal)
    {
        BaselineCount, CurrentCount, AllCount, Views, Likes, Comments, Shares, WatchSeconds,
        BaselineViews, AffectedCount, EngagementRate, BaselineEngagementRate, Retention,
        BaselineRetention, ViewsChange, EngagementChange, RetentionChange, PriorityScore
    };

    public static IReadOnlyCollection<string> All => Known;

    public static bool IsKnown(string? name) => name is not null && Known.Contains(name);

}