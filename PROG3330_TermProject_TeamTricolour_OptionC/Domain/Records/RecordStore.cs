// Created by Jess Nguyen 2026-12-01

using System;

namespace Cca.Domain.Records;


// Manages RecordList and AvlIndex together.
//
// Every accepted record must exist in both structures:
// RecordList preserves the original insertion order.
// AvlIndex provides efficient lookup by ID.
//
// RecordStore prevents the two structures from becoming
// inconsistent by managing insertion in one place.
//
// Andres uses TryAdd() after validating a record.
// Aden and LookupService use the read-only interfaces.

public sealed class RecordStore
{
    private readonly RecordList records;
    private readonly AvlIndex index;

    // Expose read-only interfaces so other classes
    // cannot independently add records to either structure.
    public IRecordSource Records => records;

    public IRecordIndex Index => index;

    public int Count => records.Count;

    public RecordStore()
    {
        // Both structures start empty.
        records = new RecordList();
        index = new AvlIndex();
    }

    // Adds the same accepted record to both data structures.
    // Returns false if the ID is invalid or already exists.
    public bool TryAdd(ContentRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        // Record IDs must be positive.
        if (record.Id <= 0)
        {
            return false;
        }

        // Use the AVL index to check for duplicate IDs
        // instead of searching through the entire collection.
        if (index.TryFind(record.Id, out _, out _))
        {
            return false;
        }

        // Prepare enough array space before changing the AVL tree.
        // This avoids a resize failure after AVL insertion succeeds.
        records.EnsureCapacity();

        // Insert into the AVL tree first.
        if (!index.TryAdd(record))
        {
            return false;
        }

        // Only append to RecordList after AVL insertion succeeds.
        // Both structures reference the same ContentRecord object.
        records.Add(record);

        return true;
    }

    // Used by tests to verify that both data structures
    // contain the same records and remain consistent.
    public bool ValidateConsistency()
    {
        // Both structures must contain the same number of records.
        if (records.Count != index.Count)
        {
            return false;
        }

        // The AVL tree must also be structurally valid.
        if (!index.ValidateBalance())
        {
            return false;
        }

        // Read every record using the custom iterator
        // and check whether it also exists in the AVL index.
        foreach (ContentRecord record in records)
        {
            bool found = index.TryFind(
                record.Id,
                out ContentRecord? indexedRecord,
                out _);

            // Both structures must reference the same object,
            // not just two objects with matching IDs.
            if (!found ||
                !ReferenceEquals(record, indexedRecord))
            {
                return false;
            }
        }

        return true;
    }
}