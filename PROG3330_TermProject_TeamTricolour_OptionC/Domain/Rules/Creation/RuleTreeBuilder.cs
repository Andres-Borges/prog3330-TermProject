// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments


namespace Cca.Domain.Rules.Creation;

public sealed class RuleTreeBuilder
{
    private readonly Dictionary<string, LeafRuleCreator> creators = new(StringComparer.Ordinal);

    public IReadOnlyCollection<string> SupportedLeafTypes => creators.Keys;

    public RuleTreeBuilder(IEnumerable<LeafRuleCreator> creators)
    {
        ArgumentNullException.ThrowIfNull(creators);

        foreach (LeafRuleCreator creator in creators)
        {
            ArgumentNullException.ThrowIfNull(creator, nameof(creators));

            if (!this.creators.TryAdd(creator.TypeName, creator)) throw new ArgumentException($"Two creators claim '{creator.TypeName}'.", nameof(creators));
        }
    }

    public RuleTreeBuildResult Build(IReadOnlyList<RuleRootSpec> specs)
    {
        ArgumentNullException.ThrowIfNull(specs);

        var roots = new List<RuleRoot>();
        var errors = new List<string>();
        var seenIds = new HashSet<string>(StringComparer.Ordinal);

        for (int i = 0; i < specs.Count; i++)
        {
            RuleRootSpec spec = specs[i];
            string path = $"ruleTrees[{i}]";
            int errorsBefore = errors.Count;

            if (spec is null)
            {
                errors.Add($"{path}: missing rule tree");
                continue;
            }

            if (string.IsNullOrWhiteSpace(spec.Id)) errors.Add($"{path}: id can't be blank");
            else if (!seenIds.Add(spec.Id)) errors.Add($"{path}: duplicate rule id '{spec.Id}'");

            if (spec.Severity is < 1 or > 3) errors.Add($"{path}: severity has to be 1, 2, or 3, not {spec.Severity}");

            IRule? tree = BuildNode(spec.Tree, path + ".tree", errors);

            // Only keep root if nothing went wrong anywhere within it
            if (tree is not null && errors.Count == errorsBefore) roots.Add(new RuleRoot(spec.Id, spec.Severity, tree));
        }

        return errors.Count > 0
            ? RuleTreeBuildResult.Failure(errors)
            : RuleTreeBuildResult.Success(roots);
    }

    private IRule? BuildNode(RuleNodeSpec? spec, string path, List<string> errors)
    {
        switch (spec)
        {
            case GroupRuleSpec group:
                return BuildGroup(group, path, errors);
            case LeafRuleSpec leaf:
                return BuildLeaf(leaf, path, errors);
            default:
                errors.Add($"{path}: missing rule node");
                return null;
        }
    }

    private IRule? BuildGroup(GroupRuleSpec spec, string path, List<string> errors)
    {
        // AND and OR are the Composite's types, the we check those names here
        bool isAnd = spec.Type == AndRule.RuleType;
        bool known = isAnd || spec.Type == OrRule.RuleType;

        if (!known) errors.Add($"{path}: unknown group type '{spec.Type}', expected AND or OR");

        if (spec.Children is null || spec.Children.Count == 0)
        {
            errors.Add($"{path}: {spec.Type} has no children");
            return null;
        }

        var children = new IRule[spec.Children.Count];
        bool allBuilt = true;

        for (int i = 0; i < children.Length; i++)
        {
            IRule? child = BuildNode(spec.Children[i], $"{path}.children[{i}]", errors);

            if (child is null) allBuilt = false;

            else children[i] = child;
        }

        if (!known || !allBuilt) return null;

        return isAnd ? new AndRule(children) : new OrRule(children);
    }

    private IRule? BuildLeaf(LeafRuleSpec spec, string path, List<string> errors)
    {
        if (spec.Type is null || !creators.TryGetValue(spec.Type, out LeafRuleCreator? creator))
        {
            errors.Add($"{path}: unknown leaf type '{spec.Type}'");

            return null;
        }

        try
        {
            return creator.Create(spec);
        }
        catch (InvalidRuleSpecException ex)
        {
            errors.Add($"{path}: {ex.Message}");

            return null;
        }
    }
}