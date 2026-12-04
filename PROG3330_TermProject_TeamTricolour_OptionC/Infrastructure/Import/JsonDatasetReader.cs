//++ **JSON Dataset Reader**
// Created by Andres Borges on 2026-12-04
//
// Reads a dataset file from the disk and parses it with System.Text.Json

using Cca.Application.Import;
using Cca.Domain.Import;
using System.Security.Cryptography;
using System.Text.Json;

namespace Cca.Infrastructure.Import;

public sealed class JsonDatasetReader : IDatasetReader
{
    #region Properties...

    /// <summary>
    /// JSON Document options.
    /// </summary>
    /// <remarks>
    /// We indicate that we are getting strictly JSON, and no trailling commas.
    /// </remarks>
    private static readonly JsonDocumentOptions Options = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
        MaxDepth = 64
    };

    /// <summary>
    /// The UTF-8 byte order mark.
    /// </summary>
    private static readonly byte[] Utf8Bom = [0xEF, 0xBB, 0xBF];

    #endregion

    #region Methods...

    /// <inheritdoc />
    public DatasetReadResult Read(string fullPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);

        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(fullPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return DatasetReadResult.Failure($"couldn't read {fullPath}: {ex.Message}");
        }

        string sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        ReadOnlyMemory<byte> json = bytes;
        if (bytes.AsSpan().StartsWith(Utf8Bom))
            json = json[Utf8Bom.Length..];

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, Options);
        }
        catch (JsonException ex)
        {
            return DatasetReadResult.Failure($"malformed JSON in {fullPath}: {ex.Message}");
        }

        return DatasetReadResult.Success(new JsonDatasetDocument(document, sha256, bytes.LongLength));
    }

    #endregion

    #region Nested Types...

    /// <summary>
    /// A parsed file converted to <see cref="RawValue"/> objects.
    /// </summary>
    private sealed class JsonDatasetDocument : IDatasetDocument
    {
        #region Constant Values...

        private const string RecordsKey = "records";

        #endregion

        #region Fields...

        private readonly JsonDocument _document;
        private readonly JsonElement? _records;

        #endregion

        #region Properties...

        /// <inheritdoc/>
        public RawValue Envelope { get; }

        /// <inheritdoc/>
        public string Sha256 { get; }

        /// <inheritdoc/>
        public long SizeBytes { get; }

        /// <inheritdoc/>
        public int RecordCount => _records?.GetArrayLength() ?? 0;

        #endregion

        #region Constructors...

        public JsonDatasetDocument(JsonDocument document, string sha256, long sizeBytes)
        {
            _document = document;
            Sha256 = sha256;
            SizeBytes = sizeBytes;

            JsonElement root = document.RootElement;

            if (root.ValueKind is not JsonValueKind.Object)
            {
                Envelope = JsonRawConverter.Convert(root);
                return;
            }

            var properties = new List<KeyValuePair<string, RawValue>>();

            foreach (JsonProperty property in root.EnumerateObject())
            {
                if (_records is null && property.NameEquals(RecordsKey) && property.Value.ValueKind is JsonValueKind.Array)
                {
                    _records = property.Value;
                    properties.Add(new KeyValuePair<string, RawValue>(property.Name, RawValue.FromArray([])));
                }
                else
                    properties.Add(new KeyValuePair<string, RawValue>(property.Name, JsonRawConverter.Convert(property.Value)));
            }

            Envelope = RawValue.FromObject(properties);
        }

        #endregion

        #region Methods...
        
        /// <inheritdoc/>
        public void ForEachRecord(Action<int, RawValue> visit)
        {
            ArgumentNullException.ThrowIfNull(visit);

            if (_records is not JsonElement records)
                return;

            int index = 0;
            foreach (JsonElement item in records.EnumerateArray())
                visit(index++, JsonRawConverter.Convert(item));
        }

        /// <inheritdoc/>
        public void Dispose() => _document.Dispose();

        #endregion
    }

    #endregion
}