using Encina.Messaging.RoutingSlip;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using Shouldly;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.Messaging.RoutingSlip;

/// <summary>
/// Tests that <see cref="RoutingSlipResult{TData}.StepsAdded"/> and
/// <see cref="RoutingSlipResult{TData}.StepsRemoved"/> are exact on results produced by a real run (#3309).
/// </summary>
public sealed class RoutingSlipResultBookkeepingTests
{
    private sealed class TestData;

    [Fact]
    public async Task RunAsync_StepAddsOneAndRemovesOne_ReportsBoth()
    {
        var result = await RunThreeStepsAsync(context =>
        {
            context.RemoveStepAt(0);
            context.AddStep(Step("extra"));
        });

        result.StepsExecuted.ShouldBe(3);
        result.StepsAdded.ShouldBe(1);
        result.StepsRemoved.ShouldBe(1);
    }

    [Fact]
    public async Task RunAsync_StepAddsOneAndRemovesTwo_ReportsExactFigures()
    {
        var result = await RunThreeStepsAsync(context =>
        {
            context.AddStep(Step("extra"));
            context.RemoveStepAt(0);
            context.RemoveStepAt(0);
        });

        result.StepsExecuted.ShouldBe(2);
        result.StepsAdded.ShouldBe(1);
        result.StepsRemoved.ShouldBe(2);
    }

    [Fact]
    public async Task RunAsync_StepInsertsAndClears_ReportsEveryAdditionAndRemoval()
    {
        var result = await RunThreeStepsAsync(context =>
        {
            context.InsertStep(1, Step("inserted"));
            context.AddStepNext(Step("next"));
            context.ClearRemainingSteps();
        });

        result.StepsExecuted.ShouldBe(1);
        result.StepsAdded.ShouldBe(2);
        result.StepsRemoved.ShouldBe(4);
    }

    [Fact]
    public async Task RunAsync_RemoveStepAtOutOfRange_IsNotCounted()
    {
        var result = await RunThreeStepsAsync(context =>
        {
            context.RemoveStepAt(-1).ShouldBeFalse();
            context.RemoveStepAt(99).ShouldBeFalse();
        });

        result.StepsAdded.ShouldBe(0);
        result.StepsRemoved.ShouldBe(0);
    }

    [Fact]
    public async Task RunAsync_CompletionHandlerChangesTheItinerary_IsNotCounted()
    {
        var result = await RunThreeStepsAsync(
            _ => { },
            context => context.AddStep(Step("never runs")));

        result.StepsExecuted.ShouldBe(3);
        result.StepsAdded.ShouldBe(0);
        result.StepsRemoved.ShouldBe(0);
    }

    private static async Task<RoutingSlipResult<TestData>> RunThreeStepsAsync(
        Action<RoutingSlipContext<TestData>> onFirstStep,
        Action<RoutingSlipContext<TestData>>? onCompletion = null)
    {
        var definition = RoutingSlipBuilder.Create<TestData>("Bookkeeping")
            .Step("one")
                .Execute((data, context, _) =>
                {
                    onFirstStep(context);
                    return ValueTask.FromResult(Right<EncinaError, TestData>(data));
                })
            .Step("two").Execute(data => Right<EncinaError, TestData>(data))
            .Step("three").Execute(data => Right<EncinaError, TestData>(data))
            .OnCompletion((_, context, _) =>
            {
                onCompletion?.Invoke(context);
                return Task.CompletedTask;
            })
            .Build();
        var accessor = Substitute.For<IRequestContextAccessor>();
        accessor.RequestContext.Returns(Substitute.For<IRequestContext>());
        var runner = new RoutingSlipRunner(accessor, new RoutingSlipOptions(), NullLogger<RoutingSlipRunner>.Instance);

        var result = await runner.RunAsync(definition);

        return result.Match(
            Right: r => r,
            Left: e => throw new ShouldAssertException($"Run failed: {e.GetCode()}"));
    }

    private static RoutingSlipStepDefinition<TestData> Step(string name)
        => new(name, (data, _, _) => ValueTask.FromResult(Right<EncinaError, TestData>(data)));
}
