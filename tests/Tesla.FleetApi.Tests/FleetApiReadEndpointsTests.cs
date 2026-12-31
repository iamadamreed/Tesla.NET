using System.Net;
using System.Text;
using Tesla.Abstractions.Errors;
using Tesla.Abstractions.Identifiers;
using Tesla.Abstractions.Regions;
using Tesla.Auth;
using Tesla.FleetApi;
using Tesla.FleetApi.Models;
using Tesla.Testing;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace Tesla.FleetApi.Tests;

public sealed class FleetApiReadEndpointsTests
{
    private static readonly Vin SampleVin = new("5YJ3E1EA0KF000001");

    [Test]
    public async Task User_Me_Reads_Fixture_And_Unknown_Fields()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.UserMeJson);
        UserMeResponse me = await client.GetUserMeAsync().ConfigureAwait(false);
        await Assert.That(me.Email).IsEqualTo("owner@example.com");
        await Assert.That(me.FullName).IsEqualTo("Example Owner");
        await Assert.That(me.ExtensionData).IsNotNull();
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).IsEqualTo("/api/1/users/me");
    }

    [Test]
    public async Task User_Orders_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.UserOrdersJson);
        IReadOnlyList<UserOrder> orders = await client.GetUserOrdersAsync().ConfigureAwait(false);
        await Assert.That(orders.Count).IsEqualTo(1);
        await Assert.That(orders[0].OrderId).IsEqualTo("RN123456789");
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).IsEqualTo("/api/1/users/orders");
    }

    [Test]
    public async Task User_Region_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.UserRegionJson);
        UserRegionResponse region = await client.GetUserRegionAsync().ConfigureAwait(false);
        await Assert.That(region.Region).IsEqualTo("eu");
        await Assert.That(region.FleetApiBaseUrl).IsEqualTo(TeslaEndpoints.EuropeBaseUrl);
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).IsEqualTo("/api/1/users/region");
    }

    [Test]
    public async Task User_Feature_Config_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.FeatureConfigJson);
        FeatureConfigResponse config = await client.GetUserFeatureConfigAsync().ConfigureAwait(false);
        await Assert.That(config.Signaling!.Enabled).IsTrue();
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).IsEqualTo("/api/1/users/feature_config");
    }

    [Test]
    public async Task Get_Vehicle_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.VehicleJson);
        VehicleSummary vehicle = await client.GetVehicleAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(vehicle.Vin).IsEqualTo(SampleVin.Value);
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).IsEqualTo("/api/1/vehicles/" + SampleVin.Value);
    }

    [Test]
    public async Task Vehicle_Data_Sends_Endpoints_Filter_And_Does_Not_Wake()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.VehicleDataJson);
        VehicleDataResponse data = await client.GetVehicleDataAsync(
            SampleVin,
            new VehicleDataQuery { Endpoints = ["charge_state", "location_data"] }).ConfigureAwait(false);
        await Assert.That(data.ChargeState!.BatteryLevel).IsEqualTo(72);
        await Assert.That(data.DriveState!.ShiftState).IsEqualTo("P");
        await Assert.That(handler.Requests[0].Method).IsEqualTo(HttpMethod.Get);
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("endpoints=charge_state%3Blocation_data");
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath.Contains("wake_up", StringComparison.Ordinal)).IsFalse();
    }

    [Test]
    public async Task Vehicle_Data_Cached_Reads_Subset_Without_Drive_State()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.VehicleDataCachedJson);
        VehicleDataResponse data = await client.GetVehicleDataCachedAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(data.ChargeState!.BatteryLevel).IsEqualTo(68);
        await Assert.That(data.DriveState).IsNull();
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).Contains("vehicle_data_cached");
    }

    [Test]
    public async Task Mobile_Enabled_Reads_Boolean_Response()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.MobileEnabledJson);
        bool enabled = await client.GetMobileEnabledAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(enabled).IsTrue();
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).Contains("mobile_enabled");
    }

    [Test]
    public async Task Nearby_Charging_Sites_Sends_Optional_Query()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.NearbyChargingSitesJson);
        NearbyChargingSitesResponse sites = await client.GetNearbyChargingSitesAsync(
            SampleVin,
            new NearbyChargingSitesQuery { Count = 5, Radius = 10, Detail = true }).ConfigureAwait(false);
        await Assert.That(sites.Superchargers![0].Name).IsEqualTo("Example Supercharger");
        await Assert.That(sites.Superchargers[0].Location!.Longitude).IsEqualTo(-97.74);
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("count=5");
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("detail=true");
    }

    [Test]
    public async Task Release_Notes_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.ReleaseNotesJson);
        ReleaseNotesResponse notes = await client.GetReleaseNotesAsync(SampleVin, new ReleaseNotesQuery { Staged = true }).ConfigureAwait(false);
        await Assert.That(notes.DeployedVersion).IsEqualTo("2026.44.1");
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("staged=true");
    }

    [Test]
    public async Task Service_Data_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.ServiceDataJson);
        ServiceDataResponse data = await client.GetServiceDataAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(data.ServiceStatus).IsEqualTo("none");
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).Contains("service_data");
    }

    [Test]
    public async Task Drivers_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.DriversJson);
        IReadOnlyList<VehicleDriver> drivers = await client.GetDriversAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(drivers[0].DriverFirstName).IsEqualTo("Alex");
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).Contains("/drivers");
    }

    [Test]
    public async Task Fleet_Status_Posts_Vins()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.OK, ReadEndpointFixtures.FleetStatusJson);
        FleetApiClient client = CreateClient(handler);
        FleetStatusResponse status = await client.GetFleetStatusAsync([SampleVin.Value]).ConfigureAwait(false);
        await Assert.That(status.VehicleInfo![SampleVin.Value].FirmwareVersion).IsEqualTo("2026.44.1");
        await Assert.That(handler.Requests[0].Method).IsEqualTo(HttpMethod.Post);
        await Assert.That(handler.RequestBodies[0]).Contains(SampleVin.Value);
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).IsEqualTo("/api/1/vehicles/fleet_status");
    }

    [Test]
    public async Task Recent_Alerts_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.RecentAlertsJson);
        RecentAlertsResponse alerts = await client.GetRecentAlertsAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(alerts.RecentAlerts![0].Name).IsEqualTo("GTW_w123");
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).Contains("recent_alerts");
    }

    [Test]
    public async Task Service_History_Reads_Paging_Metadata()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.ServiceHistoryJson);
        ServiceHistoryResponse history = await client.GetServiceHistoryAsync(
            SampleVin,
            new ServiceHistoryQuery { Page = 1, PerPage = 20 }).ConfigureAwait(false);
        await Assert.That(history.ServiceVisits![0].ServiceVisitId).IsEqualTo("SV100");
        await Assert.That(history.Pagination!.Next).IsNull();
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("per_page=20");
    }

    [Test]
    public async Task Service_History_Visit_Reads_Cost()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.ServiceVisitJson);
        ServiceVisitDetail visit = await client.GetServiceHistoryVisitAsync(SampleVin, "SV100").ConfigureAwait(false);
        await Assert.That(visit.Cost!.Total).IsEqualTo(43.3m);
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).Contains("/service_history/SV100");
    }

    [Test]
    public async Task Invitations_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.InvitationsJson);
        InvitationsResponse invites = await client.GetInvitationsAsync(SampleVin, new InvitationsQuery { Page = 1, PerPage = 25 }).ConfigureAwait(false);
        await Assert.That(invites.Invitations![0].Id).IsEqualTo("inv-1");
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("per_page=25");
    }

    [Test]
    public async Task Data_Reports_Reads_Empty_List()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.DataReportJson);
        DataReportListResponse reports = await client.GetDataReportsAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(reports.Requests!.Count).IsEqualTo(0);
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).Contains("data_report");
    }

    [Test]
    public async Task Specs_Reads_CamelCase_Battery_Fields()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.SpecsJson);
        VehicleSpecsResponse specs = await client.GetVehicleSpecsAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(specs.BatteryCapacityKwh).IsEqualTo(75.1);
        await Assert.That(specs.BatterySoH).IsEqualTo(98.2);
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).Contains("/specs");
    }

    [Test]
    public async Task Options_Sends_Vin_Query()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.OptionsJson);
        VehicleOptionsResponse options = await client.GetVehicleOptionsAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(options.Codes![0].Code).IsEqualTo("PPSW");
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("vin=" + SampleVin.Value);
    }

    [Test]
    public async Task Warranty_Sends_Vin_Query()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.WarrantyJson);
        WarrantyDetailsResponse warranty = await client.GetWarrantyDetailsAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(warranty.Coverages![0].Name).IsEqualTo("Battery");
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).IsEqualTo("/api/1/dx/warranty/details");
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("vin=" + SampleVin.Value);
    }

    [Test]
    public async Task Eligible_Subscriptions_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.SubscriptionsJson);
        EligibleSubscriptionsResponse result = await client.GetEligibleSubscriptionsAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(result.Subscriptions![0].Eligible).IsTrue();
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).Contains("subscriptions/eligibility");
    }

    [Test]
    public async Task Eligible_Upgrades_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.UpgradesJson);
        EligibleUpgradesResponse result = await client.GetEligibleUpgradesAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(result.Upgrades![0].Name).IsEqualTo("Acceleration Boost");
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).Contains("upgrades/eligibility");
    }

    [Test]
    public async Task Enterprise_Roles_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.EnterpriseRolesJson);
        EnterpriseRolesResponse roles = await client.GetEnterpriseRolesAsync(SampleVin).ConfigureAwait(false);
        await Assert.That(roles.Roles![0].Role).IsEqualTo("payer");
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).Contains("/roles");
    }

    [Test]
    public async Task Charging_History_Reads_Unwrapped_Data_And_Paging()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.ChargingHistoryJson);
        ChargingHistoryPage page = await client.GetChargingHistoryAsync(
            new ChargingHistoryQuery { Vin = SampleVin.Value, PageNo = 1, PageSize = 20 }).ConfigureAwait(false);
        await Assert.That(page.Events[0].SessionId).IsEqualTo("inv-9");
        await Assert.That(page.TotalResults).IsEqualTo(1);
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("pageNo=1");
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("pageSize=20");
    }

    [Test]
    public async Task Charging_Invoice_Returns_Pdf_Stream()
    {
        FakeHttpMessageHandler handler = new();
        handler.Enqueue(_ =>
        {
            HttpResponseMessage response = new(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(Encoding.ASCII.GetBytes("%PDF-1.4 fixture")),
            };
            response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
            return response;
        });
        FleetApiClient client = CreateClient(handler);
        Stream stream = await client.GetChargingInvoiceAsync("inv-9").ConfigureAwait(false);
        try
        {
            using StreamReader reader = new(stream, Encoding.ASCII, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
            string text = await reader.ReadToEndAsync().ConfigureAwait(false);
            await Assert.That(text.StartsWith("%PDF", StringComparison.Ordinal)).IsTrue();
            await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).IsEqualTo("/api/1/dx/charging/invoice/inv-9");
            await Assert.That(handler.Requests[0].Headers.Accept.ToString()).Contains("application/pdf");
        }
        finally
        {
            await stream.DisposeAsync().ConfigureAwait(false);
        }
    }

    [Test]
    public async Task Charging_Sessions_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.ChargingSessionsJson);
        ChargingSessionsResponse sessions = await client.GetChargingSessionsAsync(
            new ChargingSessionsQuery { Vin = SampleVin.Value, Limit = 10, Offset = 0 }).ConfigureAwait(false);
        await Assert.That(sessions.Sessions![0].EnergyKwh).IsEqualTo(22.5);
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("limit=10");
    }

    [Test]
    public async Task Products_Reads_Energy_Site()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.ProductsJson);
        IReadOnlyList<EnergyProduct> products = await client.GetProductsAsync().ConfigureAwait(false);
        await Assert.That(products[0].EnergySiteId).IsEqualTo(555);
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).IsEqualTo("/api/1/products");
    }

    [Test]
    public async Task Energy_Site_Info_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.SiteInfoJson);
        EnergySiteInfo info = await client.GetEnergySiteInfoAsync(555).ConfigureAwait(false);
        await Assert.That(info.SiteName).IsEqualTo("Example Home");
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).IsEqualTo("/api/1/energy_sites/555/site_info");
    }

    [Test]
    public async Task Energy_Live_Status_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.LiveStatusJson);
        EnergyLiveStatus status = await client.GetEnergyLiveStatusAsync(555).ConfigureAwait(false);
        await Assert.That(status.PercentageCharged).IsEqualTo(81.5);
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).Contains("live_status");
    }

    [Test]
    public async Task Energy_Site_Status_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.SiteStatusJson);
        EnergySiteStatus status = await client.GetEnergySiteStatusAsync(555).ConfigureAwait(false);
        await Assert.That(status.StormModeEnabled).IsFalse();
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).Contains("site_status");
    }

    [Test]
    public async Task Energy_Backup_Time_Remaining_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.BackupTimeRemainingJson);
        EnergyBackupTimeRemaining remaining = await client.GetEnergyBackupTimeRemainingAsync(555).ConfigureAwait(false);
        await Assert.That(remaining.TimeRemainingHours).IsEqualTo(12.5);
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).Contains("backup_time_remaining");
    }

    [Test]
    public async Task Energy_Charger_Live_Status_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.ChargerLiveStatusJson);
        EnergyChargerLiveStatus status = await client.GetEnergyChargerLiveStatusAsync(555).ConfigureAwait(false);
        await Assert.That(status.WallConnectorPower).IsEqualTo(7200);
        await Assert.That(status.WallBoxes![0].ChargerPowerWatts).IsEqualTo(3600);
    }

    [Test]
    public async Task Energy_Tariff_Rate_Reads_Fixture()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.TariffRateJson);
        EnergyTariffRate tariff = await client.GetEnergyTariffRateAsync(555).ConfigureAwait(false);
        await Assert.That(tariff.Currency).IsEqualTo("USD");
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).Contains("tariff_rate");
    }

    [Test]
    public async Task Energy_Calendar_History_Sends_Kind_And_Period()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.CalendarHistoryJson);
        EnergyCalendarHistoryResponse history = await client.GetEnergyCalendarHistoryAsync(
            555,
            new EnergyCalendarHistoryQuery
            {
                Kind = "energy",
                StartDate = "2026-12-01",
                EndDate = "2026-12-31",
                Period = "day",
                TimeZone = "America/Chicago",
            }).ConfigureAwait(false);
        await Assert.That(history.TimeSeries![0].SolarEnergyExported).IsEqualTo(15000);
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("kind=energy");
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("period=day");
    }

    [Test]
    public async Task Energy_Backup_History_Uses_Calendar_History()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.CalendarHistoryJson);
        EnergyCalendarHistoryResponse history = await client.GetEnergyCalendarHistoryAsync(
            555,
            new EnergyCalendarHistoryQuery { Kind = "backup", Period = "day" }).ConfigureAwait(false);
        await Assert.That(history.TimeSeries![0].Duration).IsEqualTo(3600);
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("kind=backup");
    }

    [Test]
    public async Task Energy_Telemetry_History_Reads_Charge_Kind()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.TelemetryHistoryJson);
        EnergyTelemetryHistoryResponse history = await client.GetEnergyTelemetryHistoryAsync(
            555,
            new EnergyTelemetryHistoryQuery { Kind = "charge", TimeZone = "UTC" }).ConfigureAwait(false);
        await Assert.That(history.TimeSeries![0].ChargeEnergyAdded).IsEqualTo(18000);
        await Assert.That(handler.Requests[0].RequestUri!.Query).Contains("kind=charge");
    }

    [Test]
    public async Task Partner_Error_Vins_Reads_Array_Response()
    {
        (FleetApiClient client, FakeHttpMessageHandler handler) = Arrange(ReadEndpointFixtures.ErrorVinsJson);
        IReadOnlyList<string> vins = await client.GetPartnerFleetTelemetryErrorVinsAsync().ConfigureAwait(false);
        await Assert.That(vins[0]).IsEqualTo(SampleVin.Value);
        await Assert.That(handler.Requests[0].RequestUri!.AbsolutePath).IsEqualTo("/api/1/partner_accounts/fleet_telemetry_error_vins");
    }

    [Test]
    public async Task Europe_Region_Uses_Regional_Base_Url()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.OK, ReadEndpointFixtures.UserMeJson);
        FleetApiClient client = new(
            new HttpClient(handler),
            new StaticAccessTokenProvider("user-access-token"),
            new FleetApiOptions { Region = TeslaRegion.Europe });
        await client.GetUserMeAsync().ConfigureAwait(false);
        await Assert.That(handler.Requests[0].RequestUri!.GetLeftPart(UriPartial.Authority)).IsEqualTo(TeslaEndpoints.EuropeBaseUrl);
    }

    [Test]
    public async Task Status_401_Maps_To_Unauthorized()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.Unauthorized, ReadEndpointFixtures.UnauthorizedJson);
        FleetApiClient client = CreateClient(handler);
        TeslaApiException? thrown = await CatchApiAsync(() => client.GetVehicleAsync(SampleVin)).ConfigureAwait(false);
        await Assert.That(thrown).IsNotNull();
        await Assert.That(thrown!.Code).IsEqualTo(TeslaErrorCode.Unauthorized);
    }

    [Test]
    public async Task Status_403_Maps_To_Forbidden()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.Forbidden, ReadEndpointFixtures.ForbiddenJson);
        FleetApiClient client = CreateClient(handler);
        TeslaApiException? thrown = await CatchApiAsync(() => client.GetVehicleAsync(SampleVin)).ConfigureAwait(false);
        await Assert.That(thrown).IsNotNull();
        await Assert.That(thrown!.Code).IsEqualTo(TeslaErrorCode.Forbidden);
    }

    [Test]
    public async Task Status_404_Maps_To_NotFound()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.NotFound, ReadEndpointFixtures.NotFoundJson);
        FleetApiClient client = CreateClient(handler);
        TeslaApiException? thrown = await CatchApiAsync(() => client.GetVehicleDataCachedAsync(SampleVin)).ConfigureAwait(false);
        await Assert.That(thrown).IsNotNull();
        await Assert.That(thrown!.Code).IsEqualTo(TeslaErrorCode.NotFound);
    }

    [Test]
    public async Task Vehicle_Data_408_Maps_To_VehicleUnavailable()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.RequestTimeout, RecordedFixtures.VehicleAsleepJson);
        FleetApiClient client = CreateClient(handler);
        await Assert.That(async () => await client.GetVehicleDataAsync(SampleVin).ConfigureAwait(false))
            .Throws<TeslaVehicleUnavailableException>();
    }

    [Test]
    public async Task Cached_Vehicle_Data_412_Maps_To_PreconditionFailed()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.PreconditionFailed, RecordedFixtures.UnregisteredPartnerJson);
        FleetApiClient client = CreateClient(handler);
        await Assert.That(async () => await client.GetVehicleDataCachedAsync(SampleVin).ConfigureAwait(false))
            .Throws<TeslaPreconditionFailedException>();
    }

    [Test]
    public async Task Status_429_On_Read_Endpoint_Reads_RetryAfter()
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .Enqueue(_ =>
            {
                HttpResponseMessage response = new(HttpStatusCode.TooManyRequests)
                {
                    Content = new StringContent(RecordedFixtures.RateLimitedJson),
                };
                response.Headers.TryAddWithoutValidation("Retry-After", "9");
                return response;
            });
        FleetApiClient client = CreateClient(handler);
        TeslaRateLimitException? thrown = null;
        try
        {
            await client.GetUserMeAsync().ConfigureAwait(false);
        }
        catch (TeslaRateLimitException ex)
        {
            thrown = ex;
        }

        await Assert.That(thrown).IsNotNull();
        await Assert.That(thrown!.RetryAfter).IsEqualTo(TimeSpan.FromSeconds(9));
    }

    private static (FleetApiClient Client, FakeHttpMessageHandler Handler) Arrange(string json)
    {
        FakeHttpMessageHandler handler = new FakeHttpMessageHandler()
            .EnqueueJson(HttpStatusCode.OK, json);
        return (CreateClient(handler), handler);
    }

    private static FleetApiClient CreateClient(FakeHttpMessageHandler handler) =>
        new(
            new HttpClient(handler),
            new StaticAccessTokenProvider("user-access-token"),
            new FleetApiOptions());

    private static async Task<TeslaApiException?> CatchApiAsync(Func<Task> action)
    {
        try
        {
            await action().ConfigureAwait(false);
            return null;
        }
        catch (TeslaApiException ex)
        {
            return ex;
        }
    }
}
