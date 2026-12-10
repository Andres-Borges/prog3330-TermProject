//++ **Experiment Reader Interface**
// Created by Andres Borges on 2026-12-09
//
// This interface represents the port for reading the experiment's input files.

using Cca.Domain.Findings;

namespace Cca.Application.Experiment;

/// <summary>
/// Reads the files of the scalability experiment.
/// </summary>
/// <remarks>
/// A missing file throws <see cref="FileNotFoundException"/> (or <see cref="DirectoryNotFoundException"/>), so the experiment can mark that row "missing".
/// </remarks>
public interface IExperimentReader
{
    #region Methods...

    /// <summary>
    /// Reads the lookup queries, with the expected found/not-found result of each, by dataset size.
    /// </summary>
    /// <param name="path">The path to the lookup query file.</param>
    /// <returns>A <see cref="IReadOnlyDictionary{TKey, TValue}"> mapping each dataset size to its lookup queries and expected results.</returns>
    IReadOnlyDictionary<int, LookupQuerySet> ReadLookupQueries(string path);

    /// <summary>
    /// Reads a plain array of findings.
    /// </summary>
    /// <param name="path">The path to the findings file.</param>
    /// <returns>The findings read from the file.</returns>
    Finding[] ReadFindings(string path);

    /// <summary>
    /// Reads the expected finding ID order for each ranking mode.
    /// </summary>
    /// <param name="path">The path to the expected order file.</param>
    /// <returns>A <see cref="IReadOnlyDictionary{TKey, TValue}"> mapping each ranking mode to its expected finding ID order.</returns>
    IReadOnlyDictionary<string, string[]> ReadExpectedOrder(string path);

    /// <summary>
    /// Reads the single append and priority update, with the expected first finding after each.
    /// </summary>
    /// <param name="path">The path to the updates file.</param>
    /// <returns>The append and priority update details, including the expected first finding after each operation.</returns>
    FindingUpdates ReadUpdates(string path);

    #endregion
}

#region Records...

/// <summary>
/// The lookup queries for one dataset size, in order, with what each one should find.
/// </summary>
/// <param name="Queries">The record IDs to look up, in query order.</param>
/// <param name="ExpectedFound">Whether each corresponding query is expected to find a record.</param>
public sealed record LookupQuerySet(long[] Queries, bool[] ExpectedFound);

/// <summary>
/// One append and one priority update, and which finding should come first after each.
/// </summary>
/// <param name="Append">The finding to append.</param>
/// <param name="PriorityId">The ID of the finding whose priority is updated.</param>
/// <param name="PrioritySeverity">The new severity value for the priority update.</param>
/// <param name="PriorityScore">The new priority score for the priority update.</param>
/// <param name="ExpectedFirstAfterAppend">The expected first finding after the append.</param>
/// <param name="ExpectedFirstAfterPriorityUpdate">The expected first finding after the priority update.</param>
public sealed record FindingUpdates(
    Finding Append, 
    string PriorityId, 
    int PrioritySeverity, 
    double PriorityScore,
    string ExpectedFirstAfterAppend, 
    string ExpectedFirstAfterPriorityUpdate);

#endregion