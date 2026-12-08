using Cca.Application.Import;
using Cca.Application.Services;
using Cca.Domain.Analysis;
using Cca.Domain.Configuration;
using Cca.Domain.Findings;
using Cca.Domain.Import;
using Cca.Domain.Records;
using Cca.Domain.Rules;
using Cca.Tests.Runner;
using Cca.Tests.Support;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

// Domain Tests
// Created by Aden Hirdes on 2026-12-07
//
// Tests for the four domain calculations, C1 to C4 (DOM01 to DOM08)
// TODO: Write docu comments

namespace Cca.Tests.Domain;

public static class DomainTests
{
    private const double Tolerance = 0.000001;
    private const string Sparse = "sparse-topic/sparse-format";
    private const string Topic0 = "topic-0/format-0";

    private static readonly DateTime InBaseline = new(2026, 10, 5, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime InCurrent = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

    public static IReadOnlyList<TestCase> All() =>
    [
        new("DOM01", "C1: the sample's domainMetrics for all 4 groups, within 0.000001", Dom01SampleMetrics),
        new("DOM02", "C1: no current rows, and zero baseline views, without exceptions", Dom02MetricEdgeCases),
        new("DOM03", "C2: the sample's ruleOutcomes and all 4 findings, every field", Dom03SampleFindings),
        new("DOM04", "C2: the sparse group's InsufficientData shows up, and empty.json says so", Dom04InsufficientAndEmpty),
        new("DOM05", "C3: topic-0/format-0's numerators and denominators, plus topic and format roll-ups", Dom05Comparison),
        new("DOM06", "C3: zero denominators are undefined, and unequal windows give a warning", Dom06ComparisonEdgeCases),
        new("DOM07", "C4: orderedFindingIds in both modes, and the sparse finding's evidence is record 151", Dom07Review),
        new("DOM08", "C4: no findings gives a message, and an out-of-range pick is rejected", Dom08ReviewEdgeCases),
    ];

    private static void Dom01SampleMetrics()
    {
        Session session = DomainData.LoadSample();
        JsonElement expected = DomainData.ReadExpected().GetProperty("domainMetrics");
 
        IReadOnlyList<MetricContext> groups = new AnalysisService().CalculateMetrics(session.Store.Records, session.Configuration);

        string[] keys = [Sparse, Topic0, "topic-1/format-1", "topic-2/format-0"];
        Check.Equal(keys.Length, groups.Count, "groups in the sample");

        int metricsChecked = 0;

        for (int i = 0; i < keys.Length; i++)
        {
            MetricContext group = groups[i];
            Check.Equal(keys[i], group.GroupKey, $"group {i}");
            JsonElement want = expected.GetProperty(group.GroupKey);

            foreach (JsonProperty metric in want.EnumerateObject())
            {
                if (metric.Name == "supportingRecordIds") continue;

                string what = $"{group.GroupKey} {metric.Name}";
                double? actual = group.Get(metric.Name);

                if (metric.Value.ValueKind == JsonValueKind.Null) Check.Null(actual, what);
                else Check.Near(metric.Value.GetDouble(), actual, Tolerance, what);

                metricsChecked++;
            }

            var ids = new List<long>();

            foreach (JsonElement id in want.GetProperty("supportingRecordIds").EnumerateArray())
                ids.Add(id.GetInt64());
            
            Check.SequenceEqual(ids, group.SupportingRecordIds, $"{group.GroupKey} supporting record IDs");
        }

        Check.Equal(4 * 18, metricsChecked, "metrics checked (18 per group)");
    }

    private static void Dom02MetricEdgeCases()
    {
        // topic-0/format-0's baseline numbers, with nothing at all in the current window
        var baseline = new WindowTotals(Rows: 25, Views: 2750, Likes: 208, Comments: 25, Shares: 25, WatchSeconds: 247_500, Exposure: 330_000);
        var onlyBaseline = new MetricContext("t/f", baseline, WindowTotals.Empty, allCount: 25, supportingRecordIds: [1, 2, 3]);
 
        Check.Near(0, onlyBaseline.Get(MetricNames.CurrentCount), Tolerance, "currentCount with no current rows");
        Check.Near(0, onlyBaseline.Get(MetricNames.Views), Tolerance, "views with no current rows");
        Check.Near(-1.0, onlyBaseline.Get(MetricNames.ViewsChange), Tolerance, "viewsChange with no current rows (down 100%)");
        Check.Null(onlyBaseline.Get(MetricNames.EngagementRate), "engagementRate with no current views");
        Check.Null(onlyBaseline.Get(MetricNames.Retention), "retention with no current exposure");
        Check.Null(onlyBaseline.Get(MetricNames.EngagementChange), "engagementChange with no current rate");
        Check.Null(onlyBaseline.Get(MetricNames.RetentionChange), "retentionChange with no current rate");
        Check.Near(100.0, onlyBaseline.PriorityScore, Tolerance, "priorityScore (100 * abs(-1))");
 
        // Opposite - no baseline views means viewsChange is undefined, not infinite, and the score falls back on retention
        var onlyCurrent = new MetricContext("t/f", WindowTotals.Empty, baseline, allCount: 25, supportingRecordIds: [1, 2, 3]);
 
        Check.Null(onlyCurrent.Get(MetricNames.ViewsChange), "viewsChange with zero baseline views");
        Check.Null(onlyCurrent.Get(MetricNames.BaselineEngagementRate), "baseline rate with zero baseline views");
        Check.Null(onlyCurrent.Get(MetricNames.EngagementChange), "engagementChange with no baseline rate");
        Check.Near(0.75, onlyCurrent.Get(MetricNames.Retention), Tolerance, "retention");
        Check.Near(25.0, onlyCurrent.PriorityScore, Tolerance, "priorityScore (100 * (1 - 0.75))");
 
        // Nothing in either window: every rate is undefined, and the score is still a number
        var nothing = new MetricContext("t/f", WindowTotals.Empty, WindowTotals.Empty, allCount: 0, supportingRecordIds: []);
        Check.Null(nothing.Get(MetricNames.EngagementRate), "engagementRate with no rows");
        Check.Null(nothing.Get(MetricNames.ViewsChange), "viewsChange with no rows");
        Check.Near(0, nothing.PriorityScore, Tolerance, "priorityScore with no rows");
    }

    private static void Dom03SampleFindings()
    {
        Session session = DomainData.LoadSample();
        JsonElement expected = DomainData.ReadExpected();
        AnalysisResult analysis = session.Analysis;
 
        // 4 groups * 3 roots, each one matching ruleOutcomes
        JsonElement outcomes = expected.GetProperty("ruleOutcomes");
        Check.Equal(12, analysis.Outcomes.Count, "root outcomes");
 
        foreach (RootOutcome outcome in analysis.Outcomes)
        {
            JsonElement forGroup = outcomes.GetProperty(outcome.GroupKey);
            string want = forGroup.GetProperty(outcome.Root.Id).GetString()!;
            Check.Equal(Enum.Parse<Outcome>(want), outcome.Result.Outcome, $"{outcome.Root.Id} on {outcome.GroupKey}");
        }
 
        Check.Equal(4, analysis.FindingCount, "findings made");
        Check.Equal(4, session.Findings.Count, "findings in the session");
 
        foreach (JsonElement want in expected.GetProperty("findings").EnumerateArray())
        {
            Finding got = FindById(session.Findings, want.GetProperty("id").GetString()!);
            string id = got.Id;
 
            string wantTime = want.GetProperty("timestampUtc").GetString()!;
            Check.True(UtcTimestamp.TryParse(wantTime, out DateTime timestampUtc), "the answer file's timestamp should parse");
 
            Check.Equal(want.GetProperty("ruleId").GetString(), got.RuleId, $"{id} ruleId");
            Check.Equal(want.GetProperty("entityId").GetString(), got.EntityId, $"{id} entityId");
            Check.Equal(timestampUtc, got.TimestampUtc, $"{id} timestampUtc");
            Check.Equal(want.GetProperty("severity").GetInt32(), got.Severity, $"{id} severity");
            Check.Near(want.GetProperty("priorityScore").GetDouble(), got.PriorityScore, 0.000000001, $"{id} priorityScore (already rounded)");
            Check.Equal(want.GetProperty("affectedCount").GetInt64(), got.AffectedCount, $"{id} affectedCount");
 
            var ids = new List<long>();
            foreach (JsonElement recordId in want.GetProperty("supportingRecordIds").EnumerateArray())
                ids.Add(recordId.GetInt64());
            
            Check.SequenceEqual(ids, got.SupportingRecordIds, $"{id} supportingRecordIds");
 
            // Our own wording is allowed, but it has to name the rule, the group and a metric
            string opening = $"{got.RuleId} matched for {got.EntityId}";
            Check.True(got.Explanation.StartsWith(opening, StringComparison.Ordinal), $"{id}'s explanation should name its rule and group, got: {got.Explanation}");
            Check.True(NamesAMetric(got.Explanation), $"{id}'s explanation should name a metric, got: {got.Explanation}");
        }
 
        // A rerun replaces the findings instead of adding to them
        List<string> before = DomainData.Ids(session.Findings);
        new AnalysisService().Analyze(session.Store.Records, session.Configuration, session.Identity.EvaluationTimeUtc, session.Findings);
        Check.SequenceEqual(before, DomainData.Ids(session.Findings), "findings after a rerun");
    }

    private static void Dom04InsufficientAndEmpty()
    {
        Session session = DomainData.LoadSample();
 
        // The sparse group's two InsufficientData outcomes are kept instead of being dropped
        int sparseInsufficient = 0;

        foreach (RootOutcome outcome in session.Analysis.Outcomes)
        {
            if (outcome.GroupKey == Sparse && outcome.Result.Outcome == Outcome.InsufficientData)
                sparseInsufficient++;
        }
 
        Check.Equal(2, sparseInsufficient, "InsufficientData outcomes for the sparse group");
        Check.Equal(2, session.Analysis.InsufficientCount, "InsufficientData outcomes in the summary");
        Check.False(session.Analysis.IsEmpty, "the sample isn't empty");
 
        // They make it into what the review screen shows
        RankedFindings ranked = new ReviewService().Rank(session.Findings, session.Analysis);
        Check.Equal(2, ranked.InsufficientRoots, "InsufficientData count on the review screen");
 
        // empty.json: no groups, so it says "empty or insufficient data" rather than "no problems"
        Session empty = DomainData.LoadEmpty();
        Check.True(empty.Analysis.IsEmpty, "empty.json should give an empty analysis");
        Check.Equal(0, empty.Analysis.FindingCount, "findings from empty.json");
        Check.Equal(0, empty.Findings.Count, "findings in the empty session");
        string emptyMessage = AnalysisResult.EmptyMessage;
        Check.True(emptyMessage.StartsWith("Empty or insufficient data", StringComparison.Ordinal), "the empty message has to say empty or insufficient data");
 
        // Analyzing nothing into an array that had findings clears them out
        AnalysisResult none = new AnalysisService().Analyze(empty.Store.Records, session.Configuration, session.Identity.EvaluationTimeUtc, session.Findings);
        Check.True(none.IsEmpty, "an empty record source should give an empty analysis");
        Check.Equal(0, session.Findings.Count, "old findings after analyzing nothing");
    }

    private static void Dom05Comparison()
    {
        Session session = DomainData.LoadSample();
        var service = new ComparisonService();
 
        ComparisonResult result = service.Compare(session.Store.Records, session.Configuration);
        ComparisonRow row = FindRow(result, Topic0);
 
        // Both windows are 25 days, so no warning
        Check.Equal(null, result.Warning, "warning for equal windows");
        Check.Equal(ComparisonLevel.TopicAndFormat, result.Level, "default level");
        Check.Equal(4, result.Rows.Count, "rows at topic/format level");
 
        CheckRatio(258, 2_750, row.BaselineEngagement, "topic-0/format-0 baseline engagement");
        CheckRatio(225, 7_748, row.CurrentEngagement, "topic-0/format-0 current engagement");
        CheckRatio(247_500, 330_000, row.BaselineRetention, "topic-0/format-0 baseline retention");
        CheckRatio(232_440, 929_760, row.CurrentRetention, "topic-0/format-0 current retention");
        Check.Near(1.817455, row.ViewsChange, Tolerance, "topic-0/format-0 viewsChange");
 
        // Roll-ups on hand-built records. topic-a's two formats have very different rates (0.5 and 0.1),
        // so averaging them would give 0.3. Adding the totals up first gives 140 / 1000 = 0.14
        var store = new RecordStore();
        store.TryAdd(Record(1, "topic-a", "format-x", InCurrent, views: 100, likes: 50));
        store.TryAdd(Record(2, "topic-a", "format-y", InCurrent, views: 900, likes: 90));
        store.TryAdd(Record(3, "topic-b", "format-x", InCurrent, views: 400, likes: 40));
        store.TryAdd(Record(4, "topic-a", "format-x", InBaseline, views: 200, likes: 20));
 
        ComparisonResult byTopic = service.Compare(store.Records, session.Configuration, ComparisonLevel.Topic);
        ComparisonRow topicA = FindRow(byTopic, "topic-a");
        Check.Equal(2, byTopic.Rows.Count, "rows by topic");
        CheckRatio(140, 1_000, topicA.CurrentEngagement, "topic-a current engagement");
        CheckRatio(20, 200, topicA.BaselineEngagement, "topic-a baseline engagement");
        CheckRatio(40, 400, FindRow(byTopic, "topic-b").CurrentEngagement, "topic-b current engagement");
        Check.Near(0.14, topicA.CurrentEngagement.Value, Tolerance, "topic-a current rate (not 0.3)");
 
        ComparisonResult byFormat = service.Compare(store.Records, session.Configuration, ComparisonLevel.Format);
        Check.Equal(2, byFormat.Rows.Count, "rows by format");
        CheckRatio(90, 500, FindRow(byFormat, "format-x").CurrentEngagement, "format-x current engagement");
        CheckRatio(90, 900, FindRow(byFormat, "format-y").CurrentEngagement, "format-y current engagement");
    }

    private static void Dom06ComparisonEdgeCases()
    {
        Session session = DomainData.LoadSample();
        var service = new ComparisonService();
 
        // The sparse group has no baseline rows at all: 0 / 0 is undefined, not 0
        ComparisonRow sparse = FindRow(service.Compare(session.Store.Records, session.Configuration), Sparse);
        Check.Equal(0.0, sparse.BaselineEngagement.Denominator, "sparse baseline views");
        Check.Null(sparse.BaselineEngagement.Value, "sparse baseline engagement");
        Check.Null(sparse.BaselineRetention.Value, "sparse baseline retention");
        Check.Null(sparse.ViewsChange, "sparse viewsChange");
        Check.Null(sparse.EngagementChange, "sparse engagementChange");
        Check.Near(9.0 / 316, sparse.CurrentEngagement.Value, Tolerance, "sparse current engagement");
 
        // A Ratio with a zero denominator is undefined whatever the numerator is
        Check.Null(new Ratio(5, 0).Value, "5 / 0");
        Check.Null(new Ratio(0, 0).Value, "0 / 0");
 
        // A 25 day baseline against a 30 day current window still compares, with a warning
        AnalysisConfiguration config = session.Configuration;
        var thirtyDays = new AnalysisWindow(config.Current.StartUtc, config.Current.StartUtc.AddDays(30));
        var uneven = new AnalysisConfiguration(config.Baseline, thirtyDays, config.RoundingDecimalPlaces, config.Roots);
 
        ComparisonResult result = service.Compare(session.Store.Records, uneven);
        Check.True(result.Warning is not null, "unequal windows should give a warning");
        Check.True(result.Warning!.Contains("25") && result.Warning.Contains("30"), $"the warning should give both lengths, got: {result.Warning}");
        Check.Equal(4, result.Rows.Count, "rows compared anyway");
    }

    private static void Dom07Review()
    {
        Session session = DomainData.LoadSample();
        JsonElement expected = DomainData.ReadExpected().GetProperty("orderedFindingIds");
        DateTime evaluationTimeUtc = session.Identity.EvaluationTimeUtc;
        var analysis = new AnalysisService();
        var review = new ReviewService();
 
        // Both ranking modes with both sorters
        FindingSorter[] sorters = [new MergeSorter(), new InsertionSorter()];
 
        foreach (string mode in DomainData.ModeNames)
        {
            List<string> want = DomainData.ReadStrings(expected.GetProperty(mode));
 
            foreach (FindingSorter sorter in sorters)
            {
                FindingsArray findings = DomainData.NewFindings(session, mode, sorter);
                AnalysisResult result = analysis.Analyze(session.Store.Records, session.Configuration, evaluationTimeUtc, findings);
                RankedFindings ranked = review.Rank(findings, result);
 
                Check.SequenceEqual(want, DomainData.Ids(ranked.Items), $"{mode} order with {sorter.Name}");
                Check.Equal(null, ranked.Message, $"{mode} message when there are findings");
            }
        }
 
        // The sparse finding's evidence is record 151 found through the AVL index
        FindingsArray severity = DomainData.NewFindings(session, "severity");
        analysis.Analyze(session.Store.Records, session.Configuration, evaluationTimeUtc, severity);
 
        ReviewResult byId = review.Review(severity, session.Store.Index, "C-retention-review|" + Sparse);
        Check.True(byId.Succeeded, byId.Message ?? "");
        Check.Equal(1, byId.Records.Count, "records behind the sparse finding");
        Check.Equal(151L, byId.Records[0].Id, "the sparse finding's record");
        Check.True(byId.Comparisons > 0, "the lookup should go through the index and count its comparisons");
 
        // It's 3rd in severity mode - picking by position finds the same one
        ReviewResult byPosition = review.Review(severity, session.Store.Index, "3");
        Check.True(byPosition.Succeeded, byPosition.Message ?? "");
        Check.Equal(byId.Finding!.Id, byPosition.Finding!.Id, "finding picked as 3");
 
        // topic-0/format-0's findings bring back all 50 of its records in ID order
        ReviewResult first = review.Review(severity, session.Store.Index, "1");
        Check.Equal(50, first.Records.Count, "records behind the first finding");
        Check.Equal(1L, first.Records[0].Id, "its first record");
        Check.Equal(50L, first.Records[49].Id, "its last record");
    }

    private static void Dom08ReviewEdgeCases()
    {
        var review = new ReviewService();
 
        // No findings
        Session empty = DomainData.LoadEmpty();
        RankedFindings ranked = review.Rank(empty.Findings, empty.Analysis);
        Check.Equal(0, ranked.Items.Count, "findings to rank");
        Check.True(ranked.Message is not null, "an empty list should come with a message");
 
        ReviewResult nothing = review.Review(empty.Findings, empty.Store.Index, "1");
        Check.False(nothing.Succeeded, "there's nothing to pick");
        Check.True(nothing.Message is not null, "picking from nothing should explain why it failed");
 
        // Bad picks on the sample's 4 findings come back as messages instead of exceptions
        Session session = DomainData.LoadSample();
        Check.Equal(4, session.Findings.Count, "findings in the sample");
 
        string[] badPicks = ["0", "5", "-1", "abc", "C-view-growth|no-such-group", "", "  "];
        foreach (string pick in badPicks)
        {
            ReviewResult result = review.Review(session.Findings, session.Store.Index, pick);
            Check.False(result.Succeeded, $"'{pick}' shouldn't be a valid pick");
            Check.True(result.Message!.Contains("1 to 4"), $"the message for '{pick}' should say what's valid, got: {result.Message}");
            Check.Equal(0, result.Records.Count, $"records for '{pick}'");
        }
    }

    private static ContentRecord Record(long id, string topic, string format, DateTime when, long views, long likes)
    {
        Cohort cohort = when < InCurrent ? Cohort.Baseline : Cohort.Current;

        return new ContentRecord(id, when, $"{topic}/{format}", "content-period",
            new ContentMetrics(views, likes, 0, 0, views * 50.0, 100),
            new ContentTags($"content-{id}", topic, format, when, when.AddDays(1), cohort)
        );
    }

    private static void CheckRatio(double numerator, double denominator, Ratio actual, string what)
    {
        Check.Near(numerator, actual.Numerator, Tolerance, $"{what} numerator");
        Check.Near(denominator, actual.Denominator, Tolerance, $"{what} denominator");
    }

    private static ComparisonRow FindRow(ComparisonResult result, string key)
    {
        foreach (ComparisonRow row in result.Rows)
            if (row.Key == key) return row;
        
        throw new CheckFailedException($"no comparison row for {key}");
    }

    private static Finding FindById(IFindingsView findings, string id)
    {
        foreach (Finding finding in findings)
            if (finding.Id == id) return finding;

        string got = string.Join(", ", DomainData.Ids(findings));

        throw new CheckFailedException($"no finding {id}, got: {got}");
    }

    private static bool NamesAMetric(string text)
    {
        foreach (string metric in MetricNames.All)
            if (text.Contains(metric, StringComparison.Ordinal)) return true;
        
        return false;
    }
}