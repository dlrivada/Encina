using System.Diagnostics.Metrics;
using System.Reflection;
using Encina.OpenTelemetry;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>
/// Shared plumbing of the host tests of issues #4315 and #4316: a real <see cref="IHost"/> built through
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
    /// Pulls once the observable instruments of the <c>Encina</c> meter whose name starts with
    /// <paramref name="namePrefix"/> (all of them by default). The meter is static, so a prefix keeps the
    /// gauges that other tests of the process registered, and their callbacks, out of the pull.
    /// </summary>
    public static void ObserveEncinaGauges(string namePrefix = "")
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

/// <summary>
/// Defines the collection of the host tests that count gauge reads. It does not run in parallel with other
/// collections: the <c>Encina</c> meter is static, so a concurrent test would pull this test's gauges and
/// the reverse.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class OpenTelemetryGaugeHostGroup
{
    /// <summary>The name of the collection.</summary>
    public const string Name = "OpenTelemetry-MetricsInitializerHosts";
}
