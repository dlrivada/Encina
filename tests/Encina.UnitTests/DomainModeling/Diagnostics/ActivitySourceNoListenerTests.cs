using System.Diagnostics;
using Encina.DomainModeling.Diagnostics;

namespace Encina.UnitTests.DomainModeling.Diagnostics;

/// <summary>
/// Drives the DomainModeling activity sources with and without a listener. Without a listener every Start
/// method returns <c>null</c> (zero cost); with a listener scoped to the source name each one creates a span
/// that carries its name and tags. The collection serializes the tests that add or rely on the absence of
/// listeners on these static sources.
/// </summary>
[Collection("ActivityListenerIsolation")]
[Trait("Category", "Unit")]
public sealed class ActivitySourceNoListenerTests
{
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
    public void Audit_WithoutListener_StartMethodsReturnNull()
    {
        AuditActivitySource.StartRecordAudit("Order", "created").ShouldBeNull();
        AuditActivitySource.StartQueryAudit("all").ShouldBeNull();
    }

    [Fact]
    public void Audit_WithListener_StartMethodsCreateSpansWithTheirTags()
    {
        using var listener = Listen(AuditActivitySource.SourceName);

        using var record = AuditActivitySource.StartRecordAudit("Order", "created");
        using var query = AuditActivitySource.StartQueryAudit("by_entity");

        record.ShouldNotBeNull();
        record.OperationName.ShouldBe("encina.audit.record");
        record.GetTagItem("audit.entity_type").ShouldBe("Order");
        record.GetTagItem("audit.action").ShouldBe("created");
        query.ShouldNotBeNull();
        query.OperationName.ShouldBe("encina.audit.query");
        query.GetTagItem("audit.query_type").ShouldBe("by_entity");
    }

    [Fact]
    public void BulkOperations_WithoutListener_StartReturnsNullAndCompleteIsANoOp()
    {
        var activity = BulkOperationsActivitySource.StartBulkOperation("insert", "Order", "efcore");

        activity.ShouldBeNull();
        Should.NotThrow(() => BulkOperationsActivitySource.Failed(activity, "bulk.failed"));
    }

    [Fact]
    public void BulkOperations_WithListener_StartCreatesASpanNamedAfterTheOperation()
    {
        using var listener = Listen(BulkOperationsActivitySource.SourceName);

        using var activity = BulkOperationsActivitySource.StartBulkOperation("merge", "Order", "dapper");

        activity.ShouldNotBeNull();
        activity.OperationName.ShouldBe("encina.bulk.merge");
        activity.GetTagItem("bulk.operation").ShouldBe("merge");
        activity.GetTagItem("bulk.entity_type").ShouldBe("Order");
        activity.GetTagItem("bulk.provider").ShouldBe("dapper");
    }

    [Fact]
    public void Repository_WithoutListener_StartReturnsNullAndFailedIsANoOp()
    {
        var activity = RepositoryActivitySource.StartOperation("find", "Order", "ado");

        activity.ShouldBeNull();
        Should.NotThrow(() => RepositoryActivitySource.Failed(activity, "repo.failed"));
    }

    [Fact]
    public void Repository_WithListener_CompleteRecordsTheResultCountOnlyWhenGiven()
    {
        using var listener = Listen(RepositoryActivitySource.SourceName);
        var counted = RepositoryActivitySource.StartOperation("find", "Order", "ado");
        var uncounted = RepositoryActivitySource.StartOperation("add", "Order", "ado");
        counted.ShouldNotBeNull();
        uncounted.ShouldNotBeNull();

        RepositoryActivitySource.Complete(counted, 7);
        RepositoryActivitySource.Complete(uncounted);

        counted.OperationName.ShouldBe("encina.repository.find");
        counted.GetTagItem("repository.result_count").ShouldBe(7);
        uncounted.GetTagItem("repository.result_count").ShouldBeNull();
    }

    [Fact]
    public void Failed_WithBlankErrorCode_SetsTheErrorStatusButNoErrorCodeTag()
    {
        using var listener = Listen(RepositoryActivitySource.SourceName);
        var activity = RepositoryActivitySource.StartOperation("find", "Order", "ado");
        activity.ShouldNotBeNull();

        RepositoryActivitySource.Failed(activity, " ");

        activity.Status.ShouldBe(ActivityStatusCode.Error);
        activity.GetTagItem("error.code").ShouldBeNull();
    }

    [Fact]
    public void UnitOfWork_WithoutListener_StartMethodsReturnNull()
    {
        UnitOfWorkActivitySource.StartSaveChanges().ShouldBeNull();
        UnitOfWorkActivitySource.StartTransaction().ShouldBeNull();
    }

    [Fact]
    public void UnitOfWork_WithListener_FailedOnATransactionRecordsTheCode()
    {
        using var listener = Listen(UnitOfWorkActivitySource.SourceName);
        var transaction = UnitOfWorkActivitySource.StartTransaction();
        transaction.ShouldNotBeNull();

        UnitOfWorkActivitySource.Failed(transaction, "uow.rollback");

        transaction.OperationName.ShouldBe("encina.uow.transaction");
        transaction.Status.ShouldBe(ActivityStatusCode.Error);
        transaction.GetTagItem("error.code").ShouldBe("uow.rollback");
    }
}
