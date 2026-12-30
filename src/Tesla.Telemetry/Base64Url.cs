namespace Tesla.Telemetry;

/// <summary>
/// Base64url helpers for JWS encoding.
/// </summary>
internal static class Base64Url
{
    internal static string Encode(ReadOnlySpan<byte> data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
