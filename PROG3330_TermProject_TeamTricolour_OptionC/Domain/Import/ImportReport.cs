//++ **Import Report**
// Created by Andres Borges on 2026-12-01
//
// This class is responsible for generating and managing import reports within the Cca.Domain.Import namespace.

namespace Cca.Domain.Import;

/// <summary>
/// Represents the report generated after processing an import operation, including the accepted IDs and the reasons for any rejections.
/// </summary>
/// <remarks>
/// Only DatasetService fills this import. Everything else can only read it.
/// </remarks>
public sealed class ImportReport
{
    #region Fields...

    private readonly List<long> _acceptedIds = [];
    private readonly List<Rejection> _rejections = [];

    #endregion

    #region Properties...

    /// <summary>
    /// The amount of accepted records.
    /// </summary>
    public int AcceptedCount => _acceptedIds.Count;

    /// <summary>
    /// The amount of rejected records.
    /// </summary>
    public int RejectedCount => _rejections.Count;

    /// <summary>
    /// The total amount of records in the file.
    /// </summary>
    public int TotalCount => AcceptedCount + RejectedCount;

    /// <summary>
    /// List of accepted record IDs, in file order.
    /// </summary>
    public IReadOnlyList<long> AcceptedIds => _acceptedIds;

    /// <summary>
    /// List of rejected records, in file order.
    /// </summary>
    public IReadOnlyList<Rejection> Rejections => _rejections;

    #endregion

    #region Methods...

    /// <summary>
    /// Adds an accepted ID to the list of accepted IDs.
    /// </summary>
    /// <param name="id">The ID to accept.</param>
    public void Accept(long id)
        => _acceptedIds.Add(id);

    /// <summary>
    /// Adds a rejection to the list of rejections. 
    /// </summary>
    /// <param name="rejection">The rejection to add.</param>
    public void Reject(Rejection rejection)
    {
        ArgumentNullException.ThrowIfNull(rejection);
        _rejections.Add(rejection);
    }

    #endregion
}

/// <summary>
/// Represents one rejected record, includinf its id (if any), where it was in the file, and the reasons for rejection.
/// </summary>
public sealed class Rejection
{
    #region Properties...

    /// <summary>
    /// Zero-based position of the record in the file.
    /// </summary>
    public int RecordIndex { get; }

    /// <summary>
    /// The record's ID if it was a readable integer, otherwise null.
    /// </summary>
    public long? RecordId { get; }

    /// <summary>
    /// Every reason, using the strings in <see cref="RejectionReasons"/>.
    /// </summary>
    public IReadOnlyList<string> Reasons { get; }

    #endregion

    #region Constructors...

    public Rejection(int recordIndex, long? recordId, IReadOnlyList<string> reasons)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(recordIndex);
        ArgumentNullException.ThrowIfNull(reasons);

        if (reasons.Count == 0)
            throw new ArgumentException("A rejection must have at least one reason.", nameof(reasons));

        RecordIndex = recordIndex;
        RecordId = recordId;
        Reasons = [.. reasons]; // We use a copy to ensure immutability of the list.
    }

    #endregion

    #region Methods...

    /// <summary>
    /// One line summary of the rejection, including the record index, optional ID, and reasons.
    /// </summary>
    /// <remarks>
    /// Example output: "records[6] (id -1): id must be positive Int64".
    /// </remarks>
    /// <returns>A string representing the rejection.</returns>
    public override string ToString()
    {
        string id = RecordId is long value ? $" (id {value})" : "";
        return $"records[{RecordIndex}]{id}: {string.Join("; ", Reasons)}";
    }

    #endregion
}