using System.Text.Json.Serialization;
using Tesla.Abstractions.Auth;

namespace Tesla.Auth;

/// <summary>
/// AOT-safe JSON context for Tesla OAuth token responses and stored token sets.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(TokenEndpointResponse))]
[JsonSerializable(typeof(TokenSet))]
[JsonSerializable(typeof(OAuthErrorResponse))]
internal sealed partial class AuthJsonContext : JsonSerializerContext;
