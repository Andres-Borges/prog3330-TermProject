using Cca.Domain.Analysis;

namespace Cca.Domain.Rules;

// Created by Aden Hirdes on 2026-11-23

// TODO: Write docu comments

public interface IRule
{
    IReadOnlyList<IRule> Children { get; }

    RuleResult Evaluate(MetricContext context);

    string Describe();
}