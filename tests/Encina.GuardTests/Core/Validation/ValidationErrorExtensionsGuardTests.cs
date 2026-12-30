using Encina.Validation;
using Shouldly;

namespace Encina.GuardTests.Core.Validation;

public sealed class ValidationErrorExtensionsGuardTests
{
    [Fact]
    public void GetValidationErrors_NullError_ThrowsArgumentNullException()
    {
        var act = () => ValidationErrorExtensions.GetValidationErrors(null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("error");
    }

    [Fact]
    public void GetValidationErrors_ErrorWithoutDetails_ReturnsEmpty()
    {
        var error = EncinaErrors.Validation("Validation failed");

        error.GetValidationErrors().ShouldBeEmpty();
    }
}
