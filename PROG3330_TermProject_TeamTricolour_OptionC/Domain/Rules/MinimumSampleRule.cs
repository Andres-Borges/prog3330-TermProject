// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Rules;

public sealed class MinimumSampleRule : LeafRule
{
    public const string RuleType = "MinimumSample";

    public override string TypeName => RuleType;

    protected override Outcome NotMetOutcome => Outcome.InsufficientData;

    public MinimumSampleRule(string metric, ComparisonOperator op, double threshold) : base(metric, op, threshold)
    {
        
    }

    protected override string Explain(double? value) => value is null
        ? $"{Metric} is missing, so there is not enough data."
        : $"{Metric} = {Format(value.Value)}, needs {Operator.ToSymbol()} {Format(Threshold)} reuquired to have enough data.";
}