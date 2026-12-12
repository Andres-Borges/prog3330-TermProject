using Cca.Application.Import;
using Cca.Application.Runner;
using Cca.Application.Services;
using Cca.Application.Settings;
using Cca.Domain.Analysis;
using Cca.Domain.Findings;
using Cca.Domain.Records;
using Cca.Domain.Rules;
using Cca.Domain.Rules.Creation;
using Cca.Infrastructure.Composition;
using Cca.Infrastructure.Import;
using Cca.Tests.Rules;
using Cca.Tests.Runner;
using Cca.Tests.Support;
using System.Text.Json;

// Created by Aden Hirdes on 2026-12-12

namespace Cca.Tests.Extension;

public static class ExtensionTests
{
    private const ComparisonOperator Gte = ComparisonOperator.GreaterThanOrEqual;

    private static string RuleFile => TestData.Fixture("extension_rule.json");

    public static IReadOnlyList<TestCase> All() =>
    [
        new("EXT01", "MinimumAffectedVolume: 5 or more is Match, under is NoMatch, undefined is InsufficientData", Ext01NewLeaf),
        new("EXT02", "the extension root on extension.json matches extension_expected.json for every group", Ext02ExpectedOutcomes),
        new("EXT03", "with the extension in, the original roots still give expected_sample.json's outcomes and findings", Ext03OriginalRootsUnchanged),
        new("EXT04", "with the extension in, iterator order, AVL lookups and run-all still work", Ext04EverythingElseStillWorks),
        RuleTests.ContractTest(MinimumAffectedVolumeRule.RuleType, () => new MinimumAffectedVolumeRule(MetricNames.AffectedCount, Gte, 5), Affected(316))
    ];

    private static void Ext01NewLeaf()
    {
        var creator = new MinimumAffectedVolumeRuleCreator();
        IRule rule = creator.Create(Spec(5));

        Check.Equal(Outcome.Match, rule.Evaluate(Affected(5)).Outcome, "affectedCount 5, needs >= 5");
        Check.Equal(Outcome.Match, rule.Evaluate(Affected(316)).Outcome, "affectedCount 316, needs >= 5");
        Check.Equal(Outcome.InsufficientData, rule.Evaluate(Affected(null)).Outcome, "affectedCount undefined");

        Check.Equal(Outcome.NoMatch, rule.Evaluate(Affected(4)).Outcome, "affectedCount 4, needs >= 5");

        foreach (double bad in new[] { 2.5, -1 })
            Check.Throws<InvalidRuleSpecException>(() => creator.Create(Spec(bad)), $"MinimumAffectedVolume threshold {bad}");

        Check.True(AppComposer.CreateRuleTreeBuilder().SupportedLeafTypes.Contains(MinimumAffectedVolumeRule.RuleType), "the tree builder should know MinimumAffectedVolume");

        static LeafRuleSpec Spec(double threshold) => new(MinimumAffectedVolumeRule.RuleType, MetricNames.AffectedCount, ">=", threshold);
    }

    private static void Ext02ExpectedOutcomes()
    {
        Session session = LoadWithExtension();
        JsonElement rule = DomainData.ReadJson(RuleFile);
        JsonElement expected = DomainData.ReadJson(TestData.Fixture("extension_expected.json"));
        string ruleId = rule.GetProperty("ruleId").GetString()!;

        IReadOnlyList<RuleRoot> roots = session.Configuration.Roots;
        Check.Equal(4, roots.Count, "roots with the extension");
        Check.Equal(ruleId, roots[3].Id, "the last root's ID");
        Check.Equal(JsonRuleSpecReader.DefaultSeverity, roots[3].Severity, "the extension root's severity");
        Check.True(roots[3].Tree is MinimumAffectedVolumeRule, "the extension root's tree should be the new leaf");

        var leaf = (MinimumAffectedVolumeRule)roots[3].Tree;
        Check.Equal(rule.GetProperty("metric").GetString(), leaf.Metric, "the new leaf's metric");
        Check.Equal(rule.GetProperty("operator").GetString(), leaf.Operator.ToSymbol(), "the new leaf's operator");
        Check.Equal(rule.GetProperty("threshold").GetDouble(), leaf.Threshold, "the new leaf's threshold");

        int groups = 0;
        int matches = 0;

        foreach (RootOutcome outcome in session.Analysis.Outcomes)
        {
            if (outcome.Root.Id != ruleId)
                continue;

            var want = Enum.Parse<Outcome>(expected.GetProperty(outcome.GroupKey).GetString()!);
            Check.Equal(want, outcome.Result.Outcome, $"{ruleId} on {outcome.GroupKey}");

            groups++;
            if (want is Outcome.Match)
                matches++;
        }

        Check.Equal(expected.EnumerateObject().Count(), groups, "groups the extension root was checked on");

        int findings = 0;

        foreach (Finding finding in session.Findings)
        {
            if (finding.RuleId != ruleId)
                continue;

            MetricContext group = FindGroup(session, finding.EntityId);
            Check.Equal($"{ruleId}|{group.GroupKey}", finding.Id, "the extension finding's ID");
            Check.Equal(group.AffectedCount, finding.AffectedCount, $"{finding.Id} affectedCount");
            Check.Equal(roots[3].Severity, finding.Severity, $"{finding.Id} severity");
            Check.SequenceEqual(group.SupportingRecordIds, finding.SupportingRecordIds, $"{finding.Id} supportingRecordIds");
            findings++;
        }

        Check.Equal(matches, findings, "findings from the extension root");
    }

    private static void Ext03OriginalRootsUnchanged()
    {
        Session baseline = DomainData.LoadSample();
        Session extended = LoadWithExtension();
        JsonElement expected = DomainData.ReadExpected();
        string ruleId = ExtensionRuleId();

        JsonElement ruleOutcomes = expected.GetProperty("ruleOutcomes");
        int original = 0;

        foreach (RootOutcome outcome in extended.Analysis.Outcomes)
        {
            if (outcome.Root.Id == ruleId)
                continue;

            string name = $"{outcome.Root.Id} on {outcome.GroupKey}";
            string want = ruleOutcomes.GetProperty(outcome.GroupKey).GetProperty(outcome.Root.Id).GetString()!;
            Check.Equal(Enum.Parse<Outcome>(want), outcome.Result.Outcome, name);

            RootOutcome before = FindOutcome(baseline, outcome.Root.Id, outcome.GroupKey);
            Check.Equal(before.Result.Explanation, outcome.Result.Explanation, $"{name}'s explanation");
            original++;
        }

        Check.Equal(baseline.Analysis.Outcomes.Count, original, "original root outcomes");

        int extensionFindings = 0;

        foreach (Finding finding in extended.Findings)
            if (finding.RuleId == ruleId)
                extensionFindings++;

        Check.Equal(baseline.Findings.Count + extensionFindings, extended.Findings.Count, "findings with the extension");

        foreach (Finding before in baseline.Findings)
        {
            Finding after = FindFinding(extended.Findings, before.Id);
            Check.Equal(before.RuleId, after.RuleId, $"{before.Id} ruleId");
            Check.Equal(before.EntityId, after.EntityId, $"{before.Id} entityId");
            Check.Equal(before.TimestampUtc, after.TimestampUtc, $"{before.Id} timestampUtc");
            Check.Equal(before.Severity, after.Severity, $"{before.Id} severity");
            Check.Equal(before.PriorityScore, after.PriorityScore, $"{before.Id} priorityScore");
            Check.Equal(before.AffectedCount, after.AffectedCount, $"{before.Id} affectedCount");
            Check.Equal(before.Explanation, after.Explanation, $"{before.Id} explanation");
            Check.SequenceEqual(before.SupportingRecordIds, after.SupportingRecordIds, $"{before.Id} supportingRecordIds");
        }

        JsonElement orders = expected.GetProperty("orderedFindingIds");
        var analysis = new AnalysisService();

        foreach (string mode in DomainData.ModeNames)
        {
            List<string> want = DomainData.ReadStrings(orders.GetProperty(mode));
            FindingRanking ranking = extended.Configuration.RankingModes[mode];
            List<string>? mergeOrder = null;

            foreach (FindingSorter sorter in new FindingSorter[] { new MergeSorter(), new InsertionSorter() })
            {
                FindingsArray findings = DomainData.NewFindings(extended, mode, sorter);
                analysis.Analyze(extended.Store.Records, extended.Configuration, extended.Identity.EvaluationTimeUtc, findings);

                var all = new List<Finding>();
                var originalIds = new List<string>();

                foreach (Finding finding in findings)
                {
                    all.Add(finding);
                    if (finding.RuleId != ruleId)
                        originalIds.Add(finding.Id);
                }

                Check.Sorted(all, ranking, $"{mode} order with {sorter.Name}", f => f.Id);
                Check.SequenceEqual(want, originalIds, $"{mode} order of the original findings with {sorter.Name}");

                List<string> ids = DomainData.Ids(all);
                if (mergeOrder is null)
                    mergeOrder = ids;
                else
                    Check.SequenceEqual(mergeOrder, ids, $"{mode} order, merge vs insertion");
            }
        }
    }

    private static void Ext04EverythingElseStillWorks()
    {
        Session baseline = DomainData.LoadSample();
        Session extended = LoadWithExtension();
        JsonElement expected = DomainData.ReadExpected();

        var want = new List<long>();
        foreach (JsonElement id in expected.GetProperty("iteratorOrder").EnumerateArray())
            want.Add(id.GetInt64());

        var order = new List<long>();
        foreach (ContentRecord record in extended.Store.Records)
            order.Add(record.Id);

        Check.SequenceEqual(want, order, "iterator order with the extension");

        Check.Equal(baseline.Store.Index.Height, extended.Store.Index.Height, "index height");
        Check.True(extended.Store.Index.ValidateBalance(), "the index should still be balanced");
        Check.True(extended.Store.ValidateConsistency(), "the list and the index should agree");

        JsonElement lookup = expected.GetProperty("lookup");
        foreach (JsonElement id in lookup.GetProperty("found").EnumerateArray())
            CheckLookup(baseline, extended, id.GetInt64(), found: true);

        foreach (JsonElement id in lookup.GetProperty("notFound").EnumerateArray())
            CheckLookup(baseline, extended, id.GetInt64(), found: false);

        string folder = Path.Combine(Path.GetTempPath(), $"cca extension {Guid.NewGuid():N}");

        try
        {
            var settings = new AppSettings
            {
                SampleFile = TestData.Fixture("extension.json"),
                AppendValidFile = TestData.Fixture("append_valid.json"),
                ReportFile = Path.Combine(folder, "findings report.md"),
                ExtensionRuleFile = RuleFile
            };

            RunAllResult result = AppComposer.CreateUseCaseRunner(RuleFile).RunAll(settings);

            Check.True(result.Steps.Count > 0, "run-all should run some steps");
            foreach (StepResult step in result.Steps)
                Check.True(step.Passed, $"run-all {step.Id} ({step.Name}) failed: {step.Detail}");

            string report = File.ReadAllText(settings.ReportFile);
            Check.True(report.Contains(ExtensionRuleId(), StringComparison.Ordinal), "the report should list the extension's rule");
        }
        finally
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }

    private static Session LoadWithExtension()
    {
        LoadResult result = AppComposer.CreateDatasetService(AppComposer.CreateWorkspace(), RuleFile).Load(TestData.Fixture("extension.json"));

        Check.True(result.Succeeded, $"extension.json with extension_rule.json should load: {result.Message}");
        return result.Session!;
    }

    private static string ExtensionRuleId() => DomainData.ReadJson(RuleFile).GetProperty("ruleId").GetString()!;

    private static MetricContext Affected(double? views) => RuleTests.With(MetricNames.AffectedCount, views);

    private static void CheckLookup(Session baseline, Session extended, long id, bool found)
    {
        baseline.Store.Index.TryFind(id, out _, out int before);
        bool hit = extended.Store.Index.TryFind(id, out ContentRecord? record, out int comparisons);

        Check.Equal(found, hit, $"ID {id} found");
        Check.Equal(before, comparisons, $"comparisons for ID {id}");
        if (found)
            Check.Equal(id, record!.Id, $"the record found for ID {id}");
    }

    private static MetricContext FindGroup(Session session, string groupKey)
    {
        foreach (MetricContext group in session.Analysis.Groups)
            if (group.GroupKey == groupKey)
                return group;

        throw new CheckFailedException($"no group {groupKey}");
    }

    private static RootOutcome FindOutcome(Session session, string rootId, string groupKey)
    {
        foreach (RootOutcome outcome in session.Analysis.Outcomes)
            if (outcome.Root.Id == rootId && outcome.GroupKey == groupKey)
                return outcome;

        throw new CheckFailedException($"no outcome for {rootId} on {groupKey} without the extension");
    }

    private static Finding FindFinding(IEnumerable<Finding> findings, string id)
    {
        foreach (Finding finding in findings)
            if (finding.Id == id)
                return finding;

        throw new CheckFailedException($"no finding {id} with the extension");
    }
}
