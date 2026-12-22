using System.Collections;
using System.ComponentModel.DataAnnotations;
using Encina.DataAnnotations;
using Encina.TestInfrastructure.PropertyTests;
using Shouldly;
using ValidationResult = Encina.Validation.ValidationResult;

namespace Encina.UnitTests.DataAnnotations;

/// <summary>
/// Tests of request shapes that carry rules or values inside a base type or a wrapper type, and
/// of the limit on the number of errors.
/// </summary>
public sealed class DataAnnotationsValidationShapeTests
{
    private sealed record Line
    {
        [Range(1, 100, ErrorMessage = "Quantity must be between 1 and 100.")]
        public int Quantity { get; init; }
    }

    private sealed record Request<T>(T? Value) : ICommand<string>;

    private abstract record Person([Required, EmailAddress] string? Email);

    private sealed record CreateUser(string? Email, int Age) : Person(Email);

    private abstract class Coded
    {
        protected Coded([Required(ErrorMessage = "Code is required.")] string? code) => Code = code;

        public string? Code { get; }
    }

    private sealed class Item(string? code) : Coded(code);

    private sealed record Named([Required(ErrorMessage = "Name is required.")] string? Name) : IValidatableObject
    {
        public IEnumerable<System.ComponentModel.DataAnnotations.ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Name!.Length > 3)
            {
                yield return new("Name is too long.", [nameof(Name)]);
            }
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-an-email")]
    public async Task ValidateAsync_WithRuleOnABaseRecordParameter_ShouldReturnFailure(string? email)
    {
        var result = await ValidateAsync(new CreateUser(email, 30));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Email");
    }

    [Fact]
    public async Task ValidateAsync_WithRuleOnAProtectedBaseConstructor_ShouldReturnFailure()
    {
        var result = await ValidateAsync(new Request<Item>(new Item(null)));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value.Code");
    }

    [Fact]
    public async Task ValidateAsync_WithKeyValuePairProperty_ShouldValidateItsValue()
    {
        var result = await ValidateAsync(
            new Request<KeyValuePair<string, Line>>(new KeyValuePair<string, Line>("a", new Line())));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value.Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithListOfNullablePairs_ShouldValidateTheValues()
    {
        var result = await ValidateAsync(
            new Request<List<KeyValuePair<string, Line>?>>([null, new KeyValuePair<string, Line>("a", new Line())]));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value[1].Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithDictionaryEntry_ShouldValidateItsValue()
    {
        var result = await ValidateAsync(new Request<List<DictionaryEntry>>([new DictionaryEntry("a", new Line())]));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value[0].Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithMemory_ShouldValidateItsElements()
    {
        var result = await ValidateAsync(new Request<Memory<Line>>(new[] { new Line() }));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value[0].Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithReadOnlyMemory_ShouldValidateItsElements()
    {
        var result = await ValidateAsync(new Request<ReadOnlyMemory<Line>>(new[] { new Line() }));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value[0].Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithMemoryOfBytes_ShouldReturnSuccess()
    {
        var result = await ValidateAsync(new Request<Memory<byte>>(new byte[1000]));

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithArraySegment_ShouldValidateItsElements()
    {
        var result = await ValidateAsync(new Request<ArraySegment<Line>>(new ArraySegment<Line>([new Line()])));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value[0].Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithCreatedLazy_ShouldValidateItsValue()
    {
        var lazy = new Lazy<Line>(new Line());

        var result = await ValidateAsync(new Request<Lazy<Line>>(lazy));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value.Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithLazyNotYetCreated_ShouldNotRunItsFactory()
    {
        var lazy = new Lazy<Line>(() => new Line());

        var result = await ValidateAsync(new Request<Lazy<Line>>(lazy));

        result.IsValid.ShouldBeTrue();
        lazy.IsValueCreated.ShouldBeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WithOption_ShouldValidateItsValue()
    {
        var result = await ValidateAsync(
            new Request<LanguageExt.Option<Line>>(LanguageExt.Prelude.Some(new Line())));

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WithEitherRight_ShouldValidateItsValue()
    {
        LanguageExt.Either<string, Line> either = new Line();

        var result = await ValidateAsync(new Request<LanguageExt.Either<string, Line>>(either));

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WithEitherLeft_ShouldValidateItsValue()
    {
        LanguageExt.Either<Line, string> either = new Line();

        var result = await ValidateAsync(new Request<LanguageExt.Either<Line, string>>(either));

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WithValidationSuccess_ShouldValidateItsValue()
    {
        var validation = LanguageExt.Prelude.Success<string, Line>(new Line());

        var result = await ValidateAsync(new Request<LanguageExt.Validation<string, Line>>(validation));

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WithValidationFail_ShouldValidateItsValues()
    {
        var validation = LanguageExt.Prelude.Fail<Line, string>(new Line());

        var result = await ValidateAsync(new Request<LanguageExt.Validation<Line, string>>(validation));

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WithMonoidValidationSuccess_ShouldValidateItsValue()
    {
        var validation = LanguageExt.Validation<LanguageExt.ClassInstances.TString, string, Line>.Success(new Line());

        var result = await ValidateAsync(
            new Request<LanguageExt.Validation<LanguageExt.ClassInstances.TString, string, Line>>(validation));

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WithManyInvalidElements_ShouldStopAtTheErrorLimit()
    {
        var lines = Enumerable.Range(0, 1000).Select(_ => new Line()).ToList();

        var result = await ValidateAsync(new Request<List<Line>>(lines));

        result.Errors.Length.ShouldBe(101);
        result.Errors[^1].ErrorMessage.ShouldBe("The limit of 100 validation errors was reached; the rest is not listed.");
    }

    [Fact]
    public async Task ValidateAsync_WithNullRequiredParameterOfAValidatableRecord_ShouldNotCallValidate()
    {
        var result = await ValidateAsync(new Named(null));

        result.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldBe("Name is required.");
    }

    [Fact]
    public async Task ValidateAsync_WithValidParameterOfAValidatableRecord_ShouldCallValidate()
    {
        var result = await ValidateAsync(new Named("long name"));

        result.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldBe("Name is too long.");
    }

    private static async Task<ValidationResult> ValidateAsync<TRequest>(TRequest request) =>
        await new DataAnnotationsValidationProvider()
            .ValidateAsync(request, new TestRequestContext(), CancellationToken.None);
}
