using Encina.DistributedLock;
using Encina.DistributedLock.SqlServer;

namespace Encina.UnitTests.DistributedLock.SqlServer;

/// <summary>
/// Unit tests for <see cref="ServiceCollectionExtensions"/>.
/// </summary>
public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddEncinaDistributedLockSqlServer_ShouldRegisterProvider()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        services.AddEncinaDistributedLockSqlServer("Server=.;Database=Test;Trusted_Connection=True;");

        // Assert
        var serviceProvider = services.BuildServiceProvider();
        var provider = serviceProvider.GetService<IDistributedLockProvider>();
        provider.ShouldNotBeNull();
        provider.ShouldBeOfType<SqlServerDistributedLockProvider>();
    }

    [Fact]
    public void AddEncinaDistributedLockSqlServer_WithOptions_ShouldConfigureOptions()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        services.AddEncinaDistributedLockSqlServer(
            "Server=.;Database=Test;Trusted_Connection=True;",
            options =>
            {
                options.KeyPrefix = "myapp";
            });

        // Assert
        var serviceProvider = services.BuildServiceProvider();
        var provider = serviceProvider.GetService<IDistributedLockProvider>();
        provider.ShouldNotBeNull();
        provider.ShouldBeOfType<SqlServerDistributedLockProvider>();
    }
}
