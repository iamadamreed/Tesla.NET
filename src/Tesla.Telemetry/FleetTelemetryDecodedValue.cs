using Telemetry.VehicleData;
using VehicleDataValue = Telemetry.VehicleData.Value;

namespace Tesla.Telemetry;

/// <summary>
/// A decoded Fleet Telemetry <see cref="Value"/> that preserves the wire oneof, typed CLR value, and string fallback.
/// </summary>
public sealed class FleetTelemetryDecodedValue
{
    /// <summary>
    /// Initializes a decoded value.
    /// </summary>
    public FleetTelemetryDecodedValue(
        Field field,
        VehicleDataValue.ValueOneofCase valueCase,
        object? typedValue,
        string? stringValue,
        bool invalid,
        bool unknownEnum,
        int? unknownEnumNumber)
    {
        Field = field;
        ValueCase = valueCase;
        TypedValue = typedValue;
        StringValue = stringValue;
        Invalid = invalid;
        UnknownEnum = unknownEnum;
        UnknownEnumNumber = unknownEnumNumber;
    }

    /// <summary>Gets the datum field.</summary>
    public Field Field { get; }

    /// <summary>Gets the protobuf oneof case that was present on the wire.</summary>
    public VehicleDataValue.ValueOneofCase ValueCase { get; }

    /// <summary>Gets the typed CLR value. Enum values are boxed as their generated enum type, including unknown numbers.</summary>
    public object? TypedValue { get; }

    /// <summary>Gets the string form used when <c>prefer_typed</c> is false or the vehicle sent <c>string_value</c>.</summary>
    public string? StringValue { get; }

    /// <summary>Gets whether the vehicle reported <c>invalid: true</c>.</summary>
    public bool Invalid { get; }

    /// <summary>Gets whether an enum oneof carried a number that is not in the current protobuf.</summary>
    public bool UnknownEnum { get; }

    /// <summary>Gets the raw enum number when <see cref="UnknownEnum"/> is true.</summary>
    public int? UnknownEnumNumber { get; }
}
