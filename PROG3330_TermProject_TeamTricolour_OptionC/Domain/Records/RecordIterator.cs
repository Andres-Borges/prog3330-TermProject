// Created by Jess Nguyen 2026-12-01

using System;
using System.Collections;
using System.Collections.Generic;

namespace Cca.Domain.Records;

// Implements the Iterator design pattern.
//
// Allows records to be read one by one without exposing
// the internal array of RecordList.
//
// Each iterator has its own position, so multiple iterators
// can read the same collection independently.
//
// The iterator also detects changes made to the collection
// after it was created.

public sealed class RecordIterator : IEnumerator<ContentRecord>
{
    private readonly RecordList records;

    // The collection version when this iterator was created.
    private readonly int expectedVersion;

    // Current position in the collection.
    private int position;

    // Tracks whether the iterator has been disposed.
    private bool disposed;

    public RecordIterator(RecordList records)
    {
        this.records = records
            ?? throw new ArgumentNullException(nameof(records));

        // Remember the original version of the collection.
        expectedVersion = records.Version;

        // Start before the first record.
        // MoveNext() must be called before reading Current.
        position = -1;

        disposed = false;
    }

    // Returns the record at the current position.
    public ContentRecord Current
    {
        get
        {
            CheckDisposed();
            CheckVersion();

            // Current is invalid before the first record
            // or after reaching the end of the collection.
            if (position < 0 || position >= records.Count)
            {
                throw new InvalidOperationException(
                    "The iterator is not positioned on a record.");
            }

            return records.GetAt(position);
        }
    }

    // Required for the non-generic IEnumerator interface.
    object IEnumerator.Current => Current;

    // Moves to the next record.
    // Returns true if another record is available.
    public bool MoveNext()
    {
        CheckDisposed();
        CheckVersion();

        if (position < records.Count - 1)
        {
            position++;
            return true;
        }

        // Stay at the end so repeated calls return false.
        position = records.Count;

        return false;
    }

    // Reset is not supported.
    // Create a new iterator to start reading from the beginning.
    public void Reset()
    {
        CheckDisposed();

        throw new NotSupportedException(
            "Create a new iterator instead of resetting.");
    }

    // Marks the iterator as no longer usable.
    // This does not remove any records from the collection.
    public void Dispose()
    {
        disposed = true;
    }

    // If the version changes, a record has been added
    // since this iterator was created.
    // Stop iteration instead of reading a modified collection.
    private void CheckVersion()
    {
        if (expectedVersion != records.Version)
        {
            throw new InvalidOperationException(
                "The collection was modified during iteration.");
        }
    }

    // Prevents the iterator from being used after disposal.
    private void CheckDisposed()
    {
        if (disposed)
        {
            throw new ObjectDisposedException(
                nameof(RecordIterator));
        }
    }
}