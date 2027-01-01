using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Tesla.Telemetry.Server;

/// <summary>Opens the telemetry SQLite database, applies pragmas, and runs schema migrations.</summary>
internal sealed class SqliteTelemetryDatabase : IDisposable
{
    private readonly string _connectionString;
    private readonly int _busyTimeoutMilliseconds;
    private bool _disposed;

    public SqliteTelemetryDatabase(string path, int busyTimeoutMilliseconds)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        Path = System.IO.Path.GetFullPath(path);
        string? directory = System.IO.Path.GetDirectoryName(Path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        _busyTimeoutMilliseconds = busyTimeoutMilliseconds <= 0 ? 5000 : busyTimeoutMilliseconds;
        SqliteConnectionStringBuilder builder = new()
        {
            DataSource = Path,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared,
            DefaultTimeout = Math.Max(1, _busyTimeoutMilliseconds / 1000),
        };
        _connectionString = builder.ToString();
        using SqliteConnection connection = OpenConnection();
        Migrate(connection);
    }

    public string Path { get; }

    public SqliteConnection OpenConnection()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        SqliteConnection connection = new(_connectionString);
        connection.Open();
        ApplyPragmas(connection);
        return connection;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        SqliteConnection.ClearAllPools();
    }

    internal static int ReadUserVersion(SqliteConnection connection)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version;";
        object? value = command.ExecuteScalar();
        return Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }

    private void ApplyPragmas(SqliteConnection connection)
    {
        Execute(connection, "PRAGMA journal_mode=WAL;");
        Execute(connection, "PRAGMA busy_timeout=" + _busyTimeoutMilliseconds.ToString(CultureInfo.InvariantCulture) + ";");
        Execute(connection, "PRAGMA foreign_keys=ON;");
        Execute(connection, "PRAGMA synchronous=NORMAL;");
    }

    private static void Migrate(SqliteConnection connection)
    {
        int version = ReadUserVersion(connection);
        if (version > SqliteTelemetrySchema.CurrentVersion)
        {
            throw new InvalidOperationException(
                "The telemetry database schema version " +
                version.ToString(CultureInfo.InvariantCulture) +
                " is newer than this receiver supports (" +
                SqliteTelemetrySchema.CurrentVersion.ToString(CultureInfo.InvariantCulture) +
                ").");
        }

        if (version == SqliteTelemetrySchema.CurrentVersion)
        {
            return;
        }

        using SqliteTransaction transaction = connection.BeginTransaction();
        if (version < 1)
        {
            Execute(connection, SqliteTelemetrySchema.Version1, transaction);
            Execute(connection, "PRAGMA user_version=1;", transaction);
        }

        transaction.Commit();
    }

    private static void Execute(SqliteConnection connection, string sql, SqliteTransaction? transaction = null)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
