using Cca.Application.Import;
using Cca.Domain.Rules.Creation;
using System.Text.Json;

// Created by Aden Hirdes on 2026-12-12

namespace Cca.Infrastructure.Import;

public sealed class JsonRuleSpecReader : IRuleSpecReader
{
    public const int DefaultSeverity = 1;

    private const string TaskKey = "task";

    private static readonly string[] RequiredKeys = ["ruleId", "newLeafType", "metric", "operator", "threshold"];

    public RuleSpecReadResult Read(string fullPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);

        string text;

        try
        {
            text = File.ReadAllText(fullPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return RuleSpecReadResult.Failure([$"couldn't read {fullPath}: {ex.Message}"]);
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(text);

            return ReadRule(document.RootElement);
        }
        catch (JsonException ex)
        {
            return RuleSpecReadResult.Failure([$"malformed JSON in {fullPath}: {ex.Message}"]);
        }
    }

    private static RuleSpecReadResult ReadRule(JsonElement root)
    {
        if (root.ValueKind is not JsonValueKind.Object) return RuleSpecReadResult.Failure(["the rule file has to be a JSON object"]);

        var errors = new List<string>();

        foreach (JsonProperty property in root.EnumerateObject())
        {
            if (Array.IndexOf(RequiredKeys, property.Name) < 0 && property.Name != TaskKey) errors.Add($"unexpected key '{property.Name}'");
        }

        string? id = ReadString(root, "ruleId", errors);
        string? type = ReadString(root, "newLeafType", errors);
        string? metric = ReadString(root, "metric", errors);
        string? op = ReadString(root, "operator", errors);
        double? threshold = ReadNumber(root, "threshold", errors);

        if (errors.Count > 0) return RuleSpecReadResult.Failure(errors);

        var leaf = new LeafRuleSpec(type!, metric!, op!, threshold!.Value);

        return RuleSpecReadResult.Success(new RuleRootSpec(id!, DefaultSeverity, leaf));
    }

    private static string? ReadString(JsonElement obj, string key, List<string> errors)
    {
        if (obj.TryGetProperty(key, out JsonElement value) && value.ValueKind is JsonValueKind.String) return value.GetString();

        errors.Add($"'{key}' has to be a string");

        return null;
    }

    private static double? ReadNumber(JsonElement obj, string key, List<string> errors)
    {
        if (obj.TryGetProperty(key, out JsonElement value) && value.ValueKind is JsonValueKind.Number) return value.GetDouble();

        errors.Add($"'{key}' has to be a number");

        return null;
    }
}
