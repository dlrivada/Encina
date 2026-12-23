using Encina.Messaging.RoutingSlip;

using LanguageExt;

using Shouldly;

using static LanguageExt.Prelude;

namespace Encina.GuardTests.Messaging.RoutingSlip;

/// <summary>
/// The fail-closed guard of the compensation path: a step left undone is never reported as the
/// outcome of a clean rollback, and no compensation exception leaves the runner.
/// </summary>
public class RoutingSlipCompensationGuardTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RunAsync_CompensationThrows_ReturnsCompensationFailed(bool continueOnFailure)
    {
        // Arrange
        var sut = CreateSut(new RoutingSlipOptions { ContinueCompensationOnFailure = continueOnFailure });

        // Act
        var result = await sut.RunAsync(CreateDefinition(), new Data());

        // Assert
        result.LeftAsEnumerable().First().GetCode().IfNone(string.Empty)
            .ShouldBe(RoutingSlipErrorCodes.CompensationFailed);
    }

    [Fact]
    public async Task RunAsync_StepAndCompensationThrow_AttachesTheStepException()
    {
        // Arrange
        var sut = CreateSut(new RoutingSlipOptions());
        var stepException = new InvalidOperationException("step failed");

        // Act
        var result = await sut.RunAsync(CreateDefinition(stepException), new Data());

        // Assert
        result.LeftAsEnumerable().First().GetCause().MatchUnsafe(ex => ex, () => null)
            .ShouldBeSameAs(stepException);
    }

    private static RoutingSlipRunner CreateSut(RoutingSlipOptions options) =>
        new(Substitute.For<IRequestContextAccessor>(), options, NullLogger<RoutingSlipRunner>.Instance);

    /// <summary>The last step throws <paramref name="stepException"/>, or returns a <c>Left</c> without one.</summary>
    private static BuiltRoutingSlipDefinition<Data> CreateDefinition(Exception? stepException = null) =>
        RoutingSlipBuilder.Create<Data>("FailingCompensation")
            .Step("Step1")
                .Execute((data, _, _) => ValueTask.FromResult(Right<EncinaError, Data>(data)))
                .Compensate((_, _, _) => Task.CompletedTask)
            .Step("Step2")
                .Execute((data, _, _) => ValueTask.FromResult(Right<EncinaError, Data>(data)))
                .Compensate((_, _, _) => throw new InvalidOperationException("undo failed"))
            .Step("Step3")
                .Execute((_, _, _) => stepException is not null
                    ? throw stepException
                    : ValueTask.FromResult(Left<EncinaError, Data>(EncinaError.New("step failed"))))
            .Build();

    private sealed class Data;
}
