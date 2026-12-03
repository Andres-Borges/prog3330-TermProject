using System.Globalization;
using System.Numerics;
using Cca.Domain.Analysis;

// Created by Aden Hirdes on 2026-12-02

// TODO: Write docu comments

namespace Cca.Domain.Rules;

public abstract class LeafRule : IRule
{
    public abstract string TypeName { get; }
    
    public string Metric { get; }

    public ComparisonOperator Operator { get; }

    public double Threshold { get; }

    public IReadOnlyList<IRule> Children => [];

    protected virtual Outcome NotMetOutcome => Outcome.NoMatch;

    protected LeafRule(string metric, ComparisonOperator op, double threshold)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(metric);

        if (!double.IsFinite(threshold)) throw new ArgumentException("Threshold must be finite.", nameof(threshold));

        Metric = metric;
        Operator = op;
        Threshold = threshold;
    }

    public RuleResult Evaluate(MetricContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        double? value = context.Get(Metric);

        Outcome outcome = value is null ? Outcome.InsufficientData
            : Operator.Holds(value.Value, Threshold) ? Outcome.Match
            : NotMetOutcome;
        
        return new RuleResult(outcome, Explain(value));
    }

    public string Describe() => $"{TypeName} {Metric} {Operator.ToSymbol()} {Format(Threshold)}";

    protected virtual string Explain(double? value) => value is null
        ? $"{Metric} is undefined, so there isn't enough data"
        : $"{Metric} = {Format(value.Value)}, needs {Operator.ToSymbol()} {Format(Threshold)}";

    protected static string Format(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);

    protected static string Percent(double fraction) => (fraction * 100).ToString("+0.#;-0.#;0", CultureInfo.InvariantCulture) + "%";

    protected static string Points(double difference) => (difference * 100).ToString("+0.#;-0.#;0", CultureInfo.InvariantCulture) + "points";
}