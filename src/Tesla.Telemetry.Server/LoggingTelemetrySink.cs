using Microsoft.Extensions.Logging;

namespace Tesla.Telemetry.Server;

/// <summary>
/// Writes decoded records to <see cref="ILogger"/>.
/// </summary>
public sealed partial class LoggingTelemetrySink : ITelemetrySink
{
    private readonly ILogger<LoggingTelemetrySink> _logger;

    /// <summary>Initializes the sink.</summary>
    public LoggingTelemetrySink(ILogger<LoggingTelemetrySink> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    /// <inheritdoc />
    public Task WriteAsync(TelemetrySinkRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        LogRecord(_logger, record.Vin, record.Kind, record.CreatedAt, record.Fields.Count, record.Anomalies.Count);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "telemetry vin={Vin} kind={Kind} created_at={CreatedAt} fields={FieldCount} anomalies={AnomalyCount}")]
    private static partial void LogRecord(ILogger logger, string vin, string kind, DateTimeOffset? createdAt, int fieldCount, int anomalyCount);
}
