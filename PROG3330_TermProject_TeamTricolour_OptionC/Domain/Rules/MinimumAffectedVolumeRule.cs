// Created by Aden Hirdes on 2026-12-12

namespace Cca.Domain.Rules;

public sealed class MinimumAffectedVolumeRule : LeafRule
{
    public const string RuleType = "MinimumAffectedVolume";

    public override string TypeName => RuleType;

    public MinimumAffectedVolumeRule(string metric, ComparisonOperator op, double threshold) : base(metric, op, threshold)
    {

    }
}
