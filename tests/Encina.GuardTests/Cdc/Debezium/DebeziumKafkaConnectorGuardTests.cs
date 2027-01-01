using Encina.Cdc.Abstractions;
using Encina.Cdc.Debezium.Kafka;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.GuardTests.Cdc.Debezium;

/// <summary>
/// Guard clause tests for <c>DebeziumKafkaConnector</c>: constructor null checks and rejection of
/// unrecognized option values when the consumer configuration is built.
/// </summary>
public sealed class DebeziumKafkaConnectorGuardTests
{
    private static readonly ILogger<DebeziumKafkaConnector> Logger = NullLogger<DebeziumKafkaConnector>.Instance;

    [Fact]
    public void Constructor_NullOptions_ShouldThrowArgumentNullException() =>
        Should.Throw<ArgumentNullException>(() =>
                new DebeziumKafkaConnector(null!, Substitute.For<ICdcPositionStore>(), Logger))
            .ParamName.ShouldBe("options");

    [Fact]
    public void Constructor_NullPositionStore_ShouldThrowArgumentNullException() =>
        Should.Throw<ArgumentNullException>(() =>
                new DebeziumKafkaConnector(new DebeziumKafkaOptions(), null!, Logger))
            .ParamName.ShouldBe("positionStore");

    [Fact]
    public void Constructor_NullLogger_ShouldThrowArgumentNullException() =>
        Should.Throw<ArgumentNullException>(() =>
                new DebeziumKafkaConnector(new DebeziumKafkaOptions(), Substitute.For<ICdcPositionStore>(), null!))
            .ParamName.ShouldBe("logger");

    [Fact]
    public void BuildConfig_UnrecognizedSaslMechanism_ShouldThrowArgumentException() =>
        Should.Throw<ArgumentException>(() =>
                DebeziumKafkaConnector.BuildConfig(new DebeziumKafkaOptions { SaslMechanism = "nope" }))
            .ParamName.ShouldBe(nameof(DebeziumKafkaOptions.SaslMechanism));
}
