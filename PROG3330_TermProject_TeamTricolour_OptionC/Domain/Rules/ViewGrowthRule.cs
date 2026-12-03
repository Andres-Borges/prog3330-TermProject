// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Rules;

public sealed class ViewGrowthRule : LeafRule
{
    public const string RuleType = "ViewGrowth";

    public override string TypeName => RuleType;

    public ViewGrowthRule(string metric, ComparisonOperator op, double threshold) : base(metric, op, threshold)
    {
        
    }

    protected override string Explain(double? value) => value is null
        ? $"{Metric} is undefined (no baseline values)"
        : $"{Metric} {Percent(value.Value)}, needs {Operator.ToSymbol()} {Percent(Threshold)}";
}