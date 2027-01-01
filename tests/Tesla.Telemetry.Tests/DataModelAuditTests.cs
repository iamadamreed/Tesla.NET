using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Telemetry.VehicleAlerts;
using Telemetry.VehicleConnectivity;
using Telemetry.VehicleData;
using Telemetry.VehicleError;
using Telemetry.VehicleMetrics;
using Tesla.Telemetry;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;
using Field = Telemetry.VehicleData.Field;
using Value = Telemetry.VehicleData.Value;

namespace Tesla.Telemetry.Tests;

public sealed class DataModelAuditTests
{
    [Test]
    public async Task Vendored_Protos_Match_Pinned_Upstream_Hashes()
    {
        string protoDir = FindRepoPath("src", "Tesla.Telemetry", "Protos");
        using JsonDocument pin = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(protoDir, "upstream-pin.json")).ConfigureAwait(false));
        await Assert.That(pin.RootElement.GetProperty("commit").GetString()).IsEqualTo(FleetTelemetryFieldCatalog.UpstreamCommit);

        foreach (JsonProperty file in pin.RootElement.GetProperty("files").EnumerateObject())
        {
            byte[] bytes = await File.ReadAllBytesAsync(Path.Combine(protoDir, file.Name)).ConfigureAwait(false);
            string hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            await Assert.That(hash).IsEqualTo(file.Value.GetString());
        }
    }

    [Test]
    public async Task Every_Field_Enum_Has_A_Typed_Catalog_Mapping()
    {
        string proto = await File.ReadAllTextAsync(FindRepoPath("src", "Tesla.Telemetry", "Protos", "vehicle_data.proto")).ConfigureAwait(false);
        Dictionary<string, int> protoFields = ParseEnum(proto, "Field");
        Field[] generated = Enum.GetValues<Field>();

        await Assert.That(generated.Length).IsEqualTo(protoFields.Count);
        await Assert.That(FleetTelemetryFieldCatalog.All.Count).IsEqualTo(protoFields.Count);

        foreach ((string name, int tag) in protoFields)
        {
            Field field = (Field)tag;
            await Assert.That(Enum.IsDefined(field)).IsTrue();
            await Assert.That(FleetTelemetryFieldNames.GetOfficialName(field)).IsEqualTo(name);
            FleetTelemetryFieldInfo info = FleetTelemetryFieldCatalog.Get(field);
            await Assert.That(info.Tag).IsEqualTo(tag);
            await Assert.That(info.ProtoName).IsEqualTo(name);
            await Assert.That(string.IsNullOrWhiteSpace(info.DocumentedType)).IsFalse();
            await Assert.That(string.IsNullOrWhiteSpace(info.ExpectedTypedOneof)).IsFalse();
        }
    }

    [Test]
    public async Task Every_Value_Oneof_And_Enum_Member_Matches_Generated_Types()
    {
        string proto = await File.ReadAllTextAsync(FindRepoPath("src", "Tesla.Telemetry", "Protos", "vehicle_data.proto")).ConfigureAwait(false);
        Dictionary<string, int> oneof = ParseValueOneof(proto);
        HashSet<string> generatedCases = Enum.GetNames<Value.ValueOneofCase>()
            .Where(static name => !string.Equals(name, nameof(Value.ValueOneofCase.None), StringComparison.Ordinal))
            .ToHashSet(StringComparer.Ordinal);

        await Assert.That(generatedCases.Count).IsEqualTo(oneof.Count);
        foreach ((string protoName, int tag) in oneof)
        {
            string caseName = ToPascal(protoName);
            await Assert.That(generatedCases.Contains(caseName)).IsTrue();
            await Assert.That((int)Enum.Parse<Value.ValueOneofCase>(caseName)).IsEqualTo(tag);

            Value sample = CreateSample(tag);
            FleetTelemetryDecodedValue decoded = FleetTelemetryValueConverter.Decode(Field.Soc, sample);
            await Assert.That(decoded.ValueCase.ToString()).IsEqualTo(caseName);
        }

        HashSet<string> protoEnums = ParseTypeNames(proto, "enum ").ToHashSet(StringComparer.Ordinal);
        foreach (Type enumType in typeof(Field).Assembly.GetTypes().Where(static type => type.IsEnum && string.Equals(type.Namespace, "Telemetry.VehicleData", StringComparison.Ordinal)))
        {
            if (!protoEnums.Contains(enumType.Name))
            {
                continue;
            }

            Dictionary<string, int> protoMembers = ParseEnum(proto, enumType.Name);
            Array generatedMembers = Enum.GetValues(enumType);
            await Assert.That(generatedMembers.Length).IsEqualTo(protoMembers.Count);
            foreach ((string _, int tag) in protoMembers)
            {
                object parsed = Enum.ToObject(enumType, tag);
                await Assert.That(Enum.IsDefined(enumType, parsed)).IsTrue();
                await Assert.That(Convert.ToInt32(parsed, CultureInfo.InvariantCulture)).IsEqualTo(tag);
            }
        }
    }

    [Test]
    public async Task Other_Telemetry_Protos_Match_Generated_Messages()
    {
        await AssertProtoSurfaceAsync("vehicle_alert.proto", typeof(VehicleAlerts).Assembly, "Telemetry.VehicleAlerts").ConfigureAwait(false);
        await AssertProtoSurfaceAsync("vehicle_error.proto", typeof(VehicleErrors).Assembly, "Telemetry.VehicleError").ConfigureAwait(false);
        await AssertProtoSurfaceAsync("vehicle_connectivity.proto", typeof(VehicleConnectivity).Assembly, "Telemetry.VehicleConnectivity").ConfigureAwait(false);
        await AssertProtoSurfaceAsync("vehicle_metric.proto", typeof(VehicleMetrics).Assembly, "Telemetry.VehicleMetrics").ConfigureAwait(false);
    }

    [Test]
    public async Task Converter_Preserves_Unknown_Enums_And_String_Fallback()
    {
        Value typed = new() { ShiftStateValue = (ShiftState)99 };
        FleetTelemetryDecodedValue unknown = FleetTelemetryValueConverter.Decode(Field.Gear, typed);
        await Assert.That(unknown.UnknownEnum).IsTrue();
        await Assert.That(unknown.UnknownEnumNumber).IsEqualTo(99);

        Value untyped = new() { StringValue = "ShiftStateD" };
        FleetTelemetryDecodedValue text = FleetTelemetryValueConverter.Decode(Field.Gear, untyped);
        await Assert.That(text.StringValue).IsEqualTo("ShiftStateD");
        await Assert.That(text.ValueCase).IsEqualTo(Value.ValueOneofCase.StringValue);
    }

    [Test]
    public async Task Builder_Selects_Every_Streamable_Field_And_Emits_Tesla_Json_Names()
    {
        FleetTelemetryConfigBuilder builder = new FleetTelemetryConfigBuilder()
            .WithHostname("telemetry.example.com")
            .WithCertificateAuthority("-----BEGIN CERTIFICATE-----\nMIIB\n-----END CERTIFICATE-----")
            .WithDeliveryPolicy("latest")
            .WithPreferTyped(true)
            .WithAlertTypes("customer", "service", "service-fix");

        foreach (FleetTelemetryFieldInfo field in FleetTelemetryFieldCatalog.All.Where(static item => item.Streamable))
        {
            FleetTelemetryFieldOptions options = new() { IntervalSeconds = 10 };
            if (field.Tag == 259)
            {
                options.MinimumDelta = 1;
            }

            builder.AddField(field.Field, options);
        }

        JsonElement json = builder.BuildJson();
        await Assert.That(json.GetProperty("hostname").GetString()).IsEqualTo("telemetry.example.com");
        await Assert.That(json.GetProperty("delivery_policy").GetString()).IsEqualTo("latest");
        await Assert.That(json.GetProperty("prefer_typed").GetBoolean()).IsTrue();
        await Assert.That(json.GetProperty("alert_types").GetArrayLength()).IsEqualTo(3);
        await Assert.That(json.GetProperty("fields").EnumerateObject().Count()).IsEqualTo(FleetTelemetryFieldCatalog.All.Count(static item => item.Streamable));
        await Assert.That(json.GetProperty("fields").GetProperty("Soc").GetProperty("interval_seconds").GetInt32()).IsEqualTo(10);
        await Assert.That(json.GetProperty("fields").TryGetProperty("DCDCEnable", out _)).IsTrue();
        await Assert.That(json.GetProperty("fields").TryGetProperty("BMSState", out _)).IsTrue();
        await Assert.That(json.GetProperty("fields").TryGetProperty("ACChargingPower", out _)).IsTrue();
        await Assert.That(json.GetProperty("fields").GetProperty("Soc").TryGetProperty("include_fields", out _)).IsFalse();
        await Assert.That(FleetTelemetryConfigBuilder.RequiresLocationScope("GpsAccuracyMeters")).IsTrue();
        await Assert.That(FleetTelemetryConfigBuilder.RequiresLocationScope("Soc")).IsFalse();
    }

    private static async Task AssertProtoSurfaceAsync(string fileName, Assembly assembly, string ns)
    {
        string proto = await File.ReadAllTextAsync(FindRepoPath("src", "Tesla.Telemetry", "Protos", fileName)).ConfigureAwait(false);
        foreach (string enumName in ParseTypeNames(proto, "enum "))
        {
            Type? enumType = assembly.GetType(ns + "." + enumName);
            await Assert.That(enumType).IsNotNull();
            Dictionary<string, int> members = ParseEnum(proto, enumName);
            await Assert.That(Enum.GetValues(enumType!).Length).IsEqualTo(members.Count);
        }

        foreach (string messageName in ParseTypeNames(proto, "message "))
        {
            Type? messageType = assembly.GetType(ns + "." + messageName);
            await Assert.That(messageType).IsNotNull();
        }
    }

    private static Value CreateSample(int tag) => tag switch
    {
        1 => new Value { StringValue = "x" },
        2 => new Value { IntValue = 1 },
        3 => new Value { LongValue = 2 },
        4 => new Value { FloatValue = 1.5f },
        5 => new Value { DoubleValue = 2.5 },
        6 => new Value { BooleanValue = true },
        7 => new Value { LocationValue = new LocationValue { Latitude = 1, Longitude = 2 } },
        8 => new Value { ChargingValue = (ChargingState)4 },
        9 => new Value { ShiftStateValue = (ShiftState)5 },
        10 => new Value { Invalid = true },
        11 => new Value { LaneAssistLevelValue = (LaneAssistLevel)3 },
        12 => new Value { ScheduledChargingModeValue = (ScheduledChargingModeValue)2 },
        13 => new Value { SentryModeStateValue = (SentryModeState)3 },
        14 => new Value { SpeedAssistLevelValue = (SpeedAssistLevel)3 },
        15 => new Value { BmsStateValue = (BMSStateValue)2 },
        16 => new Value { BuckleStatusValue = (BuckleStatus)2 },
        17 => new Value { CarTypeValue = (CarTypeValue)3 },
        18 => new Value { ChargePortValue = (ChargePortValue)1 },
        19 => new Value { ChargePortLatchValue = (ChargePortLatchValue)3 },
        21 => new Value { DoorValue = new Doors { DriverFront = true } },
        22 => new Value { DriveInverterStateValue = (DriveInverterState)5 },
        23 => new Value { HvilStatusValue = (HvilStatus)2 },
        24 => new Value { WindowStateValue = (WindowState)1 },
        25 => new Value { SeatFoldPositionValue = (SeatFoldPosition)4 },
        26 => new Value { TractorAirStatusValue = (TractorAirStatus)3 },
        27 => new Value { FollowDistanceValue = (FollowDistance)3 },
        28 => new Value { ForwardCollisionSensitivityValue = (ForwardCollisionSensitivity)3 },
        29 => new Value { GuestModeMobileAccessValue = (GuestModeMobileAccess)3 },
        30 => new Value { TrailerAirStatusValue = (TrailerAirStatus)4 },
        31 => new Value { TimeValue = new Time { Hour = 1, Minute = 2, Second = 3 } },
        32 => new Value { DetailedChargeStateValue = (DetailedChargeStateValue)4 },
        33 => new Value { HvacAutoModeValue = (HvacAutoModeState)1 },
        34 => new Value { CabinOverheatProtectionModeValue = (CabinOverheatProtectionModeState)2 },
        35 => new Value { CabinOverheatProtectionTemperatureLimitValue = (ClimateOverheatProtectionTempLimit)2 },
        36 => new Value { DefrostModeValue = (DefrostModeState)2 },
        37 => new Value { ClimateKeeperModeValue = (ClimateKeeperModeState)3 },
        38 => new Value { HvacPowerValue = (HvacPowerState)2 },
        39 => new Value { TireLocationValue = new TireLocation { FrontLeft = true } },
        40 => new Value { FastChargerValue = (FastCharger)1 },
        41 => new Value { CableTypeValue = (CableType)2 },
        42 => new Value { TonneauTentModeValue = (TonneauTentModeState)4 },
        43 => new Value { TonneauPositionValue = (TonneauPositionState)2 },
        44 => new Value { PowershareTypeValue = (PowershareTypeStatus)3 },
        45 => new Value { PowershareStateValue = (PowershareState)4 },
        46 => new Value { PowershareStopReasonValue = (PowershareStopReasonStatus)1 },
        47 => new Value { DisplayStateValue = (DisplayState)4 },
        48 => new Value { DistanceUnitValue = (DistanceUnit)1 },
        49 => new Value { TemperatureUnitValue = (TemperatureUnit)2 },
        50 => new Value { PressureUnitValue = (PressureUnit)1 },
        51 => new Value { ChargeUnitPreferenceValue = (ChargeUnitPreference)2 },
        52 => new Value { TurnSignalStateValue = (TurnSignalState)2 },
        53 => new Value { MediaStatusValue = (MediaStatus)2 },
        54 => new Value { SunroofInstalledStateValue = (SunroofInstalledState)1 },
        55 => new Value { CabinPortKeepOnValue = (CabinPortKeepOnState)2 },
        57 => new Value { PowerTransferStatusValue = (PowerTransferStatusValue)7 },
        60 => new Value { AutomaticEmergencyBrakingStateValue = (AutomaticEmergencyBrakingStateValue)3 },
        _ => throw new InvalidOperationException("Unhandled Value oneof tag " + tag.ToString(CultureInfo.InvariantCulture)),
    };

    private static Dictionary<string, int> ParseEnum(string proto, string enumName)
    {
        string[] lines = proto.Split('\n');
        Dictionary<string, int> members = new(StringComparer.Ordinal);
        bool inside = false;
        foreach (string raw in lines)
        {
            string line = raw.Trim();
            if (!inside)
            {
                if (line.StartsWith("enum " + enumName + " ", StringComparison.Ordinal) ||
                    string.Equals(line, "enum " + enumName + " {", StringComparison.Ordinal))
                {
                    inside = true;
                }

                continue;
            }

            if (string.Equals(line, "}", StringComparison.Ordinal))
            {
                break;
            }

            int eq = line.IndexOf('=', StringComparison.Ordinal);
            int semi = line.IndexOf(';', StringComparison.Ordinal);
            if (eq > 0 && semi > eq)
            {
                string name = line[..eq].Trim();
                string number = line[(eq + 1)..semi].Trim();
                members[name] = int.Parse(number, CultureInfo.InvariantCulture);
            }
        }

        if (members.Count == 0)
        {
            throw new InvalidOperationException("Missing enum " + enumName);
        }

        return members;
    }

    private static Dictionary<string, int> ParseValueOneof(string proto)
    {
        string[] lines = proto.Split('\n');
        Dictionary<string, int> members = new(StringComparer.Ordinal);
        bool inside = false;
        foreach (string raw in lines)
        {
            string line = raw.Trim();
            if (!inside)
            {
                if (line.StartsWith("message Value ", StringComparison.Ordinal) ||
                    string.Equals(line, "message Value {", StringComparison.Ordinal))
                {
                    inside = true;
                }

                continue;
            }

            if (string.Equals(line, "}", StringComparison.Ordinal))
            {
                break;
            }

            int eq = line.IndexOf('=', StringComparison.Ordinal);
            int semi = line.IndexOf(';', StringComparison.Ordinal);
            if (eq > 0 && semi > eq && !line.StartsWith("oneof ", StringComparison.Ordinal))
            {
                string[] parts = line[..eq].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                string number = line[(eq + 1)..semi].Trim();
                members[parts[^1]] = int.Parse(number, CultureInfo.InvariantCulture);
            }
        }

        return members;
    }

    private static List<string> ParseTypeNames(string proto, string prefix)
    {
        List<string> names = [];
        foreach (string raw in proto.Split('\n'))
        {
            string line = raw.Trim();
            if (line.StartsWith(prefix, StringComparison.Ordinal))
            {
                string rest = line[prefix.Length..];
                int brace = rest.IndexOf('{', StringComparison.Ordinal);
                names.Add((brace >= 0 ? rest[..brace] : rest).Trim());
            }
        }

        return names;
    }

    private static string ToPascal(string protoName)
    {
        StringBuilder builder = new();
        foreach (string part in protoName.Split('_', StringSplitOptions.RemoveEmptyEntries))
        {
            builder.Append(char.ToUpperInvariant(part[0]));
            builder.Append(part[1..]);
        }

        return builder.ToString();
    }

    private static string FindRepoPath(params string[] parts)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine([directory.FullName, .. parts]);
            if (File.Exists(candidate) || Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate " + string.Join('/', parts));
    }
}
