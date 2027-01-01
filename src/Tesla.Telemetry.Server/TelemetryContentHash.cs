using System.Security.Cryptography;
using System.Text;

namespace Tesla.Telemetry.Server;

/// <summary>Stable content hashes used to make JSON Lines import idempotent.</summary>
internal static class TelemetryContentHash
{
    public static string ForRecord(TelemetrySinkRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        StringBuilder builder = new();
        builder.Append(record.Vin);
        builder.Append('\n');
        builder.Append(record.Kind);
        builder.Append('\n');
        builder.Append(TelemetryValueClassifier.FormatTimestamp(record.CreatedAt) ?? string.Empty);
        builder.Append('\n');
        foreach (string key in record.Fields.Keys.OrderBy(static k => k, StringComparer.Ordinal))
        {
            builder.Append(key);
            builder.Append('=');
            builder.Append(TelemetryValueClassifier.WriteJson(record.Fields[key]));
            builder.Append('\n');
        }

        return Hash(builder.ToString());
    }

    public static string ForRawFrame(DateTimeOffset receivedAt, ReadOnlySpan<byte> payload)
    {
        string prefix = TelemetryValueClassifier.FormatTimestamp(receivedAt) + "\n";
        byte[] prefixBytes = Encoding.UTF8.GetBytes(prefix);
        byte[] buffer = new byte[prefixBytes.Length + payload.Length];
        prefixBytes.CopyTo(buffer, 0);
        payload.CopyTo(buffer.AsSpan(prefixBytes.Length));
        return Convert.ToHexString(SHA256.HashData(buffer));
    }

    public static string ForRawFrame(string receivedAt, string frameBase64) =>
        Hash(receivedAt + "\n" + frameBase64);

    public static string Hash(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    public static string TopicForKind(string kind) => kind switch
    {
        "VehicleData" => "V",
        "Alerts" => "alerts",
        "Errors" => "errors",
        "Connectivity" => "connectivity",
        "Metrics" => "metrics",
        _ => kind,
    };
}
