using Encina.Marten;
using Encina.Marten.Projections;
using Marten;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.GuardTests.Marten.Projections;

public class ProjectionGuardTests
{
    #region ProjectionRegistry

    [Fact]
    public void ProjectionRegistry_Register_NullProjectionType_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new ProjectionRegistry().Register(null!, typeof(object)));

    [Fact]
    public void ProjectionRegistry_Register_NullReadModelType_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new ProjectionRegistry().Register(typeof(object), null!));

    [Fact]
    public void ProjectionRegistry_GetProjectionsForEvent_NullType_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new ProjectionRegistry().GetProjectionsForEvent(null!));

    [Fact]
    public void ProjectionRegistry_GetProjectionForReadModel_NullType_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new ProjectionRegistry().GetProjectionForReadModel(null!));

    #endregion

    #region MartenInlineProjectionDispatcher

    [Fact]
    public void MartenInlineProjectionDispatcher_NullSession_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new MartenInlineProjectionDispatcher(
                null!, Substitute.For<IServiceProvider>(),
                NullLogger<MartenInlineProjectionDispatcher>.Instance, new ProjectionRegistry()));

    [Fact]
    public void MartenInlineProjectionDispatcher_NullServiceProvider_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new MartenInlineProjectionDispatcher(
                Substitute.For<IDocumentSession>(), null!,
                NullLogger<MartenInlineProjectionDispatcher>.Instance, new ProjectionRegistry()));

    [Fact]
    public void MartenInlineProjectionDispatcher_NullLogger_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new MartenInlineProjectionDispatcher(
                Substitute.For<IDocumentSession>(), Substitute.For<IServiceProvider>(),
                null!, new ProjectionRegistry()));

    [Fact]
    public void MartenInlineProjectionDispatcher_NullRegistry_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new MartenInlineProjectionDispatcher(
                Substitute.For<IDocumentSession>(), Substitute.For<IServiceProvider>(),
                NullLogger<MartenInlineProjectionDispatcher>.Instance, null!));

    [Fact]
    public async Task MartenInlineProjectionDispatcher_DispatchAsync_NullEvent_Throws()
    {
        var dispatcher = new MartenInlineProjectionDispatcher(
            Substitute.For<IDocumentSession>(), Substitute.For<IServiceProvider>(),
            NullLogger<MartenInlineProjectionDispatcher>.Instance, new ProjectionRegistry());
        await Should.ThrowAsync<ArgumentNullException>(async () =>
            await dispatcher.DispatchAsync(null!, new ProjectionContext()));
    }

    [Fact]
    public async Task MartenInlineProjectionDispatcher_DispatchAsync_NullContext_Throws()
    {
        var dispatcher = new MartenInlineProjectionDispatcher(
            Substitute.For<IDocumentSession>(), Substitute.For<IServiceProvider>(),
            NullLogger<MartenInlineProjectionDispatcher>.Instance, new ProjectionRegistry());
        await Should.ThrowAsync<ArgumentNullException>(async () =>
            await dispatcher.DispatchAsync(new object(), null!));
    }

    [Fact]
    public async Task MartenInlineProjectionDispatcher_DispatchManyAsync_NullEvents_Throws()
    {
        var dispatcher = new MartenInlineProjectionDispatcher(
            Substitute.For<IDocumentSession>(), Substitute.For<IServiceProvider>(),
            NullLogger<MartenInlineProjectionDispatcher>.Instance, new ProjectionRegistry());
        await Should.ThrowAsync<ArgumentNullException>(async () =>
            await dispatcher.DispatchManyAsync(null!));
    }

    #endregion

    #region InlineProjectionRelay

    [Fact]
    public void InlineProjectionRelay_NullSession_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new InlineProjectionRelay(null!, null, new ProjectionOptions(), NullLogger.Instance))
            .ParamName.ShouldBe("session");

    [Fact]
    public void InlineProjectionRelay_NullOptions_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new InlineProjectionRelay(Substitute.For<IDocumentSession>(), null, null!, NullLogger.Instance))
            .ParamName.ShouldBe("options");

    [Fact]
    public void InlineProjectionRelay_NullLogger_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new InlineProjectionRelay(Substitute.For<IDocumentSession>(), null, new ProjectionOptions(), null!))
            .ParamName.ShouldBe("logger");

    [Fact]
    public async Task InlineProjectionRelay_ProjectAsync_NullAggregateType_Throws()
    {
        var relay = new InlineProjectionRelay(
            Substitute.For<IDocumentSession>(), null, new ProjectionOptions(), NullLogger.Instance);

        var exception = await Should.ThrowAsync<ArgumentNullException>(async () =>
            await relay.ProjectAsync(null!, Guid.NewGuid(), 0, CancellationToken.None));

        exception.ParamName.ShouldBe("aggregateType");
    }

    [Fact]
    public async Task InlineProjectionRelay_ProjectAsync_NullDispatcher_ReturnsRight()
    {
        var relay = new InlineProjectionRelay(
            Substitute.For<IDocumentSession>(), dispatcher: null, new ProjectionOptions(), NullLogger.Instance);

        var result = await relay.ProjectAsync("Order", Guid.NewGuid(), 0, CancellationToken.None);

        relay.IsActive.ShouldBeFalse();
        result.IsRight.ShouldBeTrue();
    }

    #endregion

    #region MartenProjectionManager

    [Fact]
    public void MartenProjectionManager_NullStore_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new MartenProjectionManager(
                null!, Substitute.For<IServiceProvider>(),
                NullLogger<MartenProjectionManager>.Instance, new ProjectionRegistry()));

    [Fact]
    public void MartenProjectionManager_NullServiceProvider_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new MartenProjectionManager(
                Substitute.For<IDocumentStore>(), null!,
                NullLogger<MartenProjectionManager>.Instance, new ProjectionRegistry()));

    [Fact]
    public void MartenProjectionManager_NullLogger_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new MartenProjectionManager(
                Substitute.For<IDocumentStore>(), Substitute.For<IServiceProvider>(),
                null!, new ProjectionRegistry()));

    [Fact]
    public void MartenProjectionManager_NullRegistry_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new MartenProjectionManager(
                Substitute.For<IDocumentStore>(), Substitute.For<IServiceProvider>(),
                NullLogger<MartenProjectionManager>.Instance, null!));

    [Fact]
    public async Task MartenProjectionManager_NullTimeProvider_StartAndStopRegisteredProjection_ReturnsRight()
    {
        var registry = new ProjectionRegistry();
        registry.Register<TestProjection, TestReadModel>();
        var manager = new MartenProjectionManager(
            Substitute.For<IDocumentStore>(), Substitute.For<IServiceProvider>(),
            NullLogger<MartenProjectionManager>.Instance, registry, timeProvider: null);

        var started = await manager.StartAsync<TestReadModel>();
        var stopped = await manager.StopAsync<TestReadModel>();

        started.IsRight.ShouldBeTrue();
        stopped.IsRight.ShouldBeTrue();
    }

    #endregion

    #region MartenEventMetadataQuery

    [Fact]
    public async Task MartenEventMetadataQuery_GetEventsByCorrelationIdAsync_NullOptions_PassesGuardsAndReportsStoreFailure()
    {
        var store = Substitute.For<IDocumentStore>();
        store.QuerySession().Returns(_ => throw new InvalidOperationException("store unavailable"));
        var query = new MartenEventMetadataQuery(store, NullLogger<MartenEventMetadataQuery>.Instance);

        var result = await query.GetEventsByCorrelationIdAsync("correlation", options: null);

        var error = result.Match(Right: _ => throw new InvalidOperationException("Expected Left"), Left: e => e);
        error.GetCode().IfNone(string.Empty).ShouldBe(MartenErrorCodes.QueryFailed);
    }

    #endregion

    #region MartenReadModelRepository

    [Fact]
    public void MartenReadModelRepository_NullSession_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new MartenReadModelRepository<TestReadModel>(
                null!, NullLogger<MartenReadModelRepository<TestReadModel>>.Instance));

    [Fact]
    public void MartenReadModelRepository_NullLogger_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new MartenReadModelRepository<TestReadModel>(
                Substitute.For<IDocumentSession>(), null!));

    [Fact]
    public async Task MartenReadModelRepository_GetByIdAsync_UnknownId_ReturnsNotFound()
    {
        var session = Substitute.For<IDocumentSession>();
        session.LoadAsync<TestReadModel>(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((TestReadModel?)null);
        var repo = new MartenReadModelRepository<TestReadModel>(
            session, NullLogger<MartenReadModelRepository<TestReadModel>>.Instance);

        var result = await repo.GetByIdAsync(Guid.NewGuid());

        var error = result.Match(Right: _ => throw new InvalidOperationException("Expected Left"), Left: e => e);
        error.GetCategory().ShouldBe(ErrorCategory.NotFound);
        ErrorCategoryHttp.GetStatusCode(error).ShouldBe(404);
    }

    [Fact]
    public async Task MartenReadModelRepository_GetByIdsAsync_NullIds_Throws()
    {
        var repo = new MartenReadModelRepository<TestReadModel>(
            Substitute.For<IDocumentSession>(), NullLogger<MartenReadModelRepository<TestReadModel>>.Instance);
        await Should.ThrowAsync<ArgumentNullException>(async () =>
            await repo.GetByIdsAsync(null!));
    }

    [Fact]
    public async Task MartenReadModelRepository_QueryAsync_NullPredicate_Throws()
    {
        var repo = new MartenReadModelRepository<TestReadModel>(
            Substitute.For<IDocumentSession>(), NullLogger<MartenReadModelRepository<TestReadModel>>.Instance);
        await Should.ThrowAsync<ArgumentNullException>(async () =>
            await repo.QueryAsync(null!));
    }

    [Fact]
    public async Task MartenReadModelRepository_StoreAsync_NullReadModel_Throws()
    {
        var repo = new MartenReadModelRepository<TestReadModel>(
            Substitute.For<IDocumentSession>(), NullLogger<MartenReadModelRepository<TestReadModel>>.Instance);
        await Should.ThrowAsync<ArgumentNullException>(async () =>
            await repo.StoreAsync(null!));
    }

    [Fact]
    public async Task MartenReadModelRepository_StoreManyAsync_NullModels_Throws()
    {
        var repo = new MartenReadModelRepository<TestReadModel>(
            Substitute.For<IDocumentSession>(), NullLogger<MartenReadModelRepository<TestReadModel>>.Instance);
        await Should.ThrowAsync<ArgumentNullException>(async () =>
            await repo.StoreManyAsync(null!));
    }

    [Fact]
    public async Task MartenReadModelRepository_CountAsync_NullPredicate_Throws()
    {
        var repo = new MartenReadModelRepository<TestReadModel>(
            Substitute.For<IDocumentSession>(), NullLogger<MartenReadModelRepository<TestReadModel>>.Instance);
        await Should.ThrowAsync<ArgumentNullException>(async () =>
            await repo.CountAsync(null!));
    }

    #endregion

    public class TestReadModel : global::Encina.Marten.Projections.IReadModel
    {
        public Guid Id { get; set; }
    }

    private sealed class TestProjection : global::Encina.Marten.Projections.IProjection<TestReadModel>
    {
        public string ProjectionName => "guard-projection";
    }
}
