using Telemetry.VehicleData;
using VehicleDataValue = Telemetry.VehicleData.Value;

namespace Tesla.Telemetry;

/// <summary>
/// Converts official Fleet Telemetry <see cref="Value"/> payloads, including string fallbacks used when <c>prefer_typed</c> is false.
/// </summary>
public static class FleetTelemetryValueConverter
{
    /// <summary>
    /// Decodes <paramref name="value"/> for <paramref name="field"/>.
    /// </summary>
    public static FleetTelemetryDecodedValue Decode(Field field, VehicleDataValue? value)
    {
        if (value is null)
        {
            return new FleetTelemetryDecodedValue(field, VehicleDataValue.ValueOneofCase.None, null, null, false, false, null);
        }

        return DecodePresentValue(field, value);
    }

    private static FleetTelemetryDecodedValue DecodePresentValue(Field field, VehicleDataValue value) =>
        value.ValueCase switch
        {
            VehicleDataValue.ValueOneofCase.StringValue => new(field, value.ValueCase, value.StringValue, value.StringValue, false, false, null),
            VehicleDataValue.ValueOneofCase.IntValue => new(field, value.ValueCase, value.IntValue, Format(value.IntValue), false, false, null),
            VehicleDataValue.ValueOneofCase.LongValue => new(field, value.ValueCase, value.LongValue, Format(value.LongValue), false, false, null),
            VehicleDataValue.ValueOneofCase.FloatValue => new(field, value.ValueCase, value.FloatValue, Format(value.FloatValue), false, false, null),
            VehicleDataValue.ValueOneofCase.DoubleValue => new(field, value.ValueCase, value.DoubleValue, Format(value.DoubleValue), false, false, null),
            VehicleDataValue.ValueOneofCase.BooleanValue => new(field, value.ValueCase, value.BooleanValue, value.BooleanValue ? "true" : "false", false, false, null),
            VehicleDataValue.ValueOneofCase.LocationValue => new(field, value.ValueCase, value.LocationValue, FormatLocation(value.LocationValue), false, false, null),
            VehicleDataValue.ValueOneofCase.Invalid => new(field, value.ValueCase, null, null, value.Invalid, false, null),
            VehicleDataValue.ValueOneofCase.DoorValue => new(field, value.ValueCase, value.DoorValue, FormatDoors(value.DoorValue), false, false, null),
            VehicleDataValue.ValueOneofCase.TimeValue => new(field, value.ValueCase, value.TimeValue, FormatTime(value.TimeValue), false, false, null),
            VehicleDataValue.ValueOneofCase.TireLocationValue => new(field, value.ValueCase, value.TireLocationValue, FormatTires(value.TireLocationValue), false, false, null),
            VehicleDataValue.ValueOneofCase.None => new(field, value.ValueCase, null, null, false, false, null),
            _ => DecodeEnumOrUnknown(field, value),
        };

    private static FleetTelemetryDecodedValue DecodeEnumOrUnknown(Field field, VehicleDataValue value) =>
        value.ValueCase switch
        {
            VehicleDataValue.ValueOneofCase.ChargingValue => EnumValue(field, value, value.ChargingValue),
            VehicleDataValue.ValueOneofCase.ShiftStateValue => EnumValue(field, value, value.ShiftStateValue),
            VehicleDataValue.ValueOneofCase.LaneAssistLevelValue => EnumValue(field, value, value.LaneAssistLevelValue),
            VehicleDataValue.ValueOneofCase.ScheduledChargingModeValue => EnumValue(field, value, value.ScheduledChargingModeValue),
            VehicleDataValue.ValueOneofCase.SentryModeStateValue => EnumValue(field, value, value.SentryModeStateValue),
            VehicleDataValue.ValueOneofCase.SpeedAssistLevelValue => EnumValue(field, value, value.SpeedAssistLevelValue),
            VehicleDataValue.ValueOneofCase.BmsStateValue => EnumValue(field, value, value.BmsStateValue),
            VehicleDataValue.ValueOneofCase.BuckleStatusValue => EnumValue(field, value, value.BuckleStatusValue),
            VehicleDataValue.ValueOneofCase.CarTypeValue => EnumValue(field, value, value.CarTypeValue),
            VehicleDataValue.ValueOneofCase.ChargePortValue => EnumValue(field, value, value.ChargePortValue),
            VehicleDataValue.ValueOneofCase.ChargePortLatchValue => EnumValue(field, value, value.ChargePortLatchValue),
            VehicleDataValue.ValueOneofCase.DriveInverterStateValue => EnumValue(field, value, value.DriveInverterStateValue),
            VehicleDataValue.ValueOneofCase.HvilStatusValue => EnumValue(field, value, value.HvilStatusValue),
            VehicleDataValue.ValueOneofCase.WindowStateValue => EnumValue(field, value, value.WindowStateValue),
            VehicleDataValue.ValueOneofCase.SeatFoldPositionValue => EnumValue(field, value, value.SeatFoldPositionValue),
            VehicleDataValue.ValueOneofCase.TractorAirStatusValue => EnumValue(field, value, value.TractorAirStatusValue),
            VehicleDataValue.ValueOneofCase.FollowDistanceValue => EnumValue(field, value, value.FollowDistanceValue),
            VehicleDataValue.ValueOneofCase.ForwardCollisionSensitivityValue => EnumValue(field, value, value.ForwardCollisionSensitivityValue),
            VehicleDataValue.ValueOneofCase.GuestModeMobileAccessValue => EnumValue(field, value, value.GuestModeMobileAccessValue),
            VehicleDataValue.ValueOneofCase.TrailerAirStatusValue => EnumValue(field, value, value.TrailerAirStatusValue),
            VehicleDataValue.ValueOneofCase.DetailedChargeStateValue => EnumValue(field, value, value.DetailedChargeStateValue),
            VehicleDataValue.ValueOneofCase.HvacAutoModeValue => EnumValue(field, value, value.HvacAutoModeValue),
            VehicleDataValue.ValueOneofCase.CabinOverheatProtectionModeValue => EnumValue(field, value, value.CabinOverheatProtectionModeValue),
            VehicleDataValue.ValueOneofCase.CabinOverheatProtectionTemperatureLimitValue => EnumValue(field, value, value.CabinOverheatProtectionTemperatureLimitValue),
            VehicleDataValue.ValueOneofCase.DefrostModeValue => EnumValue(field, value, value.DefrostModeValue),
            VehicleDataValue.ValueOneofCase.ClimateKeeperModeValue => EnumValue(field, value, value.ClimateKeeperModeValue),
            VehicleDataValue.ValueOneofCase.HvacPowerValue => EnumValue(field, value, value.HvacPowerValue),
            VehicleDataValue.ValueOneofCase.FastChargerValue => EnumValue(field, value, value.FastChargerValue),
            VehicleDataValue.ValueOneofCase.CableTypeValue => EnumValue(field, value, value.CableTypeValue),
            VehicleDataValue.ValueOneofCase.TonneauTentModeValue => EnumValue(field, value, value.TonneauTentModeValue),
            VehicleDataValue.ValueOneofCase.TonneauPositionValue => EnumValue(field, value, value.TonneauPositionValue),
            VehicleDataValue.ValueOneofCase.PowershareTypeValue => EnumValue(field, value, value.PowershareTypeValue),
            VehicleDataValue.ValueOneofCase.PowershareStateValue => EnumValue(field, value, value.PowershareStateValue),
            VehicleDataValue.ValueOneofCase.PowershareStopReasonValue => EnumValue(field, value, value.PowershareStopReasonValue),
            VehicleDataValue.ValueOneofCase.DisplayStateValue => EnumValue(field, value, value.DisplayStateValue),
            VehicleDataValue.ValueOneofCase.DistanceUnitValue => EnumValue(field, value, value.DistanceUnitValue),
            VehicleDataValue.ValueOneofCase.TemperatureUnitValue => EnumValue(field, value, value.TemperatureUnitValue),
            VehicleDataValue.ValueOneofCase.PressureUnitValue => EnumValue(field, value, value.PressureUnitValue),
            VehicleDataValue.ValueOneofCase.ChargeUnitPreferenceValue => EnumValue(field, value, value.ChargeUnitPreferenceValue),
            VehicleDataValue.ValueOneofCase.TurnSignalStateValue => EnumValue(field, value, value.TurnSignalStateValue),
            VehicleDataValue.ValueOneofCase.MediaStatusValue => EnumValue(field, value, value.MediaStatusValue),
            VehicleDataValue.ValueOneofCase.SunroofInstalledStateValue => EnumValue(field, value, value.SunroofInstalledStateValue),
            VehicleDataValue.ValueOneofCase.CabinPortKeepOnValue => EnumValue(field, value, value.CabinPortKeepOnValue),
            VehicleDataValue.ValueOneofCase.PowerTransferStatusValue => EnumValue(field, value, value.PowerTransferStatusValue),
            VehicleDataValue.ValueOneofCase.AutomaticEmergencyBrakingStateValue => EnumValue(field, value, value.AutomaticEmergencyBrakingStateValue),
            _ => new(field, value.ValueCase, value, value.ToString(), false, false, null),
        };

    private static string Format(int value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static string Format(long value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static string Format(float value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static string Format(double value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// Converts a decoded value into a JSON-friendly object for sinks.
    /// </summary>
    public static object? ToSinkValue(FleetTelemetryDecodedValue decoded)
    {
        ArgumentNullException.ThrowIfNull(decoded);
        if (decoded.Invalid)
        {
            return null;
        }

        return decoded.TypedValue switch
        {
            LocationValue location => new Dictionary<string, double>(StringComparer.Ordinal)
            {
                ["latitude"] = location.Latitude,
                ["longitude"] = location.Longitude,
            },
            Doors doors => new Dictionary<string, bool>(StringComparer.Ordinal)
            {
                ["driver_front"] = doors.DriverFront,
                ["driver_rear"] = doors.DriverRear,
                ["passenger_front"] = doors.PassengerFront,
                ["passenger_rear"] = doors.PassengerRear,
                ["trunk_front"] = doors.TrunkFront,
                ["trunk_rear"] = doors.TrunkRear,
            },
            Time time => new Dictionary<string, int>(StringComparer.Ordinal)
            {
                ["hour"] = time.Hour,
                ["minute"] = time.Minute,
                ["second"] = time.Second,
            },
            TireLocation tires => new Dictionary<string, bool>(StringComparer.Ordinal)
            {
                ["front_left"] = tires.FrontLeft,
                ["front_right"] = tires.FrontRight,
                ["rear_left"] = tires.RearLeft,
                ["rear_right"] = tires.RearRight,
                ["semi_middle_axle_left_2"] = tires.SemiMiddleAxleLeft2,
                ["semi_middle_axle_right_2"] = tires.SemiMiddleAxleRight2,
                ["semi_rear_axle_left"] = tires.SemiRearAxleLeft,
                ["semi_rear_axle_right"] = tires.SemiRearAxleRight,
                ["semi_rear_axle_left_2"] = tires.SemiRearAxleLeft2,
                ["semi_rear_axle_right_2"] = tires.SemiRearAxleRight2,
            },
            Enum enumValue => decoded.UnknownEnum ? decoded.UnknownEnumNumber : enumValue.ToString(),
            _ => decoded.TypedValue,
        };
    }

    private static FleetTelemetryDecodedValue EnumValue<TEnum>(Field field, VehicleDataValue value, TEnum enumValue)
        where TEnum : struct, Enum
    {
        int number = Convert.ToInt32(enumValue, System.Globalization.CultureInfo.InvariantCulture);
        bool unknown = !Enum.IsDefined(enumValue);
        return new FleetTelemetryDecodedValue(
            field,
            value.ValueCase,
            enumValue,
            unknown ? number.ToString(System.Globalization.CultureInfo.InvariantCulture) : enumValue.ToString(),
            false,
            unknown,
            unknown ? number : null);
    }

    private static string FormatLocation(LocationValue? location) =>
        location is null
            ? string.Empty
            : location.Latitude.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," +
              location.Longitude.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static string FormatDoors(Doors? doors) => doors is null ? string.Empty : doors.ToString();

    private static string FormatTime(Time? time) =>
        time is null
            ? string.Empty
            : time.Hour.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" +
              time.Minute.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" +
              time.Second.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static string FormatTires(TireLocation? tires) => tires is null ? string.Empty : tires.ToString();
}
