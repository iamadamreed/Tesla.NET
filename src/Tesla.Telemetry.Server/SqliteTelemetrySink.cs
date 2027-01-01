using System.Threading.Channels;
using Microsoft.Data.Sqlite;

namespace Tesla.Telemetry.Server;

/// <summary>
/// Durable SQLite sink with WAL, batched transactional inserts, and a flush on dispose.
/// </summary>
public sealed class SqliteTelemetrySink : ITelemetrySink, ITelemetryRawFrameSink, IAsyncDisposable
{
    private readonly SqliteTelemetryDatabase _database;
    private readonly TimeProvider _timeProvider;
    private readonly int _batchSize;
    private readonly TimeSpan _flushInterval;
    private readonly Channel<WorkItem> _channel;
    private readonly SemaphoreSlim _writerGate = new(1, 1);
    private int _disposed;

    /// <summary>Initializes the sink and migrates the database schema.</summary>
    public SqliteTelemetrySink(string path, TimeProvider timeProvider)
        : this(path, timeProvider, busyTimeoutMilliseconds: 5000, batchSize: 64, flushInterval: TimeSpan.FromMilliseconds(25))
    {
    }

    /// <summary>Initializes the sink from receiver options.</summary>
    public SqliteTelemetrySink(TeslaTelemetryServerOptions options, TimeProvider timeProvider)
        : this(
            options?.SqlitePath ?? throw new ArgumentNullException(nameof(options)),
            timeProvider,
            options.SqliteBusyTimeoutMilliseconds,
            options.SqliteBatchSize,
            options.SqliteFlushInterval)
    {
        ArgumentNullException.ThrowIfNull(options);
    }

    /// <summary>Initializes the sink with explicit batching and timeout settings.</summary>
    public SqliteTelemetrySink(
        string path,
        TimeProvider timeProvider,
        int busyTimeoutMilliseconds,
        int batchSize,
        TimeSpan flushInterval)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _database = new SqliteTelemetryDatabase(path, busyTimeoutMilliseconds);
        _timeProvider = timeProvider;
        _batchSize = batchSize <= 0 ? 64 : batchSize;
        _flushInterval = flushInterval <= TimeSpan.Zero ? TimeSpan.FromMilliseconds(25) : flushInterval;
        _channel = Channel.CreateUnbounded<WorkItem>(new UnboundedChannelOptions
        {
            SingleReader = false,
            SingleWriter = false,
        });
    }

    /// <summary>Gets the database file path.</summary>
    public string DatabasePath => _database.Path;

    /// <inheritdoc />
    public Task WriteAsync(TelemetrySinkRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        ObjectDisposedException.ThrowIf(_disposed != 0, this);
        DateTimeOffset receivedAt = record.ReceivedAt ?? _timeProvider.GetUtcNow();
        return EnqueueAsync(WorkItem.ForRecord(record, receivedAt), cancellationToken);
    }

    /// <inheritdoc />
    public Task WriteRawFrameAsync(TelemetryRawFrame frame, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ObjectDisposedException.ThrowIf(_disposed != 0, this);
        return EnqueueAsync(WorkItem.ForRawFrame(frame), cancellationToken);
    }

    /// <summary>Waits until queued writes are committed.</summary>
    public Task FlushAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed != 0, this);
        return FlushCoreAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        try
        {
            await EnqueueAsync(WorkItem.Flush(), CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            _channel.Writer.TryComplete();
            _writerGate.Dispose();
            _database.Dispose();
        }
    }

    private async Task EnqueueAsync(WorkItem item, CancellationToken cancellationToken)
    {
        await _channel.Writer.WriteAsync(item, cancellationToken).ConfigureAwait(false);
        await DrainAsync(cancellationToken).ConfigureAwait(false);
        await item.Completion.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private Task FlushCoreAsync(CancellationToken cancellationToken) =>
        EnqueueAsync(WorkItem.Flush(), cancellationToken);

    private async Task DrainAsync(CancellationToken cancellationToken)
    {
        await _writerGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        List<WorkItem> batch = [];
        try
        {
            DrainAvailable(batch);
            if (batch.Count > 0 && batch.TrueForAll(static item => item.Kind != WorkKind.Flush) && batch.Count < _batchSize)
            {
                try
                {
                    await Task.Delay(_flushInterval, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                }

                DrainAvailable(batch);
            }

            if (batch.Count > 0)
            {
                Commit(batch);
            }
        }
        catch (Exception ex)
        {
            while (_channel.Reader.TryRead(out WorkItem? leftover))
            {
                leftover.Completion.TrySetException(ex);
            }

            foreach (WorkItem item in batch)
            {
                item.Completion.TrySetException(ex);
            }

            throw;
        }
        finally
        {
            _writerGate.Release();
        }
    }

    private void DrainAvailable(List<WorkItem> batch)
    {
        while (_channel.Reader.TryRead(out WorkItem? item))
        {
            batch.Add(item);
            if (item.Kind == WorkKind.Flush || batch.Count >= _batchSize)
            {
                Commit(batch);
            }
        }
    }

    private void Commit(List<WorkItem> batch)
    {
        using SqliteConnection connection = _database.OpenConnection();
        using SqliteTransaction transaction = connection.BeginTransaction();
        foreach (WorkItem item in batch)
        {
            switch (item.Kind)
            {
                case WorkKind.Record:
                    SqliteTelemetryWriter.InsertRecord(
                        connection,
                        transaction,
                        item.Record!,
                        item.ReceivedAt,
                        "live",
                        TelemetryContentHash.ForRecord(item.Record!));
                    break;
                case WorkKind.RawFrame:
                    SqliteTelemetryWriter.InsertRawFrame(
                        connection,
                        transaction,
                        item.Frame!,
                        TelemetryContentHash.ForRawFrame(item.Frame!.ReceivedAt, item.Frame.Payload));
                    break;
                case WorkKind.Flush:
                    break;
            }
        }

        transaction.Commit();
        foreach (WorkItem item in batch)
        {
            item.Completion.TrySetResult();
        }

        batch.Clear();
    }

    private enum WorkKind
    {
        Record,
        RawFrame,
        Flush,
    }

    private sealed class WorkItem
    {
        public required WorkKind Kind { get; init; }

        public TelemetrySinkRecord? Record { get; init; }

        public TelemetryRawFrame? Frame { get; init; }

        public DateTimeOffset ReceivedAt { get; init; }

        public TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public static WorkItem ForRecord(TelemetrySinkRecord record, DateTimeOffset receivedAt) => new()
        {
            Kind = WorkKind.Record,
            Record = record,
            ReceivedAt = receivedAt,
        };

        public static WorkItem ForRawFrame(TelemetryRawFrame frame) => new()
        {
            Kind = WorkKind.RawFrame,
            Frame = frame,
            ReceivedAt = frame.ReceivedAt,
        };

        public static WorkItem Flush() => new() { Kind = WorkKind.Flush };
    }
}
