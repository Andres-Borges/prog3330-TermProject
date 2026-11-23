namespace Cca.Domain.Rules;

// Created by Aden Hirdes on 2026-11-23

/// <summary>
/// What a rules says about one group and why. A group's result keeps its children's results,
/// So anything relevant comes from one evaluation instead of being broken up.
/// </summary>
public sealed class RuleResult
{
    /// <summary>
    /// The rule's answer for that group.
    /// </summary>
    public Outcome Outcome { get; }

    /// <summary>
    /// Why the rule said that, e.g. "retention = 0.25, needs 0.4"
    /// </summary>
    public string Explanation { get; }

    /// <summary>
    /// The children's results, lined up with Children. Empty for leaves. 
    /// </summary>
    public IReadOnlyList<RuleResult> Children { get; }

    /// <summary> Creates a result. </summary>
    /// <param name="outcome"> The rule's answer. </param>
    /// <param name="explanation"> The reason in plain language.
    /// For a leaf it should name the metric, its values, and any threshold.
    /// </param>
    /// <param name="children"> The children's results for a group, in the same order as the children.
    /// Leaves shouldn't have this because they do not have children.
    /// </param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="explanation" /> is null or blank.
    /// </exception>
    public RuleResult(Outcome outcome, string explanation, IReadOnlyList<RuleResult>? children = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(explanation);

        Outcome = outcome;
        Explanation = explanation;
        Children = children ?? [];
    } 
}