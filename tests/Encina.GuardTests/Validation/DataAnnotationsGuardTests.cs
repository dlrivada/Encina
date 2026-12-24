using System.ComponentModel.DataAnnotations;
using Encina.DataAnnotations;
using Encina.Testing.Identity;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;

namespace Encina.GuardTests.Validation;

/// <summary>
/// Guard tests for the Encina.DataAnnotations package: <see cref="DataAnnotationsValidationProvider"/>
/// argument guards and <c>AddDataAnnotationsValidation</c> registration guard.
/// </summary>
[Trait("Category", "Guard")]
public sealed class DataAnnotationsGuardTests
{
    private sealed record SampleRequest([property: Required] string? Name);

    private sealed class CapturingRequest : IValidatableObject
    {
        public Dictionary<object, object?>? Items { get; private set; }

        public IEnumerable<System.ComponentModel.DataAnnotations.ValidationResult> Validate(ValidationContext validationContext)
        {
            Items = new Dictionary<object, object?>(validationContext.Items);
            return [];
        }
    }

    [Fact]
    public async Task ValidateAsync_NullRequest_Throws()
    {
        var sut = new DataAnnotationsValidationProvider();
        var context = Substitute.For<IRequestContext>();

        var ex = await Should.ThrowAsync<ArgumentNullException>(async () =>
            await sut.ValidateAsync<SampleRequest>(null!, context, CancellationToken.None));
        ex.ParamName.ShouldBe("request");
    }

    [Fact]
    public async Task ValidateAsync_NullContext_Throws()
    {
        var sut = new DataAnnotationsValidationProvider();

        var ex = await Should.ThrowAsync<ArgumentNullException>(async () =>
            await sut.ValidateAsync(new SampleRequest("x"), null!, CancellationToken.None));
        ex.ParamName.ShouldBe("context");
    }

    [Fact]
    public async Task ValidateAsync_ValidRequest_ReturnsSuccess()
    {
        var sut = new DataAnnotationsValidationProvider();
        var context = Substitute.For<IRequestContext>();
        context.CorrelationId.Returns("corr-1");

        var result = await sut.ValidateAsync(new SampleRequest("x"), context, CancellationToken.None);

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task ValidateAsync_InvalidRequestWithTenant_ReturnsFailure()
    {
        var sut = new DataAnnotationsValidationProvider();
        var context = RequestContext.CreateForTest(tenantId: "tenant-1");

        var result = await sut.ValidateAsync(new SampleRequest(null), context, CancellationToken.None);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task ValidateAsync_AuthenticatedIdentityAndTenant_PassesUserAndTenantToValidationContext()
    {
        var sut = new DataAnnotationsValidationProvider();
        var context = Substitute.For<IRequestContext>();
        context.CorrelationId.Returns("corr-1");
        context.TenantId.Returns("tenant-1");
        context.Identity.Returns(TestIdentity.User("user-1"));
        var request = new CapturingRequest();

        var result = await sut.ValidateAsync(request, context, CancellationToken.None);

        result.IsValid.ShouldBeTrue();
        request.Items.ShouldNotBeNull();
        request.Items!["UserId"].ShouldBe("user-1");
        request.Items["TenantId"].ShouldBe("tenant-1");
        request.Items["CorrelationId"].ShouldBe("corr-1");
    }

    private sealed record Item([Range(1, 5)] int Count);

    private sealed class Graph : IValidatableObject
    {
        public Graph? Self { get; set; }

        public Graph? Next { get; init; }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "The walk reads instance properties only.")]
        public string Broken => throw new InvalidOperationException("secret-detail");

        public IReadOnlyDictionary<string, Item?>? Items { get; init; }

        public IEnumerable<KeyValuePair<string, int>>? Pairs { get; init; }

        public IEnumerable<object>? Failing { get; init; }

        public (int Position, Item? Value) Pair { get; init; }

        public IEnumerable<System.ComponentModel.DataAnnotations.ValidationResult> Validate(ValidationContext validationContext) => [];
    }

    private sealed record Holder(Graph Graph, Item[] Lines);

    [Fact]
    public async Task ValidateAsync_NestedCollectionsDictionariesAndCycles_ReturnsOneErrorPerGap()
    {
        var graph = new Graph
        {
            Items = new Dictionary<string, Item?> { ["a"] = new Item(0), ["b"] = null },
            Pairs = [new("a", 1)],
            Failing = Enumerable.Range(0, 1).Select<int, object>(_ => throw new InvalidOperationException()),
        };
        graph.Self = graph;

        var result = await new DataAnnotationsValidationProvider().ValidateAsync(
            new Holder(graph, [new Item(9)]), RequestContext.CreateForTest(), CancellationToken.None);

        result.Errors.Select(e => e.PropertyName).ShouldBe(
            ["Graph.Broken", "Graph.Items[0].Count", "Graph.Failing", "Lines[0].Count"],
            ignoreOrder: true);
    }

    [Fact]
    public async Task ValidateAsync_GraphBeyondTheDepthLimit_ReturnsDepthErrorOnce()
    {
        var graph = new Graph();
        for (var i = 0; i < 40; i++)
        {
            graph = new Graph { Next = graph };
        }

        var result = await new DataAnnotationsValidationProvider().ValidateAsync(
            graph, RequestContext.CreateForTest(), CancellationToken.None);

        result.Errors.Count(e => e.ErrorMessage.Contains("depth limit")).ShouldBe(1);
    }

    private abstract record Titled([Required] string? Title);

    private sealed record Page(string? Title) : Titled(Title);

    private sealed record Checked([Required] string? Name) : IValidatableObject
    {
        [Required]
        public string? Code { get; init; }

        public IEnumerable<System.ComponentModel.DataAnnotations.ValidationResult> Validate(ValidationContext validationContext) =>
            throw new InvalidOperationException("Validate must not run.");
    }

    private sealed record Wrappers(
        KeyValuePair<string, Item> Pair,
        Memory<Item> Block,
        ReadOnlyMemory<byte> Bytes,
        Lazy<Item> Created,
        Lazy<Item> Pending,
        LanguageExt.Either<string, Item> Either,
        Page Page,
        Checked Checked);

    [Fact]
    public async Task ValidateAsync_WrappedValuesAndBaseRules_ReturnsOneErrorPerGap()
    {
        var created = new Lazy<Item>(new Item(0));
        _ = created.Value;
        var request = new Wrappers(
            new KeyValuePair<string, Item>("a", new Item(0)),
            new[] { new Item(0) },
            new byte[10],
            created,
            new Lazy<Item>(() => new Item(0)),
            new Item(0),
            new Page(null),
            new Checked(null));

        var result = await new DataAnnotationsValidationProvider().ValidateAsync(
            request, RequestContext.CreateForTest(), CancellationToken.None);

        result.Errors.Select(e => e.PropertyName).ShouldBe(
            ["Pair.Count", "Block[0].Count", "Created.Count", "Either.Count", "Page.Title", "Checked.Code", "Checked.Name"],
            ignoreOrder: true);
    }

    [Fact]
    public async Task ValidateAsync_MoreErrorsThanTheLimit_StopsAndSaysSo()
    {
        var lines = Enumerable.Range(0, 200).Select(_ => new Item(0)).ToArray();

        var result = await new DataAnnotationsValidationProvider().ValidateAsync(
            new Holder(new Graph(), lines), RequestContext.CreateForTest(), CancellationToken.None);

        result.Errors.Length.ShouldBe(101);
        result.Errors[^1].ErrorMessage.ShouldContain("limit of 100");
    }

    private abstract class Based
    {
        private readonly string _reason = "not available";

        private protected Based([Required] string? code, [Required] string? mail, [Required] string? locked)
        {
            Code = code;
            Mail = mail;
        }

        public virtual string? Code { get; }

        public string? Mail { get; }

        public string? Locked => throw new InvalidOperationException(_reason);
    }

    private sealed class Shadowing() : Based(null, null, null)
    {
        public override string? Code => base.Code;

        public new int Mail { get; init; }

        public new string Locked { get; } = "derived";
    }

    private sealed record Shadowed(Shadowing Value);

    [Fact]
    public async Task ValidateAsync_RulesOnBasePropertiesHiddenOrOverridden_ReturnsOneErrorPerRule()
    {
        var result = await new DataAnnotationsValidationProvider().ValidateAsync(
            new Shadowed(new Shadowing()), RequestContext.CreateForTest(), CancellationToken.None);

        result.Errors.Select(e => e.PropertyName).ShouldBe(
            ["Value.Code", "Value.Mail", "Value.Locked"],
            ignoreOrder: true);
    }

    private abstract class Housed([Required] Item? home, [Required] string? missing)
    {
        public Item? Home { get; } = home;

        protected string? Unread { get; } = missing;
    }

    private sealed class Rehoused() : Housed(new Item(0), null)
    {
        public new Item Home { get; } = new(9);
    }

    private sealed record Moved(Rehoused Value);

    [Fact]
    public async Task ValidateAsync_HiddenBasePropertyOfTheSameType_ValidatesBothValues()
    {
        var result = await new DataAnnotationsValidationProvider().ValidateAsync(
            new Moved(new Rehoused()), RequestContext.CreateForTest(), CancellationToken.None);

        result.Errors.Select(e => e.PropertyName).ShouldBe(["Value.Home.Count", "Value.Home.Count"]);
    }

    private abstract class Keyed([StringLength(36)] object? key)
    {
        public object? Key { get; } = key;
    }

    private sealed class Rekeyed() : Keyed("key")
    {
        public new int Key { get; } = 7;
    }

    [Fact]
    public async Task ValidateAsync_RuleThatCannotBeEvaluated_ReturnsFailure()
    {
        var result = await new DataAnnotationsValidationProvider().ValidateAsync(
            new Rekeyed(), RequestContext.CreateForTest(), CancellationToken.None);

        result.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldBe("The value could not be validated.");
    }

    private sealed record Miscast([property: MinLength(3)] int Size);

    private sealed class Failing : IValidatableObject
    {
        public IEnumerable<System.ComponentModel.DataAnnotations.ValidationResult> Validate(ValidationContext validationContext) =>
            throw new InvalidOperationException("from the object");
    }

    [Fact]
    public async Task ValidateAsync_PropertyRuleThatCannotBeEvaluated_ReturnsFailure()
    {
        var result = await new DataAnnotationsValidationProvider().ValidateAsync(
            new Miscast(7), RequestContext.CreateForTest(), CancellationToken.None);

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Size");
    }

    [Fact]
    public async Task ValidateAsync_ValidateMethodThatThrows_PropagatesTheException()
    {
        var sut = new DataAnnotationsValidationProvider();

        await Should.ThrowAsync<InvalidOperationException>(async () =>
            await sut.ValidateAsync(new Failing(), RequestContext.CreateForTest(), CancellationToken.None));
    }

    private abstract class CasedBase([Required] string? value)
    {
        public string? Value { get; } = value;
    }

    private sealed class CasedDerived() : CasedBase("base")
    {
        public string value { get; } = "set";
    }

    [Fact]
    public async Task ValidateAsync_NamesThatDifferOnlyInCase_ReturnsFailure()
    {
        var result = await new DataAnnotationsValidationProvider().ValidateAsync(
            new CasedDerived(), RequestContext.CreateForTest(), CancellationToken.None);

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Value");
    }

    [Fact]
    public void AddDataAnnotationsValidation_NullServices_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            global::Encina.DataAnnotations.ServiceCollectionExtensions.AddDataAnnotationsValidation(null!));
        ex.ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddDataAnnotationsValidation_ValidServices_RegistersProvider()
    {
        var services = new ServiceCollection();

        var returned = services.AddDataAnnotationsValidation();

        returned.ShouldBeSameAs(services);
        services.ShouldContain(d => d.ServiceType == typeof(IValidationProvider));
        services.ShouldContain(d => d.ServiceType == typeof(ValidationOrchestrator));
        services.ShouldContain(d => d.ServiceType == typeof(IPipelineBehavior<,>)
            && d.ImplementationType == typeof(ValidationPipelineBehavior<,>));
    }
}
