# Security Policy

## Reporting a Vulnerability

Please **do not** open public issues for security vulnerabilities, credential leaks, or private-key exposure.

Report vulnerabilities privately through the repository security advisory flow.

Include:

- Affected package(s) and version or commit SHA
- Minimal reproduction steps (scrubbed of real credentials and paths)
- Expected security invariant vs observed behavior

## Core Security Boundaries

1. **Zero secrets in source:** Client secrets, refresh tokens, and private keys are supplied by the host. Tesla.NET never ships credentials.
2. **Token stores:** `FileTokenStore` writes owner-only Unix permissions. Callers must not log token values.
3. **Telemetry signing keys:** `Tesla.Telemetry` loads PEM keys supplied by the host. Private keys must never be hosted at the well-known public-key URL.
4. **Fail closed:** Missing tokens, invalid VINs, and unsigned telemetry configs throw rather than sending anonymous or unsigned requests.
