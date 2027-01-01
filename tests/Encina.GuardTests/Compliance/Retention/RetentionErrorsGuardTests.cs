using Encina.Compliance.Retention;

namespace Encina.GuardTests.Compliance.Retention;

/// <summary>
/// Guard tests for <see cref="RetentionErrors"/>: the explicit null checks of the two cascade factories, and a
/// valid run of each (#4709).
/// </summary>
[Trait("Category", "Guard")]
public sealed class RetentionErrorsGuardTests
{
    [Fact]
    public void HoldReleaseIncomplete_NullFailedRecordIds_ThrowsArgumentNullException()
    {
        var act = () => { _ = RetentionErrors.HoldReleaseIncomplete(Guid.NewGuid(), "e", null!, "r"); };

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("failedRecordIds");
    }

    [Fact]
    public void HoldPlacementIncomplete_NullFailedRecordIds_ThrowsArgumentNullException()
    {
        var act = () => { _ = RetentionErrors.HoldPlacementIncomplete(Guid.NewGuid(), "e", null!, "r"); };

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("failedRecordIds");
    }

    [Fact]
    public void HoldReleaseIncomplete_ValidArguments_ReturnsInternalError()
    {
        var error = RetentionErrors.HoldReleaseIncomplete(Guid.NewGuid(), "e", [Guid.NewGuid()], "r");

        error.GetCode().IfSome(code => code.ShouldBe(RetentionErrors.HoldReleaseIncompleteCode));
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }

    [Fact]
    public void HoldPlacementIncomplete_ValidArguments_ReturnsInternalError()
    {
        var error = RetentionErrors.HoldPlacementIncomplete(Guid.NewGuid(), "e", [Guid.NewGuid()], "r");

        error.GetCode().IfSome(code => code.ShouldBe(RetentionErrors.HoldPlacementIncompleteCode));
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }
}
