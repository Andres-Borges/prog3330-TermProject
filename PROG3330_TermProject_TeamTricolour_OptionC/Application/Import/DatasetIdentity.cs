//++ **Dataset Identity**
// Created by Andres Borges on 2026-12-04
//
// This class is responsible for indetifying a loaded dataset in the header.

namespace Cca.Application.Import;

/// <summary>
/// Represents which data is loaded, with its origin, version, and exact file (SHA-256).
/// </summary>
public sealed class DatasetIdentity
{
    #region Properties...

    /// <summary>
    /// The resolved absolute path the dataset was loaded from.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// The envelope's schemaVersion.
    /// </summary>
    public string SchemaVersion { get; }

    /// <summary>
    /// The envelope's option.
    /// </summary>
    public string Option { get; }

    /// <summary>
    /// The configuration's datasetVersion.
    /// </summary>
    public string DatasetVersion { get; }

    /// <summary>
    /// The dataset's fixed evaluation time.
    /// </summary>
    public DateTime EvaluationTimeUtc { get; }

    /// <summary>
    /// SHA-256 of the file, lowercase hex.
    /// </summary>
    public string Sha256 { get; }

    /// <summary>
    /// Size of the file in bytes.
    /// </summary>
    public long SizeBytes { get; }

    #endregion

    #region Constructors...

    public DatasetIdentity(string path, string schemaVersion, string option, string datasetVersion,
        DateTime evaluationTimeUtc, string sha256, long sizeBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(schemaVersion);
        ArgumentNullException.ThrowIfNull(option);
        ArgumentNullException.ThrowIfNull(datasetVersion);
        ArgumentNullException.ThrowIfNull(sha256);

        Path = path;
        SchemaVersion = schemaVersion;
        Option = option;
        DatasetVersion = datasetVersion;
        EvaluationTimeUtc = evaluationTimeUtc;
        Sha256 = sha256;
        SizeBytes = sizeBytes;
    }

    #endregion
}