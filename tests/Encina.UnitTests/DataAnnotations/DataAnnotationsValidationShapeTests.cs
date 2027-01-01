using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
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

    private sealed class JsonBuilt
    {
        [JsonConstructor]
        private JsonBuilt([Required(ErrorMessage = "Name is required.")] string? name) => Name = name;

        public string? Name { get; }

        public static JsonBuilt Create(string? name) => new(name);
    }

    private abstract record InternallyBuilt
    {
        internal InternallyBuilt([Required(ErrorMessage = "Code is required.")] string? code) => Code = code;

        public string? Code { get; }
    }

    private sealed record InternalDerived(string? Value) : InternallyBuilt(Value);

    private abstract record PrivateProtectedBuilt
    {
        private protected PrivateProtectedBuilt([Required(ErrorMessage = "Code is required.")] string? code) => Code = code;

        public string? Code { get; }
    }

    private sealed record PrivateProtectedDerived(string? Value) : PrivateProtectedBuilt(Value);

    [Fact]
    public async Task ValidateAsync_WithRuleOnAPrivateJsonConstructor_ShouldReturnFailure()
    {
        var result = await ValidateAsync(new Request<JsonBuilt>(JsonBuilt.Create(null)));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value.Name");
    }

    [Fact]
    public async Task ValidateAsync_WithRuleOnAnInternalBaseConstructor_ShouldReturnFailure()
    {
        var result = await ValidateAsync(new Request<InternalDerived>(new InternalDerived(null)));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value.Code");
    }

    [Fact]
    public async Task ValidateAsync_WithRuleOnAPrivateProtectedBaseConstructor_ShouldReturnFailure()
    {
        var result = await ValidateAsync(new Request<PrivateProtectedDerived>(new PrivateProtectedDerived(null)));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value.Code");
    }

    private sealed record Renumbered : Person
    {
        public Renumbered(string? mail)
            : base(mail)
        {
        }

        public new int Email { get; init; }
    }

    private sealed record Redeclared : Person
    {
        public Redeclared(string? mail)
            : base(mail)
        {
        }

        public new string Email { get; init; } = "derived@example.org";
    }

    private abstract class Overridable
    {
        protected Overridable([Required(ErrorMessage = "Code is required.")] string? code) => Code = code;

        public virtual string? Code { get; }
    }

    private sealed class Overriding(string? code) : Overridable(code)
    {
        public override string? Code => base.Code;
    }

    private abstract class Unstored
    {
        protected Unstored([Required(ErrorMessage = "Code is required.")] string? code)
        {
        }
    }

    private sealed class Storing(string? code) : Unstored(code)
    {
        public string? Code { get; } = code;
    }

    private abstract class ThrowingBase
    {
        private readonly string _reason = "not available";

        protected ThrowingBase([Required] string? code)
        {
        }

        public string? Code => throw new InvalidOperationException(_reason);
    }

    private sealed class HidingThrowing() : ThrowingBase(null)
    {
        public new string Code { get; } = "derived";
    }

    private abstract class Tagged([Required(ErrorMessage = "Name is required.")] string? name)
    {
        public string? Name { get; } = name;

        [Required(ErrorMessage = "Tag is required.")]
        public string? Tag { get; }
    }

    private sealed class Retagged(string? name = null) : Tagged(name)
    {
        public new int Tag { get; init; }
    }

    [Fact]
    public async Task ValidateAsync_WithPropertyRuleOnAHiddenBasePropertyAndPassingParameterRules_ShouldReturnFailure()
    {
        var result = await ValidateAsync(new Request<Retagged>(new Retagged("name")));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value.Tag");
    }

    private abstract class Counted([Range(1, 100)] int quantity)
    {
        public int Quantity { get; } = quantity;
    }

    private sealed class NullableCounted() : Counted(5)
    {
        public new int? Quantity { get; init; }
    }

    private sealed class LongCounted() : Counted(5)
    {
        public new long Quantity { get; init; }
    }

    private abstract class Addressed([Required, EmailAddress] string? email)
    {
        public string? Email { get; } = email;
    }

    private sealed class Widened() : Addressed("ada@example.org")
    {
        public new object? Email { get; init; }
    }

    private abstract class Dwelling(Line? home)
    {
        public Line? Home { get; } = home;
    }

    private sealed class Resident(Line? inherited) : Dwelling(inherited)
    {
        public new Line? Home { get; } = new() { Quantity = 5 };
    }

    private abstract class Marked(Line? home)
    {
        [Required(ErrorMessage = "Home is required.")]
        public Line? Home { get; } = home;
    }

    private sealed class Remarked(Line? inherited) : Marked(inherited)
    {
        public new Line? Home { get; } = new() { Quantity = 5 };
    }

    private class LevelOne
    {
        public string? Code { get; } = "one";
    }

    private class LevelTwo : LevelOne
    {
        [Required(ErrorMessage = "Code is required.")]
        public new string? Code { get; }
    }

    private sealed class LevelThree : LevelTwo
    {
        public new string? Code { get; } = "three";
    }

    private class Settable
    {
        public virtual Line? Home { get; set; }
    }

    private sealed class SetterOnly : Settable
    {
        public override Line? Home
        {
            set => base.Home = value;
        }
    }

    private sealed class Converted
    {
        [JsonConstructor]
        private Converted([StringLength(36)] string id) => Id = Guid.Parse(id);

        public Guid Id { get; }

        public static Converted Create() => new(Guid.Empty.ToString());
    }

    private sealed class CancellingAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value) => throw new OperationCanceledException();
    }

    private sealed record Cancelling([Cancelling] string? Name);

    [Theory]
    [InlineData(5000)]
    [InlineData(0)]
    public async Task ValidateAsync_WithNullableValueHidingTheBaseOne_ShouldApplyTheRuleToBoth(int quantity)
    {
        var result = await ValidateAsync(new NullableCounted { Quantity = quantity });

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithWiderNumberHidingTheBaseOne_ShouldNotDropTheRule()
    {
        var result = await ValidateAsync(new LongCounted { Quantity = 5000 });

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithWiderReferenceTypeHidingTheBaseOne_ShouldApplyTheRuleToBoth()
    {
        var result = await ValidateAsync(new Widened { Email = "not-an-email" });

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Email");
    }

    [Fact]
    public async Task ValidateAsync_WithHiddenNestedObjectWithoutRules_ShouldValidateIt()
    {
        var result = await ValidateAsync(new Resident(new Line()));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Home.Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithPropertyRuleOnAHiddenNestedObject_ShouldValidateIt()
    {
        var result = await ValidateAsync(new Remarked(new Line()));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Home.Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithPropertyRuleOnAHiddenBasePropertyAndNoParameterRules_ShouldReturnFailure()
    {
        var result = await ValidateAsync(new Remarked(null));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Home");
    }

    [Fact]
    public async Task ValidateAsync_WithPropertyRuleOnTheMiddleOfThreeLevels_ShouldReturnFailure()
    {
        var result = await ValidateAsync(new LevelThree());

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Code");
    }

    [Fact]
    public async Task ValidateAsync_WithOverrideOfTheSetterOnly_ShouldValidateTheInheritedValue()
    {
        var result = await ValidateAsync(new SetterOnly { Home = new Line() });

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Home.Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithRuleThatCannotBeEvaluated_ShouldReturnFailure()
    {
        var result = await ValidateAsync(new Request<Converted>(Converted.Create()));

        var error = result.Errors.ShouldHaveSingleItem();
        error.PropertyName.ShouldBe("Value.Id");
        error.ErrorMessage.ShouldBe("The value could not be validated.");
    }

    private sealed record Miscast([property: MinLength(3)] int Size);

    private sealed class Failing : IValidatableObject
    {
        public IEnumerable<System.ComponentModel.DataAnnotations.ValidationResult> Validate(ValidationContext validationContext) =>
            throw new InvalidOperationException("from the object");
    }

    [Fact]
    public async Task ValidateAsync_WithPropertyRuleThatCannotBeEvaluated_ShouldReturnFailure()
    {
        var result = await ValidateAsync(new Miscast(7));

        var error = result.Errors.ShouldHaveSingleItem();
        error.PropertyName.ShouldBe("Size");
        error.ErrorMessage.ShouldBe("The value could not be validated.");
    }

    [Fact]
    public async Task ValidateAsync_WithValidateMethodThatThrows_ShouldPropagateTheException() =>
        await Should.ThrowAsync<InvalidOperationException>(async () => await ValidateAsync(new Failing()));

    private abstract class CasedBase([Required] string? value)
    {
        public string? Value { get; } = value;
    }

    private sealed class CasedDerived() : CasedBase(null)
    {
        public string value { get; } = "set";
    }

    [Fact]
    public async Task ValidateAsync_WithRuleLeftOffAPropertyByNamesThatDifferOnlyInCase_ShouldReturnFailure()
    {
        var result = await ValidateAsync(new CasedDerived());

        var error = result.Errors.ShouldHaveSingleItem();
        error.PropertyName.ShouldBe("Value");
        error.ErrorMessage.ShouldBe("The value could not be validated: property names differ only in case.");
    }

    [Fact]
    public async Task ValidateAsync_WithRuleThatCancels_ShouldPropagateTheCancellation() =>
        await Should.ThrowAsync<OperationCanceledException>(async () => await ValidateAsync(new Cancelling("x")));

    [Fact]
    public async Task ValidateAsync_WithPropertyRuleOnAHiddenBasePropertyAndAFailingParameterRule_ShouldReturnBoth()
    {
        var result = await ValidateAsync(new Request<Retagged>(new Retagged()));

        result.Errors.Select(e => e.PropertyName).ShouldBe(["Value.Tag", "Value.Name"], ignoreOrder: true);
    }

    [Fact]
    public async Task ValidateAsync_WithOverriddenBaseProperty_ShouldReturnOneFailure()
    {
        var result = await ValidateAsync(new Request<Overriding>(new Overriding(null)));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value.Code");
    }

    [Fact]
    public async Task ValidateAsync_WithPropertyOnlyOnTheDerivedType_ShouldApplyTheBaseRuleToIt()
    {
        var result = await ValidateAsync(new Request<Storing>(new Storing(null)));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value.Code");
    }

    [Fact]
    public async Task ValidateAsync_WithUnreadableHiddenBaseProperty_ShouldReturnFailure()
    {
        var result = await ValidateAsync(new Request<HidingThrowing>(new HidingThrowing()));

        result.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldBe("The value could not be read, so it was not validated.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-an-email")]
    public async Task ValidateAsync_WithBasePropertyHiddenByAnotherType_ShouldApplyTheRuleToBothValues(string? email)
    {
        var result = await ValidateAsync(new Renumbered(email));

        result.Errors.Select(e => e.PropertyName).ShouldBe(["Email", "Email"]);
    }

    [Fact]
    public async Task ValidateAsync_WithEmailRedeclaredAsAnotherType_ShouldRejectIt()
    {
        var result = await ValidateAsync(new Renumbered("ada@example.org"));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Email");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-an-email")]
    public async Task ValidateAsync_WithBasePropertyHiddenByTheSameType_ShouldApplyTheRuleToTheBaseValue(string? email)
    {
        var result = await ValidateAsync(new Redeclared(email));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Email");
    }

    private abstract record Carrier([Required(ErrorMessage = "Payload is required.")] object? Payload);

    private sealed record TextCarrier : Carrier
    {
        public TextCarrier()
            : base("base payload")
        {
        }

        public new string? Payload { get; init; }
    }

    private abstract record Owner([Required] Line? Home);

    private sealed record Customer : Owner
    {
        public Customer(Line inherited)
            : base(inherited)
        {
        }

        public new Line? Home { get; init; }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-an-email")]
    public async Task ValidateAsync_WithInvalidValueOnAPropertyOfTheSameTypeHidingTheBaseOne_ShouldReturnFailure(string? email)
    {
        var result = await ValidateAsync(new Redeclared("ada@example.org") { Email = email! });

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Email");
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidValueOnAPropertyOfAnAssignableTypeHidingTheBaseOne_ShouldReturnFailure()
    {
        var result = await ValidateAsync(new TextCarrier());

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Payload");
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(5, 0)]
    public async Task ValidateAsync_WithHiddenNestedObject_ShouldValidateBothValues(int inherited, int own)
    {
        var request = new Customer(new Line { Quantity = inherited }) { Home = new Line { Quantity = own } };

        var result = await ValidateAsync(request);

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Home.Quantity");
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
