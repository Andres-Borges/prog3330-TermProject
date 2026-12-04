//++ **Check**
// Created by Andres Borges on 2026-12-04
//
// A small collection of assertion helpers.

namespace Cca.Tests.Runner;

/// <summary>
/// Thrown when a check fails.
/// </summary>
public sealed class CheckFailedException(string message) : Exception(message);

/// <summary>
/// Assertions for tests.
/// </summary>
public static class Check
{
    #region Methods...

    /// <summary>
    /// Fails with <paramref name="message"/> unless <paramref name="condition"/> is true.
    /// </summary>
    /// <param name="condition">The condition to check.</param>
    /// <param name="message">The message included if the check fails.</param>
    /// <exception cref="CheckFailedException">Thrown if the condition is false.</exception>
    public static void True(bool condition, string message)
    {
        if (!condition)
            throw new CheckFailedException(message);
    }

    /// <summary>
    /// Fails with <paramref name="message"/> unless <paramref name="condition"/> is false.
    /// </summary>
    /// <param name="condition">The condition to check.</param>
    /// <param name="message">The message included if the check fails.</param>
    public static void False(bool condition, string message) => True(!condition, message);

    /// <summary>
    /// Fails unless the two values are equal.
    /// </summary>
    /// <typeparam name="T">The type of the values being compared.</typeparam>
    /// <param name="expected">The expected value.</param>
    /// <param name="actual">The actual value.</param>
    /// <param name="what">A description of what is being compared.</param>
    /// <exception cref="CheckFailedException">Thrown if the condition is false.</exception>
    public static void Equal<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new CheckFailedException($"{what}: expected {expected}, got {actual}");
    }

    /// <summary>
    /// Fails unless both lists have the same items in the same order.
    /// </summary>
    /// <typeparam name="T">The type of the values being compared.</typeparam>
    /// <param name="expected">The expected sequence of values.</param>
    /// <param name="actual">The actual sequence of values.</param>
    /// <param name="what">A description of what is being compared.</param>
    /// <exception cref="CheckFailedException">Thrown if the condition is false.</exception>
    public static void SequenceEqual<T>(IReadOnlyList<T> expected, IReadOnlyList<T> actual, string what)
    {
        if (expected.Count != actual.Count)
            throw new CheckFailedException(
                $"{what}: expected {expected.Count} items [{string.Join(", ", expected)}], got {actual.Count} [{string.Join(", ", actual)}]");

        for (int i = 0; i < expected.Count; i++)
        {
            if (!EqualityComparer<T>.Default.Equals(expected[i], actual[i]))
                throw new CheckFailedException($"{what}: item {i} expected {expected[i]}, got {actual[i]}");
        }
    }

    #endregion
}