#pragma warning disable CA2012 // NSubstitute ValueTask stubbing pattern

using Encina.RabbitMQ;
using Microsoft.Extensions.Logging.Abstractions;
using RabbitMQ.Client;

namespace Encina.UnitTests.Transports;

/// <summary>
/// Runs every <c>EncinaErrors</c> producer of <c>Encina.RabbitMQ</c> and reads the declared category back
/// (#3731, ADR-062: wrapped channel exceptions and the unimplemented RPC pattern are <c>Internal</c>, R4 and D7).
/// </summary>
[Trait("Category", "Unit")]
public sealed class RabbitMQErrorCategoryTests
{
    private readonly IChannel _channel = Substitute.For<IChannel>();

    private RabbitMQMessagePublisher CreatePublisher() =>
        new(_channel, NullLogger<RabbitMQMessagePublisher>.Instance,
            Options.Create(new EncinaRabbitMQOptions { ExchangeName = "test-exchange", Durable = true }));

    private void ChannelThrows() =>
        _channel
            .When(c => c.BasicPublishAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<BasicProperties>(),
                Arg.Any<ReadOnlyMemory<byte>>(), Arg.Any<CancellationToken>()))
            .Do(_ => throw new InvalidOperationException("boom"));

    private sealed record Message(int Id);

    private sealed record Request(string Query);

    private sealed record Response(string Result);

    [Fact]
    public async Task PublishAsync_ChannelThrows_DeclaresInternal()
    {
        ChannelThrows();

        var result = await CreatePublisher().PublishAsync(new Message(1));

        TransportErrorAssert.Declares(result, "RABBITMQ_PUBLISH_FAILED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task SendToQueueAsync_ChannelThrows_DeclaresInternal()
    {
        ChannelThrows();

        var result = await CreatePublisher().SendToQueueAsync("test-queue", new Message(1));

        TransportErrorAssert.Declares(result, "RABBITMQ_SEND_FAILED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task RequestAsync_RpcNotImplemented_DeclaresInternal()
    {
        var result = await CreatePublisher().RequestAsync<Request, Response>(new Request("q"));

        TransportErrorAssert.Declares(result, "RABBITMQ_RPC_NOT_IMPLEMENTED", ErrorCategory.Internal);
    }
}
