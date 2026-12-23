using Encina.Cdc.Debezium;
using Encina.Cdc.Debezium.Kafka;
using Microsoft.Extensions.DependencyInjection;

namespace Encina.GuardTests.Cdc.Debezium;

/// <summary>
/// Guard clause tests for Debezium <see cref="ServiceCollectionExtensions"/>.
/// Verifies that null parameters are properly guarded for both HTTP and Kafka registration methods.
/// </summary>
public sealed class ServiceCollectionExtensionsDebeziumGuardTests
{
    #region AddEncinaCdcDebezium Guards

    /// <summary>
    /// Verifies that AddEncinaCdcDebezium throws ArgumentNullException when services is null.
    /// </summary>
    [Fact]
    public void AddEncinaCdcDebezium_NullServices_ShouldThrowArgumentNullException()
    {
        // Arrange
        IServiceCollection services = null!;

        // Act
        var act = () => services.AddEncinaCdcDebezium(_ => { });

        // Assert
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("services");
    }

    /// <summary>
    /// Verifies that AddEncinaCdcDebezium throws ArgumentNullException when configure is null.
    /// </summary>
    [Fact]
    public void AddEncinaCdcDebezium_NullConfigure_ShouldThrowArgumentNullException()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var act = () => services.AddEncinaCdcDebezium(null!);

        // Assert
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("configure");
    }

    #endregion

    #region AddEncinaCdcDebeziumKafka Guards

    /// <summary>
    /// Verifies that AddEncinaCdcDebeziumKafka throws ArgumentNullException when services is null.
    /// </summary>
    [Fact]
    public void AddEncinaCdcDebeziumKafka_NullServices_ShouldThrowArgumentNullException()
    {
        // Arrange
        IServiceCollection services = null!;

        // Act
        var act = () => services.AddEncinaCdcDebeziumKafka(_ => { });

        // Assert
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("services");
    }

    /// <summary>
    /// Verifies that AddEncinaCdcDebeziumKafka throws ArgumentNullException when configure is null.
    /// </summary>
    [Fact]
    public void AddEncinaCdcDebeziumKafka_NullConfigure_ShouldThrowArgumentNullException()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var act = () => services.AddEncinaCdcDebeziumKafka(null!);

        // Assert
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("configure");
    }

    /// <summary>
    /// Verifies that AddEncinaCdcDebeziumKafka rejects unrecognized option values.
    /// </summary>
    [Theory]
    [InlineData("Ssl-Typo", null, "earliest", nameof(DebeziumKafkaOptions.SecurityProtocol))]
    [InlineData(null, "Plainn", "earliest", nameof(DebeziumKafkaOptions.SaslMechanism))]
    [InlineData(null, null, "oldest", nameof(DebeziumKafkaOptions.AutoOffsetReset))]
    public void AddEncinaCdcDebeziumKafka_UnrecognizedValue_ShouldThrowArgumentException(
        string? securityProtocol, string? saslMechanism, string autoOffsetReset, string expectedParamName)
    {
        var services = new ServiceCollection();

        var act = () => services.AddEncinaCdcDebeziumKafka(options =>
        {
            options.SecurityProtocol = securityProtocol;
            options.SaslMechanism = saslMechanism;
            options.AutoOffsetReset = autoOffsetReset;
        });

        Should.Throw<ArgumentException>(act).ParamName.ShouldBe(expectedParamName);
    }

    /// <summary>
    /// Verifies that unset (null) security values register without error.
    /// </summary>
    [Fact]
    public void AddEncinaCdcDebeziumKafka_NullSecurityValues_ShouldRegister()
    {
        var services = new ServiceCollection();

        services.AddEncinaCdcDebeziumKafka(options =>
        {
            options.SecurityProtocol = null;
            options.SaslMechanism = null;
        });

        services.ShouldContain(d => d.ServiceType == typeof(DebeziumKafkaOptions));
    }

    #endregion
}
