using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Tesla.Telemetry.Server;

/// <summary>
/// Backfills a SQLite telemetry database from JSON Lines files.
/// Accepts the legacy string field shape and the structured numeric/location shape.
/// Re-running the importer skips rows that were already imported.
/// </summary>
public sealed class TelemetryJsonLinesImporter : IDisposable
{
    private readonly SqliteTelemetryDatabase _database;
    private readonly TimeProvider _timeProvider;
    private bool _disposed;

    /// <summary>Opens <paramref name="databasePath"/> and applies schema migrations.</summary>
    public TelemetryJsonLinesImporter(string databasePath, TimeProvider timeProvider)
        : this(databasePath, timeProvider, busyTimeoutMilliseconds: 5000)
    {
    }

    /// <summary>Opens <paramref name="databasePath"/> with an explicit busy timeout.</summary>
    public TelemetryJsonLinesImporter(string databasePath, TimeProvider timeProvider, int busyTimeoutMilliseconds)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _database = new SqliteTelemetryDatabase(databasePath, busyTimeoutMilliseconds);
        _timeProvider = timeProvider;
    }

    /// <summary>Imports decoded telemetry JSON Lines and optional raw-frame JSON Lines.</summary>
    public async Task<TelemetryImportResult> ImportAsync(
        string? telemetryJsonLinesPath,
        string? rawFramesJsonLinesPath,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        int recordsInserted = 0;
        int recordsSkipped = 0;
        int rawInserted = 0;
        int rawSkipped = 0;

        if (!string.IsNullOrWhiteSpace(telemetryJsonLinesPath) && File.Exists(telemetryJsonLinesPath))
        {
            (recordsInserted, recordsSkipped) = await ImportTelemetryFileAsync(telemetryJsonLinesPath, cancellationToken)
                .ConfigureAwait(false);
        }

        if (!string.IsNullOrWhiteSpace(rawFramesJsonLinesPath) && File.Exists(rawFramesJsonLinesPath))
        {
            (rawInserted, rawSkipped) = await ImportRawFileAsync(rawFramesJsonLinesPath, cancellationToken).ConfigureAwait(false);
        }

        return new TelemetryImportResult
        {
            RecordsInserted = recordsInserted,
            RecordsSkipped = recordsSkipped,
            RawFramesInserted = rawInserted,
            RawFramesSkipped = rawSkipped,
        };
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _database.Dispose();
    }

    private async Task<(int Inserted, int Skipped)> ImportTelemetryFileAsync(string path, CancellationToken cancellationToken)
    {
        int inserted = 0;
        int skipped = 0;
        using SqliteConnection connection = _database.OpenConnection();
        SqliteTransaction transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await foreach (string line in ReadLinesAsync(path, cancellationToken).ConfigureAwait(false))
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                TelemetrySinkRecord record = ParseTelemetryLine(line);
                string hash = TelemetryContentHash.ForRecord(record);
                DateTimeOffset receivedAt = record.ReceivedAt ?? record.CreatedAt ?? _timeProvider.GetUtcNow();
                if (SqliteTelemetryWriter.InsertRecord(connection, transaction, record, receivedAt, "jsonl-import", hash))
                {
                    inserted++;
                }
                else
                {
                    skipped++;
                }
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return (inserted, skipped);
        }
        finally
        {
            await transaction.DisposeAsync().ConfigureAwait(false);
        }
    }

    private async Task<(int Inserted, int Skipped)> ImportRawFileAsync(string path, CancellationToken cancellationToken)
    {
        int inserted = 0;
        int skipped = 0;
        using SqliteConnection connection = _database.OpenConnection();
        SqliteTransaction transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await foreach (string line in ReadLinesAsync(path, cancellationToken).ConfigureAwait(false))
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                TelemetryRawFrame frame = ParseRawLine(line);
                string hash = TelemetryContentHash.ForRawFrame(frame.ReceivedAt, frame.Payload);
                if (SqliteTelemetryWriter.InsertRawFrame(connection, transaction, frame, hash))
                {
                    inserted++;
                }
                else
                {
                    skipped++;
                }
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return (inserted, skipped);
        }
        finally
        {
            await transaction.DisposeAsync().ConfigureAwait(false);
        }
    }

    internal static TelemetrySinkRecord ParseTelemetryLine(string line)
    {
        using JsonDocument document = JsonDocument.Parse(line);
        JsonElement root = document.RootElement;
        string vin = root.TryGetProperty("vin", out JsonElement vinElement) ? vinElement.GetString() ?? string.Empty : string.Empty;
        string kind = root.TryGetProperty("kind", out JsonElement kindElement) ? kindElement.GetString() ?? string.Empty : string.Empty;
        DateTimeOffset? createdAt = null;
        if (root.TryGetProperty("created_at", out JsonElement createdElement) &&
            createdElement.ValueKind == JsonValueKind.String &&
            DateTimeOffset.TryParse(createdElement.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset parsedCreated))
        {
            createdAt = parsedCreated;
        }

        Dictionary<string, object?> fields = new(StringComparer.Ordinal);
        if (root.TryGetProperty("fields", out JsonElement fieldsElement) && fieldsElement.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in fieldsElement.EnumerateObject())
            {
                fields[property.Name] = ReadJsonValue(property.Value);
            }
        }

        List<string> anomalies = [];
        if (root.TryGetProperty("anomalies", out JsonElement anomaliesElement) && anomaliesElement.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in anomaliesElement.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && item.GetString() is string anomaly)
                {
                    anomalies.Add(anomaly);
                }
            }
        }

        return new TelemetrySinkRecord
        {
            Vin = vin,
            CreatedAt = createdAt,
            ReceivedAt = createdAt,
            Kind = kind,
            Fields = fields,
            Anomalies = anomalies,
        };
    }

    internal static TelemetryRawFrame ParseRawLine(string line)
    {
        using JsonDocument document = JsonDocument.Parse(line);
        JsonElement root = document.RootElement;
        string receivedAtText = root.TryGetProperty("received_at", out JsonElement receivedElement)
            ? receivedElement.GetString() ?? string.Empty
            : string.Empty;
        if (!DateTimeOffset.TryParse(receivedAtText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset receivedAt))
        {
            receivedAt = DateTimeOffset.UnixEpoch;
        }

        string base64 = root.TryGetProperty("frame_base64", out JsonElement frameElement)
            ? frameElement.GetString() ?? string.Empty
            : string.Empty;
        byte[] payload = string.IsNullOrEmpty(base64) ? [] : Convert.FromBase64String(base64);
        TelemetryRawFrame frame = new()
        {
            ReceivedAt = receivedAt,
            Payload = payload,
        };

        try
        {
            FleetTelemetryStreamMessage message = FleetTelemetryStreamCodec.Decode(payload);
            string? vin = string.IsNullOrWhiteSpace(message.DeviceId) ? null : message.DeviceId;
            return new TelemetryRawFrame
            {
                ReceivedAt = receivedAt,
                Payload = payload,
                Vin = vin,
                Topic = message.Topic,
                TxidHex = Convert.ToHexString(message.Txid),
                SenderId = message.SenderId,
                DeviceId = message.DeviceId,
                DeviceType = message.DeviceType,
                CreatedAtUnix = message.CreatedAt,
                DeliveredAtEpochMs = message.DeliveredAtEpochMs,
                MessageType = message.MessageType,
            };
        }
        catch (Exception ex) when (ex is InvalidDataException or ArgumentException or FormatException)
        {
            return frame;
        }
    }

    private static object? ReadJsonValue(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Null => null,
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Number when element.TryGetInt64(out long integer) &&
                                  element.GetRawText().IndexOfAny(['.', 'e', 'E']) < 0 => integer,
        JsonValueKind.Number => element.GetDouble(),
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Object => ReadObject(element),
        JsonValueKind.Array => ReadArray(element),
        _ => element.GetRawText(),
    };

    private static Dictionary<string, object?> ReadObject(JsonElement element)
    {
        Dictionary<string, object?> map = new(StringComparer.Ordinal);
        foreach (JsonProperty property in element.EnumerateObject())
        {
            map[property.Name] = ReadJsonValue(property.Value);
        }

        return map;
    }

    private static object?[] ReadArray(JsonElement element)
    {
        List<object?> items = [];
        foreach (JsonElement item in element.EnumerateArray())
        {
            items.Add(ReadJsonValue(item));
        }

        return [.. items];
    }

    private static async IAsyncEnumerable<string> ReadLinesAsync(
        string path,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using StreamReader reader = new(path);
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string? line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            if (line is null)
            {
                yield break;
            }

            yield return line;
        }
    }
}
