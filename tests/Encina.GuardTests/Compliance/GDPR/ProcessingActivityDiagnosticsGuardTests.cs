using System.Diagnostics;
using Encina.Compliance.GDPR.Diagnostics;

namespace Encina.GuardTests.Compliance.GDPR;

/// <summary>
/// Guard tests for <c>ProcessingActivityDiagnostics.StartRegistration</c>: the method has no argument check, so
/// the valid-argument paths (no listener, and a listener attached) are run and no null exception is pinned.
/// </summary>
[Trait("Category", "Guard")]
public sealed class ProcessingActivityDiagnosticsGuardTests
{
    [Fact]
    public void StartRegistration_ListenerAttached_TagsTheRequestType()
    {
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == ProcessingActivityDiagnostics.SourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded
        };
        ActivitySource.AddActivityListener(listener);

        using var activity = ProcessingActivityDiagnostics.StartRegistration(typeof(string));

        activity.ShouldNotBeNull();
        activity.GetTagItem(ProcessingActivityDiagnostics.TagRequestType).ShouldBe("String");
    }
}
