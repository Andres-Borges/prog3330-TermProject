//++ **Check**
// Created by Andres Borges on 2026-12-04
// Edited by Aden Hirdes on 2026-12-07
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

    /// <summary>
    /// Fails unless <paramref name="actual"/> has a value, and it's within <paramref name="tolerance"/> of <paramref name="expected"/>
    /// </summary>
    /// <param name="expected">The value we want</param>
    /// <param name="actual">The value we got. Null counts as a failure since undefined isn't a number.</param>
    /// <param name="tolerance">How far off the value is allowed to be</param>
    /// <param name="what">A description of what's being compared.</param>
    /// <exception cref="CheckFailedException>">Thrown if the value is null or too far off from expected.</exception>
    public static void Near(double expected, double? actual, double tolerance, string what)
    {
        if (actual is null)
            throw new CheckFailedException($"{what}: expected {expected}, got null");

        if (Math.Abs(expected - actual.Value) > tolerance)
            throw new CheckFailedException($"{what}: expected {expected} (+/- {tolerance}), got {actual.Value}");
    }

    /// <summary>
    /// Fails unless <paramref name="actual"/> is null, which is how an undefined metric shows up.
    /// </summary>
    /// <param name="actual">The value we got.</param>
    /// <param name="what">A description of what is being checked.</param>
    /// <exception cref="CheckFailedException">Thrown if the value isn't null.</exception>
    public static void Null(double? actual, string what)
    {
        if (actual is not null)
            throw new CheckFailedException($"{what}: expected null (undefined), got {actual.Value}");
    }

    /// <summary>
    /// Fails unless <paramref name="action"/> throws a <typeparamref name="T"/>, or something derived
    /// from it.
    /// </summary>
    /// <typeparam name="T">The exception type we want.</typeparam>
    /// <param name="action">The code that should throw.</param>
    /// <param name="what">A description of what should be rejected.</param>
    /// <returns>The exception that was thrown, in case the test wants to look at its message.</returns>
    /// <exception cref="CheckFailedException">Thrown if nothing was thrown, or the wrong type
    /// was.</exception>
    public static T Throws<T>(Action action, string what) where T : Exception
    {
        try
        {
            action();
        }
        catch (T ex)
        {
            return ex;
        }
        catch (Exception ex)
        {
            throw new CheckFailedException(
                $"{what}: expected {typeof(T).Name}, got {ex.GetType().Name}: {ex.Message}");
        }
 
        throw new CheckFailedException($"{what}: expected {typeof(T).Name}, but nothing was thrown");
    }

    /// <summary>
    /// Fails unless every item is in order according to <paramref name="comparer"/> (ties are fine).
    /// </summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="items">The items, in the order they came out.</param>
    /// <param name="comparer">The order they should be in.</param>
    /// <param name="what">A description of what is being checked.</param>
    /// <param name="name">How to name an item in the failure message. Uses ToString if not
    /// given.</param>
    /// <exception cref="CheckFailedException">Thrown at the first pair that's out of order.</exception>
    public static void Sorted<T>(IReadOnlyList<T> items, IComparer<T> comparer, string what,
        Func<T, string>? name = null)
    {
        name ??= item => item?.ToString() ?? "null";
 
        for (int i = 1; i < items.Count; i++)
        {
            if (comparer.Compare(items[i - 1], items[i]) > 0)
                throw new CheckFailedException(
                    $"{what}: items {i - 1} and {i} are out of order "
                    + $"({name(items[i - 1])} before {name(items[i])})");
        }
    }

    #endregion
}