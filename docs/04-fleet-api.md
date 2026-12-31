# 04 · Fleet API

`IFleetApiClient` is a hand-written typed client. Endpoints were taken from Tesla's Fleet API docs and cross-checked against unofficial collections only for response-shape and query-name hints.

Calls use `FleetApiOptions.ResolvedBaseUrl`, which follows `Region` unless `BaseUrl` is overridden. `GET /api/1/users/region` returns the Fleet API base URL Tesla associates with the token.

This client does not call `wake_up`, signed commands, or other vehicle command endpoints.

## Read endpoints

| Method | Path | Scope / token | Notes |
|---|---|---|---|
| GET | `/api/1/users/me` | `user_data` | Account summary. Official docs omit the schema. |
| GET | `/api/1/users/orders` | not stated | Active orders. |
| GET | `/api/1/users/region` | not stated | Region and Fleet API base URL. |
| GET | `/api/1/users/feature_config` | `user_data` (unofficial) | Not listed on the official user-endpoints page. |
| GET | `/api/1/vehicles` | `vehicle_device_data` | Paginated list. |
| GET | `/api/1/vehicles/{vin}` | `vehicle_device_data` | One vehicle. |
| GET | `/api/1/vehicles/{vin}/vehicle_data` | `vehicle_device_data`; location also needs `vehicle_location` | Live call. Does not wake the car. Do not poll. Optional `endpoints` filter; firmware 2023.38+ needs `location_data` for location. |
| GET | `/api/1/vehicles/{vin}/vehicle_data_cached` | `vehicle_device_data` | Last cached subset. Never wakes. 404 if none; 412 if unsupported. |
| GET | `/api/1/vehicles/{vin}/mobile_enabled` | not stated | Boolean mobile-access flag. |
| GET | `/api/1/vehicles/{vin}/nearby_charging_sites` | `vehicle_device_data` | Needs vehicle location. Optional `count`, `radius`, `detail` are unofficial. |
| GET | `/api/1/vehicles/{vin}/release_notes` | `vehicle_device_data` | Optional `staged` and `language` are unofficial. |
| GET | `/api/1/vehicles/{vin}/service_data` | not stated | Service status. |
| GET | `/api/1/vehicles/{vin}/drivers` | owner | Allowed drivers. |
| POST | `/api/1/vehicles/fleet_status` | not stated | Read-only status lookup. Body is `{ "vins": [...] }`. |
| GET | `/api/1/vehicles/{vin}/recent_alerts` | not stated | Recent alerts. |
| GET | `/api/1/vehicles/{vin}/service_history` | not stated | `page` / `per_page` 1–50. Read until `pagination.next` is null. |
| GET | `/api/1/vehicles/{vin}/service_history/{service_visit_id}` | not stated | Work items and cost when available. |
| GET | `/api/1/vehicles/{vin}/invitations` | not stated | Paginated; max 25 per page. |
| GET | `/api/1/vehicles/{vin}/data_report` | partner token | North America only. |
| GET | `/api/1/vehicles/{vin}/specs` | partner token, `vehicle_specs` | $0.10 per successful result. Battery fields are camelCase. |
| GET | `/api/1/dx/vehicles/options?vin=` | not stated | Option details. |
| GET | `/api/1/dx/warranty/details` | not stated | Official docs omit `vin`; the client sends `?vin=`. |
| GET | `/api/1/dx/vehicles/subscriptions/eligibility?vin=` | not stated | Eligible subscriptions. |
| GET | `/api/1/dx/vehicles/upgrades/eligibility?vin=` | not stated | Eligible upgrades. |
| GET | `/api/1/dx/enterprise/v1/{vin}/roles` | `enterprise_management` | Enterprise roles. |
| GET | `/api/1/dx/charging/history` | `vehicle_charging_cmds` (unofficial) | Paginated. Query names `vin`, `startTime`, `endTime`, `pageNo`, `pageSize`, `sortBy`, `sortOrder` are unofficial. |
| GET | `/api/1/dx/charging/invoice/{id}` | not stated | PDF stream. Caller disposes the stream. |
| GET | `/api/1/dx/charging/sessions` | none (unofficial) | Business fleet owners only. |
| GET | `/api/1/products` | not stated | Vehicles and energy sites. |
| GET | `/api/1/energy_sites/{id}/site_info` | `energy_device_data` | Site configuration. |
| GET | `/api/1/energy_sites/{id}/live_status` | `energy_device_data` | Live power and state of energy. |
| GET | `/api/1/energy_sites/{id}/site_status` | `energy_device_data` | Status summary. |
| GET | `/api/1/energy_sites/{id}/backup_time_remaining` | `energy_device_data` | 408 when the site is offline. |
| GET | `/api/1/energy_sites/{id}/charger_live_status` | `energy_device_data` | Wall Connector and Wall Box live status. |
| GET | `/api/1/energy_sites/{id}/tariff_rate` | `energy_device_data` | Empty 200 for Tesla Electric sites. |
| GET | `/api/1/energy_sites/{id}/calendar_history` | `energy_device_data` | `kind=energy` or `kind=backup`. |
| GET | `/api/1/energy_sites/{id}/telemetry_history` | `energy_device_data` | `kind=charge` for Wall Connector history. |
| GET | `/api/1/partner_accounts/public_key` | partner token | Hex public key and application `name`. |
| GET | `/api/1/partner_accounts/fleet_telemetry_errors` | partner token | Partner telemetry errors. |
| GET | `/api/1/partner_accounts/fleet_telemetry_error_vins` | partner token | VINs with telemetry errors. Official docs omit the schema. |
| GET | `/api/1/vehicles/{vin}/fleet_telemetry_config` | not stated | Read telemetry config. |
| GET | `/api/1/vehicles/{vin}/fleet_telemetry_errors` | not stated | Vehicle telemetry errors. |

## Existing write endpoints kept from the first release

| Method | Path | Notes |
|---|---|---|
| POST | `/api/1/partner_accounts` | Partner token; register in each region |
| POST | `/api/1/vehicles/fleet_telemetry_config` | Legacy unsigned path; prefer signed JWS |
| POST | `/api/1/vehicles/fleet_telemetry_config_jws` | Signed telemetry config |
| DELETE | `/api/1/vehicles/{vin}/fleet_telemetry_config` | Remove config |

## Errors

| Status | Exception | Meaning |
|---|---|---|
| 401 | `TeslaApiException` (`Unauthorized`) | Missing, expired, or rejected token |
| 403 | `TeslaApiException` (`Forbidden`) | Missing scope or access denied |
| 404 | `TeslaApiException` (`NotFound`) | Resource missing, including some cached-data misses |
| 408 | `TeslaVehicleUnavailableException` | Vehicle or energy site offline or asleep |
| 412 | `TeslaPreconditionFailedException` | Often unregistered partner account, or cached data unsupported |
| 421 | `TeslaIncorrectRegionException` | User is not in this region |
| 429 | `TeslaRateLimitException` | Rate limited; inspect `Retry-After` / `RateLimit-*` |
| 402 | `TeslaApiException` (`PaymentRequired`) | Billing limit or payment required |

## Safety

See `TeslaSafety`. Prefer Fleet Telemetry for ongoing reads. `GetVehicleDataAsync` does not send `wake_up`. Tesla.NET never polls `vehicle_data` and never sends `wake_up`.

## Documentation gaps

Official Fleet API pages often omit response schemas, some query parameter names, and some scopes. Tesla.NET models known fields, keeps unknown JSON in `ExtensionData`, and documents unofficial query names where the official page is silent. Those unofficial names are untested against a live account.
