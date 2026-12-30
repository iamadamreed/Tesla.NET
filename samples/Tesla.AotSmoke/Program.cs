using Tesla.Abstractions.Auth;
using Tesla.Abstractions.Identifiers;
using Tesla.Abstractions.Regions;
using Tesla.Auth;

PkceChallenge pkce = Pkce.Create();
if (string.IsNullOrWhiteSpace(pkce.CodeChallenge) || pkce.CodeChallenge.Contains('+', StringComparison.Ordinal))
{
    throw new InvalidOperationException("PKCE challenge was not base64url encoded.");
}

Vin vin = new("5YJ3E1EA0KF000001");
if (vin.Value.Length != IdentifierGuard.VinLength)
{
    throw new InvalidOperationException("VIN validation failed.");
}

if (!string.Equals(TeslaEndpoints.GetFleetApiBaseUrl(TeslaRegion.Europe), TeslaEndpoints.EuropeBaseUrl, StringComparison.Ordinal))
{
    throw new InvalidOperationException("Europe base URL mismatch.");
}

if (!TeslaScopes.ReadOnly.Contains(TeslaScopes.VehicleDeviceData, StringComparer.Ordinal))
{
    throw new InvalidOperationException("Read-only scope preset is missing vehicle_device_data.");
}

Console.WriteLine("Tesla.AotSmoke ok");
