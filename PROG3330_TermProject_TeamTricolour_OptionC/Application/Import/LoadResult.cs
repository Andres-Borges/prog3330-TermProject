//++ **Load Result**
// Created by Andres Borges on 2026-12-04
//
// This class represents what the DatasetService returns from a load or reload.

using Cca.Domain.Import;

namespace Cca.Application.Import;

/// <summary>
/// Represents why the load or append failed.
/// </summary>
public enum ImportFailure
{
    None,
    InvalidPath,
    FileNotFound,
    ReadFailed,
    InvalidEnvelope,
    InvalidConfiguration,
    NoDataset
}

/// <summary>
/// The result of a load or reload.
/// </summary>
/// <remarks>
/// Leaves the previous session untouched on failure.
/// </remarks>
public sealed class LoadResult
{
    #region Properties...

    /// <summary>
    /// Indicates wheather the load succeeded or not.
    /// </summary>
    /// <remarks>
    /// <see langword="true"/> when the new dataset is now active.
    /// </remarks>
    public bool Succeeded => Failure is ImportFailure.None;

    /// <summary>
    /// Any known reason of why the load or append failed.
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
    /// The new active session.
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> on failure.
    /// </remarks>
    public Session? Session { get; }

    /// <summary>
    /// A read-only list of all the errors found.
    /// </summary>
    public IReadOnlyList<string> Errors { get; }

    /// <summary>
    /// The active session's import report.
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> on failure.
    /// </remarks>
    public ImportReport? Import => Session?.Import;

    /// <summary>
    /// A one-line message for the user.
    /// </summary>
    public string Message => Succeeded
        ? $"Loaded {ResolvedPath}: {Session!.Import.AcceptedCount} accepted, {Session.Import.RejectedCount} rejected."
        : $"Load failed ({Failure}): {string.Join("; ", Errors)}. The previous dataset is still active.";

    #endregion

    #region Constructors...

    // Private to ensure the use of the factory methods
    private LoadResult(ImportFailure failure, string? resolvedPath, Session? session, IReadOnlyList<string> errors)
    {
        Failure = failure;
        ResolvedPath = resolvedPath;
        Session = session;
        Errors = errors;
    }

    #endregion

    #region Factory Methods...

    /// <summary>
    /// A successful load result, where the load worked and the <paramref name="session"/> is now active.
    /// </summary>
    /// <param name="session">The new active session.</param>
    /// <returns>A <see cref="LoadResult"/> with no errors, and the new active session.</returns>
    public static LoadResult Loaded(Session session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return new LoadResult(ImportFailure.None, session.Identity.Path, session, []);
    }

    /// <summary>
    /// A failed load result.
    /// </summary>
    /// <remarks>
    /// In this case, the active session is not changed.
    /// </remarks>
    /// <param name="failure">The reason why the load failed.</param>
    /// <param name="resolvedPath">The resolved path.</param>
    /// <param name="errors">A list of all the errors.</param>
    /// <returns>A <see cref="LoadResult"/> with errors, and the active session unchanged.</returns>
    /// <exception cref="ArgumentException">Thrown if no errors or failure reason was given.</exception>
    public static LoadResult Failed(ImportFailure failure, string? resolvedPath, IReadOnlyList<string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        if (failure is ImportFailure.None)
            throw new ArgumentException("A failed load needs a failure reason.", nameof(failure));
        if (errors.Count == 0)
            throw new ArgumentException("A failed load needs at least one error.", nameof(errors));

        // We use a copy to ensure immutability
        return new LoadResult(failure, resolvedPath, null, [.. errors]);
    }

    #endregion
}