using Encina.Redis.PubSub;
using Microsoft.Extensions.Logging.Abstractions;
using StackExchange.Redis;

namespace Encina.UnitTests.Transports;

/// <summary>
/// Runs the <c>EncinaErrors</c> producer of <c>Encina.Redis.PubSub</c> and reads the declared category back
/// (#3731, ADR-062 R4: a wrapped connection exception is <c>Internal</c>).
/// </summary>
[Trait("Category", "Unit")]
public sealed class RedisPubSubErrorCategoryTests
{
    private sealed record Message(string Content);

    [Fact]
    public async Task PublishAsync_ConnectionFails_DeclaresInternal()
    {
        var subscriber = Substitute.For<ISubscriber>();
        subscriber.PublishAsync(Arg.Any<RedisChannel>(), Arg.Any<RedisValue>(), Arg.Any<CommandFlags>())
            .Returns<long>(_ => throw new RedisConnectionException(ConnectionFailureType.UnableToConnect, "refused"));
        var redis = Substitute.For<IConnectionMultiplexer>();
        redis.GetSubscriber(Arg.Any<object?>()).Returns(subscriber);
        var publisher = new RedisPubSubMessagePublisher(
            redis,
            NullLogger<RedisPubSubMessagePublisher>.Instance,
            Options.Create(new EncinaRedisPubSubOptions { ChannelPrefix = "test", EventChannel = "events", CommandChannel = "commands" }));

        var result = await publisher.PublishAsync(new Message("x"));

        TransportErrorAssert.Declares(result, "REDIS_PUBLISH_FAILED", ErrorCategory.Internal);
    }
}
