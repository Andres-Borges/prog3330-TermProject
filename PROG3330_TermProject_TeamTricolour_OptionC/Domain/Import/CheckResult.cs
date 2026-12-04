//++ **Check Result**
// Created by Andres Borges on 2026-12-03
//
// This class represents the result of checking the envelope or the configuration.

namespace Cca.Domain.Import;

/// <summary>
/// This class represents either a checked value, or every problem that was found.
/// </summary>
/// <typeparam name="T">The type of the checked value.</typeparam>
public sealed class CheckResult<T> where T : class
{
    #region Properties...

    /// <summary>
    /// The checked value, or <see langword="null"/> if there were problems.
    /// </summary>
    public T? Value { get; }

    /// <summary>
    /// Every problem found.
    /// </summary>
    /// <remarks>
    /// Empty when the check passed.
    /// </remarks>
    public IReadOnlyList<string> Errors { get; }

    /// <summary>
    /// <see langword="true"/> if the check passed and <see cref="Value"/> is set.
    /// </summary>
    public bool IsValid => Value is not null;

    /// <summary>
    /// All errors displayed in one line.
    /// </summary>
    /// <remarks>
    /// Used for messages.
    /// </remarks>
    public string Summary => string.Join("; ", Errors);

    #endregion

    #region Constructors...

    // Private constructor to enforce the use of factory methods.
    private CheckResult(T? value, IReadOnlyList<string> errors)
    {
        Value = value;
        Errors = errors;
    }

    #endregion

    #region Factory Methods...

    /// <summary>
    /// Creates a check result that passed.
    /// </summary>
    /// <param name="value">The checked value.</param>
    /// <returns>A valid check result.</returns>
    public static CheckResult<T> Valid(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new CheckResult<T>(value, []);
    }

    /// <summary>
    /// Creates a check result that failed.
    /// </summary>
    /// <param name="errors">A list of errors found.</param>
    /// <returns>An invalid check result.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="errors"/> is empty.</exception>
    public static CheckResult<T> Invalid(IReadOnlyList<string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        if (errors.Count == 0)
            throw new ArgumentException("A failed check must have at least one error.", nameof(errors));

        // We use a defensive copy to ensure immutability.
        return new CheckResult<T>(null, [..errors]);
    }

    #endregion
}