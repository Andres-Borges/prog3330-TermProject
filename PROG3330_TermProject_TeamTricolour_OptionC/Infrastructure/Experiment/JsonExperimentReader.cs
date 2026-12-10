//++ **JSON Experiment Reader**
// Created by Andres Borges on 2026-12-10
//
// This class reads the experiment's JSON files, which include lookup queries, finding arrays, expected orders and updates.

using Cca.Application.Experiment;
using Cca.Domain.Findings;
using System.Globalization;
using System.Text.Json;

namespace Cca.Infrastructure.Experiment;

/// <summary>
/// Reads the experiment's input files with System.Text.Json.
/// </summary>
public sealed class JsonExperimentReader : IExperimentReader
{
    #region Fields...

    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    #endregion

    #region Methods...

    /// <inheritdoc/>
    public IReadOnlyDictionary<int, LookupQuerySet> ReadLookupQueries(string path)
    {
        QueriesFile file = Read<QueriesFile>(path);

        var sets = new Dictionary<int, LookupQuerySet>();
        foreach ((string size, QueryEntry entry) in file.Sizes ?? new Dictionary<string, QueryEntry>())
        {
            long[] queries = entry.Queries ?? [];
            bool[] expected = entry.ExpectedFound ?? [];
            if (queries.Length != expected.Length)
                throw new InvalidDataException($"size {size} has {queries.Length} queries but {expected.Length} expected results");

            sets[int.Parse(size, NumberStyles.None, CultureInfo.InvariantCulture)] = new LookupQuerySet(queries, expected);
        }

        return sets;
    }

    /// <inheritdoc/>
    public Finding[] ReadFindings(string path)
    {
        FindingDto[] dtos = Read<FindingDto[]>(path);

        var findings = new Finding[dtos.Length];
        for (int i = 0; i < dtos.Length; i++)
            findings[i] = dtos[i].ToFinding();

        return findings;
    }

    /// <inheritdoc/>
    public IReadOnlyDictionary<string, string[]> ReadExpectedOrder(string path)
        => Read<Dictionary<string, string[]>>(path);

    /// <inheritdoc/>
    public FindingUpdates ReadUpdates(string path)
    {
        UpdatesFile file = Read<UpdatesFile>(path);
        if (file.Append is null || file.PriorityUpdate?.Id is null
            || file.ExpectedFirstAfterAppend is null || file.ExpectedFirstAfterPriorityUpdate is null)
            throw new InvalidDataException($"{path} is missing append, priorityUpdate or an expected first finding");

        return new FindingUpdates(file.Append.ToFinding(), file.PriorityUpdate.Id, file.PriorityUpdate.Severity,
            file.PriorityUpdate.PriorityScore, file.ExpectedFirstAfterAppend, file.ExpectedFirstAfterPriorityUpdate);
    }

    /// <summary>
    /// Reads a file and deserializes its JSON content.
    /// </summary>
    /// <typeparam name="T">The type to deserialize the JSON into.</typeparam>
    /// <param name="path">The JSON file path.</param>
    /// <returns>The deserialized object.</returns>
    /// <exception cref="FileNotFoundException">The specified file does not exist.</exception>
    /// <exception cref="DirectoryNotFoundException">The specified directory does not exist.</exception>
    /// <exception cref="InvalidDataException">Thrown when the file is missing.</exception>
    private static T Read<T>(string path)
        => JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options) ?? throw new InvalidDataException($"{path} is empty");

    #endregion

    #region DTOs...

    // This section contains the DTOs used to deserialize the experiment's JSON files.

    /// <summary>
    /// Represents the lookup queries file, grouped by dataset size.
    /// </summary>
    private sealed class QueriesFile 
    {
        #region Properties...

        /// <summary>
        /// Maps dataset sizes to their corresponding lookup queries and expected results.
        /// </summary>
        public Dictionary<string, QueryEntry>? Sizes { get; set; }

        #endregion
    }

    /// <summary>
    /// Represents the lookup queries and expected results for one dataset size.
    /// </summary>
    private sealed class QueryEntry
    {
        #region Properties...

        /// <summary>
        /// The record IDs to look up.
        /// </summary>
        public long[]? Queries { get; set; }

        /// <summary>
        /// Whether each corresponding query is expected to find a record.
        /// </summary>
        public bool[]? ExpectedFound { get; set; }

        #endregion
    }

    /// <summary>
    /// Represents a finding as stored in the experiment's JSON files.
    /// </summary>
    private sealed class FindingDto
    {
        #region Properties...

        /// <summary>
        /// The finding's ID.
        /// </summary>
        public string? Id { get; set; }

        /// <summary>
        /// The ID of the rule that produced the finding.
        /// </summary>
        public string? RuleId { get; set; }

        /// <summary>
        /// The ID of the entity that the finding is about.
        /// </summary>
        public string? EntityId { get; set; }

        /// <summary>
        /// When the finding was made, in UTC.
        /// </summary>
        public DateTime TimestampUtc { get; set; }

        /// <summary>
        /// How serious the finding is.
        /// </summary>
        public int Severity { get; set; }

        /// <summary>
        /// The priority score, used to rank the findings with the same severity.
        /// </summary>
        public double PriorityScore { get; set; }

        /// <summary>
        /// How many items the finding affects.
        /// </summary>
        public long AffectedCount { get; set; }

        /// <summary>
        /// A short explanation of why the finding was raised.
        /// </summary>
        public string? Explanation { get; set; }

        /// <summary>
        /// The IDs of the records that support the finding.
        /// </summary>
        public long[]? SupportingRecordIds { get; set; }

        #endregion

        #region Methods...

        /// <summary>
        /// Creates a finding from the deserialized properties.
        /// </summary>
        /// <remarks>
        /// The <see cref="Finding"/> constructor validates the supplied values and rejects invalid findings.
        /// </remarks>
        /// <returns>The constructed finding.</returns>
        public Finding ToFinding() => new(Id ?? "", RuleId ?? "", EntityId ?? "", TimestampUtc, Severity, PriorityScore,
            AffectedCount, Explanation ?? "", SupportingRecordIds ?? []);

        #endregion
    }

    /// <summary>
    /// Represents the append and priority update operations defined in the updates file.
    /// </summary>
    private sealed class UpdatesFile
    {
        #region Properties...

        /// <summary>
        /// The finding to append.
        /// </summary>
        public FindingDto? Append { get; set; }

        /// <summary>
        /// The priority update to apply.
        /// </summary>
        public PriorityDto? PriorityUpdate { get; set; }

        /// <summary>
        /// The expected first finding after the append.
        /// </summary>
        public string? ExpectedFirstAfterAppend { get; set; }

        /// <summary>
        /// The expected first finding after the priority update.
        /// </summary>
        public string? ExpectedFirstAfterPriorityUpdate { get; set; }

        #endregion
    }

    /// <summary>
    /// Represents the priority values to apply to an existing finding.
    /// </summary>
    private sealed class PriorityDto
    {
        #region Properties...

        /// <summary>
        /// The ID of the finding to update.
        /// </summary>
        public string? Id { get; set; }

        /// <summary>
        /// The new severity value.
        /// </summary>
        public int Severity { get; set; }

        /// <summary>
        /// The new priority score.
        /// </summary>
        public double PriorityScore { get; set; }

        #endregion
    }

    #endregion
}