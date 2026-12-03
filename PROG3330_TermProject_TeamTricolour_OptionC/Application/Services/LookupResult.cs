// Created by Jess Nguyen 2026-12-01
using System;

using Cca.Domain.Records;

namespace Cca.Application.Services;

// Stores the result of a record lookup.
//
// Both AVL search and linear search return the same result type.
// This makes it easier to display and compare their results
// in the console menu and the lookup experiment.

public sealed class LookupResult
{
    // ID that the user requested.
    public long RequestedId { get; }

    // The matching record, or null if the ID was not found.
    public ContentRecord? Record { get; }

    // Number of key comparisons made during the search.
    public int Comparisons { get; }

    // Identifies which search method was used: AVL or Linear.
    public string Algorithm { get; }

    // A record was found if Record is not null.
    // No need to store a separate boolean value.
    public bool Found => Record != null;

    public LookupResult(
        long requestedId,
        ContentRecord? record,
        int comparisons,
        string algorithm)
    {
        RequestedId = requestedId;
        Record = record;
        Comparisons = comparisons;
        Algorithm = algorithm;
    }
}