using System.Text.Json.Serialization;

namespace Tesla.Abstractions.Identifiers;

/// <summary>
/// Strongly-typed Tesla vehicle identification number.
/// </summary>
/// <param name="Value">The raw 17-character VIN.</param>
[JsonConverter(typeof(VinJsonConverter))]
public readonly record struct Vin(string Value)
{
    /// <summary>
    /// Gets the validated 17-character VIN.
    /// </summary>
    public string Value { get; } = IdentifierGuard.ValidateVin(Value, nameof(Value));

    /// <summary>
    /// Attempts to parse a VIN without throwing.
    /// </summary>
    /// <param name="value">The candidate VIN text.</param>
    /// <param name="vin">The parsed VIN when successful.</param>
    /// <returns><see langword="true"/> when <paramref name="value"/> is a valid VIN.</returns>
    public static bool TryParse(string? value, out Vin vin)
    {
        if (IdentifierGuard.IsValidVin(value))
        {
            vin = new Vin(value!);
            return true;
        }

        vin = default;
        return false;
    }

    /// <inheritdoc />
    public override string ToString() => Value ?? string.Empty;
}
