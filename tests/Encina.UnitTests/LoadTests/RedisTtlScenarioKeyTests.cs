using Encina.Caching.Redis;
using Encina.NBomber.Scenarios;
using Encina.NBomber.Scenarios.Caching;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using RedisDistributedLockProvider = Encina.DistributedLock.Redis.RedisDistributedLockProvider;
using RedisLockOptions = Encina.DistributedLock.Redis.RedisLockOptions;

namespace Encina.UnitTests.LoadTests;

/// <summary>
/// The NBomber TTL accuracy scenarios must read the TTL of the Redis key the provider really wrote (#5836).
/// The real providers write through a fake <see cref="IDatabase"/> that records the key.
/// </summary>
public sealed class RedisTtlScenarioKeyTests
{
    [Theory]
    [InlineData("nbomber")]
    [InlineData("")]
    public async Task CacheTtlScenario_ReadsTheKeyTheCacheProviderWrote(string keyPrefix)
    {
        var (database, connection) = CreateFakeRedis();
        var provider = new RedisCacheProvider(
            connection,
            Options.Create(new RedisCacheOptions { KeyPrefix = keyPrefix }),
            NullLogger<RedisCacheProvider>.Instance);
        var factory = Substitute.For<ICacheProviderFactory>();
        factory.Options.Returns(new CacheProviderOptions { KeyPrefix = keyPrefix });
        var context = new CacheScenarioContext(factory, "redis");

        var (writeKey, storedKey) = RedisTtlScenarioKeys.NextCacheTtlKeys(context);
        await provider.SetAsync(writeKey, "ttl-test", TimeSpan.FromSeconds(5), CancellationToken.None);

        storedKey.ShouldBe(RecordedStringSetKey(database));
    }

    [Theory]
    [InlineData("nbomber")]
    [InlineData("")]
    public async Task LockTimeoutScenario_ReadsTheKeyTheLockProviderWrote(string keyPrefix)
    {
        var (database, connection) = CreateFakeRedis();
        var provider = new RedisDistributedLockProvider(
            connection,
            Options.Create(new RedisLockOptions { KeyPrefix = keyPrefix }),
            NullLogger<RedisDistributedLockProvider>.Instance);
        const string resource = "resource-1";

        // The fake database answers false to the SET NX, so the single attempt fails; the key is recorded anyway.
        await provider.TryAcquireAsync(
            resource,
            TimeSpan.FromSeconds(3),
            TimeSpan.Zero,
            TimeSpan.FromMilliseconds(50),
            CancellationToken.None);

        RedisTtlScenarioKeys.LockStoredKey(keyPrefix, resource).ShouldBe(RecordedStringSetKey(database));
    }

    private static (IDatabase Database, IConnectionMultiplexer Connection) CreateFakeRedis()
    {
        var database = Substitute.For<IDatabase>();
        var connection = Substitute.For<IConnectionMultiplexer>();
        connection.GetDatabase(Arg.Any<int>(), Arg.Any<object?>()).Returns(database);
        return (database, connection);
    }

    private static string RecordedStringSetKey(IDatabase database)
    {
        var call = database.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IDatabase.StringSetAsync));
        return ((RedisKey)call.GetArguments()[0]!).ToString();
    }
}
