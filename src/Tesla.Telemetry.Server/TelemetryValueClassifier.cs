using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Tesla.Telemetry.Server;

/// <summary>
/// Maps sink values and JSON Lines field values onto typed SQLite columns.
/// Handles the pre-PR #4 string shape and the structured numeric/location shape.
/// </summary>
internal static class TelemetryValueClassifier
{
    public static TelemetrySignalValue Classify(string field, object? value)
    {
        if (value is JsonElement element)
        {
            return ClassifyJson(field, element);
        }

        if (TryClassifyLocationObject(value, out double latitude, out double longitude))
        {
            return Location(latitude, longitude);
        }

        switch (value)
        {
            case null:
                return default;
            case bool flag:
                return new TelemetrySignalValue { Bool = flag, Text = flag ? "true" : "false" };
            case byte or sbyte or short or ushort or int or uint or long:
                long integer = Convert.ToInt64(value, CultureInfo.InvariantCulture);
                return new TelemetrySignalValue { Integer = integer, Real = integer };
            case ulong unsigned:
                return unsigned <= long.MaxValue
                    ? new TelemetrySignalValue { Integer = (long)unsigned, Real = unsigned }
                    : new TelemetrySignalValue { Real = unsigned, Text = unsigned.ToString(CultureInfo.InvariantCulture) };
            case float or double or decimal:
                double real = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                return new TelemetrySignalValue { Real = real };
            case DateTimeOffset timestamp:
                return new TelemetrySignalValue { Text = FormatTimestamp(timestamp) };
            case string text:
                return ClassifyText(field, text);
            default:
                return ClassifyComplex(value);
        }
    }

    public static TelemetrySignalValue ClassifyJson(string field, JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                return default;
            case JsonValueKind.True:
                return new TelemetrySignalValue { Bool = true, Text = "true" };
            case JsonValueKind.False:
                return new TelemetrySignalValue { Bool = false, Text = "false" };
            case JsonValueKind.Number:
                if (element.TryGetInt64(out long integer) &&
                    element.GetRawText().IndexOfAny(['.', 'e', 'E']) < 0)
                {
                    return new TelemetrySignalValue { Integer = integer, Real = integer };
                }

                return new TelemetrySignalValue { Real = element.GetDouble() };
            case JsonValueKind.String:
                return ClassifyText(field, element.GetString() ?? string.Empty);
            case JsonValueKind.Object:
                if (TryReadLocation(element, out double latitude, out double longitude))
                {
                    return Location(latitude, longitude);
                }

                return new TelemetrySignalValue { Json = element.GetRawText() };
            case JsonValueKind.Array:
                return new TelemetrySignalValue { Json = element.GetRawText() };
            default:
                return new TelemetrySignalValue { Text = element.GetRawText() };
        }
    }

    public static string FormatTimestamp(DateTimeOffset timestamp) =>
        timestamp.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);

    public static string? FormatTimestamp(DateTimeOffset? timestamp) =>
        timestamp is null ? null : FormatTimestamp(timestamp.Value);

    private static TelemetrySignalValue ClassifyText(string field, string text)
    {
        if (TryParseLocationText(field, text, out double latitude, out double longitude))
        {
            return new TelemetrySignalValue
            {
                Latitude = latitude,
                Longitude = longitude,
                Text = text,
                Json = WriteLocationJson(latitude, longitude),
            };
        }

        if (bool.TryParse(text, out bool flag))
        {
            return new TelemetrySignalValue { Bool = flag, Text = text };
        }

        if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long integer) &&
            text.IndexOfAny(['.', 'e', 'E']) < 0)
        {
            return new TelemetrySignalValue { Integer = integer, Real = integer, Text = text };
        }

        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double real))
        {
            return new TelemetrySignalValue { Real = real, Text = text };
        }

        return new TelemetrySignalValue { Text = text };
    }

    private static TelemetrySignalValue ClassifyComplex(object value)
    {
        if (value is IReadOnlyDictionary<string, double> doubles &&
            doubles.TryGetValue("latitude", out double latitude) &&
            doubles.TryGetValue("longitude", out double longitude))
        {
            return Location(latitude, longitude);
        }

        return new TelemetrySignalValue { Json = WriteJson(value) };
    }

    private static bool TryClassifyLocationObject(object? value, out double latitude, out double longitude)
    {
        latitude = 0;
        longitude = 0;
        switch (value)
        {
            case IReadOnlyDictionary<string, double> doubles:
                return doubles.TryGetValue("latitude", out latitude) && doubles.TryGetValue("longitude", out longitude);
            case IReadOnlyDictionary<string, object?> map:
                return TryReadMapLocation(map, out latitude, out longitude);
            case IDictionary dictionary:
                return TryReadDictionaryLocation(dictionary, out latitude, out longitude);
            default:
                return false;
        }
    }

    private static bool TryReadMapLocation(IReadOnlyDictionary<string, object?> map, out double latitude, out double longitude)
    {
        latitude = 0;
        longitude = 0;
        return map.TryGetValue("latitude", out object? latValue) &&
               map.TryGetValue("longitude", out object? lonValue) &&
               TryConvertDouble(latValue, out latitude) &&
               TryConvertDouble(lonValue, out longitude);
    }

    private static bool TryReadDictionaryLocation(IDictionary dictionary, out double latitude, out double longitude)
    {
        latitude = 0;
        longitude = 0;
        object? latValue = dictionary.Contains("latitude") ? dictionary["latitude"] : null;
        object? lonValue = dictionary.Contains("longitude") ? dictionary["longitude"] : null;
        return TryConvertDouble(latValue, out latitude) && TryConvertDouble(lonValue, out longitude);
    }

    private static bool TryReadLocation(JsonElement element, out double latitude, out double longitude)
    {
        latitude = 0;
        longitude = 0;
        return element.TryGetProperty("latitude", out JsonElement latElement) &&
               element.TryGetProperty("longitude", out JsonElement lonElement) &&
               latElement.TryGetDouble(out latitude) &&
               lonElement.TryGetDouble(out longitude);
    }

    private static bool TryParseLocationText(string field, string text, out double latitude, out double longitude)
    {
        latitude = 0;
        longitude = 0;
        if (!string.Equals(field, "Location", StringComparison.Ordinal))
        {
            return false;
        }

        int comma = text.IndexOf(',', StringComparison.Ordinal);
        if (comma <= 0 || comma == text.Length - 1)
        {
            return false;
        }

        return double.TryParse(text.AsSpan(0, comma), NumberStyles.Float, CultureInfo.InvariantCulture, out latitude) &&
               double.TryParse(text.AsSpan(comma + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out longitude);
    }

    private static bool TryConvertDouble(object? value, out double number)
    {
        switch (value)
        {
            case double d:
                number = d;
                return true;
            case float f:
                number = f;
                return true;
            case int i:
                number = i;
                return true;
            case long l:
                number = l;
                return true;
            case string text:
                return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number);
            case JsonElement element when element.ValueKind == JsonValueKind.Number:
                number = element.GetDouble();
                return true;
            default:
                number = 0;
                return false;
        }
    }

    private static TelemetrySignalValue Location(double latitude, double longitude) => new()
    {
        Latitude = latitude,
        Longitude = longitude,
        Json = WriteLocationJson(latitude, longitude),
    };

    private static string WriteLocationJson(double latitude, double longitude) =>
        "{\"latitude\":" +
        latitude.ToString("G17", CultureInfo.InvariantCulture) +
        ",\"longitude\":" +
        longitude.ToString("G17", CultureInfo.InvariantCulture) +
        "}";

    internal static string WriteJson(object? value)
    {
        using MemoryStream stream = new();
        using (Utf8JsonWriter writer = new(stream))
        {
            WriteJsonValue(writer, value);
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static void WriteJsonValue(Utf8JsonWriter writer, object? value)
    {
        if (TryWriteScalar(writer, value) || TryWriteDictionary(writer, value))
        {
            return;
        }

        if (value is IEnumerable enumerable and not string)
        {
            writer.WriteStartArray();
            foreach (object? item in enumerable)
            {
                WriteJsonValue(writer, item);
            }

            writer.WriteEndArray();
            return;
        }

        writer.WriteStringValue(Convert.ToString(value, CultureInfo.InvariantCulture));
    }

    private static bool TryWriteScalar(Utf8JsonWriter writer, object? value)
    {
        switch (value)
        {
            case null:
                writer.WriteNullValue();
                return true;
            case string text:
                writer.WriteStringValue(text);
                return true;
            case bool flag:
                writer.WriteBooleanValue(flag);
                return true;
            case int number:
                writer.WriteNumberValue(number);
                return true;
            case long number:
                writer.WriteNumberValue(number);
                return true;
            case float number:
                writer.WriteNumberValue(number);
                return true;
            case double number:
                writer.WriteNumberValue(number);
                return true;
            case DateTimeOffset timestamp:
                writer.WriteStringValue(FormatTimestamp(timestamp));
                return true;
            case JsonElement element:
                element.WriteTo(writer);
                return true;
            default:
                return false;
        }
    }

    private static bool TryWriteDictionary(Utf8JsonWriter writer, object? value)
    {
        switch (value)
        {
            case IReadOnlyDictionary<string, double> doubles:
                WriteTypedDictionary(writer, doubles, static (w, key, item) => w.WriteNumber(key, item));
                return true;
            case IReadOnlyDictionary<string, bool> flags:
                WriteTypedDictionary(writer, flags, static (w, key, item) => w.WriteBoolean(key, item));
                return true;
            case IReadOnlyDictionary<string, int> ints:
                WriteTypedDictionary(writer, ints, static (w, key, item) => w.WriteNumber(key, item));
                return true;
            case IReadOnlyDictionary<string, string> strings:
                WriteTypedDictionary(writer, strings, static (w, key, item) => w.WriteString(key, item));
                return true;
            case IReadOnlyDictionary<string, object?> map:
                writer.WriteStartObject();
                foreach ((string key, object? item) in map)
                {
                    writer.WritePropertyName(key);
                    WriteJsonValue(writer, item);
                }

                writer.WriteEndObject();
                return true;
            default:
                return false;
        }
    }

    private static void WriteTypedDictionary<T>(Utf8JsonWriter writer, IReadOnlyDictionary<string, T> values, Action<Utf8JsonWriter, string, T> writeItem)
    {
        writer.WriteStartObject();
        foreach ((string key, T item) in values)
        {
            writeItem(writer, key, item);
        }

        writer.WriteEndObject();
    }
}
