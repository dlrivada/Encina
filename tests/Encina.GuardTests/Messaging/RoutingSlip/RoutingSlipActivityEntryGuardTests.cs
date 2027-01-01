using Encina.Messaging.RoutingSlip;
using Shouldly;

namespace Encina.GuardTests.Messaging.RoutingSlip;

/// <summary>
/// Guard clause tests for the <see cref="RoutingSlipActivityEntry{TData}"/> constructor.
/// </summary>
public class RoutingSlipActivityEntryGuardTests
{
    private static readonly DateTime ExecutedAtUtc = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Constructor_NullStepName_ThrowsArgumentNullException()
    {
        var act = () => new RoutingSlipActivityEntry<TestSlipData>(null!, new TestSlipData(), null, ExecutedAtUtc);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("stepName");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_BlankStepName_ThrowsArgumentException(string stepName)
    {
        var act = () => new RoutingSlipActivityEntry<TestSlipData>(stepName, new TestSlipData(), null, ExecutedAtUtc);
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("stepName");
    }

    [Fact]
    public void Constructor_NullDataAfterExecution_ThrowsArgumentNullException()
    {
        var act = () => new RoutingSlipActivityEntry<TestSlipData>("Step", null!, null, ExecutedAtUtc);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("dataAfterExecution");
    }

    private sealed class TestSlipData;
}
