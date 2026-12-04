using Cca.Domain.Findings;
using Cca.Domain.Records;

// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Application.Services;

public sealed record RankedFindings(IReadOnlyList<Finding> Items, int InsufficientRoots, string? Message);

public sealed class ReviewResult
{
    public Finding? Finding { get; }
    public IReadOnlyList<ContentRecord> Records { get; }
    public long Comparisons { get; }
    public string? Message { get; }
    public bool Succeeded => Message is null;
    private ReviewResult(Finding? finding, IReadOnlyList<ContentRecord> records, long comparisons, string? message)
    {
        Finding = finding;
        Records = records;
        Comparisons = comparisons;
        Message = message;
    }

    public static ReviewResult Ok(Finding finding, IReadOnlyList<ContentRecord> records, long comparisons)
    {
        ArgumentNullException.ThrowIfNull(finding);
        ArgumentNullException.ThrowIfNull(records);

        return new ReviewResult(finding, records, comparisons, null);
    }

    public static ReviewResult Problem(string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        return new ReviewResult(null, [], 0, message);
    }
}