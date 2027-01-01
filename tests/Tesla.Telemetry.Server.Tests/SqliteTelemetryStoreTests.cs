using System.Globalization;
using Microsoft.Data.Sqlite;
using Tesla.Telemetry.Server;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace Tesla.Telemetry.Server.Tests;

public sealed class SqliteTelemetryStoreTests
{
    private const string SampleVin = "5YJ3E1EA0KF000001";

    [Test]
    public async Task Sink_Creates_Missing_Database_Directory()
    {
        string directory = Path.Combine(Path.GetTempPath(), "tesla-sqlite-dir-" + Guid.NewGuid().ToString("N"), "db");
        string path = Path.Combine(directory, "telemetry.db");
        try
        {
            await Assert.That(Directory.Exists(directory)).IsFalse();
            SqliteTelemetrySink sink = new(path, TimeProvider.System);
            try
            {
                await Assert.That(Directory.Exists(directory)).IsTrue();
                await Assert.That(File.Exists(path)).IsTrue();
            }
            finally
            {
                await sink.DisposeAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            DeleteDb(path);
            try
            {
                string? parent = Path.GetDirectoryName(directory);
                if (parent is not null && Directory.Exists(parent))
                {
                    Directory.Delete(parent, recursive: true);
                }
            }
            catch (IOException)
            {
            }
        }
    }

    [Test]
    public async Task Migration_Creates_Schema_And_Is_Idempotent()
    {
        string path = CreateTempDbPath();
        try
        {
            SqliteTelemetrySink sink = new(path, TimeProvider.System);
            try
            {
                await Assert.That(File.Exists(path)).IsTrue();
            }
            finally
            {
                await sink.DisposeAsync().ConfigureAwait(false);
            }

            SqliteConnection connection = await OpenAsync(path).ConfigureAwait(false);
            try
            {
                await Assert.That(await ReadUserVersionAsync(connection).ConfigureAwait(false)).IsEqualTo(1);
                await Assert.That(await TableExistsAsync(connection, "records").ConfigureAwait(false)).IsTrue();
                await Assert.That(await TableExistsAsync(connection, "signals").ConfigureAwait(false)).IsTrue();
                await Assert.That(await TableExistsAsync(connection, "raw_frames").ConfigureAwait(false)).IsTrue();
                await Assert.That(await TableExistsAsync(connection, "connections").ConfigureAwait(false)).IsTrue();
                await Assert.That(await TableExistsAsync(connection, "alerts").ConfigureAwait(false)).IsTrue();
                await Assert.That(await TableExistsAsync(connection, "errors").ConfigureAwait(false)).IsTrue();
                await Assert.That(await IndexExistsAsync(connection, "ix_records_vin_created_at").ConfigureAwait(false)).IsTrue();
                await Assert.That(await IndexExistsAsync(connection, "ix_signals_field_created_at").ConfigureAwait(false)).IsTrue();
                await Assert.That(await ReadPragmaAsync(connection, "journal_mode").ConfigureAwait(false)).IsEqualTo("wal");

                SqliteTelemetrySink reopen = new(path, TimeProvider.System);
                try
                {
                    await reopen.FlushAsync().ConfigureAwait(false);
                }
                finally
                {
                    await reopen.DisposeAsync().ConfigureAwait(false);
                }

                await Assert.That(await ReadUserVersionAsync(connection).ConfigureAwait(false)).IsEqualTo(1);
            }
            finally
            {
                await connection.DisposeAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            DeleteDb(path);
        }
    }

    [Test]
    public async Task Sink_Writes_Typed_Signals_Location_Alerts_Errors_Connections_And_Raw_Frames()
    {
        string path = CreateTempDbPath();
        try
        {
            SqliteTelemetrySink sink = new(path, TimeProvider.System);
            try
            {
                await sink.WriteAsync(VehicleRecord()).ConfigureAwait(false);
                await sink.WriteAsync(ConnectivityRecord()).ConfigureAwait(false);
                await sink.WriteAsync(AlertsRecord()).ConfigureAwait(false);
                await sink.WriteAsync(ErrorsRecord()).ConfigureAwait(false);
                await sink.WriteRawFrameAsync(new TelemetryRawFrame
                {
                    ReceivedAt = DateTimeOffset.Parse("2027-01-01T00:00:01Z", CultureInfo.InvariantCulture),
                    Payload = [1, 2, 3, 4],
                    Vin = SampleVin,
                    Topic = "V",
                    DeviceId = SampleVin,
                }).ConfigureAwait(false);
                await sink.FlushAsync().ConfigureAwait(false);
            }
            finally
            {
                await sink.DisposeAsync().ConfigureAwait(false);
            }

            SqliteConnection connection = await OpenAsync(path).ConfigureAwait(false);
            try
            {
                await Assert.That(await ScalarAsync(connection, "SELECT COUNT(*) FROM records;").ConfigureAwait(false)).IsEqualTo(4);
                await Assert.That(await ScalarDoubleAsync(connection, "SELECT value_real FROM signals WHERE field = 'Odometer';").ConfigureAwait(false)).IsEqualTo(12345.678901234567);
                await Assert.That(await ScalarDoubleAsync(connection, "SELECT latitude FROM signals WHERE field = 'Location';").ConfigureAwait(false)).IsEqualTo(37.0);
                await Assert.That(await ScalarDoubleAsync(connection, "SELECT longitude FROM signals WHERE field = 'Location';").ConfigureAwait(false)).IsEqualTo(-122.0);
                await Assert.That(await ScalarTextAsync(connection, "SELECT value_text FROM signals WHERE field = 'Gear';").ConfigureAwait(false)).IsEqualTo("ShiftStateD");
                await Assert.That(await ScalarAsync(connection, "SELECT COUNT(*) FROM connections WHERE event = 'Connected';").ConfigureAwait(false)).IsEqualTo(1);
                await Assert.That(await ScalarTextAsync(connection, "SELECT auth_mode FROM connections;").ConfigureAwait(false)).IsEqualTo("TunnelClientCert");
                await Assert.That(await ScalarTextAsync(connection, "SELECT name FROM alerts;").ConfigureAwait(false)).IsEqualTo("SyntheticAlert");
                await Assert.That(await ScalarTextAsync(connection, "SELECT name FROM errors;").ConfigureAwait(false)).IsEqualTo("SyntheticError");
                await Assert.That(await ScalarAsync(connection, "SELECT COUNT(*) FROM raw_frames;").ConfigureAwait(false)).IsEqualTo(1);
                await Assert.That(await ScalarTextAsync(connection, "SELECT vin FROM raw_frames;").ConfigureAwait(false)).IsEqualTo(SampleVin);
            }
            finally
            {
                await connection.DisposeAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            DeleteDb(path);
        }
    }

    [Test]
    public async Task Dispose_Flushes_Queued_Writes()
    {
        string path = CreateTempDbPath();
        try
        {
            SqliteTelemetrySink sink = new(path, TimeProvider.System, 5000, 64, TimeSpan.FromMilliseconds(250));
            Task write = sink.WriteAsync(VehicleRecord());
            await sink.DisposeAsync().ConfigureAwait(false);
            await write.ConfigureAwait(false);

            SqliteConnection connection = await OpenAsync(path).ConfigureAwait(false);
            try
            {
                await Assert.That(await ScalarAsync(connection, "SELECT COUNT(*) FROM records;").ConfigureAwait(false)).IsEqualTo(1);
            }
            finally
            {
                await connection.DisposeAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            DeleteDb(path);
        }
    }

    [Test]
    public async Task Concurrent_Writes_Persist_Every_Record()
    {
        string path = CreateTempDbPath();
        try
        {
            SqliteTelemetrySink sink = new(path, TimeProvider.System);
            try
            {
                Task[] writers = new Task[32];
                for (int i = 0; i < writers.Length; i++)
                {
                    int index = i;
                    writers[i] = sink.WriteAsync(new TelemetrySinkRecord
                    {
                        Vin = SampleVin,
                        CreatedAt = DateTimeOffset.Parse("2027-01-01T00:00:00Z", CultureInfo.InvariantCulture).AddSeconds(index),
                        Kind = "VehicleData",
                        Fields = new Dictionary<string, object?>(StringComparer.Ordinal)
                        {
                            ["Odometer"] = 1000d + index,
                        },
                    });
                }

                await Task.WhenAll(writers).ConfigureAwait(false);
                await sink.FlushAsync().ConfigureAwait(false);
            }
            finally
            {
                await sink.DisposeAsync().ConfigureAwait(false);
            }

            SqliteConnection connection = await OpenAsync(path).ConfigureAwait(false);
            try
            {
                await Assert.That(await ScalarAsync(connection, "SELECT COUNT(*) FROM records;").ConfigureAwait(false)).IsEqualTo(32);
                await Assert.That(await ScalarAsync(connection, "SELECT COUNT(*) FROM signals WHERE field = 'Odometer';").ConfigureAwait(false)).IsEqualTo(32);
            }
            finally
            {
                await connection.DisposeAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            DeleteDb(path);
        }
    }

    [Test]
    public async Task Import_Legacy_And_Structured_Jsonl_Is_Idempotent()
    {
        string path = CreateTempDbPath();
        try
        {
            string legacy = Fixture("jsonl-legacy.jsonl");
            string structured = Fixture("jsonl-structured.jsonl");
            using (TelemetryJsonLinesImporter importer = new(path, TimeProvider.System))
            {
                TelemetryImportResult first = await importer.ImportAsync(legacy, rawFramesJsonLinesPath: null).ConfigureAwait(false);
                await Assert.That(first.RecordsInserted).IsEqualTo(5);
                TelemetryImportResult second = await importer.ImportAsync(legacy, rawFramesJsonLinesPath: null).ConfigureAwait(false);
                await Assert.That(second.RecordsInserted).IsEqualTo(0);
                await Assert.That(second.RecordsSkipped).IsEqualTo(5);

                TelemetryImportResult structuredResult = await importer.ImportAsync(structured, rawFramesJsonLinesPath: null).ConfigureAwait(false);
                await Assert.That(structuredResult.RecordsInserted).IsEqualTo(5);
            }

            SqliteConnection connection = await OpenAsync(path).ConfigureAwait(false);
            try
            {
                await Assert.That(await ScalarAsync(connection, "SELECT COUNT(*) FROM records;").ConfigureAwait(false)).IsEqualTo(10);
                await Assert.That(await ScalarDoubleAsync(connection, "SELECT latitude FROM signals WHERE field = 'Location' AND created_at LIKE '2027-01-01T00:00:00%' LIMIT 1;").ConfigureAwait(false)).IsEqualTo(37.0);
                await Assert.That(await ScalarDoubleAsync(connection, "SELECT value_real FROM signals WHERE field = 'Odometer' AND created_at LIKE '2027-01-01T00:00:00%' LIMIT 1;").ConfigureAwait(false)).IsEqualTo(100.5);
                await Assert.That(await ScalarDoubleAsync(connection, "SELECT value_real FROM signals WHERE field = 'Odometer' AND created_at LIKE '2027-01-01T01:00:00%' LIMIT 1;").ConfigureAwait(false)).IsEqualTo(200.5);
                await Assert.That(await ScalarAsync(connection, "SELECT COUNT(*) FROM connections;").ConfigureAwait(false)).IsEqualTo(2);
                await Assert.That(await ScalarAsync(connection, "SELECT COUNT(*) FROM alerts;").ConfigureAwait(false)).IsEqualTo(2);
                await Assert.That(await ScalarAsync(connection, "SELECT COUNT(*) FROM errors;").ConfigureAwait(false)).IsEqualTo(2);
            }
            finally
            {
                await connection.DisposeAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            DeleteDb(path);
        }
    }

    [Test]
    public async Task Import_Raw_Frames_Decodes_Envelope_Metadata()
    {
        string path = CreateTempDbPath();
        string rawPath = Path.Combine(Path.GetTempPath(), "tesla-raw-" + Guid.NewGuid().ToString("N") + ".jsonl");
        try
        {
            byte[] frame = FleetTelemetryStreamCodec.EncodeStream(
                "txid-synth"u8,
                "V",
                [0x08, 0x01],
                "vehicle_device." + SampleVin,
                SampleVin,
                1_798_819_200,
                []);
            string line = "{\"received_at\":\"2027-01-01T00:00:00.0000000Z\",\"frame_base64\":\"" + Convert.ToBase64String(frame) + "\"}";
            await File.WriteAllTextAsync(rawPath, line + Environment.NewLine).ConfigureAwait(false);

            using TelemetryJsonLinesImporter importer = new(path, TimeProvider.System);
            TelemetryImportResult first = await importer.ImportAsync(telemetryJsonLinesPath: null, rawPath).ConfigureAwait(false);
            TelemetryImportResult second = await importer.ImportAsync(telemetryJsonLinesPath: null, rawPath).ConfigureAwait(false);
            await Assert.That(first.RawFramesInserted).IsEqualTo(1);
            await Assert.That(second.RawFramesInserted).IsEqualTo(0);
            await Assert.That(second.RawFramesSkipped).IsEqualTo(1);

            SqliteConnection connection = await OpenAsync(path).ConfigureAwait(false);
            try
            {
                await Assert.That(await ScalarTextAsync(connection, "SELECT vin FROM raw_frames;").ConfigureAwait(false)).IsEqualTo(SampleVin);
                await Assert.That(await ScalarTextAsync(connection, "SELECT topic FROM raw_frames;").ConfigureAwait(false)).IsEqualTo("V");
            }
            finally
            {
                await connection.DisposeAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            DeleteDb(path);
            if (File.Exists(rawPath))
            {
                File.Delete(rawPath);
            }
        }
    }

    private static TelemetrySinkRecord VehicleRecord() => new()
    {
        Vin = SampleVin,
        CreatedAt = DateTimeOffset.Parse("2027-01-01T00:00:00Z", CultureInfo.InvariantCulture),
        ReceivedAt = DateTimeOffset.Parse("2027-01-01T00:00:01Z", CultureInfo.InvariantCulture),
        Kind = "VehicleData",
        Fields = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["Odometer"] = 12345.678901234567,
            ["Location"] = new Dictionary<string, double>(StringComparer.Ordinal)
            {
                ["latitude"] = 37.0,
                ["longitude"] = -122.0,
            },
            ["Gear"] = "ShiftStateD",
            ["Soc"] = 80.0,
        },
    };

    private static TelemetrySinkRecord ConnectivityRecord() => new()
    {
        Vin = SampleVin,
        CreatedAt = DateTimeOffset.Parse("2027-01-01T00:00:00Z", CultureInfo.InvariantCulture),
        Kind = "Connectivity",
        Fields = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["status"] = "Connected",
            ["connection_id"] = "conn-1",
            ["auth_mode"] = "TunnelClientCert",
            ["remote_info"] = "unix-socket",
        },
    };

    private static TelemetrySinkRecord AlertsRecord() => new()
    {
        Vin = SampleVin,
        CreatedAt = DateTimeOffset.Parse("2027-01-01T00:02:00Z", CultureInfo.InvariantCulture),
        Kind = "Alerts",
        Fields = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["alerts"] = new object[]
            {
                new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["name"] = "SyntheticAlert",
                    ["audiences"] = new[] { "Customer" },
                    ["started_at"] = DateTimeOffset.Parse("2027-01-01T00:02:00Z", CultureInfo.InvariantCulture),
                },
            },
        },
    };

    private static TelemetrySinkRecord ErrorsRecord() => new()
    {
        Vin = SampleVin,
        CreatedAt = DateTimeOffset.Parse("2027-01-01T00:03:00Z", CultureInfo.InvariantCulture),
        Kind = "Errors",
        Fields = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["errors"] = new object[]
            {
                new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["name"] = "SyntheticError",
                    ["body"] = "example",
                    ["created_at"] = DateTimeOffset.Parse("2027-01-01T00:03:00Z", CultureInfo.InvariantCulture),
                    ["tags"] = new Dictionary<string, string>(StringComparer.Ordinal) { ["code"] = "1" },
                },
            },
        },
    };

    private static string Fixture(string name) =>
        Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    private static string CreateTempDbPath() =>
        Path.Combine(Path.GetTempPath(), "tesla-sqlite-" + Guid.NewGuid().ToString("N") + ".db");

    private static void DeleteDb(string path)
    {
        foreach (string candidate in new[] { path, path + "-wal", path + "-shm" })
        {
            try
            {
                if (File.Exists(candidate))
                {
                    File.Delete(candidate);
                }
            }
            catch (IOException)
            {
            }
        }
    }

    private static async Task<SqliteConnection> OpenAsync(string path)
    {
        SqliteConnection connection = new("Data Source=" + path);
        await connection.OpenAsync().ConfigureAwait(false);
        return connection;
    }

    private static Task<int> ReadUserVersionAsync(SqliteConnection connection) =>
        ScalarAsync(connection, "PRAGMA user_version;");

    private static async Task<string> ReadPragmaAsync(SqliteConnection connection, string name) =>
        await ScalarTextAsync(connection, "PRAGMA " + name + ";").ConfigureAwait(false);

    private static async Task<bool> TableExistsAsync(SqliteConnection connection, string name) =>
        await ScalarAsync(connection, "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '" + name + "';").ConfigureAwait(false) == 1;

    private static async Task<bool> IndexExistsAsync(SqliteConnection connection, string name) =>
        await ScalarAsync(connection, "SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = '" + name + "';").ConfigureAwait(false) == 1;

    private static async Task<int> ScalarAsync(SqliteConnection connection, string sql)
    {
        SqliteCommand command = connection.CreateCommand();
        try
        {
            command.CommandText = sql;
            object? value = await command.ExecuteScalarAsync().ConfigureAwait(false);
            return Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }
        finally
        {
            await command.DisposeAsync().ConfigureAwait(false);
        }
    }

    private static async Task<double> ScalarDoubleAsync(SqliteConnection connection, string sql)
    {
        SqliteCommand command = connection.CreateCommand();
        try
        {
            command.CommandText = sql;
            object? value = await command.ExecuteScalarAsync().ConfigureAwait(false);
            return Convert.ToDouble(value, CultureInfo.InvariantCulture);
        }
        finally
        {
            await command.DisposeAsync().ConfigureAwait(false);
        }
    }

    private static async Task<string> ScalarTextAsync(SqliteConnection connection, string sql)
    {
        SqliteCommand command = connection.CreateCommand();
        try
        {
            command.CommandText = sql;
            object? value = await command.ExecuteScalarAsync().ConfigureAwait(false);
            return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        }
        finally
        {
            await command.DisposeAsync().ConfigureAwait(false);
        }
    }
}
