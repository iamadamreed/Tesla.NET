namespace Tesla.FleetApi.Tests;

/// <summary>
/// Fictional Fleet API payloads for read-only endpoint tests.
/// </summary>
internal static class ReadEndpointFixtures
{
    public const string UserMeJson =
        """
        {"response":{"email":"owner@example.com","full_name":"Example Owner","profile_image_url":"https://example.com/avatar.png","unknown_future_field":true}}
        """;

    public const string UserOrdersJson =
        """
        {"response":[{"order_id":"RN123456789","vin":null,"model":"m3","status":"BOOKED"}]}
        """;

    public const string UserRegionJson =
        """
        {"response":{"region":"eu","fleet_api_base_url":"https://fleet-api.prd.eu.vn.cloud.tesla.com"}}
        """;

    public const string FeatureConfigJson =
        """
        {"response":{"signaling":{"enabled":true,"subscribe_connectivity":false}}}
        """;

    public const string VehicleJson =
        """
        {"response":{"id":1001,"vehicle_id":2002,"vin":"5YJ3E1EA0KF000001","display_name":"Roadster","state":"online","color":"Red","access_type":"OWNER","in_service":false,"api_version":71,"granular_access":{"hide_private":false}}}
        """;

    public const string VehicleDataJson =
        """
        {"response":{"id":1001,"vehicle_id":2002,"vin":"5YJ3E1EA0KF000001","display_name":"Roadster","state":"online","charge_state":{"battery_level":72,"charging_state":"Disconnected","charge_limit_soc":80,"timestamp":1735689600000},"climate_state":{"inside_temp":21.5,"is_climate_on":false,"timestamp":1735689600000},"drive_state":{"latitude":30.2672,"longitude":-97.7431,"shift_state":"P","timestamp":1735689600000},"gui_settings":{"gui_distance_units":"mi/hr","timestamp":1735689600000},"vehicle_state":{"odometer":12000.5,"car_version":"2026.44.1","locked":true,"timestamp":1735689600000},"vehicle_config":{"car_type":"model3","exterior_color":"Red","timestamp":1735689600000}}}
        """;

    public const string VehicleDataCachedJson =
        """
        {"response":{"id":1001,"vin":"5YJ3E1EA0KF000001","state":"asleep","charge_state":{"battery_level":68,"timestamp":1735686000000},"climate_state":{"inside_temp":18.0,"timestamp":1735686000000},"gui_settings":{"gui_temperature_units":"C","timestamp":1735686000000},"vehicle_state":{"locked":true,"timestamp":1735686000000}}}
        """;

    public const string MobileEnabledJson =
        """
        {"response":true}
        """;

    public const string NearbyChargingSitesJson =
        """
        {"response":{"congestion_sync_time_utc_secs":1735689600,"timestamp":1735689600,"superchargers":[{"name":"Example Supercharger","type":"supercharger","distance_miles":1.2,"available_stalls":4,"total_stalls":8,"location":{"lat":30.27,"long":-97.74}}],"destination_charging":[{"name":"Example Destination","type":"destination","distance_miles":0.8}]}}
        """;

    public const string ReleaseNotesJson =
        """
        {"response":{"deployed_version":"2026.44.1","staged_version":"2026.44.2","release_notes":[{"title":"Cabin camera","description":"Improved detection.","customer_version":"2026.44.1"}]}}
        """;

    public const string ServiceDataJson =
        """
        {"response":{"service_status":"none"}}
        """;

    public const string DriversJson =
        """
        {"response":[{"user_id":11,"share_user_id":22,"driver_first_name":"Alex","driver_last_name":"Driver"}]}
        """;

    public const string FleetStatusJson =
        """
        {"response":{"key_paired_vins":["5YJ3E1EA0KF000001"],"unpaired_vins":[],"vehicle_info":{"5YJ3E1EA0KF000001":{"vehicle_command_protocol_required":true,"firmware_version":"2026.44.1","fleet_telemetry_version":"1.2.0","total_number_of_keys":3,"discounted_device_data":false}}}}
        """;

    public const string RecentAlertsJson =
        """
        {"response":{"recent_alerts":[{"name":"GTW_w123","time":"2026-12-30T12:00:00Z","audience":["customer"],"user_text":"Example alert"}]}}
        """;

    public const string ServiceHistoryJson =
        """
        {"response":{"service_visits":[{"service_visit_id":"SV100","vin":"5YJ3E1EA0KF000001","status":"delivered","visit_type":"service_center","completed_at":"2026-11-01T15:00:00Z"}],"pagination":{"previous":null,"next":null,"current":1,"per_page":20,"count":null,"pages":null}}}
        """;

    public const string ServiceVisitJson =
        """
        {"response":{"service_visit_id":"SV100","vin":"5YJ3E1EA0KF000001","status":"delivered","visit_type":"service_center","completed_at":"2026-11-01T15:00:00Z","work_items":[{"correction_code":"1234","description":"Cabin filter","pay_type":"customer_pay"}],"cost":{"currency":"USD","subtotal":40.0,"tax":3.3,"total":43.3,"paid":43.3,"due":0}}}
        """;

    public const string InvitationsJson =
        """
        {"response":{"invitations":[{"id":"inv-1","state":"pending","expires_at":"2026-12-31T00:00:00Z"}],"pagination":{"next":null,"current":1,"per_page":25}}}
        """;

    public const string DataReportJson =
        """
        {"response":{"requests":[]}}
        """;

    public const string SpecsJson =
        """
        {"response":{"vin":"5YJ3E1EA0KF000001","model":"Model 3","batteryCapacityKwh":75.1,"batterySoH":98.2,"batterySoHTimestamp":"2026-12-01T00:00:00Z"}}
        """;

    public const string OptionsJson =
        """
        {"response":{"vin":"5YJ3E1EA0KF000001","codes":[{"code":"PPSW","name":"Pearl White","description":"Paint"}]}}
        """;

    public const string WarrantyJson =
        """
        {"response":{"vin":"5YJ3E1EA0KF000001","coverages":[{"name":"Battery","expiration_date":"2034-01-01","expiration_odometer":120000}]}}
        """;

    public const string SubscriptionsJson =
        """
        {"response":{"subscriptions":[{"name":"Premium Connectivity","eligible":true}]}}
        """;

    public const string UpgradesJson =
        """
        {"response":{"upgrades":[{"name":"Acceleration Boost","eligible":false}]}}
        """;

    public const string EnterpriseRolesJson =
        """
        {"response":{"roles":[{"role":"payer","email":"fleet@example.com"}]}}
        """;

    public const string ChargingHistoryJson =
        """
        {"data":[{"session_id":"inv-9","vin":"5YJ3E1EA0KF000001","charge_start_date_time":"2026-12-01T10:00:00Z","charge_stop_date_time":"2026-12-01T10:40:00Z","site_location_name":"Example Supercharger","energy_added_kwh":22.5}],"totalResults":1}
        """;

    public const string ChargingSessionsJson =
        """
        {"response":{"sessions":[{"vin":"5YJ3E1EA0KF000001","start_time":"2026-12-01T10:00:00Z","end_time":"2026-12-01T10:40:00Z","energy_kwh":22.5,"cost":8.10}]}}
        """;

    public const string ProductsJson =
        """
        {"response":[{"energy_site_id":555,"resource_type":"battery","site_name":"Example Home"},{"id":1001,"vin":"5YJ3E1EA0KF000001"}]}
        """;

    public const string SiteInfoJson =
        """
        {"response":{"id":"555","site_name":"Example Home","backup_reserve_percent":20,"default_real_mode":"self_consumption","nameplate_power":5000,"nameplate_energy":13500}}
        """;

    public const string LiveStatusJson =
        """
        {"response":{"solar_power":1200,"battery_power":-300,"load_power":900,"grid_power":0,"percentage_charged":81.5,"energy_left":11000,"grid_status":"Active","storm_mode_active":false,"timestamp":"2026-12-31T00:00:00Z"}}
        """;

    public const string SiteStatusJson =
        """
        {"response":{"battery_power":-300,"percentage_charged":81.5,"site_name":"Example Home","storm_mode_enabled":false}}
        """;

    public const string BackupTimeRemainingJson =
        """
        {"response":{"time_remaining_hours":12.5}}
        """;

    public const string ChargerLiveStatusJson =
        """
        {"response":{"wall_connector_power":7200,"wall_boxes":[{"charger_state":"Charging","charger_power_watts":3600}]}}
        """;

    public const string TariffRateJson =
        """
        {"response":{"utility":"Example Utility","plan_name":"Time of Use","currency":"USD"}}
        """;

    public const string CalendarHistoryJson =
        """
        {"response":{"period":"day","time_series":[{"timestamp":"2026-12-30T00:00:00Z","solar_energy_exported":15000,"grid_energy_imported":2000,"duration":3600}]}}
        """;

    public const string TelemetryHistoryJson =
        """
        {"response":{"time_series":[{"timestamp":"2026-12-30T00:00:00Z","charge_energy_added":18000}]}}
        """;

    public const string ErrorVinsJson =
        """
        {"response":["5YJ3E1EA0KF000001"]}
        """;

    public const string UnauthorizedJson =
        """
        {"response":null,"error":"invalid_token","error_description":"token expired"}
        """;

    public const string ForbiddenJson =
        """
        {"response":null,"error":"forbidden","error_description":"missing scope"}
        """;

    public const string NotFoundJson =
        """
        {"response":null,"error":"not_found","error_description":"vehicle not found"}
        """;
}
