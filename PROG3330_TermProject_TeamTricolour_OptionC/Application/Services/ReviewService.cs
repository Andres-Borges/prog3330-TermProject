using System.Globalization;
using Cca.Domain.Findings;
using Cca.Domain.Records;

// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Application.Services;

public sealed class ReviewService
{
    public RankedFindings Rank(IFindingsView findings, AnalysisResult lastAnalysis)
    {
        ArgumentNullException.ThrowIfNull(findings);
        ArgumentNullException.ThrowIfNull(lastAnalysis);

        var items = new List<Finding>(findings.Count);

        foreach (Finding finding in findings) items.Add(finding);

        string? message = items.Count == 0
            ? $"No findings to review. {lastAnalysis.InsufficientCount} root results were InsufficientData."
            : null;
        
        return new RankedFindings(items, lastAnalysis.InsufficientCount, message);
    }

    public ReviewResult Review(IFindingsView findings, IRecordIndex index, string selection)
    {
        ArgumentNullException.ThrowIfNull(findings);
        ArgumentNullException.ThrowIfNull(index);

        if (findings.Count == 0) return ReviewResult.Problem("No findings to review.");

        Finding? finding = string.IsNullOrWhiteSpace(selection)
            ? null
            : Pick(findings, selection.Trim());
        
        if (finding is null) return ReviewResult.Problem($"Pick 1 to {findings.Count}, or a finding ID from the list.");

        var records = new ContentRecord[finding.SupportingRecordIds.Count];
        long comparisons = 0;

        for (int i = 0; i < records.Length; i++)
        {
            long id = finding.SupportingRecordIds[i];
            bool found = index.TryFind(id, out ContentRecord? record, out int steps);
            comparisons += steps;

            if (!found || record is null) throw new InvalidOperationException($"Record {id} is in finding {finding.Id} but isn't in the index.");

            records[i] = record;
        }

        return ReviewResult.Ok(finding, records, comparisons);
    }

    private static Finding? Pick(IFindingsView findings, string selection)
    {
        bool byPosition = int.TryParse(selection, NumberStyles.Integer, CultureInfo.InvariantCulture, out int position);

        int current = 0;

        foreach (Finding finding in findings)
        {
            current++;
            bool hit = byPosition
                ? current == position
                : string.Equals(finding.Id, selection, StringComparison.Ordinal);
            
            if (hit) return finding;
        }

        return null;
    }
}