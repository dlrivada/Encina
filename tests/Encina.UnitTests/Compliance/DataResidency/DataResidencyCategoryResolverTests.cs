using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Attributes;

using Shouldly;

namespace Encina.UnitTests.Compliance.DataResidency;

/// <summary>
/// Unit tests for <see cref="DataResidencyCategoryResolver"/>, the single derivation of the data category
/// shared by seeding, the pipeline behavior and the region router.
/// </summary>
public class DataResidencyCategoryResolverTests
{
    [Fact]
    public void Resolve_ResidencyCategorySet_ShouldWinOverNoCrossBorderCategory()
    {
        DataResidencyCategoryResolver.Resolve(typeof(BothCategories))
            .ShouldBe("residency-category");
    }

    [Fact]
    public void Resolve_OnlyNoCrossBorderCategorySet_ShouldUseIt()
    {
        DataResidencyCategoryResolver.Resolve(typeof(OnlyNoCrossBorderCategory))
            .ShouldBe("no-cross-category");
    }

    [Fact]
    public void Resolve_NoCategorySet_ShouldUseTheTypeFullName()
    {
        DataResidencyCategoryResolver.Resolve(typeof(NoCategory))
            .ShouldBe(typeof(NoCategory).FullName);
    }

    [Fact]
    public void Resolve_NestedTypesWithTheSameShortName_ShouldDiffer()
    {
        DataResidencyCategoryResolver.Resolve(typeof(First.Command))
            .ShouldNotBe(DataResidencyCategoryResolver.Resolve(typeof(Second.Command)));
    }

    [Fact]
    public void Resolve_ExplicitCategories_ShouldFollowPrecedence()
    {
        DataResidencyCategoryResolver.Resolve("a", "b", typeof(NoCategory)).ShouldBe("a");
        DataResidencyCategoryResolver.Resolve(null, "b", typeof(NoCategory)).ShouldBe("b");
        DataResidencyCategoryResolver.Resolve(null, null, typeof(NoCategory)).ShouldBe(typeof(NoCategory).FullName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Resolve_BlankCategories_ShouldCountAsNotSet(string blank)
    {
        DataResidencyCategoryResolver.Resolve(blank, "b", typeof(NoCategory)).ShouldBe("b");
        DataResidencyCategoryResolver.Resolve(blank, blank, typeof(NoCategory)).ShouldBe(typeof(NoCategory).FullName);
        DataResidencyCategoryResolver.Resolve(null, blank, typeof(NoCategory)).ShouldBe(typeof(NoCategory).FullName);
    }

    [Fact]
    public void DefaultFor_NestedType_ShouldSeparateTheContainerWithAPlus()
    {
        DataResidencyCategoryResolver.DefaultFor(typeof(First.Command)).ShouldContain("+Command");
    }

    [Fact]
    public void DefaultFor_TypeWithoutFullName_ShouldFallBackToTheName()
    {
        var genericParameter = typeof(List<>).GetGenericArguments()[0];

        genericParameter.FullName.ShouldBeNull();
        DataResidencyCategoryResolver.DefaultFor(genericParameter).ShouldBe("T");
    }

    [Fact]
    public void Resolve_ClosedGenericType_ShouldMatchTheOpenDefinitionSeedingDiscovers()
    {
        var open = DataResidencyCategoryResolver.Resolve(typeof(GenericRequest<>));
        var closed = DataResidencyCategoryResolver.Resolve(typeof(GenericRequest<string>));

        closed.ShouldBe(open);
        closed.ShouldNotContain("System.String");
    }

    [DataResidency("DE")]
    private sealed class GenericRequest<T>;

    [DataResidency("DE", DataCategory = "residency-category")]
    [NoCrossBorderTransfer(DataCategory = "no-cross-category")]
    private sealed class BothCategories;

    [DataResidency("DE")]
    [NoCrossBorderTransfer(DataCategory = "no-cross-category")]
    private sealed class OnlyNoCrossBorderCategory;

    [DataResidency("DE")]
    private sealed class NoCategory;

    private static class First
    {
        internal sealed class Command;
    }

    private static class Second
    {
        internal sealed class Command;
    }
}
