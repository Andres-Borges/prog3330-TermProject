using Cca.Domain.Analysis;
using Cca.Domain.Configuration;
using Cca.Domain.Findings;
using Cca.Domain.Records;
using Cca.Domain.Rules;

// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Application.Services;

public sealed class AnalysisService
{
    public IReadOnlyList<MetricContext> CalculateMetrics(IRecordSource records, AnalysisConfiguration config)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(config);

        return GroupAggregator.Build(records, config.Baseline, config.Current);
    }

    public AnalysisResult Analyze(IRecordSource records, AnalysisConfiguration config, DateTime evaluationTimeUtc, FindingsArray findings)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(findings);

        MetricContext[] groups = GroupAggregator.Build(records, config.Baseline, config.Current);
        
        var outcomes = new List<RootOutcome>();
        var newFindings = new List<Finding>();

        foreach (MetricContext group in groups)
        {
            foreach (RuleRoot root in config.Roots)
            {
                RuleResult result = root.Evaluate(group);
                outcomes.Add(new RootOutcome(group.GroupKey, root, result));

                if (result.Outcome == Outcome.Match) newFindings.Add(CreateFinding(root, group, result, evaluationTimeUtc, config.RoundingDecimalPlaces));
            }
        }
        
        findings.ReplaceAll(newFindings);

        return new AnalysisResult(groups, outcomes, newFindings.Count);
    }

    public AnalysisResult Refresh(IRecordSource records, AnalysisConfiguration config, DateTime evaluationTimeUtc, FindingsArray findings, AnalysisResult previous, IReadOnlyCollection<string> changedGroups)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(findings);
        ArgumentNullException.ThrowIfNull(previous);
        ArgumentNullException.ThrowIfNull(changedGroups);
        
        var changed = new HashSet<string>(changedGroups, StringComparer.Ordinal);

        MetricContext[] rebuilt = GroupAggregator.Build(records, config.Baseline, config.Current, onlyGroups: changed);
        MetricContext[] groups = MergeByKey(previous.Groups, rebuilt, changed);

        foreach (string key in changed)
            findings.RemoveGroup(key);
        
        var outcomes = new List<RootOutcome>();
        int added = 0;

        foreach (MetricContext group in groups)
        {
            bool isChanged = changed.Contains(group.GroupKey);

            foreach(RuleRoot root in config.Roots)
            {
                RuleResult result = root.Evaluate(group);
                outcomes.Add(new RootOutcome(group.GroupKey, root, result));

                if (!isChanged || result.Outcome != Outcome.Match) continue;

                findings.Add(CreateFinding(root, group, result, evaluationTimeUtc, config.RoundingDecimalPlaces));

                added++;
            }
        }

        return new AnalysisResult(groups, outcomes, added);
    }

    private static Finding CreateFinding(RuleRoot root, MetricContext group, RuleResult result, DateTime evaluationTimeUtc, int decimals)
    {
        var matched = new List<string>();
        CollectMatchedLeaves(result, matched);

        double priorityScore = Math.Round(group.PriorityScore, decimals, MidpointRounding.ToEven);

        string explanation = $"{root.Id} matched for {group.GroupKey}: " + string.Join("; ", matched);

        return new Finding($"{root.Id}|{group.GroupKey}", root.Id, group.GroupKey, evaluationTimeUtc, root.Severity, priorityScore, group.AffectedCount, explanation, group.SupportingRecordIds);
    }

    private static void CollectMatchedLeaves(RuleResult result, List<string> into)
    {
        if (result.Outcome != Outcome.Match) return;

        if (result.Children.Count == 0)
        {
            into.Add(result.Explanation);
            return;
        }

        foreach (RuleResult child in result.Children)
            CollectMatchedLeaves(child, into);
    }

    private static MetricContext[] MergeByKey(IReadOnlyList<MetricContext> previous, MetricContext[] rebuilt, HashSet<string> changed)
    {
        var merged = new List<MetricContext>(previous.Count + rebuilt.Length);
        int p = 0, r = 0;

        while (p < previous.Count || r < rebuilt.Length)
        {
            if (p < previous.Count && changed.Contains(previous[p].GroupKey))
            {
                p++;
                continue;
            }

            bool takePrevious = r == rebuilt.Length || (p < previous.Count && string.CompareOrdinal(previous[p].GroupKey, rebuilt[r].GroupKey) < 0);
            merged.Add(takePrevious ? previous[p++] : rebuilt[r++]);
        }

        return [.. merged];
    }
}