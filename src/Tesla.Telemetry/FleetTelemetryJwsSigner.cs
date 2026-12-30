using System.Text;
using System.Text.Json;
using Tesla.Telemetry.Crypto;

namespace Tesla.Telemetry;

/// <summary>
/// Signs Fleet Telemetry configurations as Tesla.SS256 JWS tokens.
/// </summary>
/// <remarks>
/// Matches teslamotors/vehicle-command <c>sign.SignMessageForFleet(..., "TelemetryClient")</c>.
/// Untested against a real vehicle.
/// </remarks>
public static class FleetTelemetryJwsSigner
{
    /// <summary>JWT algorithm name used by Tesla.</summary>
    public const string Algorithm = "Tesla.SS256";

    /// <summary>Fleet audience application name used by the official proxy.</summary>
    public const string TelemetryAudienceApp = "TelemetryClient";

    /// <summary>
    /// Signs <paramref name="config"/> for the fleet audience.
    /// </summary>
    public static string SignForFleet(IVehiclePrivateKey privateKey, FleetTelemetryConfig config)
    {
        ArgumentNullException.ThrowIfNull(privateKey);
        ArgumentNullException.ThrowIfNull(config);
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(config, TelemetryJsonContext.Default.FleetTelemetryConfig);
        return SignClaims(privateKey, payload, "com.tesla.fleet." + TelemetryAudienceApp);
    }

    /// <summary>
    /// Signs a raw JSON configuration object.
    /// </summary>
    public static string SignForFleet(IVehiclePrivateKey privateKey, JsonElement config)
    {
        ArgumentNullException.ThrowIfNull(privateKey);
        return SignClaims(privateKey, Encoding.UTF8.GetBytes(config.GetRawText()), "com.tesla.fleet." + TelemetryAudienceApp);
    }

    private static string SignClaims(IVehiclePrivateKey privateKey, byte[] configJson, string audience)
    {
        using JsonDocument document = JsonDocument.Parse(configJson);
        using MemoryStream stream = new();
        using (Utf8JsonWriter writer = new(stream))
        {
            writer.WriteStartObject();
            foreach (JsonProperty property in document.RootElement.EnumerateObject())
            {
                if (property.NameEquals("iss") || property.NameEquals("aud"))
                {
                    continue;
                }

                property.WriteTo(writer);
            }

            writer.WriteString("iss", Convert.ToBase64String(privateKey.ExportPublicKey()));
            writer.WriteString("aud", audience);
            writer.WriteEndObject();
        }

        string header = Base64Url.Encode(Encoding.UTF8.GetBytes("""{"alg":"Tesla.SS256","typ":"JWT"}"""));
        string payload = Base64Url.Encode(stream.ToArray());
        string signingInput = header + "." + payload;
        byte[] signature = privateKey.SignSchnorr(Encoding.ASCII.GetBytes(signingInput));
        return signingInput + "." + Base64Url.Encode(signature);
    }
}
