using Cca.Application.Import;
using Cca.Application.Services;
using Cca.Domain.Analysis;
using Cca.Domain.Import;
using Cca.Domain.Rules;
using Cca.Domain.Rules.Creation;
using Cca.Infrastructure.Composition;
using Cca.Tests.Runner;
using Cca.Tests.Support;
using System.Text.Json;

// Created by Aden Hirdes on 2026-12-07
//
// Tests for the composite rules, the creators and the tree builder (RULE01 to RULE12)
// TODO: Write docu comments


namespace Cca.Tests.Rules;

public static class RuleTests
{
    private const ComparisonOperator Lt = ComparisonOperator.LessThan;
    private const ComparisonOperator Gt = ComparisonOperator.GreaterThan;
    private const ComparisonOperator Gte = ComparisonOperator.GreaterThanOrEqual;

    private static readonly MetricContext NoMetrics = MetricContext.FromValues("test/group", new Dictionary<string, double?>());

    public static IReadOnlyList<TestCase> All() => [
        new("RULE01", "each comparison leaf type gives Match and NoMatch", Rule01LeafMatchAndNoMatch),
        new("RULE02", "MinimumSample below its threshold is InsufficientData, at it's Match", Rule02MinimumSample),
        new("RULE03", "rule_boundaries.json leaf cases: 0.49, 0.5, 0.51 and null", Rule03LeafBoundaries),
        new("RULE04", "AND over all 9 pairs of child outcomes", Rule04AndTable),
        new("RULE05", "OR over all 9 pairs of child outcomes", Rule05OrTable),
        new("RULE06", "rule_boundaries.json AND/OR cases, plus nesting", Rule06CompositeBoundaries),
        new("RULE07", "the supplied trees on the sample match ruleOutcomes (all 12)", Rule07SampleOutcomes),
        new("RULE08", "an empty AND/OR is rejected by its constructor and by the loader", Rule08EmptyGroups),
        new("RULE09", "every supplied type has a creator, and bad names, IDs and severities are rejected", Rule09BuilderRejections),
        new("RULE10", "MinimumSample 2.5 and -1, NaN and infinity thresholds are rejected", Rule10BadThresholds),
        .. Rule11Contract(),
        new("RULE12", "editing the list passed into a group doesn't change the group", Rule12TreesCantChange)
    ];

    private static void Rule01LeafMatchAndNoMatch()
    {
        (LeafRule Rule, double Meets, double Misses)[] cases = [
            (new ViewGrowthRule(MetricNames.ViewsChange, Gt, 0.5), 1.817455, 0.003676),
            (new EngagementDeclineRule(MetricNames.EngagementChange, Lt, -0.25), -0.690468, 0.007564),
            (new LowEngagementRule(MetricNames.EngagementRate, Lt, 0.03), 0.028481, 0.094083),
            (new LowRetentionRule(MetricNames.Retention, Lt, 0.4), 0.25, 0.75),
            (new RetentionDeclineRule(MetricNames.RetentionChange, Lt, -0.2), -0.5, 0.0)
        ];

        foreach ((LeafRule rule, double meets, double misses) in cases)
        {
            RuleResult hit = rule.Evaluate(With(rule.Metric, meets));
            Check.Equal(Outcome.Match, hit.Outcome, $"{rule.TypeName} with {rule.Metric} = {meets}");
            Check.True(hit.Explanation.Contains(rule.Metric), $"{rule.TypeName}'s explanation should name {rule.Metric}");
            Check.Equal(0, hit.Children.Count, $"{rule.TypeName}'s result children");

            RuleResult miss = rule.Evaluate(With(rule.Metric, misses));
            Check.Equal(Outcome.NoMatch, miss.Outcome, $"{rule.TypeName} with {rule.Metric} = {misses}");
        }
    }

    private static void Rule02MinimumSample()
    {
        var rule = new MinimumSampleRule(MetricNames.CurrentCount, Gte, 5);
 
        Check.Equal(Outcome.InsufficientData, rule.Evaluate(With(MetricNames.CurrentCount, 4)).Outcome, "currentCount 4, needs >= 5");
        Check.Equal(Outcome.Match, rule.Evaluate(With(MetricNames.CurrentCount, 5)).Outcome, "currentCount 5, needs >= 5");
        Check.Equal(Outcome.Match, rule.Evaluate(With(MetricNames.CurrentCount, 25)).Outcome, "currentCount 25, needs >= 5");
        
        RuleResult missing = rule.Evaluate(With(MetricNames.CurrentCount, null));
        Check.Equal(Outcome.InsufficientData, missing.Outcome, "currentCount missing");
    }

    private static void Rule03LeafBoundaries()
    {
        JsonElement boundaries = DomainData.ReadJson(TestData.Fixture("rule_boundaries.json"));
        string metric = boundaries.GetProperty("metric").GetString()!;
        double threshold = boundaries.GetProperty("threshold").GetDouble();
        string? symbol = boundaries.GetProperty("operator").GetString();
 
        Check.True(ComparisonOperators.TryParse(symbol, out ComparisonOperator op), "rule_boundaries.json's operator should parse");
 
        // The comparison lives in LeafRule, so every comparison leaf type has to agree
        LeafRule[] leaves =
        [
            new ViewGrowthRule(metric, op, threshold),
            new EngagementDeclineRule(metric, op, threshold),
            new LowEngagementRule(metric, op, threshold),
            new LowRetentionRule(metric, op, threshold),
            new RetentionDeclineRule(metric, op, threshold),
        ];
 
        int checkedCases = 0;
        foreach (JsonElement testCase in boundaries.GetProperty("cases").EnumerateArray())
        {
            JsonElement value = testCase.GetProperty("value");
            double? input = value.ValueKind == JsonValueKind.Null ? null : value.GetDouble();
            Outcome expected = Enum.Parse<Outcome>(testCase.GetProperty("expected").GetString()!);
 
            foreach (LeafRule leaf in leaves)
            {
                Check.Equal(expected, leaf.Evaluate(With(metric, input)).Outcome, $"{leaf.TypeName} with {metric} = {input?.ToString() ?? "null"}");
            }
 
            checkedCases++;
        }
 
        Check.Equal(4, checkedCases, "leaf cases in rule_boundaries.json");
    }

    private static void Rule04AndTable()
    {
        // Row is the first child, column is the second: Match, NoMatch, InsufficientData
        Outcome[,] expected =
        {
            { Outcome.Match, Outcome.NoMatch, Outcome.InsufficientData },
            { Outcome.NoMatch, Outcome.NoMatch, Outcome.NoMatch },
            { Outcome.InsufficientData, Outcome.NoMatch, Outcome.InsufficientData },
        };
 
        CheckTable(expected, (a, b) => new AndRule(a, b), "AND");
    }

    private static void Rule05OrTable()
    {
        Outcome[,] expected =
        {
            { Outcome.Match, Outcome.Match, Outcome.Match },
            { Outcome.Match, Outcome.NoMatch, Outcome.InsufficientData },
            { Outcome.Match, Outcome.InsufficientData, Outcome.InsufficientData },
        };
 
        CheckTable(expected, (a, b) => new OrRule(a, b), "OR");
    }

    private static void Rule06CompositeBoundaries()
    {
        JsonElement boundaries = DomainData.ReadJson(TestData.Fixture("rule_boundaries.json"));
 
        int checkedCases = 0;
        foreach (JsonElement testCase in boundaries.GetProperty("compositeCases").EnumerateArray())
        {
            var children = new List<IRule>();
            foreach (JsonElement child in testCase.GetProperty("children").EnumerateArray())
                children.Add(new FixedRule(Enum.Parse<Outcome>(child.GetString()!)));
 
            string type = testCase.GetProperty("type").GetString()!;
            IRule group = type == AndRule.RuleType ? new AndRule(children) : new OrRule(children);
            Outcome expected = Enum.Parse<Outcome>(testCase.GetProperty("expected").GetString()!);
 
            Check.Equal(expected, group.Evaluate(NoMetrics).Outcome,
                $"{type} of {string.Join(", ", DescribeAll(children))}");
            checkedCases++;
        }
 
        Check.Equal(4, checkedCases, "composite cases in rule_boundaries.json");
 
        var match = new FixedRule(Outcome.Match);
        var noMatch = new FixedRule(Outcome.NoMatch);
        var insufficient = new FixedRule(Outcome.InsufficientData);
 
        // Groups inside groups, the way the supplied trees do it
        IRule nestedOr = new OrRule(new AndRule(match, insufficient), new AndRule(match, match));
        Check.Equal(Outcome.Match, nestedOr.Evaluate(NoMetrics).Outcome,
            "OR(AND(Match, Insufficient), AND(Match, Match))");
 
        IRule nestedAnd = new AndRule(new OrRule(noMatch, insufficient), match);
        Check.Equal(Outcome.InsufficientData, nestedAnd.Evaluate(NoMetrics).Outcome,
            "AND(OR(NoMatch, Insufficient), Match)");
 
        // Every child still gets evaluated once the answer is known, so the explanation is complete
        RuleResult result = new AndRule(noMatch, match, insufficient).Evaluate(NoMetrics);
        Check.Equal(3, result.Children.Count, "results kept for every child");
        Check.Equal(Outcome.InsufficientData, result.Children[2].Outcome, "the third child's result");
    }

    private static void Rule07SampleOutcomes()
    {
        Session session = DomainData.LoadSample();
        JsonElement expected = DomainData.ReadExpected().GetProperty("ruleOutcomes");
 
        IReadOnlyList<MetricContext> groups = new AnalysisService().CalculateMetrics(session.Store.Records, session.Configuration);
        Check.Equal(4, groups.Count, "groups in the sample");
        Check.Equal(3, session.Configuration.Roots.Count, "rule roots in the sample");
 
        int compared = 0;

        foreach (MetricContext group in groups)
        {
            JsonElement forGroup = expected.GetProperty(group.GroupKey);
 
            foreach (RuleRoot root in session.Configuration.Roots)
            {
                Outcome want = Enum.Parse<Outcome>(forGroup.GetProperty(root.Id).GetString()!);
                Check.Equal(want, root.Evaluate(group).Outcome, $"{root.Id} on {group.GroupKey}");
                compared++;
            }
        }
 
        Check.Equal(12, compared, "outcomes compared");
    }

    private static void Rule08EmptyGroups()
    {
        // The constructors refuse it outright
        Check.Throws<ArgumentException>(() => new AndRule(), "an AND with no children");
        Check.Throws<ArgumentException>(() => new OrRule(new List<IRule>()), "an OR with no children");
 
        // So does the builder
        RuleTreeBuildResult built = AppComposer.CreateRuleTreeBuilder().Build([new RuleRootSpec("r", 1, new GroupRuleSpec(OrRule.RuleType, []))]);
        Check.False(built.Succeeded, "the builder should reject an OR with no children");
        Check.Equal(0, built.Roots.Count, "roots built");
        ExpectError(built.Errors, "OR has no children");
 
        // Real invalid_configuration.json fails to load because of its empty AND
        LoadResult result = AppComposer.CreateDatasetService(AppComposer.CreateWorkspace()).Load(TestData.Fixture("invalid_configuration.json"));
        Check.False(result.Succeeded, "invalid_configuration.json should not load");
        Check.Equal(ImportFailure.InvalidConfiguration, result.Failure, "failure kind");
        ExpectError(result.Errors, "ruleTrees[0].tree: AND has no children");
    }

    private static void Rule09BuilderRejections()
    {
        RuleTreeBuilder builder = AppComposer.CreateRuleTreeBuilder();
 
        // Every leaf type in the supplied config, read from the config
        Session session = DomainData.LoadSample();
        var supplied = new SortedSet<string>(StringComparer.Ordinal);
        
        foreach (RuleRootSpec root in session.CheckedConfiguration.RuleTrees)
            CollectLeafTypes(root.Tree, supplied);
 
        Check.Equal(6, supplied.Count, "leaf types in the supplied config");
        
        foreach (string type in supplied)
            Check.True(builder.SupportedLeafTypes.Contains(type), $"no creator for {type}");
 
        var good = new LeafRuleSpec(LowRetentionRule.RuleType, MetricNames.Retention, "<", 0.4);
        Check.True(builder.Build([new RuleRootSpec("r", 1, good)]).Succeeded, "a valid leaf should build");
 
        // Unknown names. Metric names are case-sensitive like the JSON
        ExpectError(builder.Build([new RuleRootSpec("r", 1, good with { Type = "Foo" })]), "ruleTrees[0].tree", "unknown leaf type 'Foo");
        ExpectError(builder.Build([new RuleRootSpec("r", 1, good with { Metric = "Retention" })]), "unknown metric 'Retention'");
        ExpectError(builder.Build([new RuleRootSpec("r", 1, good with { Operator = "=>" })]), "unknown operator '=>'");
        ExpectError(builder.Build([new RuleRootSpec("r", 1, new GroupRuleSpec("XOR", [good]))]), "unknown group type 'XOR");
 
        // Duplicate root IDs, and severities outside 1 to 3
        ExpectError(builder.Build([new RuleRootSpec("dup", 1, good), new RuleRootSpec("dup", 2, good)]), "ruleTrees[1]", "duplicate rule id 'dup");
        ExpectError(builder.Build([new RuleRootSpec("r", 0, good)]), "ruleTrees[0]", "not 0");
        ExpectError(builder.Build([new RuleRootSpec("r", 4, good)]), "ruleTrees[0]", "not 4");
 
        // Every problem gets reported and nothing half-built comes back
        RuleNodeSpec[] badChildren = [good with { Type = "Foo" }, good with { Operator = "=" }];
        var twoBad = new GroupRuleSpec(AndRule.RuleType, badChildren);
        RuleTreeBuildResult both = builder.Build([new RuleRootSpec("r", 1, twoBad)]);
        Check.Equal(2, both.Errors.Count, "errors for two bad children");
        Check.Equal(0, both.Roots.Count, "roots built");
    }

    private static void Rule10BadThresholds()
    {
        var creator = new MinimumSampleRuleCreator();
 
        // Sample sizes are whole numbers, 0 or more
        foreach (double bad in new[] { 2.5, -1 })
            Check.Throws<InvalidRuleSpecException>(() => creator.Create(Sample(bad)), $"MinimumSample threshold {bad}");
 
        creator.Create(Sample(0));
        creator.Create(Sample(5));
 
        // The builder turns that into an error instead of throwing, since that's what config loading uses
        RuleTreeBuilder builder = AppComposer.CreateRuleTreeBuilder();
        RuleTreeBuildResult built = builder.Build([new RuleRootSpec("r", 1, Sample(2.5))]);
        Check.False(built.Succeeded, "the builder should reject a MinimumSample threshold of 2.5");
 
        // JSON can't hold NaN or infinity, so these get built in code. Every creator rejects them
        LeafRuleCreator[] creators =
        [
            new MinimumSampleRuleCreator(),
            new ViewGrowthRuleCreator(),
            new EngagementDeclineRuleCreator(),
            new LowEngagementRuleCreator(),
            new LowRetentionRuleCreator(),
            new RetentionDeclineRuleCreator(),
        ];
 
        double[] notFinite = [double.NaN, double.PositiveInfinity, double.NegativeInfinity];
 
        foreach (LeafRuleCreator c in creators)
        {
            foreach (double bad in notFinite)
            {
                var spec = new LeafRuleSpec(c.TypeName, MetricNames.Views, ">=", bad);
                Check.Throws<InvalidRuleSpecException>(() => c.Create(spec), $"{c.TypeName} threshold {bad}");
            }
        }
 
        // So does the leaf constructor if something ever gets past a creator
        Check.Throws<ArgumentException>(() => new LowRetentionRule(MetricNames.Retention, Lt, double.NaN), "a leaf built with NaN");
 
        static LeafRuleSpec Sample(double threshold) => new(MinimumSampleRule.RuleType, MetricNames.CurrentCount, ">=", threshold);
    }

    private static IEnumerable<TestCase> Rule11Contract()
    {
        foreach ((string name, Func<IRule> make, MetricContext holds) in ContractCases())
            yield return ContractTest(name, make, holds);
    }

    public static TestCase ContractTest(string name, Func<IRule> make, MetricContext holds) =>
        new("RULE11", $"the IRule contract holds for {name}", () => CheckContract(name, make, holds));

    private static void CheckContract(string name, Func<IRule> make, MetricContext holds)
    {
        // Missing metrics never throw or pass, they're marked as InsufficientData
        RuleResult missing = make().Evaluate(NoMetrics);
        Check.Equal(Outcome.InsufficientData, missing.Outcome, $"{name} with no metrics");
        Check.False(string.IsNullOrWhiteSpace(missing.Explanation), $"{name}'s explanation shouldn't be blank");

        RuleResult hit = make().Evaluate(holds);
        Check.Equal(Outcome.Match, hit.Outcome, $"{name} when its condition holds");
        Check.False(string.IsNullOrWhiteSpace(hit.Explanation), $"{name}'s explanation shouldn't be blank");

        // Same input gives the same answer
        IRule rule = make();
        RuleResult first = rule.Evaluate(holds);
        RuleResult second = rule.Evaluate(holds);
        Check.Equal(first.Outcome, second.Outcome, $"{name} evaluated twice");
        Check.Equal(first.Explanation, second.Explanation, $"{name}'s explanation the second time");

        // A result has one child result per child in order
        Check.True(rule.Children is not null, $"{name}'s Children shouldn't be null");
        Check.Equal(rule.Children!.Count, first.Children.Count, $"{name}'s result children");
        Check.Equal(rule.Children.Count, missing.Children.Count,
            $"{name}'s result children with no metrics");

        Check.False(string.IsNullOrWhiteSpace(rule.Describe()), $"{name}'s Describe() shouldn't be blank");
        Check.Throws<ArgumentNullException>(() => rule.Evaluate(null!), $"{name} with a null context");

        // Works anywhere an IRule is expected, like inside a group
        Check.Equal(Outcome.Match, new AndRule(make()).Evaluate(holds).Outcome, $"{name} inside an AND");
    }

    private static void Rule12TreesCantChange()
    {
        var children = new List<IRule> { new FixedRule(Outcome.Match) };
        var fromList = new AndRule(children);
        children.Add(new FixedRule(Outcome.NoMatch));
 
        Check.Equal(1, fromList.Children.Count, "children after adding to the list");
        Check.Equal(Outcome.Match, fromList.Evaluate(NoMetrics).Outcome, "outcome after adding to the list");
 
        // Same thing with an array, params would otherwise hand straight through
        IRule[] array = [new FixedRule(Outcome.NoMatch)];
        var fromArray = new OrRule(array);
        array[0] = new FixedRule(Outcome.Match);
 
        Check.Equal(Outcome.NoMatch, fromArray.Evaluate(NoMetrics).Outcome, "outcome after replacing the array's item");
 
        // Children can't be used to change it either
        Check.False(fromList.Children is ICollection<IRule> { IsReadOnly: false }, "AND's Children shouldn't be changeable");
        Check.False(fromArray.Children is ICollection<IRule> { IsReadOnly: false }, "OR's Children shouldn't be changeable");
    }

    public static MetricContext With(string metric, double? value) => MetricContext.FromValues("test/group", new Dictionary<string, double?> { [metric] = value });

    private static void CheckTable(Outcome[,] expected, Func<IRule, IRule, IRule> makeGroup,
        string type)
    {
        Outcome[] all = [Outcome.Match, Outcome.NoMatch, Outcome.InsufficientData];
        int checkedPairs = 0;
 
        for (int a = 0; a < 3; a++)
        {
            for (int b = 0; b < 3; b++)
            {
                IRule rule = makeGroup(new FixedRule(all[a]), new FixedRule(all[b]));
                Check.Equal(expected[a, b], rule.Evaluate(NoMetrics).Outcome,
                    $"{type}({all[a]}, {all[b]})");
                checkedPairs++;
            }
        }
 
        Check.Equal(9, checkedPairs, $"{type} pairs checked");
    }

    private static void ExpectError(IReadOnlyList<string> errors, params string[] parts)
    {
        foreach (string error in errors)
        {
            bool all = true;
            foreach (string part in parts)
                all &= error.Contains(part, StringComparison.Ordinal);
 
            if (all) return;
        }
 
        Check.True(false, $"expected an error containing \"{string.Join("\" and \"", parts)}\", got: {string.Join(" | ", errors)}");
    }

    private static void ExpectError(RuleTreeBuildResult result, params string[] parts)
    {
        Check.False(result.Succeeded, $"expected the build to fail with \"{string.Join(" ", parts)}\"");
        Check.Equal(0, result.Roots.Count, "roots built from a failed build");
        ExpectError(result.Errors, parts);
    }

    private static void CollectLeafTypes(RuleNodeSpec node, ISet<string> into)
    {
        if (node is LeafRuleSpec leaf)
        {
            into.Add(leaf.Type);
            return;
        }
 
        foreach (RuleNodeSpec child in ((GroupRuleSpec)node).Children)
            CollectLeafTypes(child, into);
    }

    private static IEnumerable<string> DescribeAll(IEnumerable<IRule> rules)
    {
        foreach (IRule rule in rules)
            yield return rule.Describe();
    }

    private static IEnumerable<(string Name, Func<IRule> Make, MetricContext Holds)> ContractCases()
    {
        MetricContext lowRetention = With(MetricNames.Retention, 0.25);
        LowRetentionRule LowRetention() => new(MetricNames.Retention, Lt, 0.4);
 
        yield return (MinimumSampleRule.RuleType,
            () => new MinimumSampleRule(MetricNames.CurrentCount, Gte, 5),
            With(MetricNames.CurrentCount, 25));

        yield return (ViewGrowthRule.RuleType,
            () => new ViewGrowthRule(MetricNames.ViewsChange, Gt, 0.5),
            With(MetricNames.ViewsChange, 1.817455));

        yield return (EngagementDeclineRule.RuleType,
            () => new EngagementDeclineRule(MetricNames.EngagementChange, Lt, -0.25),
            With(MetricNames.EngagementChange, -0.690468));
        
        yield return (LowEngagementRule.RuleType,
            () => new LowEngagementRule(MetricNames.EngagementRate, Lt, 0.03),
            With(MetricNames.EngagementRate, 0.028481));
        
        yield return (LowRetentionRule.RuleType, LowRetention, lowRetention);
        
        yield return (RetentionDeclineRule.RuleType,
            () => new RetentionDeclineRule(MetricNames.RetentionChange, Lt, -0.2),
            With(MetricNames.RetentionChange, -0.5));
        
        yield return (AndRule.RuleType, () => new AndRule(LowRetention()), lowRetention);
        
        yield return (OrRule.RuleType, () => new OrRule(LowRetention()), lowRetention);
    }

    private sealed class FixedRule(Outcome outcome) : IRule
    {
        public IReadOnlyList<IRule> Children => [];
 
        public RuleResult Evaluate(MetricContext context) => new(outcome, $"always {outcome}");
 
        public string Describe() => $"Fixed {outcome}";
    }
}