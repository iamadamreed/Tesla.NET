using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.Abstractions.Identifiers;

/// <summary>
/// Serializes <see cref="Vin"/> as a bare JSON string.
/// </summary>
public sealed class VinJsonConverter : JsonConverter<Vin>
{
    /// <inheritdoc />
    public override Vin Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string? value = reader.GetString();
        return new Vin(value ?? string.Empty);
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, Vin value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteStringValue(value.Value);
    }
}
