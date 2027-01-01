using Encina.OpenTelemetry.Cdc;
using static Encina.UnitTests.HostedServices.OpenTelemetryHost.OpenTelemetryBHostHarness;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>
/// Issue #4315: <see cref="ShardedCdcMetricsInitializer"/> on a real host. It is a one-shot
/// initializer, with no loop, no scope and no store call: the host tests prove that it registers the CDC
/// gauges only when the callbacks are registered, that stopping logs no failure and that the host can
/// run it again.
/// </summary>
[Collection(OpenTelemetryGaugeHostGroup.Name)]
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
        using var host = Build(s => s.AddSingleton(callbacks));
        await host.StartAsync();

        ObserveEncinaGauges("encina.cdc.sharded.");

        reads.ShouldBe(2);
        ShouldNotBeStopping(host);
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task FailingRead_ReachesTheReaderAndTheNextReadWorks()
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
        using var host = Build(s => s.AddSingleton(callbacks));
        await host.StartAsync();

        // The read runs on the test thread, not inside the host: this proves that the failure reaches the
        // reader, not that the host is resilient. The gauge stays on the static meter, so it is disarmed
        // even if the assertion fails.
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
        await host.StopAsync();
    }

    [Fact]
    public async Task HostStartWithoutCallbacks_RegistersNoGaugeAndStopsCleanly()
    {
        using var host = Build();
        var initializer = Initializer<ShardedCdcMetricsInitializer>(host);
        var before = ObservableInstruments("encina.cdc.sharded.");

        await host.StartAsync();
        HoldsMetrics(initializer).ShouldBeFalse();
        ObservableInstruments("encina.cdc.sharded.").Except(before).ShouldBeEmpty();
        ShouldNotBeStopping(host);
        await host.StopAsync();

        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task StopWithACancelledToken_DoesNotThrowBecauseNothingIsAwaited()
    {
        using var host = Build();
        await host.StartAsync();
        var service = Initializer<ShardedCdcMetricsInitializer>(host);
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
        using var host = Build(s => s.AddSingleton(callbacks));
        var service = Initializer<ShardedCdcMetricsInitializer>(host);

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);
        await Should.NotThrowAsync(() => service.StartAsync(CancellationToken.None));
        await service.StopAsync(CancellationToken.None);

        ObserveEncinaGauges("encina.cdc.sharded.");

        // Pins today's behaviour, the defect #5934: the gauges on the static meter outlive the host, so a
        // restart registers a second set.
        reads.ShouldBe(4);
    }
}
