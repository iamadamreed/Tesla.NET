namespace Tesla.Telemetry.Server;

/// <summary>SQLite schema statements keyed by <c>PRAGMA user_version</c>.</summary>
internal static class SqliteTelemetrySchema
{
    /// <summary>Current schema version written to <c>PRAGMA user_version</c>.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Version 1 schema: records, signals, raw frames, connections, alerts, and errors.</summary>
    public const string Version1 = """
        CREATE TABLE records (
            id INTEGER PRIMARY KEY,
            vin TEXT NOT NULL,
            created_at TEXT,
            received_at TEXT NOT NULL,
            kind TEXT NOT NULL,
            topic TEXT,
            anomalies_json TEXT,
            source TEXT NOT NULL,
            source_hash TEXT UNIQUE
        );

        CREATE INDEX ix_records_vin_created_at ON records(vin, created_at);

        CREATE TABLE signals (
            id INTEGER PRIMARY KEY,
            record_id INTEGER NOT NULL REFERENCES records(id) ON DELETE CASCADE,
            vin TEXT NOT NULL,
            created_at TEXT,
            field TEXT NOT NULL,
            value_real REAL,
            value_integer INTEGER,
            value_text TEXT,
            value_bool INTEGER,
            latitude REAL,
            longitude REAL,
            value_json TEXT,
            UNIQUE(record_id, field)
        );

        CREATE INDEX ix_signals_field_created_at ON signals(field, created_at);
        CREATE INDEX ix_signals_vin_created_at ON signals(vin, created_at);
        CREATE INDEX ix_signals_vin_field_created_at ON signals(vin, field, created_at);

        CREATE TABLE raw_frames (
            id INTEGER PRIMARY KEY,
            received_at TEXT NOT NULL,
            vin TEXT,
            payload BLOB NOT NULL,
            payload_base64 TEXT,
            topic TEXT,
            txid_hex TEXT,
            sender_id TEXT,
            device_id TEXT,
            device_type TEXT,
            created_at_unix INTEGER,
            delivered_at_epoch_ms INTEGER,
            message_type INTEGER,
            source_hash TEXT UNIQUE
        );

        CREATE INDEX ix_raw_frames_vin_received_at ON raw_frames(vin, received_at);

        CREATE TABLE connections (
            id INTEGER PRIMARY KEY,
            connection_id TEXT,
            vin TEXT,
            event TEXT NOT NULL,
            occurred_at TEXT NOT NULL,
            auth_mode TEXT,
            remote_info TEXT,
            close_reason TEXT,
            network_interface TEXT,
            source_hash TEXT UNIQUE
        );

        CREATE INDEX ix_connections_vin_occurred_at ON connections(vin, occurred_at);

        CREATE TABLE alerts (
            id INTEGER PRIMARY KEY,
            record_id INTEGER NOT NULL REFERENCES records(id) ON DELETE CASCADE,
            vin TEXT NOT NULL,
            created_at TEXT,
            name TEXT,
            audiences_json TEXT,
            started_at TEXT,
            ended_at TEXT
        );

        CREATE INDEX ix_alerts_vin_created_at ON alerts(vin, created_at);

        CREATE TABLE errors (
            id INTEGER PRIMARY KEY,
            record_id INTEGER NOT NULL REFERENCES records(id) ON DELETE CASCADE,
            vin TEXT NOT NULL,
            created_at TEXT,
            name TEXT,
            body TEXT,
            error_created_at TEXT,
            tags_json TEXT
        );

        CREATE INDEX ix_errors_vin_created_at ON errors(vin, created_at);
        """;
}
