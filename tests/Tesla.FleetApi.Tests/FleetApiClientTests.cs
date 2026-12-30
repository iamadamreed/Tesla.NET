using System.Net;
using System.Text.Json;
using Tesla.Abstractions.Errors;
using Tesla.Abstractions.Identifiers;
using Tesla.Auth;
using Tesla.FleetApi;
using Tesla.FleetApi.Models;
using Tesla.Testing;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace Tesla.FleetApi.Tests;

public sealed class FleetApiClientTests
{
    private static readonly Vin SampleVin = new("5YJ3E1EA0KF000001");

    [Test]
    public async Task ListVehicles_Reads_Recorded_Fixture()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.OK, RecordedFixtures.VehicleListJson);
        FleetApiClient client = CreateClient(handler);

        IReadOnlyList<VehicleSummary> vehicles = await client.ListVehiclesAsync().ConfigureAwait(false);
        await Assert.That(vehicles.Count).IsEqualTo(1);
        await Assert.That(vehicles[0].Vin).IsEqualTo(SampleVin.Value);
        await Assert.That(vehicles[0].DisplayName).IsEqualTo("Roadster");
        await Assert.That(handler.Requests[0].Headers.Authorization!.Parameter).IsEqualTo("user-access-token");
    }

    [Test]
    public async Task Status_408_Maps_To_VehicleUnavailable()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.RequestTimeout, RecordedFixtures.VehicleAsleepJson);
        FleetApiClient client = CreateClient(handler);
        await Assert.That(async () => await client.GetFleetTelemetryConfigAsync(SampleVin).ConfigureAwait(false))
            .Throws<TeslaVehicleUnavailableException>();
    }

    [Test]
    public async Task Status_412_Maps_To_PreconditionFailed()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.PreconditionFailed, RecordedFixtures.UnregisteredPartnerJson);
        FleetApiClient client = CreateClient(handler);
        await Assert.That(async () => await client.ListVehiclesAsync().ConfigureAwait(false))
            .Throws<TeslaPreconditionFailedException>();
    }

    [Test]
    public async Task Status_421_Maps_To_IncorrectRegion()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson((HttpStatusCode)421, RecordedFixtures.IncorrectRegionJson);
        FleetApiClient client = CreateClient(handler);
        await Assert.That(async () => await client.ListVehiclesAsync().ConfigureAwait(false))
            .Throws<TeslaIncorrectRegionException>();
    }

    [Test]
    public async Task Status_429_Maps_To_RateLimited_And_Reads_RetryAfter()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .Enqueue(_ =>
            {
                HttpResponseMessage response = new(HttpStatusCode.TooManyRequests)
                {
                    Content = new StringContent(RecordedFixtures.RateLimitedJson),
                };
                response.Headers.TryAddWithoutValidation("Retry-After", "12");
                response.Headers.TryAddWithoutValidation("RateLimit-Remaining", "0");
                return response;
            });

        FleetApiClient client = CreateClient(handler);
        TeslaRateLimitException? thrown = null;
        try
        {
            await client.ListVehiclesAsync().ConfigureAwait(false);
        }
        catch (TeslaRateLimitException ex)
        {
            thrown = ex;
        }

        await Assert.That(thrown).IsNotNull();
        await Assert.That(thrown!.RetryAfter).IsEqualTo(TimeSpan.FromSeconds(12));
        await Assert.That(thrown.RateLimitRemaining).IsEqualTo(0);
        await Assert.That(thrown.IsTransient).IsTrue();
    }

    [Test]
    public async Task Partner_Register_Posts_Domain()
    {
        FakeHttpMessageHandler handler = new();
        handler.Enqueue(_ =>
        {
            string body = handler.RequestBodies[^1];
            if (!body.Contains("example.com", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.BadRequest);
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"response":{}}"""),
            };
        });

        FleetApiClient client = CreateClient(handler);
        await client.RegisterPartnerAsync("example.com").ConfigureAwait(false);
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).IsEqualTo("/api/1/partner_accounts");
    }

    [Test]
    public async Task Partner_Public_Key_Reads_Domain_Query()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.OK, """{"response":{"public_key":"-----BEGIN PUBLIC KEY-----","account_name":"Example"}}""");
        FleetApiClient client = CreateClient(handler);

        PartnerPublicKeyResponse key = await client.GetPartnerPublicKeyAsync("example.com").ConfigureAwait(false);
        await Assert.That(key.PublicKey).Contains("BEGIN PUBLIC KEY");
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("domain=example.com");
    }

    [Test]
    public async Task Telemetry_Config_Get_Delete_And_Errors()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.OK, """{"response":{"synced":true,"limit_reached":false}}""")
            .EnqueueJson(HttpStatusCode.OK, """{"response":{}}""")
            .EnqueueJson(HttpStatusCode.OK, """{"response":[{"name":"config_error","error":"missing key","vin":"5YJ3E1EA0KF000001"}]}""")
            .EnqueueJson(HttpStatusCode.OK, """{"response":[{"name":"partner_error","error":"delivery failed"}]}""");
        FleetApiClient client = CreateClient(handler);

        FleetTelemetryConfigGetResponse config = await client.GetFleetTelemetryConfigAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(config.Synced).IsTrue();

        await client.DeleteFleetTelemetryConfigAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(handler.Requests[1].Method).IsEqualTo(HttpMethod.Delete);

        IReadOnlyList<FleetTelemetryError> vehicleErrors = await client.GetFleetTelemetryErrorsAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(vehicleErrors.Count).IsEqualTo(1);
        await Assert.That(vehicleErrors[0].Name).IsEqualTo("config_error");

        IReadOnlyList<FleetTelemetryError> partnerErrors = await client.GetPartnerFleetTelemetryErrorsAsync().ConfigureAwait(false);
        await Assert.That(partnerErrors.Count).IsEqualTo(1);
        await Assert.That(handler.Requests[3].RequestUri!.AbsolutePath).IsEqualTo("/api/1/partner_accounts/fleet_telemetry_errors");
    }

    [Test]
    public async Task Signed_Jws_Config_Posts_Token()
    {
        FakeHttpMessageHandler handler = new();
        handler.Enqueue(_ =>
        {
            string body = handler.RequestBodies[^1];
            if (!body.Contains("signed-token", StringComparison.Ordinal) ||
                !body.Contains(SampleVin.Value, StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.BadRequest);
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"response":{"updated_vehicles":true}}"""),
            };
        });

        FleetApiClient client = CreateClient(handler);
        FleetTelemetryConfigCreateResponse result = await client.CreateFleetTelemetryConfigJwsAsync(
            new FleetTelemetryConfigJwsRequest
            {
                Vins = [SampleVin.Value],
                Token = "signed-token",
            }).ConfigureAwait(false);
        await Assert.That(result.UpdatedVehicles).IsTrue();
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).IsEqualTo("/api/1/vehicles/fleet_telemetry_config_jws");
    }

    [Test]
    public async Task Unsigned_Config_Posts_Vins_And_Config()
    {
        FakeHttpMessageHandler handler = new();
        handler.Enqueue(_ =>
        {
            string body = handler.RequestBodies[^1];
            if (!body.Contains("telemetry.example.com", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.BadRequest);
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"response":{"updated_vehicles":false}}"""),
            };
        });

        using JsonDocument document = JsonDocument.Parse("""{"hostname":"telemetry.example.com","port":443,"ca":"ca","fields":{}}""");
        FleetApiClient client = CreateClient(handler);
        FleetTelemetryConfigCreateResponse result = await client.CreateFleetTelemetryConfigAsync(
            new FleetTelemetryConfigCreateRequest
            {
                Vins = [SampleVin.Value],
                Config = document.RootElement.Clone(),
            }).ConfigureAwait(false);
        await Assert.That(result.UpdatedVehicles).IsFalse();
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).IsEqualTo("/api/1/vehicles/fleet_telemetry_config");
    }

    private static FleetApiClient CreateClient(FakeHttpMessageHandler handler) =>
        new(
            new HttpClient(handler),
            new StaticAccessTokenProvider("user-access-token"),
            new FleetApiOptions());
}
