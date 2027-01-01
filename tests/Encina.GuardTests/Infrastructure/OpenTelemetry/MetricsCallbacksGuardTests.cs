using Encina.OpenTelemetry.Cdc;
using Encina.OpenTelemetry.ReferenceTable;
using Encina.OpenTelemetry.Sharding;

namespace Encina.GuardTests.Infrastructure.OpenTelemetry;

/// <summary>
/// Guard tests for the constructor null checks of <see cref="ReferenceTableMetricsCallbacks"/>,
/// <see cref="ShardedCdcMetricsCallbacks"/>, <see cref="TimeBasedShardingMetricsCallbacks"/> and
/// <see cref="TimeBasedShardingMetrics"/>.
/// </summary>
public sealed class MetricsCallbacksGuardTests
{
    #region ReferenceTableMetricsCallbacks

    [Fact]
    public void ReferenceTableMetricsCallbacks_NullRegisteredTablesCallback_ThrowsArgumentNullException()
    {
        var act = () => new ReferenceTableMetricsCallbacks(
            registeredTablesCallback: null!,
            stalenessCallback: () => []);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("registeredTablesCallback");
    }

    [Fact]
    public void ReferenceTableMetricsCallbacks_NullStalenessCallback_ThrowsArgumentNullException()
    {
        var act = () => new ReferenceTableMetricsCallbacks(
            registeredTablesCallback: () => 3,
            stalenessCallback: null!);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("stalenessCallback");
    }

    #endregion

    #region ShardedCdcMetricsCallbacks

    [Fact]
    public void ShardedCdcMetricsCallbacks_NullActiveConnectorsCallback_ThrowsArgumentNullException()
    {
        var act = () => new ShardedCdcMetricsCallbacks(
            activeConnectorsCallback: null!,
            lagCallback: () => []);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("activeConnectorsCallback");
    }

    [Fact]
    public void ShardedCdcMetricsCallbacks_NullLagCallback_ThrowsArgumentNullException()
    {
        var act = () => new ShardedCdcMetricsCallbacks(
            activeConnectorsCallback: () => 0,
            lagCallback: null!);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("lagCallback");
    }

    #endregion

    #region TimeBasedShardingMetricsCallbacks

    [Fact]
    public void TimeBasedShardingMetricsCallbacks_NullShardsPerTierCallback_ThrowsArgumentNullException()
    {
        var act = () => new TimeBasedShardingMetricsCallbacks(
            shardsPerTierCallback: null!,
            oldestHotShardAgeDaysCallback: () => 10.0);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("shardsPerTierCallback");
    }

    [Fact]
    public void TimeBasedShardingMetricsCallbacks_NullOldestHotShardAgeDaysCallback_ThrowsArgumentNullException()
    {
        var act = () => new TimeBasedShardingMetricsCallbacks(
            shardsPerTierCallback: () => [],
            oldestHotShardAgeDaysCallback: null!);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("oldestHotShardAgeDaysCallback");
    }

    #endregion

    #region TimeBasedShardingMetrics

    [Fact]
    public void TimeBasedShardingMetrics_NullCallbacks_ThrowsArgumentNullException()
    {
        var act = () => new TimeBasedShardingMetrics(null!);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("callbacks");
    }

    #endregion

    #region ColocationMetrics

    [Fact]
    public void ColocationMetrics_NullRegistry_ThrowsArgumentNullException()
    {
        var act = () => new ColocationMetrics(null!);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("registry");
    }

    #endregion
}
