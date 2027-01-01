using Encina.Caching.Garnet;
using Encina.Caching.Redis;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Encina.UnitTests.Caching.Garnet;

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
    public void AddEncinaGarnetCache_WithConnectionString_RegistersLazyMultiplexer()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddEncinaGarnetCache("localhost:3278");

        // Assert
        result.ShouldBe(services);
        services.ShouldContain(sd => sd.ServiceType == typeof(IConnectionMultiplexer) && sd.ImplementationFactory != null);
    }

    [Fact]
    public void AddEncinaGarnetCache_WithOptions_AppliesBothOptions()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddEncinaGarnetCache(
            "localhost:3278",
            options => options.KeyPrefix = "cache:",
            options => options.KeyPrefix = "lock:");

        // Assert
        result.ShouldBe(services);
        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IOptions<RedisCacheOptions>>().Value.KeyPrefix.ShouldBe("cache:");
        provider.GetRequiredService<IOptions<RedisLockOptions>>().Value.KeyPrefix.ShouldBe("lock:");
    }

    [Fact]
    public void AddEncinaGarnetCache_WithMultiplexer_ValidParameters_RegistersServices()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddEncinaGarnetCache(_connectionMultiplexer);

        // Assert
        result.ShouldBe(services);
        services.ShouldContain(sd => sd.ServiceType == typeof(IConnectionMultiplexer));
    }

    [Fact]
    public void AddEncinaGarnetCache_WithMultiplexerAndOptions_ValidParameters_RegistersServices()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddEncinaGarnetCache(
            _connectionMultiplexer,
            _ => { },
            _ => { });

        // Assert
        result.ShouldBe(services);
        services.ShouldContain(sd => sd.ServiceType == typeof(IConnectionMultiplexer));
    }
}
