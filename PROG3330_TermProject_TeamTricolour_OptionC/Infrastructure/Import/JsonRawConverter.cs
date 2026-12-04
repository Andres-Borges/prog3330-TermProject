//++ **JSON Raw Converter**
// Created by Andres Borges on 2026-12-04
//
// This class converts a System.Text.Json element into a RawValue tree.

using Cca.Domain.Import;
using System.Text.Json;

namespace Cca.Infrastructure.Import;

/// <summary>
/// Converts a System.Text.JSON element into a <see cref="RawValue"/> tree.
/// </summary>
public static class JsonRawConverter
{
    #region Methods...

    /// <summary>
    /// Converts a JSON element, and all its components.
    /// </summary>
    /// <param name="element">The element to convert.</param>
    /// <returns>The converted JSON element as a <see cref="RawValue"/> object.</returns>
    public static RawValue Convert(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object: 
                return RawValue.FromObject(ConvertProperties(element));
            case JsonValueKind.Array:
                return RawValue.FromArray(ConvertItems(element));
            case JsonValueKind.String:
                return RawValue.FromString(element.GetString()!);
            case JsonValueKind.Number:
                return RawValue.FromNumber(element.GetRawText());
            case JsonValueKind.True:
                return RawValue.FromBool(true);
            case JsonValueKind.False:
                return RawValue.FromBool(false);
            default:
                return RawValue.FromNull();
        }
    }

    /// <summary>
    /// Converts the properties of a JSON element.
    /// </summary>
    /// <param name="element">The element to convert.</param>
    /// <returns>A <see cref="KeyValuePair"/> list of the properties converted as <see cref="RawValue"/> objects.</returns>
    private static List<KeyValuePair<string, RawValue>> ConvertProperties(JsonElement element)
    {
        var properties = new List<KeyValuePair<string, RawValue>>();

        foreach (JsonProperty property in element.EnumerateObject())
            properties.Add(new KeyValuePair<string, RawValue>(property.Name, Convert(property.Value)));

        return properties;
    }

    /// <summary>
    /// Converts the items of a JSON element.
    /// </summary>
    /// <param name="element">The element to convert.</param>
    /// <returns>A list of the items in the JSON element converted as <see cref="RawValue"/> objects.</returns>
    private static List<RawValue> ConvertItems(JsonElement element)
    {
        var items = new List<RawValue>(element.GetArrayLength());

        foreach (JsonElement item in element.EnumerateArray())
            items.Add(Convert(item));

        return items;
    }

    #endregion
}