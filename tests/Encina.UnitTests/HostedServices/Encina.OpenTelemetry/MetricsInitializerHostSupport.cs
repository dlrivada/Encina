using System.Diagnostics.Metrics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Testing;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>
/// Shared plumbing of the host tests of the Encina.OpenTelemetry metrics initializers: a real
/// <see cref="IHost"/> that runs one initializer, a log capture and a <see cref="MeterListener"/> that
/// pulls the observable gauges, so a test sees the effect of <c>StartAsync</c> on the host and not on a
/// hand-built instance.
/// </summary>
internal static class MetricsInitializerHostSupport
{
    /// <summary>Builds a host that runs <typeparamref name="TInitializer"/> with fake logging.</summary>
    public static IHost BuildHost<TInitializer>(Action<IServiceCollection>? configure = null)
        where TInitializer : class, IHostedService
    {
        return new HostBuilder()
            .ConfigureServices(services =>
            {
                services.AddLogging(logging => logging.AddFakeLogging());
                configure?.Invoke(services);
                services.AddHostedService<TInitializer>();
            })
            .Build();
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
    /// Pulls every observable instrument of the <c>Encina</c> meter once, which invokes the gauge
    /// callbacks the initializers registered.
    /// </summary>
    public static void ObserveEncinaGauges()
    {
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, meterListener) =>
            {
                if (instrument.IsObservable && instrument.Meter.Name == "Encina")
                {
                    meterListener.EnableMeasurementEvents(instrument);
                }
            }
        };
        listener.Start();
        listener.RecordObservableInstruments();
    }
}
