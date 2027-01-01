using Telemetry.VehicleData;

namespace Tesla.Telemetry;

/// <summary>
/// Maps generated C# <see cref="Field"/> identifiers onto the official protobuf names Tesla expects in configuration JSON.
/// </summary>
public static class FleetTelemetryFieldNames
{
    private static readonly Dictionary<string, Field> ByOfficialName = BuildOfficialNames();
    private static readonly Dictionary<string, Field> ByClrName = BuildClrNames();

    /// <summary>
    /// Gets the official protobuf field name, for example <c>DCDCEnable</c> rather than the generated <c>Dcdcenable</c>.
    /// </summary>
    public static string GetOfficialName(Field field) => FleetTelemetryFieldCatalog.Get(field).ProtoName;

    /// <summary>
    /// Parses an official protobuf field name or the generated C# identifier.
    /// </summary>
    public static bool TryParse(string fieldName, out Field field)
    {
        if (ByOfficialName.TryGetValue(fieldName, out field))
        {
            return true;
        }

        return ByClrName.TryGetValue(fieldName, out field);
    }

    private static Dictionary<string, Field> BuildOfficialNames()
    {
        Dictionary<string, Field> names = new(StringComparer.Ordinal);
        foreach (FleetTelemetryFieldInfo info in FleetTelemetryFieldCatalog.All)
        {
            names[info.ProtoName] = info.Field;
        }

        return names;
    }

    private static Dictionary<string, Field> BuildClrNames()
    {
        Dictionary<string, Field> names = new(StringComparer.Ordinal);
        foreach (Field field in Enum.GetValues<Field>())
        {
            names[field.ToString()] = field;
        }

        return names;
    }
}
