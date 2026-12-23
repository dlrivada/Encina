using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using Encina.DataAnnotations;
using Encina.TestInfrastructure.PropertyTests;
using NSubstitute;
using Shouldly;
using TestIdentity = Encina.Testing.Identity.TestIdentity;
using ValidationResult = Encina.Validation.ValidationResult;

namespace Encina.UnitTests.DataAnnotations;

/// <summary>
/// Tests of the graph walk of <see cref="DataAnnotationsValidationProvider"/>: paths, dictionaries,
/// unreadable members, framework types, constructor parameters and the depth limit.
/// </summary>
public sealed class DataAnnotationsValidationGraphTests
{
    private sealed record Line
    {
        [Range(1, 100, ErrorMessage = "Quantity must be between 1 and 100.")]
        public int Quantity { get; init; }
    }

    private sealed record Request<T>(T? Value) : ICommand<string>;

    private sealed class Window : IValidatableObject
    {
        public int From { get; init; }

        public int To { get; init; }

        public IEnumerable<System.ComponentModel.DataAnnotations.ValidationResult> Validate(ValidationContext validationContext)
        {
            if (To < From)
            {
                yield return new("To precedes From.", [nameof(To)]);
                yield return new("The window is empty.");
            }
        }
    }

    private sealed class Unreadable
    {
        [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "The walk reads instance properties only.")]
        public string Broken => throw new InvalidOperationException("secret-detail");

        [Required(ErrorMessage = "Name is required.")]
        public string? Name { get; init; }

        public Line Line { get; init; } = new();
    }

    private sealed class Node
    {
        [Required(ErrorMessage = "Name is required.")]
        public string? Name { get; init; } = "node";

        public Node? Next { get; init; }
    }

    private sealed class CamelCaseParameter([Required(ErrorMessage = "Code is required.")] string? code)
    {
        public string? Code { get; } = code;
    }

    private sealed class UnmatchedParameter([Required] string? other)
    {
        public int Length { get; } = other?.Length ?? 0;
    }

    private sealed record Positional([Range(1, 5)] int Count);

    private sealed class FailingSequence : IEnumerable<object>
    {
        public IEnumerator<object> GetEnumerator() => throw new InvalidOperationException("secret-detail");

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private sealed class ReadOnlyOnlyMap(Line line) : IReadOnlyCollection<KeyValuePair<string, Line>>
    {
        public int Count => 1;

        public IEnumerator<KeyValuePair<string, Line>> GetEnumerator()
        {
            yield return new("key", line);
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidElement_ShouldReportThePath()
    {
        var result = await ValidateAsync(new Request<Line[]>([new Line { Quantity = 1 }, new Line()]));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value[1].Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithNullAndNestedCollections_ShouldReportTheInnerPath()
    {
        var result = await ValidateAsync(new Request<List<List<Line?>>>([[null, new Line()]]));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value[0][1].Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidDictionaryValue_ShouldReportThePositionAndNotTheKey()
    {
        var map = new Dictionary<string, Line> { ["user@example.com"] = new() };

        var result = await ValidateAsync(new Request<Dictionary<string, Line>>(map));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value[0].Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidReadOnlyDictionaryValue_ShouldReturnFailure()
    {
        var wrapped = new ReadOnlyDictionary<string, Line>(new Dictionary<string, Line> { ["a"] = new() });

        var fromDictionary = await ValidateAsync(new Request<ReadOnlyDictionary<string, Line>>(wrapped));
        var fromPairs = await ValidateAsync(new Request<ReadOnlyOnlyMap>(new ReadOnlyOnlyMap(new Line())));

        fromDictionary.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value[0].Quantity");
        fromPairs.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value[0].Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidNestedValidatableObject_ShouldReturnItsErrors()
    {
        var result = await ValidateAsync(new Request<Window>(new Window { From = 2, To = 1 }));

        result.Errors.Select(e => e.PropertyName).ShouldBe(["Value.To", "Value"]);
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidRootValidatableObject_ShouldKeepTheMemberNames()
    {
        var result = await ValidateAsync(new Window { From = 2, To = 1 });

        result.Errors.Select(e => e.PropertyName).ShouldBe(["To", null]);
    }

    [Fact]
    public async Task ValidateAsync_WithThrowingGetter_ShouldReportTheMemberWithoutTheExceptionMessage()
    {
        var result = await ValidateAsync(new Request<Unreadable>(new Unreadable { Name = "x" }));

        result.IsValid.ShouldBeFalse();
        result.Errors.Select(e => e.PropertyName).ShouldBe(["Value.Broken", "Value.Line.Quantity"]);
        result.Errors.ShouldAllBe(e => !e.ErrorMessage.Contains("secret-detail"));
    }

    [Fact]
    public async Task ValidateAsync_WithThrowingEnumerator_ShouldReportTheMember()
    {
        var result = await ValidateAsync(new Request<FailingSequence>(new FailingSequence()));

        var error = result.Errors.ShouldHaveSingleItem();
        error.PropertyName.ShouldBe("Value");
        error.ErrorMessage.ShouldNotContain("secret-detail");
    }

    private sealed class FaultyRule : IValidatableObject
    {
        public IEnumerable<System.ComponentModel.DataAnnotations.ValidationResult> Validate(ValidationContext validationContext) =>
            throw new NotSupportedException();
    }

    [Fact]
    public async Task ValidateAsync_WithThrowingRuleOnAnElement_ShouldPropagateTheException()
    {
        await Should.ThrowAsync<NotSupportedException>(
            () => ValidateAsync(new Request<FaultyRule[]>([new FaultyRule()])));
    }

    [Fact]
    public async Task ValidateAsync_WithFrameworkTypeWhoseGettersThrow_ShouldNotInspectIt()
    {
        // MemoryStream.ReadTimeout throws, so inspecting the stream would report it.
        using var stream = new MemoryStream();

        var result = await ValidateAsync(new Request<MemoryStream>(stream));

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithAttributeOnCamelCaseParameter_ShouldApplyItToTheProperty()
    {
        var result = await ValidateAsync(new Request<CamelCaseParameter>(new CamelCaseParameter(null)));

        var error = result.Errors.ShouldHaveSingleItem();
        error.PropertyName.ShouldBe("Value.Code");
        error.ErrorMessage.ShouldBe("Code is required.");
    }

    [Fact]
    public async Task ValidateAsync_WithParameterWithoutProperty_ShouldIgnoreIt()
    {
        var result = await ValidateAsync(new UnmatchedParameter(null));

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidNestedPositionalRecords_ShouldReportEachOne()
    {
        var result = await ValidateAsync(new Request<List<Positional>>([new(0), new(3), new(9)]));

        result.Errors.Select(e => e.PropertyName).ShouldBe(["Value[0].Count", "Value[2].Count"]);
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidObjectAtTheDepthLimit_ShouldValidateIt()
    {
        var result = await ValidateAsync(new Request<Node>(Chain(32)));

        result.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldBe("Name is required.");
    }

    [Fact]
    public async Task ValidateAsync_BeyondTheDepthLimit_ShouldFailOnceWithoutReceivedValues()
    {
        var result = await ValidateAsync(new Request<Node[]>([Chain(33), Chain(33)]));

        var error = result.Errors.ShouldHaveSingleItem();
        error.ErrorMessage.ShouldBe("The validation depth limit of 32 levels was reached.");
    }

    private sealed record Money(int Amount)
    {
        public Money Negated => new(-Amount);

        public Money Doubled => new(Amount * 2);
    }

    private sealed class WithSpan
    {
        [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "The walk reads instance properties only.")]
        public ReadOnlySpan<char> Text => "text";

        [Required(ErrorMessage = "Name is required.")]
        public string? Name { get; init; }
    }

    [Fact]
    public async Task ValidateAsync_WithLanguageExtSequence_ShouldValidateItsElementsOnly()
    {
        var lines = LanguageExt.Prelude.toSeq(
            Enumerable.Range(1, 40).Select(i => new Line { Quantity = i == 40 ? 0 : 1 }));

        var result = await ValidateAsync(new Request<LanguageExt.Seq<Line>>(lines));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value[39].Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithGettersReturningNewInstances_ShouldStopAtTheDepthLimit()
    {
        var result = await ValidateAsync(new Request<Money>(new Money(1)));

        result.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldContain("depth limit");
    }

    [Fact]
    public async Task ValidateAsync_WithLargeByteArray_ShouldReturnSuccess()
    {
        var result = await ValidateAsync(new Request<byte[]>(new byte[1_000_000]));

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task ValidateAsync_WithNestedSpanProperty_ShouldValidateTheOtherMembers()
    {
        var result = await ValidateAsync(new Request<WithSpan>(new WithSpan()));

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidLanguageExtMapValue_ShouldReturnFailure()
    {
        var map = LanguageExt.Prelude.Map(("a", new Line()));

        var result = await ValidateAsync(new Request<LanguageExt.Map<string, Line>>(map));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value[0][1].Quantity");
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidObjectInATuple_ShouldReturnFailure()
    {
        var result = await ValidateAsync(new Request<Tuple<int, Line>>(Tuple.Create(1, new Line())));

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value[1].Quantity");
    }

    private sealed class Capturing : IValidatableObject
    {
        public Dictionary<object, object?> Items { get; } = [];

        public IEnumerable<System.ComponentModel.DataAnnotations.ValidationResult> Validate(ValidationContext validationContext)
        {
            foreach (var item in validationContext.Items)
            {
                Items[item.Key] = item.Value;
            }

            return [];
        }
    }

    [Fact]
    public async Task ValidateAsync_WithUserAndTenant_ShouldExposeThemToNestedObjects()
    {
        var capturing = new Capturing();
        var context = Substitute.For<IRequestContext>();
        context.Identity.Returns(TestIdentity.User("user-1"));
        context.TenantId.Returns("tenant-1");

        var result = await new DataAnnotationsValidationProvider().ValidateAsync(
            new Request<Capturing>(capturing), context, CancellationToken.None);

        result.IsValid.ShouldBeTrue();
        capturing.Items["UserId"].ShouldBe("user-1");
        capturing.Items["TenantId"].ShouldBe("tenant-1");
    }

    // A chain whose last node has no name.
    private static Node Chain(int length)
    {
        var node = new Node { Name = null };

        for (var i = 1; i < length; i++)
        {
            node = new Node { Next = node };
        }

        return node;
    }

    private static async Task<ValidationResult> ValidateAsync<TRequest>(TRequest request) =>
        await new DataAnnotationsValidationProvider()
            .ValidateAsync(request, new TestRequestContext(), CancellationToken.None);
}
