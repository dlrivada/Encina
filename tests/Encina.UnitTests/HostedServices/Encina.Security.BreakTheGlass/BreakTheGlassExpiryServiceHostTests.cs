#pragma warning disable CA2012 // NSubstitute ValueTask stubbing pattern

using System.Globalization;
using System.Reflection;

using Encina.Diagnostics;
using Encina.Security.Audit;
using Encina.Security.BreakTheGlass;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.HostedServices.SecurityBreakTheGlassHost;

/// <summary>
/// Issue #4320: the break-the-glass expiry sweeper on a real host registered by <c>AddEncinaBreakTheGlass</c>.
/// A faulting cycle never stops the host, the next tick runs again and a stop is not a failure.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Feature", "BreakTheGlass")]
public sealed class BreakTheGlassExpiryServiceHostTests
{
    private const int SweepCompleted = 52301;
    private const int SweepFailed = 52302;
    private const int SweepThrew = 52304;

    [Fact]
    public async Task FaultingCycle_DoesNotStopTheHost_AndTheNextTickSweepsAgain()
    {
        var store = new ScriptedStore(sweep: (call, _) => call == 1
            ? throw new InvalidOperationException(BreakTheGlassHostRun.Secret)
            : ScriptedStore.NoRows());
        await using var run = await BreakTheGlassHostRun.StartAsync(services => services.AddSingleton(store.Instance));

        await run.Logged(SweepThrew);
        await run.AdvanceSweepAsync();
        await store.Sweeps.Of(2).WaitAsync(BreakTheGlassHostRun.Safety);
        await run.Logged(SweepCompleted);

        run.IsStopping.ShouldBeFalse();
        run.Records.Single(r => r.Id.Id == SweepThrew).Exception.ShouldBeOfType<RedactedException>();
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task LeftFromTheStore_IsAFailedCycleByErrorCode_AndTheNextTickSweepsAgain()
    {
        var store = new ScriptedStore(sweep: (call, _) => call == 1
            ? ValueTask.FromResult(Left<EncinaError, IReadOnlyList<BreakTheGlassElevation>>(
                EncinaErrors.Create("break_glass.store_failed", BreakTheGlassHostRun.Secret)))
            : ScriptedStore.NoRows());
        await using var run = await BreakTheGlassHostRun.StartAsync(services => services.AddSingleton(store.Instance));

        await run.Logged(SweepFailed);
        run.Records.ShouldNotContain(r => r.Id.Id == SweepCompleted);
        await run.AdvanceSweepAsync();
        await run.Logged(SweepCompleted);

        run.Records.Single(r => r.Id.Id == SweepFailed).Message.ShouldContain("break_glass.store_failed");
        run.IsStopping.ShouldBeFalse();
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task ThrowingScopeDisposal_IsLogged_AndTheNextTickSweepsAgain()
    {
        var disposals = new BreakTheGlassHostRun.Signals();
        var store = new ScriptedStore(sweep: (_, _) => ScriptedStore.NoRows());
        await using var run = await BreakTheGlassHostRun.StartAsync(services => services
            .AddScoped(_ => new AsyncOnlyProbe(disposals, throwOnDispose: () => disposals.Count == 1))
            .AddScoped(provider =>
            {
                provider.GetRequiredService<AsyncOnlyProbe>();
                return store.Instance;
            }),
            enableStartupValidation: false);

        await run.Logged(SweepThrew);
        await run.AdvanceSweepAsync();
        await store.Sweeps.Of(2).WaitAsync(BreakTheGlassHostRun.Safety);

        run.IsStopping.ShouldBeFalse();
        run.ShouldNotHaveLoggedTheSecret();
    }

    [Fact]
    public async Task StopDuringASweep_PropagatesTheCancellation_WithoutLoggingAFailure()
    {
        var store = new ScriptedStore(sweep: (_, token) => ScriptedStore.UntilCancelled<IReadOnlyList<BreakTheGlassElevation>>(token));
        await using var run = await BreakTheGlassHostRun.StartAsync(services => services.AddSingleton(store.Instance));
        await store.Sweeps.Of(1).WaitAsync(BreakTheGlassHostRun.Safety);
        using var bound = new CancellationTokenSource(BreakTheGlassHostRun.Safety);

        await run.Host.StopAsync(bound.Token);

        bound.IsCancellationRequested.ShouldBeFalse();
        var sweeper = run.Host.Services.GetServices<IHostedService>().OfType<BreakTheGlassExpiryService>().Single();
        sweeper.ExecuteTask!.IsCompletedSuccessfully.ShouldBeTrue();
        run.Records.ShouldNotContain(r => r.Id.Id == SweepThrew || r.Id.Id == SweepFailed);
    }
}

/// <summary>
/// A started generic host registered through <c>AddEncina</c> and <c>AddEncinaBreakTheGlass</c> with a fake
/// clock and captured logs, shared by the host tests of the break-the-glass hosted services.
/// </summary>
internal sealed class BreakTheGlassHostRun : IAsyncDisposable
{
    public const string Secret = "secret-payload-4320";

    public static readonly TimeSpan Safety = TimeSpan.FromSeconds(10);

    public static readonly DateTimeOffset Start = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time;
    private readonly Signals[] _logged;

    private BreakTheGlassHostRun(IHost host, FakeTimeProvider time, Signals[] logged)
    {
        Host = host;
        _time = time;
        _logged = logged;
    }

    public IHost Host { get; }

    public bool IsStopping => Host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.IsCancellationRequested;

    public IReadOnlyList<FakeLogRecord> Records => Host.Services.GetFakeLogCollector().GetSnapshot();

    public static IHost Build(
        Action<IServiceCollection> register,
        Action<BreakTheGlassOptions>? configure = null,
        FakeTimeProvider? time = null,
        Action<int>? onLogged = null,
        bool enableStartupValidation = true,
        bool auditStore = true)
    {
        return new HostBuilder()
            .UseDefaultServiceProvider(options =>
            {
                options.ValidateScopes = true;
                // Without an audit store the container itself refuses to build, before the validator under
                // test can run, so that case uses the default provider options.
                options.ValidateOnBuild = auditStore;
            })
            .ConfigureServices(services =>
            {
                services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddFakeLogging(options =>
                {
                    options.OutputFormatter = record => record.Id.Id.ToString(CultureInfo.InvariantCulture);
                    options.OutputSink = id => onLogged?.Invoke(int.Parse(id, CultureInfo.InvariantCulture));
                }));
                services.AddSingleton<TimeProvider>(time ?? new FakeTimeProvider(Start));
                services.AddEncina();
                if (auditStore)
                {
                    services.AddSingleton(Substitute.For<IOperationAuditStore>());
                }

                register(services);
                services.AddEncinaBreakTheGlass(
                    options =>
                    {
                        options.Enabled = enableStartupValidation;
                        options.DeclareScope("clinical-record", scope => scope.OpenerRoles.Add("clinician"));
                        options.ReviewerRoles.Add("reviewer");
                        options.ExpirySweepInterval = TimeSpan.FromMinutes(1);
                        configure?.Invoke(options);
                    },
                    typeof(BreakTheGlassOptions).Assembly);
            })
            .Build();
    }

    public static async Task<BreakTheGlassHostRun> StartAsync(
        Action<IServiceCollection> register,
        Action<BreakTheGlassOptions>? configure = null,
        bool enableStartupValidation = true)
    {
        var time = new FakeTimeProvider(Start);
        var logged = new[] { new Signals() };
        var host = Build(register, configure, time, id => logged[0].Signal(id), enableStartupValidation);
        await host.StartAsync();

        return new BreakTheGlassHostRun(host, time, logged);
    }

    /// <summary>Moves the clock one expiry sweep interval.</summary>
    public Task AdvanceSweepAsync() => Task.Run(() => _time.Advance(TimeSpan.FromMinutes(1)));

    /// <summary>Moves the clock one purge interval.</summary>
    public Task AdvancePurgeAsync(int hours) => Task.Run(() => _time.Advance(TimeSpan.FromHours(hours)));

    /// <summary>Completes when the log event <paramref name="eventId"/> has been written at least once.</summary>
    public Task Logged(int eventId) => _logged[0].Of(eventId).WaitAsync(Safety);

    public void ShouldNotHaveLoggedTheSecret() =>
        Records.ShouldNotContain(r => r.Message.Contains(Secret)
            || (r.Exception != null && r.Exception.ToString().Contains(Secret)));

    public async ValueTask DisposeAsync()
    {
        using var bound = new CancellationTokenSource(Safety);
        await Host.StopAsync(bound.Token);
        if (Host is IAsyncDisposable asyncHost)
        {
            await asyncHost.DisposeAsync();
        }
    }

    /// <summary>One completion source per number (a call count or an event id).</summary>
    internal sealed class Signals
    {
        private readonly Lock _gate = new();
        private readonly Dictionary<int, TaskCompletionSource> _sources = [];
        private int _count;

        public int Count => Volatile.Read(ref _count);

        public int Next()
        {
            var number = Interlocked.Increment(ref _count);
            Signal(number);
            return number;
        }

        public void Signal(int number) => Source(number).TrySetResult();

        public Task Of(int number) => Source(number).Task;

        private TaskCompletionSource Source(int number)
        {
            lock (_gate)
            {
                if (!_sources.TryGetValue(number, out var source))
                {
                    source = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                    _sources[number] = source;
                }

                return source;
            }
        }
    }
}

/// <summary>A scoped dependency that only disposes asynchronously and can fail its disposal.</summary>
internal sealed class AsyncOnlyProbe(BreakTheGlassHostRun.Signals disposals, Func<bool> throwOnDispose) : IAsyncDisposable
{
    public ValueTask DisposeAsync()
    {
        disposals.Next();
        return throwOnDispose() ? throw new InvalidOperationException(BreakTheGlassHostRun.Secret) : ValueTask.CompletedTask;
    }
}

/// <summary>A substitute elevation store whose sweep and purge calls are scripted and counted.</summary>
internal sealed class ScriptedStore
{
    public ScriptedStore(
        Func<int, CancellationToken, ValueTask<Either<EncinaError, IReadOnlyList<BreakTheGlassElevation>>>>? sweep = null,
        Func<int, CancellationToken, ValueTask<Either<EncinaError, int>>>? purge = null)
    {
        Instance = Substitute.For<IBreakTheGlassStore>();
        Instance.GetExpiredUnrecordedAsync(Arg.Any<DateTimeOffset>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(info =>
            {
                var call = Sweeps.Next();
                return sweep is null ? NoRows() : sweep(call, info.ArgAt<CancellationToken>(2));
            });
        Instance.PurgeAsync(Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(info =>
            {
                // Recorded before the call is signalled, so a test woken by the signal sees the cutoff.
                PurgeCutoffs.Enqueue(info.ArgAt<DateTimeOffset>(0));
                var call = Purges.Next();
                return purge is null ? ValueTask.FromResult(Right<EncinaError, int>(0)) : purge(call, info.ArgAt<CancellationToken>(1));
            });
    }

    public IBreakTheGlassStore Instance { get; }

    public BreakTheGlassHostRun.Signals Sweeps { get; } = new();

    public BreakTheGlassHostRun.Signals Purges { get; } = new();

    public System.Collections.Concurrent.ConcurrentQueue<DateTimeOffset> PurgeCutoffs { get; } = new();

    public static ValueTask<Either<EncinaError, IReadOnlyList<BreakTheGlassElevation>>> NoRows()
        => ValueTask.FromResult(Right<EncinaError, IReadOnlyList<BreakTheGlassElevation>>([]));

    /// <summary>A store call that ends only when its token is cancelled, then throws the cancellation.</summary>
    public static async ValueTask<Either<EncinaError, T>> UntilCancelled<T>(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        throw new InvalidOperationException("unreachable");
    }
}
