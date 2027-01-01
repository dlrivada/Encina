using Encina.DomainModeling;
using Encina.DomainModeling.Diagnostics;
using Encina.Testing;
using LanguageExt;
using Shouldly;

namespace Encina.UnitTests.OpenTelemetry.Repository;

/// <summary>
/// Unit tests for <see cref="InstrumentedFunctionalRepository{TEntity, TId}"/>.
/// </summary>
[Collection("ActivityListenerIsolation")]
public sealed class InstrumentedFunctionalRepositoryTests
{
    private sealed class TestEntity
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = string.Empty;
    }

    /// <summary>
    /// Stub implementation for IFunctionalRepository since NSubstitute cannot proxy
    /// the contravariant TId generic parameter.
    /// </summary>
    private sealed class StubFunctionalRepository : IFunctionalRepository<TestEntity, Guid>
    {
        public Either<EncinaError, TestEntity>? GetByIdResult { get; set; }
        public Either<EncinaError, IReadOnlyList<TestEntity>>? ListResult { get; set; }
        public Either<EncinaError, TestEntity>? AddResult { get; set; }
        public Either<EncinaError, TestEntity>? UpdateResult { get; set; }
        public Either<EncinaError, Unit>? DeleteResult { get; set; }
        public Either<EncinaError, int>? CountResult { get; set; }
        public Either<EncinaError, bool>? AnyResult { get; set; }
        public Either<EncinaError, IReadOnlyList<TestEntity>>? AddRangeResult { get; set; }
        public Either<EncinaError, Unit>? UpdateRangeResult { get; set; }
        public Either<EncinaError, int>? DeleteRangeResult { get; set; }
        public Either<EncinaError, PagedResult<TestEntity>>? PagedResult { get; set; }
        public Either<EncinaError, Unit>? UpdateImmutableResult { get; set; }
        public int CallCount { get; private set; }

        public Task<Either<EncinaError, TestEntity>> GetByIdAsync(Guid id, CancellationToken ct = default) { CallCount++; return Task.FromResult(GetByIdResult!.Value); }
        public Task<Either<EncinaError, IReadOnlyList<TestEntity>>> ListAsync(CancellationToken ct = default) { CallCount++; return Task.FromResult(ListResult!.Value); }
        public Task<Either<EncinaError, IReadOnlyList<TestEntity>>> ListAsync(Specification<TestEntity> spec, CancellationToken ct = default) { CallCount++; return Task.FromResult(ListResult!.Value); }
        public Task<Either<EncinaError, TestEntity>> FirstOrDefaultAsync(Specification<TestEntity> spec, CancellationToken ct = default) { CallCount++; return Task.FromResult(GetByIdResult!.Value); }
        public Task<Either<EncinaError, int>> CountAsync(CancellationToken ct = default) { CallCount++; return Task.FromResult(CountResult!.Value); }
        public Task<Either<EncinaError, int>> CountAsync(Specification<TestEntity> spec, CancellationToken ct = default) { CallCount++; return Task.FromResult(CountResult!.Value); }
        public Task<Either<EncinaError, bool>> AnyAsync(Specification<TestEntity> spec, CancellationToken ct = default) { CallCount++; return Task.FromResult(AnyResult!.Value); }
        public Task<Either<EncinaError, bool>> AnyAsync(CancellationToken ct = default) { CallCount++; return Task.FromResult(AnyResult!.Value); }
        public Task<Either<EncinaError, PagedResult<TestEntity>>> GetPagedAsync(PaginationOptions pagination, CancellationToken ct = default) { CallCount++; return Task.FromResult(PagedResult!.Value); }
        public Task<Either<EncinaError, PagedResult<TestEntity>>> GetPagedAsync(Specification<TestEntity> spec, PaginationOptions pagination, CancellationToken ct = default) { CallCount++; return Task.FromResult(PagedResult!.Value); }
        public Task<Either<EncinaError, PagedResult<TestEntity>>> GetPagedAsync(IPagedSpecification<TestEntity> spec, CancellationToken ct = default) { CallCount++; return Task.FromResult(PagedResult!.Value); }
        public Task<Either<EncinaError, TestEntity>> AddAsync(TestEntity entity, CancellationToken ct = default) { CallCount++; return Task.FromResult(AddResult!.Value); }
        public Task<Either<EncinaError, TestEntity>> UpdateAsync(TestEntity entity, CancellationToken ct = default) { CallCount++; return Task.FromResult(UpdateResult!.Value); }
        public Task<Either<EncinaError, Unit>> DeleteAsync(Guid id, CancellationToken ct = default) { CallCount++; return Task.FromResult(DeleteResult!.Value); }
        public Task<Either<EncinaError, Unit>> DeleteAsync(TestEntity entity, CancellationToken ct = default) { CallCount++; return Task.FromResult(DeleteResult!.Value); }
        public Task<Either<EncinaError, IReadOnlyList<TestEntity>>> AddRangeAsync(IEnumerable<TestEntity> entities, CancellationToken ct = default) { CallCount++; return Task.FromResult(AddRangeResult!.Value); }
        public Task<Either<EncinaError, Unit>> UpdateRangeAsync(IEnumerable<TestEntity> entities, CancellationToken ct = default) { CallCount++; return Task.FromResult(UpdateRangeResult!.Value); }
        public Task<Either<EncinaError, int>> DeleteRangeAsync(Specification<TestEntity> spec, CancellationToken ct = default) { CallCount++; return Task.FromResult(DeleteRangeResult!.Value); }
        public Task<Either<EncinaError, Unit>> UpdateImmutableAsync(TestEntity modified, CancellationToken ct = default) { CallCount++; return Task.FromResult(UpdateImmutableResult!.Value); }
    }

    [Fact]
    public async Task GetByIdAsync_DelegatesToInner()
    {
        var entity = new TestEntity { Id = Guid.NewGuid() };
        var inner = new StubFunctionalRepository { GetByIdResult = entity };
        var sut = new InstrumentedFunctionalRepository<TestEntity, Guid>(inner, "Test");

        var result = await sut.GetByIdAsync(entity.Id);

        result.ShouldBeSuccess().ShouldBe(entity);
        inner.CallCount.ShouldBe(1);
    }

    [Fact]
    public async Task ListAsync_DelegatesToInner()
    {
        var entities = new List<TestEntity> { new() };
        var inner = new StubFunctionalRepository { ListResult = Either<EncinaError, IReadOnlyList<TestEntity>>.Right(entities) };
        var sut = new InstrumentedFunctionalRepository<TestEntity, Guid>(inner, "Test");

        var result = await sut.ListAsync();

        result.ShouldBeSuccess().Count.ShouldBe(1);
    }

    [Fact]
    public async Task AddAsync_DelegatesToInner()
    {
        var entity = new TestEntity { Id = Guid.NewGuid() };
        var inner = new StubFunctionalRepository { AddResult = entity };
        var sut = new InstrumentedFunctionalRepository<TestEntity, Guid>(inner, "Test");

        var result = await sut.AddAsync(entity);

        result.ShouldBeSuccess().ShouldBe(entity);
    }

    [Fact]
    public async Task CountAsync_DelegatesToInner()
    {
        var inner = new StubFunctionalRepository { CountResult = 5 };
        var sut = new InstrumentedFunctionalRepository<TestEntity, Guid>(inner, "Test");

        var result = await sut.CountAsync();

        result.ShouldBeSuccess().ShouldBe(5);
    }

    [Fact]
    public async Task AnyAsync_DelegatesToInner()
    {
        var inner = new StubFunctionalRepository { AnyResult = true };
        var sut = new InstrumentedFunctionalRepository<TestEntity, Guid>(inner, "Test");

        var result = await sut.AnyAsync();

        result.ShouldBeSuccess().ShouldBeTrue();
    }

    [Fact]
    public async Task DeleteAsync_DelegatesToInner()
    {
        var inner = new StubFunctionalRepository { DeleteResult = Unit.Default };
        var sut = new InstrumentedFunctionalRepository<TestEntity, Guid>(inner, "Test");

        var result = await sut.DeleteAsync(Guid.NewGuid());

        result.ShouldBeSuccess();
    }

    [Fact]
    public async Task GetByIdAsync_WhenInnerFails_ReturnsError()
    {
        var error = EncinaError.New("not found");
        var inner = new StubFunctionalRepository { GetByIdResult = Either<EncinaError, TestEntity>.Left(error) };
        var sut = new InstrumentedFunctionalRepository<TestEntity, Guid>(inner, "Test");

        var result = await sut.GetByIdAsync(Guid.NewGuid());

        result.ShouldBeError();
    }

    [Fact]
    public async Task GetByIdAsync_WhenInnerFails_StatusIsErrorCodeNeverMessage()
    {
        using var capture = new ActivityStatusCapture();
        var secret = "SECRET-" + Guid.NewGuid().ToString("N");
        var error = EncinaErrors.Create("test.repo_failure", "row " + secret);
        var inner = new StubFunctionalRepository { GetByIdResult = Either<EncinaError, TestEntity>.Left(error) };
        var sut = new InstrumentedFunctionalRepository<TestEntity, Guid>(inner, "Test");

        await sut.GetByIdAsync(Guid.NewGuid());

        capture.ShouldHaveErrorStatus("test.repo_failure", secret);
    }

    private sealed class AllSpecification : Specification<TestEntity>
    {
        public override System.Linq.Expressions.Expression<Func<TestEntity, bool>> ToExpression() => _ => true;
    }

    private sealed class PagedSpec : IPagedSpecification<TestEntity>
    {
        public PaginationOptions Pagination { get; } = new(1, 20);

        public System.Linq.Expressions.Expression<Func<TestEntity, bool>> ToExpression() => _ => true;

        public Func<TestEntity, bool> ToFunc() => _ => true;

        public bool IsSatisfiedBy(TestEntity entity) => true;
    }

    private static StubFunctionalRepository CreateSucceedingInner()
    {
        var entity = new TestEntity { Id = Guid.NewGuid(), Name = "patient-secret-name" };
        IReadOnlyList<TestEntity> two = [entity, new TestEntity()];
        return new StubFunctionalRepository
        {
            GetByIdResult = entity,
            ListResult = Either<EncinaError, IReadOnlyList<TestEntity>>.Right(two),
            AddResult = entity,
            UpdateResult = entity,
            DeleteResult = Unit.Default,
            CountResult = 5,
            AnyResult = true,
            AddRangeResult = Either<EncinaError, IReadOnlyList<TestEntity>>.Right(two),
            UpdateRangeResult = Unit.Default,
            DeleteRangeResult = 3,
            PagedResult = new PagedResult<TestEntity>(two, 1, 20, 2),
            UpdateImmutableResult = Unit.Default
        };
    }

    public static TheoryData<string, string, int?> Operations() => new()
    {
        { nameof(IFunctionalRepository<TestEntity, Guid>.GetByIdAsync), "get_by_id", 1 },
        { "List", "list", 2 },
        { "ListSpec", "list", 2 },
        { "FirstOrDefault", "first_or_default", 1 },
        { "Count", "count", 5 },
        { "CountSpec", "count", 5 },
        { "AnySpec", "any", null },
        { "Any", "any", null },
        { "GetPaged", "get_paged", 2 },
        { "GetPagedSpec", "get_paged", 2 },
        { "GetPagedPagedSpec", "get_paged", 2 },
        { "Add", "add", null },
        { "Update", "update", null },
        { "DeleteById", "delete", null },
        { "DeleteEntity", "delete", null },
        { "AddRange", "add_range", 2 },
        { "UpdateRange", "update_range", null },
        { "DeleteRange", "delete_range", 3 },
        { "UpdateImmutable", "update_immutable", null }
    };

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task Operation_StartsSpanWithOperationEntityTypeProviderAndResultCount(
        string call, string expectedOperation, int? expectedCount)
    {
        var stopped = new List<System.Diagnostics.Activity>();
        using var listener = new System.Diagnostics.ActivityListener
        {
            ShouldListenTo = source => source.Name == "Encina.Repository",
            Sample = (ref System.Diagnostics.ActivityCreationOptions<System.Diagnostics.ActivityContext> _) =>
                System.Diagnostics.ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = stopped.Add
        };
        System.Diagnostics.ActivitySource.AddActivityListener(listener);
        var inner = CreateSucceedingInner();
        var sut = new InstrumentedFunctionalRepository<TestEntity, Guid>(inner, "test-provider");
        var entity = new TestEntity { Id = Guid.NewGuid(), Name = "patient-secret-name" };
        var spec = new AllSpecification();
        var paging = new PaginationOptions(1, 20);

        Task invocation = call switch
        {
            nameof(IFunctionalRepository<TestEntity, Guid>.GetByIdAsync) => sut.GetByIdAsync(entity.Id),
            "List" => sut.ListAsync(),
            "ListSpec" => sut.ListAsync(spec),
            "FirstOrDefault" => sut.FirstOrDefaultAsync(spec),
            "Count" => sut.CountAsync(),
            "CountSpec" => sut.CountAsync(spec),
            "AnySpec" => sut.AnyAsync(spec),
            "Any" => sut.AnyAsync(),
            "GetPaged" => sut.GetPagedAsync(paging),
            "GetPagedSpec" => sut.GetPagedAsync(spec, paging),
            "GetPagedPagedSpec" => sut.GetPagedAsync(new PagedSpec()),
            "Add" => sut.AddAsync(entity),
            "Update" => sut.UpdateAsync(entity),
            "DeleteById" => sut.DeleteAsync(entity.Id),
            "DeleteEntity" => sut.DeleteAsync(entity),
            "AddRange" => sut.AddRangeAsync([entity]),
            "UpdateRange" => sut.UpdateRangeAsync([entity]),
            "DeleteRange" => sut.DeleteRangeAsync(spec),
            _ => sut.UpdateImmutableAsync(entity)
        };
        await invocation;

        var span = stopped.ShouldHaveSingleItem();
        span.OperationName.ShouldBe($"encina.repository.{expectedOperation}");
        span.GetTagItem("repository.operation").ShouldBe(expectedOperation);
        span.GetTagItem("repository.entity_type").ShouldBe(nameof(TestEntity));
        span.GetTagItem("repository.provider").ShouldBe("test-provider");
        span.GetTagItem("repository.result_count").ShouldBe((object?)expectedCount);
        span.Status.ShouldBe(System.Diagnostics.ActivityStatusCode.Ok);
        span.TagObjects.Any(t => t.Value?.ToString()?.Contains("patient-secret-name") == true).ShouldBeFalse();
    }

    [Fact]
    public async Task RepositoryInstrumentationWrap_ReturnsDecoratorThatStartsTheSpan()
    {
        var stopped = new List<System.Diagnostics.Activity>();
        using var listener = new System.Diagnostics.ActivityListener
        {
            ShouldListenTo = source => source.Name == "Encina.Repository",
            Sample = (ref System.Diagnostics.ActivityCreationOptions<System.Diagnostics.ActivityContext> _) =>
                System.Diagnostics.ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = stopped.Add
        };
        System.Diagnostics.ActivitySource.AddActivityListener(listener);
        var inner = CreateSucceedingInner();

        var sut = RepositoryInstrumentation.Wrap<TestEntity, Guid>(inner, "wrapped-provider");
        await sut.CountAsync();

        sut.ShouldNotBeSameAs(inner);
        stopped.ShouldHaveSingleItem().GetTagItem("repository.provider").ShouldBe("wrapped-provider");
    }

    [Fact]
    public async Task Operation_WithoutListener_StartsNoSpanAndStillForwards()
    {
        var inner = CreateSucceedingInner();
        var sut = new InstrumentedFunctionalRepository<TestEntity, Guid>(inner, "test-provider");

        var result = await sut.CountAsync();

        result.ShouldBeSuccess().ShouldBe(5);
        inner.CallCount.ShouldBe(1);
    }
}
