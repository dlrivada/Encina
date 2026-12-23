using System.Threading.Channels;
using Encina.Caching;
using Encina.Caching.Sharding;
using Encina.Caching.Sharding.Configuration;
using Encina.Caching.Sharding.Services;
using Encina.Diagnostics;
using Encina.Sharding;
using Encina.Sharding.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Encina.UnitTests.HostedServices.CachingHost;

/// <summary>
/// Host tests for <see cref="TopologyRefreshHostedService"/>: the service is resolved and run by a
/// real <see cref="IHost"/> through <c>AddEncinaShardingCaching</c>, driven by a
/// <see cref="FakeTimeProvider"/>, so the failure and shutdown behaviour of ADR-052 is observed on the
/// host and not on a hand-built instance.
/// </summary>
public sealed class TopologyRefreshHostedServiceHostTests
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);
    private static readonly TimeSpan SafetyTimeout = TimeSpan.FromSeconds(20);

    private readonly FakeTimeProvider _time = new();
    private readonly IShardTopologySource _source = Substitute.For<IShardTopologySource>();
    private readonly IShardDirectoryStore _innerDirectory = Substitute.For<IShardDirectoryStore>();
    private readonly ICacheProvider _cache = Substitute.For<ICacheProvider>();
    private readonly IPubSubProvider _pubSub = Substitute.For<IPubSubProvider>();

    [Fact]
    public async Task AdvancingOneInterval_RunsARefreshOnTheInjectedClock()
    {
        var refreshed = new Signals();
        _source.LoadShardsAsync(Arg.Any<CancellationToken>()).Returns(_ => refreshed.Raise());
        using var host = BuildHost();
        await host.StartAsync();

        _time.Advance(Interval);
        await refreshed.WaitAsync(1);

        await host.StopAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RefreshFailingOnOneCycle_IsLoggedRedactedAndTheNextIntervalRefreshesAgain(bool cancellation)
    {
        // An OperationCanceledException that does not come from the stopping token is a failed cycle.
        Exception failure = cancellation
            ? new OperationCanceledException("secret detail")
            : new InvalidOperationException("secret detail");
        var cycles = new Signals();
        var count = 0;
        _source.LoadShardsAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            var shards = cycles.Raise();
            return Interlocked.Increment(ref count) == 1 ? throw failure : shards;
        });
        using var host = BuildHost();
        await host.StartAsync();

        _time.Advance(Interval);
        await cycles.WaitAsync(1);
        _time.Advance(Interval);
        await cycles.WaitAsync(2);

        host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.IsCancellationRequested.ShouldBeFalse();
        await host.StopAsync();
        var logged = Records(host).Where(r => r.Exception is not null).ShouldHaveSingleItem();
        logged.Level.ShouldBe(LogLevel.Warning);
        logged.Exception.ShouldBeOfType<RedactedException>();
        logged.Exception!.ToString().ShouldNotContain("secret detail");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FailureEscapingTheProvider_IsLoggedByTheServiceAndTheLoopGoesOn(bool cancellation)
    {
        // The provider handles its own refresh failures; only its logger failing lets one escape.
        // An OperationCanceledException that does not come from the stopping token is such a failure too.
        Exception escaping = cancellation
            ? new OperationCanceledException("secret detail")
            : new InvalidOperationException("secret detail");
        var cycles = new Signals();
        var count = 0;
        _source.LoadShardsAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            var shards = cycles.Raise();
            return Interlocked.Increment(ref count) == 1 ? throw new InvalidOperationException("secret detail") : shards;
        });
        using var host = BuildHost(services =>
            services.AddSingleton<ILogger<CachedShardTopologyProvider>>(new ThrowingOnWarningLogger(escaping)));
        await host.StartAsync();

        _time.Advance(Interval);
        await cycles.WaitAsync(1);
        _time.Advance(Interval);
        await cycles.WaitAsync(2);
        await host.StopAsync();

        var logged = Records(host).Where(r => r.Exception is not null).ShouldHaveSingleItem();
        logged.Category.ShouldBe(typeof(TopologyRefreshHostedService).FullName);
        logged.Exception.ShouldBeOfType<RedactedException>();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StopDuringARefresh_EndsTheCycleWithoutAnExceptionOrAWarning(bool directoryCaching)
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _source.LoadShardsAsync(Arg.Any<CancellationToken>()).Returns(async call =>
        {
            entered.TrySetResult();
            await Task.Delay(Timeout.Infinite, call.Arg<CancellationToken>());
            return Enumerable.Empty<ShardInfo>();
        });
        using var host = BuildHost(directoryCaching: directoryCaching);
        await host.StartAsync();
        _time.Advance(Interval);
        await entered.Task.WaitAsync(SafetyTimeout);

        await host.StopAsync().WaitAsync(SafetyTimeout);

        _innerDirectory.ReceivedCalls().ShouldBeEmpty();
        Records(host).ShouldNotContain(r => r.Level >= LogLevel.Warning);
    }

    [Fact]
    public async Task StopAsync_WhenItsTokenIsCancelled_StopsWaitingForARefreshThatIgnoresShutdown()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<IEnumerable<ShardInfo>>(TaskCreationOptions.RunContinuationsAsynchronously);
        _source.LoadShardsAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            entered.TrySetResult();
            return release.Task;
        });
        using var host = BuildHost();
        await host.StartAsync();
        _time.Advance(Interval);
        await entered.Task.WaitAsync(SafetyTimeout);
        var service = host.Services.GetServices<IHostedService>().OfType<TopologyRefreshHostedService>().Single();
        using var giveUp = new CancellationTokenSource();
        await giveUp.CancelAsync();

        await service.StopAsync(giveUp.Token).WaitAsync(SafetyTimeout);

        release.Task.IsCompleted.ShouldBeFalse();
        release.SetResult([new ShardInfo("shard-1", "conn-1")]);
        await host.StopAsync();
    }

    [Fact]
    public async Task StopAsync_WhenUnsubscribingFails_DoesNotMakeTheHostStopThrow()
    {
        _pubSub.SubscribeAsync(Arg.Any<string>(), Arg.Any<Func<DirectoryCacheInvalidationMessage, Task>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IAsyncDisposable>(new ThrowingSubscription()));
        using var host = BuildHost(directoryCaching: true);
        await host.StartAsync();

        await Should.NotThrowAsync(() => host.StopAsync());

        var logged = Records(host).Where(r => r.Exception is not null).ShouldHaveSingleItem();
        logged.Level.ShouldBe(LogLevel.Warning);
        logged.Category.ShouldBe(typeof(TopologyRefreshHostedService).FullName);
        logged.Exception.ShouldBeOfType<RedactedException>();
        logged.Exception!.ToString().ShouldNotContain("secret detail");
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    public async Task DirectoryRefresh_RunsOnlyWithDirectoryCachingEnabledAndADirectoryStore(
        bool enabled, bool storeExists, bool expected)
    {
        var cycles = new Signals();
        _source.LoadShardsAsync(Arg.Any<CancellationToken>()).Returns(_ => cycles.Raise());
        _innerDirectory.GetAllMappings().Returns(new Dictionary<string, string>());
        using var host = BuildHost(
            services =>
            {
                // A store registered without directory caching must still not be refreshed.
                if (storeExists && !enabled)
                {
                    services.AddSingleton(sp => new CachedShardDirectoryStore(
                        _innerDirectory,
                        _cache,
                        Options.Create(new DirectoryCacheOptions()),
                        sp.GetRequiredService<ILogger<CachedShardDirectoryStore>>()));
                }
            },
            directoryCaching: enabled,
            directoryStore: storeExists && enabled);
        await host.StartAsync();

        // The second cycle starts only after the first one, directory refresh included, has ended.
        _time.Advance(Interval);
        await cycles.WaitAsync(1);
        _time.Advance(Interval);
        await cycles.WaitAsync(2);
        await host.StopAsync();

        _innerDirectory.ReceivedCalls().Any().ShouldBe(expected);
        Records(host).ShouldNotContain(r => r.Level >= LogLevel.Warning);
    }

    private IHost BuildHost(
        Action<IServiceCollection>? configure = null,
        bool directoryCaching = false,
        bool? directoryStore = null)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Information);
        builder.Services.AddFakeLogging();
        builder.Services.AddSingleton<TimeProvider>(_time);
        builder.Services.AddSingleton(new ShardTopology([new ShardInfo("shard-1", "conn-1")]));
        builder.Services.AddSingleton(_source);
        builder.Services.AddSingleton(_cache);
        builder.Services.AddSingleton(_pubSub);
        if (directoryStore ?? directoryCaching)
        {
            builder.Services.AddSingleton(_innerDirectory);
        }

        builder.Services.AddEncinaShardingCaching(options =>
        {
            options.TopologyRefreshInterval = Interval;
            options.EnableBackgroundRefresh = true;
            options.EnableDirectoryCaching = directoryCaching;
            options.DirectoryCache.EnableDistributedInvalidation = true;
        });
        configure?.Invoke(builder.Services);

        return builder.Build();
    }

    private static IReadOnlyList<FakeLogRecord> Records(IHost host) =>
        host.Services.GetRequiredService<FakeLogCollector>().GetSnapshot();

    /// <summary>Counts refresh cycles and lets a test wait for the n-th one.</summary>
    private sealed class Signals
    {
        private readonly Channel<bool> _raised = Channel.CreateUnbounded<bool>();
        private int _seen;

        public Task<IEnumerable<ShardInfo>> Raise()
        {
            _raised.Writer.TryWrite(true);
            return Task.FromResult<IEnumerable<ShardInfo>>([new ShardInfo("shard-1", "conn-1")]);
        }

        public async Task WaitAsync(int total)
        {
            while (_seen < total)
            {
                await _raised.Reader.ReadAsync().AsTask().WaitAsync(SafetyTimeout);
                _seen++;
            }
        }
    }

    private sealed class ThrowingSubscription : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => ValueTask.FromException(new InvalidOperationException("secret detail"));
    }

    private sealed class ThrowingOnWarningLogger(Exception failure) : ILogger<CachedShardTopologyProvider>
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel >= LogLevel.Warning)
            {
                throw failure;
            }
        }
    }
}
