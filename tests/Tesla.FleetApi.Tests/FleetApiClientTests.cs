using System.Net;
using System.Security.Cryptography;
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
        await Assert.That(vehicles[0].UserId).IsEqualTo(3003);
        await Assert.That(vehicles[0].IdS).IsEqualTo("1001");
        await Assert.That(vehicles[0].CalendarEnabled).IsTrue();
        await Assert.That(vehicles[0].OptionCodes).IsEqualTo("ADPX2,RENA");
        await Assert.That(vehicles[0].Tokens).IsNotNull();
        await Assert.That(vehicles[0].Tokens!.Count).IsEqualTo(2);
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
    public async Task Partner_Public_Key_Reads_Live_Hex_And_Name()
    {
        (string hex, string pem) = CreatePartnerKeyPair();
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.OK, "{\"response\":{\"public_key\":\"" + hex + "\",\"name\":\"Example App\"}}");
        FleetApiClient client = CreateClient(handler);

        PartnerPublicKeyResponse key = await client.GetPartnerPublicKeyAsync("example.com").ConfigureAwait(false);
        await Assert.That(key.PublicKey).IsEqualTo(hex);
        await Assert.That(key.Name).IsEqualTo("Example App");
        await Assert.That(key.ToSubjectPublicKeyInfoPem()).IsEqualTo(pem);
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("domain=example.com");
    }

    [Test]
    public async Task Partner_Public_Key_Helper_Rejects_Invalid_Hex()
    {
        await Assert.That(() => TeslaPartnerPublicKey.ToSubjectPublicKeyInfoPem("abcd"))
            .Throws<TeslaException>();
    }

    [Test]
    public async Task Telemetry_Config_Get_Reads_Live_Null_Config()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.OK, """{"response":{"synced":true,"config":null,"limit_reached":false,"key_paired":false}}""");
        FleetApiClient client = CreateClient(handler);

        FleetTelemetryConfigGetResponse config = await client.GetFleetTelemetryConfigAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(config.Synced).IsTrue();
        await Assert.That(config.LimitReached).IsFalse();
        await Assert.That(config.KeyPaired).IsFalse();
        await Assert.That(config.Config is null || config.Config.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined).IsTrue();
    }

    [Test]
    public async Task Telemetry_Config_Get_Delete_And_Errors()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.OK, """{"response":{"synced":true,"config":null,"limit_reached":false,"key_paired":false}}""")
            .EnqueueJson(HttpStatusCode.OK, """{"response":{}}""")
            .EnqueueJson(HttpStatusCode.OK, """{"response":{"fleet_telemetry_errors":[]}}""")
            .EnqueueJson(HttpStatusCode.OK, """{"response":{"fleet_telemetry_errors":[]}}""");
        FleetApiClient client = CreateClient(handler);

        FleetTelemetryConfigGetResponse config = await client.GetFleetTelemetryConfigAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(config.Synced).IsTrue();
        await Assert.That(config.KeyPaired).IsFalse();

        await client.DeleteFleetTelemetryConfigAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(handler.Requests[1].Method).IsEqualTo(HttpMethod.Delete);

        IReadOnlyList<FleetTelemetryError> vehicleErrors = await client.GetFleetTelemetryErrorsAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(vehicleErrors.Count).IsEqualTo(0);

        IReadOnlyList<FleetTelemetryError> partnerErrors = await client.GetPartnerFleetTelemetryErrorsAsync().ConfigureAwait(false);
        await Assert.That(partnerErrors.Count).IsEqualTo(0);
        await Assert.That(handler.Requests[3].RequestUri!.AbsolutePath).IsEqualTo("/api/1/partner_accounts/fleet_telemetry_errors");
    }

    [Test]
    public async Task Telemetry_Errors_Read_Published_Fields()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(
                HttpStatusCode.OK,
                """{"response":{"fleet_telemetry_errors":[{"created_at":"2026-12-30T00:00:00Z","error_name":"config_error","hostname":"telemetry.example.com","port":443,"txID":"tx-1","name":"config_error","error":"missing key","vin":"5YJ3E1EA0KF000001"}]}}""");
        FleetApiClient client = CreateClient(handler);

        IReadOnlyList<FleetTelemetryError> errors = await client.GetFleetTelemetryErrorsAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(errors.Count).IsEqualTo(1);
        await Assert.That(errors[0].CreatedAt).IsEqualTo("2026-12-30T00:00:00Z");
        await Assert.That(errors[0].ErrorName).IsEqualTo("config_error");
        await Assert.That(errors[0].Hostname).IsEqualTo("telemetry.example.com");
        await Assert.That(errors[0].Port).IsEqualTo(443);
        await Assert.That(errors[0].TxID).IsEqualTo("tx-1");
        await Assert.That(errors[0].Name).IsEqualTo("config_error");
        await Assert.That(errors[0].Error).IsEqualTo("missing key");
        await Assert.That(errors[0].Vin).IsEqualTo(SampleVin.Value);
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

    private static (string Hex, string Pem) CreatePartnerKeyPair()
    {
        using ECDsa ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        ECParameters parameters = ecdsa.ExportParameters(includePrivateParameters: false);
        byte[] point = new byte[65];
        point[0] = 0x04;
        parameters.Q.X!.CopyTo(point, 1);
        parameters.Q.Y!.CopyTo(point, 33);
        return (Convert.ToHexString(point).ToLowerInvariant(), ecdsa.ExportSubjectPublicKeyInfoPem());
    }
}
