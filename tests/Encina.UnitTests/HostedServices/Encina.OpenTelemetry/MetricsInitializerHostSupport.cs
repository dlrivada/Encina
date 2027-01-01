using System.Diagnostics.Metrics;
using Encina.OpenTelemetry;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Testing;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>
/// Shared plumbing of the host tests of the Encina.OpenTelemetry metrics initializers: a real
/// <see cref="IHost"/> built through <c>AddEncinaOpenTelemetry</c>, a log capture and a
/// <see cref="MeterListener"/> that pulls the observable gauges, so a test sees the effect of
/// <c>StartAsync</c> on the host and not on a hand-built instance.
/// </summary>
internal static class MetricsInitializerHostSupport
{
    /// <summary>
    /// The test collection of the host tests. It does not run in parallel with other collections: the
    /// <c>Encina</c> meter is static, so a concurrent test would pull this test's gauges and the reverse.
    /// </summary>
    public const string CollectionName = "OpenTelemetry-MetricsInitializerHosts";

    /// <summary>
    /// Gets the published <c>Encina</c> instruments that start with a prefix. The meter is static, so the
    /// result includes the instruments of earlier hosts: it is no proof that the current host created
    /// one. An observable instrument is never reused, so the difference between two results is what the
    /// code in between registered.
    /// </summary>
    public static IReadOnlyList<Instrument> PublishedInstruments(string namePrefix)
    {
        var instruments = new List<Instrument>();
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, _) =>
            {
                if (instrument.Meter.Name == "Encina"
                    && instrument.Name.StartsWith(namePrefix, StringComparison.Ordinal))
                {
                    instruments.Add(instrument);
                }
            }
        };
        listener.Start();
        return instruments;
    }

    /// <summary>Gets the observable instruments among <see cref="PublishedInstruments"/>.</summary>
    public static IReadOnlyList<Instrument> ObservableInstruments(string namePrefix) =>
        [.. PublishedInstruments(namePrefix).Where(instrument => instrument.IsObservable)];

    /// <summary>
    /// Builds a host with the public registration and fake logging, and fails if it does not
    /// register <typeparamref name="TInitializer"/>.
    /// </summary>
    public static IHost BuildHost<TInitializer>(Action<IServiceCollection>? configure = null)
        where TInitializer : class, IHostedService
    {
        var host = new HostBuilder()
            .ConfigureServices(services =>
            {
                services.AddLogging(logging => logging.AddFakeLogging());
                configure?.Invoke(services);
                services.AddEncinaOpenTelemetry();
            })
            .Build();

        host.Services.GetServices<IHostedService>().OfType<TInitializer>().Count().ShouldBe(1);
        return host;
    }

    /// <summary>Gets the log records the host captured.</summary>
    public static IReadOnlyList<FakeLogRecord> Records(IHost host) =>
        host.Services.GetFakeLogCollector().GetSnapshot();

    /// <summary>Asserts the stopped host logged neither a warning nor an error.</summary>
    public static void ShouldHaveLoggedNoWarningOrError(IHost host) =>
        Records(host).ShouldNotContain(r => r.Level >= LogLevel.Warning);

    /// <summary>Asserts the host has not asked the application to stop.</summary>
    public static void ShouldNotBeStopping(IHost host) =>
        host.Services.GetRequiredService<IHostApplicationLifetime>()
            .ApplicationStopping.IsCancellationRequested.ShouldBeFalse();

    /// <summary>
    /// Pulls once the observable instruments of the <c>Encina</c> meter whose name starts with
    /// <paramref name="namePrefix"/>. The meter is static, so a prefix keeps the gauges that other
    /// tests of the process registered, and their callbacks, out of the pull.
    /// </summary>
    public static void ObserveEncinaGauges(string namePrefix)
    {
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, meterListener) =>
            {
                if (instrument.IsObservable
                    && instrument.Meter.Name == "Encina"
                    && instrument.Name.StartsWith(namePrefix, StringComparison.Ordinal))
                {
                    meterListener.EnableMeasurementEvents(instrument);
                }
            }
        };
        listener.Start();
        listener.RecordObservableInstruments();
    }
}

/// <summary>Defines the non-parallel collection of the metrics initializer host tests.</summary>
[CollectionDefinition(MetricsInitializerHostSupport.CollectionName, DisableParallelization = true)]
public sealed class MetricsInitializerHostGroup;
