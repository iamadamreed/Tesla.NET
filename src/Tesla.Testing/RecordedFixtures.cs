namespace Tesla.Testing;

/// <summary>
/// Recorded Fleet API payloads used by samples and tests. Values are fictional.
/// </summary>
public static class RecordedFixtures
{
    /// <summary>Vehicle list response.</summary>
    public const string VehicleListJson =
        """
        {"response":[{"id":1001,"vehicle_id":2002,"vin":"5YJ3E1EA0KF000001","display_name":"Roadster","state":"online","color":"Red","access_type":"OWNER","in_service":false,"api_version":71,"granular_access":{"hide_private":false},"user_id":3003,"tokens":["token-a","token-b"],"id_s":"1001","calendar_enabled":true,"backseat_token":null,"backseat_token_updated_at":null,"option_codes":"ADPX2,RENA"}],"count":1}
        """;

    /// <summary>Partner token response.</summary>
    public const string PartnerTokenJson =
        """
        {"access_token":"partner-access-token","token_type":"Bearer","expires_in":3600}
        """;

    /// <summary>Third-party token response.</summary>
    public const string ThirdPartyTokenJson =
        """
        {"access_token":"user-access-token","refresh_token":"user-refresh-token","token_type":"Bearer","expires_in":3600,"scope":"openid offline_access vehicle_device_data vehicle_location"}
        """;

    /// <summary>HTTP 408 asleep body.</summary>
    public const string VehicleAsleepJson =
        """
        {"response":null,"error":"vehicle unavailable: vehicle is offline or asleep","error_description":""}
        """;

    /// <summary>HTTP 412 unregistered partner body.</summary>
    public const string UnregisteredPartnerJson =
        """
        {"response":null,"error":"account not registered","error_description":"call partner_accounts first"}
        """;

    /// <summary>HTTP 421 region body.</summary>
    public const string IncorrectRegionJson =
        """
        {"response":null,"error":"incorrect region","error_description":"user is not in this region"}
        """;

    /// <summary>HTTP 429 body.</summary>
    public const string RateLimitedJson =
        """
        {"response":null,"error":"rate_limited","error_description":"too many requests"}
        """;
}
