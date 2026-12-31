# 09 · Developer Tooling & Best Practices

- **Solution & targets:** `Tesla.slnx` multi-targeting `net10.0;net11.0` with `UseArtifactsOutput=true`, `Nullable=enable`, `TreatWarningsAsErrors=true`, `AnalysisLevel=10.0-recommended`, and Central Package Management.
- **Serialization:** `[JsonSerializable]` source-generated `System.Text.Json` contexts. Reflection serialization is disabled in libraries.
- **Time:** Inject `TimeProvider`. Tests use `FakeTimeProvider`.
- **Testing:** TUnit on Microsoft.Testing.Platform. HTTP tests use `FakeHttpMessageHandler` and recorded fixtures. Telemetry receiver tests use synthetic certificates. No live Tesla credentials are required. CI also builds `samples/Tesla.Telemetry.Server.Host/Dockerfile`.
- **Packaging:** MinVer, SourceLink, `.snupkg`. Do not publish packages unless a release is explicitly requested.
