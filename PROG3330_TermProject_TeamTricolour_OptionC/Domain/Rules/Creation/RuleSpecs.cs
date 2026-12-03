// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Rules.Creation;

public sealed record RuleRootSpec(string Id, int Severity, RuleNodeSpec Tree);

public abstract record RuleNodeSpec(string Type);

public sealed record GroupRuleSpec(string Type, IReadOnlyList<RuleNodeSpec> Children) : RuleNodeSpec(Type);

public sealed record LeafRuleSpec(string Type, string Metric, string Operator, double Threshold) : RuleNodeSpec(Type);