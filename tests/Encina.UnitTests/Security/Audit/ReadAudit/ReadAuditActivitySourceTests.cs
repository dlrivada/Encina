using System.Diagnostics;

using Encina.Security.Audit.Diagnostics;

using Shouldly;

namespace Encina.UnitTests.Security.Audit.ReadAudit;

/// <summary>
/// Drives <c>ReadAuditActivitySource</c> with a listener: span names, tags and outcome recorders.
/// </summary>
[Collection("ActivityListenerIsolation")]
[Trait("Category", "Unit")]
public sealed class ReadAuditActivitySourceTests
{
    private static ActivityListener Listen()
    {
        var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == ReadAuditActivitySource.SourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded
        };
        ActivitySource.AddActivityListener(listener);
        return listener;
    }

    [Fact]
    public void WithoutListener_StartMethodsReturnNullAndRecordersDoNothing()
    {
        ReadAuditActivitySource.StartLogRead("Order", "GetById").ShouldBeNull();
        ReadAuditActivitySource.StartQuery("access_history").ShouldBeNull();
        ReadAuditActivitySource.StartPurge().ShouldBeNull();
        Should.NotThrow(() => ReadAuditActivitySource.Complete(null));
        Should.NotThrow(() => ReadAuditActivitySource.Failed(null, "read_audit.failed"));
    }

    [Fact]
    public void WithListener_StartLogRead_CreatesSpanWithTags()
    {
        using var listener = Listen();

        using var activity = ReadAuditActivitySource.StartLogRead("Order", "GetById");

        activity.ShouldNotBeNull();
        activity.OperationName.ShouldBe("ReadAudit.LogRead");
        activity.GetTagItem(ReadAuditActivitySource.TagEntityType).ShouldBe("Order");
        activity.GetTagItem(ReadAuditActivitySource.TagOperation).ShouldBe("GetById");
    }

    [Fact]
    public void WithListener_StartQuery_CreatesSpanWithQueryType()
    {
        using var listener = Listen();

        using var activity = ReadAuditActivitySource.StartQuery("access_history");

        activity.ShouldNotBeNull();
        activity.OperationName.ShouldBe("ReadAudit.Query");
        activity.Kind.ShouldBe(ActivityKind.Internal);
        activity.GetTagItem(ReadAuditActivitySource.TagQueryType).ShouldBe("access_history");
    }

    [Fact]
    public void WithListener_CompleteAndFailed_SetStatusAndErrorCodeTag()
    {
        using var listener = Listen();
        var completed = ReadAuditActivitySource.StartPurge();
        var failed = ReadAuditActivitySource.StartPurge();
        var blank = ReadAuditActivitySource.StartPurge();
        completed.ShouldNotBeNull();
        failed.ShouldNotBeNull();
        blank.ShouldNotBeNull();

        ReadAuditActivitySource.Complete(completed);
        ReadAuditActivitySource.Failed(failed, "read_audit.failed");
        ReadAuditActivitySource.Failed(blank, " ");

        completed.Status.ShouldBe(ActivityStatusCode.Ok);
        failed.Status.ShouldBe(ActivityStatusCode.Error);
        failed.GetTagItem(ReadAuditActivitySource.TagErrorCode).ShouldBe("read_audit.failed");
        blank.Status.ShouldBe(ActivityStatusCode.Error);
        blank.GetTagItem(ReadAuditActivitySource.TagErrorCode).ShouldBeNull();
    }
}
