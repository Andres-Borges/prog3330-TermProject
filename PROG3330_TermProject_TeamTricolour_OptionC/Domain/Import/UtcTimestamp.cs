//++ **UTC Timestamp**
// Created by Andres Borges on 2026-12-01
//
// Parser for every timestamp in the dataset: ISO 8601, UTC, trailing Z.

using System.Globalization;

namespace Cca.Domain.Import;

/// <summary>
/// Parses and formats a dataset's UTC timestamps.
/// </summary>
public static class UtcTimestamp
{
    #region Fields...

    /// <summary>
    /// The accepted formats for parsing UTC timestamps.
    /// </summary>
    /// <remarks>
    /// The first format is the standard ISO 8601 format with seconds precision, and the second format allows for fractional seconds up to 7 digits.
    /// </remarks>
    private static readonly string[] _formats = ["yyyy-MM-dd'T'HH:mm:ss'Z'", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'"];

    #endregion

    #region Methods...

    /// <summary>
    /// Parses a UTC timestamp string into a DateTime object.
    /// </summary>
    /// <param name="text">The UTC timestamp string to parse.</param>
    /// <param name="utc">The parsed DateTime object.</param>
    /// <returns><see langword="true"/> if the parsing was successful; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? text, out DateTime utc)
    {
        utc = default; // Initialize the output parameter to its default value (DateTime.MinValue)

        if (string.IsNullOrEmpty(text) || text[^1] != 'Z')
            return false;

        return DateTime.TryParseExact(
            text, 
            _formats, 
            CultureInfo.InvariantCulture, 
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, 
            out utc);
    }

    /// <summary>
    /// Formats a DateTime object into a UTC timestamp string in ISO 8601 format with seconds precision.
    /// </summary>
    /// <param name="utc">The DateTime object to format.</param>
    /// <returns>The formatted UTC timestamp string. Example: 2026-12-01T12:00:00Z</returns>
    public static string Format(DateTime utc)
        => utc.ToUniversalTime().ToString(_formats[1], CultureInfo.InvariantCulture);

    #endregion
}