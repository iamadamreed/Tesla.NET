using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Server.Kestrel.Https;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Tesla.Telemetry.Server;

/// <summary>
/// Dependency-injection helpers for the Fleet Telemetry receiver.
/// </summary>
public static class TeslaTelemetryServiceCollectionExtensions
{
    /// <summary>
    /// Registers the telemetry receiver, certificate validator, and default sinks.
    /// </summary>
    public static IServiceCollection AddTeslaTelemetryServer(
        this IServiceCollection services,
        Action<TeslaTelemetryServerOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        TeslaTelemetryServerOptions options = new();
        configure?.Invoke(options);
        TeslaTelemetryServerOptionsValidator.Validate(options);

        services.TryAddSingleton(options);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(static sp =>
        {
            TeslaTelemetryServerOptions current = sp.GetRequiredService<TeslaTelemetryServerOptions>();
            IReadOnlyList<X509Certificate2> bundle = !string.IsNullOrWhiteSpace(current.CaBundlePath)
                ? TeslaVehicleCertificateBundle.LoadFromFile(current.CaBundlePath)
                : current.UseEngineeringCa
                    ? TeslaVehicleCertificateBundle.LoadEngineering()
                    : TeslaVehicleCertificateBundle.LoadProduction();
            return new VehicleCertificateValidator(bundle, sp.GetRequiredService<TimeProvider>());
        });
        services.TryAddSingleton<TelemetrySanityChecker>();
        RegisterDefaultSinks(services, options);

        services.TryAddSingleton(static sp => new TeslaTelemetryServer(
            sp.GetRequiredService<TeslaTelemetryServerOptions>(),
            sp.GetRequiredService<VehicleCertificateValidator>(),
            new CompositeTelemetrySink(sp.GetServices<ITelemetrySink>()),
            sp.GetRequiredService<TelemetrySanityChecker>(),
            sp.GetRequiredService<ILogger<TeslaTelemetryServer>>(),
            sp.GetRequiredService<TimeProvider>(),
            sp.GetService<ITelemetryCrossCheck>(),
            sp.GetServices<ITelemetryRawFrameSink>()));
        return services;
    }

    /// <summary>Maps the vehicle WebSocket and status endpoint.</summary>
    public static WebApplication MapTeslaTelemetryServer(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.UseWebSockets();
        app.Run(static context => context.RequestServices.GetRequiredService<TeslaTelemetryServer>().HandleAsync(context));
        return app;
    }

    /// <summary>Configures Kestrel for the selected authentication mode.</summary>
    public static void ConfigureTeslaTelemetryKestrel(this KestrelServerOptions kestrel, TeslaTelemetryServerOptions options)
    {
        ArgumentNullException.ThrowIfNull(kestrel);
        ArgumentNullException.ThrowIfNull(options);
        System.Net.IPAddress address = System.Net.IPAddress.Parse(
            string.Equals(options.ListenAddress, "localhost", StringComparison.OrdinalIgnoreCase) ? "127.0.0.1" : options.ListenAddress);

        if (options.Mode == TeslaTelemetryAuthMode.DirectMtls)
        {
            X509Certificate2 serverCertificate = LoadServerCertificate(options.ServerCertificatePath!, options.ServerCertificateKeyPath!);
            kestrel.Listen(address, options.Port, listen =>
            {
                listen.UseHttps(serverCertificate, https =>
                {
                    https.ClientCertificateMode = ClientCertificateMode.RequireCertificate;
                    https.ClientCertificateValidation = (_, _, _) => true;
                });
            });
            return;
        }

        kestrel.Listen(address, options.Port);
    }

    private static void RegisterDefaultSinks(IServiceCollection services, TeslaTelemetryServerOptions options)
    {
        services.TryAddSingleton<ChannelTelemetrySink>();
        services.TryAddSingleton<LoggingTelemetrySink>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ITelemetrySink, ChannelTelemetrySink>(
            static sp => sp.GetRequiredService<ChannelTelemetrySink>()));
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ITelemetrySink, LoggingTelemetrySink>(
            static sp => sp.GetRequiredService<LoggingTelemetrySink>()));

        if (options.JsonLinesEnabled && !string.IsNullOrWhiteSpace(options.JsonLinesDirectory))
        {
            string directory = options.JsonLinesDirectory;
            services.TryAddSingleton(_ => new JsonLinesFileTelemetrySink(directory));
            services.TryAddEnumerable(ServiceDescriptor.Singleton<ITelemetrySink, JsonLinesFileTelemetrySink>(
                static sp => sp.GetRequiredService<JsonLinesFileTelemetrySink>()));
        }

        if (!options.SqliteEnabled || string.IsNullOrWhiteSpace(options.SqlitePath))
        {
            return;
        }

        services.TryAddSingleton(static sp => new SqliteTelemetrySink(
            sp.GetRequiredService<TeslaTelemetryServerOptions>(),
            sp.GetRequiredService<TimeProvider>()));
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ITelemetrySink, SqliteTelemetrySink>(
            static sp => sp.GetRequiredService<SqliteTelemetrySink>()));
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ITelemetryRawFrameSink, SqliteTelemetrySink>(
            static sp => sp.GetRequiredService<SqliteTelemetrySink>()));
    }

    private static X509Certificate2 LoadServerCertificate(string certificatePath, string keyPath)
    {
        using X509Certificate2 pem = X509Certificate2.CreateFromPemFile(certificatePath, keyPath);
        X509KeyStorageFlags flags = OperatingSystem.IsWindows()
            ? X509KeyStorageFlags.Exportable | X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.PersistKeySet
            : X509KeyStorageFlags.Exportable;
        return X509CertificateLoader.LoadPkcs12(pem.Export(X509ContentType.Pkcs12), password: null, flags);
    }
}
