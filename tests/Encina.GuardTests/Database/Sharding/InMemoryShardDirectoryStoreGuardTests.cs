using Encina.Sharding.Routing;

using Shouldly;

namespace Encina.GuardTests.Database.Sharding;

/// <summary>
/// Guard clause tests for <see cref="InMemoryShardDirectoryStore"/>.
/// </summary>
public sealed class InMemoryShardDirectoryStoreGuardTests
{
    [Fact]
    public void Constructor_NullInitialMappings_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() => new InMemoryShardDirectoryStore(null!));
        ex.ParamName.ShouldBe("initialMappings");
    }

    // Indistinguishable: the next call (ConcurrentDictionary.TryGetValue) throws ArgumentNullException("key") as well.
    // Kept for the observable contract; not proof of the own check.
    [Fact]
    public void GetMapping_NullKey_ThrowsArgumentNullException()
    {
        var store = new InMemoryShardDirectoryStore();
        var ex = Should.Throw<ArgumentNullException>(() => store.GetMapping(null!));
        ex.ParamName.ShouldBe("key");
    }

    // The shard id is null as well: ConcurrentDictionary would reject a null key with the same
    // ArgumentNullException("key"), so only the member's own key check (which runs before the shard id check)
    // can make this throw "key"; without it the shard id check would throw "shardId".
    [Fact]
    public void AddMapping_NullKey_ThrowsArgumentNullException()
    {
        var store = new InMemoryShardDirectoryStore();
        var ex = Should.Throw<ArgumentNullException>(() => store.AddMapping(null!, null!));
        ex.ParamName.ShouldBe("key");
    }

    [Fact]
    public void AddMapping_NullShardId_ThrowsArgumentNullException()
    {
        var store = new InMemoryShardDirectoryStore();
        var ex = Should.Throw<ArgumentNullException>(() => store.AddMapping("tenant-1", null!));
        ex.ParamName.ShouldBe("shardId");
    }

    // Indistinguishable: the next call (ConcurrentDictionary.TryRemove) throws ArgumentNullException("key") as well.
    // Kept for the observable contract; not proof of the own check.
    [Fact]
    public void RemoveMapping_NullKey_ThrowsArgumentNullException()
    {
        var store = new InMemoryShardDirectoryStore();
        var ex = Should.Throw<ArgumentNullException>(() => store.RemoveMapping(null!));
        ex.ParamName.ShouldBe("key");
    }
}
