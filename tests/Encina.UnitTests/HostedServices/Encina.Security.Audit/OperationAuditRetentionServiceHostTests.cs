#pragma warning disable CA2012 // NSubstitute ValueTask stubbing pattern

using Encina.Diagnostics;
using Encina.Security.Audit;
using Encina.TestInfrastructure.Time;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.HostedServices.SecurityAuditHost;

/// <summary>
/// Issue #4319: the operation audit retention service on a real host. A failing cycle never stops the host, a stop is
/// not a failure, and neither a returned error message nor an exception message reaches the log.
/// </summary>
[Trait("Category", "Unit")]
public sealed class OperationAuditRetentionServiceHostTests
{
    private const string Secret = "secret-payload-4319";
    private const string Code = "audit.test_purge_failed";

    private const int ServiceStopped = 50203;
    private const int PurgeCompleted = 50206;
    private const int PurgeFailed = 50208;
    private const int PurgeCancelled = 50209;
    private const int PurgeError = 50210;

    [Fact]
    public async Task AdvancingOneInterval_RunsAPurge()
    {
        var store = new ScriptedStore((_, _) => Right<EncinaError, int>(1));
        await using var run = await StartAsync(store);

        await run.AdvanceAsync(store.Calls.Call(1));
        await run.NextIntervalAsync();

        store.Calls.Count.ShouldBe(1);
        run.Records.ShouldContain(r => r.Id.Id == PurgeCompleted);
    }

    [Fact]
    public async Task Left_IsLoggedByErrorCode_AndTheNextIntervalRuns()
    {
        var store = new ScriptedStore((call, _) => call == 1
            ? Left<EncinaError, int>(EncinaErrors.Create(Code, Secret))
            : Right<EncinaError, int>(0));
        await using var run = await StartAsync(store);

        await run.AdvanceAsync(store.Calls.Call(1));
        await run.AdvanceAsync(store.Calls.Call(2));

        var failure = run.Records.Single(r => r.Id.Id == PurgeFailed);
        failure.Message.ShouldContain(Code);
        run.ShouldNotHaveLoggedTheSecret(Secret);
    }

    [Theory]
    [InlineData(typeof(InvalidOperationException))]
    [InlineData(typeof(OperationCanceledException))] // a store timeout, not the host stopping
    public async Task ThrowingStore_DoesNotStopTheHost_AndTheNextIntervalPurgesAgain(Type thrown)
    {
        var store = new ScriptedStore((call, _) => call == 1
            ? throw (Exception)Activator.CreateInstance(thrown, Secret)!
            : Right<EncinaError, int>(0));
        await using var run = await StartAsync(store);

        await run.AdvanceAsync(store.Calls.Call(1));
        await run.AdvanceAsync(store.Calls.Call(2));

        run.Lifetime.ApplicationStopping.IsCancellationRequested.ShouldBeFalse();
        var failure = run.Records.Single(r => r.Id.Id == PurgeError);
        failure.Exception.ShouldBeOfType<RedactedException>();
        run.ShouldNotHaveLoggedTheSecret(Secret);
    }

    [Fact]
    public async Task ThrowingScopeDisposal_IsAFailedCycle_AndTheNextIntervalRuns()
    {
        var store = new ScriptedStore((_, _) => Right<EncinaError, int>(0));
        await using var run = await StartAsync(store, services => services
            .AddScoped<ThrowingDisposable>()
            .AddScoped<IOperationAuditStore>(provider =>
            {
                provider.GetRequiredService<ThrowingDisposable>();
                return store.Instance;
            }));

        await run.AdvanceAsync(store.Calls.Call(1));
        await run.AdvanceAsync(store.Calls.Call(2));

        run.Lifetime.ApplicationStopping.IsCancellationRequested.ShouldBeFalse();
        var failure = run.Records.First(r => r.Id.Id == PurgeError);
        failure.Exception.ShouldBeOfType<RedactedException>();
        run.ShouldNotHaveLoggedTheSecret(Secret);
    }

    [Theory]
    [InlineData("left")]
    [InlineData("throws")]
    [InlineData("completes")]
    public async Task StopDuringAPurge_ReturnsWithoutLoggingAFailure(string outcome)
    {
        // The store blocks until the stop cancels its token, then returns a Left, throws because of it or completes.
        var store = new ScriptedStore((_, token) =>
        {
            token.WaitHandle.WaitOne(RunningHost.Safety).ShouldBeTrue("the stop never cancelled the purge token");
            if (outcome == "throws")
            {
                token.ThrowIfCancellationRequested();
            }

            return outcome == "completes"
                ? Right<EncinaError, int>(2)
                : Left<EncinaError, int>(EncinaErrors.Create(Code, Secret));
        });
        await using var run = await StartAsync(store);
        await run.AdvanceAsync(store.Calls.Call(1));

        await run.Host.StopAsync().WaitAsync(RunningHost.Safety);

        run.Service<OperationAuditRetentionService>().ExecuteTask!.IsCompletedSuccessfully.ShouldBeTrue();
        run.Records.ShouldNotContain(r => r.Id.Id == PurgeFailed || r.Id.Id == PurgeError);
        run.Records.ShouldContain(r => r.Id.Id == ServiceStopped);
        // A purge that finished is still reported; one that the stop interrupted is reported as cancelled.
        run.Records.Any(r => r.Id.Id == PurgeCompleted).ShouldBe(outcome == "completes");
        run.Records.Any(r => r.Id.Id == PurgeCancelled).ShouldBe(outcome != "completes");
        run.ShouldNotHaveLoggedTheSecret(Secret);
    }

    private static Task<RunningHost> StartAsync(ScriptedStore store, Action<IServiceCollection>? registerStore = null)
        => RunningHost.StartAsync(services =>
        {
            if (registerStore is null)
            {
                services.AddSingleton(store.Instance);
            }
            else
            {
                registerStore(services);
            }

            services.AddSingleton<IPiiMasker, DefaultSensitiveDataRedactor>();
            services.AddEncinaAudit(options =>
            {
                options.EnableAutoPurge = true;
                options.PurgeIntervalHours = 1;
                options.RetentionDays = 30;
            });
        });

    private sealed class ScriptedStore
    {
        public ScriptedStore(Func<int, CancellationToken, Either<EncinaError, int>> script)
        {
            Instance = Substitute.For<IOperationAuditStore>();
            Instance.PurgeEntriesAsync(Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(info =>
                new ValueTask<Either<EncinaError, int>>(script(Calls.Signal(), info.ArgAt<CancellationToken>(1))));
        }

        public IOperationAuditStore Instance { get; }

        public CallSignals Calls { get; } = new();
    }
}

/// <summary>A scoped dependency whose disposal fails, so disposing the scope of a purge run throws.</summary>
internal sealed class ThrowingDisposable : IAsyncDisposable
{
    public ValueTask DisposeAsync() => throw new InvalidOperationException("secret-payload-4319");
}

/// <summary>Numbers the calls a store receives and gives a task per call number.</summary>
internal sealed class CallSignals
{
    private readonly Lock _gate = new();
    private readonly Dictionary<int, TaskCompletionSource> _signals = [];
    private int _count;

    public int Count => Volatile.Read(ref _count);

    public int Signal()
    {
        var call = Interlocked.Increment(ref _count);
        Source(call).TrySetResult();
        return call;
    }

    public Task Call(int number) => Source(number).Task;

    private TaskCompletionSource Source(int number)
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

/// <summary>A started generic host with a fake clock and fake logging, driven one purge interval at a time.</summary>
internal sealed class RunningHost : IAsyncDisposable
{
    public static readonly TimeSpan Safety = TimeSpan.FromSeconds(10);

    private readonly TimerSignallingTimeProvider _time;
    private Task _advance = Task.CompletedTask;
    private bool _timerPending;

    private RunningHost(IHost host, TimerSignallingTimeProvider time)
    {
        Host = host;
        _time = time;
    }

    public IHost Host { get; }

    public IHostApplicationLifetime Lifetime => Host.Services.GetRequiredService<IHostApplicationLifetime>();

    public IReadOnlyList<FakeLogRecord> Records => Host.Services.GetFakeLogCollector().GetSnapshot();

    public static async Task<RunningHost> StartAsync(Action<IServiceCollection> register)
    {
        var time = new TimerSignallingTimeProvider(new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero));
        var host = new HostBuilder()
            .UseDefaultServiceProvider(options =>
            {
                options.ValidateScopes = true;
                options.ValidateOnBuild = true;
            })
            .ConfigureServices(services =>
            {
                services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddFakeLogging());
                services.AddSingleton<TimeProvider>(time);
                register(services);
            })
            .Build();

        await host.StartAsync();

        return new RunningHost(host, time);
    }

    public T Service<T>() => Host.Services.GetServices<IHostedService>().OfType<T>().Single();

    /// <summary>Waits until the service awaits its next interval, so the previous cycle is over.</summary>
    public async Task NextIntervalAsync()
    {
        if (!_timerPending)
        {
            await _time.WaitForTimersAsync(1, TestContext.Current.CancellationToken);
            _timerPending = true;
        }
    }

    /// <summary>Advances the clock by one interval and waits for <paramref name="expected"/>.</summary>
    public async Task AdvanceAsync(Task expected)
    {
        await NextIntervalAsync();
        await _advance.WaitAsync(Safety);
        _timerPending = false;

        // The timer continuation can run inline on the advancing thread, so a store that blocks until the stop must
        // not block the test thread that requests the stop.
        _advance = Task.Run(() => _time.Advance(TimeSpan.FromHours(1)));
        await expected.WaitAsync(Safety);
    }

    public void ShouldNotHaveLoggedTheSecret(string secret) =>
        Records.ShouldNotContain(r => r.Message.Contains(secret)
            || (r.Exception != null && r.Exception.ToString().Contains(secret)));

    public async ValueTask DisposeAsync()
    {
        await Host.StopAsync().WaitAsync(Safety);
        await _advance.WaitAsync(Safety);
        Host.Dispose();
    }
}
