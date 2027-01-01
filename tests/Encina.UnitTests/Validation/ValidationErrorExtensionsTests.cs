using System.Collections.Immutable;
using Encina.Validation;
using Shouldly;

namespace Encina.UnitTests.Validation;

public sealed class ValidationErrorExtensionsTests
{
    [Fact]
    public void GetValidationErrors_DetailsHoldAnImmutableList_ReturnsItInOrder()
    {
        var expected = ImmutableArray.Create(
            new ValidationError("Name", "Name is required"),
            new ValidationError(null, "The order is empty"));
        var error = ErrorWith(EncinaErrorMetadataKeys.ValidationErrors, expected);

        var errors = error.GetValidationErrors();

        errors.ShouldBe(expected);
    }

    [Fact]
    public void GetValidationErrors_DetailsHoldAList_ReturnsIt()
    {
        var expected = new List<ValidationError> { new("Name", "Name is required") };
        var error = ErrorWith(EncinaErrorMetadataKeys.ValidationErrors, expected);

        error.GetValidationErrors().ShouldBe(expected);
    }

    [Fact]
    public void GetValidationErrors_KeyIsAbsent_ReturnsEmpty()
    {
        var error = ErrorWith("other.key", "value");

        error.GetValidationErrors().ShouldBeEmpty();
    }

    [Fact]
    public void GetValidationErrors_ErrorWithoutDetails_ReturnsEmpty()
    {
        EncinaError.New("Something failed").GetValidationErrors().ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Name is required")]
    [InlineData(42)]
    [InlineData(null)]
    public void GetValidationErrors_ValueHasTheWrongType_ReturnsEmpty(object? value)
    {
        var error = ErrorWith(EncinaErrorMetadataKeys.ValidationErrors, value);

        error.GetValidationErrors().ShouldBeEmpty();
    }

    [Fact]
    public void GetValidationErrors_ValueIsAnUninitializedImmutableArray_ReturnsEmpty()
    {
        var error = ErrorWith(EncinaErrorMetadataKeys.ValidationErrors, default(ImmutableArray<ValidationError>));

        error.GetValidationErrors().ShouldBeEmpty();
    }

    private static EncinaError ErrorWith(string key, object? value)
        => EncinaErrors.Validation(
            "Validation failed",
            new Dictionary<string, object?> { [key] = value });
}
