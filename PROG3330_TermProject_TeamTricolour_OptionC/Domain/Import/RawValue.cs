//++ **Raw Value**
// Created by Andres Borges on 2026-12-01
//
// Represents the raw JSON value as read from the dataset file, before any processing or validation.

using System.Globalization;

namespace Cca.Domain.Import;

/// <summary>
/// Represents the raw JSON value as read from the dataset file, before any processing or validation.
/// Sealed class to prevent inheritance and ensure immutability of the raw value representation.
/// </summary>
public sealed class RawValue
{
    #region Properties...

    /// <summary>
    /// The JSON type of the raw value.
    /// </summary>
    public readonly RawKind Kind;

    /// <summary>
    /// The original text.
    /// </summary>
    public readonly string? Text;

    /// <summary>
    /// The object's fields, in file order. Empty for everything else.
    /// </summary>
    public readonly IReadOnlyList<KeyValuePair<string, RawValue>> Properties;

    /// <summary>
    /// A list of items, in file order. Empty for everything else.
    /// </summary>
    public readonly IReadOnlyList<RawValue> Items;

    #endregion

    #region Constructors...

    // Private constructor to ensure immutability and controlled creation of RawValue instances.
    // To create a new instance, use the static factory methods provided in the class.
    private RawValue(RawKind kind, string? text, IReadOnlyList<KeyValuePair<string, RawValue>> properties, IReadOnlyList<RawValue> items)
    {
        Kind = kind;
        Text = text;
        Properties = properties;
        Items = items;
    }

    #endregion

    #region Factory Methods...

    /// <summary>
    /// Creates a <see cref="RawValue"/> object from a JSON string.
    /// </summary>
    /// <param name="value">The value as a string.</param>
    /// <returns>The new <see cref="RawValue"/> object, with Kind set to String.</returns>
    public static RawValue FromString(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new RawValue(RawKind.String, value, [], []);
    }

    /// <summary>
    /// Creates a <see cref="RawValue"/> object from a JSON number represented as a string.
    /// </summary>
    /// <param name="value">The value as a string.</param>
    /// <returns>The new <see cref="RawValue"/> object, with Kind set to Number.</returns>
    public static RawValue FromNumber(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        return new RawValue(RawKind.Number, value, [], []);
    }

    /// <summary>
    /// Creates a <see cref="RawValue"/> object from a JSON boolean represented as a string.
    /// </summary>
    /// <param name="value">The value as a boolean.</param>
    /// <returns>The new <see cref="RawValue"/> object, with Kind set to Bool.</returns>
    public static RawValue FromBool(bool value)
        => new(RawKind.Bool, value.ToString().ToLowerInvariant(), [], []);

    /// <summary>
    /// Creates a <see cref="RawValue"/> object representing a JSON null value.
    /// </summary>
    /// <returns>The new <see cref="RawValue"/> object, with Kind set to Null.</returns>
    public static RawValue FromNull()
        => new(RawKind.Null, null, [], []);

    /// <summary>
    /// Creates a <see cref="RawValue"/> object representing a JSON object.
    /// </summary>
    /// <remarks>
    /// The properties are copied, so changing the source list later has no effect.
    /// </remarks>
    /// <param name="properties">The properties of the JSON object.</param>
    /// <returns>The new <see cref="RawValue"/> object, with Kind set to Object.</returns>
    public static RawValue FromObject(IEnumerable<KeyValuePair<string, RawValue>> properties)
    {
        ArgumentNullException.ThrowIfNull(properties);
        KeyValuePair<string, RawValue>[] copy = [.. properties]; // Copy to ensure immutability
        return new RawValue(RawKind.Object, null, copy, []);
    }

    /// <summary>
    /// Creates a <see cref="RawValue"/> object representing a JSON array.
    /// </summary>
    /// <remarks>
    /// The items are copied, so changing the source list later has no effect.
    /// </remarks>
    /// <param name="items">The items of the JSON array.</param>
    /// <returns>The new <see cref="RawValue"/> object, with Kind set to Array.</returns>
    public static RawValue FromArray(IEnumerable<RawValue> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        RawValue[] copy = [.. items]; // Copy to ensure immutability
        return new RawValue(RawKind.Array, null, [], copy);
    }

    #endregion

    #region Methods...

    /// <summary>
    /// Finds a property by name in the JSON object represented by this <see cref="RawValue"/>.
    /// </summary>
    /// <remarks>
    /// It returns as soon as it finds the first property with the given name, so in the case of duplicate names, only the first one is returned.
    /// </remarks>
    /// <param name="name">The name of the property to find.</param>
    /// <param name="value">When the method returns, contains the value of the property if found; otherwise, null.</param>
    /// <returns><see langword="true"/> if the property is found; otherwise, <see langword="false"/>.</returns>
    public bool TryGet(string name, out RawValue value)
    {
        ArgumentNullException.ThrowIfNull(name);

        foreach (var kvp in Properties)
        {
            if (string.Equals(kvp.Key, name, StringComparison.Ordinal))
            {
                value = kvp.Value;
                return true;
            }
        }

        value = null!; // Assign a default value to the out parameter to satisfy the compiler
        return false;
    }

    /// <summary>
    /// Checks if the JSON object represented by this <see cref="RawValue"/> has exactly the specified property names, with no extra or missing properties.
    /// </summary>
    /// <param name="names">The collection of property names to check.</param>
    /// <returns><see langword="true"/> if the object has exactly the specified properties; otherwise, <see langword="false"/>.</returns>
    public bool HasExactly(IReadOnlyCollection<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);

        if (Kind is not RawKind.Object || Properties.Count != names.Count)
            return false;

        // Use a HashSet to track seen property names for uniqueness and presence checks.
        var seen = new HashSet<string>(StringComparer.Ordinal);

        // Check that all property names in the object are unique and present in the provided collection.
        foreach (var kvp in Properties)
        {
            if (!seen.Add(kvp.Key))
                return false;
        }

        // Check that all names in the provided collection are present in the object's properties.
        foreach (string name in names)
        {
            if (!seen.Contains(name))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Gets the string value of this <see cref="RawValue"/> if it is of kind String; otherwise, returns false.
    /// </summary>
    /// <param name="value">When the method returns, contains the string value if the property is found; otherwise, an empty string.</param>
    /// <returns><see langword="true"/> if the property is found and is a string; otherwise, <see langword="false"/>.</returns>
    public bool TryGetString(out string value)
    {
        if (Kind is RawKind.String && Text is not null)
        {
            value = Text;
            return true;
        }

        value = string.Empty;
        return false;
    }

    /// <summary>
    /// Gets the string value of this <see cref="RawValue"/> if it is of kind String and is not empty or whitespace; otherwise, returns false.
    /// </summary>
    /// <param name="value">When the method returns, contains the string value if the property is found; otherwise, an empty string.</param>
    /// <returns><see langword="true"/> if the property is found and is a string; otherwise, <see langword="false"/>.</returns>
    public bool TryGetNonEmptyString(out string value) 
        => TryGetString(out value) && value.Length > 0; // Only "" is rejected, whitespace is accepted as a valid string.

    /// <summary>
    /// Gets the boolean value of this <see cref="RawValue"/> if it is of kind Bool; otherwise, returns false.
    /// </summary>
    /// <param name="value">When the method returns, contains the boolean value if the property is found; otherwise, false.</param>
    /// <returns><see langword="true"/> if the property is found and is a boolean; otherwise, <see langword="false"/>.</returns>
    public bool TryGetBool (out bool value)
    {
        value = Kind is RawKind.Bool && Text == "true";
        return Kind is RawKind.Bool;
    }

    /// <summary>
    /// Gets the long integer value of this <see cref="RawValue"/> if it is of kind Number and can be parsed as a long; otherwise, returns false.
    /// </summary>
    /// <param name="value">When the method returns, contains the long integer value if the property is found; otherwise, 0.</param>
    /// <returns><see langword="true"/> if the property is found and can be parsed as a long; otherwise, <see langword="false"/>.</returns>
    public bool TryGetInt64(out long value)
    {
        value = 0;
        return Kind is RawKind.Number 
            && long.TryParse(Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>
    /// Gets the double value of this <see cref="RawValue"/> if it is of kind Number and can be parsed as a double; otherwise, returns false.
    /// </summary>
    /// <param name="value">When the method returns, contains the double value if the property is found; otherwise, 0.</param>
    /// <returns><see langword="true"/> if the property is found and can be parsed as a double; otherwise, <see langword="false"/>.</returns>
    public bool TryGetDouble(out double value)
    {
        value = 0;
        return Kind is RawKind.Number 
            && double.TryParse(Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && double.IsFinite(value);
    }

    /// <summary>
    /// Gets the whole number value of this <see cref="RawValue"/> if it is of kind Number and can be parsed as a whole number (long); otherwise, returns false.
    /// </summary>
    /// <remarks>
    /// Useful for cases where the number might be represented as a double but is actually a whole number (e.g., "42.0", "1e3").
    /// </remarks>
    /// <param name="value">When the method returns, contains the whole number value if the property is found; otherwise, 0.</param>
    /// <returns><see langword="true"/> if the property is found and can be parsed as a whole number; otherwise, <see langword="false"/>.</returns>
    public bool TryGetWholeNumber(out long value)
    {
        if (TryGetInt64(out value))
            return true;

        value = 0;
        if (!TryGetDouble(out double doubleValue) || Math.Truncate(doubleValue) != doubleValue)
            return false;

        // Check if the double value is within the range of long.
        // We use (double)long.MaxValue + 1 to avoid overflow when doubleValue is exactly long.MaxValue.
        if (doubleValue >= (double)long.MaxValue + 1 || doubleValue < long.MinValue)
            return false;

        value = (long)doubleValue;
        return true;
    }

    /// <summary>
    /// Short description used for error messages.
    /// </summary>
    /// <remarks>
    /// Examples include "the string: \"Hello, World!\"", "the number: 42"
    /// </remarks>
    /// <returns>The description of the raw value.</returns>
    public string Describe()
    {
        return Kind switch
        {
            RawKind.Object => $"an object",
            RawKind.Array => $"an array",
            RawKind.String => $"the string: \"{Text}\"",
            RawKind.Number => $"the number: {Text}",
            RawKind.Bool => Text ?? $" a boolean",
            _ => "null"
        };
    }

    #endregion
}

/// <summary>
/// Represents the JSON kind of a raw value.
/// </summary>
public enum RawKind
{
    Object = 0,
    Array = 1,
    String = 2,
    Number = 3,
    Bool = 4,
    Null = 5
}