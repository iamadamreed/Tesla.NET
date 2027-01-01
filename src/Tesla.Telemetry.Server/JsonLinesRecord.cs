using System.Text.Json.Serialization;

namespace Tesla.Telemetry.Server;

/// <summary>JSON Lines DTO.</summary>
[JsonConverter(typeof(JsonLinesRecordConverter))]
public sealed class JsonLinesRecord
{
    /// <summary>Gets or sets the VIN.</summary>
    public string Vin { get; set; } = string.Empty;

    /// <summary>Gets or sets created_at.</summary>
    public string? CreatedAt { get; set; }

    /// <summary>Gets or sets the topic.</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets field values. Numbers stay numeric, and <c>Location</c> stays a structured latitude/longitude object.
    /// </summary>
    public IDictionary<string, object?> Fields { get; set; } = new Dictionary<string, object?>(StringComparer.Ordinal);

    /// <summary>Gets or sets anomalies.</summary>
    public IReadOnlyList<string>? Anomalies { get; set; }

    internal static JsonLinesRecord From(TelemetrySinkRecord record)
    {
        Dictionary<string, object?> fields = new(StringComparer.Ordinal);
        foreach ((string key, object? value) in record.Fields)
        {
            fields[key] = value;
        }

        return new JsonLinesRecord
        {
            Vin = record.Vin,
            CreatedAt = record.CreatedAt?.UtcDateTime.ToString("O"),
            Kind = record.Kind,
            Fields = fields,
            Anomalies = record.Anomalies.Count == 0 ? null : record.Anomalies,
        };
    }
}
