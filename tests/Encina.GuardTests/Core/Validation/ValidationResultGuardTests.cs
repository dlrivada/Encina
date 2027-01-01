using Encina.Validation;
using ValidationResult = Encina.Validation.ValidationResult;

namespace Encina.GuardTests.Core.Validation;

/// <summary>
/// Guard tests for <see cref="ValidationResult"/>.
/// </summary>
[Trait("Category", "Guard")]
public sealed class ValidationResultGuardTests
{
    [Fact]
    public void Failure_NullErrors_ThrowsArgumentNullException()
    {
        var act = () => ValidationResult.Failure(null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("errors");
    }

    [Fact]
    public void Failure_SingleError_ReturnsInvalidResult()
    {
        var result = ValidationResult.Failure("Name", "Name is required");

        result.IsInvalid.ShouldBeTrue();
    }

    [Fact]
    public void ToErrorMessage_ValidResult_ReturnsEmptyString()
    {
        ValidationResult.Success.ToErrorMessage("TestRequest").ShouldBeEmpty();
    }
}
