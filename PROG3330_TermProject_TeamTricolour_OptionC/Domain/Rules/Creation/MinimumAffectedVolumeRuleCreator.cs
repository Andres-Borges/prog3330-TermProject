// Created by Aden Hirdes on 2026-12-12

namespace Cca.Domain.Rules.Creation;

public sealed class MinimumAffectedVolumeRuleCreator : LeafRuleCreator
{
    public override string TypeName => MinimumAffectedVolumeRule.RuleType;

    protected override void ValidateThreshold(double threshold)
    {
        if (threshold < 0 || Math.Floor(threshold) != threshold)
            throw new InvalidRuleSpecException("MinimumAffectedVolume threshold has to be a whole number, 0 or more");
    }

    protected override LeafRule CreateRule(string metric, ComparisonOperator op, double threshold) => new MinimumAffectedVolumeRule(metric, op, threshold);
}
