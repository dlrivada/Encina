using Encina.Caching;
using Encina.Caching.Sharding;
using Encina.Caching.Sharding.Configuration;
using Encina.Sharding;
using Encina.Sharding.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Encina.GuardTests.Infrastructure.Caching;

/// <summary>
/// Guard tests for the caching registration extensions, the cached shard directory store, the cached
/// shard topology provider and the static shard topology source: argument checks whose own removal makes
/// the test fail, plus the valid-input paths of the registration and the directory store.
/// </summary>
[Trait("Category", "Guard")]
public sealed class CachingRegistrationAndShardCacheGuardTests
{
    private readonly IShardDirectoryStore _inner = Substitute.For<IShardDirectoryStore>();
    private readonly IShardTopologySource _source = Substitute.For<IShardTopologySource>();
    private readonly ICacheProvider _cache = Substitute.For<ICacheProvider>();
    private readonly ShardTopology _topology = new([new ShardInfo("shard-1", "conn-1")]);
    private readonly IOptions<DirectoryCacheOptions> _directoryOptions = Options.Create(new DirectoryCacheOptions());
    private readonly IOptions<ShardingCacheOptions> _shardingOptions = Options.Create(new ShardingCacheOptions());

    private sealed record ConfiguredRequest;

    [Fact]
    public void AddEncinaShardingCaching_NullServices_ThrowsArgumentNullException()
    {
        var act = () => ((IServiceCollection)null!).AddEncinaShardingCaching();

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaShardingCaching_NullConfigure_LeavesEveryComponentDisabled()
    {
        var services = new ServiceCollection();

        services.AddEncinaShardingCaching(configure: null);

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<ShardingCacheOptions>>().Value;
        options.EnableDirectoryCaching.ShouldBeFalse();
        options.EnableBackgroundRefresh.ShouldBeFalse();
        options.EnableScatterGatherCaching.ShouldBeFalse();
    }

    [Fact]
    public void AddEncinaShardingCaching_AllEnabled_DecoratesTheExistingRegistrations()
    {
        var services = new ServiceCollection();
        services.AddSingleton(_cache);
        services.AddSingleton(_topology);
        services.AddLogging();
        services.AddSingleton<Encina.Sharding.Routing.IShardDirectoryStore>(_inner);
        services.AddSingleton(Substitute.For<Encina.Sharding.Execution.IShardedQueryExecutor>());

        services.AddEncinaShardingCaching(o =>
        {
            o.EnableDirectoryCaching = true;
            o.EnableBackgroundRefresh = true;
            o.EnableScatterGatherCaching = true;
        });

        using var provider = services.BuildServiceProvider(validateScopes: true);
        provider.GetRequiredService<IShardDirectoryStore>().ShouldBeOfType<CachedShardDirectoryStore>();
        provider.GetRequiredService<Encina.Sharding.Execution.IShardedQueryExecutor>()
            .ShouldBeOfType<CachedShardedQueryExecutor>();
        provider.GetRequiredService<IShardTopologyProvider>().ShouldBeOfType<CachedShardTopologyProvider>();
    }

    [Fact]
    public void DirectoryStore_ReadWriteRemove_WithoutPubSub_ReachTheInnerStore()
    {
        var mappings = new Dictionary<string, string> { ["key-2"] = "shard-2" };
        _inner.RemoveMapping("key-1").Returns(true);
        _inner.GetAllMappings().Returns(mappings);
        var store = CreateDirectoryStore(CacheInvalidationStrategy.WriteThrough);

        store.AddMapping("key-1", "shard-1");
        store.GetMapping("key-1").ShouldBe("shard-1");
        store.RemoveMapping("key-1").ShouldBeTrue();
        store.GetAllMappings().ShouldBeSameAs(mappings);

        _inner.Received(1).AddMapping("key-1", "shard-1");
        _inner.DidNotReceive().GetMapping("key-1");
    }

    [Fact]
    public void AddCacheKeyGenerator_NullServices_ThrowsArgumentNullException()
    {
        var act = () => ((IServiceCollection)null!).AddCacheKeyGenerator<DefaultCacheKeyGenerator>();

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddCacheConfiguration_NullConfigure_ThrowsArgumentNullException()
    {
        var act = () => new ServiceCollection().AddCacheConfiguration<ConfiguredRequest>(null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("configure");
    }

    [Fact]
    public void DirectoryStore_Constructor_NullInner_ThrowsArgumentNullException()
    {
        var act = () => new CachedShardDirectoryStore(
            null!, _cache, _directoryOptions, NullLogger<CachedShardDirectoryStore>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("inner");
    }

    [Fact]
    public void DirectoryStore_Constructor_NullCache_ThrowsArgumentNullException()
    {
        var act = () => new CachedShardDirectoryStore(
            _inner, null!, _directoryOptions, NullLogger<CachedShardDirectoryStore>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("cache");
    }

    [Fact]
    public void DirectoryStore_Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new CachedShardDirectoryStore(
            _inner, _cache, null!, NullLogger<CachedShardDirectoryStore>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void DirectoryStore_Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new CachedShardDirectoryStore(_inner, _cache, _directoryOptions, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public void DirectoryStore_GetMapping_EmptyKey_ThrowsArgumentException()
    {
        var store = CreateDirectoryStore();

        Should.Throw<ArgumentException>(() => store.GetMapping(string.Empty)).ParamName.ShouldBe("key");
    }

    // The null-key cases use the Lazy strategy: with the other strategies a null key reaches the
    // in-memory dictionary, which throws its own ArgumentNullException for the same parameter name.
    [Fact]
    public void DirectoryStore_AddMapping_NullKey_ThrowsArgumentNullException()
    {
        var store = CreateDirectoryStore(CacheInvalidationStrategy.Lazy);

        Should.Throw<ArgumentNullException>(() => store.AddMapping(null!, "shard-1")).ParamName.ShouldBe("key");
    }

    [Fact]
    public void DirectoryStore_AddMapping_NullShardId_ThrowsArgumentNullException()
    {
        var store = CreateDirectoryStore();

        Should.Throw<ArgumentNullException>(() => store.AddMapping("key-1", null!)).ParamName.ShouldBe("shardId");
    }

    [Fact]
    public void DirectoryStore_RemoveMapping_NullKey_ThrowsArgumentNullException()
    {
        var store = CreateDirectoryStore(CacheInvalidationStrategy.Lazy);

        Should.Throw<ArgumentNullException>(() => store.RemoveMapping(null!)).ParamName.ShouldBe("key");
    }

    [Fact]
    public void TopologyProvider_Constructor_NullInitial_ThrowsArgumentNullException()
    {
        var act = () => new CachedShardTopologyProvider(
            null!, _source, _cache, _shardingOptions, NullLogger<CachedShardTopologyProvider>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("initial");
    }

    [Fact]
    public void TopologyProvider_Constructor_NullSource_ThrowsArgumentNullException()
    {
        var act = () => new CachedShardTopologyProvider(
            _topology, null!, _cache, _shardingOptions, NullLogger<CachedShardTopologyProvider>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void TopologyProvider_Constructor_NullCache_ThrowsArgumentNullException()
    {
        var act = () => new CachedShardTopologyProvider(
            _topology, _source, null!, _shardingOptions, NullLogger<CachedShardTopologyProvider>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("cache");
    }

    [Fact]
    public void TopologyProvider_Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new CachedShardTopologyProvider(
            _topology, _source, _cache, null!, NullLogger<CachedShardTopologyProvider>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void TopologyProvider_Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new CachedShardTopologyProvider(_topology, _source, _cache, _shardingOptions, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public void StaticShardTopologySource_NullTopology_ThrowsArgumentNullException()
    {
        var act = () => new StaticShardTopologySource(null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("topology");
    }

    private CachedShardDirectoryStore CreateDirectoryStore(
        CacheInvalidationStrategy strategy = CacheInvalidationStrategy.Immediate) =>
        new(_inner, _cache, Options.Create(new DirectoryCacheOptions { InvalidationStrategy = strategy }),
            NullLogger<CachedShardDirectoryStore>.Instance);
}
