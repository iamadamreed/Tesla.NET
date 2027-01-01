# 02 · Architecture & Layer Boundaries

Every library project multi-targets **`net10.0;net11.0`** with Central Package Management.

```text
Tesla.NET/
├── Tesla.slnx
├── src/
│   ├── Tesla.Abstractions/                  # Ring 0: contracts, VIN, errors, scopes
│   ├── Tesla.Auth/                          # Ring 1: OAuth, PKCE, token stores
│   ├── Tesla.FleetApi/                      # Ring 1: narrow typed REST client
│   ├── Tesla.Telemetry/                     # Ring 1: protobufs, config builder, parser, JWS signing
│   ├── Tesla.Telemetry.Server/              # Self-hosted Fleet Telemetry receiver
│   ├── Tesla.Extensions.DependencyInjection/# Ring 2: AddTesla()
│   └── Tesla.Testing/                       # Ring 2: fakes and recorded fixtures
├── samples/
│   ├── Tesla.Sample.Cli/
│   ├── Tesla.AotSmoke/
│   └── Tesla.Telemetry.Server.Host/
└── tests/
```

## Dependency rules

- `Tesla.Abstractions` references no other Tesla package and no Google.Protobuf.
- `Tesla.Auth`, `Tesla.FleetApi`, and `Tesla.Telemetry` reference only Abstractions.
- `Tesla.Extensions.DependencyInjection` registers auth, token storage, and the narrow Fleet API client.
- `Tesla.Telemetry` owns protobuf generation and telemetry-config signing.
- `Tesla.Telemetry.Server` references Abstractions and Telemetry and hosts the vehicle WebSocket. JSON Lines and SQLite sinks are optional and independently enable-able.

These rules are enforced by `ProjectGraphTests`.
