using Cca.Domain.Analysis;
using Cca.Domain.Rules;

// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Application.Services;

public sealed class RuleInspector
{
    public InspectionResult Inspect(IReadOnlyList<RuleRoot> roots, IReadOnlyList<MetricContext> groups, string rootId, string groupKey)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(groups);

        RuleRoot? root = null;

        foreach (RuleRoot candidate in roots)
        {
            if (!string.Equals(candidate.Id, rootId, StringComparison.Ordinal)) continue;

            root = candidate;

            break;
        }

        if (root is null)
        {
            var ids = new List<string>(roots.Count);
            
            foreach (RuleRoot r in roots) ids.Add(r.Id);

            return InspectionResult.Problem($"Unknown rule '{rootId}'.", ids);
        }

        MetricContext? group = null;

        foreach (MetricContext candidate in groups)
        {
            if (!string.Equals(candidate.GroupKey, groupKey, StringComparison.Ordinal)) continue;

            group = candidate;

            break;
        }

        if (group is null)
        {
            var keys = new List<string>(groups.Count);

            foreach (MetricContext g in groups) keys.Add(g.GroupKey);

            return InspectionResult.Problem($"Unknown group '{groupKey}'.", keys);
        }

        RuleResult result = root.Evaluate(group);

        var nodes = new List<InspectedNode>();

        Flatten(root.Tree, result, 0, nodes);

        return InspectionResult.Ok(root, group.GroupKey, nodes, group.SupportingRecordIds);
    }

    private static void Flatten(IRule rule, RuleResult result, int depth, List<InspectedNode> nodes)
    {
        nodes.Add(new InspectedNode(depth, rule.Describe(), result));

        for (int i = 0; i < rule.Children.Count; i++)
        {
            Flatten(rule.Children[i], result.Children[i], depth + 1, nodes);
        }
    }
}