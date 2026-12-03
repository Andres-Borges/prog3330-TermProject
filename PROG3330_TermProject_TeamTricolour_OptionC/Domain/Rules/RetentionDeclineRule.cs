// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Rules;

public sealed class RetentionDeclineRule : LeafRule
{
    public const string RuleType = "RetentionDecline";

    public override string TypeName => RuleType;


    public RetentionDeclineRule(string metric, ComparisonOperator op, double threshold) : base(metric, op, threshold)
    {
        
    }

    protected override string Explain(double? value) => value is null
        ? $"{Metric} is undefined (missing current or baseline retention)"
        : $"{Metric} {Points(value.Value)}, needs {Operator.ToSymbol()} {Points(Threshold)}";
}