// Created by Jess Nguyen 2026-12-01
using System;

namespace Cca.Domain.Records;
// A normal Binary Search Tree (BST) follows two rules:
// Smaller IDs go to the left, and larger IDs go to the right.

// A normal BST can become unbalanced when records are
// inserted in increasing or decreasing ID order,
// resulting in O(n) lookup performance in the worst case.

// AVL is a self-balancing BST that uses rotations
// to maintain balance and guarantee O(log n) lookup.

// This index stores ContentRecord objects by their unique IDs
// and implements IRecordIndex for record lookup.never a new record is successfully inserted, the recursive insertion returns upward through the affected ancestors, updating their heights and checking their balance.

public sealed class AvlIndex : IRecordIndex
{
    // Each node stores one accepted record.
    private sealed class Node
    {
        public ContentRecord Record { get; }

        public Node? Left { get; set; }
        public Node? Right { get; set; }

        public int Height { get; set; }

        public Node(ContentRecord record)
        {
            Record = record;
            Height = 1;
        }
    }
    // Fundamental AVL invariant:
    // At every node, the heights of the left and right
    // subtrees must differ by at most 1.
    // |h(L) - h(R)| <= 1

    // Four rotation cases:
    // LL: Rotate right.
    // RR: Rotate left.
    // LR: Rotate the left child left, then rotate the node right.
    // RL: Rotate the right child right, then rotate the node left.

    // For zigzag cases (LR and RL), rotate the child first
    // to convert the imbalance into an LL or RR case.
    private Node? root;
    private int count;

    public int Count => count;

    // Empty tree = 0, leaf node = 1.
    public int Height => GetHeight(root);

    // Useful when testing the four rotation cases.
    public long? RootId => root?.Record.Id;

    // Inserts a record and rejects duplicate IDs.
    internal bool TryAdd(ContentRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        if (record.Id <= 0)
        {
            return false;
        }

        bool added = false;

        root = Insert(root, record, ref added); 

        if (added)
        {
            count++;
        }

        return added;
    }

    // Recursively inserts a record using BST ordering rules.
    private Node Insert(
        Node? node,
        ContentRecord record,
        ref bool added)
    {
        // Found an empty position for the new record.
        if (node == null)
        {
            added = true;
            return new Node(record);
        }

        // Smaller IDs go to the left subtree.
        if (record.Id < node.Record.Id)
        {
            node.Left = Insert(
                node.Left, record, ref added);
        }
        // Larger IDs go to the right subtree.
        else if (record.Id > node.Record.Id)
        {
            node.Right = Insert(
                node.Right, record, ref added);
        }
        else
        {
            // Reject duplicate ID.
            return node;
        }

        // A rejected duplicate must not change the tree.
        if (!added)
        {
            return node;
        }

        // As recursion returns upward, update the height
        // and check the balance of each affected ancestor.
        UpdateHeight(node);

        // Return the subtree root after any required rotation.
        return Rebalance(node);
    }

    // Returns the stored height of a subtree.
    // An empty subtree has height 0.
    private static int GetHeight(Node? node)
    {
        return node == null ? 0 : node.Height;
    }

    // A node's height is 1 plus the height
    // of its tallest child subtree.
    private static void UpdateHeight(Node node)
    {
        node.Height = 1 + Math.Max(
            GetHeight(node.Left),
            GetHeight(node.Right));
    }

    // Calculates the balance factor: left height - right height.
    // Positive = left-heavy.
    // Negative = right-heavy.
    // -1, 0, and 1 are valid AVL balance factors.
    private static int GetBalance(Node? node)
    {
        if (node == null)
        {
            return 0;
        }

        return GetHeight(node.Left)
             - GetHeight(node.Right);
    }

    // imports a new record ID = 30
    // Insertion flow:
    // RecordStore.TryAdd() -> AvlIndex.TryAdd() -> Insert()
    // -> UpdateHeight() -> Rebalance()

    // Restores the AVL invariant when a subtree becomes unbalanced.
    private static Node Rebalance(Node node)
    {
        int balance = GetBalance(node);

        // Left subtree is too tall.
        if (balance > 1)
        {
            // LR case: the left child is right-heavy.
            // Rotate the child first to convert LR into LL.
            if (GetBalance(node.Left) < 0)
            {
                node.Left = RotateLeft(node.Left!);
            }

            // LL case, or final step of LR.
            return RotateRight(node);
        }

        // Right subtree is too tall.
        if (balance < -1)
        {
            // RL case: the right child is left-heavy.
            // Rotate the child first to convert RL into RR.
            if (GetBalance(node.Right) > 0)
            {
                node.Right = RotateRight(node.Right!);
            }

            // RR case, or final step of RL.
            return RotateLeft(node);
        }

        // Already balanced, so no rotation is needed.
        return node;
    }

    // Performs a right rotation to repair a left-heavy imbalance.
    private static Node RotateRight(Node oldRoot)
    {
        // Promote the left child as the new subtree root.
        Node newRoot = oldRoot.Left!;

        // Save the middle subtree so it is not lost.
        Node? middle = newRoot.Right;

        // Move the old root under the new root.
        newRoot.Right = oldRoot;

        // Reattach the middle subtree while preserving BST ordering.
        oldRoot.Left = middle;

        // Update the lower node before the new root,
        // because the new root's height depends on it.
        UpdateHeight(oldRoot);
        UpdateHeight(newRoot);

        return newRoot;
    }

    private static Node RotateLeft(Node oldRoot) // Rotate the subtree rooted at oldRoot to the left (Repair right-heavy subtrees)
    {
        Node newRoot = oldRoot.Right!;
        Node? middle = newRoot.Left;

        newRoot.Left = oldRoot;
        oldRoot.Right = middle;

        UpdateHeight(oldRoot);
        UpdateHeight(newRoot);

        return newRoot;
    }

    // Searches for an ID and counts visited nodes.
    public bool TryFind(
        long id,
        out ContentRecord? record,
        out int comparisons)
    {
        comparisons = 0;
        Node? current = root;

        while (current != null)
        {
            // One key comparison per visited node.
            comparisons++;

            int comparison =
                id.CompareTo(current.Record.Id);

            if (comparison == 0)
            {
                record = current.Record;
                return true;
            }

            if (comparison < 0)
            {
                current = current.Left;
            }
            else
            {
                current = current.Right;
            }
        }

        record = null;
        return false;
    }

    // Checks ordering, stored heights, balance and count.
    public bool ValidateBalance()
    {
        int visitedCount = 0;

        bool valid = ValidateNode(
            root,
            null,
            null,
            out int actualHeight,
            ref visitedCount);

        return valid
            && actualHeight == Height
            && visitedCount == Count;
    }

    private static bool ValidateNode(
        Node? node,
        long? minimum,
        long? maximum,
        out int actualHeight,
        ref int visitedCount)
    {
        if (node == null)
        {
            actualHeight = 0;
            return true;
        }

        visitedCount++;

        long id = node.Record.Id;

        bool correctOrder =
            id > 0
            && (!minimum.HasValue || id > minimum.Value)
            && (!maximum.HasValue || id < maximum.Value);

        bool leftValid = ValidateNode(
            node.Left,
            minimum,
            id,
            out int leftHeight,
            ref visitedCount);

        bool rightValid = ValidateNode(
            node.Right,
            id,
            maximum,
            out int rightHeight,
            ref visitedCount);

        actualHeight =
            1 + Math.Max(leftHeight, rightHeight);

        bool correctHeight =
            node.Height == actualHeight;

        bool balanced =
            Math.Abs(leftHeight - rightHeight) <= 1;

        return correctOrder
            && leftValid
            && rightValid
            && correctHeight
            && balanced;
    }
}
