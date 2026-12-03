// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Rules.Creation;

public sealed class MinimumSampleRuleCreator : LeafRuleCreator
{
    public override string TypeName => MinimumSampleRule.RuleType;

    protected override void ValidateThreshold(double threshold)
    {
        if (threshold < 0 || Math.Floor(threshold) != threshold)
            throw new InvalidRuleSpecException("MinimumSample threshold has to be a whole number, 0 or more");
    }

    protected override LeafRule CreateRule(string metric, ComparisonOperator op, double threshold) => new MinimumSampleRule(metric, op, threshold);
}