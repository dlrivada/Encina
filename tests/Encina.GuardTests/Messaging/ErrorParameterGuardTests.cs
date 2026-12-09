using Encina.Messaging.DeadLetter;
using Encina.Messaging.Recoverability;
using Encina.Messaging.ScatterGather;
using Encina.Messaging.Serialization;
using Encina.Recoverability;
using Shouldly;

namespace Encina.GuardTests.Messaging;

/// <summary>
/// Guard tests for the public non-nullable <see cref="EncinaError"/> parameters of Encina.Messaging (#4561).
/// <see cref="EncinaError"/> is a reference type, so a null error is rejected with an
/// <see cref="ArgumentNullException"/> naming the parameter.
/// </summary>
public class ErrorParameterGuardTests
{
    private static EncinaError AbsentError => null!;

    private static void AssertRejectsAbsentError(Action act, string paramName)
        => Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe(paramName);

    [Fact]
    public void RecordFailedAttempt_AbsentError_Rejects()
    {
        var context = new RecoverabilityContext();

        AssertRejectsAbsentError(
            () => context.RecordFailedAttempt(AbsentError, null, ErrorClassification.Transient),
            "error");
    }

    [Fact]
    public void RecordFailedAttempt_ValidError_RecordsLastError()
    {
        var context = new RecoverabilityContext();
        var error = EncinaErrors.Create("test.code", ErrorCategory.Internal, "boom");

        context.RecordFailedAttempt(error, null, ErrorClassification.Transient);

        ((EncinaError)context.LastError!).GetCode().IfNone(string.Empty).ShouldBe("test.code");
        context.RetryHistory.Count.ShouldBe(1);
    }

    [Fact]
    public void ScatterExecutionResultFailure_AbsentError_Rejects()
    {
        var now = DateTime.UtcNow;

        AssertRejectsAbsentError(
            () => ScatterExecutionResult.Failure<string>("handler", AbsentError, TimeSpan.Zero, now, now),
            "error");
    }

    [Fact]
    public void ScatterExecutionResultFailure_ValidError_ReturnsFailure()
    {
        var now = DateTime.UtcNow;
        var error = EncinaErrors.Create("test.code", ErrorCategory.Internal, "boom");

        var result = ScatterExecutionResult.Failure<string>("handler", error, TimeSpan.Zero, now, now);

        result.IsFailure.ShouldBeTrue();
    }

    private static DeadLetterOrchestrator CreateOrchestrator() => new(
        Substitute.For<IDeadLetterStore>(),
        Substitute.For<IDeadLetterMessageFactory>(),
        new DeadLetterOptions(),
        NullLogger<DeadLetterOrchestrator>.Instance,
        new JsonMessageSerializer(),
        Substitute.For<IRequestContextAccessor>());

    private static DeadLetterContext ContextWith(EncinaError error)
        => new(error, null, DeadLetterSourcePatterns.Outbox, 1, DateTime.UtcNow);

    [Fact]
    public async Task AddAsync_AbsentContextError_Rejects()
    {
        var sut = CreateOrchestrator();

        var ex = await Should.ThrowAsync<ArgumentNullException>(
            () => sut.AddAsync(new object(), ContextWith(AbsentError)));
        ex.ParamName.ShouldBe("context.Error");
    }

    [Fact]
    public async Task AddSerializedAsync_AbsentContextError_Rejects()
    {
        var sut = CreateOrchestrator();

        var ex = await Should.ThrowAsync<ArgumentNullException>(
            () => sut.AddSerializedAsync("T", "{}", ContextWith(AbsentError)));
        ex.ParamName.ShouldBe("context.Error");
    }

    [Fact]
    public void IsRetryable_AbsentError_Rejects()
    {
        AssertRejectsAbsentError(() => DeadLetterSourceCapture.IsRetryable(AbsentError), "error");
    }

    [Fact]
    public void IsRetryable_OrdinaryError_IsRetryable()
    {
        var error = EncinaErrors.Create("test.code", ErrorCategory.Internal, "boom");

        DeadLetterSourceCapture.IsRetryable(error).ShouldBeTrue();
    }
}
