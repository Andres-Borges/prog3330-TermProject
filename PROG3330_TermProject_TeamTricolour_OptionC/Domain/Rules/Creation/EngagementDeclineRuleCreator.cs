// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Rules.Creation;

public sealed class EngagementDeclineRuleCreator : LeafRuleCreator
{
    public override string TypeName => EngagementDeclineRule.RuleType;

    protected override LeafRule CreateRule(string metric, ComparisonOperator op, double threshold) => new EngagementDeclineRule(metric, op, threshold);
}