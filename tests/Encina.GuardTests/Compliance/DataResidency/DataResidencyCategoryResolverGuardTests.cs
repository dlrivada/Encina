using Encina.Compliance.DataResidency;

using Shouldly;

namespace Encina.GuardTests.Compliance.DataResidency;

public class DataResidencyCategoryResolverGuardTests
{
    [Fact]
    public void Resolve_NullType_ShouldThrow()
    {
        var act = () => DataResidencyCategoryResolver.Resolve(null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("requestType");
    }

    [Fact]
    public void Resolve_NullRequestTypeWithCategories_ShouldThrow()
    {
        var act = () => DataResidencyCategoryResolver.Resolve("a", "b", null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("requestType");
    }

    [Fact]
    public void Resolve_NullCategories_ShouldFallBackToTheTypeFullName()
    {
        DataResidencyCategoryResolver.Resolve(null, null, typeof(string)).ShouldBe("System.String");
    }

    [Fact]
    public void Resolve_ResidencyCategoryWithNullNoCrossBorderCategory_ShouldReturnTheResidencyCategory()
    {
        DataResidencyCategoryResolver.Resolve("a", null, typeof(string)).ShouldBe("a");
    }

    [Fact]
    public void Resolve_BlankResidencyCategoryWithNoCrossBorderCategory_ShouldReturnTheNoCrossBorderCategory()
    {
        DataResidencyCategoryResolver.Resolve(" ", "b", typeof(string)).ShouldBe("b");
    }

    [Fact]
    public void DefaultFor_NullType_ShouldThrow()
    {
        var act = () => DataResidencyCategoryResolver.DefaultFor(null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("type");
    }
}
