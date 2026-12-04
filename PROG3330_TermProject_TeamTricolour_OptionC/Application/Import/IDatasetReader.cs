//++ **Dataset Reader Interface**
// Created by Andres Borges on 2026-12-04
//
// This interface represents the port for reading the dataset file.

namespace Cca.Application.Import;

/// <summary>
/// The port for reading the dataset file
/// </summary>
public interface IDatasetReader
{
    #region Methods...

    /// <summary>
    /// This method reads the file at <paramref name="fullPath"/>.
    /// </summary>
    /// <param name="fullPath">An absolute path to be read and parsed.</param>
    /// <returns>A <see cref="DatasetReadResult"/> object with the parsed document, or why it couldn't be read.</returns>
    DatasetReadResult Read(string fullPath);

    #endregion
}

/// <summary>
/// The read result, with either the parsed document, or all the reasons it failed the reading and parsing.
/// </summary>
public sealed class DatasetReadResult
{
    #region Properties...

    /// <summary>
    /// The parsed document.
    /// </summary>
    /// <remarks>
    /// This is <see langword="null"/> on failure.
    /// </remarks>
    public IDatasetDocument? Document { get; }

    /// <summary>
    /// The error indicating why the reading and parsing failed.
    /// </summary>
    /// <remarks>
    /// This is <see langword="null"/> on success.
    /// </remarks>
    public string? Error { get; }

    /// <summary>
    /// <see langword="true"/> when the file has successfully been read and parsed.
    /// </summary>
    public bool Succeeded => Document is not null;

    #endregion

    #region Constructors...

    // Private constructor ensures the use of the factory methods
    private DatasetReadResult(IDatasetDocument? document, string? error)
    {
        Document = document;
        Error = error;
    }

    #endregion

    #region Factory Methods...

    /// <summary>
    /// A successful result, where the file has been read and parsed.
    /// </summary>
    /// <param name="document">The parsed document.</param>
    /// <returns>A <see cref="DatasetReadResult"/> object with the parsed document.</returns>
    public static DatasetReadResult Success(IDatasetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return new DatasetReadResult(document, null);
    }

    /// <summary>
    /// A failure result, where the file could not be read or is not a valid JSON.
    /// </summary>
    /// <param name="error">The reason for failure.</param>
    /// <returns>A <see cref="DatasetReadResult"/> object with the reason for failure.</returns>
    public static DatasetReadResult Failure(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return new DatasetReadResult(null, error);
    }

    #endregion
}