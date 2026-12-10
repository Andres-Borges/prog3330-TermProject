//++ **Import Presenter**
// Created by Andres Borges on 2026-12-08
//
// This class formats load and append results for the console.

using Cca.Application.Import;
using Cca.Application.Services;
using Cca.Domain.Import;

namespace Cca.Cli.Presenters;

/// <summary>
/// Prints the results of a load, reload or append.
/// </summary>
/// <remarks>
/// This class is only responsible for formatting, and does not handle any service logic.
/// </remarks>
public static class ImportPresenter
{
    #region Constant Values...

    /// <summary>
    /// Indicates the maximum amount of rejections that are shown to the user.
    /// </summary>
    /// <remarks>
    /// Important to avoid console flooding.
    /// </remarks>
    private const int MaxRejectionsShown = 20;

    #endregion

    #region Methods...

    /// <summary>
    /// Prints a load or reload.
    /// </summary>
    /// <remarks>
    /// It contains the resolved path, the import summary, and the rejections, or why it failed.
    /// </remarks>
    /// <param name="result">The results of the Load or reload operation.</param>
    /// <param name="output">The writer responsible for writting to the console.</param>
    public static void PrintLoad(LoadResult result, TextWriter output)
    {
        // Validates parameters...
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(output);

        if (result.ResolvedPath is not null)
            output.WriteLine($"Resolved path: {result.ResolvedPath}");

        if (!result.Succeeded)
        {
            output.WriteLine($"Load failed ({result.Failure}).");
            foreach (string error in result.Errors)
                output.WriteLine($"  - {error}");
            output.WriteLine("The previous dataset (if any) is still active.");
            return;
        }

        Session session = result.Session!;
        output.WriteLine($"Loaded: {session.Import.AcceptedCount} accepted, {session.Import.RejectedCount} rejected.");
        PrintRejections(session.Import, output);

        if (session.Analysis.IsEmpty)
            output.WriteLine(AnalysisResult.EmptyMessage);
        else
            output.WriteLine($"Analysis: {session.Analysis.Groups.Count} groups, {session.Findings.Count} findings, "
                + $"{session.Analysis.InsufficientCount} root results with insufficient data.");
    }

    /// <summary>
    /// Prints an append.
    /// </summary>
    /// <remarks>
    /// it contains the resolved path, what was accepted and rejected, and which groups were re-analyzed.
    /// </remarks>
    /// <param name="result">The results of the append operation.</param>
    /// <param name="output">The writer responsible for writting to the console.</param>
    public static void PrintAppend(AppendResult result, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(output);

        if (result.ResolvedPath is not null)
            output.WriteLine($"Resolved path: {result.ResolvedPath}");

        if (!result.Succeeded)
        {
            output.WriteLine($"Append failed ({result.Failure}).");
            foreach (string error in result.Errors)
                output.WriteLine($"  - {error}");
            output.WriteLine("Nothing was changed.");
            return;
        }

        output.WriteLine($"Appended: {result.Report!.AcceptedCount} accepted, {result.Report.RejectedCount} rejected.");
        PrintRejections(result.Report, output);

        output.WriteLine(result.ChangedGroups.Count == 0
            ? "No groups changed, so the findings are unchanged."
            : $"Re-analyzed groups: {string.Join(", ", result.ChangedGroups)}");
    }

    #region Helpers...

    /// <summary>
    /// Prints the rejections for a load or append operation.
    /// </summary>
    /// <remarks>
    /// Only prints up to 20 rejections to avoid flooding the console with rejection reasons.
    /// </remarks>
    /// <param name="report">The import report.</param>
    /// <param name="output">The writer responsible for writting to the console.</param>
    private static void PrintRejections(ImportReport report, TextWriter output)
    {
        int shown = 0;
        foreach (Rejection rejection in report.Rejections)
        {
            if (shown == MaxRejectionsShown)
            {
                output.WriteLine($"  ... and {report.RejectedCount - shown} more rejections.");
                break;
            }

            output.WriteLine($"  Rejected {rejection}");
            shown++;
        }
    }

    #endregion

    #endregion
}