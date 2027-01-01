# 07 · Telemetry Server

`Tesla.Telemetry.Server` is a self-hosted Fleet Telemetry receiver. Vehicles open a WebSocket on `/` and send FlatBuffers envelopes whose payload is the official protobuf record. Connection handling, identity, and acks follow [teslamotors/fleet-telemetry](https://github.com/teslamotors/fleet-telemetry):

- `server/streaming/server.go` and `server/streaming/socket.go`
- `messages/identity.go` (`CreateIdentityFromCert`)
- `messages/tesla/flatbuffers_extension.go`
- `config.ExtractServiceTLSConfig` (`tls.RequireAndVerifyClientCert`)

The default cloudflared mode is `TunnelClientCert`. That mode matches the reference server's certificate checks while the origin stays on a private listener.

## Authentication modes

| Mode | When to use | Identity |
|---|---|---|
| `TunnelClientCert` | Default behind cloudflared | VIN from the forwarded Tesla vehicle certificate |
| `TunnelPayload` | Explicit fallback when the Cloudflare plan does not populate client-certificate fields | VIN from envelope `DeviceId` (then protobuf `vin`), plus a VIN allow-list |
| `DirectMtls` | Origin reachable with mutual TLS, no tunnel | VIN from the TLS client certificate |

`TunnelClientCert` requires:

- A forwarded leaf certificate in `Client-Cert` (RFC 9440) or, for Access forwarding, `Cf-Client-Cert-Der-Base64`
- Optional `Client-Cert-Chain`
- The Cloudflare-injected shared-secret header `X-Tesla-Telemetry-Proxy-Secret`
- Full chain validation against Tesla's vehicle CA, including expiry, client-auth EKU, and digital-signature key usage
- Every payload VIN and envelope `DeviceId` to match the certificate VIN when those fields are present

If no certificate is present, the server rejects the request unless `AllowTunnelPayloadFallback` is set.

Vehicles send FlatBuffers `FlatbuffersStream` frames. The VIN is the envelope `DeviceId` (certificate subject CN). Deprecated `SenderId` is `vehicle_device.{VIN}`. The protobuf `vin` field is often empty; Tesla's reference receiver stamps VIN from the authenticated device id (`telemetry/serializer.go`, `telemetry/record.go`). Topics are `V`, `alerts`, `errors`, and `connectivity`. After each frame the server writes a `FlatbuffersStreamAck` with the same `txid` and topic so the vehicle keeps streaming.

When `TunnelPayload` or payload fallback is active, the server binds VIN from envelope `DeviceId`, then protobuf `vin`, then `SenderId`, and still requires a non-empty allow-list match.

The server never trusts Cloudflare's `cert_verified` verdict. Tesla vehicle certificates are issued by Tesla, not by Cloudflare's managed client CA.

Tunnel modes bind `127.0.0.1` by default. The Compose sample binds `0.0.0.0` only on a private network with no published host ports, and still requires the shared secret.

## Sinks

Decoded records can be written to:

- `ChannelTelemetrySink` for in-process consumers
- `LoggingTelemetrySink`
- `JsonLinesFileTelemetrySink`, one JSON object per line: VIN, `created_at`, and field-to-value pairs. Numbers stay numeric, and `Location` stays a structured latitude/longitude object.

Sanity checks flag non-monotonic `created_at`, odometer jumps, and implausible location deltas. Flagged records are still delivered.

## Cloudflare setup A · zone client certificates and Transform Rules

Use this when the hostname can request a client certificate and forward RFC 9440 fields.

1. Put the telemetry hostname on Cloudflare and publish it through a Cloudflare Tunnel.
2. Enable client certificates on that hostname. See [Enable mTLS](https://developers.cloudflare.com/ssl/client-certificates/enable-mtls/).
3. Create Request Header Transform Rules. See [Forward certificate to server](https://developers.cloudflare.com/ssl/client-certificates/forward-a-client-certificate/) and [Transform Rules](https://developers.cloudflare.com/rules/transform/).
   - Remove `Client-Cert` on every request.
   - Remove `Client-Cert-Chain` on every request.
   - Set `Client-Cert` to `cf.tls_client_auth.cert_rfc9440` when the field is non-empty.
   - Set `Client-Cert-Chain` to `cf.tls_client_auth.cert_chain_rfc9440` when the field is non-empty.
   - Set `X-Tesla-Telemetry-Proxy-Secret` to the same value as `TESLA_TELEMETRY_SHARED_SECRET`.
4. Do **not** gate those set-header rules on `cf.tls_client_auth.cert_verified`. That field is true only when Cloudflare itself validated the certificate against the account CAs. Tesla vehicle certificates will not verify against the Cloudflare-managed CA. The origin validates the Tesla chain.
5. Do **not** add a WAF rule that blocks `not cf.tls_client_auth.cert_verified` on this hostname. That would reject Tesla vehicles before the origin can validate them.
6. Point the tunnel published-application route at `http://tesla-telemetry:8080`. Use `http://`, not `ws://`. See [Protocols for published applications](https://developers.cloudflare.com/cloudflare-one/connections/connect-networks/routing-to-tunnel/protocols/).
7. Enable WebSockets on the zone. See [WebSockets](https://developers.cloudflare.com/network/websockets/).

### Setup A plan requirements

| Feature | Plan | Source |
|---|---|---|
| Zone client certificates with the Cloudflare-managed CA | Documented as available on all plans by [API Shield mTLS](https://developers.cloudflare.com/api-shield/security/mtls/). The [application services pricing table](https://www.cloudflare.com/plans/application-services/) lists Mutual TLS as not included on Free, Pro, and Business. **Unverified which page is current.** | Conflicting public pages |
| Bring your own CA for zone mTLS | Enterprise only | [BYOCA](https://developers.cloudflare.com/ssl/client-certificates/byo-ca/) |
| Transform Rules, including request-header rules | All plans. Free allows 10 active Transform Rules. Setup A uses 5. | [Transform Rules availability](https://developers.cloudflare.com/rules/transform/) |
| `cf.tls_client_auth.cert_rfc9440` and `cert_chain_rfc9440` | Populated whenever a client certificate is presented, regardless of verification | [cert_rfc9440](https://developers.cloudflare.com/ruleset-engine/rules-language/fields/reference/cf.tls_client_auth.cert_rfc9440/), [cert_chain_rfc9440](https://developers.cloudflare.com/ruleset-engine/rules-language/fields/reference/cf.tls_client_auth.cert_chain_rfc9440/) |
| Cloudflare Tunnel published applications | No paid Access plan required | [Published applications](https://developers.cloudflare.com/cloudflare-one/connections/connect-networks/routing-to-tunnel/) |
| WebSockets | All plans | [WebSockets](https://developers.cloudflare.com/network/websockets/) |

**Unverified until a live hostname test:**

- Whether enabling zone mTLS still completes the handshake when the vehicle presents a Tesla-issued certificate that Cloudflare marks unverified
- Whether a Tesla vehicle accepts Cloudflare's edge certificate
- Whether `cert_rfc9440` is populated on a Free or Pro zone for a certificate Cloudflare did not issue

Run `scripts/check-client-cert-forwarding.sh telemetry.example.com` after deploy. The script presents a synthetic certificate. If `/status` reports `client-cert forwarded`, setup A or B is delivering the leaf.

## Cloudflare setup B · Zero Trust Access mTLS

Use this when setup A cannot forward a usable client certificate, or when Cloudflare should reject non-Tesla clients before the tunnel.

1. Create a Zero Trust organization.
2. Upload Tesla's vehicle CA chain as an Access mTLS CA and associate it with the telemetry hostname. If an intermediate signs the vehicle certificate, upload the intermediate and the root. See [Access Mutual TLS](https://developers.cloudflare.com/cloudflare-one/access-controls/service-credentials/mutual-tls-authentication/). The vendored production bundle is `src/Tesla.Telemetry.Server/Ca/prod_ca.crt`.
3. Create a self-hosted Access application for the hostname.
4. Add a Service Auth policy with a Valid Certificate rule.
5. Turn on client certificate forwarding for the hostname so Cloudflare sends `Cf-Client-Cert-Der-Base64`. Access forwarding is documented as available only on accounts with Cloudflare Access. See [Forward certificate to server](https://developers.cloudflare.com/ssl/client-certificates/forward-a-client-certificate/).
6. Keep the Transform Rule that injects `X-Tesla-Telemetry-Proxy-Secret`. RFC 9440 Transform Rules can still be used if those fields are populated.
7. The origin still validates the Tesla chain and VIN match.

### Setup B plan requirements

| Feature | Plan | Source |
|---|---|---|
| Access mTLS | Access docs: Enterprise and pay-as-you-go, not Free. Zero Trust pricing table: mTLS authentication is not included on Free or pay-as-you-go, only Contract. Pay-as-you-go is listed at $7/user/month. **Unverified whether pay-as-you-go can upload a custom Access mTLS CA.** | [Access mTLS](https://developers.cloudflare.com/cloudflare-one/access-controls/service-credentials/mutual-tls-authentication/), [Zero Trust pricing](https://www.cloudflare.com/plans/zero-trust-services/) |
| Service Auth + Valid Certificate | Access policy feature | [Access policies](https://developers.cloudflare.com/cloudflare-one/access-controls/policies/) |
| `Cf-Client-Cert-Der-Base64` forwarding | Accounts with Cloudflare Access | [Forward certificate to server](https://developers.cloudflare.com/ssl/client-certificates/forward-a-client-certificate/) |

If setup B rejects the synthetic self-test certificate at the edge, that is expected: the synthetic certificate is not issued by Tesla. Re-run the check with a real vehicle or confirm forwarding from Cloudflare logs.

## TunnelPayload fallback

`TunnelPayload` is weaker than the reference server. Anyone who can reach the origin can claim any allow-listed VIN. Use it only when the deployed hostname cannot forward a client certificate. Bind privately, require the shared secret, and keep the VIN allow-list non-empty. Fallback identity comes from the FlatBuffers envelope `DeviceId` when the protobuf `vin` is empty.

## Raw frame capture

Set `TESLA_TELEMETRY_RAW_CAPTURE_DIR` (or `RawCaptureDirectory`) to append every received binary WebSocket frame to `raw-frames.jsonl`. Each line is `received_at` plus `frame_base64`. Capture is off unless that directory is set.

## Vehicle configuration

`fleet_telemetry_config` still needs the CA chain the car should trust for the telemetry hostname. For a Cloudflare hostname that is Cloudflare's edge certificate chain, not Tesla's vehicle CA. Live vehicle streaming through Cloudflare is **untested**.

## Docker Compose

See [samples/Tesla.Telemetry.Server.Host/README.md](../samples/Tesla.Telemetry.Server.Host/README.md).
