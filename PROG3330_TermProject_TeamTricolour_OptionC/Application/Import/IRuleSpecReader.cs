using Cca.Domain.Rules.Creation;

// Created by Aden Hirdes on 2026-12-12

namespace Cca.Application.Import;

public interface IRuleSpecReader
{
    RuleSpecReadResult Read(string fullPath);
}

public sealed class RuleSpecReadResult
{
    public RuleRootSpec? Root { get; }

    public IReadOnlyList<string> Errors { get; }

    public bool Succeeded => Root is not null;

    private RuleSpecReadResult(RuleRootSpec? root, IReadOnlyList<string> errors)
    {
        Root = root;
        Errors = errors;
    }

    public static RuleSpecReadResult Success(RuleRootSpec root)
    {
        ArgumentNullException.ThrowIfNull(root);

        return new RuleSpecReadResult(root, []);
    }

    public static RuleSpecReadResult Failure(IReadOnlyList<string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        if (errors.Count == 0) throw new ArgumentException("A failure needs at least one error.", nameof(errors));

        return new RuleSpecReadResult(null, [.. errors]);
    }
}
