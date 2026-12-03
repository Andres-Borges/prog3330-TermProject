using Cca.Domain.Analysis;

// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Rules;

public abstract class GroupRule : IRule
{
    public abstract string TypeName { get; }

    public IReadOnlyList<IRule> Children { get; }

    protected GroupRule(IEnumerable<IRule> children)
    {
        ArgumentNullException.ThrowIfNull(children);

        IRule[] copy = [.. children];

        if (copy.Length == 0) throw new ArgumentException("A group needs at least one child.", nameof(children));

        foreach (IRule child in copy)
            ArgumentNullException.ThrowIfNull(child, nameof(children));
        

        Children = Array.AsReadOnly(copy);
    }

    public RuleResult Evaluate(MetricContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var results = new RuleResult[Children.Count];

        for (int i = 0; i < Children.Count; i++)
            results[i] = Children[i].Evaluate(context);
        
        Outcome outcome = Combine(results);

        return new RuleResult(outcome, Summarize(results), results);
    }

    public string Describe() => $"{TypeName} ({Children.Count} children)";

    protected abstract Outcome Combine(IReadOnlyList<RuleResult> results);

    private string Summarize(IReadOnlyList<RuleResult> results)
    {
        int match = 0, noMatch = 0, insufficient = 0;
        foreach (RuleResult result in results)
        {
            if (result.Outcome == Outcome.Match) match++;
            else if (result.Outcome == Outcome.NoMatch) noMatch++;
            else insufficient++;
        }

        return $"{TypeName} of {results.Count}: {match} Match, {noMatch} NoMatch, {insufficient} InsufficientData";
    }
}