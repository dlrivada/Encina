using Encina.Hangfire;

namespace Encina.GuardTests.Hangfire;

/// <summary>
/// Guard clause tests for the <see cref="EncinaError"/> constructors of the Hangfire job exceptions.
/// </summary>
[Trait("Category", "Guard")]
[Trait("Provider", "Hangfire")]
public sealed class HangfireJobExceptionGuardTests
{
    [Fact]
    public void EncinaJobFailedException_NullError_ThrowsArgumentNullException()
        => Should.Throw<ArgumentNullException>(() => new EncinaJobFailedException((EncinaError)null!))
            .ParamName.ShouldBe("error");

    [Fact]
    public void EncinaJobFailedException_ValidError_StoresErrorCode()
    {
        var exception = new EncinaJobFailedException(EncinaErrors.Create("CODE", "message"));

        exception.ErrorCode.ShouldBe("CODE");
    }

    [Fact]
    public void EncinaJobPermanentFailureException_NullError_ThrowsArgumentNullException()
        => Should.Throw<ArgumentNullException>(() => new EncinaJobPermanentFailureException((EncinaError)null!))
            .ParamName.ShouldBe("error");

    [Fact]
    public void EncinaJobPermanentFailureException_ValidError_StoresErrorCode()
    {
        var exception = new EncinaJobPermanentFailureException(EncinaErrors.Create("CODE", "message"));

        exception.ErrorCode.ShouldBe("CODE");
    }
}
