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
        var result = await sut.RunAsync(CreateDefinition(stepThrows: false), new Data());

        // Assert
        result.LeftAsEnumerable().First().GetCode().IfNone(string.Empty)
            .ShouldBe(RoutingSlipErrorCodes.CompensationFailed);
    }

    [Fact]
    public async Task RunAsync_StepAndCompensationThrow_AttachesTheStepException()
    {
        // Arrange
        var sut = CreateSut(new RoutingSlipOptions());

        // Act
        var result = await sut.RunAsync(CreateDefinition(stepThrows: true), new Data());

        // Assert
        result.LeftAsEnumerable().First().GetCause().IsSome.ShouldBeTrue();
    }

    private static RoutingSlipRunner CreateSut(RoutingSlipOptions options) =>
        new(Substitute.For<IRequestContextAccessor>(), options, NullLogger<RoutingSlipRunner>.Instance);

    private static BuiltRoutingSlipDefinition<Data> CreateDefinition(bool stepThrows) =>
        RoutingSlipBuilder.Create<Data>("FailingCompensation")
            .Step("Step1")
                .Execute((data, _, _) => ValueTask.FromResult(Right<EncinaError, Data>(data)))
                .Compensate((_, _, _) => Task.CompletedTask)
            .Step("Step2")
                .Execute((data, _, _) => ValueTask.FromResult(Right<EncinaError, Data>(data)))
                .Compensate((_, _, _) => throw new InvalidOperationException("undo failed"))
            .Step("Step3")
                .Execute((_, _, _) => stepThrows
                    ? throw new InvalidOperationException("step failed")
                    : ValueTask.FromResult(Left<EncinaError, Data>(EncinaError.New("step failed"))))
            .Build();

    private sealed class Data;
}
