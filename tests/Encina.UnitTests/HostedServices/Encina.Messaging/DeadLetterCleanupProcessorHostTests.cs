using Encina.Diagnostics;
using Encina.Messaging.DeadLetter;
using Encina.Testing.Fakes.Stores;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.HostedServices.MessagingHost;

/// <summary>Issue #4312: the dead letter cleanup processor on a real host, registered through <c>AddEncinaDeadLetterQueue</c>.</summary>
[Trait("Category", "Unit")]
public sealed class DeadLetterCleanupProcessorHostTests
{
    private const int CleanedUp = 11703;
    private const int CleanupError = 11707;

    [Fact]
    public async Task AdvancingOneInterval_RunsACleanup()
    {
        var store = new ScriptedDeadLetters((_, _) => Right<EncinaError, int>(2));
        await using var run = await StartAsync(store);

        await run.NextDelayAsync();
        await run.Advance();
        await run.Logged(CleanedUp);

        run.Records.ShouldNotContain(r => r.Id.Id == CleanupError);
    }

    [Theory]
    [InlineData(typeof(OperationCanceledException))] // a store timeout, not the host stopping
    [InlineData(typeof(InvalidOperationException))]
    public async Task ThrowingStore_IsAFailedCycle_AndTheNextOneRuns(Type thrown)
    {
        var store = new ScriptedDeadLetters((call, _) => call == 1
            ? throw (Exception)Activator.CreateInstance(thrown, MessagingHostRun.Secret)!
            : Right<EncinaError, int>(0));
        await using var run = await StartAsync(store);

        await RunTwoCyclesAsync(run, store);

        run.IsStopping.ShouldBeFalse();
        run.Records.Single(r => r.Id.Id == CleanupError).Exception.ShouldBeOfType<RedactedException>();
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task Left_IsLoggedByErrorCode_AndTheNextCycleRuns()
    {
        var store = new ScriptedDeadLetters((call, _) => call == 1
            ? Left<EncinaError, int>(EncinaErrors.Create(MessagingHostRun.Code, MessagingHostRun.Secret))
            : Right<EncinaError, int>(0));
        await using var run = await StartAsync(store);

        await RunTwoCyclesAsync(run, store);

        run.Records.Single(r => r.Id.Id == CleanupError).Exception!.Message.ShouldContain(MessagingHostRun.Code);
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task ThrowingScopeDisposal_IsAFailedCycle_AndTheNextOneRuns()
    {
        var disposals = new MessagingHostRun.Signals();
        var store = new ScriptedDeadLetters((_, _) => Right<EncinaError, int>(0));
        await using var run = await StartAsync(store, disposals);

        await RunTwoCyclesAsync(run, store);
        await disposals.Of(2).WaitAsync(MessagingHostRun.Safety);

        run.IsStopping.ShouldBeFalse();
        run.Records.First(r => r.Id.Id == CleanupError).Exception.ShouldBeOfType<RedactedException>();
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task StopDuringACleanup_EndsTheLoopWithoutAnError()
    {
        var store = new ScriptedDeadLetters((_, token) =>
        {
            token.WaitHandle.WaitOne(MessagingHostRun.Safety).ShouldBeTrue("the stop never cancelled the cleanup token");
            token.ThrowIfCancellationRequested();
            return Right<EncinaError, int>(0);
        }, offThread: true);
        await using var run = await StartAsync(store);
        await run.NextDelayAsync();
        await run.Advance();
        await store.Calls.Of(1).WaitAsync(MessagingHostRun.Safety);

        await run.Host.StopAsync().WaitAsync(MessagingHostRun.Safety);

        run.Records.ShouldNotContain(r => r.Level >= LogLevel.Warning);
    }

    private static async Task RunTwoCyclesAsync(MessagingHostRun run, ScriptedDeadLetters store)
    {
        for (var cycle = 1; cycle <= 2; cycle++)
        {
            await run.NextDelayAsync();
            await run.Advance();
            await store.Calls.Of(cycle).WaitAsync(MessagingHostRun.Safety);
        }
    }

    private static Task<MessagingHostRun> StartAsync(ScriptedDeadLetters store, MessagingHostRun.Signals? disposals = null)
        => MessagingHostRun.StartAsync(services =>
        {
            services.AddSingleton(Substitute.For<IEncina>());
            services.AddEncinaDeadLetterQueue<FakeDeadLetterStore, StubDeadLetterFactory>(options =>
            {
                options.EnableAutomaticCleanup = true;
                options.RetentionPeriod = TimeSpan.FromDays(30);
                options.CleanupInterval = MessagingHostRun.Interval;
            });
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

    private sealed class StubDeadLetterFactory : IDeadLetterMessageFactory
    {
        public IDeadLetterMessage Create(DeadLetterData data) => Substitute.For<IDeadLetterMessage>();
    }

    private sealed class ScriptedDeadLetters
    {
        public ScriptedDeadLetters(Func<int, CancellationToken, Either<EncinaError, int>> script, bool offThread = false)
        {
            Instance = Substitute.For<IDeadLetterStore>();
            Instance.DeleteExpiredAsync(Arg.Any<CancellationToken>()).Returns(info =>
            {
                var call = Calls.Next();
                var token = info.ArgAt<CancellationToken>(0);
                return offThread ? Task.Run(() => script(call, token)) : Task.FromResult(script(call, token));
            });
        }

        public IDeadLetterStore Instance { get; }

        public MessagingHostRun.Signals Calls { get; } = new();
    }
}
