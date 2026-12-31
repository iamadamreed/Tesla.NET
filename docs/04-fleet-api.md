# 04 · Fleet API

`IFleetApiClient` is a hand-written typed client. Endpoints were taken from Tesla's Fleet API docs and cross-checked against unofficial OpenAPI only for response-shape hints.

## Endpoints

| Method | Path | Notes |
|---|---|---|
| POST | `/api/1/partner_accounts` | Partner token; register in each region |
| GET | `/api/1/partner_accounts/public_key` | Partner token. Live responses return `public_key` as a hex uncompressed P-256 point and `name` as the application name. |
| GET | `/api/1/vehicles` | Paginated vehicle list |
| POST | `/api/1/vehicles/fleet_telemetry_config` | Legacy unsigned path; prefer signed JWS |
| POST | `/api/1/vehicles/fleet_telemetry_config_jws` | Signed telemetry config |
| GET/DELETE | `/api/1/vehicles/{vin}/fleet_telemetry_config` | Read or remove config. Live GET responses include `key_paired`; `synced` can be true while `config` is null. |
| GET | `/api/1/vehicles/{vin}/fleet_telemetry_errors` | Recent telemetry errors. Live responses wrap the list as `fleet_telemetry_errors`. |
| GET | `/api/1/partner_accounts/fleet_telemetry_errors` | Partner token. Same wrapper as the vehicle error endpoint. |

This client does not call `vehicle_data`, `vehicle_data_cached`, `wake_up`, products, user, or `fleet_status` endpoints.

## Errors

| Status | Exception | Meaning |
|---|---|---|
| 408 | `TeslaVehicleUnavailableException` | Vehicle offline or asleep; billable on billable endpoints |
| 412 | `TeslaPreconditionFailedException` | Often unregistered partner account |
| 421 | `TeslaIncorrectRegionException` | User is not in this region |
| 429 | `TeslaRateLimitException` | Rate limited; inspect `Retry-After` / `RateLimit-*` |
| 402 | `TeslaApiException` (`PaymentRequired`) | Billing limit or payment required |

## Safety

See `TeslaSafety`. Prefer Fleet Telemetry for ongoing reads. Tesla.NET never polls `vehicle_data` and never sends `wake_up`.
