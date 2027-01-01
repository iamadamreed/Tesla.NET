using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.Telemetry;

/// <summary>
/// Serializes per-field telemetry options with Tesla's JSON names and omits empty <c>include_fields</c>.
/// </summary>
internal sealed class FleetTelemetryFieldOptionsConverter : JsonConverter<FleetTelemetryFieldOptions>
{
    /// <inheritdoc />
    public override FleetTelemetryFieldOptions Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException("Fleet Telemetry field options must be a JSON object.");
        }

        FleetTelemetryFieldOptions result = new();
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
            {
                return result;
            }

            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                throw new JsonException("Expected a field-options property name.");
            }

            string property = reader.GetString() ?? string.Empty;
            reader.Read();
            switch (property)
            {
                case "interval_seconds":
                    result.IntervalSeconds = reader.GetInt32();
                    break;
                case "minimum_delta":
                    result.MinimumDelta = reader.TokenType == JsonTokenType.Null ? null : reader.GetDouble();
                    break;
                case "resend_interval_seconds":
                    result.ResendIntervalSeconds = reader.TokenType == JsonTokenType.Null ? null : reader.GetInt32();
                    break;
                case "include_fields":
                    result.IncludeFields = ReadStringArray(ref reader);
                    break;
                default:
                    reader.Skip();
                    break;
            }
        }

        throw new JsonException("Unterminated Fleet Telemetry field options object.");
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, FleetTelemetryFieldOptions value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteNumber("interval_seconds", value.IntervalSeconds);
        if (value.MinimumDelta is double minimumDelta)
        {
            writer.WriteNumber("minimum_delta", minimumDelta);
        }

        if (value.ResendIntervalSeconds is int resend)
        {
            writer.WriteNumber("resend_interval_seconds", resend);
        }

        if (value.IncludeFields.Count > 0)
        {
            writer.WritePropertyName("include_fields");
            writer.WriteStartArray();
            foreach (string field in value.IncludeFields)
            {
                writer.WriteStringValue(field);
            }

            writer.WriteEndArray();
        }

        writer.WriteEndObject();
    }

    private static List<string> ReadStringArray(ref Utf8JsonReader reader)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return [];
        }

        if (reader.TokenType != JsonTokenType.StartArray)
        {
            throw new JsonException("include_fields must be an array of field names.");
        }

        List<string> fields = [];
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            fields.Add(reader.GetString() ?? string.Empty);
        }

        return fields;
    }
}
