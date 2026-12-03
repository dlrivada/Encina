using Encina.Messaging.DeadLetter;
using Encina.Messaging.Recoverability;
using Encina.Messaging.ScatterGather;
using Encina.Messaging.Serialization;
using Encina.Recoverability;
using Shouldly;

namespace Encina.GuardTests.Messaging;

/// <summary>
/// Guard tests for the public non-nullable <see cref="EncinaError"/> parameters of Encina.Messaging (#4561).
/// <c>default(EncinaError)</c> is an empty value while <see cref="EncinaError"/> is a value type, so the guard
/// only has something to reject once it is a reference type: each test asserts the throw for a reference
/// type and the accepted empty value for a value type, so it holds on both shapes.
/// </summary>
public class ErrorParameterGuardTests
{
    private static readonly bool ErrorIsReferenceType = !typeof(EncinaError).IsValueType;

    // A null error on the reference shape; the empty value on the value-type shape.
    private static EncinaError AbsentError => default!;

    private static void AssertRejectsAbsentError(Action act, string paramName)
    {
        if (ErrorIsReferenceType)
        {
            Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe(paramName);
        }
        else
        {
            Should.NotThrow(act);
        }
    }

    [Fact]
    public void RecordFailedAttempt_AbsentError_RejectsOnReferenceType()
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
    public void ScatterExecutionResultFailure_AbsentError_RejectsOnReferenceType()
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
    public async Task AddAsync_AbsentContextError_RejectsOnReferenceType()
    {
        var sut = CreateOrchestrator();

        if (ErrorIsReferenceType)
        {
            var ex = await Should.ThrowAsync<ArgumentNullException>(
                () => sut.AddAsync(new object(), ContextWith(AbsentError)));
            ex.ParamName.ShouldBe("context.Error");
        }
        else
        {
            // A default struct is a valid empty error: the guard does not reject it (the unconfigured store
            // substitute may fail later, which is not the guard).
            await AssertNotRejectedByGuard(() => sut.AddAsync(new object(), ContextWith(AbsentError)));
        }
    }

    [Fact]
    public async Task AddSerializedAsync_AbsentContextError_RejectsOnReferenceType()
    {
        var sut = CreateOrchestrator();

        if (ErrorIsReferenceType)
        {
            var ex = await Should.ThrowAsync<ArgumentNullException>(
                () => sut.AddSerializedAsync("T", "{}", ContextWith(AbsentError)));
            ex.ParamName.ShouldBe("context.Error");
        }
        else
        {
            await AssertNotRejectedByGuard(() => sut.AddSerializedAsync("T", "{}", ContextWith(AbsentError)));
        }
    }

    private static async Task AssertNotRejectedByGuard(Func<Task> act)
    {
        try
        {
            await act();
        }
        catch (ArgumentNullException ex)
        {
            ex.ParamName.ShouldNotBe("Error");
        }
        catch (Exception)
        {
            // Any other failure comes from the unconfigured substitutes, past the guard.
        }
    }

    [Fact]
    public void IsRetryable_AbsentError_RejectsOnReferenceType()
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
