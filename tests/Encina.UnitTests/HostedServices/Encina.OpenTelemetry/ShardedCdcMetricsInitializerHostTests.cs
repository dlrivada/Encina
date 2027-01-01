using Encina.OpenTelemetry.Cdc;
using Microsoft.Extensions.Hosting;
using static Encina.UnitTests.HostedServices.OpenTelemetryHost.MetricsInitializerHostSupport;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>
/// Issue #4315: <see cref="ShardedCdcMetricsInitializer"/> on a real host. It is a one-shot
/// initializer, with no loop, no scope and no store call: the host tests prove that it registers the CDC
/// gauges only when the callbacks are registered, that stopping logs no failure and that the host can
/// run it again.
/// </summary>
[Collection(MetricsInitializerHostSupport.CollectionName)]
[Trait("Category", "Unit")]
public sealed class ShardedCdcMetricsInitializerHostTests
{
    private static ShardedCdcMetricsCallbacks CallbacksCounting(Action onRead) =>
        new(
            () =>
            {
                onRead();
                return 1;
            },
            () =>
            {
                onRead();
                return [("shard-host-test", 1.5)];
            });

    [Fact]
    public async Task HostStartWithCallbacks_RegistersTheGaugesThatCallThem()
    {
        var reads = 0;
        var callbacks = CallbacksCounting(() => Interlocked.Increment(ref reads));
        using var host = BuildHost<ShardedCdcMetricsInitializer>(s => s.AddSingleton(callbacks));
        await host.StartAsync();

        ObserveEncinaGauges("encina.cdc.sharded.");

        reads.ShouldBe(2);
        ShouldNotBeStopping(host);
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task FaultingPull_DoesNotStopTheHostAndTheNextPullCallsTheCallbacks()
    {
        var failing = true;
        var reads = 0;
        var callbacks = CallbacksCounting(() =>
        {
            if (Volatile.Read(ref failing))
            {
                throw new InvalidOperationException("host-test");
            }

            Interlocked.Increment(ref reads);
        });
        using var host = BuildHost<ShardedCdcMetricsInitializer>(s => s.AddSingleton(callbacks));
        await host.StartAsync();

        try
        {
            Should.Throw<AggregateException>(() => ObserveEncinaGauges("encina.cdc.sharded."));
        }
        finally
        {
            Volatile.Write(ref failing, false);
        }

        ObserveEncinaGauges("encina.cdc.sharded.");

        reads.ShouldBe(2);
        ShouldNotBeStopping(host);
        await host.StopAsync();
    }

    [Fact]
    public async Task HostStartWithoutCallbacks_RegistersNoGaugeAndStopsCleanly()
    {
        using var host = BuildHost<ShardedCdcMetricsInitializer>();
        var before = ObservableInstruments("encina.cdc.sharded.");

        await host.StartAsync();
        ObservableInstruments("encina.cdc.sharded.").Except(before).ShouldBeEmpty();
        ShouldNotBeStopping(host);
        await host.StopAsync();

        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task StopWithACancelledToken_DoesNotThrowBecauseNothingIsAwaited()
    {
        using var host = BuildHost<ShardedCdcMetricsInitializer>();
        await host.StartAsync();
        var service = host.Services.GetServices<IHostedService>().OfType<ShardedCdcMetricsInitializer>().Single();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Should.NotThrowAsync(() => service.StopAsync(cancelled.Token));

        await host.StopAsync();
    }

    [Fact]
    public async Task StartAfterStop_RunsTheInitializerAgain()
    {
        var reads = 0;
        var callbacks = CallbacksCounting(() => Interlocked.Increment(ref reads));
        using var host = BuildHost<ShardedCdcMetricsInitializer>(s => s.AddSingleton(callbacks));
        var service = host.Services.GetServices<IHostedService>().OfType<ShardedCdcMetricsInitializer>().Single();

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);
        await Should.NotThrowAsync(() => service.StartAsync(CancellationToken.None));
        await service.StopAsync(CancellationToken.None);

        ObserveEncinaGauges("encina.cdc.sharded.");
        reads.ShouldBe(4);
    }
}
