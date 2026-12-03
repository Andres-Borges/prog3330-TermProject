// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Rules;

public sealed class LowEngagementRule : LeafRule
{
    public const string RuleType = "LowEngagement";

    public override string TypeName => RuleType;

    public LowEngagementRule(string metric, ComparisonOperator op, double threshold) : base(metric, op, threshold)
    {
        
    }
}