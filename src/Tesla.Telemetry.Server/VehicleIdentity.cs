using System.Formats.Asn1;
using System.Security.Cryptography.X509Certificates;
using Tesla.Abstractions.Errors;

namespace Tesla.Telemetry.Server;

/// <summary>
/// Vehicle identity extracted from a Tesla-issued client certificate.
/// </summary>
/// <remarks>
/// VIN and client type follow teslamotors/fleet-telemetry <c>messages/identity.go</c>
/// <c>CreateIdentityFromCert</c>: the device id is the certificate subject common name with
/// <c>.</c> replaced by <c>-</c>.
/// </remarks>
public sealed class VehicleIdentity
{
    private static readonly Dictionary<string, string> KnownIssuers = new(StringComparer.Ordinal)
    {
        ["TeslaMotors"] = "vehicle_device",
        ["Tesla Issuing CA"] = "vehicle_device",
        ["Tesla Motors Products CA"] = "vehicle_device",
    };

    private static readonly HashSet<string> KnownOidIssuers = new(StringComparer.Ordinal)
    {
        "Tesla Motors Product Issuing CA",
        "Tesla Motors Product RSA Issuing CA",
        "Tesla Motors GF3 Product Issuing CA",
        "Tesla Motors GF3 Product RSA Issuing CA",
        "Tesla Energy Product Issuing CA",
        "Tesla Energy GF0 Product Issuing CA",
        "Tesla Motors GF0 Product Issuing CA",
        "Tesla Motors GF Austin Product Issuing CA",
        "Tesla Motors GF Berlin Product Issuing CA",
        "Tesla Product Access Issuing CA",
        "Tesla China Product Access Issuing CA",
        "Tesla GF0 Product Access Issuing CA",
        "Tesla GF3 Product Access Issuing CA",
        "Tesla GF Austin Product Access Issuing CA",
        "Tesla GF Berlin Product Access Issuing CA",
    };

    private static readonly Dictionary<string, string> OidMap = new(StringComparer.Ordinal)
    {
        ["1.3.6.1.4.1.49279.2.4.1"] = "vehicle_device",
        ["1.3.6.1.4.1.49279.2.4.11"] = "vehicle_board_device",
        ["1.3.6.1.4.1.49279.2.4.2"] = "energy_device",
        ["1.3.6.1.4.1.49279.2.4.12"] = "das_device",
        ["1.3.6.1.4.1.49279.2.4.14"] = "vehicle_service",
        ["1.3.6.1.4.1.49279.2.4.15"] = "das_service",
        ["1.3.6.1.4.1.49279.2.4.16"] = "energy_service",
        ["1.3.6.1.4.1.49279.2.4.28"] = "robotics_device",
        ["1.3.6.1.4.1.49279.2.5.1"] = "vehicle_device",
        ["1.3.6.1.4.1.49279.2.5.11"] = "vehicle_board_device",
        ["1.3.6.1.4.1.49279.2.5.2"] = "energy_device",
        ["1.3.6.1.4.1.49279.2.5.12"] = "das_device",
        ["1.3.6.1.4.1.49279.2.5.14"] = "vehicle_service",
        ["1.3.6.1.4.1.49279.2.5.15"] = "das_service",
        ["1.3.6.1.4.1.49279.2.5.16"] = "energy_service",
        ["1.3.6.1.4.1.49279.2.5.28"] = "robotics_device",
    };

    private static readonly Dictionary<string, string> OrganizationalUnitMap = new(StringComparer.Ordinal)
    {
        ["Solar Inverter"] = "solar_inverter_device",
        ["Gen3 Wall Connector"] = "wall_connector_device",
    };

    private const string ExcludedWifiOid = "1.3.6.1.4.1.49279.2.5.1.1";

    /// <summary>Gets the client type, for example <c>vehicle_device</c>.</summary>
    public required string ClientType { get; init; }

    /// <summary>Gets the device id / VIN.</summary>
    public required string DeviceId { get; init; }

    /// <summary>Gets the sender id <c>clientType.deviceId</c>.</summary>
    public string SenderId => ClientType + "." + DeviceId;

    /// <summary>Creates an identity from a validated certificate.</summary>
    public static VehicleIdentity FromCertificate(X509Certificate2 certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);
        string deviceId = certificate.GetNameInfo(X509NameType.SimpleName, forIssuer: false).Replace(".", "-", StringComparison.Ordinal);
        string issuer = certificate.GetNameInfo(X509NameType.SimpleName, forIssuer: true);

        if (KnownOidIssuers.Contains(issuer))
        {
            return FromOid(certificate, deviceId);
        }

        if (!KnownIssuers.TryGetValue(issuer, out string? clientType))
        {
            throw new TeslaException(TeslaErrorCode.Unauthorized, false, "unauthorized certificate");
        }

        string? organizationalUnit = ReadOrganizationalUnit(certificate);
        if (string.Equals(issuer, "Tesla Motors Products CA", StringComparison.Ordinal) &&
            string.Equals(organizationalUnit, "Tesla Motors SN", StringComparison.Ordinal))
        {
            clientType = "vehicle_board_device";
        }

        return new VehicleIdentity { ClientType = clientType, DeviceId = deviceId };
    }

    private static VehicleIdentity FromOid(X509Certificate2 certificate, string deviceId)
    {
        foreach (string oid in ReadExtendedKeyUsages(certificate))
        {
            if (string.Equals(oid, ExcludedWifiOid, StringComparison.Ordinal))
            {
                throw new TeslaException(TeslaErrorCode.Unauthorized, false, "excluded certificate");
            }

            if (!OidMap.TryGetValue(oid, out string? clientType))
            {
                continue;
            }

            string? organizationalUnit = ReadOrganizationalUnit(certificate);
            if (organizationalUnit is not null && OrganizationalUnitMap.TryGetValue(organizationalUnit, out string? overrideType))
            {
                return new VehicleIdentity { ClientType = overrideType, DeviceId = deviceId };
            }

            return new VehicleIdentity { ClientType = clientType, DeviceId = deviceId };
        }

        throw new TeslaException(TeslaErrorCode.Unauthorized, false, "unauthorized certificate");
    }

    private static string? ReadOrganizationalUnit(X509Certificate2 certificate)
    {
        string dn = certificate.Subject;
        const string marker = "OU=";
        int index = dn.IndexOf(marker, StringComparison.Ordinal);
        if (index < 0)
        {
            return null;
        }

        int start = index + marker.Length;
        int end = dn.IndexOf(',', start);
        return end < 0 ? dn[start..] : dn[start..end];
    }

    private static List<string> ReadExtendedKeyUsages(X509Certificate2 certificate)
    {
        List<string> oids = [];
        foreach (X509Extension extension in certificate.Extensions)
        {
            if (!string.Equals(extension.Oid?.Value, "2.5.29.37", StringComparison.Ordinal))
            {
                continue;
            }

            AsnReader reader = new(extension.RawData, AsnEncodingRules.DER);
            AsnReader sequence = reader.ReadSequence();
            while (sequence.HasData)
            {
                oids.Add(sequence.ReadObjectIdentifier());
            }
        }

        return oids;
    }
}
