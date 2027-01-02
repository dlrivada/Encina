using Encina.Security.Audit;

using Shouldly;

namespace Encina.UnitTests.Security.Audit;

/// <summary>
/// Pins which property <c>RequestMetadataExtractor</c> takes as the entity id: <c>Id</c>, then
/// <c>EntityId</c>, then the first readable property ending in <c>Id</c>.
/// </summary>
[Trait("Category", "Unit")]
public sealed class RequestMetadataExtractorPriorityTests
{
    [Fact]
    public void TryExtractEntityId_NamesMatchIgnoringCase()
    {
        RequestMetadataExtractor.TryExtractEntityId(new LowerCaseId { id = "a" }).ShouldBe("a");
        RequestMetadataExtractor.TryExtractEntityId(new LowerCaseEntityId { entityid = "b" }).ShouldBe("b");
        RequestMetadataExtractor.TryExtractEntityId(new UpperCaseSuffix { OrderID = "c" }).ShouldBe("c");
    }

    [Fact]
    public void TryExtractEntityId_WriteOnlyIdProperties_AreSkipped()
    {
        var request = new WriteOnlyIds { Id = "x", EntityId = "y", OrderId = "z", CustomerId = "readable" };

        RequestMetadataExtractor.TryExtractEntityId(request).ShouldBe("readable");
    }

    [Fact]
    public void TryExtractEntityId_SeveralSuffixProperties_TakesTheFirstDeclared()
    {
        var request = new TwoSuffixIds { OrderId = "first", CustomerId = "second" };

        RequestMetadataExtractor.TryExtractEntityId(request).ShouldBe("first");
    }

    [Fact]
    public void TryExtractEntityId_StaticIdProperty_IsIgnored()
    {
        RequestMetadataExtractor.TryExtractEntityId(new StaticIdOnly()).ShouldBeNull();
    }

    private sealed class LowerCaseId
    {
        public string? id { get; init; }
    }

    private sealed class LowerCaseEntityId
    {
        public string? entityid { get; init; }
    }

    private sealed class UpperCaseSuffix
    {
        public string? OrderID { get; init; }
    }

    private sealed class WriteOnlyIds
    {
        private string? _ignored;

        public string? Id { set => _ignored = value; }

        public string? EntityId { set => _ignored = value; }

        public string? OrderId { set => _ignored = value; }

        public string? CustomerId { get; init; }
    }

    private sealed class TwoSuffixIds
    {
        public string? OrderId { get; init; }

        public string? CustomerId { get; init; }
    }

    private sealed class StaticIdOnly
    {
        public static string Id => "static";
    }
}
