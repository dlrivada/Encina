using System.Diagnostics.Metrics;
using System.Reflection;
using Encina.OpenTelemetry;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>
/// Shared plumbing of the host tests of issue #4316: a real <see cref="IHost"/> built through
/// <c>AddEncinaOpenTelemetry</c>, with scope (and by default build) validation, a fake clock and a log
/// capture.
/// </summary>
internal static class OpenTelemetryBHostHarness
{
    public static IHost Build(
        Action<IServiceCollection>? configure = null,
        bool validateScopes = true,
        bool validateOnBuild = true) =>
        new HostBuilder()
            .UseDefaultServiceProvider(options =>
            {
                options.ValidateScopes = validateScopes;
                options.ValidateOnBuild = validateOnBuild;
            })
            .ConfigureServices(services =>
            {
                services.AddLogging(logging => logging.AddFakeLogging());
                services.AddSingleton<TimeProvider>(new FakeTimeProvider());
                configure?.Invoke(services);
                services.AddEncinaOpenTelemetry();
            })
            .Build();

    public static TInitializer Initializer<TInitializer>(IHost host) =>
        host.Services.GetServices<IHostedService>().OfType<TInitializer>().Single();

    /// <summary>
    /// Whether the initializer holds a metrics instance. The no-op gauge callbacks an initializer
    /// creates are not observable from outside, and the static <c>Encina</c> meter is shared by every
    /// test of the run, so the field is the only deterministic evidence.
    /// </summary>
    public static bool HoldsMetrics(IHostedService initializer) =>
        initializer.GetType()
            .GetField("_metrics", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(initializer) is not null;

    public static void ShouldHaveLoggedNoWarningOrError(IHost host) =>
        host.Services.GetFakeLogCollector().GetSnapshot()
            .ShouldNotContain(record => record.Level >= LogLevel.Warning);

    public static void ShouldNotBeStopping(IHost host) =>
        host.Services.GetRequiredService<IHostApplicationLifetime>()
            .ApplicationStopping.IsCancellationRequested.ShouldBeFalse();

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
