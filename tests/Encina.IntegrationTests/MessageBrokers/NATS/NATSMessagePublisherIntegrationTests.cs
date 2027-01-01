using System.Text.Json;
using Encina.NATS;
using Encina.TestInfrastructure.Fixtures;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NATS.Client.Core;
using NATS.Client.JetStream;
using NATS.Client.JetStream.Models;

namespace Encina.IntegrationTests.MessageBrokers.NATS;

/// <summary>
/// Runs every public operation of <see cref="NATSMessagePublisher"/> against a real NATS server (#2866).
/// </summary>
[Collection(NatsJetStreamCollection.Name)]
[Trait("Category", "Integration")]
[Trait("Messaging", "NATS")]
public sealed class NATSMessagePublisherIntegrationTests
{
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(30);

    private readonly NatsFixture _fixture;

    public NATSMessagePublisherIntegrationTests(NatsFixture fixture)
    {
        _fixture = fixture;
    }

    private static NATSMessagePublisher CreatePublisher(
        INatsConnection connection,
        INatsJSContext? jetStream = null,
        string? prefix = null)
    {
        var options = new EncinaNATSOptions();
        if (prefix is not null)
        {
            options.SubjectPrefix = prefix;
        }

        return new NATSMessagePublisher(
            connection,
            jetStream,
            NullLogger<NATSMessagePublisher>.Instance,
            Options.Create(options));
    }

    private static CancellationTokenSource NewLimit() => new(WaitLimit);

    private INatsConnection Connection
    {
        get
        {
            Assert.True(_fixture.IsAvailable, "The NATS container must be running.");
            return _fixture.Connection!;
        }
    }

    private static async Task<(INatsSub<byte[]> Sub, IAsyncEnumerator<NatsMsg<byte[]>> Reader)> SubscribeAsync(
        INatsConnection connection, string subject, CancellationToken ct)
    {
        var sub = await connection.SubscribeCoreAsync<byte[]>(subject, cancellationToken: ct);
        await connection.PingAsync(ct); // round trip: the server has registered the subscription
        return (sub, sub.Msgs.ReadAllAsync(ct).GetAsyncEnumerator(ct));
    }

    [Fact]
    public async Task PublishAsync_ExplicitSubjectAndMessageId_DeliversPayloadAndHeader()
    {
        using var limit = NewLimit();
        var connection = Connection;
        var subject = $"pub.{Guid.NewGuid():N}";
        var (sub, reader) = await SubscribeAsync(connection, subject, limit.Token);
        await using var subHandle = sub;
        await using var readerHandle = reader;
        var publisher = CreatePublisher(connection);

        var result = await publisher.PublishAsync(new Payload("hello"), subject, "msg-1", limit.Token);

        result.IsRight.ShouldBeTrue();
        (await reader.MoveNextAsync()).ShouldBeTrue();
        var msg = reader.Current;
        JsonSerializer.Deserialize<Payload>(msg.Data!)!.Value.ShouldBe("hello");
        msg.Headers.ShouldNotBeNull();
        msg.Headers!["Nats-Msg-Id"].ToString().ShouldBe("msg-1");
    }

    [Fact]
    public async Task PublishAsync_NoSubjectNoMessageId_UsesPrefixAndTypeNameWithGeneratedId()
    {
        using var limit = NewLimit();
        var connection = Connection;
        var prefix = $"pfx{Guid.NewGuid():N}";
        var (sub, reader) = await SubscribeAsync(connection, $"{prefix}.{nameof(Payload)}", limit.Token);
        await using var subHandle = sub;
        await using var readerHandle = reader;
        var publisher = CreatePublisher(connection, prefix: prefix);

        var result = await publisher.PublishAsync(new Payload("x"), cancellationToken: limit.Token);

        result.IsRight.ShouldBeTrue();
        (await reader.MoveNextAsync()).ShouldBeTrue();
        var id = reader.Current.Headers!["Nats-Msg-Id"].ToString();
        id.ShouldNotBeNullOrWhiteSpace();
        Guid.TryParse(id, out _).ShouldBeTrue();
    }

    [Fact]
    public async Task RequestAsync_WithResponder_ReturnsDeserializedResponse()
    {
        using var limit = NewLimit();
        var connection = Connection;
        var subject = $"req.{Guid.NewGuid():N}";
        await using var responder = await StartResponderAsync(connection, subject, _ => JsonSerializer.SerializeToUtf8Bytes(new Reply("pong")), limit.Token);
        var publisher = CreatePublisher(connection);

        var result = await publisher.RequestAsync<Payload, Reply>(new Payload("ping"), subject, TimeSpan.FromSeconds(20), limit.Token);

        result.IsRight.ShouldBeTrue();
        result.IfRight(r => r.Answer.ShouldBe("pong"));
    }

    [Fact]
    public async Task RequestAsync_NoResponder_ReturnsLeft()
    {
        using var limit = NewLimit();
        var publisher = CreatePublisher(Connection);

        var result = await publisher.RequestAsync<Payload, Reply>(
            new Payload("ping"), $"noresp.{Guid.NewGuid():N}", TimeSpan.FromSeconds(20), limit.Token);

        result.IsLeft.ShouldBeTrue();
        result.IfLeft(e => e.GetCode().IfNone(string.Empty).ShouldBe("NATS_REQUEST_FAILED"));
    }

    [Fact]
    public async Task RequestAsync_ResponderNeverReplies_ReturnsTimeout()
    {
        using var limit = NewLimit();
        var connection = Connection;
        var subject = $"slow.{Guid.NewGuid():N}";
        var (sub, reader) = await SubscribeAsync(connection, subject, limit.Token); // receives, never replies
        await using var subHandle = sub;
        await using var readerHandle = reader;
        var publisher = CreatePublisher(connection);

        var result = await publisher.RequestAsync<Payload, Reply>(
            new Payload("ping"), subject, TimeSpan.FromMilliseconds(300), limit.Token);

        result.IsLeft.ShouldBeTrue();
        result.IfLeft(e => e.GetCode().IfNone(string.Empty).ShouldBe("NATS_REQUEST_TIMEOUT"));
    }

    [Fact]
    public async Task RequestAsync_ReplyIsJsonNull_ReturnsDeserializeFailed()
    {
        using var limit = NewLimit();
        var connection = Connection;
        var subject = $"nul.{Guid.NewGuid():N}";
        await using var responder = await StartResponderAsync(connection, subject, _ => "null"u8.ToArray(), limit.Token);
        var publisher = CreatePublisher(connection);

        var result = await publisher.RequestAsync<Payload, Reply>(new Payload("ping"), subject, TimeSpan.FromSeconds(20), limit.Token);

        result.IsLeft.ShouldBeTrue();
        result.IfLeft(e => e.GetCode().IfNone(string.Empty).ShouldBe("NATS_DESERIALIZE_FAILED"));
    }

    // Pins today's behavior, which issue #4361 tracks as a defect: the caller's cancellation becomes a Left.
    // When #4361 is fixed, update this test with the fix.
    [Fact]
    public async Task RequestAsync_CallerTokenCancelled_ReturnsRequestFailedNotTimeout()
    {
        using var limit = NewLimit();
        var connection = Connection;
        var subject = $"cancel.{Guid.NewGuid():N}";
        var (sub, reader) = await SubscribeAsync(connection, subject, limit.Token); // never replies
        await using var subHandle = sub;
        await using var readerHandle = reader;
        var publisher = CreatePublisher(connection);
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(limit.Token);

        var pending = publisher.RequestAsync<Payload, Reply>(new Payload("ping"), subject, TimeSpan.FromSeconds(25), caller.Token).AsTask();
        (await reader.MoveNextAsync()).ShouldBeTrue(); // the request reached the server and is awaiting a reply
        await caller.CancelAsync();
        var result = await pending;

        result.IsLeft.ShouldBeTrue();
        result.IfLeft(e => e.GetCode().IfNone(string.Empty).ShouldBe("NATS_REQUEST_FAILED"));
    }

    [Fact]
    public async Task JetStreamPublishAsync_WithStream_ReturnsAckAndStoresMessage()
    {
        using var limit = NewLimit();
        var js = new NatsJSContext(Connection);
        var stream = $"S{Guid.NewGuid():N}";
        var subject = $"js.{Guid.NewGuid():N}";
        await js.CreateStreamAsync(new StreamConfig(stream, [subject]), limit.Token);
        var publisher = CreatePublisher(Connection, js);

        var result = await publisher.JetStreamPublishAsync(new Payload("stored"), subject, "js-1", limit.Token);

        result.IsRight.ShouldBeTrue();
        result.IfRight(ack =>
        {
            ack.Stream.ShouldBe(stream);
            ack.Sequence.ShouldBeGreaterThan(0UL);
            ack.Duplicate.ShouldBeFalse();
        });
        var info = await js.GetStreamAsync(stream, cancellationToken: limit.Token);
        info.Info.State.Messages.ShouldBe(1);
    }

    [Fact]
    public async Task JetStreamPublishAsync_WithoutJetStreamContext_ReturnsNotEnabled()
    {
        using var limit = NewLimit();
        // The constructor the container uses when no JetStream context is registered.
        var publisher = new NATSMessagePublisher(
            Connection,
            NullLogger<NATSMessagePublisher>.Instance,
            Options.Create(new EncinaNATSOptions()));

        var result = await publisher.JetStreamPublishAsync(new Payload("x"), $"nojs.{Guid.NewGuid():N}", cancellationToken: limit.Token);

        result.IsLeft.ShouldBeTrue();
        result.IfLeft(e => e.GetCode().IfNone(string.Empty).ShouldBe("NATS_JETSTREAM_NOT_ENABLED"));
    }

    [Fact]
    public async Task JetStreamPublishAsync_SubjectWithoutStream_ReturnsPublishFailed()
    {
        using var limit = NewLimit();
        var publisher = CreatePublisher(Connection, new NatsJSContext(Connection));

        var result = await publisher.JetStreamPublishAsync(new Payload("x"), $"nostream.{Guid.NewGuid():N}", cancellationToken: limit.Token);

        result.IsLeft.ShouldBeTrue();
        result.IfLeft(e => e.GetCode().IfNone(string.Empty).ShouldBe("NATS_JETSTREAM_PUBLISH_FAILED"));
    }

    [Fact]
    public async Task PublishAsync_ConnectionNoLongerUsable_ReturnsPublishFailed()
    {
        using var limit = NewLimit();
        Assert.True(_fixture.IsAvailable, "The NATS container must be running.");
        var own = new NatsConnection(new NatsOpts { Url = _fixture.ConnectionString });
        await own.ConnectAsync();
        var publisher = CreatePublisher(own);
        await own.DisposeAsync();

        var result = await publisher.PublishAsync(new Payload("x"), $"dead.{Guid.NewGuid():N}", cancellationToken: limit.Token);

        result.IsLeft.ShouldBeTrue();
        result.IfLeft(e => e.GetCode().IfNone(string.Empty).ShouldBe("NATS_PUBLISH_FAILED"));
    }

    private static async Task<IAsyncDisposable> StartResponderAsync(
        INatsConnection connection, string subject, Func<byte[], byte[]> reply, CancellationToken ct)
    {
        var (sub, reader) = await SubscribeAsync(connection, subject, ct);
        var pump = Task.Run(async () =>
        {
            try
            {
                if (await reader.MoveNextAsync())
                {
                    var msg = reader.Current;
                    await msg.ReplyAsync(reply(msg.Data ?? []), cancellationToken: ct);
                }
            }
            catch (OperationCanceledException)
            {
                // the test ended before a request arrived
            }
        }, ct);

        return new Responder(sub, reader, pump);
    }

    private sealed class Responder(INatsSub<byte[]> sub, IAsyncEnumerator<NatsMsg<byte[]>> reader, Task pump) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await sub.DisposeAsync();
            await reader.DisposeAsync();
            try
            {
                await pump.WaitAsync(WaitLimit);
            }
            catch (OperationCanceledException)
            {
                // cancelled with the test limit
            }
        }
    }

    private sealed record Payload(string Value);

    private sealed record Reply(string Answer);
}
