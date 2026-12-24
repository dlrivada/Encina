using Encina.Sharding;
using Encina.Sharding.Routing;

using NSubstitute;

using Shouldly;

namespace Encina.GuardTests.Database.Sharding;

/// <summary>
/// Guard clause tests for <see cref="DirectoryShardRouter"/>.
/// </summary>
public sealed class DirectoryShardRouterGuardTests
{
    private static ShardTopology CreateTopology() =>
        new([new ShardInfo("shard-1", "conn-1")]);

    [Fact]
    public void Constructor_NullTopology_ThrowsArgumentNullException()
    {
        var store = Substitute.For<IShardDirectoryStore>();
        var ex = Should.Throw<ArgumentNullException>(() => new DirectoryShardRouter(null!, store));
        ex.ParamName.ShouldBe("topology");
    }

    [Fact]
    public void Constructor_NullStore_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() => new DirectoryShardRouter(CreateTopology(), null!));
        ex.ParamName.ShouldBe("store");
    }

    [Fact]
    public void GetShardId_NullKey_ThrowsArgumentNullException()
    {
        var store = Substitute.For<IShardDirectoryStore>();
        var router = new DirectoryShardRouter(CreateTopology(), store);
        var ex = Should.Throw<ArgumentNullException>(() => router.GetShardId(null!));
        ex.ParamName.ShouldBe("shardKey");
    }

    // Indistinguishable: ShardTopology is sealed and re-checks the same argument, so the next call throws
    // ArgumentNullException("shardId") as well. Kept for the observable contract; not proof of the own check.
    [Fact]
    public void GetShardConnectionString_NullShardId_ThrowsArgumentNullException()
    {
        var router = new DirectoryShardRouter(CreateTopology(), Substitute.For<IShardDirectoryStore>());
        var ex = Should.Throw<ArgumentNullException>(() => router.GetShardConnectionString(null!));
        ex.ParamName.ShouldBe("shardId");
    }

    [Fact]
    public void AddMapping_NullKey_ThrowsArgumentNullException()
    {
        var router = new DirectoryShardRouter(CreateTopology(), Substitute.For<IShardDirectoryStore>());
        var ex = Should.Throw<ArgumentNullException>(() => router.AddMapping(null!, "shard-1"));
        ex.ParamName.ShouldBe("key");
    }

    [Fact]
    public void AddMapping_NullShardId_ThrowsArgumentNullException()
    {
        var router = new DirectoryShardRouter(CreateTopology(), Substitute.For<IShardDirectoryStore>());
        var ex = Should.Throw<ArgumentNullException>(() => router.AddMapping("tenant-1", null!));
        ex.ParamName.ShouldBe("shardId");
    }

    [Fact]
    public void RemoveMapping_NullKey_ThrowsArgumentNullException()
    {
        var router = new DirectoryShardRouter(CreateTopology(), Substitute.For<IShardDirectoryStore>());
        var ex = Should.Throw<ArgumentNullException>(() => router.RemoveMapping(null!));
        ex.ParamName.ShouldBe("key");
    }

    [Fact]
    public void GetMapping_NullKey_ThrowsArgumentNullException()
    {
        var router = new DirectoryShardRouter(CreateTopology(), Substitute.For<IShardDirectoryStore>());
        var ex = Should.Throw<ArgumentNullException>(() => router.GetMapping(null!));
        ex.ParamName.ShouldBe("key");
    }
}
