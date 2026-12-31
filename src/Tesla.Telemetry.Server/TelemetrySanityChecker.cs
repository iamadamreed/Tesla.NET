using System.Collections.Concurrent;
using Telemetry.VehicleData;

namespace Tesla.Telemetry.Server;

/// <summary>
/// Flags non-monotonic timestamps and implausible odometer or location deltas.
/// </summary>
public sealed class TelemetrySanityChecker
{
    private readonly ConcurrentDictionary<string, VinState> _state = new(StringComparer.Ordinal);
    private readonly TeslaTelemetryServerOptions _options;

    /// <summary>Initializes the checker.</summary>
    public TelemetrySanityChecker(TeslaTelemetryServerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
    }

    /// <summary>Returns anomaly messages for a vehicle-data payload.</summary>
    public IReadOnlyList<string> Check(string vin, Payload payload)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(vin);
        ArgumentNullException.ThrowIfNull(payload);
        List<string> anomalies = [];
        VinState state = _state.GetOrAdd(vin, static _ => new VinState());
        DateTimeOffset? createdAt = payload.CreatedAt?.ToDateTimeOffset();
        double? odometer = ReadOdometer(payload);
        (double Latitude, double Longitude)? location = ReadLocation(payload);

        lock (state)
        {
            if (createdAt is not null && state.CreatedAt is not null && createdAt < state.CreatedAt)
            {
                anomalies.Add("created_at moved backwards");
            }

            if (odometer is not null && state.Odometer is not null)
            {
                double delta = odometer.Value - state.Odometer.Value;
                if (delta < 0)
                {
                    anomalies.Add("odometer decreased");
                }
                else if (delta > _options.MaxOdometerDeltaMiles)
                {
                    anomalies.Add("odometer delta is implausible");
                }
            }

            if (location is not null && state.Location is not null)
            {
                double miles = HaversineMiles(state.Location.Value, location.Value);
                if (miles > _options.MaxLocationDeltaMiles)
                {
                    anomalies.Add("location delta is implausible");
                }
            }

            if (createdAt is not null)
            {
                state.CreatedAt = createdAt;
            }

            if (odometer is not null)
            {
                state.Odometer = odometer;
            }

            if (location is not null)
            {
                state.Location = location;
            }
        }

        return anomalies;
    }

    private static double? ReadOdometer(Payload payload)
    {
        foreach (Datum datum in payload.Data)
        {
            if (datum.Key != Field.Odometer || datum.Value is null)
            {
                continue;
            }

            return datum.Value.ValueCase switch
            {
                Value.ValueOneofCase.DoubleValue => datum.Value.DoubleValue,
                Value.ValueOneofCase.FloatValue => datum.Value.FloatValue,
                Value.ValueOneofCase.IntValue => datum.Value.IntValue,
                Value.ValueOneofCase.LongValue => datum.Value.LongValue,
                _ => null,
            };
        }

        return null;
    }

    private static (double Latitude, double Longitude)? ReadLocation(Payload payload)
    {
        foreach (Datum datum in payload.Data)
        {
            if (datum.Key == Field.Location && datum.Value?.LocationValue is not null)
            {
                return (datum.Value.LocationValue.Latitude, datum.Value.LocationValue.Longitude);
            }
        }

        return null;
    }

    private static double HaversineMiles((double Latitude, double Longitude) from, (double Latitude, double Longitude) to)
    {
        const double earthRadiusMiles = 3958.8;
        double dLat = DegreesToRadians(to.Latitude - from.Latitude);
        double dLon = DegreesToRadians(to.Longitude - from.Longitude);
        double a = (Math.Sin(dLat / 2) * Math.Sin(dLat / 2)) +
                   (Math.Cos(DegreesToRadians(from.Latitude)) * Math.Cos(DegreesToRadians(to.Latitude)) *
                    Math.Sin(dLon / 2) * Math.Sin(dLon / 2));
        return 2 * earthRadiusMiles * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;

    private sealed class VinState
    {
        public DateTimeOffset? CreatedAt { get; set; }

        public double? Odometer { get; set; }

        public (double Latitude, double Longitude)? Location { get; set; }
    }
}
