# Contributing to Tesla.NET

Thank you for contributing to **Tesla.NET**. Please review these conventions before opening a pull request.

## Architectural Rules

- **Strict rings:** `Tesla.Abstractions` has zero HTTP or protobuf dependencies. `Tesla.Auth`, `Tesla.FleetApi`, and `Tesla.Telemetry` reference only Abstractions. `Tesla.Telemetry.Server` references Abstractions and Telemetry. Rules are enforced by `tests/Tesla.Architecture.Tests`.
- **Multi-targeting:** Libraries target **`net10.0;net11.0`** with `Nullable=enable`, `TreatWarningsAsErrors=true`, `EnforceCodeStyleInBuild=true`, and `JsonSerializerIsReflectionEnabledByDefault=false`.
- **Public API discipline:** Update `PublicAPI.Unshipped.txt` for every public addition.
- **No banned APIs:** Inject `TimeProvider` (never `DateTime.Now` / `Thread.Sleep`).
- **OSS purity:** Never commit secrets, personal names, internal domains, or workstation home paths.
- **Tesla docs first:** Unofficial OpenAPI specs may be used only as a cross-check. Verify endpoints against [developer.tesla.com](https://developer.tesla.com/docs/fleet-api).

## Local Development Setup

```bash
dotnet build Tesla.slnx --configuration Release
dotnet test --solution Tesla.slnx --configuration Release --no-build
dotnet pack Tesla.slnx --configuration Release --no-build
```

## Pull Requests

- Builds cleanly with 0 warnings on `net10.0` and `net11.0`
- All test suites pass
- Architecture tests pass
- User-facing changes added under `## [Unreleased]` in `CHANGELOG.md`
