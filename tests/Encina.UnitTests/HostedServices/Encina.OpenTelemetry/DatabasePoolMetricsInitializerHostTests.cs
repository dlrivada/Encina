using Encina.Database;
using Encina.OpenTelemetry;
using Microsoft.Extensions.Hosting;
using static Encina.UnitTests.HostedServices.OpenTelemetryHost.MetricsInitializerHostSupport;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>
/// Issue #4315: <see cref="DatabasePoolMetricsInitializer"/> on a real host. It is a one-shot
/// initializer, with no loop, no scope and no store call: the host tests prove that it registers the pool
/// gauges only when a health monitor is registered, that stopping logs no failure and that the host
/// can run it again.
/// </summary>
[Trait("Category", "Unit")]
public sealed class DatabasePoolMetricsInitializerHostTests
{
    private static IDatabaseHealthMonitor MonitorReading(Action onRead)
    {
        var monitor = Substitute.For<IDatabaseHealthMonitor>();
        monitor.ProviderName.Returns("host-test-provider");
        monitor.GetPoolStatistics().Returns(_ =>
        {
            onRead();
            return ConnectionPoolStats.CreateEmpty();
        });
        return monitor;
    }

    [Fact]
    public async Task HostStartWithAMonitor_RegistersTheGaugesThatReadThePool()
    {
        var reads = 0;
        var monitor = MonitorReading(() => Interlocked.Increment(ref reads));
        using var host = BuildHost<DatabasePoolMetricsInitializer>(s => s.AddSingleton(monitor));
        await host.StartAsync();

        ObserveEncinaGauges("Encina.db.");

        // The connections active, connections idle and utilization gauges each read the pool once.
        reads.ShouldBe(3);
        ShouldNotBeStopping(host);
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task HostStartWithoutAMonitor_StartsAndStopsCleanly()
    {
        using var host = BuildHost<DatabasePoolMetricsInitializer>();

        await host.StartAsync();
        ShouldNotBeStopping(host);
        await host.StopAsync();

        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task StopWithACancelledToken_DoesNotThrowBecauseNothingIsAwaited()
    {
        using var host = BuildHost<DatabasePoolMetricsInitializer>();
        await host.StartAsync();
        var service = host.Services.GetServices<IHostedService>().OfType<DatabasePoolMetricsInitializer>().Single();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Should.NotThrowAsync(() => service.StopAsync(cancelled.Token));

        await host.StopAsync();
    }

    [Fact]
    public async Task StartAfterStop_RunsTheInitializerAgain()
    {
        var reads = 0;
        var monitor = MonitorReading(() => Interlocked.Increment(ref reads));
        using var host = BuildHost<DatabasePoolMetricsInitializer>(s => s.AddSingleton(monitor));
        var service = host.Services.GetServices<IHostedService>().OfType<DatabasePoolMetricsInitializer>().Single();

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);
        await Should.NotThrowAsync(() => service.StartAsync(CancellationToken.None));
        await service.StopAsync(CancellationToken.None);

        ObserveEncinaGauges("Encina.db.");
        reads.ShouldBe(6);
    }
}
