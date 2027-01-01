using Encina.DistributedLock;
using Encina.DistributedLock.Redis;
using Encina.Messaging.Health;
using StackExchange.Redis;

namespace Encina.UnitTests.DistributedLock.Redis;

/// <summary>
/// Unit tests for <see cref="ServiceCollectionExtensions"/>.
/// </summary>
public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddEncinaDistributedLockRedis_WithConnectionString_RegistersProvider()
    {
        // Arrange — registration is lazy, so no connection is opened here
        var services = new ServiceCollection();

        // Act
        var result = services.AddEncinaDistributedLockRedis("localhost:6379");

        // Assert
        result.ShouldBeSameAs(services);
        services.ShouldContain(d => d.ServiceType == typeof(IDistributedLockProvider) && d.ImplementationType == typeof(RedisDistributedLockProvider));
    }

    [Fact]
    public void AddEncinaDistributedLockRedis_WithConnectionStringAndConfigure_RegistersProviderAndAppliesConfigure()
    {
        // Arrange — registration is lazy, so no connection is opened here
        var services = new ServiceCollection();

        // Act
        var result = services.AddEncinaDistributedLockRedis("localhost:6379", opts => opts.ProviderHealthCheck.Enabled = false);

        // Assert
        result.ShouldBeSameAs(services);
        services.ShouldContain(d => d.ServiceType == typeof(IDistributedLockProvider) && d.ImplementationType == typeof(RedisDistributedLockProvider));
        services.ShouldNotContain(d => d.ServiceType == typeof(IEncinaHealthCheck));
    }

    [Fact]
    public void AddEncinaDistributedLockRedis_WithConnectionMultiplexer_ShouldRegisterProvider()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        var multiplexer = Substitute.For<IConnectionMultiplexer>();

        // Act
        services.AddEncinaDistributedLockRedis(multiplexer);

        // Assert
        var serviceProvider = services.BuildServiceProvider();
        var provider = serviceProvider.GetService<IDistributedLockProvider>();
        provider.ShouldNotBeNull();
        provider.ShouldBeOfType<RedisDistributedLockProvider>();
    }

    [Fact]
    public void AddEncinaDistributedLockRedis_WithOptions_ShouldConfigureOptions()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        var multiplexer = Substitute.For<IConnectionMultiplexer>();

        // Act
        services.AddEncinaDistributedLockRedis(multiplexer, options =>
        {
            options.Database = 5;
            options.KeyPrefix = "myapp";
        });

        // Assert
        var serviceProvider = services.BuildServiceProvider();
        var provider = serviceProvider.GetService<IDistributedLockProvider>();
        provider.ShouldNotBeNull();
    }
}
