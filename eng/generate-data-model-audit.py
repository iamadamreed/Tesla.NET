#!/usr/bin/env python3
"""Generate the Fleet Telemetry field catalog and forensic audit tables from vendored protos."""

from __future__ import annotations

import hashlib
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PROTO_DIR = ROOT / "src" / "Tesla.Telemetry" / "Protos"
PIN_PATH = PROTO_DIR / "upstream-pin.json"
CATALOG_PATH = ROOT / "src" / "Tesla.Telemetry" / "FleetTelemetryFieldCatalog.cs"
AUDIT_TABLE_PATH = ROOT / "docs" / "data-model-audit-tables.md"

LOCATION_FIELDS = {
    "Location",
    "OriginLocation",
    "DestinationLocation",
    "DestinationName",
    "RouteLine",
    "GpsState",
    "GpsHeading",
    "GpsAccuracyMeters",
}

# Documented Available Data types keyed by proto Field name.
# Source: https://developer.tesla.com/docs/fleet-api/fleet-telemetry/available-data
DOCUMENTED: dict[str, tuple[str, str, str]] = {
    "DriveRail": ("boolean", "boolean_value", ""),
    "ChargeState": ("string", "string_value", "Docs type is string. ChargingState enum is deprecated and unused."),
    "BmsFullchargecomplete": ("boolean", "boolean_value", ""),
    "VehicleSpeed": ("real", "double_value", "mph"),
    "Odometer": ("real", "double_value", "miles"),
    "PackVoltage": ("real", "double_value", "V"),
    "PackCurrent": ("real", "double_value", "A"),
    "Soc": ("real", "double_value", "percent"),
    "DCDCEnable": ("boolean", "boolean_value", ""),
    "Gear": ("ShiftState enum", "shift_state_value", ""),
    "IsolationResistance": ("real", "double_value", "ohm"),
    "PedalPosition": ("real", "double_value", ""),
    "BrakePedal": ("boolean", "boolean_value", ""),
    "DiStateR": ("DriveInverterState enum", "drive_inverter_state_value", ""),
    "DiHeatsinkTR": ("real", "double_value", ""),
    "DiAxleSpeedR": ("real", "double_value", ""),
    "DiTorquemotor": ("real", "double_value", ""),
    "DiStatorTempR": ("real", "double_value", ""),
    "DiVBatR": ("real", "double_value", "V"),
    "DiMotorCurrentR": ("real", "double_value", "A"),
    "Location": ("Location", "location_value", "degrees"),
    "GpsState": ("boolean", "boolean_value", ""),
    "GpsHeading": ("real", "double_value", "degrees"),
    "NumBrickVoltageMax": ("integer", "int_value", "1-indexed"),
    "BrickVoltageMax": ("real", "double_value", "V"),
    "NumBrickVoltageMin": ("integer", "int_value", "1-indexed"),
    "BrickVoltageMin": ("real", "double_value", "V"),
    "NumModuleTempMax": ("integer", "int_value", ""),
    "ModuleTempMax": ("real", "double_value", ""),
    "NumModuleTempMin": ("integer", "int_value", ""),
    "ModuleTempMin": ("real", "double_value", ""),
    "RatedRange": ("real", "double_value", "miles"),
    "Hvil": ("HvilStatus enum", "hvil_status_value", ""),
    "DCChargingEnergyIn": ("real", "double_value", "kWh"),
    "DCChargingPower": ("real", "double_value", "kW"),
    "ACChargingEnergyIn": ("real", "double_value", "kWh"),
    "ACChargingPower": ("real", "double_value", ""),
    "ChargeLimitSoc": ("integer", "int_value", "percent"),
    "FastChargerPresent": ("boolean", "boolean_value", ""),
    "EstBatteryRange": ("real", "double_value", "miles"),
    "IdealBatteryRange": ("real", "double_value", "miles"),
    "BatteryLevel": ("real", "double_value", "percent"),
    "TimeToFullCharge": ("real", "double_value", "hours"),
    "ScheduledChargingStartTime": ("timestamp", "string_value", "Docs: treat reported value as Pacific Time."),
    "ScheduledChargingPending": ("boolean", "boolean_value", ""),
    "ScheduledDepartureTime": ("undocumented", "unknown", "Present in proto; omitted from Available Data."),
    "PreconditioningEnabled": ("boolean", "boolean_value", ""),
    "ScheduledChargingMode": ("ScheduledChargingModeValue enum", "scheduled_charging_mode_value", ""),
    "ChargeAmps": ("real", "double_value", "A"),
    "ChargeEnableRequest": ("boolean", "boolean_value", ""),
    "ChargerPhases": ("integer", "int_value", ""),
    "ChargePortColdWeatherMode": ("boolean", "boolean_value", ""),
    "ChargeCurrentRequest": ("integer", "int_value", "A"),
    "ChargeCurrentRequestMax": ("integer", "int_value", "A"),
    "BatteryHeaterOn": ("boolean", "boolean_value", ""),
    "NotEnoughPowerToHeat": ("boolean", "boolean_value", ""),
    "SuperchargerSessionTripPlanner": ("boolean", "boolean_value", ""),
    "DoorState": ("Doors", "door_value", ""),
    "Locked": ("boolean", "boolean_value", ""),
    "FdWindow": ("WindowState enum", "window_state_value", ""),
    "FpWindow": ("WindowState enum", "window_state_value", ""),
    "RdWindow": ("WindowState enum", "window_state_value", ""),
    "RpWindow": ("WindowState enum", "window_state_value", ""),
    "VehicleName": ("string", "string_value", ""),
    "SentryMode": ("SentryModeState enum", "sentry_mode_state_value", ""),
    "SpeedLimitMode": ("boolean", "boolean_value", ""),
    "CurrentLimitMph": ("real", "double_value", "mph"),
    "Version": ("string", "string_value", ""),
    "TpmsPressureFl": ("real", "double_value", "bar"),
    "TpmsPressureFr": ("real", "double_value", "bar"),
    "TpmsPressureRl": ("real", "double_value", "bar"),
    "TpmsPressureRr": ("real", "double_value", "bar"),
    "SemitruckTpmsPressureRe1L0": ("real", "double_value", "bar"),
    "SemitruckTpmsPressureRe1L1": ("real", "double_value", "bar"),
    "SemitruckTpmsPressureRe1R0": ("real", "double_value", "bar"),
    "SemitruckTpmsPressureRe1R1": ("real", "double_value", "bar"),
    "SemitruckTpmsPressureRe2L0": ("real", "double_value", "bar"),
    "SemitruckTpmsPressureRe2L1": ("real", "double_value", "bar"),
    "SemitruckTpmsPressureRe2R0": ("real", "double_value", "bar"),
    "SemitruckTpmsPressureRe2R1": ("real", "double_value", "bar"),
    "TpmsLastSeenPressureTimeFl": ("timestamp", "string_value", "Docs: treat reported value as Pacific Time."),
    "TpmsLastSeenPressureTimeFr": ("timestamp", "string_value", "Docs: treat reported value as Pacific Time."),
    "TpmsLastSeenPressureTimeRl": ("timestamp", "string_value", "Docs: treat reported value as Pacific Time."),
    "TpmsLastSeenPressureTimeRr": ("timestamp", "string_value", "Docs: treat reported value as Pacific Time."),
    "InsideTemp": ("real", "double_value", "celsius"),
    "OutsideTemp": ("real", "double_value", "celsius"),
    "SeatHeaterLeft": ("integer", "int_value", "0-3"),
    "SeatHeaterRight": ("integer", "int_value", "0-3"),
    "SeatHeaterRearLeft": ("integer", "int_value", "0-3"),
    "SeatHeaterRearRight": ("integer", "int_value", "0-3"),
    "SeatHeaterRearCenter": ("integer", "int_value", "0-3"),
    "AutoSeatClimateLeft": ("boolean", "boolean_value", ""),
    "AutoSeatClimateRight": ("boolean", "boolean_value", ""),
    "DriverSeatBelt": ("boolean", "boolean_value", "Docs: indication the driver has unbuckled."),
    "PassengerSeatBelt": ("BuckleStatus enum", "buckle_status_value", ""),
    "DriverSeatOccupied": ("boolean", "boolean_value", ""),
    "SemitruckPassengerSeatFoldPosition": ("SeatFoldPosition enum", "seat_fold_position_value", ""),
    "LateralAcceleration": ("real", "double_value", "m/s^2"),
    "LongitudinalAcceleration": ("real", "double_value", "m/s^2"),
    "Deprecated_2": ("deprecated", "unknown", "Reserved deprecated field."),
    "CruiseSetSpeed": ("real", "double_value", ""),
    "LifetimeEnergyUsed": ("real", "double_value", "kWh"),
    "LifetimeEnergyUsedDrive": ("real", "double_value", "kWh"),
    "SemitruckTractorParkBrakeStatus": ("TractorAirStatus enum", "tractor_air_status_value", "Docs say enum; proto maps tractor park brake to TractorAirStatus."),
    "SemitruckTrailerParkBrakeStatus": ("TrailerAirStatus enum", "trailer_air_status_value", "Docs say enum; proto maps trailer park brake to TrailerAirStatus."),
    "BrakePedalPos": ("real", "double_value", ""),
    "RouteLastUpdated": ("time", "time_value", "Docs: this field is broken and does not return data."),
    "RouteLine": ("string", "string_value", "base64 polyline precision 6"),
    "MilesToArrival": ("real", "double_value", "miles"),
    "MinutesToArrival": ("real", "double_value", "minutes"),
    "OriginLocation": ("Location", "location_value", "degrees"),
    "DestinationLocation": ("Location", "location_value", "degrees"),
    "CarType": ("CarTypeValue enum", "car_type_value", ""),
    "Trim": ("string", "string_value", ""),
    "ExteriorColor": ("string", "string_value", ""),
    "RoofColor": ("string", "string_value", ""),
    "ChargePort": ("ChargePortValue enum", "charge_port_value", ""),
    "ChargePortLatch": ("ChargePortLatchValue enum", "charge_port_latch_value", ""),
    "Experimental_1": ("experimental", "unknown", "Experimental field; typed mapping is not documented."),
    "Experimental_2": ("experimental", "unknown", "Experimental field; typed mapping is not documented."),
    "Experimental_3": ("experimental", "unknown", "Experimental field; typed mapping is not documented."),
    "Experimental_4": ("experimental", "unknown", "Experimental field; typed mapping is not documented."),
    "GuestModeEnabled": ("boolean", "boolean_value", ""),
    "PinToDriveEnabled": ("boolean", "boolean_value", ""),
    "PairedPhoneKeyAndKeyFobQty": ("integer", "int_value", ""),
    "CruiseFollowDistance": ("FollowDistance enum", "follow_distance_value", ""),
    "AutomaticBlindSpotCamera": ("boolean", "boolean_value", ""),
    "BlindSpotCollisionWarningChime": ("boolean", "boolean_value", ""),
    "SpeedLimitWarning": ("SpeedAssistLevel enum", "speed_assist_level_value", ""),
    "ForwardCollisionWarning": ("ForwardCollisionSensitivity enum", "forward_collision_sensitivity_value", ""),
    "LaneDepartureAvoidance": ("LaneAssistLevel enum", "lane_assist_level_value", ""),
    "EmergencyLaneDepartureAvoidance": ("boolean", "boolean_value", ""),
    "AutomaticEmergencyBrakingOff": ("boolean", "boolean_value", ""),
    "LifetimeEnergyGainedRegen": ("real", "double_value", "kWh"),
    "DiStateF": ("DriveInverterState enum", "drive_inverter_state_value", ""),
    "DiStateREL": ("DriveInverterState enum", "drive_inverter_state_value", ""),
    "DiStateRER": ("DriveInverterState enum", "drive_inverter_state_value", ""),
    "DiHeatsinkTF": ("real", "double_value", ""),
    "DiHeatsinkTREL": ("real", "double_value", ""),
    "DiHeatsinkTRER": ("real", "double_value", ""),
    "DiAxleSpeedF": ("real", "double_value", ""),
    "DiAxleSpeedREL": ("real", "double_value", ""),
    "DiAxleSpeedRER": ("real", "double_value", ""),
    "DiSlaveTorqueCmd": ("real", "double_value", ""),
    "DiTorqueActualR": ("real", "double_value", ""),
    "DiTorqueActualF": ("real", "double_value", ""),
    "DiTorqueActualREL": ("real", "double_value", ""),
    "DiTorqueActualRER": ("real", "double_value", ""),
    "DiStatorTempF": ("real", "double_value", ""),
    "DiStatorTempREL": ("real", "double_value", ""),
    "DiStatorTempRER": ("real", "double_value", ""),
    "DiVBatF": ("real", "double_value", "V"),
    "DiVBatREL": ("real", "double_value", "V"),
    "DiVBatRER": ("real", "double_value", "V"),
    "DiMotorCurrentF": ("real", "double_value", "A"),
    "DiMotorCurrentREL": ("real", "double_value", "A"),
    "DiMotorCurrentRER": ("real", "double_value", "A"),
    "EnergyRemaining": ("real", "double_value", "kWh"),
    "ServiceMode": ("boolean", "boolean_value", ""),
    "BMSState": ("BMSStateValue enum", "bms_state_value", ""),
    "GuestModeMobileAccessState": ("GuestModeMobileAccess enum", "guest_mode_mobile_access_value", ""),
    "Deprecated_1": ("deprecated", "unknown", "Reserved deprecated field."),
    "DestinationName": ("string", "string_value", ""),
    "DiInverterTR": ("real", "double_value", ""),
    "DiInverterTF": ("real", "double_value", ""),
    "DiInverterTREL": ("real", "double_value", ""),
    "DiInverterTRER": ("real", "double_value", ""),
    "Experimental_5": ("experimental", "unknown", "Experimental field; typed mapping is not documented."),
    "Experimental_6": ("experimental", "unknown", "Experimental field; typed mapping is not documented."),
    "Experimental_7": ("experimental", "unknown", "Experimental field; typed mapping is not documented."),
    "Experimental_8": ("experimental", "unknown", "Experimental field; typed mapping is not documented."),
    "Experimental_9": ("experimental", "unknown", "Experimental field; typed mapping is not documented."),
    "Experimental_10": ("experimental", "unknown", "Experimental field; typed mapping is not documented."),
    "Experimental_11": ("experimental", "unknown", "Experimental field; typed mapping is not documented."),
    "Experimental_12": ("experimental", "unknown", "Experimental field; typed mapping is not documented."),
    "Experimental_13": ("experimental", "unknown", "Experimental field; typed mapping is not documented."),
    "Experimental_14": ("experimental", "unknown", "Experimental field; typed mapping is not documented."),
    "Experimental_15": ("experimental", "unknown", "Experimental field; typed mapping is not documented."),
    "DetailedChargeState": ("DetailedChargeStateValue enum", "detailed_charge_state_value", ""),
    "CabinOverheatProtectionMode": ("CabinOverheatProtectionModeState enum", "cabin_overheat_protection_mode_value", ""),
    "CabinOverheatProtectionTemperatureLimit": ("ClimateOverheatProtectionTempLimit enum", "cabin_overheat_protection_temperature_limit_value", ""),
    "CenterDisplay": ("DisplayState enum", "display_state_value", ""),
    "ChargePortDoorOpen": ("boolean", "boolean_value", ""),
    "ChargerVoltage": ("real", "double_value", "V"),
    "ChargingCableType": ("CableType enum", "cable_type_value", ""),
    "ClimateKeeperMode": ("ClimateKeeperModeState enum", "climate_keeper_mode_value", ""),
    "DefrostForPreconditioning": ("boolean", "boolean_value", ""),
    "DefrostMode": ("DefrostModeState enum", "defrost_mode_value", ""),
    "EfficiencyPackage": ("string", "string_value", ""),
    "EstimatedHoursToChargeTermination": ("real", "double_value", "hours"),
    "EuropeVehicle": ("boolean", "boolean_value", ""),
    "ExpectedEnergyPercentAtTripArrival": ("integer", "int_value", "percent"),
    "FastChargerType": ("FastCharger enum", "fast_charger_value", ""),
    "HomelinkDeviceCount": ("integer", "int_value", ""),
    "HomelinkNearby": ("boolean", "boolean_value", ""),
    "HvacACEnabled": ("boolean", "boolean_value", ""),
    "HvacAutoMode": ("HvacAutoModeState enum", "hvac_auto_mode_value", ""),
    "HvacFanSpeed": ("integer", "int_value", ""),
    "HvacFanStatus": ("integer", "int_value", ""),
    "HvacLeftTemperatureRequest": ("real", "double_value", "celsius"),
    "HvacPower": ("HvacPowerState enum", "hvac_power_value", ""),
    "HvacRightTemperatureRequest": ("real", "double_value", "celsius"),
    "HvacSteeringWheelHeatAuto": ("boolean", "boolean_value", ""),
    "HvacSteeringWheelHeatLevel": ("integer", "int_value", ""),
    "OffroadLightbarPresent": ("boolean", "boolean_value", ""),
    "PowershareHoursLeft": ("integer", "int_value", "hours"),
    "PowershareInstantaneousPowerKW": ("real", "double_value", "kW"),
    "PowershareStatus": ("PowershareState enum", "powershare_state_value", ""),
    "PowershareStopReason": ("PowershareStopReasonStatus enum", "powershare_stop_reason_value", ""),
    "PowershareType": ("PowershareTypeStatus enum", "powershare_type_value", ""),
    "RearDisplayHvacEnabled": ("boolean", "boolean_value", ""),
    "RearSeatHeaters": ("string", "string_value", ""),
    "RemoteStartEnabled": ("boolean", "boolean_value", ""),
    "RightHandDrive": ("boolean", "boolean_value", ""),
    "RouteTrafficMinutesDelay": ("real", "double_value", "minutes"),
    "SoftwareUpdateDownloadPercentComplete": ("integer", "int_value", "percent"),
    "SoftwareUpdateExpectedDurationMinutes": ("integer", "int_value", "minutes"),
    "SoftwareUpdateInstallationPercentComplete": ("integer", "int_value", "percent"),
    "SoftwareUpdateScheduledStartTime": ("timestamp", "string_value", "Docs: treat reported value as Pacific Time."),
    "SoftwareUpdateVersion": ("string", "string_value", ""),
    "TonneauOpenPercent": ("real", "double_value", "percent"),
    "TonneauPosition": ("TonneauPositionState enum", "tonneau_position_value", ""),
    "TonneauTentMode": ("TonneauTentModeState enum", "tonneau_tent_mode_value", ""),
    "TpmsHardWarnings": ("TireLocation", "tire_location_value", ""),
    "TpmsSoftWarnings": ("TireLocation", "tire_location_value", ""),
    "ValetModeEnabled": ("boolean", "boolean_value", ""),
    "WheelType": ("string", "string_value", ""),
    "WiperHeatEnabled": ("boolean", "boolean_value", ""),
    "LocatedAtHome": ("boolean", "boolean_value", ""),
    "LocatedAtWork": ("boolean", "boolean_value", ""),
    "LocatedAtFavorite": ("boolean", "boolean_value", ""),
    "SettingDistanceUnit": ("DistanceUnit enum", "distance_unit_value", ""),
    "SettingTemperatureUnit": ("TemperatureUnit enum", "temperature_unit_value", ""),
    "Setting24HourTime": ("boolean", "boolean_value", ""),
    "SettingTirePressureUnit": ("PressureUnit enum", "pressure_unit_value", ""),
    "SettingChargeUnit": ("ChargeUnitPreference enum", "charge_unit_preference_value", ""),
    "ClimateSeatCoolingFrontLeft": ("integer", "int_value", ""),
    "ClimateSeatCoolingFrontRight": ("integer", "int_value", ""),
    "LightsHazardsActive": ("boolean", "boolean_value", ""),
    "LightsTurnSignal": ("TurnSignalState enum", "turn_signal_state_value", ""),
    "LightsHighBeams": ("boolean", "boolean_value", ""),
    "MediaPlaybackStatus": ("MediaStatus enum", "media_status_value", ""),
    "MediaPlaybackSource": ("string", "string_value", ""),
    "MediaAudioVolume": ("real", "double_value", "0-11"),
    "MediaNowPlayingDuration": ("integer", "int_value", "milliseconds"),
    "MediaNowPlayingElapsed": ("integer", "int_value", "milliseconds"),
    "MediaNowPlayingArtist": ("string", "string_value", ""),
    "MediaNowPlayingTitle": ("string", "string_value", ""),
    "MediaNowPlayingAlbum": ("string", "string_value", ""),
    "MediaNowPlayingStation": ("string", "string_value", ""),
    "MediaAudioVolumeIncrement": ("real", "double_value", ""),
    "MediaAudioVolumeMax": ("real", "double_value", ""),
    "SunroofInstalled": ("SunroofInstalledState enum", "sunroof_installed_state_value", ""),
    "SeatVentEnabled": ("boolean", "boolean_value", ""),
    "RearDefrostEnabled": ("boolean", "boolean_value", ""),
    "ChargeRateMilePerHour": ("real", "double_value", "mph"),
    "Deprecated_3": ("deprecated", "unknown", "Reserved deprecated field."),
    "MilesSinceReset": ("real", "double_value", "miles"),
    "SelfDrivingMilesSinceReset": ("real", "double_value", "miles; minimum_delta must be >= 1"),
    "GpsAccuracyMeters": ("real", "double_value", "meters"),
    "LifetimeEnergyChargedKwh": ("real", "double_value", "kWh"),
    "BrickSocMinPercent": ("real", "double_value", "percent"),
    "NominalFullPackEnergyKwh": ("real", "double_value", "kWh"),
    "GradeEstimatePercent": ("real", "double_value", "percent"),
    "MaxSpeedToReachDestinationMph": ("real", "double_value", "mph"),
    "SoftwareUpdateAvailable": ("boolean", "boolean_value", ""),
    "SoftwareUpdateInProgress": ("boolean", "boolean_value", ""),
    "RemoteStartActive": ("boolean", "boolean_value", ""),
    "SemiCruiseSpeedLimitMph": ("real", "double_value", "mph"),
    "Cabin12vPortKeepOn": ("CabinPortKeepOnState enum", "cabin_port_keep_on_value", ""),
    "Cabin48vPortKeepOn": ("CabinPortKeepOnState enum", "cabin_port_keep_on_value", ""),
    "AccessoryRail": ("boolean", "boolean_value", ""),
    "PowerTransferStatus": ("PowerTransferStatusValue enum", "power_transfer_status_value", ""),
    "AutomaticEmergencyBrakingState": ("AutomaticEmergencyBrakingStateValue enum", "automatic_emergency_braking_state_value", ""),
    "RollingResistanceCoefficient": ("real", "double_value", ""),
    "LifetimeDcChargeEnergyKwh": ("real", "double_value", "kWh"),
    "SemiVehicleMassKg": ("integer", "int_value", "kg"),
    "SelfDrivingSoftwareVersion": ("string", "string_value", ""),
    "SemiTrailerLatched": ("boolean", "boolean_value", ""),
    "SemiCruiseActive": ("boolean", "boolean_value", ""),
    "Unknown": ("n/a", "none", "Not streamable."),
}


def parse_enums(text: str) -> dict[str, list[tuple[str, int]]]:
    enums: dict[str, list[tuple[str, int]]] = {}
    for match in re.finditer(r"^enum (\w+) \{(.+?)^\}", text, re.S | re.M):
        members = re.findall(r"^\s+([A-Za-z0-9_]+)\s*=\s*(-?\d+);", match.group(2), re.M)
        enums[match.group(1)] = [(name, int(num)) for name, num in members]
    return enums


def parse_messages(text: str) -> dict[str, list[tuple[str, str, int]]]:
    messages: dict[str, list[tuple[str, str, int]]] = {}
    for match in re.finditer(r"^message (\w+) \{(.+?)^\}", text, re.S | re.M):
        fields = re.findall(
            r"^\s+(?:repeated\s+|optional\s+)?([\w.]+)\s+(\w+)\s*=\s*(\d+);",
            match.group(2),
            re.M,
        )
        messages[match.group(1)] = [(typ, name, int(num)) for typ, name, num in fields]
    return messages


def parse_oneof(text: str) -> list[tuple[str, str, int]]:
    match = re.search(r"message Value \{(.+?)^\}", text, re.S | re.M)
    if match is None:
        raise SystemExit("Value message missing")
    return [
        (typ, name, int(num))
        for typ, name, num in re.findall(r"^\s+([\w.]+)\s+(\w+)\s*=\s*(\d+);", match.group(1), re.M)
    ]


def csharp_escape(value: str) -> str:
    return value.replace("\\", "\\\\").replace("\"", "\\\"")


def main() -> None:
    pin = json.loads(PIN_PATH.read_text())
    vehicle_data = (PROTO_DIR / "vehicle_data.proto").read_text()
    enums = parse_enums(vehicle_data)
    messages = parse_messages(vehicle_data)
    oneof = parse_oneof(vehicle_data)
    fields = enums["Field"]

    missing_docs = [name for name, _ in fields if name not in DOCUMENTED]
    if missing_docs:
        raise SystemExit(f"Catalog is missing Field entries: {missing_docs}")

    extra_docs = [name for name in DOCUMENTED if name not in {n for n, _ in fields}]
    if extra_docs:
        raise SystemExit(f"Catalog has unknown Field entries: {extra_docs}")

    hashes = {}
    for proto in sorted(PROTO_DIR.glob("*.proto")):
        hashes[proto.name] = hashlib.sha256(proto.read_bytes()).hexdigest()
        expected = pin["files"][proto.name]
        if hashes[proto.name] != expected:
            raise SystemExit(f"{proto.name} hash {hashes[proto.name]} != pinned {expected}")

    lines = [
        "// <auto-generated />",
        "// Generated by eng/generate-data-model-audit.py from vendored teslamotors/fleet-telemetry protos.",
        "#nullable enable",
        "using Telemetry.VehicleData;",
        "",
        "namespace Tesla.Telemetry;",
        "",
        "/// <summary>",
        "/// Machine-checked catalog of every official Fleet Telemetry <see cref=\"Field\"/> and its documented typed mapping.",
        "/// </summary>",
        "public static class FleetTelemetryFieldCatalog",
        "{",
        "    /// <summary>Pinned teslamotors/fleet-telemetry commit used for the vendored protobufs.</summary>",
        f'    public const string UpstreamCommit = "{pin["commit"]}";',
        "",
        "    /// <summary>Gets metadata for every official Field enum value, including Unknown.</summary>",
        "    public static IReadOnlyList<FleetTelemetryFieldInfo> All { get; } =",
        "    [",
    ]
    for name, number in fields:
        documented, oneof_name, notes = DOCUMENTED[name]
        streamable = name != "Unknown"
        location = name in LOCATION_FIELDS
        always_typed = number >= 179
        lines.append(
            "        new FleetTelemetryFieldInfo("
            f"(Field){number}, {number}, \"{csharp_escape(name)}\", \"{csharp_escape(documented)}\", "
            f"\"{csharp_escape(oneof_name)}\", \"{csharp_escape(notes)}\", "
            f"{str(streamable).lower()}, {str(location).lower()}, {str(always_typed).lower()}),"
        )
    lines += [
        "    ];",
        "",
        "    private static readonly Dictionary<Field, FleetTelemetryFieldInfo> ByField =",
        "        All.ToDictionary(static item => item.Field);",
        "",
        "    /// <summary>Looks up catalog metadata for <paramref name=\"field\"/>.</summary>",
        "    public static bool TryGet(Field field, out FleetTelemetryFieldInfo info) => ByField.TryGetValue(field, out info!);",
        "",
        "    /// <summary>Gets catalog metadata for <paramref name=\"field\"/>.</summary>",
        "    public static FleetTelemetryFieldInfo Get(Field field) =>",
        "        ByField.TryGetValue(field, out FleetTelemetryFieldInfo? info)",
        "            ? info",
        "            : new FleetTelemetryFieldInfo(field, (int)field, field.ToString(), \"unknown\", \"unknown\", \"Forward-compatible unknown Field number.\", true, false, false);",
        "}",
        "",
    ]
    CATALOG_PATH.write_text("\n".join(lines) + "\n")

    table = [
        "# Data-model audit tables",
        "",
        "Generated by `eng/generate-data-model-audit.py`. Do not edit by hand.",
        "",
        f"Pinned fleet-telemetry commit: `{pin['commit']}`",
        "",
        "## Field catalog",
        "",
        "| Tag | Proto name | Documented type | Expected typed oneof | Units / notes | Location scope | Always typed | Tesla.NET mapping |",
        "| --- | --- | --- | --- | --- | --- | --- | --- |",
    ]
    for name, number in fields:
        documented, oneof_name, notes = DOCUMENTED[name]
        table.append(
            f"| {number} | `{name}` | {documented} | `{oneof_name}` | {notes or '—'} | "
            f"{'yes' if name in LOCATION_FIELDS else 'no'} | {'yes' if number >= 179 else 'no'} | "
            f"`Field.{name}` + `FleetTelemetryFieldCatalog` |"
        )

    table += ["", "## Value oneof", "", "| Tag | Proto type | Proto name | Tesla.NET |", "| --- | --- | --- | --- |"]
    for typ, name, number in oneof:
        table.append(f"| {number} | `{typ}` | `{name}` | `Value.{''.join(p.title() for p in name.split('_'))}` via generated protobuf |")
    missing_tags = sorted(set(range(1, 61)) - {n for _, _, n in oneof})
    table += ["", f"Reserved or unused Value tags: {', '.join(str(t) for t in missing_tags)}.", ""]

    table += ["## Enums", ""]
    for enum_name, members in enums.items():
        table += [f"### `{enum_name}`", "", "| Tag | Member |", "| --- | --- |"]
        for member, number in members:
            table.append(f"| {number} | `{member}` |")
        table.append("")

    table += ["## Messages", ""]
    for message_name, msg_fields in messages.items():
        table += [f"### `{message_name}`", "", "| Tag | Type | Name |", "| --- | --- | --- |"]
        for typ, name, number in msg_fields:
            table.append(f"| {number} | `{typ}` | `{name}` |")
        table.append("")

    for proto_name in [
        "vehicle_alert.proto",
        "vehicle_error.proto",
        "vehicle_connectivity.proto",
        "vehicle_metric.proto",
    ]:
        text = (PROTO_DIR / proto_name).read_text()
        table += [f"## `{proto_name}`", ""]
        for enum_name, members in parse_enums(text).items():
            table += [f"### `{enum_name}`", "", "| Tag | Member |", "| --- | --- |"]
            for member, number in members:
                table.append(f"| {number} | `{member}` |")
            table.append("")
        for message_name, msg_fields in parse_messages(text).items():
            table += [f"### `{message_name}`", "", "| Tag | Type | Name |", "| --- | --- | --- |"]
            for typ, name, number in msg_fields:
                table.append(f"| {number} | `{typ}` | `{name}` |")
            table.append("")

    AUDIT_TABLE_PATH.write_text("\n".join(table) + "\n")
    print(f"Wrote {CATALOG_PATH.relative_to(ROOT)} ({len(fields)} fields)")
    print(f"Wrote {AUDIT_TABLE_PATH.relative_to(ROOT)}")
    print(f"Value oneof cases: {len(oneof)}; enums: {len(enums)}")


if __name__ == "__main__":
    main()
