using Encina.Caching;
using Microsoft.Extensions.Options;

namespace Encina.UnitTests.Caching;

/// <summary>
/// Unit tests for the value formatting of key template placeholders in <see cref="DefaultCacheKeyGenerator"/>.
/// </summary>
public sealed class DefaultCacheKeyGeneratorPlaceholderTests
{
    private readonly DefaultCacheKeyGenerator _generator =
        new(Options.Create(new CachingOptions { KeyPrefix = "p" }));

    private static readonly IRequestContext Context = CreateContext();

    [Fact]
    public void GeneratePatternFromTemplate_NullPropertyValue_SubstitutesNull()
    {
        var result = _generator.GeneratePatternFromTemplate("{Value}", new Holder(null), Context);

        result.ShouldBe("p:null");
    }

    [Fact]
    public void GeneratePatternFromTemplate_Guid_UsesDigitsWithoutHyphens()
    {
        var id = new Guid("0f8fad5b-d9cb-469f-a165-70867728950e");

        var result = _generator.GeneratePatternFromTemplate("{Value}", new Holder(id), Context);

        result.ShouldBe("p:0f8fad5bd9cb469fa16570867728950e");
    }

    [Fact]
    public void GeneratePatternFromTemplate_DateTime_UsesCompactInvariantFormat()
    {
        var value = new DateTime(2027, 3, 4, 5, 6, 7, DateTimeKind.Utc);

        var result = _generator.GeneratePatternFromTemplate("{Value}", new Holder(value), Context);

        result.ShouldBe("p:20270304050607");
    }

    [Fact]
    public void GeneratePatternFromTemplate_DateTimeOffset_UsesCompactInvariantFormat()
    {
        var value = new DateTimeOffset(2027, 3, 4, 5, 6, 7, TimeSpan.FromHours(2));

        var result = _generator.GeneratePatternFromTemplate("{Value}", new Holder(value), Context);

        result.ShouldBe("p:20270304050607");
    }

    [Fact]
    public void GeneratePatternFromTemplate_ToStringReturningNull_SubstitutesNull()
    {
        var result = _generator.GeneratePatternFromTemplate("{Value}", new Holder(new NullToString()), Context);

        result.ShouldBe("p:null");
    }

    [Fact]
    public void GeneratePatternFromTemplate_OtherValue_UsesToString()
    {
        var result = _generator.GeneratePatternFromTemplate("a:{Value}:b:{Value}:{Unknown}", new Holder(42), Context);

        result.ShouldBe("p:a:42:b:42:{Unknown}");
    }

    [Fact]
    public void GeneratePatternFromTemplate_NullRequest_KeepsTheTemplate()
    {
        var result = _generator.GeneratePatternFromTemplate<Holder>("{Value}", null!, Context);

        result.ShouldBe("p:{Value}");
    }

    private static IRequestContext CreateContext()
    {
        var context = Substitute.For<IRequestContext>();
        context.TenantId.Returns(string.Empty);
        return context;
    }

    private sealed record Holder(object? Value);

    private sealed class NullToString
    {
        public override string ToString() => null!;
    }
}
