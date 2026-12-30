using Encina.OpenTelemetry.Resharding;
using Shouldly;
using Xunit;

namespace Encina.UnitTests.OpenTelemetry.Callbacks;

/// <summary>
/// Unit tests for <see cref="ReshardingMetricsCallbacks"/>.
/// </summary>
public sealed class ReshardingMetricsCallbacksTests
{
    [Fact]
    public void Constructor_ValidCallbacks_DoesNotThrow()
    {
        var ex = Record.Exception(() =>
            new ReshardingMetricsCallbacks(() => 100.0, () => 50.0, () => 2));
        ex.ShouldBeNull();
    }
}
