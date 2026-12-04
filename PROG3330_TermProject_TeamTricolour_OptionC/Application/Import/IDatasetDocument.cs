//++ **Dataset Document Interface**
// Created by Andres Borges on 2026-12-04
//
// This interface represents a dataset file that has been read and persed, but not yet valiadated.

using Cca.Domain.Import;

namespace Cca.Application.Import;

/// <summary>
/// A dataset file that has been read and persed, but not yet valiadated.
/// </summary>
public interface IDatasetDocument : IDisposable
{
    #region Properties...

    /// <summary>
    /// The top-level object.
    /// </summary>
    RawValue Envelope { get; }

    /// <summary>
    /// File's bytes as lowercase hex.
    /// </summary>
    string Sha256 { get; }

    /// <summary>
    /// The size of the file in bytes.
    /// </summary>
    long SizeBytes { get; }

    /// <summary>
    /// The amount of items the records array has.
    /// </summary>
    int RecordCount { get; }

    #endregion

    #region Methods...

    /// <summary>
    /// This method calls <paramref name="visit"/> once per record, in file order.
    /// </summary>
    /// <remarks>
    /// It uses its zero-based index.
    /// </remarks>
    /// <param name="visit">Callback invoked for each record.</param>
    void ForEachRecord(Action<int, RawValue> visit);

    #endregion
}