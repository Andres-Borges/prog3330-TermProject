//++ **Test Data**
// Created by Andres Borges on 2026-12-04
//
// Finds the data pack provided by the instructor and converts it to JSON for tests.

using Cca.Domain.Import;
using Cca.Infrastructure.Import;
using Cca.Tests.Runner;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Cca.Tests.Support;

/// <summary>
/// Finds the data pack provided by the instructor and converts it to JSON for tests.
/// </summary>
/// <remarks>
/// Contains where the data pack is, plus JSON helpers.
/// </remarks>
public static class TestData
{
    #region Properties...

    /// <summary>
    /// The data pack's root path.
    /// </summary>
    /// <remarks>
    /// We use a <see cref="Lazy{T}"/> because finding the data pack's root path is something we only want to do once, and only when it is actually needed.   
    /// </remarks>
    private static readonly Lazy<string?> Root = new(FindPackRoot);

    /// <summary>
    /// The pack's folder.
    /// </summary>
    /// <remarks>
    ///  Throws <see cref="SkipException"/> when it can't be found, so the test is skipped.
    /// </remarks>
    public static string PackRoot => Root.Value
        ?? throw new SkipException("the Option C data pack wasn't found (put it in data/Option_C_Creator_Content or set CCA_PACK_ROOT)");

    /// <summary>
    /// sample_verified.json, as an absolute path.
    /// </summary>
    public static string SamplePath => Path.Combine(PackRoot, "sample_verified.json");

    #endregion

    #region Methods...

    /// <summary>
    /// A file in the pack's fixtures folder, as an absolute path.
    /// </summary>
    /// <param name="name">The name of the fixture file.</param>
    /// <returns>The absolute path to the fixture file.</returns>
    public static string Fixture(string name) => Path.Combine(PackRoot, "fixtures", name);

    /// <summary>
    /// Reads a JSON file as a mutable node.
    /// </summary>
    /// <param name="path">The path to the JSON file.</param>
    /// <returns>The parsed <see cref="JsonNode"/>.</returns>
    public static JsonNode ReadAsNode(string path) => JsonNode.Parse(File.ReadAllText(path))!;

    /// <summary>
    /// Reads a JSON file into a RawValue.
    /// </summary>
    /// <param name="path">The path to the JSON file.</param>
    /// <returns>The JSON file converted to a <see cref="RawValue"/>.</returns>
    public static RawValue ReadAsRaw(string path)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(path));
        return JsonRawConverter.Convert(document.RootElement);
    }

    /// <summary>
    /// Converts a JSON node built or changed in a test into a RawValue.
    /// </summary>
    /// <param name="node">The <see cref="JsonNode"/> to convert.</param>
    /// <returns>The <see cref="JsonNode"/> converted as a <see cref="RawValue"/>.</returns>
    public static RawValue ToRaw(JsonNode node)
    {
        using JsonDocument document = JsonDocument.Parse(node.ToJsonString());
        return JsonRawConverter.Convert(document.RootElement);
    }

    #region Helpers...

    /// <summary>
    /// Finds the root path of the data pack.
    /// </summary>
    /// <returns>The root path, if found, else <see langword="null"/>.</returns>
    private static string? FindPackRoot()
    {
        string? fromEnvironment = Environment.GetEnvironmentVariable("CCA_PACK_ROOT");
        if (!string.IsNullOrWhiteSpace(fromEnvironment) && File.Exists(Path.Combine(fromEnvironment, "manifest.json")))
            return Path.GetFullPath(fromEnvironment);

        for (DirectoryInfo? folder = new(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            string candidate = Path.Combine(folder.FullName, "data", "Option_C_Creator_Content");
            if (File.Exists(Path.Combine(candidate, "manifest.json")))
                return candidate;
        }

        return null;
    }

    #endregion

    #endregion
}