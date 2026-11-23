using Cca.Domain.Analysis;

namespace Cca.Domain.Rules;

// Created by Aden Hirdes on 2026-11-23

// TODO: Write docu comments

public sealed class RuleRoot
{
    public string Id { get; }

    public int Severity { get; }

    public IRule Tree { get; }

    public RuleResult Evaluate(MetricContext context) => Tree.Evaluate(context);
}