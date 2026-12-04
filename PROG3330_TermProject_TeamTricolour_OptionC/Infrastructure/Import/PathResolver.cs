//++ **Path Resolver**
// Created by Andres Borges on 2026-12-04
//
// Resolves the user-typed path into an absolute path.

using Cca.Application.Import;

namespace Cca.Infrastructure.Import;

/// <summary>
/// Resolves the user-typed path into an absolute path.
/// </summary>
public sealed class PathResolver : IPathResolver
{
    #region Methods...

    /// <inheritdoc />
    public ResolvedPath Resolve(string? input)
    {
        string original = input ?? "";
        string text = original.Trim();

        if (text.Length >= 2 && ((text[0] == '"' && text[^1] == '"') || (text[0] == '\'' && text[^1] == '\'')))
            text = text[1..^1];

        if (string.IsNullOrWhiteSpace(text))
            return new ResolvedPath(original, null, false, "no path was given");

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(text);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return new ResolvedPath(original, null, false, $"'{text}' isn't a valid path: {ex.Message}");
        }

        if (Directory.Exists(fullPath))
            return new ResolvedPath(original, fullPath, false, $"{fullPath} is a folder, not a file");

        return new ResolvedPath(original, fullPath, File.Exists(fullPath), null);
    }

    #endregion
}