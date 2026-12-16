using Encina.MQTT;
using Microsoft.Extensions.Logging.Abstractions;
using MQTTnet;

namespace Encina.UnitTests.Transports;

/// <summary>
/// Runs the <c>EncinaErrors</c> producer of <c>Encina.MQTT</c> and reads the declared category back
/// (#3731, ADR-062 R4: a wrapped client exception is <c>Internal</c>).
/// </summary>
[Trait("Category", "Unit")]
public sealed class MQTTErrorCategoryTests
{
    private sealed record Message(int Id);

    [Fact]
    public async Task PublishAsync_ClientThrows_DeclaresInternal()
    {
        var client = Substitute.For<IMqttClient>();
        client.IsConnected.Returns(true);
        client.PublishAsync(Arg.Any<MqttApplicationMessage>(), Arg.Any<CancellationToken>())
            .Returns<MqttClientPublishResult>(_ => throw new InvalidOperationException("boom"));
        var publisher = new MQTTMessagePublisher(
            client,
            NullLogger<MQTTMessagePublisher>.Instance,
            Options.Create(new EncinaMQTTOptions { TopicPrefix = "test", QualityOfService = MqttQualityOfService.AtLeastOnce }));

        var result = await publisher.PublishAsync(new Message(1));

        TransportErrorAssert.Declares(result, "MQTT_PUBLISH_FAILED", ErrorCategory.Internal);
    }
}
