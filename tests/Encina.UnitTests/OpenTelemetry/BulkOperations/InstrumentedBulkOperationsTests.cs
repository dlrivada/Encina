using Encina.DomainModeling;
using Encina.DomainModeling.Diagnostics;
using Encina.Testing;
using LanguageExt;
using Shouldly;

namespace Encina.UnitTests.OpenTelemetry.BulkOperations;

/// <summary>
/// Unit tests for <see cref="InstrumentedBulkOperations{TEntity}"/>.
/// </summary>
[Collection("ActivityListenerIsolation")]
public sealed class InstrumentedBulkOperationsTests
{
    private sealed class TestEntity
    {
        public Guid Id { get; init; }
    }

    private sealed class StubBulkOperations : IBulkOperations<TestEntity>
    {
        public Either<EncinaError, int>? IntResult { get; set; }
        public Either<EncinaError, IReadOnlyList<TestEntity>>? ReadResult { get; set; }
        public int CallCount { get; private set; }

        public Task<Either<EncinaError, int>> BulkInsertAsync(IEnumerable<TestEntity> entities, BulkConfig? config = null, CancellationToken ct = default) { CallCount++; return Task.FromResult(IntResult!.Value); }
        public Task<Either<EncinaError, int>> BulkUpdateAsync(IEnumerable<TestEntity> entities, BulkConfig? config = null, CancellationToken ct = default) { CallCount++; return Task.FromResult(IntResult!.Value); }
        public Task<Either<EncinaError, int>> BulkDeleteAsync(IEnumerable<TestEntity> entities, CancellationToken ct = default) { CallCount++; return Task.FromResult(IntResult!.Value); }
        public Task<Either<EncinaError, int>> BulkMergeAsync(IEnumerable<TestEntity> entities, BulkConfig? config = null, CancellationToken ct = default) { CallCount++; return Task.FromResult(IntResult!.Value); }
        public Task<Either<EncinaError, IReadOnlyList<TestEntity>>> BulkReadAsync(IEnumerable<object> ids, CancellationToken ct = default) { CallCount++; return Task.FromResult(ReadResult!.Value); }
    }

    [Fact]
    public async Task BulkInsertAsync_DelegatesToInner()
    {
        var inner = new StubBulkOperations { IntResult = 1 };
        var sut = new InstrumentedBulkOperations<TestEntity>(inner, "TestProvider");

        var result = await sut.BulkInsertAsync(new[] { new TestEntity() });

        result.ShouldBeSuccess().ShouldBe(1);
        inner.CallCount.ShouldBe(1);
    }

    [Fact]
    public async Task BulkUpdateAsync_DelegatesToInner()
    {
        var inner = new StubBulkOperations { IntResult = 1 };
        var sut = new InstrumentedBulkOperations<TestEntity>(inner, "TestProvider");

        var result = await sut.BulkUpdateAsync(new[] { new TestEntity() });

        result.ShouldBeSuccess().ShouldBe(1);
    }

    [Fact]
    public async Task BulkDeleteAsync_DelegatesToInner()
    {
        var inner = new StubBulkOperations { IntResult = 1 };
        var sut = new InstrumentedBulkOperations<TestEntity>(inner, "TestProvider");

        var result = await sut.BulkDeleteAsync(new[] { new TestEntity() });

        result.ShouldBeSuccess().ShouldBe(1);
    }

    [Fact]
    public async Task BulkMergeAsync_DelegatesToInner()
    {
        var inner = new StubBulkOperations { IntResult = 1 };
        var sut = new InstrumentedBulkOperations<TestEntity>(inner, "TestProvider");

        var result = await sut.BulkMergeAsync(new[] { new TestEntity() });

        result.ShouldBeSuccess().ShouldBe(1);
    }

    [Fact]
    public async Task BulkReadAsync_DelegatesToInner()
    {
        var entities = new List<TestEntity> { new() };
        var inner = new StubBulkOperations { ReadResult = Either<EncinaError, IReadOnlyList<TestEntity>>.Right(entities) };
        var sut = new InstrumentedBulkOperations<TestEntity>(inner, "TestProvider");

        var result = await sut.BulkReadAsync(new object[] { Guid.NewGuid() });

        result.ShouldBeSuccess().Count.ShouldBe(1);
    }

    [Fact]
    public async Task BulkInsertAsync_WhenInnerFails_ReturnsError()
    {
        var inner = new StubBulkOperations { IntResult = Either<EncinaError, int>.Left(EncinaError.New("failed")) };
        var sut = new InstrumentedBulkOperations<TestEntity>(inner, "TestProvider");

        var result = await sut.BulkInsertAsync(new[] { new TestEntity() });

        result.ShouldBeError();
    }

    [Fact]
    public async Task BulkInsertAsync_WhenInnerFails_StatusIsErrorCodeNeverMessage()
    {
        using var capture = new ActivityStatusCapture();
        var secret = "SECRET-" + Guid.NewGuid().ToString("N");
        var error = EncinaErrors.Create("test.bulk_failure", "row " + secret);
        var inner = new StubBulkOperations { IntResult = Either<EncinaError, int>.Left(error) };
        var sut = new InstrumentedBulkOperations<TestEntity>(inner, "TestProvider");

        await sut.BulkInsertAsync(new[] { new TestEntity() });

        capture.ShouldHaveErrorStatus("test.bulk_failure", secret);
    }

    public static TheoryData<string, string, int> Operations() => new()
    {
        { "BulkInsert", "insert", 4 },
        { "BulkUpdate", "update", 4 },
        { "BulkDelete", "delete", 4 },
        { "BulkMerge", "merge", 4 },
        { "BulkRead", "read", 2 }
    };

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task Operation_StartsSpanWithOperationEntityTypeProviderAndRows(
        string call, string expectedOperation, int expectedRows)
    {
        var stopped = new List<System.Diagnostics.Activity>();
        using var listener = new System.Diagnostics.ActivityListener
        {
            ShouldListenTo = source => source.Name == "Encina.BulkOperations",
            Sample = (ref System.Diagnostics.ActivityCreationOptions<System.Diagnostics.ActivityContext> _) =>
                System.Diagnostics.ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = stopped.Add
        };
        System.Diagnostics.ActivitySource.AddActivityListener(listener);
        IReadOnlyList<TestEntity> two = [new TestEntity(), new TestEntity()];
        var inner = new StubBulkOperations
        {
            IntResult = 4,
            ReadResult = Either<EncinaError, IReadOnlyList<TestEntity>>.Right(two)
        };
        var sut = new InstrumentedBulkOperations<TestEntity>(inner, "test-provider");
        TestEntity[] entities = [new TestEntity()];

        Task invocation = call switch
        {
            "BulkInsert" => sut.BulkInsertAsync(entities),
            "BulkUpdate" => sut.BulkUpdateAsync(entities),
            "BulkDelete" => sut.BulkDeleteAsync(entities),
            "BulkMerge" => sut.BulkMergeAsync(entities),
            _ => sut.BulkReadAsync([Guid.NewGuid()])
        };
        await invocation;

        var span = stopped.ShouldHaveSingleItem();
        span.OperationName.ShouldBe($"encina.bulk.{expectedOperation}");
        span.GetTagItem("bulk.operation").ShouldBe(expectedOperation);
        span.GetTagItem("bulk.entity_type").ShouldBe(nameof(TestEntity));
        span.GetTagItem("bulk.provider").ShouldBe("test-provider");
        span.GetTagItem("bulk.rows_affected").ShouldBe(expectedRows);
        span.Status.ShouldBe(System.Diagnostics.ActivityStatusCode.Ok);
    }

    [Fact]
    public async Task RepositoryInstrumentationWrap_ReturnsDecoratorThatStartsTheSpan()
    {
        var stopped = new List<System.Diagnostics.Activity>();
        using var listener = new System.Diagnostics.ActivityListener
        {
            ShouldListenTo = source => source.Name == "Encina.BulkOperations",
            Sample = (ref System.Diagnostics.ActivityCreationOptions<System.Diagnostics.ActivityContext> _) =>
                System.Diagnostics.ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = stopped.Add
        };
        System.Diagnostics.ActivitySource.AddActivityListener(listener);
        var inner = new StubBulkOperations { IntResult = 4 };

        var sut = RepositoryInstrumentation.Wrap<TestEntity>(inner, "wrapped-provider");
        await sut.BulkInsertAsync([new TestEntity()]);

        sut.ShouldNotBeSameAs(inner);
        stopped.ShouldHaveSingleItem().GetTagItem("bulk.provider").ShouldBe("wrapped-provider");
    }

    [Fact]
    public async Task Operation_WithoutListener_StillForwardsToInner()
    {
        var inner = new StubBulkOperations { IntResult = 4 };
        var sut = new InstrumentedBulkOperations<TestEntity>(inner, "test-provider");

        var result = await sut.BulkInsertAsync([new TestEntity()]);

        result.ShouldBeSuccess().ShouldBe(4);
        inner.CallCount.ShouldBe(1);
    }
}
