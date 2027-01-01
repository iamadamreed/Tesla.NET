using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Tesla.Telemetry.Server;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace Tesla.Telemetry.Server.Tests;

public sealed class SqliteSinkIndependenceTests
{
    [Test]
    public async Task Jsonl_And_Sqlite_Sinks_Can_Be_Enabled_Independently()
    {
        string jsonl = Path.Combine(Path.GetTempPath(), "tesla-jsonl-" + Guid.NewGuid().ToString("N"));
        string sqlite = Path.Combine(Path.GetTempPath(), "tesla-sqlite-" + Guid.NewGuid().ToString("N") + ".db");
        Directory.CreateDirectory(jsonl);
        try
        {
            await AssertSinksAsync(jsonlDirectory: jsonl, jsonlEnabled: true, sqlitePath: sqlite, sqliteEnabled: true, jsonlExpected: true, sqliteExpected: true).ConfigureAwait(false);
            await AssertSinksAsync(jsonlDirectory: jsonl, jsonlEnabled: false, sqlitePath: sqlite, sqliteEnabled: true, jsonlExpected: false, sqliteExpected: true).ConfigureAwait(false);
            await AssertSinksAsync(jsonlDirectory: jsonl, jsonlEnabled: true, sqlitePath: sqlite, sqliteEnabled: false, jsonlExpected: true, sqliteExpected: false).ConfigureAwait(false);
        }
        finally
        {
            try
            {
                Directory.Delete(jsonl, recursive: true);
            }
            catch (IOException)
            {
            }

            foreach (string candidate in new[] { sqlite, sqlite + "-wal", sqlite + "-shm" })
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
    }

    private static async Task AssertSinksAsync(
        string jsonlDirectory,
        bool jsonlEnabled,
        string sqlitePath,
        bool sqliteEnabled,
        bool jsonlExpected,
        bool sqliteExpected)
    {
        TeslaTelemetryServerOptions options = new()
        {
            SharedSecret = "test-shared-secret",
            JsonLinesDirectory = jsonlDirectory,
            JsonLinesEnabled = jsonlEnabled,
            SqlitePath = sqlitePath,
            SqliteEnabled = sqliteEnabled,
        };

        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.WebHost.UseSetting("urls", string.Empty);
        builder.Services.AddTeslaTelemetryServer(configured =>
        {
            configured.Mode = options.Mode;
            configured.SharedSecret = options.SharedSecret;
            configured.JsonLinesDirectory = options.JsonLinesDirectory;
            configured.JsonLinesEnabled = options.JsonLinesEnabled;
            configured.SqlitePath = options.SqlitePath;
            configured.SqliteEnabled = options.SqliteEnabled;
        });
        WebApplication app = builder.Build();
        try
        {
            ITelemetrySink[] sinks = [.. app.Services.GetServices<ITelemetrySink>()];
            await Assert.That(sinks.Any(static sink => sink is JsonLinesFileTelemetrySink)).IsEqualTo(jsonlExpected);
            await Assert.That(sinks.Any(static sink => sink is SqliteTelemetrySink)).IsEqualTo(sqliteExpected);
        }
        finally
        {
            await app.DisposeAsync().ConfigureAwait(false);
        }
    }
}
