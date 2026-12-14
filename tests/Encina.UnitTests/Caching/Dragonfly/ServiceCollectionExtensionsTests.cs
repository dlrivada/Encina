using Encina.Caching.Dragonfly;
using Encina.Caching.Redis;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Encina.UnitTests.Caching.Dragonfly;

/// <summary>
/// Unit tests for <see cref="ServiceCollectionExtensions"/>.
/// </summary>
public class ServiceCollectionExtensionsTests
{
    private readonly IConnectionMultiplexer _connectionMultiplexer;

    public ServiceCollectionExtensionsTests()
    {
        _connectionMultiplexer = Substitute.For<IConnectionMultiplexer>();
    }

    [Fact]
    public void AddEncinaDragonflyCache_WithConnectionString_RegistersLazyMultiplexer()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddEncinaDragonflyCache("localhost:6379");

        // Assert
        result.ShouldBe(services);
        services.ShouldContain(sd => sd.ServiceType == typeof(IConnectionMultiplexer) && sd.ImplementationFactory != null);
    }

    [Fact]
    public void AddEncinaDragonflyCache_WithOptions_AppliesBothOptions()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddEncinaDragonflyCache(
            "localhost:6379",
            options => options.KeyPrefix = "cache:",
            options => options.KeyPrefix = "lock:");

        // Assert
        result.ShouldBe(services);
        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IOptions<RedisCacheOptions>>().Value.KeyPrefix.ShouldBe("cache:");
        provider.GetRequiredService<IOptions<RedisLockOptions>>().Value.KeyPrefix.ShouldBe("lock:");
    }

    [Fact]
    public void AddEncinaDragonflyCache_WithMultiplexer_ValidParameters_RegistersServices()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddEncinaDragonflyCache(_connectionMultiplexer);

        // Assert
        result.ShouldBe(services);
        services.ShouldContain(sd => sd.ServiceType == typeof(IConnectionMultiplexer));
    }

    [Fact]
    public void AddEncinaDragonflyCache_WithMultiplexerAndOptions_ValidParameters_RegistersServices()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddEncinaDragonflyCache(
            _connectionMultiplexer,
            _ => { },
            _ => { });

        // Assert
        result.ShouldBe(services);
        services.ShouldContain(sd => sd.ServiceType == typeof(IConnectionMultiplexer));
    }
}
