using System.Text.Json.Serialization;
using Tesla.Abstractions.Auth;

namespace Tesla.Auth;

/// <summary>
/// JSON context for the file token store.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(Dictionary<string, TokenSet>))]
[JsonSerializable(typeof(TokenSet))]
internal sealed partial class FileTokenStoreJsonContext : JsonSerializerContext;
