// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Rules.Creation;

public sealed class RuleTreeBuildResult
{
    public IReadOnlyList<RuleRoot> Roots { get; }

    public IReadOnlyList<string> Errors { get; }

    public bool Succeeded => Errors.Count == 0;

    private RuleTreeBuildResult(IReadOnlyList<RuleRoot> roots, IReadOnlyList<string> errors)
    {
        Roots = roots;
        Errors = errors;
    }

    public static RuleTreeBuildResult Success(IReadOnlyList<RuleRoot> roots)
    {
        ArgumentNullException.ThrowIfNull(roots);

        return new RuleTreeBuildResult([.. roots], []);
    }

    public static RuleTreeBuildResult Failure(IReadOnlyList<string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        if (errors.Count == 0) throw new ArgumentException("A failure needs at least one error.", nameof(errors));

        return new RuleTreeBuildResult([], [.. errors]);
    }
}