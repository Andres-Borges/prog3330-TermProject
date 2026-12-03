// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Rules;

public sealed class OrRule : GroupRule
{
    public const string RuleType = "OR";

    public override string TypeName => RuleType;

    public OrRule(params IEnumerable<IRule> children) : base(children)
    {
        
    }

    protected override Outcome Combine(IReadOnlyList<RuleResult> results)
    {
        bool allNoMatch = true;

        foreach (RuleResult result in results)
        {
            // One Match settles it, whatever the others said
            if (result.Outcome == Outcome.Match) return Outcome.Match;
            if (result.Outcome != Outcome.NoMatch) allNoMatch = false;
        }

        return allNoMatch ? Outcome.NoMatch : Outcome.InsufficientData;
    }
}