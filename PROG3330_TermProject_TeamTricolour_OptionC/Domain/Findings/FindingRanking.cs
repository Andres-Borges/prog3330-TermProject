// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Findings;

public sealed class FindingRanking : IComparer<Finding>
{
    private readonly (string Field, bool Descending)[] keys;
    public IReadOnlyList<string> Keys { get; }

    private FindingRanking((string, bool)[] keys, IReadOnlyList<string> text)
    {
        this.keys = keys;
        Keys = text;
    }

    public static FindingRanking FromKeys(IReadOnlyList<string> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);

        var parsed = new (string, bool)[keys.Count];

        for (int i = 0; i < keys.Count; i++)
        {
            string[] parts = (keys[i] ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string field = parts.Length > 0 ? parts[0] : "";

            // id always compares ordinally, so it's only ever written one way
            bool valid = field == "id"
                ? parts is [_, "ORDINAL", "ASC"]
                : parts.Length == 2 && IsField(field) && IsDirection(parts[1]);

            if (!valid) throw new ArgumentException($"Can't read ranking key '{keys[i]}'.", nameof(keys));

            parsed[i] = (field, parts[^1] == "DESC");
        }

        // Every mode has to end with the timestamp then ID tie-breakers, so both sorters agree
        if (parsed.Length < 2 || parsed[^2].Item1 != "timestampUtc" || parsed[^1].Item1 != "id") throw new ArgumentException("A ranking has to end with timestampUtc and then id ORDINAL ASC.", nameof(keys));

        return new FindingRanking(parsed, [.. keys]);
    }

    public int Compare(Finding? x, Finding? y)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);

        foreach ((string field, bool descending) in keys)
        {
            int result = field switch
            {
                "severity" => x.Severity.CompareTo(y.Severity),
                "priorityScore" => x.PriorityScore.CompareTo(y.PriorityScore),
                "affectedCount" => x.AffectedCount.CompareTo(y.AffectedCount),
                "timestampUtc" => x.TimestampUtc.CompareTo(y.TimestampUtc),
                "id" => string.CompareOrdinal(x.Id, y.Id),
                _ => throw new InvalidOperationException($"Unknown ranking field '{field}'.")
            };

            if (result != 0) return descending ? -result : result;
        }

        return 0;
    }

    private static bool IsField(string field) => field is "severity" or "priorityScore" or "affectedCount" or "timestampUtc" or "id";

    private static bool IsDirection(string direction) => direction is "ASC" or "DESC";
}