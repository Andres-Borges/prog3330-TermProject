//++ **Data Presenter**
// Created by Andres Borges on 2026-12-09
//
// This class formats the data use cases for the console (UC02, UC03, UC04, UC05).

using Cca.Application.Import;
using Cca.Application.Services;
using Cca.Domain.Import;
using Cca.Domain.Records;
using System.Globalization;

namespace Cca.Cli.Presenters;

/// <summary>
/// Prints the import report, record traversal, ID lookups and rule evaluations.
/// </summary>
/// <remarks>
/// This class is only responsible for formatting, and does not handle any service logic.
/// </remarks>
public static class DataPresenter
{
    #region Constant Values...

    /// <summary>
    /// Represents how many records to show at each end of a traversal.
    /// </summary>
    private const int EndsShown = 5;

    /// <summary>
    /// Represetns how many supporting IDs to list before shortening the list.
    /// </summary>
    private const int MaxIdsShown = 20;

    #endregion

    #region Methods...

    /// <summary>
    /// Prints the import summary for a session.
    /// </summary>
    /// <remarks>
    /// Includes the initial load and appends done after.
    /// </remarks>
    /// <param name="session">The dataset, that contains the import reports and record counts.</param>
    /// <param name="output">The writer used to display the report.</param>
    public static void PrintImportReport(Session session, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(output);

        output.WriteLine($"Dataset: {session.Identity.Path}");
        PrintReport("Load", session.Import, output);

        for (int i = 0; i < session.Appends.Count; i++)
            PrintReport($"Append {i + 1}", session.Appends[i], output);

        output.WriteLine($"Total now: {session.AcceptedCount} accepted, {session.RejectedCount} rejected.");
    }

    /// <summary>
    /// Prints records in file order and verifies that the record source can be traversed repeatedly.
    /// </summary>
    /// <remarks>
    /// We check that the record can be traversed multiple times by doing a second separete traversal and checking that it produces the same record IDs in the same order.
    /// </remarks>
    /// <param name="records">The record source to traverse.</param>
    /// <param name="output">The writer used to display the records and traversal results.</param>
    public static void PrintTraversal(IRecordSource records, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(output);

        output.WriteLine("Records in file order, through the record iterator:");

        var ids = new List<long>();
        var lastFew = new ContentRecord[EndsShown]; // Contains the last EndsShown records seen
        int count = 0;

        foreach (ContentRecord record in records)
        {
            if (count < EndsShown)
                output.WriteLine(RecordLine(count, record));

            lastFew[count % EndsShown] = record;
            ids.Add(record.Id);
            count++;
        }

        if (count == 0)
        {
            output.WriteLine("0 records.");
            return;
        }

        if (count > EndsShown)
        {
            output.WriteLine("  ...");
            for (int position = Math.Max(EndsShown, count - EndsShown); position < count; position++)
                output.WriteLine(RecordLine(position, lastFew[position % EndsShown]));
        }

        output.WriteLine($"Count: {count} records.");

        // Double-checks that a second traversal produces the same record IDs in the same order.
        int secondCount = 0;
        bool sameOrder = true;
        foreach (ContentRecord record in records)
        {
            if (secondCount >= ids.Count || ids[secondCount] != record.Id)
                sameOrder = false;
            secondCount++;
        }

        sameOrder &= secondCount == count;
        output.WriteLine($"Second traversal: {secondCount} records, {(sameOrder ? "same order" : "DIFFERENT order")} (nothing is consumed).");
    }

    /// <summary>
    /// Prints the result of an AVL index lookup, alongside a linear search comparison.
    /// </summary>
    /// <param name="avl">The result of the AVL index lookup.</param>
    /// <param name="linear">The result of the linear search.</param>
    /// <param name="treeHeight">The height of the AVL tree.</param>
    /// <param name="output">The writer used to display the lookup results.</param>
    public static void PrintLookup(LookupResult avl, LookupResult linear, int treeHeight, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(avl);
        ArgumentNullException.ThrowIfNull(linear);
        ArgumentNullException.ThrowIfNull(output);

        if (avl.Record is ContentRecord record)
        {
            ContentMetrics m = record.Metrics;
            output.WriteLine($"Found id {record.Id}: {UtcTimestamp.Format(record.TimestampUtc)}, group {record.GroupKey}, cohort {record.Tags.Cohort}");
            output.WriteLine($"  views {m.Views}, likes {m.Likes}, comments {m.Comments}, shares {m.Shares}, "
                + $"watch {Number(m.WatchSeconds)} s of {Number(m.DurationSeconds)} s per view");
        }
        else
        {
            output.WriteLine($"Not found: there is no record with id {avl.RequestedId}.");
        }

        output.WriteLine($"AVL index: {avl.Comparisons} key comparisons (tree height {treeHeight}).");
        output.WriteLine($"Linear search through the iterator, for comparison: {linear.Comparisons} comparisons.");
    }

    /// <summary>
    /// Prints the result of a rule inspection.
    /// </summary>
    /// <remarks>
    /// Includes the evaluated nodes and supporting record IDs.
    /// </remarks>
    /// <param name="result">The inspection result containing the evaluated rule nodes.</param>
    /// <param name="output">The writer used to display the inspection results.</param>
    public static void PrintInspection(InspectionResult result, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(output);

        if (!result.Succeeded)
        {
            output.WriteLine(result.Message);
            if (result.ValidChoices.Count > 0)
                output.WriteLine($"Valid choices: {string.Join(", ", result.ValidChoices)}");
            return;
        }

        output.WriteLine($"Rule {result.Root!.Id} (severity {result.Root.Severity}) on group {result.GroupKey}:");

        foreach (InspectedNode node in result.Nodes)
        {
            string indent = new(' ', 2 + node.Depth * 2);
            output.WriteLine($"{indent}{node.Description} -> {node.Result.Outcome}: {node.Result.Explanation}");
        }

        output.WriteLine($"Supporting record IDs: {FormatIds(result.SupportingRecordIds)}");
    }

    #region Helpers...

    /// <summary>
    /// Writes an import summary and its rejected records.
    /// </summary>
    /// <param name="label">The label identifying the import.</param>
    /// <param name="report">The import report containing accepted and rejected records.</param>
    /// <param name="output">The writer used to display the report.</param>
    private static void PrintReport(string label, ImportReport report, TextWriter output)
    {
        output.WriteLine($"{label}: {report.AcceptedCount} accepted, {report.RejectedCount} rejected (of {report.TotalCount} records).");

        foreach (Rejection rejection in report.Rejections)
            output.WriteLine($"  Rejected {rejection}");
    }

    /// <summary>
    /// Formats a content record as a numbered output line.
    /// </summary>
    /// <param name="position">The zero-based position of the record.</param>
    /// <param name="record">The content record to format.</param>
    /// <returns>A formatted line containing the record's position, ID, timestamp, and group key.</returns>
    private static string RecordLine(int position, ContentRecord record)
        => $"  #{position + 1,-6} id {record.Id,-10} {UtcTimestamp.Format(record.TimestampUtc)}  {record.GroupKey}";

    /// <summary>
    /// Formats a number.
    /// </summary>
    /// <param name="value">The number to format.</param>
    /// <returns>The number as a string.</returns>
    private static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats a list of IDs, limiting the number displayed when necessary.
    /// </summary>
    /// <param name="ids">The IDs to format.</param>
    /// <returns>A list of IDs separeted by commas, with the total count when the list exeeds the maximum IDS shown.</returns>
    private static string FormatIds(IReadOnlyList<long> ids)
    {
        if (ids.Count <= MaxIdsShown)
            return string.Join(", ", ids);

        var first = new List<long>(MaxIdsShown);
        for (int i = 0; i < MaxIdsShown; i++)
            first.Add(ids[i]);

        return $"{string.Join(", ", first)}, ... ({ids.Count} in total)";
    }

    #endregion

    #endregion
}