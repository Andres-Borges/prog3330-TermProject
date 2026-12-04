//++ **Workspace**
// Created by Andres Borges on 2026-12-04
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
    /// The sorting algorithm for bulk sorts.
    /// </summary>
    /// <remarks>Merge sort by default.</remarks>
    public FindingSorter Sorter { get; private set; } = new MergeSorter();

    /// <summary>
    /// The ranking mode the user picked.
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> to use the dataset's first mode.
    /// </remarks>
    public string? RankingMode { get; private set; }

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
    /// Selectes the sorting algorithm, and applyies it to the active findings.
    /// </summary>
    /// <param name="sorter">The sorting algoright to select.</param>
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