using Cca.Domain.Analysis;

// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Rules.Creation;

public abstract class LeafRuleCreator
{
    public abstract string TypeName { get; }

    public IRule Create(LeafRuleSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (!string.Equals(spec.Type, TypeName, StringComparison.Ordinal))
            throw new ArgumentException($"{GetType().Name} can't build '{spec.Type}'.",
                nameof(spec));

        if (!MetricNames.IsKnown(spec.Metric)) throw new InvalidRuleSpecException($"unknown metric '{spec.Metric}'");

        if (!ComparisonOperators.TryParse(spec.Operator, out ComparisonOperator op)) throw new InvalidRuleSpecException($"unknown operator '{spec.Operator}'");
        
        if (!double.IsFinite(spec.Threshold)) throw new InvalidRuleSpecException("threshold has to be a finite number");

        ValidateThreshold(spec.Threshold);

        return CreateRule(spec.Metric, op, spec.Threshold);
    }

    protected virtual void ValidateThreshold(double threshold)
    {
        
    }

    protected abstract LeafRule CreateRule(string metric, ComparisonOperator op, double threshold);
}