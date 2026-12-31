# 03 · Authentication

Tesla Fleet API uses three token types. Tesla.NET implements third-party authorization-code tokens and partner client-credentials tokens.

## Third-party tokens

1. Create a PKCE challenge with `Pkce.Create()`.
2. Send the user to `ITeslaAuthClient.CreateAuthorizationUrl`. The SDK always includes `code_challenge` / `S256`.
3. Exchange the code at `https://fleet-auth.prd.vn.cloud.tesla.com/oauth2/v3/token` with `audience` set to the regional Fleet API base URL.
4. Persist the refresh token. Tesla refresh tokens are single-use and last three months. `StoredAccessTokenProvider` refreshes when the access token is within one minute of expiry.

Default scopes are the read-only preset: `openid offline_access vehicle_device_data vehicle_location`.

Tesla's published third-party token page documents the authorization-code parameters. Tesla.NET adds PKCE because public clients and native apps should not rely on the client secret alone.

## Partner tokens

`GetPartnerTokenAsync` uses `grant_type=client_credentials`. Partner tokens are required for `POST /api/1/partner_accounts`, `GET /api/1/partner_accounts/public_key`, partner telemetry-error reads, `GET /api/1/vehicles/{vin}/specs`, and `GET /api/1/vehicles/{vin}/data_report`.

## Regions

| Region | Audience / base URL |
|---|---|
| North America | `https://fleet-api.prd.na.vn.cloud.tesla.com` |
| Europe | `https://fleet-api.prd.eu.vn.cloud.tesla.com` |
| China | `https://fleet-api.prd.cn.vn.cloud.tesla.cn` |

Register the partner account in every region you serve.

## Token storage

Implement `ITokenStore` or use `InMemoryTokenStore` / `FileTokenStore`. Never commit token files.
