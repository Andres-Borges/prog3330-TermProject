//++ **In Memory Files**
// Created by Andres Borges on 2026-12-04
//
// In-memory test implementation of IDatasetReader and IPathResolver, with no filesystem access.

using Cca.Application.Import;
using Cca.Domain.Import;

namespace Cca.Tests.Support;

/// <summary>
/// In-memory test implementation of <see cref="IDatasetReader"/> and <see cref="IPathResolver"/>, with no filesystem access.
/// </summary>
public sealed class InMemoryFiles : IDatasetReader, IPathResolver
{
    #region Fields...

    private readonly Dictionary<string, RawValue> _files = new(StringComparer.Ordinal);

    #endregion

    #region Methods...

    /// <summary>
    /// Stores <paramref name="envelope"/> under <paramref name="path"/>.
    /// </summary>
    /// <param name="path">The path to store the <paramref name="envelope"/> to.</param>
    /// <param name="envelope">The <see cref="RawValue"/> to be stored.</param>
    public void Add(string path, RawValue envelope)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(envelope);

        _files[path] = envelope;
    }

    /// <inheritdoc />
    public ResolvedPath Resolve(string? input)
    {
        string text = (input ?? "").Trim();

        return text.Length == 0
            ? new ResolvedPath(input ?? "", null, false, "no path was given")
            : new ResolvedPath(input!, text, _files.ContainsKey(text), null);
    }

    /// <inheritdoc />
    public DatasetReadResult Read(string fullPath)
        => _files.TryGetValue(fullPath, out RawValue? envelope)
            ? DatasetReadResult.Success(new Document(envelope))
            : DatasetReadResult.Failure($"no in-memory file named '{fullPath}'");

    #endregion

    #region Nested Types...

    /// <summary>
    /// Mirrors JsonDatasetDocument.
    /// </summary>
    /// <remarks>
    /// The envelope's records become an empty placeholder, and the real records are handled one at a time.
    /// </remarks>
    private sealed class Document : IDatasetDocument
    {
        #region Fields...

        private readonly IReadOnlyList<RawValue> _records;

        #endregion

        #region Properties...

        /// <inheritdoc/>
        public RawValue Envelope { get; }

        /// <inheritdoc/>
        public string Sha256 => "in-memory";

        /// <inheritdoc/>
        public long SizeBytes => 0;

        /// <inheritdoc/>
        public int RecordCount => _records.Count;

        #endregion

        #region Constructors...

        public Document(RawValue envelope)
        {
            _records = envelope.TryGet("records", out RawValue records) && records.Kind is RawKind.Array
                ? records.Items
                : Array.Empty<RawValue>();

            if (envelope.Kind is not RawKind.Object)
            {
                Envelope = envelope;
                return;
            }

            var properties = new List<KeyValuePair<string, RawValue>>();
            foreach (KeyValuePair<string, RawValue> property in envelope.Properties)
            {
                properties.Add(property.Key == "records" && property.Value.Kind is RawKind.Array
                    ? new KeyValuePair<string, RawValue>(property.Key, RawValue.FromArray([]))
                    : property);
            }

            Envelope = RawValue.FromObject(properties);
        }

        #endregion

        #region Methods...

        /// <inheritdoc/>
        public void ForEachRecord(Action<int, RawValue> visit)
        {
            ArgumentNullException.ThrowIfNull(visit);

            for (int i = 0; i < _records.Count; i++)
                visit(i, _records[i]);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// All in-memory, so no need to dispose.
        /// </remarks>
        public void Dispose() { }

        #endregion
    }

    #endregion
}