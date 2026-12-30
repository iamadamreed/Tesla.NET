// Tesla.Sample.Cli — local, credential-free sample that:
//   1. Registers Tesla.NET with AddTesla().
//   2. Prints a recorded vehicle list through IFleetApiClient.
//   3. Builds a Fleet Telemetry configuration and signs it as a Tesla.SS256 JWS.
//   4. Posts the signed JWS to a fake Fleet API handler.
//
// This sample does not call Tesla, wake a vehicle, or require API keys.
// Run with: dotnet run --project samples/Tesla.Sample.Cli

using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Tesla.Abstractions.Auth;
using Tesla.Abstractions.Safety;
using Tesla.Auth;
using Tesla.Extensions.DependencyInjection;
using Tesla.FleetApi;
using Tesla.FleetApi.Models;
using Tesla.Telemetry;
using Tesla.Testing;
using Telemetry.VehicleData;

FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
    .EnqueueJson(HttpStatusCode.OK, RecordedFixtures.VehicleListJson)
    .EnqueueJson(HttpStatusCode.OK, """{"response":{"updated_vehicles":true}}""");

ServiceCollection services = new();
services.AddTesla(static options =>
{
    options.Auth.ClientId = "sample-client-id";
    options.Auth.ClientSecret = "sample-client-secret";
    options.Region = Tesla.Abstractions.Regions.TeslaRegion.NorthAmerica;
});
services.AddSingleton<IAccessTokenProvider>(new StaticAccessTokenProvider("sample-access-token"));
services.AddHttpClient("Tesla.FleetApi")
    .ConfigurePrimaryHttpMessageHandler(() => handler);

ServiceProvider provider = services.BuildServiceProvider();
await using ConfiguredAsyncDisposable _ = provider.ConfigureAwait(false);
IFleetApiClient fleetApi = provider.GetRequiredService<IFleetApiClient>();

Console.WriteLine("Tesla.NET sample (recorded fixtures, no live Tesla calls)");
Console.WriteLine(TeslaSafety.VehicleDataPollingWarning);
Console.WriteLine();

IReadOnlyList<VehicleSummary> vehicles = await fleetApi.ListVehiclesAsync().ConfigureAwait(false);
Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Vehicles: {vehicles.Count}"));
foreach (VehicleSummary vehicle in vehicles)
{
    Console.WriteLine(string.Create(
        CultureInfo.InvariantCulture,
        $"- {vehicle.DisplayName} vin={vehicle.Vin} state={vehicle.State}"));
}

FleetTelemetryConfig config = new FleetTelemetryConfigBuilder()
    .WithHostname("telemetry.example.com")
    .WithPort(443)
    .WithCertificateAuthority("-----BEGIN CERTIFICATE-----\nSAMPLE\n-----END CERTIFICATE-----")
    .WithDeliveryPolicy("latest")
    .WithPreferTyped(true)
    .AddField(Field.Soc, new FleetTelemetryFieldOptions { IntervalSeconds = 60, MinimumDelta = 0.5 })
    .AddField(Field.VehicleSpeed, 10)
    .AddField(Field.Location, new FleetTelemetryFieldOptions { IntervalSeconds = 30, MinimumDelta = 10 })
    .Build();

using PemVehiclePrivateKey key = PemVehiclePrivateKey.Create();
string jws = FleetTelemetryJwsSigner.SignForFleet(key, config);
FleetTelemetryConfigCreateResponse signed = await fleetApi.CreateFleetTelemetryConfigJwsAsync(
    new FleetTelemetryConfigJwsRequest
    {
        Vins = [vehicles[0].Vin!],
        Token = jws,
    }).ConfigureAwait(false);

Console.WriteLine();
Console.WriteLine("Fleet Telemetry config:");
Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"  host={config.Hostname}:{config.Port}"));
Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"  fields={string.Join(", ", config.Fields.Keys)}"));
Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"  signed_jws_parts={jws.Split('.').Length}"));
Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"  updated_vehicles={signed.UpdatedVehicles}"));
Console.WriteLine("Read-only scopes: " + TeslaScopes.Join(TeslaScopes.ReadOnly));
