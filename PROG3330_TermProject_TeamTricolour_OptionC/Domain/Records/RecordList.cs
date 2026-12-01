// Created by Jess Nguyen 2026-12-01

using System;
using System.Collections;
using System.Collections.Generic;

namespace Cca.Domain.Records;
// Custom array-backed collection for storing accepted records.
// Records are stored in their original insertion order.
//
// Instead of using the built-in List<ContentRecord>,
// we manage the array and its capacity ourselves.
//
// RecordIterator uses this collection to read records one by one.
// RecordStore manages adding records to this collection.

public sealed class RecordList : IRecordSource
{
    // Array that stores the actual records.
    private ContentRecord[] items;

    // Number of records currently stored.
    // Count is different from the total array capacity.
    private int count;

    // Tracks changes made to the collection.
    private int version;

    public int Count => count;

    // RecordIterator uses Version to detect changes
    // while it is reading the collection.
    internal int Version => version;

    public RecordList(int initialCapacity = 4)
    {
        // The array must have a positive starting capacity.
        if (initialCapacity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialCapacity));
        }

        items = new ContentRecord[initialCapacity];
        count = 0;
        version = 0;
    }

    // Adds a record at the end to preserve insertion order.
    // RecordStore is responsible for checking duplicate IDs.
    internal void Add(ContentRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        // Make sure there is enough space before adding.
        EnsureCapacity();

        items[count] = record;
        count++;

        // Existing iterators must detect this change.
        version++;
    }

    // Doubles the array capacity when the array becomes full.
    internal void EnsureCapacity()
    {
        // No need to resize if there is still available space.
        if (count < items.Length)
        {
            return;
        }

        // Create a larger array.
        // checked prevents integer overflow when doubling capacity.
        ContentRecord[] largerArray =
            new ContentRecord[checked(items.Length * 2)];

        // Copy existing records in the same order.
        for (int i = 0; i < count; i++)
        {
            largerArray[i] = items[i];
        }

        // Replace the old array with the larger one.
        items = largerArray;
    }

    // Allows RecordIterator to access a record by its position.
    // The position must be within the stored records,
    // not just within the total array capacity.
    internal ContentRecord GetAt(int index)
    {
        if (index < 0 || index >= count)
        {
            throw new ArgumentOutOfRangeException(
                nameof(index));
        }

        return items[index];
    }

    // Creates a new iterator each time foreach is used.
    // This allows multiple iterators to have independent positions.
    public IEnumerator<ContentRecord> GetEnumerator()
    {
        return new RecordIterator(this);
    }

    // Required for the non-generic IEnumerable interface.
    // Both versions use the same custom iterator.
    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}