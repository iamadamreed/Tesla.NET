# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
# Libraries stay multi-targeted for NuGet. The .NET 10 SDK image cannot restore net11.0,
# so the container publish is limited to net10.0.
RUN dotnet publish samples/Tesla.Telemetry.Server.Host/Tesla.Telemetry.Server.Host.csproj \
    -c Release \
    -f net10.0 \
    -p:TargetFrameworks=net10.0 \
    -r linux-x64 \
    --self-contained false \
    -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
ENV TESLA_TELEMETRY_MODE=TunnelClientCert
ENV TESLA_TELEMETRY_LISTEN_ADDRESS=127.0.0.1
ENV TESLA_TELEMETRY_PORT=8080
ENV TESLA_TELEMETRY_JSONL_DIR=/data/jsonl
ENV TESLA_TELEMETRY_SQLITE_PATH=/data/db/telemetry.db
EXPOSE 8080
ENTRYPOINT ["dotnet", "Tesla.Telemetry.Server.Host.dll"]
