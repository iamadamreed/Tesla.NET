# Tesla.NET

**Typed .NET 10/11 SDK for Tesla Fleet API authentication and Fleet Telemetry.**

[![CI](https://github.com/iamadamreed/Tesla.NET/actions/workflows/ci.yml/badge.svg)](https://github.com/iamadamreed/Tesla.NET/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0%20%7C%2011.0-512BD4)](global.json)
[![NativeAOT](https://img.shields.io/badge/NativeAOT-Compatible-success)](samples/Tesla.AotSmoke)

[Quickstart](#60-second-quickstart) · [Developer account](#developer-account-setup) · [Packages](#packages) · [Docs](#documentation) · [Try it locally](#try-it-locally)

## Why use it

Tesla.NET talks to Tesla's official Fleet API auth, partner, vehicle-list, and Fleet Telemetry contracts from one modular .NET API.

- **OAuth that matches Tesla.** Authorization code with PKCE, `offline_access` refresh, and partner client-credentials tokens. Secrets stay in configuration.
- **Telemetry without polling.** Official protobufs, a typed config builder, a parser for fleet-telemetry JSON/proto records, Tesla.SS256 JWS signing for `fleet_telemetry_config`, and a self-hosted receiver with `TunnelClientCert`, `TunnelPayload`, and `DirectMtls`.
- **Narrow REST.** Partner register and public-key lookup, vehicle list, telemetry config create/get/delete, and telemetry errors. The SDK does not expose `vehicle_data` or `wake_up`.
- **Safe defaults.** Read-only scopes are the preset. The SDK never polls `vehicle_data` or wakes a car for you.
- **Feel at home in .NET.** `net10.0;net11.0`, `AddTesla()`, `TimeProvider`, source-generated JSON, and NativeAOT smoke coverage for Abstractions, Auth, and Fleet API.

Future modules such as a broader Fleet API client or Vehicle Command Protocol sessions are out of scope for this release.

## 60-second quickstart

**You need** the .NET 10 or 11 SDK. The sample needs no Tesla credentials.

```bash
dotnet run --project samples/Tesla.Sample.Cli -f net11.0
```

**1. Register services**

```csharp
using Tesla.Extensions.DependencyInjection;
using Tesla.FleetApi;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddTesla(options =>
{
    options.Auth.ClientId = Environment.GetEnvironmentVariable("TESLA_CLIENT_ID")!;
    options.Auth.ClientSecret = Environment.GetEnvironmentVariable("TESLA_CLIENT_SECRET")!;
    options.Auth.RedirectUri = "https://example.com/callback";
    options.Region = Tesla.Abstractions.Regions.TeslaRegion.NorthAmerica;
});
await using var provider = services.BuildServiceProvider();
var fleet = provider.GetRequiredService<IFleetApiClient>();
```

**2. Authorize a user with the read-only preset**

```csharp
using Tesla.Auth;
using Tesla.Abstractions.Auth;

var auth = provider.GetRequiredService<ITeslaAuthClient>();
PkceChallenge pkce = Pkce.Create();
Uri authorize = auth.CreateAuthorizationUrl(pkce);
// After the redirect, exchange the code and persist tokens:
var tokens = await auth.ExchangeAuthorizationCodeAsync(code, pkce.CodeVerifier);
await provider.GetRequiredService<ITokenStore>().SetAsync("default", tokens);
```

**3. List vehicles. Do not poll `vehicle_data`.**

```csharp
foreach (var vehicle in await fleet.ListVehiclesAsync())
    Console.WriteLine($"{vehicle.DisplayName} {vehicle.Vin} {vehicle.State}");
```

**4. Build, sign, and post a telemetry config**

```csharp
using Tesla.FleetApi.Models;
using Tesla.Telemetry;
using Telemetry.VehicleData;

var config = new FleetTelemetryConfigBuilder()
    .WithHostname("telemetry.example.com")
    .WithPort(443)
    .WithCertificateAuthority(File.ReadAllText("ca.pem"))
    .WithDeliveryPolicy("latest")
    .AddField(Field.Soc, new FleetTelemetryFieldOptions { IntervalSeconds = 60, MinimumDelta = 0.5 })
    .AddField(Field.Location, new FleetTelemetryFieldOptions { IntervalSeconds = 30, MinimumDelta = 10 })
    .Build();

using var key = PemVehiclePrivateKey.FromPemFile("private-key.pem");
string jws = FleetTelemetryJwsSigner.SignForFleet(key, config);
await fleet.CreateFleetTelemetryConfigJwsAsync(new FleetTelemetryConfigJwsRequest
{
    Vins = ["5YJ3E1EA0KF000001"],
    Token = jws,
});
```

Signing is untested against a real vehicle. See [docs/06-fleet-telemetry.md](docs/06-fleet-telemetry.md).

## Developer account setup

1. Create or use a Tesla account with a verified email and MFA, then [request app access](https://developer.tesla.com/docs/fleet-api).
2. Generate a key pair:

```bash
openssl ecparam -name prime256v1 -genkey -noout -out private-key.pem
openssl ec -in private-key.pem -pubout -out public-key.pem
```

3. Host the public key at `https://<domain>/.well-known/appspecific/com.tesla.3p.public-key.pem`. Keep the private key secret.
4. Obtain a partner token and call `RegisterPartnerAsync` in **each** region you operate.
5. Pair the virtual key: `https://tesla.com/_ak/<domain>`.
6. Configure Fleet Telemetry through the signed JWS path. Do not poll `vehicle_data`.

## Safety

- Never poll `GET /api/1/vehicles/{vin}/vehicle_data`. It is a live, billable call and can keep the car awake. Tesla.NET does not expose that endpoint.
- Tesla.NET never sends `wake_up`.
- Default scopes are `openid offline_access vehicle_device_data vehicle_location`.
- Prefer Fleet Telemetry for ongoing reads.

## Packages

Install only what you need. Dependencies point inward.

| Ring | Package | What it gives you |
|---|---|---|
| **0 · Core** | `Tesla.Abstractions` | VIN, regions, scopes, token store contracts, typed errors |
| **1 · Building blocks** | `Tesla.Auth` | PKCE authorize URL, code exchange, refresh, partner tokens, token stores |
| | `Tesla.FleetApi` | Narrow typed REST client and 408/412/421/429 error mapping |
| | `Tesla.Telemetry` | Official protobufs, config builder, record parser, Tesla.SS256 JWS signing |
| | `Tesla.Telemetry.Server` | Self-hosted Fleet Telemetry receiver for Direct mTLS or cloudflared |
| **2 · Add-ons** | `Tesla.Extensions.DependencyInjection` | `AddTesla()` |
| | `Tesla.Testing` | Fake HTTP handler and recorded fixtures |

## Documentation

| Guide | Read it for |
|---|---|
| [01 · Charter](docs/01-charter-and-first-principles.md) | Goals, non-goals, and verified Tesla behavior |
| [02 · Architecture](docs/02-architecture-and-layers.md) | Layers, dependency rules, and contracts |
| [03 · Auth](docs/03-authentication.md) | PKCE, refresh, partner tokens, regions |
| [04 · Fleet API](docs/04-fleet-api.md) | Endpoints, errors, and safety |
| [06 · Fleet Telemetry](docs/06-fleet-telemetry.md) | Protobufs, config fields, JWS signing, record parsing |
| [Data-model audit](docs/data-model-audit.md) | Field, enum, and REST model audit against Tesla wire contracts |
| [07 · Telemetry Server](docs/07-telemetry-server.md) | Receiver modes, Cloudflare Tunnel setups, Compose deploy, and SQLite storage |
| [09 · Developer tooling](docs/09-dev-tooling-and-best-practices.md) | Build, test, and packaging conventions |
| [Changelog](CHANGELOG.md) | Release summaries |

## Try it locally

```bash
dotnet run --project samples/Tesla.Sample.Cli -f net11.0
dotnet test --solution Tesla.slnx -c Release
```

To run the self-hosted receiver behind cloudflared, follow [samples/Tesla.Telemetry.Server.Host/README.md](samples/Tesla.Telemetry.Server.Host/README.md).

## Contributing and license

See [CONTRIBUTING.md](CONTRIBUTING.md) and [SECURITY.md](SECURITY.md). Tesla.NET is available under the [MIT License](LICENSE). Tesla names and marks belong to Tesla, Inc.
