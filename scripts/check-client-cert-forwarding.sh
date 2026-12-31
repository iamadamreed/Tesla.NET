#!/usr/bin/env bash
set -euo pipefail

# Checks whether a deployed hostname forwards a client certificate to the origin.
# Usage:
#   TESLA_TELEMETRY_SHARED_SECRET=... ./scripts/check-client-cert-forwarding.sh telemetry.example.com
#
# The script presents a synthetic client certificate. A Tesla vehicle certificate is not required.
# If /status reports that Client-Cert was forwarded, setup A or B is delivering the leaf.
# If the handshake fails or the header is missing, stay on TunnelPayload until forwarding works.

HOST="${1:-}"
if [[ -z "$HOST" ]]; then
  echo "usage: $0 <hostname>" >&2
  exit 2
fi

SECRET="${TESLA_TELEMETRY_SHARED_SECRET:-}"
HEADER_NAME="${TESLA_TELEMETRY_SHARED_SECRET_HEADER:-X-Tesla-Telemetry-Proxy-Secret}"
WORKDIR="$(mktemp -d)"
trap 'rm -rf "$WORKDIR"' EXIT

openssl req -x509 -newkey rsa:2048 -nodes -days 1 \
  -subj "/CN=5YJ3E1EA0KF000001" \
  -keyout "$WORKDIR/client.key" \
  -out "$WORKDIR/client.crt" >/dev/null 2>&1

echo "Connecting to https://${HOST}/status with a synthetic client certificate..."
set +e
BODY="$(curl -sS --max-time 20 \
  --cert "$WORKDIR/client.crt" --key "$WORKDIR/client.key" \
  -H "${HEADER_NAME}: ${SECRET}" \
  "https://${HOST}/status")"
STATUS=$?
set -e

if [[ $STATUS -ne 0 ]]; then
  echo "Handshake or HTTP request failed (curl exit ${STATUS})."
  echo "If Cloudflare rejected the synthetic certificate, setup B may be enforcing Access mTLS."
  echo "Use TunnelPayload only if Client-Cert cannot be forwarded on this plan."
  exit 1
fi

echo "Response: ${BODY}"
if [[ "$BODY" == *"client-cert forwarded"* ]]; then
  echo "Client-Cert reached the origin. TunnelClientCert can be used."
  exit 0
fi

echo "The origin did not see a forwarded client certificate."
echo "Keep TunnelClientCert disabled or enable AllowTunnelPayloadFallback until forwarding works."
exit 1
