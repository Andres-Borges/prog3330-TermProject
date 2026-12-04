//++ **Append Result**
// Created by Andres Borges on 2026-12-04
//
// This class represents what the DatasetService returns from an append.

using Cca.Domain.Import;

namespace Cca.Application.Import;

/// <summary>
/// The result of appending records from a file to the active dataset.
/// </summary>
public sealed class AppendResult
{
    #region Properties...

    /// <summary>
    /// Indicates wheather the append succeeded or not.
    /// </summary>
    /// <remarks>
    /// <see langword="true"/> when the file was read and its records checked.
    /// </remarks>
    public bool Succeeded => Failure is ImportFailure.None;

    /// <summary>
    /// Any known reason of why the append failed.
    /// </summary>
    public ImportFailure Failure { get; }

    /// <summary>
    /// The resolved path.
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> if it could not be resolved.
    /// </remarks>
    public string? ResolvedPath { get; }

    /// <summary>
    /// A report indicating what happened to each record in the file.
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> on failure.
    /// </remarks>
    public ImportReport? Report { get; }

    /// <summary>
    /// A list of group keys that got new records.
    /// </summary>
    public IReadOnlyCollection<string> ChangedGroups { get; }

    /// <summary>
    /// A list of every problem that stopped the append.
    /// </summary>
    public IReadOnlyList<string> Errors { get; }

    /// <summary>
    /// A one-line message for the user.
    /// </summary>
    public string Message => Succeeded
        ? $"Appended from {ResolvedPath}: {Report!.AcceptedCount} accepted, {Report.RejectedCount} rejected."
        : $"Append failed ({Failure}): {string.Join("; ", Errors)}. Nothing was changed.";

    #endregion

    #region Constructors...

    // Private to ensure the use of the factory methods
    private AppendResult(ImportFailure failure, string? resolvedPath, ImportReport? report,
        IReadOnlyCollection<string> changedGroups, IReadOnlyList<string> errors)
    {
        Failure = failure;
        ResolvedPath = resolvedPath;
        Report = report;
        ChangedGroups = changedGroups;
        Errors = errors;
    }

    #endregion

    #region Factory Methods...

    /// <summary>
    /// A successfull append result. The file was read and its records were checked.
    /// </summary>
    /// <param name="resolvedPath">The resolved path.</param>
    /// <param name="report">The import report of the appned.</param>
    /// <param name="changedGroups">The group keys of all the groups that changed.</param>
    /// <returns>A <see cref="AppendResult"/> with no errors, and a list of all the changed groups.</returns>
    public static AppendResult Appended(string resolvedPath, ImportReport report, IReadOnlyCollection<string> changedGroups)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resolvedPath);
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(changedGroups);

        return new AppendResult(ImportFailure.None, resolvedPath, report, [.. changedGroups], []);
    }

    /// <summary>
    /// A failed append result.
    /// </summary>
    /// <remarks>
    /// In this case, the active session is not changed.
    /// </remarks>
    /// <param name="failure">The reason why the append failed.</param>
    /// <param name="resolvedPath">The resolved path.</param>
    /// <param name="errors">A list of all the errors.</param>
    /// <returns>A <see cref="AppendResult"/> with errors, and the active session unchanged.</returns>
    /// <exception cref="ArgumentException">Thrown if no errors or failure reason was given.</exception>
    public static AppendResult Failed(ImportFailure failure, string? resolvedPath, IReadOnlyList<string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        if (failure is ImportFailure.None)
            throw new ArgumentException("A failed append needs a failure reason.", nameof(failure));
        if (errors.Count == 0)
            throw new ArgumentException("A failed append needs at least one error.", nameof(errors));

        return new AppendResult(failure, resolvedPath, null, [], [.. errors]);
    }

    #endregion
}