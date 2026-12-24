using Encina.Sharding;
using Encina.Sharding.Routing;

using Shouldly;

namespace Encina.GuardTests.Database.Sharding;

/// <summary>
/// Guard clause tests for <see cref="GeoShardRouter"/>.
/// </summary>
public sealed class GeoShardRouterGuardTests
{
    private static ShardTopology CreateTopology() =>
        new([new ShardInfo("shard-1", "conn-1")]);

    [Fact]
    public void Constructor_NullTopology_ThrowsArgumentNullException()
    {
        var regions = new[] { new GeoRegion("US", "shard-1") };
        Func<string, string> resolver = key => "US";
        var ex = Should.Throw<ArgumentNullException>(() => new GeoShardRouter(null!, regions, resolver));
        ex.ParamName.ShouldBe("topology");
    }

    [Fact]
    public void Constructor_NullRegions_ThrowsArgumentNullException()
    {
        Func<string, string> resolver = key => "US";
        var ex = Should.Throw<ArgumentNullException>(() => new GeoShardRouter(CreateTopology(), null!, resolver));
        ex.ParamName.ShouldBe("regions");
    }

    [Fact]
    public void Constructor_NullResolver_ThrowsArgumentNullException()
    {
        var regions = new[] { new GeoRegion("US", "shard-1") };
        var ex = Should.Throw<ArgumentNullException>(() => new GeoShardRouter(CreateTopology(), regions, null!));
        ex.ParamName.ShouldBe("regionResolver");
    }

    [Fact]
    public void GetShardId_NullKey_ThrowsArgumentNullException()
    {
        var regions = new[] { new GeoRegion("US", "shard-1") };
        var router = new GeoShardRouter(CreateTopology(), regions, key => "US");
        var ex = Should.Throw<ArgumentNullException>(() => router.GetShardId(null!));
        ex.ParamName.ShouldBe("shardKey");
    }

    // Indistinguishable: ShardTopology is sealed and re-checks the same argument, so the next call throws
    // ArgumentNullException("shardId") as well. Kept for the observable contract; not proof of the own check.
    [Fact]
    public void GetShardConnectionString_NullShardId_ThrowsArgumentNullException()
    {
        var regions = new[] { new GeoRegion("US", "shard-1") };
        var router = new GeoShardRouter(CreateTopology(), regions, key => "US");
        var ex = Should.Throw<ArgumentNullException>(() => router.GetShardConnectionString(null!));
        ex.ParamName.ShouldBe("shardId");
    }

    [Fact]
    public void GeoRegion_NullRegionCode_ThrowsArgumentException()
    {
        var ex = Should.Throw<ArgumentException>(() => new GeoRegion(null!, "shard-1"));
        ex.ParamName.ShouldBe("RegionCode");
    }

    [Fact]
    public void GeoRegion_WhitespaceRegionCode_ThrowsArgumentException()
    {
        var ex = Should.Throw<ArgumentException>(() => new GeoRegion("   ", "shard-1"));
        ex.ParamName.ShouldBe("RegionCode");
    }

    [Fact]
    public void GeoRegion_NullShardId_ThrowsArgumentException()
    {
        var ex = Should.Throw<ArgumentException>(() => new GeoRegion("US", null!));
        ex.ParamName.ShouldBe("ShardId");
    }

    [Fact]
    public void GeoRegion_WhitespaceShardId_ThrowsArgumentException()
    {
        var ex = Should.Throw<ArgumentException>(() => new GeoRegion("US", "   "));
        ex.ParamName.ShouldBe("ShardId");
    }
}
