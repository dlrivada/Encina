using Encina.OpenTelemetry.ReferenceTable;
using Shouldly;
using Xunit;

namespace Encina.UnitTests.OpenTelemetry.Callbacks;

/// <summary>
/// Unit tests for <see cref="ReferenceTableMetricsCallbacks"/>.
/// </summary>
public sealed class ReferenceTableMetricsCallbacksTests
{
    [Fact]
    public void Constructor_ValidCallbacks_DoesNotThrow()
    {
        var ex = Record.Exception(() =>
            new ReferenceTableMetricsCallbacks(
                () => 5,
                () => [("Country", 120.0)]));
        ex.ShouldBeNull();
    }
}
