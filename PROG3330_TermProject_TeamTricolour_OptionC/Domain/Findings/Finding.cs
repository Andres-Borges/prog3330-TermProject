// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Findings;

public sealed class Finding
{
    public string Id { get; }
    public string RuleId { get; }
    public string EntityId { get; }
    public DateTime TimestampUtc { get; }
    public int Severity { get; }
    public double PriorityScore { get; }
    public long AffectedCount { get; }
    public string Explanation { get; }
    public IReadOnlyList<long> SupportingRecordIds { get; }

    public Finding(string id, string ruleId, string entityId, DateTime timestampUtc, int severity, double priorityScore, long affectedCount, string explanation, IReadOnlyList<long> supportingRecordIds)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(ruleId);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);
        ArgumentOutOfRangeException.ThrowIfLessThan(severity, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(severity, 3);

        if (!double.IsFinite(priorityScore)) throw new ArgumentException("Priority score has to be finite.", nameof(priorityScore));

        ArgumentOutOfRangeException.ThrowIfNegative(affectedCount);
        ArgumentException.ThrowIfNullOrWhiteSpace(explanation);
        ArgumentNullException.ThrowIfNull(supportingRecordIds);

        Id = id;
        RuleId = ruleId;
        EntityId = entityId;
        TimestampUtc = timestampUtc;
        Severity = severity;
        PriorityScore = priorityScore;
        AffectedCount = affectedCount;
        Explanation = explanation;
        SupportingRecordIds = [.. supportingRecordIds];
    }

    internal Finding WithRanking(int severity, double priorityScore) => new (Id, RuleId, EntityId, TimestampUtc, severity, priorityScore, AffectedCount, Explanation, SupportingRecordIds);
}