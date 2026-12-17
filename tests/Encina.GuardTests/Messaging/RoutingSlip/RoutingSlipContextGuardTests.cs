using Encina.Messaging.RoutingSlip;
using LanguageExt;
using Shouldly;

namespace Encina.GuardTests.Messaging.RoutingSlip;

/// <summary>
/// Guard clause tests for <see cref="RoutingSlipContext{TData}"/> itinerary methods.
/// </summary>
public class RoutingSlipContextGuardTests
{
    [Fact]
    public void AddStep_NullStep_ThrowsArgumentNullException()
    {
        var context = CreateContext();
        var act = () => context.AddStep(null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("step");
    }

    [Fact]
    public void AddStepNext_NullStep_ThrowsArgumentNullException()
    {
        var context = CreateContext();
        var act = () => context.AddStepNext(null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("step");
    }

    [Fact]
    public void InsertStep_NullStep_ThrowsArgumentNullException()
    {
        var context = CreateContext();
        var act = () => context.InsertStep(0, null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("step");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void InsertStep_IndexOutOfRange_ThrowsArgumentOutOfRangeException(int index)
    {
        var context = CreateContext();
        var step = CreateStep();
        var act = () => context.InsertStep(index, step);
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("index");
    }

    private static RoutingSlipContext<TestSlipData> CreateContext()
        => new(Guid.NewGuid(), "TestSlip", Substitute.For<IRequestContext>(), [], []);

    private static RoutingSlipStepDefinition<TestSlipData> CreateStep()
        => new(
            "Step",
            (data, _, _) => ValueTask.FromResult(LanguageExt.Prelude.Right<EncinaError, TestSlipData>(data)));

    private sealed class TestSlipData;
}
