# Tesla.Telemetry.Server.Host

Self-contained Docker Compose stack for an Ubuntu 22.04 host that already runs Docker 29 and Compose v2. The stack publishes no host ports and does not assume any other service on the machine.

## What this starts

- `tesla-telemetry`: the receiver in `TunnelClientCert` mode, listening on the private compose network
- `cloudflared`: a remotely-managed Cloudflare Tunnel using `TUNNEL_TOKEN` from `.env`
- JSON Lines output on the existing named volume `telemetry-jsonl` mounted at `/data/jsonl`
- SQLite at `/data/db/telemetry.db` on the named volume `telemetry-db`

The JSON Lines volume name and mount stay `telemetry-jsonl:/data/jsonl`, so an existing deployment keeps its captured JSONL and raw frames. SQLite uses a separate volume so a rebuild does not hide that history. To persist on the host instead, replace the named volumes with bind mounts such as `./jsonl:/data/jsonl` and `./db:/data/db`. JSON Lines and SQLite can be disabled independently with `TESLA_TELEMETRY_JSONL_ENABLED=false` or `TESLA_TELEMETRY_SQLITE_ENABLED=false`.

### Upgrade an existing Compose deployment

Leave `telemetry-jsonl:/data/jsonl` unchanged. Pull this revision and run `docker compose up -d --build`. Compose creates the new `telemetry-db` volume and mounts it at `/data/db`. Existing JSONL and raw frames remain visible under `/data/jsonl`. Backfill SQLite with the import command below.

## Deploy

1. Copy `.env.example` to `.env`.
2. Create a remotely-managed Cloudflare Tunnel and paste its token into `TUNNEL_TOKEN`. The official `cloudflared` image reads `TUNNEL_TOKEN` from the environment.
3. Set `TESLA_TELEMETRY_SHARED_SECRET` to a long random value. Use the same value in the Cloudflare Transform Rule that sets `X-Tesla-Telemetry-Proxy-Secret`.
4. In the Cloudflare dashboard, add a published-application route for the telemetry hostname to `http://tesla-telemetry:8080`. Use `http://`, not `ws://`. Cloudflare Tunnel upgrades WebSockets on an HTTP origin.
5. Configure Cloudflare using setup A or B in [docs/07-telemetry-server.md](../../docs/07-telemetry-server.md).
6. From this directory:

```bash
docker compose up -d --build
```

The receiver binds `0.0.0.0` only inside the compose network. No host ports are published, so only `cloudflared` on that network can reach it. The Dockerfile builds with the .NET 10 SDK image and publishes `net10.0` only; the libraries remain multi-targeted for NuGet.

7. After the hostname is live, check certificate forwarding:

```bash
TESLA_TELEMETRY_SHARED_SECRET='replace-me' ../../scripts/check-client-cert-forwarding.sh telemetry.example.com
```

## Local run without Docker

```bash
export TESLA_TELEMETRY_SHARED_SECRET='replace-me'
dotnet run --project samples/Tesla.Telemetry.Server.Host -f net10.0
```

The default bind is `127.0.0.1:8080`.

Set `TESLA_TELEMETRY_ALLOW_PAYLOAD_FALLBACK=true` only when the tunnel cannot forward a client certificate. In that mode the receiver binds VIN from the FlatBuffers envelope `DeviceId` when the protobuf `vin` is empty, and still enforces `TESLA_TELEMETRY_ALLOWED_VINS`.

Set `TESLA_TELEMETRY_RAW_CAPTURE_DIR` to a writable directory to record each received binary frame as JSON Lines (`received_at`, `frame_base64`). Leave it unset unless you are collecting fixtures.

SQLite persistence is enabled by default at `TESLA_TELEMETRY_SQLITE_PATH` (`telemetry.db` locally, `/data/db/telemetry.db` in Compose). The receiver creates the database directory if it is missing. See [docs/07-telemetry-server.md](../../docs/07-telemetry-server.md) for schema, import, and example queries.

Backfill SQLite from existing JSON Lines files:

```bash
dotnet run --project samples/Tesla.Telemetry.Server.Host -f net10.0 -- import \
  --db telemetry.db \
  --jsonl jsonl/telemetry.jsonl
```
