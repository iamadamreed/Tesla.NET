using System.Text.Json;
using Tesla.Abstractions.Errors;
using Telemetry.VehicleData;

namespace Tesla.Telemetry;

/// <summary>
/// Builds a validated Fleet Telemetry configuration.
/// </summary>
public sealed class FleetTelemetryConfigBuilder
{
    private static readonly HashSet<string> AllowedAlertTypes = new(StringComparer.Ordinal)
    {
        "customer",
        "service",
        "service-fix",
    };

    private readonly FleetTelemetryConfig _config = new();

    /// <summary>
    /// Sets the telemetry server hostname.
    /// </summary>
    public FleetTelemetryConfigBuilder WithHostname(string hostname)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hostname);
        _config.Hostname = hostname;
        return this;
    }

    /// <summary>
    /// Sets the telemetry server port.
    /// </summary>
    public FleetTelemetryConfigBuilder WithPort(int port)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(port);
        _config.Port = port;
        return this;
    }

    /// <summary>
    /// Sets the PEM CA chain.
    /// </summary>
    public FleetTelemetryConfigBuilder WithCertificateAuthority(string caPem)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(caPem);
        _config.Ca = caPem;
        return this;
    }

    /// <summary>
    /// Sets the delivery policy, typically <c>latest</c>.
    /// </summary>
    public FleetTelemetryConfigBuilder WithDeliveryPolicy(string deliveryPolicy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deliveryPolicy);
        _config.DeliveryPolicy = deliveryPolicy;
        return this;
    }

    /// <summary>
    /// Sets prefer_typed. Current vehicles ignore this flag and always send typed data.
    /// </summary>
    public FleetTelemetryConfigBuilder WithPreferTyped(bool preferTyped)
    {
        _config.PreferTyped = preferTyped;
        return this;
    }

    /// <summary>
    /// Adds alert types to stream.
    /// </summary>
    public FleetTelemetryConfigBuilder WithAlertTypes(params string[] alertTypes)
    {
        ArgumentNullException.ThrowIfNull(alertTypes);
        foreach (string alertType in alertTypes)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(alertType, nameof(alertTypes));
            if (!AllowedAlertTypes.Contains(alertType))
            {
                throw new TeslaException(TeslaErrorCode.Configuration, false, $"Unknown Fleet Telemetry alert type '{alertType}'.");
            }

            _config.AlertTypes.Add(alertType);
        }

        return this;
    }

    /// <summary>
    /// Adds a telemetry field by protobuf <see cref="Field"/> value.
    /// </summary>
    public FleetTelemetryConfigBuilder AddField(Field field, int intervalSeconds) =>
        AddField(field, new FleetTelemetryFieldOptions { IntervalSeconds = intervalSeconds });

    /// <summary>
    /// Adds a telemetry field by protobuf <see cref="Field"/> value.
    /// </summary>
    public FleetTelemetryConfigBuilder AddField(Field field, FleetTelemetryFieldOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (field == Field.Unknown)
        {
            throw new ArgumentOutOfRangeException(nameof(field), "Field.Unknown cannot be streamed.");
        }

        return AddField(FleetTelemetryFieldNames.GetOfficialName(field), options);
    }

    /// <summary>
    /// Adds a telemetry field by the official protobuf field name.
    /// </summary>
    public FleetTelemetryConfigBuilder AddField(string fieldName, int intervalSeconds) =>
        AddField(fieldName, new FleetTelemetryFieldOptions { IntervalSeconds = intervalSeconds });

    /// <summary>
    /// Adds a telemetry field by the official protobuf field name.
    /// </summary>
    public FleetTelemetryConfigBuilder AddField(string fieldName, FleetTelemetryFieldOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);
        ArgumentNullException.ThrowIfNull(options);
        if (options.IntervalSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), options.IntervalSeconds, "IntervalSeconds must be greater than zero.");
        }
        if (!FleetTelemetryFieldNames.TryParse(fieldName, out Field parsed) || parsed == Field.Unknown)
        {
            throw new TeslaException(TeslaErrorCode.Configuration, false, $"Unknown Fleet Telemetry field '{fieldName}'.");
        }

        ValidateFieldOptions(parsed, options);
        _config.Fields[FleetTelemetryFieldNames.GetOfficialName(parsed)] = options;
        return this;
    }

    /// <summary>
    /// Returns whether <paramref name="fieldName"/> requires the <c>vehicle_location</c> scope.
    /// </summary>
    public static bool RequiresLocationScope(string fieldName) =>
        FleetTelemetryFieldNames.TryParse(fieldName, out Field field) &&
        FleetTelemetryFieldCatalog.Get(field).RequiresLocationScope;

    /// <summary>
    /// Builds the configuration after validating required fields.
    /// </summary>
    public FleetTelemetryConfig Build()
    {
        if (string.IsNullOrWhiteSpace(_config.Hostname))
        {
            throw new TeslaException(TeslaErrorCode.Configuration, false, "Fleet Telemetry hostname is required.");
        }

        if (string.IsNullOrWhiteSpace(_config.Ca))
        {
            throw new TeslaException(TeslaErrorCode.Configuration, false, "Fleet Telemetry CA certificate chain is required.");
        }

        if (_config.Fields.Count == 0)
        {
            throw new TeslaException(TeslaErrorCode.Configuration, false, "At least one Fleet Telemetry field is required.");
        }

        foreach (KeyValuePair<string, FleetTelemetryFieldOptions> pair in _config.Fields)
        {
            if (!FleetTelemetryFieldNames.TryParse(pair.Key, out Field field))
            {
                throw new TeslaException(TeslaErrorCode.Configuration, false, $"Unknown Fleet Telemetry field '{pair.Key}'.");
            }

            ValidateFieldOptions(field, pair.Value);
        }

        return _config;
    }

    private static void ValidateFieldOptions(Field field, FleetTelemetryFieldOptions options)
    {
        if (field == Field.SelfDrivingMilesSinceReset && (options.MinimumDelta is null || options.MinimumDelta < 1))
        {
            throw new TeslaException(
                TeslaErrorCode.Configuration,
                false,
                "SelfDrivingMilesSinceReset requires minimum_delta to be explicitly set to a value >= 1.");
        }

        foreach (string included in options.IncludeFields)
        {
            if (!FleetTelemetryFieldNames.TryParse(included, out Field includedField) || includedField == Field.Unknown)
            {
                throw new TeslaException(TeslaErrorCode.Configuration, false, $"Unknown include_fields entry '{included}'.");
            }

            bool parentIsSelfDriving = field is Field.MilesSinceReset or Field.SelfDrivingMilesSinceReset;
            bool childIsSelfDriving = includedField is Field.MilesSinceReset or Field.SelfDrivingMilesSinceReset;
            if (childIsSelfDriving && !parentIsSelfDriving)
            {
                throw new TeslaException(
                    TeslaErrorCode.Configuration,
                    false,
                    "MilesSinceReset and SelfDrivingMilesSinceReset may only be included by each other.");
            }
        }
    }

    /// <summary>
    /// Serializes the configuration as the JSON object Tesla expects inside the signed JWS claims.
    /// </summary>
    public JsonElement BuildJson()
    {
        FleetTelemetryConfig config = Build();
        byte[] utf8 = JsonSerializer.SerializeToUtf8Bytes(config, TelemetryJsonContext.Default.FleetTelemetryConfig);
        using JsonDocument document = JsonDocument.Parse(utf8);
        return document.RootElement.Clone();
    }
}
