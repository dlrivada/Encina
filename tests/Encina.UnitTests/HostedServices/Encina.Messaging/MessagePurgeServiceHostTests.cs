using Encina.Diagnostics;
using Encina.Messaging;
using Encina.Messaging.Inbox;
using Encina.Testing.Fakes.Factories;
using Encina.Testing.Fakes.Stores;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.HostedServices.MessagingHost;

/// <summary>Issue #4312: the message purge service on a real host, registered through the messaging registration.</summary>
[Trait("Category", "Unit")]
public sealed class MessagePurgeServiceHostTests
{
    private const int CycleFailed = 10910;
    private const int CycleException = 10911;

    [Fact]
    public async Task AdvancingOneInterval_RunsTheNextCycle()
    {
        var store = new ScriptedInbox((_, _) => Empty());
        await using var run = await StartAsync(store);

        await RunTwoCyclesAsync(run, store);

        run.Records.ShouldNotContain(r => r.Level >= LogLevel.Warning);
    }

    [Theory]
    [InlineData(typeof(OperationCanceledException))] // a store timeout, not the host stopping
    [InlineData(typeof(InvalidOperationException))]
    public async Task ThrowingStore_IsAFailedCycle_AndTheNextOneRuns(Type thrown)
    {
        var store = new ScriptedInbox((call, _) => call == 1
            ? throw (Exception)Activator.CreateInstance(thrown, MessagingHostRun.Secret)!
            : Empty());
        await using var run = await StartAsync(store);

        await RunTwoCyclesAsync(run, store);

        run.IsStopping.ShouldBeFalse();
        run.Records.Single(r => r.Id.Id == CycleException).Exception.ShouldBeOfType<RedactedException>();
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task Left_IsLoggedByErrorCode_AndTheNextCycleRuns()
    {
        var store = new ScriptedInbox((call, _) => call == 1
            ? Left<EncinaError, IEnumerable<IInboxMessage>>(
                EncinaErrors.Create(MessagingHostRun.Code, MessagingHostRun.Secret))
            : Empty());
        await using var run = await StartAsync(store);

        await RunTwoCyclesAsync(run, store);

        run.Records.Single(r => r.Id.Id == CycleFailed).Message.ShouldContain(MessagingHostRun.Code);
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task ThrowingScopeDisposal_IsAFailedCycle_AndTheNextOneRuns()
    {
        var disposals = new MessagingHostRun.Signals();
        var store = new ScriptedInbox((_, _) => Empty());
        await using var run = await StartAsync(store, disposals);

        await RunTwoCyclesAsync(run, store);
        await disposals.Of(2).WaitAsync(MessagingHostRun.Safety);

        run.IsStopping.ShouldBeFalse();
        run.Records.First(r => r.Id.Id == CycleException).Exception.ShouldBeOfType<RedactedException>();
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task StopDuringACycle_EndsTheLoopWithoutAnError()
    {
        var store = new ScriptedInbox((_, token) =>
        {
            token.WaitHandle.WaitOne(MessagingHostRun.Safety).ShouldBeTrue("the stop never cancelled the cycle token");
            token.ThrowIfCancellationRequested();
            return Empty();
        }, offThread: true);
        await using var run = await StartAsync(store);
        await run.NextDelayAsync();
        await run.Advance();
        await store.Calls.Of(1).WaitAsync(MessagingHostRun.Safety);

        await run.Host.StopAsync().WaitAsync(MessagingHostRun.Safety);

        run.Records.ShouldNotContain(r => r.Level >= LogLevel.Warning);
    }

    private static Either<EncinaError, IEnumerable<IInboxMessage>> Empty()
        => Right<EncinaError, IEnumerable<IInboxMessage>>([]);

    // The first delay is the start-up jitter, shorter than the interval the clock advances by.
    private static async Task RunTwoCyclesAsync(MessagingHostRun run, ScriptedInbox store)
    {
        for (var cycle = 1; cycle <= 2; cycle++)
        {
            await run.NextDelayAsync();
            await run.Advance();
            await store.Calls.Of(cycle).WaitAsync(MessagingHostRun.Safety);
        }
    }

    private static Task<MessagingHostRun> StartAsync(ScriptedInbox store, MessagingHostRun.Signals? disposals = null)
        => MessagingHostRun.StartAsync(services =>
        {
            services.AddSingleton(Substitute.For<System.Data.IDbConnection>());
            var config = new MessagingConfiguration { UseInbox = true };
            config.InboxOptions.PurgeInterval = MessagingHostRun.Interval;
            services.AddMessagingServicesCore<
                FakeOutboxStore, FakeOutboxMessageFactory, FakeInboxStore, StubInboxFactory, UnusedProcessor>(config);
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

    private sealed class ScriptedInbox
    {
        public ScriptedInbox(
            Func<int, CancellationToken, Either<EncinaError, IEnumerable<IInboxMessage>>> script, bool offThread = false)
        {
            Instance = Substitute.For<IInboxStore>();
            Instance.GetExpiredMessagesAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(info =>
            {
                var call = Calls.Next();
                var token = info.ArgAt<CancellationToken>(1);
                return offThread ? Task.Run(() => script(call, token)) : Task.FromResult(script(call, token));
            });
        }

        public IInboxStore Instance { get; }

        public MessagingHostRun.Signals Calls { get; } = new();
    }
}
