# 01 · Charter & First Principles

This document establishes the design thesis, `.NET 10 / .NET 11` runtime rationale, verified Tesla ground truth, and explicit non-goals for **Tesla.NET**.

## 1. Why Tesla.NET Exists

Tesla publishes Fleet API over HTTPS and Fleet Telemetry as protobuf streams. .NET applications otherwise hand-roll OAuth, error mapping, telemetry config, and Tesla.SS256 signing.

**Tesla.NET** provides modular `net10.0;net11.0` primitives:

- Official Tesla docs are the source of truth for REST endpoints.
- Official `teslamotors/fleet-telemetry` protobufs are the source of truth for telemetry fields.
- Official `teslamotors/vehicle-command` is the source of truth for Tesla.SS256 JWS signing of telemetry config.

## 2. Verified vs untested

| Claim | Status |
|---|---|
| Regional base URLs, token host, scopes, partner register, vehicle list, telemetry config endpoints | Grounded in Tesla Fleet API docs |
| 408 / 412 / 421 / 429 meanings | Grounded in Tesla conventions and billing docs |
| Fleet Telemetry field names | Grounded in `vehicle_data.proto` |
| Schnorr / RFC 6979 vectors | Match `teslamotors/vehicle-command` unit tests |
| Live OAuth, register, vehicle list, telemetry streaming, signed telemetry config on a car | **Untested** — no Tesla credentials or vehicle were available |

## 3. Non-goals

- Publishing NuGet packages from this change
- Hosting a public web app. The optional `Tesla.Telemetry.Server` package is a self-hosted receiver, not a hosted Tesla.NET service.
- Polling `vehicle_data` or auto-waking vehicles
- A general vehicle_data client, products/user endpoints, or Vehicle Command Protocol sessions
- Claiming live-car verification for Tesla.SS256 telemetry-config signing
