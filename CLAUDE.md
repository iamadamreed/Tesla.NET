# CLAUDE.md

Standing engineering rules for contributors and coding agents working in **Tesla.NET**.

## 1. First Principles

- Every load-bearing claim about Tesla Fleet API, Fleet Telemetry, or Tesla.SS256 signing must be grounded in Tesla's official docs, official protobufs, or the official `teslamotors/vehicle-command` source.
- Unofficial OpenAPI specs may be used only as a cross-check.
- Live Tesla or vehicle behavior that has not been probed must be tagged untested.

## 2. OSS Purity

- Never commit secrets, personal names, internal domains, private IPs, or workstation home paths.
- Use generic examples (`example.com`, `telemetry.example.com`, `5YJ3E1EA0KF000001`).

## 3. Modular Boundaries

- `Tesla.Abstractions` has zero HTTP and zero protobuf dependencies.
- `Tesla.Auth`, `Tesla.FleetApi`, and `Tesla.Telemetry` reference only Abstractions.
- `Tesla.Telemetry.Server` references Abstractions and Telemetry. It is the self-hosted Fleet Telemetry receiver.
- `AddTesla()` registers auth, token storage, and the narrow Fleet API client. Telemetry config building and JWS signing live in `Tesla.Telemetry`.

## 4. Safety

- Never poll `vehicle_data`.
- Never send `wake_up`.
- Default scopes are the read-only preset.

## 5. Build Conventions

- `Tesla.slnx`, `net10.0;net11.0`, `TreatWarningsAsErrors=true`, source-generated JSON, `TimeProvider`, TUnit.
