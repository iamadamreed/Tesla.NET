namespace Tesla.Telemetry.Server;

/// <summary>
/// Resolves a vehicle VIN from a FlatBuffers envelope and protobuf payload.
/// </summary>
/// <remarks>
/// Tesla's reference receiver stamps <c>record.Vin</c> from the authenticated
/// <c>RequestIdentity.DeviceID</c> and overwrites the protobuf <c>vin</c> field
/// (<c>telemetry/serializer.go</c>, <c>telemetry/record.go</c>). Real vehicle frames
/// put the VIN in envelope <c>DeviceId</c> and often leave protobuf <c>vin</c> empty.
/// </remarks>
internal static class TelemetryVinResolver
{
    /// <summary>Normalizes a VIN the same way Tesla certificate identity does.</summary>
    public static string Normalize(string vin) => vin.Replace(".", "-", StringComparison.Ordinal).Trim();

    /// <summary>
    /// Reads the VIN from envelope <c>DeviceId</c>, then from <c>SenderId</c>
    /// (<c>vehicle_device.VIN</c> or a bare VIN).
    /// </summary>
    public static string? ReadEnvelopeVin(FleetTelemetryStreamMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (!string.IsNullOrWhiteSpace(message.DeviceId))
        {
            return Normalize(message.DeviceId);
        }

        return ReadSenderDeviceId(message.SenderId);
    }

    /// <summary>Parses <c>client_type.device_id</c> the same way Tesla <c>ParseSenderID</c> does.</summary>
    public static string? ReadSenderDeviceId(string? senderId)
    {
        if (string.IsNullOrWhiteSpace(senderId))
        {
            return null;
        }

        string trimmed = senderId.Trim();
        int dot = trimmed.IndexOf('.', StringComparison.Ordinal);
        if (dot < 0)
        {
            return Normalize(trimmed);
        }

        if (dot == trimmed.Length - 1)
        {
            return null;
        }

        string deviceId = trimmed[(dot + 1)..];
        return string.IsNullOrWhiteSpace(deviceId) ? null : Normalize(deviceId);
    }

    /// <summary>Returns whether two VIN strings refer to the same vehicle.</summary>
    public static bool SameVin(string left, string right) =>
        string.Equals(Normalize(left), Normalize(right), StringComparison.OrdinalIgnoreCase);

    /// <summary>Returns whether <paramref name="vin"/> is on the allow-list.</summary>
    public static bool IsAllowed(IList<string> allowedVins, string vin)
    {
        ArgumentNullException.ThrowIfNull(allowedVins);
        foreach (string candidate in allowedVins)
        {
            if (!string.IsNullOrWhiteSpace(candidate) && SameVin(candidate, vin))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Returns a non-empty normalized payload VIN, or <see langword="null"/>.</summary>
    public static string? NormalizePayloadVin(string? payloadVin) =>
        string.IsNullOrWhiteSpace(payloadVin) ? null : Normalize(payloadVin);
}
