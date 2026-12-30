using Encina.Diagnostics;
using Encina.Messaging;
using Encina.Messaging.Outbox;
using Encina.Testing.Fakes.Factories;
using Encina.Testing.Fakes.Stores;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.HostedServices.MessagingHost;

/// <summary>Issue #4312: the outbox processor on a real host, registered through the shared messaging registration.</summary>
[Trait("Category", "Unit")]
public sealed class OutboxProcessorBaseHostTests
{
    private const int CycleError = 11579;

    [Fact]
    public async Task AdvancingOneInterval_RunsTheNextCycleOnTheInjectedClock()
    {
        var store = new ScriptedOutbox((_, _) => Empty());
        await using var run = await StartAsync(store);
        await store.Calls.Of(1).WaitAsync(MessagingHostRun.Safety);

        await run.NextDelayAsync();
        await run.Advance();

        await store.Calls.Of(2).WaitAsync(MessagingHostRun.Safety);
        run.Records.ShouldNotContain(r => r.Id.Id == CycleError);
    }

    [Theory]
    [InlineData(typeof(OperationCanceledException))] // a store timeout, not the host stopping
    [InlineData(typeof(InvalidOperationException))]
    public async Task ThrowingFetch_IsAFailedCycle_AndTheNextOneRuns(Type thrown)
    {
        var store = new ScriptedOutbox((call, _) => call == 1
            ? throw (Exception)Activator.CreateInstance(thrown, MessagingHostRun.Secret)!
            : Empty());
        await using var run = await StartAsync(store);
        await store.Calls.Of(1).WaitAsync(MessagingHostRun.Safety);

        await Task.WhenAny(run.Logged(CycleError), WaitForStopAsync(run));

        run.IsStopping.ShouldBeFalse("a failing cycle must not stop the host");
        await run.NextDelayAsync();
        await run.Advance();
        await store.Calls.Of(2).WaitAsync(MessagingHostRun.Safety);
        run.Records.Single(r => r.Id.Id == CycleError).Exception.ShouldBeOfType<RedactedException>();
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task LeftFetch_IsLoggedByErrorCode_AndTheNextCycleRuns()
    {
        var store = new ScriptedOutbox((call, _) => call == 1
            ? Left<EncinaError, IEnumerable<IOutboxMessage>>(EncinaErrors.Create(MessagingHostRun.Code, MessagingHostRun.Secret))
            : Empty());
        await using var run = await StartAsync(store);

        await run.NextDelayAsync();
        await run.Advance();
        await store.Calls.Of(2).WaitAsync(MessagingHostRun.Safety);

        run.Records.Single(r => r.Id.Id == CycleError).Exception!.Message.ShouldContain(MessagingHostRun.Code);
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task ScopedAsyncOnlyDisposable_IsDisposedWithoutAnError()
    {
        var disposals = new MessagingHostRun.Signals();
        var store = new ScriptedOutbox((_, _) => Empty());
        await using var run = await StartAsync(store, disposals, probeThrows: false);

        // The cycle ends by disposing the scope: asynchronously, or with an error from a synchronous disposal.
        await Task.WhenAny(disposals.Of(1), run.Logged(CycleError)).WaitAsync(MessagingHostRun.Safety);

        run.Records.ShouldNotContain(r => r.Id.Id == CycleError);
        disposals.Of(1).IsCompletedSuccessfully.ShouldBeTrue();
    }

    [Fact]
    public async Task ThrowingScopeDisposal_IsAFailedCycle_AndTheNextOneRuns()
    {
        var disposals = new MessagingHostRun.Signals();
        var store = new ScriptedOutbox((_, _) => Empty());
        await using var run = await StartAsync(store, disposals, probeThrows: true);

        await run.NextDelayAsync();
        await run.Advance();
        await disposals.Of(2).WaitAsync(MessagingHostRun.Safety);

        run.IsStopping.ShouldBeFalse();
        run.Records.First(r => r.Id.Id == CycleError).Exception.ShouldBeOfType<RedactedException>();
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task StopDuringACycle_EndsTheLoopWithoutAnError()
    {
        var store = new ScriptedOutbox((_, token) =>
        {
            token.WaitHandle.WaitOne(MessagingHostRun.Safety).ShouldBeTrue("the stop never cancelled the cycle token");
            token.ThrowIfCancellationRequested();
            return Empty();
        }, offThread: true);
        await using var run = await StartAsync(store);
        await store.Calls.Of(1).WaitAsync(MessagingHostRun.Safety);

        await run.Host.StopAsync().WaitAsync(MessagingHostRun.Safety);

        run.Records.ShouldNotContain(r => r.Level >= LogLevel.Warning);
    }

    private static Either<EncinaError, IEnumerable<IOutboxMessage>> Empty()
        => Right<EncinaError, IEnumerable<IOutboxMessage>>([]);

    private static Task WaitForStopAsync(MessagingHostRun run)
    {
        var stopping = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        run.Host.Services.GetRequiredService<Microsoft.Extensions.Hosting.IHostApplicationLifetime>()
            .ApplicationStopping.Register(() => stopping.TrySetResult());
        return stopping.Task;
    }

    private static Task<MessagingHostRun> StartAsync(
        ScriptedOutbox store, MessagingHostRun.Signals? disposals = null, bool probeThrows = false)
        => MessagingHostRun.StartAsync(services =>
        {
            services.AddSingleton(Substitute.For<System.Data.IDbConnection>());
            services.AddSingleton(Substitute.For<IEncina>());
            var config = new MessagingConfiguration { UseOutbox = true };
            config.OutboxOptions.ProcessingInterval = MessagingHostRun.Interval;
            services.AddMessagingServicesCore<
                FakeOutboxStore, FakeOutboxMessageFactory, FakeInboxStore, StubInboxFactory, TestOutboxProcessor>(config);
            if (disposals is null)
            {
                services.AddScoped(_ => store.Instance);
            }
            else
            {
                services.AddScoped(_ => new ScopedProbe(disposals, probeThrows));
                services.AddScoped(provider =>
                {
                    provider.GetRequiredService<ScopedProbe>();
                    return store.Instance;
                });
            }
        });

    private sealed class TestOutboxProcessor(
        IServiceProvider serviceProvider,
        ILogger<TestOutboxProcessor> logger,
        OutboxOptions options,
        TimeProvider? timeProvider = null)
        : OutboxProcessorBase(serviceProvider, logger, options, timeProvider);

    private sealed class ScriptedOutbox
    {
        public ScriptedOutbox(
            Func<int, CancellationToken, Either<EncinaError, IEnumerable<IOutboxMessage>>> script, bool offThread = false)
        {
            Instance = Substitute.For<IOutboxStore>();
            Instance.GetPendingMessagesAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(info =>
            {
                var call = Calls.Next();
                var token = info.ArgAt<CancellationToken>(2);
                return offThread ? Task.Run(() => script(call, token)) : Task.FromResult(script(call, token));
            });
        }

        public IOutboxStore Instance { get; }

        public MessagingHostRun.Signals Calls { get; } = new();
    }
}
