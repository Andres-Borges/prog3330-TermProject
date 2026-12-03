// Created by Jess Nguyen 2026-12-01

using System;
using Cca.Domain.Records;

namespace Cca.Application.Services;

// Provides two ways to search for a record by ID:
// AVL search and linear search.
//
// AVL search uses the balanced tree to find records efficiently.
// Linear search reads records one by one using the custom iterator.
//
// Both methods return LookupResult so the team can compare
// their results and key comparison counts.
//
// This service does not store or modify records.

public sealed class LookupService
{
    private readonly IRecordIndex index;
    private readonly IRecordSource records;

    // Receive the existing index and collection from RecordStore.
    //
    // Use interfaces instead of depending directly on
    // AvlIndex and RecordList (Dependency Inversion).
    public LookupService(
        IRecordIndex index,
        IRecordSource records)
    {
        this.index = index
            ?? throw new ArgumentNullException(nameof(index));

        this.records = records
            ?? throw new ArgumentNullException(nameof(records));
    }

    // Searches for a record using the AVL index.
    // AVL lookup has O(log n) time complexity.
    public LookupResult FindById(long id)
    {
        // AvlIndex handles the actual search
        // and counts the number of key comparisons.
        index.TryFind(
            id,
            out ContentRecord? record,
            out int comparisons);

        // Package the search result for the caller.
        return new LookupResult(
            id,
            record,
            comparisons,
            "AVL");
    }

    // Searches for a record by reading records one by one.
    // Linear search has O(n) time complexity in the worst case.
    public LookupResult FindLinear(long id)
    {
        int comparisons = 0;

        // foreach automatically uses our custom RecordIterator
        // to read records in their original insertion order.
        foreach (ContentRecord record in records)
        {
            // One key comparison per visited record.
            comparisons++;

            // Stop searching once the matching ID is found.
            if (record.Id == id)
            {
                return new LookupResult(
                    id,
                    record,
                    comparisons,
                    "Linear");
            }
        }

        // All records were checked, but the ID was not found.
        return new LookupResult(
            id,
            null,
            comparisons,
            "Linear");
    }
}