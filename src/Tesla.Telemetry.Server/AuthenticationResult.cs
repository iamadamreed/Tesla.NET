using Microsoft.AspNetCore.Http;

namespace Tesla.Telemetry.Server;

internal sealed class AuthenticationResult
{
    public bool Succeeded { get; private init; }

    public int StatusCode { get; private init; }

    public string? Error { get; private init; }

    public VehicleIdentity? Identity { get; private init; }

    public bool IdentifyByPayloadVin { get; private init; }

    public static AuthenticationResult Certificate(VehicleIdentity identity) => new()
    {
        Succeeded = true,
        Identity = identity,
        StatusCode = StatusCodes.Status200OK,
    };

    public static AuthenticationResult Payload() => new()
    {
        Succeeded = true,
        IdentifyByPayloadVin = true,
        StatusCode = StatusCodes.Status200OK,
    };

    public static AuthenticationResult Reject(int statusCode, string error) => new()
    {
        Succeeded = false,
        StatusCode = statusCode,
        Error = error,
    };
}
