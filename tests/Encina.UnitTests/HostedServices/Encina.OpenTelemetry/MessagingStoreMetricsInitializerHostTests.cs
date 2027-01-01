using Encina.Messaging.Diagnostics;
using Encina.OpenTelemetry.MessagingStores;
using static Encina.UnitTests.HostedServices.OpenTelemetryHost.OpenTelemetryBHostHarness;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>
/// Issue #4315: <see cref="MessagingStoreMetricsInitializer"/> on a real host. It is a one-shot
/// initializer, with no loop, no scope and no store call: the host tests prove that it registers the
/// outbox and saga gauges when the callbacks are registered, that it creates the metrics without them, that
/// stopping logs no failure and that the host can run it again.
/// </summary>
[Collection(OpenTelemetryGaugeHostGroup.Name)]
[Trait("Category", "Unit")]
public sealed class MessagingStoreMetricsInitializerHostTests
{
    [Fact]
    public async Task HostStartWithCallbacks_RegistersTheGaugesThatCallThem()
    {
        var reads = 0;
        var callbacks = new MessagingStoreMetricsCallbacks(
            () => Interlocked.Increment(ref reads),
            () => Interlocked.Increment(ref reads));
        using var host = Build(s => s.AddSingleton(callbacks));
        await host.StartAsync();

        ObserveEncinaGauges("encina.outbox.pending_count");
        ObserveEncinaGauges("encina.saga.active_count");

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
        long Read() => Volatile.Read(ref failing)
            ? throw new InvalidOperationException("host-test")
            : Interlocked.Increment(ref reads);
        var callbacks = new MessagingStoreMetricsCallbacks(Read, Read);
        using var host = Build(s => s.AddSingleton(callbacks));
        await host.StartAsync();

        // The read runs on the test thread, not inside the host: this proves that the failure reaches the
        // reader, not that the host is resilient. The gauge stays on the static meter, so it is disarmed
        // even if the assertion fails.
        try
        {
            Should.Throw<AggregateException>(() => ObserveEncinaGauges("encina.outbox.pending_count"));
        }
        finally
        {
            Volatile.Write(ref failing, false);
        }

        ObserveEncinaGauges("encina.outbox.pending_count");

        reads.ShouldBe(1);
        await host.StopAsync();
    }

    [Fact]
    public async Task HostStartWithoutCallbacks_CreatesTheMetricsWithoutGauges()
    {
        using var host = Build();
        var initializer = Initializer<MessagingStoreMetricsInitializer>(host);
        var outboxBefore = ObservableInstruments("encina.outbox.");
        var sagaBefore = ObservableInstruments("encina.saga.");
        HoldsMetrics(initializer).ShouldBeFalse();

        await host.StartAsync();
        HoldsMetrics(initializer).ShouldBeTrue();
        ObservableInstruments("encina.outbox.").Except(outboxBefore).ShouldBeEmpty();
        ObservableInstruments("encina.saga.").Except(sagaBefore).ShouldBeEmpty();
        ShouldNotBeStopping(host);
        await host.StopAsync();

        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task StopWithACancelledToken_DoesNotThrowBecauseNothingIsAwaited()
    {
        using var host = Build();
        await host.StartAsync();
        var service = Initializer<MessagingStoreMetricsInitializer>(host);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Should.NotThrowAsync(() => service.StopAsync(cancelled.Token));

        await host.StopAsync();
    }

    [Fact]
    public async Task StartAfterStop_RunsTheInitializerAgain()
    {
        var reads = 0;
        var callbacks = new MessagingStoreMetricsCallbacks(
            () => Interlocked.Increment(ref reads),
            () => Interlocked.Increment(ref reads));
        using var host = Build(s => s.AddSingleton(callbacks));
        var service = Initializer<MessagingStoreMetricsInitializer>(host);

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);
        await Should.NotThrowAsync(() => service.StartAsync(CancellationToken.None));
        await service.StopAsync(CancellationToken.None);

        ObserveEncinaGauges("encina.outbox.pending_count");
        ObserveEncinaGauges("encina.saga.active_count");

        // Pins today's behaviour, the defect #5934: the gauges on the static meter outlive the host, so a
        // restart registers a second set.
        reads.ShouldBe(4);
    }
}
