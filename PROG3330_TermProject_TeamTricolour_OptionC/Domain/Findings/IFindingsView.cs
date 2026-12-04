//++ **Findings View Interface**
// Created by Aden Hirdes on 2026-12-03
//
// TODO: Write document comments.

namespace Cca.Domain.Findings;

public interface IFindingsView : IEnumerable<Finding>
{
    #region Properties...

    int Count { get; }

    #endregion
}