
// Record Structure Tests
// Created by Jess Nguyen on 2026-12-11
// Workstream 3 - Data Structures and Lookup

using System;
using System.Collections.Generic;
using Cca.Domain.Records;
using Cca.Application.Services;
using Cca.Tests.Runner;

namespace Cca.Tests;

public static class RecordStructureTests
{
    // Register all tests so the team's test runner can execute them.
    public static List<TestCase> All()
    {
        return new List<TestCase>
        {
            new TestCase("AVL01", "LL rotation: 30, 20, 10",
                () => TestRotation(30, 20, 10)),

            new TestCase("AVL02", "RR rotation: 10, 20, 30",
                () => TestRotation(10, 20, 30)),

            new TestCase("AVL03", "LR rotation: 30, 10, 20",
                () => TestRotation(30, 10, 20)),

            new TestCase("AVL04", "RL rotation: 10, 30, 20",
                () => TestRotation(10, 30, 20)),

            new TestCase("AVL05", "Duplicate ID is rejected",
                TestDuplicate),

            new TestCase("AVL06", "Existing and missing IDs",
                TestLookup),

            new TestCase("AVL07", "1000 increasing IDs remain balanced",
                () => TestOrderedInsertion(true)),

            new TestCase("AVL08", "1000 decreasing IDs remain balanced",
                () => TestOrderedInsertion(false)),

            new TestCase("AVL09", "Empty tree has height zero",
                TestEmptyTree),

            new TestCase("AVL10", "Single node has height one",
                TestSingleNode),

            new TestCase("ITER01", "Empty collection",
                TestEmptyIterator),

            new TestCase("ITER02", "Single record traversal",
                TestSingleIterator),

            new TestCase("ITER03", "Multiple records preserve insertion order",
                TestInsertionOrder),

            new TestCase("ITER04", "Repeated traversal returns the same records",
                TestRepeatedTraversal),

            new TestCase("ITER05", "Two independent iterators",
                TestIndependentIterators),

            new TestCase("ITER06", "Current before MoveNext is invalid",
                TestCurrentBeforeStart),

            new TestCase("ITER07", "Current after the end is invalid",
                TestCurrentAfterEnd),

            new TestCase("ITER08", "Repeated MoveNext after end returns false",
                TestRepeatedEnd),

            new TestCase("ITER09", "Collection modification is detected",
                TestModification),

            new TestCase("ITER10", "Reset is not supported",
                TestReset),

            new TestCase("ITER11", "Disposed iterator cannot be used",
                TestDisposedIterator),

            new TestCase("STORE01", "RecordList and AvlIndex stay consistent",
                TestStoreConsistency)
        };
    }

    // =====================================================
    // TEST DATA
    // =====================================================

    // Creates a simple valid record for testing.
    // Only the ID changes because we are testing data
    // structures, not content metric calculations.
    private static ContentRecord CreateRecord(long id)
    {
        DateTime date = new DateTime(
            2026, 10, 10, 0, 0, 0, DateTimeKind.Utc);

        ContentMetrics metrics = new ContentMetrics(
            100, 10, 2, 1, 5000, 120);

        ContentTags tags = new ContentTags(
            "content-" + id,
            "topic-0",
            "format-0",
            date,
            date.AddDays(1),
            Cohort.Baseline);

        return new ContentRecord(
            id,
            date,
            "creator-1",
            "content-period",
            metrics,
            tags);
    }

    // Creates a store containing the requested IDs.
    // Using RecordStore ensures both structures are updated.
    private static RecordStore CreateStore(params long[] ids)
    {
        RecordStore store = new RecordStore();

        foreach (long id in ids)
        {
            Check.True(
                store.TryAdd(CreateRecord(id)),
                "Record should be accepted");
        }

        return store;
    }

    // Reads the IDs through our custom iterator.
    // This array is only used to verify test results.
    private static long[] ReadIds(RecordStore store)
    {
        long[] ids = new long[store.Count];
        int position = 0;

        foreach (ContentRecord record in store.Records)
        {
            ids[position] = record.Id;
            position++;
        }

        Check.Equal(store.Count, position,
            "Number of traversed records");

        return ids;
    }

    // =====================================================
    // STEP 6 - AVL INDEX TESTS
    // =====================================================

    // All four rotation cases should produce the same tree:
    //
    //          20
    //         /  \
    //       10    30
    //
    // Only the original insertion order is different.
    private static void TestRotation(
        long first, long second, long third)
    {
        RecordStore store = new RecordStore();

        long[] ids = { first, second, third };

        foreach (long id in ids)
        {
            Check.True(store.TryAdd(CreateRecord(id)),
                "Insert record " + id);

            // Check balance after every insertion.
            Check.True(store.Index.ValidateBalance(),
                "AVL must remain valid after inserting " + id);
        }

        // RootId is available on AvlIndex itself.
        AvlIndex index = (AvlIndex)store.Index;

        Check.Equal(3, index.Count, "Node count");
        Check.Equal(2, index.Height, "Tree height");
        Check.Equal<long?>(20L, index.RootId, "Root ID");

        // Verify that rotations did not lose any records.
        foreach (long id in ids)
        {
            Check.True(
                index.TryFind(id, out ContentRecord? record, out _),
                "Find record " + id);

            Check.Equal(id, record!.Id, "Retrieved record ID");
        }

        // Rotations must not change the original file order.
        Check.SequenceEqual(ids, ReadIds(store),
            "Original insertion order");

        Check.True(store.ValidateConsistency(),
            "Both data structures must remain consistent");
    }

    // Adding an existing ID must not change either structure.
    private static void TestDuplicate()
    {
        RecordStore store = CreateStore(30, 20, 10);

        int originalHeight = store.Index.Height;

        Check.False(store.TryAdd(CreateRecord(20)),
            "Duplicate ID should be rejected");

        Check.Equal(3, store.Count, "RecordList count");
        Check.Equal(3, store.Index.Count, "AVL count");

        Check.Equal(originalHeight, store.Index.Height,
            "Tree height should not change");

        Check.SequenceEqual(
            new long[] { 30, 20, 10 },
            ReadIds(store),
            "Original order must remain unchanged");

        Check.True(store.ValidateConsistency(),
            "Store consistency after duplicate rejection");
    }

    // Both lookup methods must agree on found/not-found results.
    private static void TestLookup()
    {
        RecordStore store = CreateStore(30, 20, 10);

        Check.True(
            store.Index.TryFind(20, out ContentRecord? record,
                out int comparisons),
            "Existing ID should be found");

        Check.Equal(20L, record!.Id, "Found record ID");
        Check.Equal(1, comparisons, "Root lookup comparisons");

        Check.False(
            store.Index.TryFind(long.MaxValue,
                out ContentRecord? missing,
                out int missingComparisons),
            "Missing ID should not be found");

        Check.True(missing == null,
            "Missing lookup should return null");

        Check.Equal(2, missingComparisons,
            "Missing lookup comparisons");

        LookupService service = new LookupService(
            store.Index, store.Records);

        var avl = service.FindById(10);
        var linear = service.FindLinear(10);

        Check.Equal(2, avl.Comparisons,
            "AVL comparisons for ID 10");

        Check.Equal(3, linear.Comparisons,
            "Linear comparisons for ID 10");

        var avlMissing = service.FindById(long.MaxValue);
        var linearMissing = service.FindLinear(long.MaxValue);

        Check.Equal(2, avlMissing.Comparisons,
            "AVL missing comparisons");

        Check.Equal(3, linearMissing.Comparisons,
            "Linear missing comparisons");
    }

    // An ordinary BST can become a long chain when IDs
    // arrive in sorted order. AVL should prevent this.
    private static void TestOrderedInsertion(bool increasing)
    {
        RecordStore store = new RecordStore();

        for (int i = 1; i <= 1000; i++)
        {
            long id;

            if (increasing)
                id = i;
            else
                id = 1001 - i;

            Check.True(store.TryAdd(CreateRecord(id)),
                "Insert ID " + id);

            // Verify ordering, height and balance after each insert.
            Check.True(store.Index.ValidateBalance(),
                "AVL balance after inserting " + id);
        }

        Check.Equal(1000, store.Count, "Record count");
        Check.Equal(1000, store.Index.Count, "Index count");

        Check.Equal(10, store.Index.Height,
            "Expected AVL height");

        // Every inserted ID must still be retrievable.
        for (long id = 1; id <= 1000; id++)
        {
            Check.True(
                store.Index.TryFind(id,
                    out ContentRecord? record,
                    out int comparisons),
                "Find ID " + id);

            Check.Equal(id, record!.Id, "Retrieved ID");

            Check.True(comparisons <= store.Index.Height,
                "Search must not exceed tree height");
        }

        Check.True(store.ValidateConsistency(),
            "Both structures must remain consistent");
    }

    private static void TestEmptyTree()
    {
        RecordStore store = new RecordStore();

        Check.Equal(0, store.Index.Count, "Empty index count");
        Check.Equal(0, store.Index.Height, "Empty tree height");

        Check.False(
            store.Index.TryFind(10, out _, out int comparisons),
            "Empty tree lookup");

        Check.Equal(0, comparisons,
            "Empty tree comparisons");

        Check.True(store.Index.ValidateBalance(),
            "Empty tree is valid");
    }

    private static void TestSingleNode()
    {
        RecordStore store = CreateStore(10);

        Check.Equal(1, store.Index.Count, "Node count");
        Check.Equal(1, store.Index.Height, "Leaf height");

        Check.True(store.Index.ValidateBalance(),
            "Single node is balanced");
    }

    // =====================================================
    // STEP 7 - ITERATOR TESTS
    // =====================================================

    // An empty collection has nothing to read.
    private static void TestEmptyIterator()
    {
        RecordStore store = new RecordStore();

        using var iterator = store.Records.GetEnumerator();

        Check.False(iterator.MoveNext(),
            "Empty collection should return false");
    }

    // A single record can be read exactly once.
    private static void TestSingleIterator()
    {
        RecordStore store = CreateStore(10);

        using var iterator = store.Records.GetEnumerator();

        Check.True(iterator.MoveNext(),
            "First record should exist");

        Check.Equal(10L, iterator.Current.Id,
            "Current record ID");

        Check.False(iterator.MoveNext(),
            "No second record should exist");
    }

    // RecordList preserves insertion order, not AVL order.
    private static void TestInsertionOrder()
    {
        RecordStore store = CreateStore(30, 10, 20, 5);

        Check.SequenceEqual(
            new long[] { 30, 10, 20, 5 },
            ReadIds(store),
            "Original insertion order");
    }

    // Reading the collection does not remove its records.
    private static void TestRepeatedTraversal()
    {
        RecordStore store = CreateStore(30, 10, 20);

        long[] first = ReadIds(store);
        long[] second = ReadIds(store);

        Check.SequenceEqual(first, second,
            "Both traversals should match");

        Check.Equal(3, store.Count,
            "Traversal must not remove records");
    }

    // Each iterator has its own position.
    private static void TestIndependentIterators()
    {
        RecordStore store = CreateStore(10, 20, 30);

        using var first = store.Records.GetEnumerator();
        using var second = store.Records.GetEnumerator();

        Check.True(first.MoveNext(), "First iterator starts");
        Check.True(first.MoveNext(), "First iterator advances");

        Check.True(second.MoveNext(), "Second iterator starts");

        Check.Equal(20L, first.Current.Id,
            "First iterator position");

        Check.Equal(10L, second.Current.Id,
            "Second iterator position");
    }

    // Current cannot be read before calling MoveNext.
    private static void TestCurrentBeforeStart()
    {
        RecordStore store = CreateStore(10);

        using var iterator = store.Records.GetEnumerator();

        Check.Throws<InvalidOperationException>(
            () => { _ = iterator.Current; },
            "Current before MoveNext");
    }

    // Current becomes invalid after reaching the end.
    private static void TestCurrentAfterEnd()
    {
        RecordStore store = CreateStore(10);

        using var iterator = store.Records.GetEnumerator();

        iterator.MoveNext();
        iterator.MoveNext();

        Check.Throws<InvalidOperationException>(
            () => { _ = iterator.Current; },
            "Current after the end");
    }

    // Once iteration ends, MoveNext must keep returning false.
    private static void TestRepeatedEnd()
    {
        RecordStore store = CreateStore(10);

        using var iterator = store.Records.GetEnumerator();

        iterator.MoveNext();

        Check.False(iterator.MoveNext(), "First end");
        Check.False(iterator.MoveNext(), "Second end");
        Check.False(iterator.MoveNext(), "Third end");
    }

    // Adding a record changes the collection version.
    // The old iterator must detect this change.
    private static void TestModification()
    {
        RecordStore store = CreateStore(10, 20);

        using var iterator = store.Records.GetEnumerator();

        Check.True(iterator.MoveNext(),
            "Start reading the collection");

        Check.True(store.TryAdd(CreateRecord(30)),
            "Add another record");

        Check.Throws<InvalidOperationException>(
            () => iterator.MoveNext(),
            "MoveNext after collection modification");

        Check.Throws<InvalidOperationException>(
            () => { _ = iterator.Current; },
            "Current after collection modification");
    }

    // Our iterator requires a new instance instead of Reset.
    private static void TestReset()
    {
        RecordStore store = CreateStore(10);

        using var iterator = store.Records.GetEnumerator();

        Check.Throws<NotSupportedException>(
            () => iterator.Reset(),
            "Reset should not be supported");
    }

    // A disposed iterator must no longer be usable.
    private static void TestDisposedIterator()
    {
        RecordStore store = CreateStore(10);

        var iterator = store.Records.GetEnumerator();

        iterator.Dispose();

        Check.Throws<ObjectDisposedException>(
            () => iterator.MoveNext(),
            "MoveNext after disposal");

        Check.Throws<ObjectDisposedException>(
            () => { _ = iterator.Current; },
            "Current after disposal");
    }

    // =====================================================
    // RECORD STORE CONSISTENCY TEST
    // =====================================================

    private static void TestStoreConsistency()
    {
        RecordStore store = CreateStore(30, 10, 20);

        Check.True(store.ValidateConsistency(),
            "Initial store consistency");

        Check.True(store.TryAdd(CreateRecord(40)),
            "Append a new record");

        Check.Equal(4, store.Count, "RecordList count");
        Check.Equal(4, store.Index.Count, "AVL count");

        // Both structures should contain the same objects.
        foreach (ContentRecord record in store.Records)
        {
            Check.True(
                store.Index.TryFind(record.Id,
                    out ContentRecord? indexedRecord, out _),
                "Record should exist in AVL index");

            Check.True(
                ReferenceEquals(record, indexedRecord),
                "Both structures should reference the same object");
        }

        Check.False(store.TryAdd(CreateRecord(40)),
            "Duplicate append must be rejected");

        Check.Equal(4, store.Count, "Final record count");
        Check.Equal(4, store.Index.Count, "Final index count");

        Check.True(store.ValidateConsistency(),
            "Final store consistency");
    }
}
