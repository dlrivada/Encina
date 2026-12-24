using Encina.Messaging.RoutingSlip;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using Shouldly;

using static LanguageExt.Prelude;

namespace Encina.GuardTests.Messaging;

/// <summary>
/// Guard tests for the accepted arguments of the routing slip itinerary methods and for the
/// step builder state that <see cref="RoutingSlipBuilder{TData}.Build"/> rejects.
/// </summary>
public class RoutingSlipItineraryGuardTests
{
    private sealed class TestData;

    [Fact]
    public void Build_StepWithoutExecute_ThrowsInvalidOperationExceptionNamingIt()
    {
        var builder = RoutingSlipBuilder.Create<TestData>("Test");
        builder.Step("forgotten");

        Should.Throw<InvalidOperationException>(() => builder.Build())
            .Message.ShouldContain("'forgotten'");
    }

    [Fact]
    public async Task ItineraryMethods_WithValidArguments_AreCountedInTheResult()
    {
        var definition = RoutingSlipBuilder.Create<TestData>("Test")
            .Step("first")
                .Execute((data, context, _) =>
                {
                    context.AddStep(Step("added"));
                    context.AddStepNext(Step("next"));
                    context.InsertStep(0, Step("inserted"));
                    context.RemoveStepAt(0);
                    context.ClearRemainingSteps();
                    return ValueTask.FromResult(Right<EncinaError, TestData>(data));
                })
            .Build();
        var accessor = Substitute.For<IRequestContextAccessor>();
        accessor.RequestContext.Returns(Substitute.For<IRequestContext>());
        var runner = new RoutingSlipRunner(accessor, new RoutingSlipOptions(), NullLogger<RoutingSlipRunner>.Instance);

        var result = await runner.RunAsync(definition);

        var slip = result.Match(Right: r => r, Left: _ => throw new ShouldAssertException("Run failed"));
        slip.StepsAdded.ShouldBe(3);
        slip.StepsRemoved.ShouldBe(3);
    }

    [Fact]
    public void StepBuilderOnCompletion_NullHandler_ThrowsArgumentNullException()
    {
        var stepBuilder = StepBuilderWithExecute();

        Should.Throw<ArgumentNullException>(() => stepBuilder.OnCompletion(null!))
            .ParamName.ShouldBe("onCompletion");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void StepBuilderWithTimeout_NonPositive_ThrowsArgumentOutOfRangeException(int minutes)
    {
        var stepBuilder = StepBuilderWithExecute();

        Should.Throw<ArgumentOutOfRangeException>(() => stepBuilder.WithTimeout(TimeSpan.FromMinutes(minutes)))
            .ParamName.ShouldBe("timeout");
    }

    [Fact]
    public void Step_NullName_OnBothBuilders_GeneratesDefaultNames()
    {
        var definition = RoutingSlipBuilder.Create<TestData>("Test")
            .Step(null).Execute(data => Right<EncinaError, TestData>(data))
            .Step(null).Execute(data => Right<EncinaError, TestData>(data))
            .Build();

        definition.Steps.Select(s => s.Name).ShouldBe(["Step 1", "Step 2"]);
    }

    private static RoutingSlipStepBuilder<TestData> StepBuilderWithExecute()
        => RoutingSlipBuilder.Create<TestData>("Test")
            .Step("first")
            .Execute(data => Right<EncinaError, TestData>(data));

    private static RoutingSlipStepDefinition<TestData> Step(string name)
        => new(name, (data, _, _) => ValueTask.FromResult(Right<EncinaError, TestData>(data)));
}
