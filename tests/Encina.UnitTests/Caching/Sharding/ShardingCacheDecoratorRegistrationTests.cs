using Encina.Caching;
using Encina.Caching.Sharding;
using Encina.Sharding.Execution;
using Encina.Sharding.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Encina.UnitTests.Caching.Sharding;

/// <summary>
/// Unit tests for the decoration done by <see cref="ShardingCacheServiceCollectionExtensions"/> of an
/// existing registration, for each kind of service descriptor (instance, factory, implementation type).
/// </summary>
public sealed class ShardingCacheDecoratorRegistrationTests
{
    [Theory]
    [InlineData("instance")]
    [InlineData("factory")]
    [InlineData("type")]
    public void DirectoryCaching_DecoratesTheExistingStore(string registration)
    {
        var services = CreateServices();
        var existing = new InMemoryShardDirectoryStore();
        switch (registration)
        {
            case "instance": services.AddSingleton<IShardDirectoryStore>(existing); break;
            case "factory": services.AddSingleton<IShardDirectoryStore>(_ => existing); break;
            default: services.AddSingleton<IShardDirectoryStore, InMemoryShardDirectoryStore>(); break;
        }

        services.AddEncinaShardingCaching(o => o.EnableDirectoryCaching = true);

        using var provider = services.BuildServiceProvider(validateScopes: true);
        var store = provider.GetRequiredService<IShardDirectoryStore>();
        store.ShouldBeOfType<CachedShardDirectoryStore>();
        provider.GetRequiredService<CachedShardDirectoryStore>().ShouldBeSameAs(store);

        store.AddMapping("key-1", "shard-1");
        store.GetAllMappings()["key-1"].ShouldBe("shard-1");
        if (registration != "type")
        {
            existing.GetMapping("key-1").ShouldBe("shard-1");
        }
    }

    [Theory]
    [InlineData("instance")]
    [InlineData("factory")]
    [InlineData("type")]
    public async Task ScatterGatherCaching_DecoratesTheExistingExecutor(string registration)
    {
        var services = CreateServices();
        var existing = new RecordingExecutor();
        var typeInstances = new List<RecordingExecutor>();
        services.AddSingleton(typeInstances);
        switch (registration)
        {
            case "instance": services.AddSingleton<IShardedQueryExecutor>(existing); break;
            case "factory": services.AddSingleton<IShardedQueryExecutor>(_ => existing); break;
            default: services.AddSingleton<IShardedQueryExecutor, TrackedExecutor>(); break;
        }

        services.AddEncinaShardingCaching(o => o.EnableScatterGatherCaching = true);

        using var provider = services.BuildServiceProvider(validateScopes: true);
        var executor = provider.GetRequiredService<IShardedQueryExecutor>();
        executor.ShouldBeOfType<CachedShardedQueryExecutor>();

        await executor.ExecuteAllAsync<int>((_, _) => null!);

        var inner = registration == "type" ? typeInstances.ShouldHaveSingleItem() : existing;
        inner.Calls.ShouldBe(1);
    }

    [Fact]
    public void Decorators_WithoutExistingRegistrations_RegisterNothing()
    {
        var services = CreateServices();

        services.AddEncinaShardingCaching(o =>
        {
            o.EnableDirectoryCaching = true;
            o.EnableScatterGatherCaching = true;
        });

        services.ShouldNotContain(d => d.ServiceType == typeof(IShardDirectoryStore));
        services.ShouldNotContain(d => d.ServiceType == typeof(IShardedQueryExecutor));
    }

    private static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<ICacheProvider>());
        services.AddLogging();
        return services;
    }

    private class RecordingExecutor : IShardedQueryExecutor
    {
        public int Calls { get; private set; }

        public Task<Either<EncinaError, Encina.Sharding.ShardedQueryResult<T>>> ExecuteAsync<T>(
            IEnumerable<string> shardIds,
            Func<string, CancellationToken, Task<Either<EncinaError, IReadOnlyList<T>>>> queryFactory,
            CancellationToken cancellationToken = default) => Record<T>();

        public Task<Either<EncinaError, Encina.Sharding.ShardedQueryResult<T>>> ExecuteAllAsync<T>(
            Func<string, CancellationToken, Task<Either<EncinaError, IReadOnlyList<T>>>> queryFactory,
            CancellationToken cancellationToken = default) => Record<T>();

        private Task<Either<EncinaError, Encina.Sharding.ShardedQueryResult<T>>> Record<T>()
        {
            Calls++;
            return Task.FromResult<Either<EncinaError, Encina.Sharding.ShardedQueryResult<T>>>(
                EncinaError.New("recorded"));
        }
    }

    private sealed class TrackedExecutor : RecordingExecutor
    {
        public TrackedExecutor(List<RecordingExecutor> instances) => instances.Add(this);
    }
}
