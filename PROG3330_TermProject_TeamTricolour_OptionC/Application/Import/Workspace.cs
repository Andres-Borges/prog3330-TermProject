//++ **Workspace**
// Created by Andres Borges on 2026-12-04
// Edited by Aden Hirdes on 2026-12-08
//
// This class holds the active session and the user's sorting and ranking choices.

using Cca.Domain.Findings;

namespace Cca.Application.Import;

/// <summary>
/// Holds the active session and the user's sorting and ranking choices.
/// </summary>
/// <remarks>
/// Choices selected survive the load of another dataset.
/// </remarks>
public sealed class Workspace
{
    #region Properties...

    /// <summary>
    /// The loaded dataset.
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> when nothing is loaded.
    /// </remarks>
    public Session? Active { get; private set; }

    /// <summary>
    /// <see langword="true"/> when a dataset is loaded.
    /// </summary>
    public bool HasDataset => Active is not null;

    /// <summary>
    /// The sorting algorithm for bulk rebuilds, like the analysis after every load.
    /// </summary>
    /// <remarks>Merge sort, wired in the composition root.</remarks>
    public FindingSorter BulkSorter { get; }

    /// <summary>
    /// The sorting algorithm for adding one finding to an already sorted array, like an append or a priority update.
    /// </summary>
    /// <remarks>Insertion sort, wired in the composition root.</remarks>
    public FindingSorter InsertSorter { get; }

    /// <summary>
    /// The sorting algorithm the user picked.
    /// </summary>
    /// <remarks>
    /// Starts as <see cref="BulkSorter"/>. It's used to re-sort the findings when the user changes the algorithm or the ranking mode.
    /// </remarks>
    public FindingSorter Sorter { get; private set; }

    /// <summary>
    /// The ranking mode the user picked.
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> to use the dataset's first mode.
    /// </remarks>
    public string? RankingMode { get; private set; }

    #endregion

    #region Constructors...

    /// <summary>
    /// Creates an empty workspace with no dataset loaded.
    /// </summary>
    /// <param name="bulkSorter">The sorting algorithm for bulk rebuilds.</param>
    /// <param name="insertSorter">The sorting algorithm for adding one finding at a time.</param>
    public Workspace(FindingSorter bulkSorter, FindingSorter insertSorter)
    {
        ArgumentNullException.ThrowIfNull(bulkSorter);
        ArgumentNullException.ThrowIfNull(insertSorter);

        BulkSorter = bulkSorter;
        InsertSorter = insertSorter;
        Sorter = bulkSorter;
    }

    #endregion

    #region Methods...

    /// <summary>
    /// Replaces any existing session with <paramref name="session"/>.
    /// </summary>
    /// <remarks>
    /// <see langword="internal"/> because only the <see cref="DatasetService"/> calls this method.
    /// </remarks>
    /// <param name="session">The session to make active.</param>
    internal void Activate(Session session)
    {
        ArgumentNullException.ThrowIfNull(session);
        Active = session;
    }

    /// <summary>
    /// Clears the active session.
    /// </summary>
    internal void Clear() => Active = null;

    /// <summary>
    /// Selects the sorting algorithm, and re-sorts the active findings with it.
    /// </summary>
    /// <param name="sorter">The sorting algorithm to select.</param>
    public void SelectSorter(FindingSorter sorter)
    {
        ArgumentNullException.ThrowIfNull(sorter);

        Sorter = sorter;
        Active?.Findings.SetSorter(sorter);
    }

    /// <summary>
    /// Selects a ranking mode, by name.
    /// </summary>
    /// <param name="name">The name of the ranking mode to select.</param>
    /// <returns><see langword="false"/> if the selected ranking mode could not be found.</returns>
    public bool SelectRankingMode(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (Active is not null)
        {
            if (!Active.Configuration.RankingModes.TryGetValue(name, out FindingRanking? ranking))
                return false;

            Active.Findings.SetRanking(ranking);
        }

        RankingMode = name;
        return true;
    }

    #endregion
}