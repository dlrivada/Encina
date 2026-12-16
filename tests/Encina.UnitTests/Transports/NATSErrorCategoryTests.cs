#pragma warning disable CA2012 // NSubstitute ValueTask stubbing pattern

using System.Text;
using Encina.NATS;
using Microsoft.Extensions.Logging.Abstractions;
using NATS.Client.Core;
using NATS.Client.JetStream;
using NATS.Client.JetStream.Models;
using NSubstitute.ExceptionExtensions;

namespace Encina.UnitTests.Transports;

/// <summary>
/// Runs every <c>EncinaErrors</c> producer of <c>Encina.NATS</c> and reads the declared category back
/// (#3731, ADR-062). A request that exceeds its time budget is <c>Timeout</c> (status 500 to 504); wrapped
/// exceptions and the disabled JetStream are <c>Internal</c>. <c>NATS_DESERIALIZE_FAILED</c> (a reply that reads as
/// <c>null</c>) is held at <c>Internal</c> pending the maintainer's decision (D14 of the register of #3731): the
/// test pins today's category.
/// </summary>
[Trait("Category", "Unit")]
public sealed class NATSErrorCategoryTests
{
    private readonly INatsConnection _connection = Substitute.For<INatsConnection>();
    private readonly INatsJSContext _jetStream = Substitute.For<INatsJSContext>();

    private NATSMessagePublisher CreatePublisher(bool jetStream = true) =>
        new(_connection, jetStream ? _jetStream : null, NullLogger<NATSMessagePublisher>.Instance,
            Options.Create(new EncinaNATSOptions { SubjectPrefix = "test" }));

    private void RequestReturns(byte[] data) =>
        _connection.RequestAsync<byte[], byte[]>(
                Arg.Any<string>(), Arg.Any<byte[]?>(), Arg.Any<NatsHeaders?>(), Arg.Any<INatsSerialize<byte[]>?>(),
                Arg.Any<INatsDeserialize<byte[]>?>(), Arg.Any<NatsPubOpts?>(), Arg.Any<NatsSubOpts?>(),
                Arg.Any<CancellationToken>())
            .Returns(new ValueTask<NatsMsg<byte[]>>(new NatsMsg<byte[]> { Data = data }));

    private void RequestThrows(Exception exception) =>
        _connection.RequestAsync<byte[], byte[]>(
                Arg.Any<string>(), Arg.Any<byte[]?>(), Arg.Any<NatsHeaders?>(), Arg.Any<INatsSerialize<byte[]>?>(),
                Arg.Any<INatsDeserialize<byte[]>?>(), Arg.Any<NatsPubOpts?>(), Arg.Any<NatsSubOpts?>(),
                Arg.Any<CancellationToken>())
            .Returns<ValueTask<NatsMsg<byte[]>>>(_ => throw exception);

    private sealed record Message(int Id);

    private sealed record Ping(string Text);

    private sealed record Pong(string Text);

    [Fact]
    public async Task PublishAsync_ConnectionThrows_DeclaresInternal()
    {
        _connection
            .When(c => c.PublishAsync(
                Arg.Any<string>(), Arg.Any<byte[]>(), Arg.Any<NatsHeaders?>(), Arg.Any<string?>(),
                Arg.Any<INatsSerialize<byte[]>?>(), Arg.Any<NatsPubOpts?>(), Arg.Any<CancellationToken>()))
            .Do(_ => throw new InvalidOperationException("boom"));

        var result = await CreatePublisher().PublishAsync(new Message(1));

        TransportErrorAssert.Declares(result, "NATS_PUBLISH_FAILED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task RequestAsync_NullReply_DeclaresInternalHeldPendingDecision()
    {
        RequestReturns(Encoding.UTF8.GetBytes("null"));

        var result = await CreatePublisher().RequestAsync<Ping, Pong>(new Ping("ping"));

        TransportErrorAssert.Declares(result, "NATS_DESERIALIZE_FAILED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task RequestAsync_TimeBudgetExceeded_DeclaresTimeoutAnswering504()
    {
        RequestThrows(new OperationCanceledException());

        var result = await CreatePublisher().RequestAsync<Ping, Pong>(new Ping("ping"), timeout: TimeSpan.FromSeconds(5));

        TransportErrorAssert.Declares(result, "NATS_REQUEST_TIMEOUT", ErrorCategory.Timeout);
    }

    [Fact]
    public async Task RequestAsync_ConnectionThrows_DeclaresInternal()
    {
        RequestThrows(new InvalidOperationException("boom"));

        var result = await CreatePublisher().RequestAsync<Ping, Pong>(new Ping("ping"));

        TransportErrorAssert.Declares(result, "NATS_REQUEST_FAILED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task JetStreamPublishAsync_JetStreamDisabled_DeclaresInternal()
    {
        var result = await CreatePublisher(jetStream: false).JetStreamPublishAsync(new Message(1));

        TransportErrorAssert.Declares(result, "NATS_JETSTREAM_NOT_ENABLED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task JetStreamPublishAsync_JetStreamThrows_DeclaresInternal()
    {
        _jetStream.PublishAsync<byte[]>(
                Arg.Any<string>(), Arg.Any<byte[]>(), Arg.Any<INatsSerialize<byte[]>?>(), Arg.Any<NatsJSPubOpts?>(),
                Arg.Any<NatsHeaders?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("boom"));

        var result = await CreatePublisher().JetStreamPublishAsync(new Message(1));

        TransportErrorAssert.Declares(result, "NATS_JETSTREAM_PUBLISH_FAILED", ErrorCategory.Internal);
    }
}
