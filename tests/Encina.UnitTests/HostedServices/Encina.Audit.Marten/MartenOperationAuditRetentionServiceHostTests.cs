#pragma warning disable CA2012 // NSubstitute ValueTask stubbing pattern

using Encina.Audit.Marten;
using Encina.Diagnostics;
using Encina.Security.Audit;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.HostedServices.AuditMartenHost;

/// <summary>
/// Issue #4295: the retention service on a real host. A failing cycle never stops the host, a stop is not a failure,
/// and neither a returned error message nor an exception message reaches the log.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Provider", "Marten")]
public sealed class MartenOperationAuditRetentionServiceHostTests
{
    private const string Secret = "secret-payload-4295";
    private const string Code = "audit.test_purge_failed";
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);
    private static readonly TimeSpan Safety = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task AdvancingOneInterval_RunsAPurgeCycle()
    {
        var store = new ScriptedStore((_, _) => Right<EncinaError, int>(1));
        await using var run = await RunningService.StartAsync(store);

        await run.AdvanceAsync(store.Call(1));

        store.Calls.ShouldBe(1);
        store.Cutoffs[0].ShouldBe(run.Time.GetUtcNow().UtcDateTime - TimeSpan.FromDays(30));
    }

    [Fact]
    public async Task Left_IsLoggedAsAFailedRetentionCycleByCode_AndTheNextCycleRetries()
    {
        var store = new ScriptedStore((call, _) => call == 1
            ? Left<EncinaError, int>(EncinaErrors.Create(Code, Secret))
            : Right<EncinaError, int>(0));
        await using var run = await RunningService.StartAsync(store);

        await run.AdvanceAsync(store.Call(1));
        await run.AdvanceAsync(store.Call(2));

        var failure = run.Records.Single(r => r.Level == LogLevel.Error);
        failure.Id.Id.ShouldBe(11337);
        failure.Message.ShouldContain("Retention purge cycle failed");
        failure.Message.ShouldContain(Code);
        failure.Message.ShouldNotContain(Guid.Empty.ToString());
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Theory]
    [InlineData(typeof(InvalidOperationException))]
    [InlineData(typeof(OperationCanceledException))] // a store timeout, not the host stopping
    public async Task ThrowingStore_DoesNotStopTheHost_AndTheNextCycleRuns(Type thrown)
    {
        var store = new ScriptedStore((call, _) => call == 1
            ? throw (Exception)Activator.CreateInstance(thrown, Secret)!
            : Right<EncinaError, int>(0));
        await using var run = await RunningService.StartAsync(store);

        await run.AdvanceAsync(store.Call(1));
        await run.AdvanceAsync(store.Call(2));

        run.Lifetime.ApplicationStopping.IsCancellationRequested.ShouldBeFalse();
        var failure = run.Records.Single(r => r.Level == LogLevel.Error);
        failure.Id.Id.ShouldBe(11333);
        failure.Exception.ShouldBeOfType<RedactedException>();
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task ThrowingScopeDisposal_IsAFailedCycle_AndTheNextCycleRuns()
    {
        var store = new ScriptedStore((_, _) => Right<EncinaError, int>(0));
        await using var run = await RunningService.StartAsync(
            store,
            services => services.AddScoped<IOperationAuditStore>(provider =>
            {
                provider.GetRequiredService<ThrowingDisposable>();
                return store.Instance;
            }).AddScoped<ThrowingDisposable>());

        await run.AdvanceAsync(store.Call(1));
        await run.AdvanceAsync(store.Call(2));

        run.Lifetime.ApplicationStopping.IsCancellationRequested.ShouldBeFalse();
        var failure = run.Records.First(r => r.Level == LogLevel.Error);
        failure.Id.Id.ShouldBe(11333);
        failure.Exception.ShouldBeOfType<RedactedException>();
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Theory]
    [InlineData("left")]
    [InlineData("throws")]
    [InlineData("completes")]
    public async Task StopDuringACycle_ReturnsWithoutLoggingAFailure(string outcome)
    {
        // The store blocks until the stop cancels its token, then returns a Left, throws because of it or completes.
        var store = new ScriptedStore((_, token) =>
        {
            token.WaitHandle.WaitOne(Safety).ShouldBeTrue("the stop never cancelled the purge token");
            if (outcome == "throws")
            {
                token.ThrowIfCancellationRequested();
            }

            return outcome == "completes"
                ? Right<EncinaError, int>(2)
                : Left<EncinaError, int>(EncinaErrors.Create(Code, Secret));
        });
        await using var run = await RunningService.StartAsync(store);
        await run.AdvanceAsync(store.Call(1));

        await run.Host.StopAsync().WaitAsync(Safety);

        run.Service.ExecuteTask!.IsCanceled.ShouldBeTrue();
        run.Records.ShouldNotContain(r => r.Level >= LogLevel.Warning);
        run.Records.ShouldContain(r => r.Id.Id == 11331);
        run.Records.Any(r => r.Id.Id == 11332).ShouldBe(outcome == "completes"); // a finished purge is still reported
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1194)]
    public void AutoPurgeWithAnIntervalTheTimerCannotTake_FailsAtRegistration(int hours)
    {
        var services = new ServiceCollection();

        var ex = Should.Throw<OptionsValidationException>(() => services.AddEncinaAuditMarten(o =>
        {
            o.EnableAutoPurge = true;
            o.PurgeIntervalHours = hours;
        }));

        ex.Failures.ShouldContain(MartenOperationAuditOptionsValidator.PurgeIntervalOutOfRangeMessage);
    }

    [Fact]
    public void LargestAcceptedInterval_IsAcceptedByTheTimer()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1193), new FakeTimeProvider());

        Should.Throw<ArgumentOutOfRangeException>(
            () => new PeriodicTimer(TimeSpan.FromHours(1194), new FakeTimeProvider()));
    }

    private sealed class ThrowingDisposable : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => throw new InvalidOperationException(Secret);
    }

    private sealed class SignallingTimeProvider : FakeTimeProvider
    {
        public TaskCompletionSource TimerCreated { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = base.CreateTimer(callback, state, dueTime, period);
            TimerCreated.TrySetResult();
            return timer;
        }
    }

    private sealed class ScriptedStore
    {
        private readonly Lock _gate = new();
        private readonly Dictionary<int, TaskCompletionSource> _signals = [];

        public ScriptedStore(Func<int, CancellationToken, Either<EncinaError, int>> script)
        {
            Instance = Substitute.For<IOperationAuditStore>();
            Instance.PurgeEntriesAsync(Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(info =>
            {
                int call;
                lock (_gate)
                {
                    Cutoffs.Add(info.ArgAt<DateTime>(0));
                    call = Cutoffs.Count;
                }

                Signal(call).TrySetResult();
                return new ValueTask<Either<EncinaError, int>>(script(call, info.ArgAt<CancellationToken>(1)));
            });
        }

        public IOperationAuditStore Instance { get; }

        public List<DateTime> Cutoffs { get; } = [];

        public int Calls => Cutoffs.Count;

        public Task Call(int number) => Signal(number).Task;

        private TaskCompletionSource Signal(int number)
        {
            lock (_gate)
            {
                if (!_signals.TryGetValue(number, out var signal))
                {
                    signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                    _signals[number] = signal;
                }

                return signal;
            }
        }
    }

    private sealed class RunningService : IAsyncDisposable
    {
        private Task _advance = Task.CompletedTask;

        private RunningService(IHost host, SignallingTimeProvider time)
        {
            Host = host;
            Time = time;
        }

        public IHost Host { get; }

        public SignallingTimeProvider Time { get; }

        public MartenOperationAuditRetentionService Service =>
            Host.Services.GetServices<IHostedService>().OfType<MartenOperationAuditRetentionService>().Single();

        public IHostApplicationLifetime Lifetime => Host.Services.GetRequiredService<IHostApplicationLifetime>();

        public IReadOnlyList<FakeLogRecord> Records => Host.Services.GetFakeLogCollector().GetSnapshot();

        public static async Task<RunningService> StartAsync(ScriptedStore store, Action<IServiceCollection>? registerStore = null)
        {
            var time = new SignallingTimeProvider();
            var host = new HostBuilder()
                .ConfigureServices(services =>
                {
                    services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddFakeLogging());
                    services.AddSingleton<TimeProvider>(time);
                    services.Configure<MartenOperationAuditOptions>(o =>
                    {
                        o.PurgeIntervalHours = 1;
                        o.RetentionPeriod = TimeSpan.FromDays(30);
                    });
                    if (registerStore is null)
                    {
                        services.AddSingleton(store.Instance);
                    }
                    else
                    {
                        registerStore(services);
                    }

                    services.AddHostedService<MartenOperationAuditRetentionService>();
                })
                .Build();

            await host.StartAsync();

            // ExecuteAsync runs on the pool, so the timer may not exist yet; advancing before it does would lose the tick.
            var created = time.TimerCreated.Task.WaitAsync(Safety);
            await Task.WhenAny(created);
            created.IsCompletedSuccessfully.ShouldBeTrue("the service never created its timer on the injected TimeProvider");
            return new RunningService(host, time);
        }

        public async Task AdvanceAsync(Task expectedCycle)
        {
            // The timer continuation can run inline on the advancing thread, so a store that blocks until the stop
            // must not block the test thread that requests the stop. The previous advance ends first: it returns
            // once the service awaits the next tick.
            await _advance.WaitAsync(Safety);
            _advance = Task.Run(() => Time.Advance(Interval));

            var wait = expectedCycle.WaitAsync(Safety);
            await Task.WhenAny(wait);

            wait.IsCompletedSuccessfully.ShouldBeTrue("no purge cycle ran after advancing one interval of the injected clock");
        }

        public void ShouldNotHaveLoggedTheSecret() =>
            Records.ShouldNotContain(r => r.Message.Contains(Secret)
                || (r.Exception != null && r.Exception.ToString().Contains(Secret)));

        public async ValueTask DisposeAsync()
        {
            await Host.StopAsync().WaitAsync(Safety);
            await _advance.WaitAsync(Safety);
            Host.Dispose();
        }
    }
}
