using Telemetry.VehicleData;

namespace Tesla.Telemetry;

/// <summary>
/// Catalog metadata for one official Fleet Telemetry <see cref="Field"/>.
/// </summary>
public sealed class FleetTelemetryFieldInfo
{
    /// <summary>
    /// Initializes catalog metadata for one field.
    /// </summary>
    public FleetTelemetryFieldInfo(
        Field field,
        int tag,
        string protoName,
        string documentedType,
        string expectedTypedOneof,
        string notes,
        bool streamable,
        bool requiresLocationScope,
        bool alwaysTyped)
    {
        Field = field;
        Tag = tag;
        ProtoName = protoName;
        DocumentedType = documentedType;
        ExpectedTypedOneof = expectedTypedOneof;
        Notes = notes;
        Streamable = streamable;
        RequiresLocationScope = requiresLocationScope;
        AlwaysTyped = alwaysTyped;
    }

    /// <summary>Gets the protobuf field.</summary>
    public Field Field { get; }

    /// <summary>Gets the protobuf numeric tag.</summary>
    public int Tag { get; }

    /// <summary>Gets the official protobuf field name used in telemetry configuration JSON.</summary>
    public string ProtoName { get; }

    /// <summary>Gets the Available Data documented type, or a catalog classification for undocumented fields.</summary>
    public string DocumentedType { get; }

    /// <summary>Gets the expected <c>Value</c> oneof name when the vehicle sends typed data.</summary>
    public string ExpectedTypedOneof { get; }

    /// <summary>Gets units or audit notes.</summary>
    public string Notes { get; }

    /// <summary>Gets whether the field can be selected in a telemetry configuration.</summary>
    public bool Streamable { get; }

    /// <summary>Gets whether Tesla requires the <c>vehicle_location</c> scope for this field.</summary>
    public bool RequiresLocationScope { get; }

    /// <summary>Gets whether firmware always returns this field typed, independent of <c>prefer_typed</c>.</summary>
    public bool AlwaysTyped { get; }
}
