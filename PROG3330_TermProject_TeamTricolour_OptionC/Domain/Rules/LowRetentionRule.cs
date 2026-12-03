// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Rules;

public sealed class LowRetentionRule : LeafRule
{
    public const string RuleType = "LowRetention";

    public override string TypeName => RuleType;

    public LowRetentionRule(string metric, ComparisonOperator op, double threshold) : base(metric, op, threshold)
    {
        
    }
}