using Encina.Messaging.Diagnostics;
using Encina.OpenTelemetry.MessagingStores;
using Microsoft.Extensions.Hosting;
using static Encina.UnitTests.HostedServices.OpenTelemetryHost.MetricsInitializerHostSupport;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>
/// Issue #4315: <see cref="MessagingStoreMetricsInitializer"/> on a real host. It is a one-shot
/// initializer, with no loop, no scope and no store call: the host tests prove that it registers the
/// outbox and saga gauges when the callbacks are registered, that it starts without them, that stopping
/// logs no failure and that the host can run it again.
/// </summary>
[Collection(MetricsInitializerHostSupport.CollectionName)]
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
        using var host = BuildHost<MessagingStoreMetricsInitializer>(s => s.AddSingleton(callbacks));
        await host.StartAsync();

        ObserveEncinaGauges("encina.outbox.pending_count");
        ObserveEncinaGauges("encina.saga.active_count");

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
        long Read() => Volatile.Read(ref failing)
            ? throw new InvalidOperationException("host-test")
            : Interlocked.Increment(ref reads);
        var callbacks = new MessagingStoreMetricsCallbacks(Read, Read);
        using var host = BuildHost<MessagingStoreMetricsInitializer>(s => s.AddSingleton(callbacks));
        await host.StartAsync();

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
        ShouldNotBeStopping(host);
        await host.StopAsync();
    }

    [Fact]
    public async Task HostStartWithoutCallbacks_StartsAndStopsWithoutGauges()
    {
        using var host = BuildHost<MessagingStoreMetricsInitializer>();
        var outboxBefore = ObservableInstruments("encina.outbox.");
        var sagaBefore = ObservableInstruments("encina.saga.");

        await host.StartAsync();
        ObservableInstruments("encina.outbox.").Except(outboxBefore).ShouldBeEmpty();
        ObservableInstruments("encina.saga.").Except(sagaBefore).ShouldBeEmpty();
        ShouldNotBeStopping(host);
        await host.StopAsync();

        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task StopWithACancelledToken_DoesNotThrowBecauseNothingIsAwaited()
    {
        using var host = BuildHost<MessagingStoreMetricsInitializer>();
        await host.StartAsync();
        var service = host.Services.GetServices<IHostedService>().OfType<MessagingStoreMetricsInitializer>().Single();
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
        using var host = BuildHost<MessagingStoreMetricsInitializer>(s => s.AddSingleton(callbacks));
        var service = host.Services.GetServices<IHostedService>().OfType<MessagingStoreMetricsInitializer>().Single();

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);
        await Should.NotThrowAsync(() => service.StartAsync(CancellationToken.None));
        await service.StopAsync(CancellationToken.None);

        ObserveEncinaGauges("encina.outbox.pending_count");
        ObserveEncinaGauges("encina.saga.active_count");
        reads.ShouldBe(4);
    }
}
