using Encina.Caching;
using Encina.Caching.Sharding;
using Encina.Caching.Sharding.Configuration;
using Encina.Sharding.Routing;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Encina.UnitTests.Caching.Sharding;

/// <summary>
/// Unit tests for the distributed invalidation subscription of <see cref="CachedShardDirectoryStore"/>.
/// </summary>
public sealed class CachedShardDirectoryStoreSubscriptionTests
{
    private const string Channel = "shard:directory:invalidate";

    private readonly IShardDirectoryStore _inner = Substitute.For<IShardDirectoryStore>();
    private readonly ICacheProvider _cache = Substitute.For<ICacheProvider>();
    private readonly IPubSubProvider _pubSub = Substitute.For<IPubSubProvider>();
    private readonly IAsyncDisposable _subscription = Substitute.For<IAsyncDisposable>();
    private Func<DirectoryCacheInvalidationMessage, Task>? _handler;

    public CachedShardDirectoryStoreSubscriptionTests()
    {
        _inner.GetMapping("key-1").Returns("shard-1");
        _pubSub.SubscribeAsync(
                Arg.Any<string>(),
                Arg.Any<Func<DirectoryCacheInvalidationMessage, Task>>(),
                Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                _handler = call.Arg<Func<DirectoryCacheInvalidationMessage, Task>>();
                return Task.FromResult(_subscription);
            });
    }

    [Fact]
    public async Task RemovalMessage_EvictsTheCachedMapping()
    {
        var store = await SubscribedStoreAsync();
        store.GetMapping("key-1");

        await _handler!(new DirectoryCacheInvalidationMessage("key-1", null, true));
        store.GetMapping("key-1");

        _inner.Received(2).GetMapping("key-1");
    }

    [Fact]
    public async Task UpdateMessage_ReplacesTheCachedMapping()
    {
        var store = await SubscribedStoreAsync();
        store.GetMapping("key-1");

        await _handler!(new DirectoryCacheInvalidationMessage("key-1", "shard-2", false));

        store.GetMapping("key-1").ShouldBe("shard-2");
        _inner.Received(1).GetMapping("key-1");
    }

    [Fact]
    public async Task UpdateMessageWithoutShardId_LeavesTheCachedMapping()
    {
        var store = await SubscribedStoreAsync();
        store.GetMapping("key-1");

        await _handler!(new DirectoryCacheInvalidationMessage("key-1", null, false));

        store.GetMapping("key-1").ShouldBe("shard-1");
        _inner.Received(1).GetMapping("key-1");
    }

    [Fact]
    public async Task Unsubscribe_DisposesTheSubscriptionOnce()
    {
        var store = await SubscribedStoreAsync();

        await store.UnsubscribeFromInvalidationsAsync();
        await store.UnsubscribeFromInvalidationsAsync();

        await _subscription.Received(1).DisposeAsync();
    }

    [Fact]
    public async Task Subscribe_WithDistributedInvalidationDisabled_DoesNotSubscribe()
    {
        var store = CreateStore(_pubSub, enableDistributedInvalidation: false);

        await store.SubscribeToInvalidationsAsync(CancellationToken.None);

        _handler.ShouldBeNull();
        _pubSub.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Subscribe_WithoutPubSub_DoesNothing()
    {
        var store = CreateStore(pubSub: null, enableDistributedInvalidation: true);

        await Should.NotThrowAsync(() => store.SubscribeToInvalidationsAsync(CancellationToken.None));
        await Should.NotThrowAsync(store.UnsubscribeFromInvalidationsAsync);
    }

    private async Task<CachedShardDirectoryStore> SubscribedStoreAsync()
    {
        var store = CreateStore(_pubSub, enableDistributedInvalidation: true);
        await store.SubscribeToInvalidationsAsync(CancellationToken.None);
        await _pubSub.Received(1).SubscribeAsync(
            Channel, Arg.Any<Func<DirectoryCacheInvalidationMessage, Task>>(), Arg.Any<CancellationToken>());
        _handler.ShouldNotBeNull();
        return store;
    }

    private CachedShardDirectoryStore CreateStore(IPubSubProvider? pubSub, bool enableDistributedInvalidation)
    {
        var options = new DirectoryCacheOptions
        {
            EnableDistributedInvalidation = enableDistributedInvalidation,
            InvalidationChannel = Channel
        };

        return new CachedShardDirectoryStore(
            _inner, _cache, Options.Create(options), NullLogger<CachedShardDirectoryStore>.Instance, pubSub);
    }
}
