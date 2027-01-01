using Encina.Caching;
using Encina.Caching.Redis;
using Encina.DistributedLock;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Encina.UnitTests.Caching.Redis;

/// <summary>
/// Unit tests for <see cref="ServiceCollectionExtensions"/>.
/// </summary>
public sealed class ServiceCollectionExtensionsTests
{
    private readonly IConnectionMultiplexer _connectionMultiplexer;

    public ServiceCollectionExtensionsTests()
    {
        _connectionMultiplexer = Substitute.For<IConnectionMultiplexer>();
        _connectionMultiplexer.GetDatabase(Arg.Any<int>(), Arg.Any<object?>())
            .Returns(Substitute.For<IDatabase>());
        _connectionMultiplexer.GetSubscriber(Arg.Any<object?>())
            .Returns(Substitute.For<ISubscriber>());
    }

    #region AddEncinaRedisCache(IConnectionMultiplexer) Tests

    [Fact]
    public void AddEncinaRedisCache_WithMultiplexer_RegistersServices()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddEncinaRedisCache(_connectionMultiplexer);

        // Assert
        result.ShouldBe(services);
        services.ShouldContain(sd => sd.ServiceType == typeof(IConnectionMultiplexer));
        services.ShouldContain(sd => sd.ServiceType == typeof(ICacheProvider));
        services.ShouldContain(sd => sd.ServiceType == typeof(IPubSubProvider));
        services.ShouldContain(sd => sd.ServiceType == typeof(IDistributedLockProvider));
    }

    #endregion

    #region AddEncinaRedisCache(IConnectionMultiplexer, Action, Action) Tests

    [Fact]
    public void AddEncinaRedisCache_WithMultiplexerAndOptions_RegistersServices()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddEncinaRedisCache(
            _connectionMultiplexer,
            _ => { },
            _ => { });

        // Assert
        result.ShouldBe(services);
        services.ShouldContain(sd => sd.ServiceType == typeof(IConnectionMultiplexer));
        services.ShouldContain(sd => sd.ServiceType == typeof(ICacheProvider));
        services.ShouldContain(sd => sd.ServiceType == typeof(IPubSubProvider));
        services.ShouldContain(sd => sd.ServiceType == typeof(IDistributedLockProvider));
    }

    #endregion

    #region AddEncinaRedisCache(string) Tests

    [Fact]
    public void AddEncinaRedisCache_WithConnectionString_RegistersServicesWithoutConnecting()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddEncinaRedisCache("localhost:6379");

        // Assert
        result.ShouldBe(services);
        services.ShouldContain(sd => sd.ServiceType == typeof(IConnectionMultiplexer) && sd.ImplementationFactory != null);
        services.ShouldContain(sd => sd.ServiceType == typeof(ICacheProvider));
        services.ShouldContain(sd => sd.ServiceType == typeof(IPubSubProvider));
        services.ShouldContain(sd => sd.ServiceType == typeof(IDistributedLockProvider));
    }

    #endregion

    #region AddEncinaRedisCache(string, Action, Action) Tests

    [Fact]
    public void AddEncinaRedisCache_WithConnectionStringAndOptions_AppliesBothOptions()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddEncinaRedisCache(
            "localhost:6379",
            options => options.KeyPrefix = "cache:",
            options => options.KeyPrefix = "lock:");

        // Assert
        result.ShouldBe(services);
        services.ShouldContain(sd => sd.ServiceType == typeof(IConnectionMultiplexer) && sd.ImplementationFactory != null);

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IOptions<RedisCacheOptions>>().Value.KeyPrefix.ShouldBe("cache:");
        provider.GetRequiredService<IOptions<RedisLockOptions>>().Value.KeyPrefix.ShouldBe("lock:");
    }

    #endregion
}
