using Cca.Domain.Analysis;
using Cca.Domain.Rules;

// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Application.Services;

public sealed record RootOutcome(string GroupKey, RuleRoot Root, RuleResult Result);

public sealed class AnalysisResult
{
    public const string EmptyMessage = "Empty or insufficient data: there are no groups to analyze.";

    public IReadOnlyList<MetricContext> Groups { get; }

    public IReadOnlyList<RootOutcome> Outcomes { get; }

    public int FindingCount { get; }

    public bool IsEmpty => Groups.Count == 0;

    public int InsufficientCount
    {
        get
        {
            int count = 0;
            foreach (RootOutcome outcome in Outcomes)
                if (outcome.Result.Outcome == Outcome.InsufficientData) count++;
            
            return count;
        }
    }

    public AnalysisResult(IReadOnlyList<MetricContext> groups, IReadOnlyList<RootOutcome> outcomes, int findingCount)
    {
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(outcomes);
        ArgumentOutOfRangeException.ThrowIfNegative(findingCount);

        Groups = groups;
        Outcomes = outcomes;
        FindingCount = findingCount;
    }
}