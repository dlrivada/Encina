using Encina.AzureFunctions.Durable;
using Encina.Messaging.Health;

namespace Encina.UnitTests.AzureFunctions.Durable;

public class DurableFunctionsHealthCheckTests
{
    [Fact]
    public void Constructor_WithValidOptions_CreatesInstance()
    {
        // Arrange
        var options = Options.Create(new DurableFunctionsOptions());

        // Act
        var healthCheck = new DurableFunctionsHealthCheck(options);

        // Assert
        healthCheck.ShouldNotBeNull();
    }

    [Fact]
    public void Name_ReturnsConfiguredName()
    {
        // Arrange
        var options = Options.Create(new DurableFunctionsOptions
        {
            ProviderHealthCheck = new ProviderHealthCheckOptions
            {
                Name = "custom-durable-check"
            }
        });
        var healthCheck = new DurableFunctionsHealthCheck(options);

        // Act & Assert
        healthCheck.Name.ShouldBe("custom-durable-check");
    }

    [Fact]
    public void Name_WhenNull_ReturnsDefaultName()
    {
        // Arrange
        var options = Options.Create(new DurableFunctionsOptions
        {
            ProviderHealthCheck = new ProviderHealthCheckOptions
            {
                Name = null
            }
        });
        var healthCheck = new DurableFunctionsHealthCheck(options);

        // Act & Assert
        healthCheck.Name.ShouldBe("encina-durable-functions");
    }

    [Fact]
    public void Tags_ReturnsConfiguredTags()
    {
        // Arrange
        var expectedTags = new[] { "tag1", "tag2" };
        var options = Options.Create(new DurableFunctionsOptions
        {
            ProviderHealthCheck = new ProviderHealthCheckOptions
            {
                Tags = expectedTags
            }
        });
        var healthCheck = new DurableFunctionsHealthCheck(options);

        // Act & Assert
        healthCheck.Tags.ShouldBe(expectedTags);
    }

    [Fact]
    public async Task CheckHealthAsync_WithValidConfiguration_ReturnsHealthy()
    {
        // Arrange
        var options = Options.Create(new DurableFunctionsOptions());
        var healthCheck = new DurableFunctionsHealthCheck(options);

        // Act
        var result = await healthCheck.CheckHealthAsync();

        // Assert
        result.Status.ShouldBe(HealthStatus.Healthy);
        result.Description!.ShouldContain("configured and ready");
    }

    [Fact]
    public async Task CheckHealthAsync_IncludesConfigurationInData()
    {
        // Arrange
        var options = Options.Create(new DurableFunctionsOptions
        {
            DefaultMaxRetries = 5,
            DefaultBackoffCoefficient = 2.5
        });
        var healthCheck = new DurableFunctionsHealthCheck(options);

        // Act
        var result = await healthCheck.CheckHealthAsync();

        // Assert
        result.Data.ShouldContainKey("defaultMaxRetries");
        result.Data["defaultMaxRetries"].ShouldBe(5);
        result.Data["defaultBackoffCoefficient"].ShouldBe(2.5);
    }

    [Fact]
    public async Task CheckHealthAsync_WithNegativeRetries_ReturnsDegraded()
    {
        // Arrange
        var options = Options.Create(new DurableFunctionsOptions
        {
            DefaultMaxRetries = -1
        });
        var healthCheck = new DurableFunctionsHealthCheck(options);

        // Act
        var result = await healthCheck.CheckHealthAsync();

        // Assert
        result.Status.ShouldBe(HealthStatus.Degraded);
        result.Description!.ShouldContain("DefaultMaxRetries cannot be negative");
    }

    [Fact]
    public async Task CheckHealthAsync_WithZeroFirstRetryInterval_ReturnsDegraded()
    {
        // Arrange
        var options = Options.Create(new DurableFunctionsOptions
        {
            DefaultFirstRetryInterval = TimeSpan.Zero
        });
        var healthCheck = new DurableFunctionsHealthCheck(options);

        // Act
        var result = await healthCheck.CheckHealthAsync();

        // Assert
        result.Status.ShouldBe(HealthStatus.Degraded);
        result.Description!.ShouldContain("DefaultFirstRetryInterval must be positive");
    }

    [Fact]
    public async Task CheckHealthAsync_WithZeroBackoffCoefficient_ReturnsDegraded()
    {
        // Arrange
        var options = Options.Create(new DurableFunctionsOptions
        {
            DefaultBackoffCoefficient = 0
        });
        var healthCheck = new DurableFunctionsHealthCheck(options);

        // Act
        var result = await healthCheck.CheckHealthAsync();

        // Assert
        result.Status.ShouldBe(HealthStatus.Degraded);
        result.Description!.ShouldContain("DefaultBackoffCoefficient must be positive");
    }

    [Fact]
    public async Task CheckHealthAsync_WithInvalidSagaTimeout_ReturnsDegraded()
    {
        // Arrange
        var options = Options.Create(new DurableFunctionsOptions
        {
            DefaultSagaTimeout = TimeSpan.FromSeconds(-1)
        });
        var healthCheck = new DurableFunctionsHealthCheck(options);

        // Act
        var result = await healthCheck.CheckHealthAsync();

        // Assert
        result.Status.ShouldBe(HealthStatus.Degraded);
        result.Description!.ShouldContain("DefaultSagaTimeout must be positive");
    }

    [Fact]
    public async Task CheckHealthAsync_WithMultipleIssues_ReportsAllIssues()
    {
        // Arrange
        var options = Options.Create(new DurableFunctionsOptions
        {
            DefaultMaxRetries = -1,
            DefaultBackoffCoefficient = 0
        });
        var healthCheck = new DurableFunctionsHealthCheck(options);

        // Act
        var result = await healthCheck.CheckHealthAsync();

        // Assert
        result.Status.ShouldBe(HealthStatus.Degraded);
        result.Description!.ShouldContain("DefaultMaxRetries cannot be negative");
        result.Description!.ShouldContain("DefaultBackoffCoefficient must be positive");
    }

    [Fact]
    public async Task CheckHealthAsync_WithZeroMaxRetryInterval_ReturnsDegraded()
    {
        var healthCheck = new DurableFunctionsHealthCheck(Options.Create(new DurableFunctionsOptions
        {
            DefaultMaxRetryInterval = TimeSpan.Zero
        }));

        var result = await healthCheck.CheckHealthAsync();

        result.Status.ShouldBe(HealthStatus.Degraded);
        result.Description!.ShouldContain("DefaultMaxRetryInterval must be positive");
        ((List<string>)result.Data["issues"]).ShouldBe(["DefaultMaxRetryInterval must be positive"]);
    }

    [Fact]
    public async Task CheckHealthAsync_WithAllInvalid_ListsIssuesInOrderInDataAndDescription()
    {
        var healthCheck = new DurableFunctionsHealthCheck(Options.Create(new DurableFunctionsOptions
        {
            DefaultMaxRetries = -1,
            DefaultFirstRetryInterval = TimeSpan.Zero,
            DefaultBackoffCoefficient = 0,
            DefaultMaxRetryInterval = TimeSpan.Zero,
            DefaultSagaTimeout = TimeSpan.Zero
        }));

        var result = await healthCheck.CheckHealthAsync();

        string[] expected =
        [
            "DefaultMaxRetries cannot be negative",
            "DefaultFirstRetryInterval must be positive",
            "DefaultBackoffCoefficient must be positive",
            "DefaultMaxRetryInterval must be positive",
            "DefaultSagaTimeout must be positive if set"
        ];
        result.Status.ShouldBe(HealthStatus.Degraded);
        ((List<string>)result.Data["issues"]).ShouldBe(expected);
        result.Description.ShouldBe("Durable Functions configuration has issues: " + string.Join("; ", expected));
    }

    [Fact]
    public async Task CheckHealthAsync_WithDefaults_ReportsAllDataEntriesAndNoIssues()
    {
        var healthCheck = new DurableFunctionsHealthCheck(Options.Create(new DurableFunctionsOptions()));

        var result = await healthCheck.CheckHealthAsync();

        result.Status.ShouldBe(HealthStatus.Healthy);
        result.Description.ShouldBe("Durable Functions integration is configured and ready");
        result.Data["defaultMaxRetries"].ShouldBe(3);
        result.Data["defaultFirstRetryInterval"].ShouldBe(TimeSpan.FromSeconds(5).ToString());
        result.Data["defaultBackoffCoefficient"].ShouldBe(2.0);
        result.Data["continueCompensationOnError"].ShouldBe(true);
        result.Data.ShouldNotContainKey("defaultSagaTimeout");
        result.Data.ShouldNotContainKey("issues");
    }

    [Fact]
    public async Task CheckHealthAsync_WithValidSagaTimeout_IncludesInData()
    {
        // Arrange
        var timeout = TimeSpan.FromHours(1);
        var options = Options.Create(new DurableFunctionsOptions
        {
            DefaultSagaTimeout = timeout
        });
        var healthCheck = new DurableFunctionsHealthCheck(options);

        // Act
        var result = await healthCheck.CheckHealthAsync();

        // Assert
        result.Status.ShouldBe(HealthStatus.Healthy);
        result.Data["defaultSagaTimeout"].ShouldBe(timeout.ToString());
    }
}
