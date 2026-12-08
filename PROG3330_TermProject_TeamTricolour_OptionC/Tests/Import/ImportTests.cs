//++ **Import Tests**
// Created by Andres Borges on 2026-12-04
// Edited by Aden Hirdes on 2026-12-08
//
// Tests for the import and validation workstream.

using Cca.Application.Import;
using Cca.Application.Reports;
using Cca.Application.Services;
using Cca.Domain.Configuration;
using Cca.Domain.Findings;
using Cca.Domain.Import;
using Cca.Infrastructure.Composition;
using Cca.Tests.Runner;
using Cca.Tests.Support;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Cca.Tests.Import;

/// <summary>
/// Tests for the import and validation workstream.
/// </summary>
public static class ImportTests
{
    #region Constant Values...

    private const int SampleRecordCount = 151;

    private static readonly AnalysisWindow CurrentWindow = new(
        new DateTime(2026, 10, 26, 0, 0, 0, DateTimeKind.Utc),
        new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc));

    private static readonly DateTime EvaluationTime = new(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc);

    #endregion

    #region Catalogue...

    /// <summary>
    /// Every import test, in catalogue order.
    /// </summary>
    public static IReadOnlyList<TestCase> All() =>
    [
        new("IMP01", "mixed_invalid.json matches expected_import_results.json", Imp01MixedInvalid),
        new("IMP02", "malformed.json fails and the sample stays active", () => FailedLoadKeepsSample("malformed.json", ImportFailure.ReadFailed)),
        new("IMP03", "invalid_envelope.json fails and the sample stays active", () => FailedLoadKeepsSample("invalid_envelope.json", ImportFailure.InvalidEnvelope)),
        new("IMP04", "invalid_configuration.json fails and the sample stays active", () => FailedLoadKeepsSample("invalid_configuration.json", ImportFailure.InvalidConfiguration)),
        new("IMP05", "empty.json loads with 0 accepted, 0 rejected and an empty analysis", Imp05Empty),
        new("IMP06", "a path with spaces loads by absolute and relative path", Imp06PathWithSpaces),
        new("IMP07", "a quoted path with trailing spaces finds the same file", Imp07QuotedPath),
        new("IMP08", "append_valid.json adds one record to one new group", Imp08AppendValid),
        new("IMP09", "append_duplicate.json is rejected and nothing changes", Imp09AppendDuplicate),
        new("IMP10", "each record rejection reason, on records built in code", Imp10RejectionReasons),
        new("IMP11", "bad configurations abort the load", Imp11BadConfigurations),
        new("IMP12", "the sample loads through in-memory files (no disk)", Imp12InMemoryLoad),
        new("INT02", "a report is written to a path with spaces, through a temp file", Int02ReportWriter),
    ];

    #endregion

    #region Tests...

    /// <summary>
    /// Verifies that invalid records are rejected while valid records are imported.
    /// </summary>
    private static void Imp01MixedInvalid()
    {
        var (service, _) = NewServices();
        LoadResult result = service.Load(TestData.Fixture("mixed_invalid.json"));
        Check.True(result.Succeeded, result.Message);
        ImportReport report = result.Session!.Import;

        using JsonDocument expectedFile = JsonDocument.Parse(File.ReadAllText(TestData.Fixture("expected_import_results.json")));
        JsonElement expected = expectedFile.RootElement.GetProperty("mixed_invalid.json");

        var expectedIds = new List<long>();
        foreach (JsonElement id in expected.GetProperty("acceptedIds").EnumerateArray())
            expectedIds.Add(id.GetInt64());

        Check.SequenceEqual(expectedIds, report.AcceptedIds, "accepted IDs");

        var expectedRejections = new List<JsonElement>();
        foreach (JsonElement rejection in expected.GetProperty("rejections").EnumerateArray())
            expectedRejections.Add(rejection);

        Check.Equal(expectedRejections.Count, report.RejectedCount, "rejected count");

        for (int i = 0; i < expectedRejections.Count; i++)
        {
            Rejection actual = report.Rejections[i];
            Check.Equal(expectedRejections[i].GetProperty("recordIndex").GetInt32(), actual.RecordIndex, $"rejection {i} record index");

            var reasons = new List<string>();
            foreach (JsonElement reason in expectedRejections[i].GetProperty("reasons").EnumerateArray())
                reasons.Add(reason.GetString()!);

            Check.SequenceEqual(reasons, actual.Reasons, $"reasons for records[{actual.RecordIndex}]");
        }
    }

    /// <summary>
    /// Verifies that a failed load preserves the currently active session.
    /// </summary>
    /// <param name="fixture">The path to the fixture.</param>
    /// <param name="expectedFailure">The expected <see cref="ImportFailure"/>.</param>
    private static void FailedLoadKeepsSample(string fixture, ImportFailure expectedFailure)
    {
        var (service, workspace) = NewServices();
        Session sample = LoadSample(service);
        int findingCount = sample.Findings.Count;

        LoadResult result = service.Load(TestData.Fixture(fixture));

        Check.False(result.Succeeded, $"{fixture} should not load");
        Check.Equal(expectedFailure, result.Failure, "failure kind");
        Check.True(ReferenceEquals(sample, workspace.Active), "the sample session should still be the active one");
        Check.Equal(SampleRecordCount, workspace.Active!.AcceptedCount, "records in the active session");
        Check.Equal(findingCount, workspace.Active.Findings.Count, "findings in the active session");
    }

    /// <summary>
    /// Verifies that an empty dataset loads successfully without producing findings.
    /// </summary>
    private static void Imp05Empty()
    {
        var (service, _) = NewServices();
        LoadResult result = service.Load(TestData.Fixture("empty.json"));

        Check.True(result.Succeeded, result.Message);
        Check.Equal(0, result.Session!.AcceptedCount, "accepted");
        Check.Equal(0, result.Session.Import.RejectedCount, "rejected");
        Check.True(result.Session.Analysis.IsEmpty, "the analysis should say empty or insufficient data, not a clean result");
        Check.Equal(0, result.Session.Findings.Count, "findings");
    }

    /// <summary>
    /// Verifies that datasets can be loaded using absolute and relative paths containing spaces.
    /// </summary>
    private static void Imp06PathWithSpaces()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"cca test {Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(folder);
            string copy = Path.Combine(folder, "my sample.json");
            File.Copy(TestData.SamplePath, copy);

            var (service, _) = NewServices();

            LoadResult absolute = service.Load(copy);
            Check.True(absolute.Succeeded, absolute.Message);
            Check.Equal(SampleRecordCount, absolute.Session!.AcceptedCount, "records loaded by absolute path");
            Check.Equal(copy, absolute.ResolvedPath, "resolved absolute path");

            string relative = Path.GetRelativePath(Environment.CurrentDirectory, copy);
            LoadResult viaRelative = service.Load(relative);
            Check.True(viaRelative.Succeeded, viaRelative.Message);
            Check.Equal(copy, viaRelative.ResolvedPath, "resolved relative path");
        }
        finally
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>
    /// Verifies that quoted file paths with trailing whitespace are resolved correctly.
    /// </summary>
    private static void Imp07QuotedPath()
    {
        string fullPath = Path.GetFullPath(TestData.SamplePath);
        var (service, _) = NewServices();

        LoadResult result = service.Load($"\"{fullPath}\"   ");

        Check.True(result.Succeeded, result.Message);
        Check.Equal(fullPath, result.ResolvedPath, "resolved path");
        Check.Equal(SampleRecordCount, result.Session!.AcceptedCount, "records");
    }

    /// <summary>
    /// Verifies that appending valid records updates the store and re-analyzes affected groups.
    /// </summary>
    private static void Imp08AppendValid()
    {
        var (service, _) = NewServices();
        Session session = LoadSample(service);
        List<string> findingsBefore = FindingIds(session);

        AppendResult result = service.Append(TestData.Fixture("append_valid.json"));

        Check.True(result.Succeeded, result.Message);
        Check.Equal(1, result.Report!.AcceptedCount, "accepted");
        Check.Equal(0, result.Report.RejectedCount, "rejected");
        Check.Equal(SampleRecordCount + 1, session.AcceptedCount, "records after the append");
        Check.Equal(SampleRecordCount + 1, session.Store.Index.Count, "records in the AVL index");
        Check.True(session.Store.ValidateConsistency(), "the record list and AVL index should agree");
        Check.True(session.Store.Index.TryFind(2000000001, out _, out _), "the new ID should be in the index");

        string[] changed = [.. result.ChangedGroups];
        Check.SequenceEqual(new[] { "topic-4/format-0" }, changed, "groups re-analyzed");
        Check.SequenceEqual(findingsBefore, FindingIds(session), "findings (the new group is InsufficientData)");
    }

    /// <summary>
    /// Verifies that duplicate records are rejected without modifying the existing session.
    /// </summary>
    private static void Imp09AppendDuplicate()
    {
        var (service, _) = NewServices();
        Session session = LoadSample(service);
        List<string> findingsBefore = FindingIds(session);
        AnalysisResult analysisBefore = session.Analysis;

        AppendResult result = service.Append(TestData.Fixture("append_duplicate.json"));

        Check.True(result.Succeeded, result.Message);
        Check.Equal(0, result.Report!.AcceptedCount, "accepted");
        Check.Equal(1, result.Report.RejectedCount, "rejected");
        Check.Equal(0, result.Report.Rejections[0].RecordIndex, "rejected record index");
        Check.SequenceEqual(new[] { RejectionReasons.DuplicateId }, result.Report.Rejections[0].Reasons, "reasons");
        Check.Equal(SampleRecordCount, session.AcceptedCount, "records after the append");
        Check.True(session.Store.ValidateConsistency(), "the record list and AVL index should agree");
        Check.Equal(0, result.ChangedGroups.Count, "groups re-analyzed");
        Check.True(ReferenceEquals(analysisBefore, session.Analysis), "the analysis should not be rerun");
        Check.SequenceEqual(findingsBefore, FindingIds(session), "findings");
    }

    /// <summary>
    /// Verifies that the validator returns the expected rejection reasons for invalid records.
    /// </summary>
    private static void Imp10RejectionReasons()
    {
        var validator = new RecordValidator(CurrentWindow, EvaluationTime);

        RecordCheck valid = validator.Validate(TestData.ToRaw(ValidRecord()));
        Check.True(valid.IsValid, $"the base record should be valid, got: {string.Join("; ", valid.Reasons)}");

        (string Name, Action<JsonObject> Break, string[] Expected)[] cases =
        [
            ("negative metric", r => r["metrics"]!["likes"] = -1, new[] { RejectionReasons.NegativeMetric }),
            ("fractional count", r => r["metrics"]!["views"] = 10.5, new[] { RejectionReasons.NonIntegerCount }),
            ("id with a fraction", r => r["id"] = 1.5, new[] { RejectionReasons.InvalidId }),
            ("likes above views", r => r["metrics"]!["likes"] = 500, new[] { RejectionReasons.InteractionsExceedViews }),
            ("watch time above views * duration", r => r["metrics"]!["watchSeconds"] = 10_000_000, new[] { RejectionReasons.InvalidWatchTime }),
            ("zero duration", r => r["metrics"]!["durationSeconds"] = 0, new[] { RejectionReasons.InvalidWatchTime }),
            ("period end not after start", r => r["tags"]!["periodEndUtc"] = "2026-10-01T00:00:00Z", new[] { RejectionReasons.InvalidPeriod }),
            ("current cohort on a baseline date", r => r["tags"]!["cohort"] = "current", new[] { RejectionReasons.CohortTimestampMismatch }),
            ("unknown cohort", r => r["tags"]!["cohort"] = "xyz", new[] { RejectionReasons.UnknownCohort, RejectionReasons.CohortTimestampMismatch }),
            ("extra tag", r => r["tags"]!["extra"] = "x", new[] { RejectionReasons.InvalidTagFields }),
            ("empty tag", r => r["tags"]!["topic"] = "", new[] { RejectionReasons.InvalidTagFields }),
            ("timestamp at evaluation time", r =>
            {
                r["timestampUtc"] = "2026-11-20T00:00:00Z";
                r["tags"]!["periodStartUtc"] = "2026-11-20T00:00:00Z";
                r["tags"]!["periodEndUtc"] = "2026-11-21T00:00:00Z";
                r["tags"]!["cohort"] = "current";
            }, new[] { RejectionReasons.TimestampAtOrAfterEvaluation }),
        ];

        foreach ((string name, Action<JsonObject> breakRecord, string[] expected) in cases)
        {
            JsonObject record = ValidRecord();
            breakRecord(record);

            RecordCheck check = validator.Validate(TestData.ToRaw(record));

            Check.False(check.IsValid, $"{name}: should be rejected");
            Check.SequenceEqual(expected, check.Reasons, $"{name}: reasons");
        }
    }

    /// <summary>
    /// Verifies that invalid rule tree and dataset configurations are rejected.
    /// </summary>
    private static void Imp11BadConfigurations()
    {
        string sampleText = File.ReadAllText(TestData.SamplePath);

        (string Name, Action<JsonNode> Break)[] cases =
        [
            ("unknown leaf type", d => FirstLeaf(d)["type"] = "Bogus"),
            ("unknown metric", d => FirstLeaf(d)["metric"] = "bogus"),
            ("unknown operator", d => FirstLeaf(d)["operator"] = "=="),
            ("MinimumSample threshold 2.5", d => FirstLeaf(d)["threshold"] = 2.5),
            ("MinimumSample threshold -1", d => FirstLeaf(d)["threshold"] = -1),
            ("duplicate root id", d => RuleTrees(d)[1]!["id"] = RuleTrees(d)[0]!["id"]!.GetValue<string>()),
            ("severity 0", d => RuleTrees(d)[0]!["severity"] = 0),
            ("severity 4", d => RuleTrees(d)[0]!["severity"] = 4),
            ("empty AND", d => RuleTrees(d)[0]!["tree"]!["children"] = new JsonArray()),
            ("overlapping windows", d => d["configuration"]!["windows"]!["baseline"]!["endUtc"] = "2026-10-27T00:00:00Z"),
            ("rounding above 15", d => d["configuration"]!["roundingDecimalPlaces"] = 16),
            ("missing required key", d => d["configuration"]!.AsObject().Remove("seed")),
            ("ranking mode without id last", d => d["configuration"]!["rankingModes"]!["severity"] = new JsonArray("severity DESC", "timestampUtc DESC")),
        ];

        foreach ((string name, Action<JsonNode> breakConfiguration) in cases)
        {
            JsonNode dataset = JsonNode.Parse(sampleText)!;
            breakConfiguration(dataset);

            var files = new InMemoryFiles();
            files.Add("case.json", TestData.ToRaw(dataset));
            var service = new DatasetService(files, files, AppComposer.CreateRuleTreeBuilder(), new AnalysisService(), AppComposer.CreateWorkspace());

            LoadResult result = service.Load("case.json");

            Check.Equal(ImportFailure.InvalidConfiguration, result.Failure, $"{name} ({string.Join("; ", result.Errors)})");
        }
    }

    /// <summary>
    /// Verifies that a dataset can be loaded entirely from in-memory files.
    /// </summary>
    private static void Imp12InMemoryLoad()
    {
        var files = new InMemoryFiles();
        files.Add("memory/sample.json", TestData.ReadAsRaw(TestData.SamplePath));

        var workspace = AppComposer.CreateWorkspace();
        var service = new DatasetService(files, files, AppComposer.CreateRuleTreeBuilder(), new AnalysisService(), workspace);

        LoadResult result = service.Load("memory/sample.json");

        Check.True(result.Succeeded, result.Message);
        Check.Equal(SampleRecordCount, result.Session!.AcceptedCount, "records");
        Check.Equal("in-memory", result.Session.Identity.Sha256, "the in-memory reader was used");
        Check.True(ReferenceEquals(result.Session, workspace.Active), "the session should be active");
    }

    /// <summary>
    /// Verifies that reports are written correctly, including Markdown escaping and error handling.
    /// </summary>
    private static void Int02ReportWriter()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"cca report {Guid.NewGuid():N}");

        try
        {
            string target = Path.Combine(folder, "out folder", "findings report.md");
            var report = new ReportDocument("Test report", new[]
            {
                new ReportSection("Findings", new ReportBlock[]
                {
                    new ReportParagraph("One finding."),
                    new ReportTable(new[] { "Finding" }, new[] { new[] { "C-view-growth|topic-0/format-0" } })
                })
            });

            IReportWriter writer = AppComposer.CreateReportWriter();
            ReportWriteResult result = writer.Write(target, report);

            Check.True(result.Succeeded, result.Error ?? "");
            string text = File.ReadAllText(target);
            Check.True(text.StartsWith("# Test report"), "the report should start with its title");
            Check.True(text.Contains(@"C-view-growth\|topic-0/format-0"), "the | in a finding ID should be escaped in the table");
            Check.Equal(0, Directory.GetFiles(folder, "*.tmp", SearchOption.AllDirectories).Length, "temp files left behind");

            ReportWriteResult intoFolder = writer.Write(folder, report);
            Check.False(intoFolder.Succeeded, "writing over a folder should fail");
        }
        finally
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }

    #endregion

    #region Helpers...

    /// <summary>
    /// A fresh workspace and a real <see cref="DatasetService"/>.
    /// </summary>
    private static (DatasetService Service, Workspace Workspace) NewServices()
    {
        var workspace = AppComposer.CreateWorkspace();
        return (AppComposer.CreateDatasetService(workspace), workspace);
    }

    /// <summary>
    /// Loads the sample dataset and verifies that it was loaded successfully with the expected record count.
    /// </summary>
    /// <param name="service">The <see cref="DatasetService"/> used to load the sample.</param>
    /// <returns>The loaded session.</returns>
    private static Session LoadSample(DatasetService service)
    {
        LoadResult result = service.Load(TestData.SamplePath);
        Check.True(result.Succeeded, $"the sample should load: {result.Message}");
        Check.Equal(SampleRecordCount, result.Session!.AcceptedCount, "records in the sample");
        return result.Session;
    }

    /// <summary>
    /// Gets the IDs of all findings in a session.
    /// </summary>
    /// <param name="session">The <see cref="Session"/> containing the findings.</param>
    /// <returns>A list of finding IDs in their original order.</returns>
    private static List<string> FindingIds(Session session)
    {
        var ids = new List<string>();
        foreach (Finding finding in session.Findings)
            ids.Add(finding.Id);

        return ids;
    }

    /// <summary>
    /// Represents a record that passes every stage.
    /// </summary>
    private static JsonObject ValidRecord() => new()
    {
        ["id"] = 1,
        ["timestampUtc"] = "2026-10-01T00:00:00Z",
        ["entityId"] = "topic-0/format-0",
        ["kind"] = "content-period",
        ["metrics"] = new JsonObject
        {
            ["views"] = 111,
            ["likes"] = 8,
            ["comments"] = 1,
            ["shares"] = 1,
            ["watchSeconds"] = 9990,
            ["durationSeconds"] = 120
        },
        ["tags"] = new JsonObject
        {
            ["contentId"] = "content-000000",
            ["topic"] = "topic-0",
            ["format"] = "format-0",
            ["periodStartUtc"] = "2026-10-01T00:00:00Z",
            ["periodEndUtc"] = "2026-10-02T00:00:00Z",
            ["cohort"] = "baseline"
        }
    };

    /// <summary>
    /// Gets the rule trees from a dataset's configuration.
    /// </summary>
    /// <param name="dataset">The <see cref="DatasetService"/> containing the configuration.</param>
    /// <returns>The <see cref="JsonArray"/> of rule trees.</returns>
    private static JsonArray RuleTrees(JsonNode dataset) => dataset["configuration"]!["ruleTrees"]!.AsArray();

    /// <summary>
    /// Gets the first leaf of the first rule tree.
    /// </summary>
    /// <param name="dataset">The <see cref="DatasetService"/> containing the rule trees.</param>
    /// <returns>The first child node of the first rule tree.</returns>
    private static JsonNode FirstLeaf(JsonNode dataset) => RuleTrees(dataset)[0]!["tree"]!["children"]![0]!;

    #endregion
}