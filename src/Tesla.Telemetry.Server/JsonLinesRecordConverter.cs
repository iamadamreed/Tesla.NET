using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.Telemetry.Server;

/// <summary>
/// Writes JSON Lines records with structured field values instead of flattened strings.
/// </summary>
internal sealed class JsonLinesRecordConverter : JsonConverter<JsonLinesRecord>
{
    /// <inheritdoc />
    public override JsonLinesRecord Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        throw new NotSupportedException("JSON Lines records are write-only.");
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, JsonLinesRecord value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteString("vin", value.Vin);
        if (value.CreatedAt is not null)
        {
            writer.WriteString("created_at", value.CreatedAt);
        }

        writer.WriteString("kind", value.Kind);
        writer.WritePropertyName("fields");
        writer.WriteStartObject();
        foreach ((string key, object? field) in value.Fields)
        {
            writer.WritePropertyName(key);
            WriteValue(writer, field);
        }

        writer.WriteEndObject();
        if (value.Anomalies is not null)
        {
            writer.WritePropertyName("anomalies");
            writer.WriteStartArray();
            foreach (string anomaly in value.Anomalies)
            {
                writer.WriteStringValue(anomaly);
            }

            writer.WriteEndArray();
        }

        writer.WriteEndObject();
    }

    private static void WriteValue(Utf8JsonWriter writer, object? value)
    {
        if (TryWriteScalar(writer, value) || TryWriteDictionary(writer, value))
        {
            return;
        }

        if (value is System.Collections.IEnumerable enumerable and not string)
        {
            writer.WriteStartArray();
            foreach (object? item in enumerable)
            {
                WriteValue(writer, item);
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
                writer.WriteStringValue(timestamp.UtcDateTime.ToString("O", CultureInfo.InvariantCulture));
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
                WriteDictionary(writer, doubles, static (w, item) => w.WriteNumberValue(item));
                return true;
            case IReadOnlyDictionary<string, bool> flags:
                WriteDictionary(writer, flags, static (w, item) => w.WriteBooleanValue(item));
                return true;
            case IReadOnlyDictionary<string, int> ints:
                WriteDictionary(writer, ints, static (w, item) => w.WriteNumberValue(item));
                return true;
            case IReadOnlyDictionary<string, string> strings:
                WriteDictionary(writer, strings, static (w, item) => w.WriteStringValue(item));
                return true;
            case IReadOnlyDictionary<string, object?> map:
                writer.WriteStartObject();
                foreach ((string key, object? item) in map)
                {
                    writer.WritePropertyName(key);
                    WriteValue(writer, item);
                }

                writer.WriteEndObject();
                return true;
            default:
                return false;
        }
    }

    private static void WriteDictionary<T>(Utf8JsonWriter writer, IReadOnlyDictionary<string, T> values, Action<Utf8JsonWriter, T> writeItem)
    {
        writer.WriteStartObject();
        foreach ((string key, T item) in values)
        {
            writer.WritePropertyName(key);
            writeItem(writer, item);
        }

        writer.WriteEndObject();
    }
}
