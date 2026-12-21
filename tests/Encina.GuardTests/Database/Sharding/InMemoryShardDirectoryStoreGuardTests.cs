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

    [Fact]
    public void GetMapping_NullKey_ThrowsArgumentNullException()
    {
        var store = new InMemoryShardDirectoryStore();
        var ex = Should.Throw<ArgumentNullException>(() => store.GetMapping(null!));
        ex.ParamName.ShouldBe("key");
    }

    [Fact]
    public void AddMapping_NullKey_ThrowsArgumentNullException()
    {
        var store = new InMemoryShardDirectoryStore();
        var ex = Should.Throw<ArgumentNullException>(() => store.AddMapping(null!, "shard-a"));
        ex.ParamName.ShouldBe("key");
    }

    [Fact]
    public void AddMapping_NullShardId_ThrowsArgumentNullException()
    {
        var store = new InMemoryShardDirectoryStore();
        var ex = Should.Throw<ArgumentNullException>(() => store.AddMapping("tenant-1", null!));
        ex.ParamName.ShouldBe("shardId");
    }

    [Fact]
    public void RemoveMapping_NullKey_ThrowsArgumentNullException()
    {
        var store = new InMemoryShardDirectoryStore();
        var ex = Should.Throw<ArgumentNullException>(() => store.RemoveMapping(null!));
        ex.ParamName.ShouldBe("key");
    }
}
