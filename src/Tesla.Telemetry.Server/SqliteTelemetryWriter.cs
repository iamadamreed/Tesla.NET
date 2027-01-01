using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Tesla.Telemetry.Server;

/// <summary>Inserts telemetry rows into an open SQLite connection.</summary>
internal static class SqliteTelemetryWriter
{
    public static bool InsertRecord(
        SqliteConnection connection,
        SqliteTransaction transaction,
        TelemetrySinkRecord record,
        DateTimeOffset receivedAt,
        string source,
        string? sourceHash)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT OR IGNORE INTO records (vin, created_at, received_at, kind, topic, anomalies_json, source, source_hash)
            VALUES ($vin, $created_at, $received_at, $kind, $topic, $anomalies_json, $source, $source_hash);
            """;
        command.Parameters.AddWithValue("$vin", record.Vin);
        command.Parameters.AddWithValue("$created_at", (object?)TelemetryValueClassifier.FormatTimestamp(record.CreatedAt) ?? DBNull.Value);
        command.Parameters.AddWithValue("$received_at", TelemetryValueClassifier.FormatTimestamp(receivedAt));
        command.Parameters.AddWithValue("$kind", record.Kind);
        command.Parameters.AddWithValue("$topic", TelemetryContentHash.TopicForKind(record.Kind));
        command.Parameters.AddWithValue(
            "$anomalies_json",
            record.Anomalies.Count == 0 ? DBNull.Value : TelemetryValueClassifier.WriteJson(record.Anomalies));
        command.Parameters.AddWithValue("$source", source);
        command.Parameters.AddWithValue("$source_hash", (object?)sourceHash ?? DBNull.Value);
        int inserted = command.ExecuteNonQuery();
        if (inserted == 0)
        {
            return false;
        }

        long recordId = LastInsertRowId(connection, transaction);
        InsertSignals(connection, transaction, recordId, record);
        InsertAlerts(connection, transaction, recordId, record);
        InsertErrors(connection, transaction, recordId, record);
        InsertConnectionFromRecord(connection, transaction, record, receivedAt, sourceHash);
        return true;
    }

    public static bool InsertRawFrame(
        SqliteConnection connection,
        SqliteTransaction transaction,
        TelemetryRawFrame frame,
        string? sourceHash)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT OR IGNORE INTO raw_frames (
                received_at, vin, payload, payload_base64, topic, txid_hex, sender_id, device_id, device_type,
                created_at_unix, delivered_at_epoch_ms, message_type, source_hash)
            VALUES (
                $received_at, $vin, $payload, $payload_base64, $topic, $txid_hex, $sender_id, $device_id, $device_type,
                $created_at_unix, $delivered_at_epoch_ms, $message_type, $source_hash);
            """;
        command.Parameters.AddWithValue("$received_at", TelemetryValueClassifier.FormatTimestamp(frame.ReceivedAt));
        command.Parameters.AddWithValue("$vin", (object?)frame.Vin ?? DBNull.Value);
        command.Parameters.AddWithValue("$payload", frame.Payload);
        command.Parameters.AddWithValue("$payload_base64", Convert.ToBase64String(frame.Payload));
        command.Parameters.AddWithValue("$topic", (object?)frame.Topic ?? DBNull.Value);
        command.Parameters.AddWithValue("$txid_hex", (object?)frame.TxidHex ?? DBNull.Value);
        command.Parameters.AddWithValue("$sender_id", (object?)frame.SenderId ?? DBNull.Value);
        command.Parameters.AddWithValue("$device_id", (object?)frame.DeviceId ?? DBNull.Value);
        command.Parameters.AddWithValue("$device_type", (object?)frame.DeviceType ?? DBNull.Value);
        command.Parameters.AddWithValue("$created_at_unix", frame.CreatedAtUnix is null ? DBNull.Value : frame.CreatedAtUnix.Value);
        command.Parameters.AddWithValue(
            "$delivered_at_epoch_ms",
            frame.DeliveredAtEpochMs is null ? DBNull.Value : (long)frame.DeliveredAtEpochMs.Value);
        command.Parameters.AddWithValue("$message_type", frame.MessageType is null ? DBNull.Value : frame.MessageType.Value);
        command.Parameters.AddWithValue("$source_hash", (object?)sourceHash ?? DBNull.Value);
        return command.ExecuteNonQuery() > 0;
    }

    private static void InsertSignals(
        SqliteConnection connection,
        SqliteTransaction transaction,
        long recordId,
        TelemetrySinkRecord record)
    {
        if (!string.Equals(record.Kind, "VehicleData", StringComparison.Ordinal) &&
            !string.Equals(record.Kind, "Metrics", StringComparison.Ordinal) &&
            record.Fields.Count == 0)
        {
            return;
        }

        if (string.Equals(record.Kind, "Alerts", StringComparison.Ordinal) ||
            string.Equals(record.Kind, "Errors", StringComparison.Ordinal) ||
            string.Equals(record.Kind, "Connectivity", StringComparison.Ordinal))
        {
            return;
        }

        foreach ((string field, object? value) in record.Fields)
        {
            TelemetrySignalValue classified = TelemetryValueClassifier.Classify(field, value);
            using SqliteCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO signals (
                    record_id, vin, created_at, field, value_real, value_integer, value_text, value_bool,
                    latitude, longitude, value_json)
                VALUES (
                    $record_id, $vin, $created_at, $field, $value_real, $value_integer, $value_text, $value_bool,
                    $latitude, $longitude, $value_json);
                """;
            command.Parameters.AddWithValue("$record_id", recordId);
            command.Parameters.AddWithValue("$vin", record.Vin);
            command.Parameters.AddWithValue("$created_at", (object?)TelemetryValueClassifier.FormatTimestamp(record.CreatedAt) ?? DBNull.Value);
            command.Parameters.AddWithValue("$field", field);
            command.Parameters.AddWithValue("$value_real", classified.Real is null ? DBNull.Value : classified.Real.Value);
            command.Parameters.AddWithValue("$value_integer", classified.Integer is null ? DBNull.Value : classified.Integer.Value);
            command.Parameters.AddWithValue("$value_text", (object?)classified.Text ?? DBNull.Value);
            command.Parameters.AddWithValue("$value_bool", classified.Bool is null ? DBNull.Value : classified.Bool.Value ? 1 : 0);
            command.Parameters.AddWithValue("$latitude", classified.Latitude is null ? DBNull.Value : classified.Latitude.Value);
            command.Parameters.AddWithValue("$longitude", classified.Longitude is null ? DBNull.Value : classified.Longitude.Value);
            command.Parameters.AddWithValue("$value_json", (object?)classified.Json ?? DBNull.Value);
            command.ExecuteNonQuery();
        }
    }

    private static void InsertAlerts(
        SqliteConnection connection,
        SqliteTransaction transaction,
        long recordId,
        TelemetrySinkRecord record)
    {
        if (!record.Fields.TryGetValue("alerts", out object? alertsValue) || alertsValue is null)
        {
            return;
        }

        foreach (object? item in Enumerate(alertsValue))
        {
            using SqliteCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO alerts (record_id, vin, created_at, name, audiences_json, started_at, ended_at)
                VALUES ($record_id, $vin, $created_at, $name, $audiences_json, $started_at, $ended_at);
                """;
            command.Parameters.AddWithValue("$record_id", recordId);
            command.Parameters.AddWithValue("$vin", record.Vin);
            command.Parameters.AddWithValue("$created_at", (object?)TelemetryValueClassifier.FormatTimestamp(record.CreatedAt) ?? DBNull.Value);
            command.Parameters.AddWithValue("$name", (object?)ReadString(item, "name") ?? DBNull.Value);
            command.Parameters.AddWithValue("$audiences_json", (object?)ReadJson(item, "audiences") ?? DBNull.Value);
            command.Parameters.AddWithValue("$started_at", (object?)ReadString(item, "started_at") ?? DBNull.Value);
            command.Parameters.AddWithValue("$ended_at", (object?)ReadString(item, "ended_at") ?? DBNull.Value);
            command.ExecuteNonQuery();
        }
    }

    private static void InsertErrors(
        SqliteConnection connection,
        SqliteTransaction transaction,
        long recordId,
        TelemetrySinkRecord record)
    {
        if (!record.Fields.TryGetValue("errors", out object? errorsValue) || errorsValue is null)
        {
            return;
        }

        foreach (object? item in Enumerate(errorsValue))
        {
            using SqliteCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO errors (record_id, vin, created_at, name, body, error_created_at, tags_json)
                VALUES ($record_id, $vin, $created_at, $name, $body, $error_created_at, $tags_json);
                """;
            command.Parameters.AddWithValue("$record_id", recordId);
            command.Parameters.AddWithValue("$vin", record.Vin);
            command.Parameters.AddWithValue("$created_at", (object?)TelemetryValueClassifier.FormatTimestamp(record.CreatedAt) ?? DBNull.Value);
            command.Parameters.AddWithValue("$name", (object?)ReadString(item, "name") ?? DBNull.Value);
            command.Parameters.AddWithValue("$body", (object?)ReadString(item, "body") ?? DBNull.Value);
            command.Parameters.AddWithValue("$error_created_at", (object?)ReadString(item, "created_at") ?? DBNull.Value);
            command.Parameters.AddWithValue("$tags_json", (object?)ReadJson(item, "tags") ?? DBNull.Value);
            command.ExecuteNonQuery();
        }
    }

    private static void InsertConnectionFromRecord(
        SqliteConnection connection,
        SqliteTransaction transaction,
        TelemetrySinkRecord record,
        DateTimeOffset receivedAt,
        string? sourceHash)
    {
        if (!string.Equals(record.Kind, "Connectivity", StringComparison.Ordinal))
        {
            return;
        }

        string eventName = ReadFieldString(record, "status") ?? "Unknown";
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT OR IGNORE INTO connections (
                connection_id, vin, event, occurred_at, auth_mode, remote_info, close_reason, network_interface, source_hash)
            VALUES (
                $connection_id, $vin, $event, $occurred_at, $auth_mode, $remote_info, $close_reason, $network_interface, $source_hash);
            """;
        command.Parameters.AddWithValue("$connection_id", (object?)ReadFieldString(record, "connection_id") ?? DBNull.Value);
        command.Parameters.AddWithValue("$vin", record.Vin);
        command.Parameters.AddWithValue("$event", eventName);
        command.Parameters.AddWithValue(
            "$occurred_at",
            TelemetryValueClassifier.FormatTimestamp(record.CreatedAt ?? receivedAt));
        command.Parameters.AddWithValue("$auth_mode", (object?)ReadFieldString(record, "auth_mode") ?? DBNull.Value);
        command.Parameters.AddWithValue("$remote_info", (object?)ReadFieldString(record, "remote_info") ?? DBNull.Value);
        command.Parameters.AddWithValue("$close_reason", (object?)ReadFieldString(record, "close_reason") ?? DBNull.Value);
        command.Parameters.AddWithValue("$network_interface", (object?)ReadFieldString(record, "network_interface") ?? DBNull.Value);
        command.Parameters.AddWithValue(
            "$source_hash",
            (object?)(sourceHash is null ? null : sourceHash + ":connection") ?? DBNull.Value);
        command.ExecuteNonQuery();
    }

    private static long LastInsertRowId(SqliteConnection connection, SqliteTransaction transaction)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT last_insert_rowid();";
        object? value = command.ExecuteScalar();
        return Convert.ToInt64(value, CultureInfo.InvariantCulture);
    }

    private static IEnumerable<object?> Enumerate(object value)
    {
        switch (value)
        {
            case JsonElement { ValueKind: JsonValueKind.Array } array:
                foreach (JsonElement item in array.EnumerateArray())
                {
                    yield return item;
                }

                yield break;
            case JsonElement { ValueKind: JsonValueKind.String } text:
                yield return text.GetString();
                yield break;
            case string:
                yield return value;
                yield break;
            case System.Collections.IEnumerable enumerable:
                foreach (object? item in enumerable)
                {
                    yield return item;
                }

                yield break;
            default:
                yield return value;
                yield break;
        }
    }

    private static string? ReadFieldString(TelemetrySinkRecord record, string field)
    {
        if (!record.Fields.TryGetValue(field, out object? value) || value is null)
        {
            return null;
        }

        return value switch
        {
            string text => text,
            JsonElement { ValueKind: JsonValueKind.String } element => element.GetString(),
            JsonElement element => element.GetRawText(),
            _ => Convert.ToString(value, CultureInfo.InvariantCulture),
        };
    }

    private static string? ReadString(object? item, string name)
    {
        switch (item)
        {
            case JsonElement { ValueKind: JsonValueKind.Object } element when element.TryGetProperty(name, out JsonElement property):
                return property.ValueKind switch
                {
                    JsonValueKind.String => property.GetString(),
                    JsonValueKind.Null => null,
                    _ => property.GetRawText(),
                };
            case IReadOnlyDictionary<string, object?> map when map.TryGetValue(name, out object? value):
                return FormatObject(value);
            case IReadOnlyDictionary<string, string> strings when strings.TryGetValue(name, out string? text):
                return text;
            default:
                return null;
        }
    }

    private static string? ReadJson(object? item, string name)
    {
        switch (item)
        {
            case JsonElement { ValueKind: JsonValueKind.Object } element when element.TryGetProperty(name, out JsonElement property):
                return property.GetRawText();
            case IReadOnlyDictionary<string, object?> map when map.TryGetValue(name, out object? value):
                return value is null ? null : TelemetryValueClassifier.WriteJson(value);
            default:
                return null;
        }
    }

    private static string? FormatObject(object? value) => value switch
    {
        null => null,
        string text => text,
        DateTimeOffset timestamp => TelemetryValueClassifier.FormatTimestamp(timestamp),
        JsonElement { ValueKind: JsonValueKind.String } element => element.GetString(),
        JsonElement element => element.GetRawText(),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture),
    };
}
