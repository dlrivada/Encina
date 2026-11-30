using Confluent.Kafka;
using Encina.Kafka;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.UnitTests.Transports;

/// <summary>
/// Runs every <c>EncinaErrors</c> producer of <c>Encina.Kafka</c> and reads the declared category back
/// (#3731, ADR-062 R4: a wrapped producer exception is <c>Internal</c>).
/// </summary>
[Trait("Category", "Unit")]
public sealed class KafkaErrorCategoryTests
{
    private readonly IProducer<string, byte[]> _producer = Substitute.For<IProducer<string, byte[]>>();

    private KafkaMessagePublisher CreatePublisher() =>
        new(_producer, NullLogger<KafkaMessagePublisher>.Instance,
            Options.Create(new EncinaKafkaOptions { DefaultEventTopic = "events", DefaultCommandTopic = "commands" }));

    private void ProducerThrows() =>
        _producer.ProduceAsync(Arg.Any<string>(), Arg.Any<Message<string, byte[]>>(), Arg.Any<CancellationToken>())
            .Returns<DeliveryResult<string, byte[]>>(_ => throw new InvalidOperationException("boom"));

    private sealed record Payload(string Text);

    private static IEnumerable<(Payload Message, string? Key, string? MessageId)> FailingSequence()
    {
        yield return (new Payload("a"), null, null);
        throw new InvalidOperationException("boom");
    }

    [Fact]
    public async Task ProduceAsync_ProducerThrows_DeclaresInternal()
    {
        ProducerThrows();

        var result = await CreatePublisher().ProduceAsync(new Payload("a"));

        TransportErrorAssert.Declares(result, "KAFKA_PRODUCE_FAILED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task ProduceBatchAsync_SourceSequenceThrows_DeclaresInternal()
    {
        _producer.ProduceAsync(Arg.Any<string>(), Arg.Any<Message<string, byte[]>>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(new DeliveryResult<string, byte[]>
            {
                Topic = "events",
                Partition = new Partition(0),
                Offset = new Offset(1),
                Message = call.Arg<Message<string, byte[]>>()
            }));

        var result = await CreatePublisher().ProduceBatchAsync(FailingSequence());

        TransportErrorAssert.Declares(result, "KAFKA_BATCH_PRODUCE_FAILED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task ProduceWithHeadersAsync_ProducerThrows_DeclaresInternal()
    {
        ProducerThrows();

        var result = await CreatePublisher().ProduceWithHeadersAsync(new Payload("a"), new Dictionary<string, byte[]>());

        TransportErrorAssert.Declares(result, "KAFKA_PRODUCE_HEADERS_FAILED", ErrorCategory.Internal);
    }
}
