using System.Text.Json;
using Cca.Application.Import;
using Cca.Domain.Findings;
using Cca.Domain.Import;
using Cca.Infrastructure.Composition;
using Cca.Tests.Runner;

// Created by Aden Hirdes on 2026-12-07
//
// Loads the pack files the rule, sorting, and domain tests use.
// TODO: Docu comments

namespace Cca.Tests.Support;

public static class DomainData
{
    private static readonly Lazy<IReadOnlyDictionary<string, FindingRanking>> Rankings = new(ReadRankingModes);

    public static IReadOnlyDictionary<string, FindingRanking> RankingModes => Rankings.Value;

    public static IReadOnlyList<string> ModeNames { get; } = ["severity", "impact"];

    public static Session Load(string path)
    {
        var workspace = AppComposer.CreateWorkspace();
        LoadResult result = AppComposer.CreateDatasetService(workspace).Load(path);

        Check.True(result.Succeeded, $"{Path.GetFileName(path)} should load: {result.Message}");
        return result.Session!;
    }

    public static Session LoadSample() => Load(TestData.SamplePath);

    public static Session LoadEmpty() => Load(TestData.Fixture("empty.json"));

    public static FindingsArray NewFindings(Session session, string mode, FindingSorter? sorter = null) => new(sorter ?? new MergeSorter(), new InsertionSorter(), session.Configuration.RankingModes[mode]);

    public static JsonElement ReadJson(string path)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));

        return document.RootElement.Clone();
    }

    public static JsonElement ReadExpected() => ReadJson(Path.Combine(TestData.PackRoot, "expected_sample.json"));

    public static string SortingFile(string name) => Path.Combine(TestData.PackRoot, "sorting", name);

    public static Finding[] ReadFindings(string name)
    {
        JsonElement array = ReadJson(SortingFile(name));
        var findings = new Finding[array.GetArrayLength()];

        int i = 0;

        foreach (JsonElement item in array.EnumerateArray())
            findings[i++] = ReadFinding(item);

        return findings;
    }

    public static Finding ReadFinding(JsonElement item)
    {
        var ids = new List<long>();
        
        foreach (JsonElement id in item.GetProperty("supportingRecordIds").EnumerateArray())
            ids.Add(id.GetInt64());
        
        string text = item.GetProperty("timestampUtc").GetString()!;

        if (!UtcTimestamp.TryParse(text, out DateTime timestampUtc))
            throw new InvalidOperationException($"Bad timestamp in a sorting file: {text}");

        return new Finding(
            item.GetProperty("id").GetString()!,
            item.GetProperty("ruleId").GetString()!,
            item.GetProperty("entityId").GetString()!,
            timestampUtc,
            item.GetProperty("severity").GetInt32(),
            item.GetProperty("priorityScore").GetDouble(),
            item.GetProperty("affectedCount").GetInt64(),
            item.GetProperty("explanation").GetString()!,
            ids
        );
    }

    public static List<string> ReadStrings(JsonElement array)
    {
        var items = new List<string>();

        foreach (JsonElement item in array.EnumerateArray())
            items.Add(item.GetString()!);
        
        return items;
    }

    public static List<string> Ids(IEnumerable<Finding> findings)
    {
        var ids = new List<string>();

        foreach (Finding finding in findings)
            ids.Add(finding.Id);
        
        return ids;
    }

    private static IReadOnlyDictionary<string, FindingRanking> ReadRankingModes()
    {
        JsonElement configuration = ReadJson(TestData.SamplePath).GetProperty("configuration");
        JsonElement modes = configuration.GetProperty("rankingModes");

        var rankings = new Dictionary<string, FindingRanking>(StringComparer.Ordinal);

        foreach (JsonProperty mode in modes.EnumerateObject())
            rankings[mode.Name] = FindingRanking.FromKeys(ReadStrings(mode.Value));
        
        return rankings;
    }
}