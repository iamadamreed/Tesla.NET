# Changelog

All notable changes to **Tesla.NET** are documented in this file.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Initial modular SDK for Tesla OAuth, a narrow Fleet API client, Fleet Telemetry protobufs and parsing, Tesla.SS256 telemetry-config signing, DI, tests, and a credential-free sample CLI.
- `Tesla.Telemetry.Server` self-hosted Fleet Telemetry receiver with `TunnelClientCert`, `TunnelPayload`, and `DirectMtls`, plus a Docker Compose sample for cloudflared.
- Opt-in raw Fleet Telemetry frame capture through `RawCaptureDirectory` / `TESLA_TELEMETRY_RAW_CAPTURE_DIR`.
- Forensic Fleet Telemetry field catalog, typed value converter, proto pin hashes, and `docs/data-model-audit.md`.
- Durable SQLite persistence for `Tesla.Telemetry.Server` with WAL, schema migrations, JSON Lines import for legacy and structured records, and a Compose `telemetry-db` volume at `/data/db`.

### Changed

- **Breaking for JSON Lines consumers:** `JsonLinesRecord.Fields` is now `IDictionary<string, object?>`. Numeric telemetry values are JSON numbers, and `Location` is a structured `{ "latitude", "longitude" }` object instead of a `"lat,lon"` string.

### Fixed

- Fleet Telemetry fallback and `TunnelPayload` now bind VIN from envelope `DeviceId` when the protobuf `vin` is empty, matching live vehicle frames and Tesla's reference receiver.
- Fleet API telemetry-error responses now read the live `fleet_telemetry_errors` wrapper and published error fields.
- Partner public-key lookup now reads the live hex key and `name` field, with a helper that converts the hex point to PEM.
- Telemetry config GET now reads `key_paired` and documents that `synced` can be true while `config` is null.
- The sample receiver Dockerfile now publishes `net10.0` only, so the .NET 10 SDK image can build the multi-targeted libraries.
- `AddTeslaTelemetryServer` no longer throws when JSON Lines output is enabled.
- Direct mTLS certificate loading works with Windows Schannel and macOS key storage.
- Telemetry sinks now decode every `Value` oneof, including enums and structured messages, and retain alert, error, connectivity, and metric fields.
- Fleet Telemetry config JSON omits empty `include_fields` and validates Tesla include-field and Self-Driving delta rules.
- Vehicle list models now expose `user_id`, `tokens`, `id_s`, `calendar_enabled`, backseat token fields, and `option_codes`.
- Telemetry configuration and sink keys now use official protobuf field names such as `DCDCEnable` instead of rewritten C# identifiers.
