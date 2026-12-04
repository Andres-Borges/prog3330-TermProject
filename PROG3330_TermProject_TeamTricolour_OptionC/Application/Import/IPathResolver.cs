//++ **Path Resolver Interface**
// Created by Andres Borges on 2026-12-04
//
// This interface resolves a user-typed value into an absolute path.

namespace Cca.Application.Import;

/// <summary>
/// Resolves a user-typed value into an absolute path.
/// </summary>
/// <remarks>
/// Additionally, it indicates if the file exists.
/// </remarks>
public interface IPathResolver
{
    #region Methods...

    /// <summary>
    /// Resolves a user-typed value into an absolute path againts the working directory.
    /// </summary>
    /// <param name="input">The user-type value to resolve.</param>
    /// <returns>A <see cref="ResolvedPath"/> object containing the resolved path.</returns>
    ResolvedPath Resolve(string? input);

    #endregion
}

/// <summary>
/// The result of the path that was resolved.
/// </summary>
public sealed class ResolvedPath
{
    #region Properties...

    /// <summary>
    /// The user-typed value.
    /// </summary>
    public string Input { get; }

    /// <summary>
    /// The absolute path.
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> on failure.
    /// </remarks>
    public string? FullPath { get; }

    /// <summary>
    /// <see langword="true"/> when a file exists at <see cref="FullPath"/>.
    /// </summary>
    /// <remarks>
    /// Must be a file, not a folder.
    /// </remarks>
    public bool FileExists { get; }

    /// <summary>
    /// The reasosns for the path failing to resolve.
    /// </summary>
    public string? Error { get; }

    /// <summary>
    /// <see langword="true"/> if the path was resolved and the file exists.
    /// </summary>
    public bool IsUsable => Error is null && FullPath is not null && FileExists;

    #endregion

    #region Constructors...

    public ResolvedPath(string input, string? fullPath, bool fileExists, string? error)
    {
        ArgumentNullException.ThrowIfNull(input);

        Input = input;
        FullPath = fullPath;
        FileExists = fileExists;
        Error = error;
    }

    #endregion
}