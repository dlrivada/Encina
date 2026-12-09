using System.Diagnostics;
using Encina.DomainModeling.Diagnostics;

namespace Encina.UnitTests.DomainModeling.Diagnostics;

/// <summary>
/// Drives <c>SpecificationActivitySource</c>, which owns no <see cref="ActivitySource"/> of its own: it adds
/// specification tags to the activity of the surrounding operation. Each test uses a test-owned source with a
/// listener filtered by its name, so the activity is real; without a listener that source yields <c>null</c>.
/// </summary>
[Collection("ActivityListenerIsolation")]
[Trait("Category", "Unit")]
public sealed class SpecificationActivitySourceTests
{
    private const string SourceName = "Encina.UnitTests.DomainModeling.Specification";

    private static ActivityListener Listen(string sourceName)
    {
        var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == sourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded
        };
        ActivitySource.AddActivityListener(listener);
        return listener;
    }

    [Fact]
    public void EnrichWithSpecification_WithoutListener_TheNullActivityIsIgnored()
    {
        using var source = new ActivitySource(SourceName);
        var activity = source.StartActivity("repository.find");
        activity.ShouldBeNull();

        Should.NotThrow(() => SpecificationActivitySource.EnrichWithSpecification(activity, "ActiveOrdersSpec", 3));
    }

    [Fact]
    public void EnrichWithSpecification_WithCriteriaCount_AddsBothTagsToTheExistingSpan()
    {
        using var listener = Listen(SourceName);
        using var source = new ActivitySource(SourceName);
        using var activity = source.StartActivity("repository.find");
        activity.ShouldNotBeNull();

        SpecificationActivitySource.EnrichWithSpecification(activity, "ActiveOrdersSpec", 3);

        activity.OperationName.ShouldBe("repository.find");
        activity.TagObjects.Select(tag => tag.Key)
            .ShouldBe(["specification.name", "specification.criteria_count"]);
        activity.GetTagItem("specification.name").ShouldBe("ActiveOrdersSpec");
        activity.GetTagItem("specification.criteria_count").ShouldBe(3);
        activity.Status.ShouldBe(ActivityStatusCode.Unset);
    }

    [Fact]
    public void EnrichWithSpecification_WithoutCriteriaCount_AddsOnlyTheNameTag()
    {
        using var listener = Listen(SourceName);
        using var source = new ActivitySource(SourceName);
        using var activity = source.StartActivity("repository.find");
        activity.ShouldNotBeNull();

        SpecificationActivitySource.EnrichWithSpecification(activity, "ActiveOrdersSpec");

        activity.TagObjects.Select(tag => tag.Key).ShouldBe(["specification.name"]);
        activity.GetTagItem("specification.name").ShouldBe("ActiveOrdersSpec");
    }

    [Fact]
    public void EnrichWithSpecification_WithZeroCriteria_RecordsTheZero()
    {
        using var listener = Listen(SourceName);
        using var source = new ActivitySource(SourceName);
        using var activity = source.StartActivity("repository.find");
        activity.ShouldNotBeNull();

        SpecificationActivitySource.EnrichWithSpecification(activity, "AllOrdersSpec", 0);

        activity.GetTagItem("specification.criteria_count").ShouldBe(0);
    }
}
