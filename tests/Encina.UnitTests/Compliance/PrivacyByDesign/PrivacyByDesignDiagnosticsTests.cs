using System.Collections.Concurrent;
using System.Diagnostics;

using Encina.Compliance.PrivacyByDesign.Diagnostics;

using Shouldly;

namespace Encina.UnitTests.Compliance.PrivacyByDesign;

/// <summary>
/// Drives the Privacy by Design activity helpers with and without a listener. Without a listener every
/// Start method returns <c>null</c> (zero cost); with a listener scoped to the source name each one creates
/// a span that carries its name and request type tag. The collection serializes the tests that add or rely
/// on the absence of listeners on the static activity source.
/// </summary>
[Collection("ActivityListenerIsolation")]
[Trait("Category", "Unit")]
public sealed class PrivacyByDesignDiagnosticsTests
{
    private static ActivityListener Listen(ConcurrentBag<Activity> started)
    {
        var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == PrivacyByDesignDiagnostics.SourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStarted = started.Add
        };
        ActivitySource.AddActivityListener(listener);
        return listener;
    }

    [Fact]
    public void StartMethods_WithoutListener_ReturnNull()
    {
        PrivacyByDesignDiagnostics.StartPipelineCheck("OrderRequest").ShouldBeNull();
        PrivacyByDesignDiagnostics.StartValidation("OrderRequest").ShouldBeNull();
        PrivacyByDesignDiagnostics.StartAnalysis("OrderRequest").ShouldBeNull();
    }

    [Fact]
    public void StartValidation_WithListener_CreatesInternalSpanTaggedWithRequestType()
    {
        var started = new ConcurrentBag<Activity>();
        using var listener = Listen(started);

        using var activity = PrivacyByDesignDiagnostics.StartValidation("ValidationRequest");

        activity.ShouldNotBeNull();
        activity.OperationName.ShouldBe("PbD.Validation");
        activity.Kind.ShouldBe(ActivityKind.Internal);
        activity.GetTagItem(PrivacyByDesignDiagnostics.TagRequestType).ShouldBe("ValidationRequest");
        started.ShouldContain(activity);
    }

    [Fact]
    public void StartAnalysis_WithListener_CreatesInternalSpanTaggedWithRequestType()
    {
        var started = new ConcurrentBag<Activity>();
        using var listener = Listen(started);

        using var activity = PrivacyByDesignDiagnostics.StartAnalysis("AnalysisRequest");

        activity.ShouldNotBeNull();
        activity.OperationName.ShouldBe("PbD.Analysis");
        activity.Kind.ShouldBe(ActivityKind.Internal);
        activity.GetTagItem(PrivacyByDesignDiagnostics.TagRequestType).ShouldBe("AnalysisRequest");
        started.ShouldContain(activity);
    }

    [Fact]
    public void StartPipelineCheck_WithListener_CreatesInternalSpanTaggedWithRequestType()
    {
        var started = new ConcurrentBag<Activity>();
        using var listener = Listen(started);

        using var activity = PrivacyByDesignDiagnostics.StartPipelineCheck("PipelineRequest");

        activity.ShouldNotBeNull();
        activity.OperationName.ShouldBe("PbD.PipelineCheck");
        activity.Kind.ShouldBe(ActivityKind.Internal);
        activity.GetTagItem(PrivacyByDesignDiagnostics.TagRequestType).ShouldBe("PipelineRequest");
    }
}
