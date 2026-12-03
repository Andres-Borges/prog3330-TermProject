// created by Jess Nguyen 2026-12-01
// IRecordSource for read record and IRecordIndex for finding record
using System;

namespace Cca.Domain.Records;

// Defines the operations available for the record index. AvlIndex implements this interface.

// LookupService depends on this interface instead of depending directly on the AvlIndex implementation.

// Other classes can search and inspect the index,but cannot insert records through this interface.

public interface IRecordIndex
{
    // Number of records stored in the index.
    int Count { get; }

    // Height of the AVL tree.
    int Height { get; }

    // Search by ID and report how many key comparisons were made.
    // Returns true if found, otherwise false.
    bool TryFind(
        long id,
        out ContentRecord? record,
        out int comparisons);

    // Checks whether the tree follows the AVL and BST rules.
    bool ValidateBalance();
}