using Cca.Domain.Findings;
using Cca.Domain.Rules;

// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Configuration;

public sealed class AnalysisConfiguration
{
    public AnalysisWindow Baseline { get; }
    public AnalysisWindow Current { get; }
    public int RoundingDecimalPlaces { get; }
    public IReadOnlyList<RuleRoot> Roots { get; }
    public IReadOnlyDictionary<string, FindingRanking> RankingModes { get; }

    public AnalysisConfiguration(AnalysisWindow baseline, AnalysisWindow current, int roundingDecimalPlaces, IReadOnlyList<RuleRoot> roots, IReadOnlyDictionary<string, FindingRanking>? rankingModes = null)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(current);
        ArgumentOutOfRangeException.ThrowIfNegative(roundingDecimalPlaces);
        ArgumentNullException.ThrowIfNull(roots);

        Baseline = baseline;
        Current = current;
        RoundingDecimalPlaces = roundingDecimalPlaces;
        Roots = [.. roots];
        RankingModes = rankingModes is null
            ? new Dictionary<string, FindingRanking>(StringComparer.Ordinal)
            : new Dictionary<string, FindingRanking>(rankingModes, StringComparer.Ordinal);
    }
}