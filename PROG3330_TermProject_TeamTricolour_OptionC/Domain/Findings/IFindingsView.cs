//++ **Findings View Interface**
// Created by Andres Borges on 2026-12-03
//
// This interface defines the contract for a findings view in the application.

namespace Cca.Domain.Findings;

/// <summary>
/// This interface represents a read-only view of findings in the application.
/// </summary>
/// <remarks>
/// It provides count, current sorter and ranking, and iteration in sorted order.
/// </remarks>
public interface IFindingsView : IEnumerable<Finding>
{
    #region Properties...

    /// <summary>
    /// The number of findings in the view.
    /// </summary>
    int Count { get; }

    /// <summary>
    /// The current sorter used to order the findings in the view.
    /// </summary>
    FindingSorter Sorter { get; }

    /// <summary>
    /// The ranking of the findings in the view, which indicates their relative importance or priority.
    /// </summary>
    FindingRanking Ranking { get; }

    #endregion
}