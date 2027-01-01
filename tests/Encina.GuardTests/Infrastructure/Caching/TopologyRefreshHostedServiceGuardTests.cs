using Encina.Caching;
using Encina.Caching.Sharding;
using Encina.Caching.Sharding.Configuration;
using Encina.Caching.Sharding.Services;
using Encina.Sharding;
using Encina.Sharding.Routing;
using Microsoft.Extensions.Time.Testing;

namespace Encina.GuardTests.Infrastructure.Caching;

/// <summary>
/// Guard tests for <see cref="TopologyRefreshHostedService"/>: constructor argument validation, the
/// valid results of the nullable parameters and the start/refresh/stop path with valid arguments.
/// </summary>
public sealed class TopologyRefreshHostedServiceGuardTests
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);
    private static readonly TimeSpan SafetyTimeout = TimeSpan.FromSeconds(20);

    private readonly IShardTopologySource _source = Substitute.For<IShardTopologySource>();
    private readonly ICacheProvider _cache = Substitute.For<ICacheProvider>();
    private readonly IOptions<ShardingCacheOptions> _options =
        Options.Create(new ShardingCacheOptions { TopologyRefreshInterval = Interval, EnableDirectoryCaching = true });

    private CachedShardTopologyProvider CreateProvider() =>
        new(new ShardTopology([new ShardInfo("shard-1", "conn-1")]), _source, _cache, _options,
            NullLogger<CachedShardTopologyProvider>.Instance);

    [Fact]
    public void Constructor_NullTopologyProvider_ThrowsArgumentNullException()
    {
        var act = () => new TopologyRefreshHostedService(
            null!, _options, NullLogger<TopologyRefreshHostedService>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("topologyProvider");
    }

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        using var provider = CreateProvider();

        var act = () => new TopologyRefreshHostedService(
            provider, null!, NullLogger<TopologyRefreshHostedService>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        using var provider = CreateProvider();

        var act = () => new TopologyRefreshHostedService(provider, _options, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public async Task NullDirectoryStoreAndTimeProvider_StartsAndStopsWithTheSystemClock()
    {
        using var provider = CreateProvider();
        using var service = new TopologyRefreshHostedService(
            provider, _options, NullLogger<TopologyRefreshHostedService>.Instance, directoryStore: null, timeProvider: null);

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None).WaitAsync(SafetyTimeout);

        await _source.DidNotReceive().LoadShardsAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ValidArguments_RefreshTopologyAndDirectoryOnTheInjectedClock()
    {
        var time = new FakeTimeProvider();
        var innerDirectory = Substitute.For<IShardDirectoryStore>();
        var refreshed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _source.LoadShardsAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IEnumerable<ShardInfo>>([new ShardInfo("shard-1", "conn-1")]));
        innerDirectory.GetAllMappings().Returns(_ =>
        {
            refreshed.TrySetResult();
            return new Dictionary<string, string>();
        });
        var directory = new CachedShardDirectoryStore(
            innerDirectory, _cache, Options.Create(new DirectoryCacheOptions()), NullLogger<CachedShardDirectoryStore>.Instance);
        using var provider = CreateProvider();
        using var service = new TopologyRefreshHostedService(
            provider, _options, NullLogger<TopologyRefreshHostedService>.Instance, directory, time);

        await service.StartAsync(CancellationToken.None);
        time.Advance(Interval);
        await refreshed.Task.WaitAsync(SafetyTimeout);
        await service.StopAsync(CancellationToken.None).WaitAsync(SafetyTimeout);

        await _source.Received(1).LoadShardsAsync(Arg.Any<CancellationToken>());
    }
}
