// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Rules;

public sealed class AndRule : GroupRule
{
    public const string RuleType = "AND";

    public override string TypeName => RuleType;

    public AndRule(params IEnumerable<IRule> children) : base(children)
    {
        
    }

    protected override Outcome Combine(IReadOnlyList<RuleResult> results)
    {
        bool allMatch = true;
        foreach (RuleResult result in results)
        {
            // One NoMatch settles it, whatever the others said
            if (result.Outcome == Outcome.NoMatch) return Outcome.NoMatch;
            if (result.Outcome != Outcome.Match) allMatch = false;
        }

        return allMatch ? Outcome.Match : Outcome.InsufficientData;
    }
}