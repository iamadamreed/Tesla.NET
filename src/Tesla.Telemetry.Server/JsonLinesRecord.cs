namespace Tesla.Telemetry.Server;

/// <summary>JSON Lines DTO.</summary>
public sealed class JsonLinesRecord
{
    /// <summary>Gets or sets the VIN.</summary>
    public string Vin { get; set; } = string.Empty;

    /// <summary>Gets or sets created_at.</summary>
    public string? CreatedAt { get; set; }

    /// <summary>Gets or sets the topic.</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>Gets or sets field values.</summary>
    public IDictionary<string, string> Fields { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Gets or sets anomalies.</summary>
    public IReadOnlyList<string>? Anomalies { get; set; }

    internal static JsonLinesRecord From(TelemetrySinkRecord record)
    {
        Dictionary<string, string> fields = new(StringComparer.Ordinal);
        foreach ((string key, object? value) in record.Fields)
        {
            fields[key] = FormatField(value);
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

    private static string FormatField(object? value) =>
        value switch
        {
            null => string.Empty,
            IReadOnlyDictionary<string, double> location when location.TryGetValue("latitude", out double latitude) &&
                                                             location.TryGetValue("longitude", out double longitude) =>
                latitude.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," +
                longitude.ToString(System.Globalization.CultureInfo.InvariantCulture),
            IReadOnlyDictionary<string, bool> flags =>
                string.Join(",", flags.Where(static pair => pair.Value).Select(static pair => pair.Key)),
            IReadOnlyDictionary<string, int> numbers =>
                string.Join(",", numbers.Select(static pair => pair.Key + "=" + pair.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))),
            IReadOnlyDictionary<string, string> strings =>
                string.Join(",", strings.Select(static pair => pair.Key + "=" + pair.Value)),
            IReadOnlyDictionary<string, object?> map =>
                string.Join(";", map.Select(static pair => pair.Key + "=" + FormatField(pair.Value))),
            IFormattable formattable => formattable.ToString(null, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
            System.Collections.IEnumerable enumerable when value is not string =>
                string.Join("|", enumerable.Cast<object?>().Select(FormatField)),
            _ => value.ToString() ?? string.Empty,
        };
}
