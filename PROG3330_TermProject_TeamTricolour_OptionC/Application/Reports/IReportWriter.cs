//++ **Report Writer Interface**
// Created by Andres Borges on 2026-12-04
//
// This interface represents the port for saving a report.

namespace Cca.Application.Reports;

/// <summary>
/// Saves a <see cref="ReportDocument"/> to a file.
/// </summary>
public interface IReportWriter
{
    #region Methods...

    /// <summary>
    /// Writes the report to <paramref name="fullPath"/>, replacing any file already there.
    /// </summary>
    /// <param name="fullPath">An already-resolved absolute path.</param>
    /// <param name="report">The report to write.</param>
    /// <returns>Where it was written, or why it couldn't be.</returns>
    ReportWriteResult Write(string fullPath, ReportDocument report);

    #endregion
}

/// <summary>
/// The result of writing a report.
/// </summary>
public sealed class ReportWriteResult
{
    #region Properties...

    /// <summary>
    /// Indicates weather the file was successfully written.
    /// </summary>
    public bool Succeeded => Error is null;

    /// <summary>
    /// The path the report was written to.
    /// </summary>
    public string FullPath { get; }

    /// <summary>
    /// The reason why the file couldn't be written
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> if the write succeeded.
    /// </remarks>
    public string? Error { get; }

    #endregion

    #region Constructors...

    // Private to ensure the use of the factory methods
    private ReportWriteResult(string fullPath, string? error)
    {
        FullPath = fullPath;
        Error = error;
    }

    #endregion

    #region Factory Methods...

    /// <summary>
    /// A report that successfully got written.
    /// </summary>
    /// <param name="fullPath">The path where the report was written to.</param>
    /// <returns>A successful <see cref="ReportWriteResult"/> with the path where it was written to.</returns>
    public static ReportWriteResult Written(string fullPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);
        return new ReportWriteResult(fullPath, null);
    }

    /// <summary>
    /// A report that could not be written.
    /// </summary>
    /// <param name="fullPath">The path where the report tried to writte to.</param>
    /// <param name="error">The reason why it failed.</param>
    /// <returns>A failure <see cref="ReportWriteResult"/> with the path where it tried to writte to, and the failure reason.</returns>
    public static ReportWriteResult Failed(string fullPath, string error)
    {
        ArgumentNullException.ThrowIfNull(fullPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return new ReportWriteResult(fullPath, error);
    }

    #endregion
}