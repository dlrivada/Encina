using Encina.Sharding;
using Encina.Sharding.Routing;

using Shouldly;

namespace Encina.GuardTests.Database.Sharding;

/// <summary>
/// Guard clause tests for <see cref="HashShardRouter"/>.
/// </summary>
public sealed class HashShardRouterGuardTests
{
    private static ShardTopology CreateTopology() =>
        new([new ShardInfo("shard-1", "conn-1"), new ShardInfo("shard-2", "conn-2")]);

    [Fact]
    public void Constructor_NullTopology_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() => new HashShardRouter(null!));
        ex.ParamName.ShouldBe("topology");
    }

    [Fact]
    public void GetShardId_NullKey_ThrowsArgumentNullException()
    {
        var router = new HashShardRouter(CreateTopology());
        var ex = Should.Throw<ArgumentNullException>(() => router.GetShardId(null!));
        ex.ParamName.ShouldBe("shardKey");
    }

    // Indistinguishable: ShardTopology is sealed and re-checks the same argument, so the next call throws
    // ArgumentNullException("shardId") as well. Kept for the observable contract; not proof of the own check.
    [Fact]
    public void GetShardConnectionString_NullShardId_ThrowsArgumentNullException()
    {
        var router = new HashShardRouter(CreateTopology());
        var ex = Should.Throw<ArgumentNullException>(() => router.GetShardConnectionString(null!));
        ex.ParamName.ShouldBe("shardId");
    }

    [Fact]
    public void CalculateAffectedKeyRanges_NullOldTopology_ThrowsArgumentNullException()
    {
        var router = new HashShardRouter(CreateTopology());
        var ex = Should.Throw<ArgumentNullException>(() => router.CalculateAffectedKeyRanges(null!, CreateTopology()));
        ex.ParamName.ShouldBe("oldTopology");
    }

    [Fact]
    public void CalculateAffectedKeyRanges_NullNewTopology_ThrowsArgumentNullException()
    {
        var router = new HashShardRouter(CreateTopology());
        var ex = Should.Throw<ArgumentNullException>(() => router.CalculateAffectedKeyRanges(CreateTopology(), null!));
        ex.ParamName.ShouldBe("newTopology");
    }
}
