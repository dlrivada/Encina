using Encina.Diagnostics;
using Encina.Messaging;
using Encina.Messaging.Scheduling;
using Encina.Testing.Fakes.Factories;
using Encina.Testing.Fakes.Stores;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.HostedServices.MessagingHost;

/// <summary>Issue #4312: the scheduled message processor on a real host, registered through the messaging registration.</summary>
[Trait("Category", "Unit")]
public sealed class ScheduledMessageProcessorHostTests
{
    private const int Stopping = 11121;
    private const int BatchFailed = 11124;
    private const int CycleFailed = 11125;

    [Fact]
    public async Task AdvancingOneInterval_RunsTheNextCycleOnTheInjectedClock()
    {
        var store = new ScriptedSchedule((_, _) => Empty());
        await using var run = await StartAsync(store);

        await run.NextDelayAsync();
        await run.Advance();

        await store.Calls.Of(2).WaitAsync(MessagingHostRun.Safety);
        run.Records.ShouldNotContain(r => r.Id.Id == CycleFailed || r.Id.Id == BatchFailed);
    }

    [Theory]
    [InlineData(typeof(OperationCanceledException))] // a store timeout, not the host stopping
    [InlineData(typeof(InvalidOperationException))]
    public async Task ThrowingStore_IsAFailedCycle_AndTheNextOneRuns(Type thrown)
    {
        var store = new ScriptedSchedule((call, _) => call == 1
            ? throw (Exception)Activator.CreateInstance(thrown, MessagingHostRun.Secret)!
            : Empty());
        await using var run = await StartAsync(store);

        await run.NextDelayAsync();
        await run.Advance();
        await store.Calls.Of(2).WaitAsync(MessagingHostRun.Safety);

        run.IsStopping.ShouldBeFalse();
        run.Records.Single(r => r.Id.Id == CycleFailed).Exception.ShouldBeOfType<RedactedException>();
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task Left_IsLoggedByErrorCode_AndTheNextCycleRuns()
    {
        var store = new ScriptedSchedule((call, _) => call == 1
            ? Left<EncinaError, IEnumerable<IScheduledMessage>>(
                EncinaErrors.Create(MessagingHostRun.Code, MessagingHostRun.Secret))
            : Empty());
        await using var run = await StartAsync(store);

        await run.NextDelayAsync();
        await run.Advance();
        await store.Calls.Of(2).WaitAsync(MessagingHostRun.Safety);

        run.Records.Single(r => r.Id.Id == BatchFailed).Message.ShouldContain(MessagingHostRun.Code);
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task ThrowingScopeDisposal_IsAFailedCycle_AndTheNextOneRuns()
    {
        var disposals = new MessagingHostRun.Signals();
        var store = new ScriptedSchedule((_, _) => Empty());
        await using var run = await StartAsync(store, disposals);

        await run.NextDelayAsync();
        await run.Advance();
        await disposals.Of(2).WaitAsync(MessagingHostRun.Safety);

        run.IsStopping.ShouldBeFalse();
        run.Records.First(r => r.Id.Id == CycleFailed).Exception.ShouldBeOfType<RedactedException>();
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task StopDuringACycle_EndsTheLoopWithoutAnError()
    {
        var store = new ScriptedSchedule((_, token) =>
        {
            token.WaitHandle.WaitOne(MessagingHostRun.Safety).ShouldBeTrue("the stop never cancelled the cycle token");
            token.ThrowIfCancellationRequested();
            return Empty();
        }, offThread: true);
        await using var run = await StartAsync(store);
        await store.Calls.Of(1).WaitAsync(MessagingHostRun.Safety);

        await run.Host.StopAsync().WaitAsync(MessagingHostRun.Safety);

        run.Records.ShouldContain(r => r.Id.Id == Stopping);
        run.Records.ShouldNotContain(r => r.Level >= LogLevel.Warning);
        run.Host.Services.GetServices<IHostedService>().OfType<ScheduledMessageProcessor>().Single()
            .ExecuteTask!.IsCompletedSuccessfully.ShouldBeTrue();
    }

    private static Either<EncinaError, IEnumerable<IScheduledMessage>> Empty()
        => Right<EncinaError, IEnumerable<IScheduledMessage>>([]);

    private static Task<MessagingHostRun> StartAsync(ScriptedSchedule store, MessagingHostRun.Signals? disposals = null)
        => MessagingHostRun.StartAsync(services =>
        {
            services.AddSingleton(Substitute.For<System.Data.IDbConnection>());
            services.AddSingleton(Substitute.For<IEncina>());
            var config = new MessagingConfiguration { UseScheduling = true };
            config.SchedulingOptions.ProcessingInterval = MessagingHostRun.Interval;
            services.AddMessagingServices<
                FakeOutboxStore, FakeOutboxMessageFactory, FakeInboxStore, StubInboxFactory, FakeSagaStore,
                StubSagaFactory, FakeScheduledMessageStore, StubScheduledFactory, UnusedProcessor>(config);
            if (disposals is null)
            {
                services.AddScoped(_ => store.Instance);
            }
            else
            {
                services.AddScoped(_ => new ScopedProbe(disposals, throws: true));
                services.AddScoped(provider =>
                {
                    provider.GetRequiredService<ScopedProbe>();
                    return store.Instance;
                });
            }
        });

    /// <summary>The outbox is off, so the registration never adds its processor.</summary>
    private sealed class UnusedProcessor : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class ScriptedSchedule
    {
        public ScriptedSchedule(
            Func<int, CancellationToken, Either<EncinaError, IEnumerable<IScheduledMessage>>> script, bool offThread = false)
        {
            Instance = Substitute.For<IScheduledMessageStore>();
            Instance.GetDueMessagesAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(info =>
            {
                var call = Calls.Next();
                var token = info.ArgAt<CancellationToken>(2);
                return offThread ? Task.Run(() => script(call, token)) : Task.FromResult(script(call, token));
            });
        }

        public IScheduledMessageStore Instance { get; }

        public MessagingHostRun.Signals Calls { get; } = new();
    }
}
