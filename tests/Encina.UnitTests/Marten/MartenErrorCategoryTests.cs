using System.Diagnostics.CodeAnalysis;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Marten.Snapshots;
using Encina.UnitTests.Marten.Snapshots;
using JasperFx.Events;
using LanguageExt;
using Marten;
using Marten.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using Xunit;
using static LanguageExt.Prelude;
using ForeignEvent = Encina.UnitTests.Marten.MartenAggregateRepositoryTests.ForeignEvent;
using ManagerEvent = Encina.UnitTests.Marten.Projections.MartenProjectionManagerTests.TestCreatedEvent;
using ManagerProjection = Encina.UnitTests.Marten.Projections.MartenProjectionManagerTests.TestProjection;
using ManagerReadModel = Encina.UnitTests.Marten.Projections.MartenProjectionManagerTests.TestReadModel;
using PlainAggregate = Encina.UnitTests.Marten.MartenAggregateRepositoryTests.TestAggregate;
using SnapshotAggregate = Encina.UnitTests.Marten.Snapshots.SnapshotAwareAggregateRepositoryTests.TestSnapshotAggregate;
using TestReadModel = Encina.UnitTests.Marten.Projections.MartenReadModelRepositoryTests.TestReadModel;

namespace Encina.UnitTests.Marten;

/// <summary>
/// Runs the producers of every categorized <c>EncinaErrors.Create</c> / <c>FromException</c> call of
/// <c>Encina.Marten</c> and reads the declared category and the HTTP status back (#4734, ADR-062, part (a) of
/// #3735). One row per producer path; the signatures and messages are unchanged by the slice.
/// </summary>
[Trait("Category", "Unit")]
[SuppressMessage("Reliability", "CA2012:Use ValueTasks correctly", Justification = "Mock setup pattern for NSubstitute")]
public sealed class MartenErrorCategoryTests
{
    private sealed record Row(string Name, Func<Task<EncinaError>> Produce, string Code, ErrorCategory Category, int Status);

    private static Row R(string name, Func<Task<EncinaError>> produce, string code, ErrorCategory category, int status) =>
        new(name, produce, code, category, status);

    private static EncinaError Err<T>(Either<EncinaError, T> result) =>
        result.Match(
            Right: _ => throw new InvalidOperationException("Expected Left"),
            Left: error => error);

    private static readonly InvalidOperationException Boom = new("boom");

    // ---- Encina.Marten aggregate repository -------------------------------------------------------------

    private static (IDocumentSession Session, MartenAggregateRepository<PlainAggregate> Sut) PlainRepository()
    {
        var session = Substitute.For<IDocumentSession>();
        session.DocumentStore.Returns(Substitute.For<IDocumentStore>());
        var options = Options.Create(new EncinaMartenOptions
        {
            Metadata = { CorrelationIdEnabled = false, CausationIdEnabled = false, HeadersEnabled = false }
        });
        var sut = new MartenAggregateRepository<PlainAggregate>(
            session, Substitute.For<IRequestContext>(), NullLogger<MartenAggregateRepository<PlainAggregate>>.Instance, options);
        return (session, sut);
    }

    private static PlainAggregate PlainWithEvent()
    {
        var aggregate = new PlainAggregate();
        aggregate.DoSomething();
        return aggregate;
    }

    private static IReadOnlyList<IEvent> ForeignStream(Guid id) =>
        [new Event<ForeignEvent>(new ForeignEvent()) { Version = 1, StreamId = id }];

    private static IEnumerable<Row> AggregateRepositoryRows()
    {
        yield return R("Marten.Load.NotFound", async () =>
        {
            var (session, sut) = PlainRepository();
            var id = Guid.NewGuid();
            session.Events.FetchStreamAsync(id, version: 0, timestamp: null, fromVersion: 0, token: Arg.Any<CancellationToken>())
                .Returns(System.Array.Empty<IEvent>());
            return Err(await sut.LoadAsync(id));
        }, MartenErrorCodes.AggregateNotFound, ErrorCategory.NotFound, 404);

        yield return R("Marten.Load.Failed", async () =>
        {
            var (session, sut) = PlainRepository();
            var id = Guid.NewGuid();
            session.Events.FetchStreamAsync(id, version: 0, timestamp: null, fromVersion: 0, token: Arg.Any<CancellationToken>())
                .ThrowsAsync(Boom);
            return Err(await sut.LoadAsync(id));
        }, MartenErrorCodes.LoadFailed, ErrorCategory.Internal, 500);

        yield return R("Marten.LoadVersion.NotFound", async () =>
        {
            var (session, sut) = PlainRepository();
            var id = Guid.NewGuid();
            session.Events.FetchStreamAsync(id, version: 2, timestamp: null, fromVersion: 0, token: Arg.Any<CancellationToken>())
                .Returns(System.Array.Empty<IEvent>());
            return Err(await sut.LoadAsync(id, 2));
        }, MartenErrorCodes.AggregateNotFound, ErrorCategory.NotFound, 404);

        yield return R("Marten.LoadVersion.Failed", async () =>
        {
            var (session, sut) = PlainRepository();
            var id = Guid.NewGuid();
            session.Events.FetchStreamAsync(id, version: 3, timestamp: null, fromVersion: 0, token: Arg.Any<CancellationToken>())
                .ThrowsAsync(Boom);
            return Err(await sut.LoadAsync(id, 3));
        }, MartenErrorCodes.LoadFailed, ErrorCategory.Internal, 500);

        yield return R("Marten.Load.StreamOfAnotherAggregateType", async () =>
        {
            var (session, sut) = PlainRepository();
            var id = Guid.NewGuid();
            session.Events.FetchStreamAsync(id, version: 0, timestamp: null, fromVersion: 0, token: Arg.Any<CancellationToken>())
                .Returns(ForeignStream(id));
            return Err(await sut.LoadAsync(id));
        }, MartenErrorCodes.AggregateNotFound, ErrorCategory.NotFound, 404);

        yield return R("Marten.Save.ConcurrencyConflict", async () =>
        {
            var (session, sut) = PlainRepository();
            session.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new ConcurrencyTestException("conflict"));
            return Err(await sut.SaveAsync(PlainWithEvent()));
        }, MartenErrorCodes.ConcurrencyConflict, ErrorCategory.Conflict, 409);

        yield return R("Marten.Save.Failed", async () =>
        {
            var (session, sut) = PlainRepository();
            session.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(Boom);
            return Err(await sut.SaveAsync(PlainWithEvent()));
        }, MartenErrorCodes.SaveFailed, ErrorCategory.Internal, 500);

        yield return R("Marten.Create.NoEvents", async () =>
        {
            var (_, sut) = PlainRepository();
            return Err(await sut.CreateAsync(new PlainAggregate { Id = Guid.NewGuid() }));
        }, MartenErrorCodes.NoEventsToCreate, ErrorCategory.Internal, 500);

        yield return R("Marten.Create.StreamAlreadyExists", async () =>
        {
            var (session, sut) = PlainRepository();
            session.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new ExistingStreamTestException("already exists"));
            return Err(await sut.CreateAsync(PlainWithEvent()));
        }, MartenErrorCodes.StreamAlreadyExists, ErrorCategory.AlreadyExists, 409);

        yield return R("Marten.Create.Failed", async () =>
        {
            var (session, sut) = PlainRepository();
            session.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(Boom);
            return Err(await sut.CreateAsync(PlainWithEvent()));
        }, MartenErrorCodes.CreateFailed, ErrorCategory.Internal, 500);
    }

    // ---- Snapshot-aware aggregate repository ------------------------------------------------------------

    private static (IDocumentSession Session, ISnapshotStore<SnapshotAggregate> Snapshots, SnapshotAwareAggregateRepository<SnapshotAggregate> Sut) SnapshotRepository()
    {
        var session = Substitute.For<IDocumentSession>();
        var snapshots = Substitute.For<ISnapshotStore<SnapshotAggregate>>();
        var martenOptions = new EncinaMartenOptions
        {
            Metadata = { CorrelationIdEnabled = false, CausationIdEnabled = false, HeadersEnabled = false }
        };
        martenOptions.Snapshots.Enabled = true;
        martenOptions.Snapshots.AsyncSnapshotCreation = false;
        var sut = new SnapshotAwareAggregateRepository<SnapshotAggregate>(
            session, snapshots, Substitute.For<IRequestContext>(),
            NullLogger<SnapshotAwareAggregateRepository<SnapshotAggregate>>.Instance, Options.Create(martenOptions));
        return (session, snapshots, sut);
    }

    private static SnapshotAggregate SnapshotWithEvent()
    {
        var aggregate = new SnapshotAggregate();
        aggregate.DoSomething();
        return aggregate;
    }

    private static IEnumerable<Row> SnapshotAwareRepositoryRows()
    {
        yield return R("SnapshotAware.Load.Failed", async () =>
        {
            var (_, snapshots, sut) = SnapshotRepository();
            var id = Guid.NewGuid();
            snapshots.GetLatestAsync(id, Arg.Any<CancellationToken>()).ThrowsAsync(Boom);
            return Err(await sut.LoadAsync(id));
        }, MartenErrorCodes.LoadFailed, ErrorCategory.Internal, 500);

        yield return R("SnapshotAware.LoadVersion.Failed", async () =>
        {
            var (_, snapshots, sut) = SnapshotRepository();
            var id = Guid.NewGuid();
            snapshots.GetAtVersionAsync(id, 5, Arg.Any<CancellationToken>()).ThrowsAsync(Boom);
            return Err(await sut.LoadAsync(id, 5));
        }, MartenErrorCodes.LoadFailed, ErrorCategory.Internal, 500);

        yield return R("SnapshotAware.Load.NotFound", async () =>
        {
            var (session, snapshots, sut) = SnapshotRepository();
            var id = Guid.NewGuid();
            snapshots.GetLatestAsync(id, Arg.Any<CancellationToken>())
                .Returns(Right<EncinaError, Option<Snapshot<SnapshotAggregate>>>(None));
            session.Events.FetchStreamAsync(id, version: 0, timestamp: null, fromVersion: 0, token: Arg.Any<CancellationToken>())
                .Returns(Task.FromResult<IReadOnlyList<IEvent>>(System.Array.Empty<IEvent>()));
            return Err(await sut.LoadAsync(id));
        }, MartenErrorCodes.AggregateNotFound, ErrorCategory.NotFound, 404);

        yield return R("SnapshotAware.Load.StreamOfAnotherAggregateType", async () =>
        {
            var (session, snapshots, sut) = SnapshotRepository();
            var id = Guid.NewGuid();
            snapshots.GetLatestAsync(id, Arg.Any<CancellationToken>())
                .Returns(Right<EncinaError, Option<Snapshot<SnapshotAggregate>>>(None));
            session.Events.FetchStreamAsync(id, version: 0, timestamp: null, fromVersion: 0, token: Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(ForeignStream(id)));
            return Err(await sut.LoadAsync(id));
        }, MartenErrorCodes.AggregateNotFound, ErrorCategory.NotFound, 404);

        yield return R("SnapshotAware.Save.ConcurrencyConflict", async () =>
        {
            var (session, _, sut) = SnapshotRepository();
            session.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new ConcurrencyTestException("conflict"));
            return Err(await sut.SaveAsync(SnapshotWithEvent()));
        }, MartenErrorCodes.ConcurrencyConflict, ErrorCategory.Conflict, 409);

        yield return R("SnapshotAware.Save.Failed", async () =>
        {
            var (session, _, sut) = SnapshotRepository();
            session.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(Boom);
            return Err(await sut.SaveAsync(SnapshotWithEvent()));
        }, MartenErrorCodes.SaveFailed, ErrorCategory.Internal, 500);

        yield return R("SnapshotAware.Create.NoEvents", async () =>
        {
            var (_, _, sut) = SnapshotRepository();
            return Err(await sut.CreateAsync(new SnapshotAggregate { Id = Guid.NewGuid() }));
        }, MartenErrorCodes.NoEventsToCreate, ErrorCategory.Internal, 500);

        yield return R("SnapshotAware.Create.StreamAlreadyExists", async () =>
        {
            var (session, _, sut) = SnapshotRepository();
            session.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new ExistingStreamTestException("already exists"));
            return Err(await sut.CreateAsync(SnapshotWithEvent()));
        }, MartenErrorCodes.StreamAlreadyExists, ErrorCategory.AlreadyExists, 409);

        yield return R("SnapshotAware.Create.Failed", async () =>
        {
            var (session, _, sut) = SnapshotRepository();
            session.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(Boom);
            return Err(await sut.CreateAsync(SnapshotWithEvent()));
        }, MartenErrorCodes.CreateFailed, ErrorCategory.Internal, 500);
    }

    // ---- Event metadata query ---------------------------------------------------------------------------

    private static (IDocumentStore Store, MartenEventMetadataQuery Sut) MetadataQuery()
    {
        var store = Substitute.For<IDocumentStore>();
        return (store, new MartenEventMetadataQuery(store, NullLogger<MartenEventMetadataQuery>.Instance));
    }

    private static IEnumerable<Row> EventMetadataQueryRows()
    {
        yield return R("Query.Correlation.Blank", async () =>
            Err(await MetadataQuery().Sut.GetEventsByCorrelationIdAsync(" ")),
            MartenErrorCodes.InvalidQuery, ErrorCategory.Validation, 400);

        yield return R("Query.Causation.Blank", async () =>
            Err(await MetadataQuery().Sut.GetEventsByCausationIdAsync(" ")),
            MartenErrorCodes.InvalidQuery, ErrorCategory.Validation, 400);

        yield return R("Query.CausalChain.EmptyEventId", async () =>
            Err(await MetadataQuery().Sut.GetCausalChainAsync(Guid.Empty)),
            MartenErrorCodes.InvalidQuery, ErrorCategory.Validation, 400);

        yield return R("Query.CausalChain.MaxDepthOutOfRange", async () =>
            Err(await MetadataQuery().Sut.GetCausalChainAsync(Guid.NewGuid(), maxDepth: 0)),
            MartenErrorCodes.InvalidQuery, ErrorCategory.Validation, 400);

        yield return R("Query.EventById.EmptyEventId", async () =>
            Err(await MetadataQuery().Sut.GetEventByIdAsync(Guid.Empty)),
            MartenErrorCodes.InvalidQuery, ErrorCategory.Validation, 400);

        yield return R("Query.EventById.NotFound", () =>
            Task.FromResult(Err(MartenEventMetadataQuery.ToEventResult(null, Guid.NewGuid()))),
            MartenErrorCodes.EventNotFound, ErrorCategory.NotFound, 404);

        yield return R("Query.Correlation.StoreFails", async () =>
        {
            var (store, sut) = MetadataQuery();
            store.QuerySession().Throws(Boom);
            return Err(await sut.GetEventsByCorrelationIdAsync("corr"));
        }, MartenErrorCodes.QueryFailed, ErrorCategory.Internal, 500);

        yield return R("Query.Causation.StoreFails", async () =>
        {
            var (store, sut) = MetadataQuery();
            store.QuerySession().Throws(Boom);
            return Err(await sut.GetEventsByCausationIdAsync("cause"));
        }, MartenErrorCodes.QueryFailed, ErrorCategory.Internal, 500);

        yield return R("Query.CausalChain.StoreFails", async () =>
        {
            var (store, sut) = MetadataQuery();
            store.QuerySession().Throws(Boom);
            return Err(await sut.GetCausalChainAsync(Guid.NewGuid()));
        }, MartenErrorCodes.QueryFailed, ErrorCategory.Internal, 500);

        yield return R("Query.EventById.StoreFails", async () =>
        {
            var (store, sut) = MetadataQuery();
            store.QuerySession().Throws(Boom);
            return Err(await sut.GetEventByIdAsync(Guid.NewGuid()));
        }, MartenErrorCodes.QueryFailed, ErrorCategory.Internal, 500);
    }

    // ---- Projections ------------------------------------------------------------------------------------

    private static MartenReadModelRepository<TestReadModel> ReadModels(IDocumentSession session) =>
        new(session, NullLogger<MartenReadModelRepository<TestReadModel>>.Instance);

    private static IEnumerable<Row> ReadModelRepositoryRows()
    {
        yield return R("ReadModel.GetById.NotFound", async () =>
        {
            var session = Substitute.For<IDocumentSession>();
            var id = Guid.NewGuid();
            session.LoadAsync<TestReadModel>(id, Arg.Any<CancellationToken>()).Returns((TestReadModel?)null);
            return Err(await ReadModels(session).GetByIdAsync(id));
        }, ProjectionErrorCodes.ReadModelNotFound, ErrorCategory.NotFound, 404);

        yield return R("ReadModel.GetById.Failed", async () =>
        {
            var session = Substitute.For<IDocumentSession>();
            var id = Guid.NewGuid();
            session.LoadAsync<TestReadModel>(id, Arg.Any<CancellationToken>()).ThrowsAsync(Boom);
            return Err(await ReadModels(session).GetByIdAsync(id));
        }, ProjectionErrorCodes.QueryFailed, ErrorCategory.Internal, 500);

        yield return R("ReadModel.GetByIds.Failed", async () =>
        {
            var session = Substitute.For<IDocumentSession>();
            session.LoadManyAsync<TestReadModel>(Arg.Any<CancellationToken>(), Arg.Any<Guid[]>()).ThrowsAsync(Boom);
            return Err(await ReadModels(session).GetByIdsAsync([Guid.NewGuid()]));
        }, ProjectionErrorCodes.QueryFailed, ErrorCategory.Internal, 500);

        yield return R("ReadModel.Query.Failed", async () =>
        {
            var session = Substitute.For<IDocumentSession>();
            session.Query<TestReadModel>().Throws(Boom);
            return Err(await ReadModels(session).QueryAsync(q => q));
        }, ProjectionErrorCodes.QueryFailed, ErrorCategory.Internal, 500);

        yield return R("ReadModel.Store.Failed", async () =>
        {
            var session = Substitute.For<IDocumentSession>();
            session.When(s => s.Store(Arg.Any<TestReadModel>())).Do(_ => throw Boom);
            return Err(await ReadModels(session).StoreAsync(new TestReadModel { Id = Guid.NewGuid() }));
        }, ProjectionErrorCodes.StoreFailed, ErrorCategory.Internal, 500);

        yield return R("ReadModel.StoreMany.Failed", async () =>
        {
            var session = Substitute.For<IDocumentSession>();
            session.When(s => s.Store<TestReadModel>(Arg.Any<TestReadModel[]>())).Do(_ => throw Boom);
            return Err(await ReadModels(session).StoreManyAsync([new TestReadModel { Id = Guid.NewGuid() }]));
        }, ProjectionErrorCodes.StoreFailed, ErrorCategory.Internal, 500);

        yield return R("ReadModel.Delete.Failed", async () =>
        {
            var session = Substitute.For<IDocumentSession>();
            var id = Guid.NewGuid();
            session.When(s => s.Delete<TestReadModel>(id)).Do(_ => throw Boom);
            return Err(await ReadModels(session).DeleteAsync(id));
        }, ProjectionErrorCodes.DeleteFailed, ErrorCategory.Internal, 500);

        yield return R("ReadModel.DeleteAll.Failed", async () =>
        {
            var session = Substitute.For<IDocumentSession>();
            session.Query<TestReadModel>().Throws(Boom);
            return Err(await ReadModels(session).DeleteAllAsync());
        }, ProjectionErrorCodes.DeleteFailed, ErrorCategory.Internal, 500);

        yield return R("ReadModel.Exists.Failed", async () =>
        {
            var session = Substitute.For<IDocumentSession>();
            session.Query<TestReadModel>().Throws(Boom);
            return Err(await ReadModels(session).ExistsAsync(Guid.NewGuid()));
        }, ProjectionErrorCodes.QueryFailed, ErrorCategory.Internal, 500);

        yield return R("ReadModel.Count.Failed", async () =>
        {
            var session = Substitute.For<IDocumentSession>();
            session.Query<TestReadModel>().Throws(Boom);
            return Err(await ReadModels(session).CountAsync());
        }, ProjectionErrorCodes.QueryFailed, ErrorCategory.Internal, 500);

        yield return R("ReadModel.CountWithPredicate.Failed", async () =>
        {
            var session = Substitute.For<IDocumentSession>();
            session.Query<TestReadModel>().Throws(Boom);
            return Err(await ReadModels(session).CountAsync(q => q.Where(r => r.Name == "x")));
        }, ProjectionErrorCodes.QueryFailed, ErrorCategory.Internal, 500);
    }

    private static (IDocumentStore Store, ProjectionRegistry Registry, MartenProjectionManager Sut) ProjectionManager(bool registered)
    {
        var store = Substitute.For<IDocumentStore>();
        var registry = new ProjectionRegistry();
        if (registered)
        {
            registry.Register<ManagerProjection, ManagerReadModel>();
        }

        var sut = new MartenProjectionManager(
            store, Substitute.For<IServiceProvider>(), NullLogger<MartenProjectionManager>.Instance, registry);
        return (store, registry, sut);
    }

    private static IEnumerable<Row> ProjectionManagerRows()
    {
        yield return R("Manager.Rebuild.NotRegistered", async () =>
            Err(await ProjectionManager(registered: false).Sut.RebuildAsync<ManagerReadModel>()),
            ProjectionErrorCodes.NotRegistered, ErrorCategory.Internal, 500);

        yield return R("Manager.Status.NotRegistered", async () =>
            Err(await ProjectionManager(registered: false).Sut.GetStatusAsync<ManagerReadModel>()),
            ProjectionErrorCodes.NotRegistered, ErrorCategory.Internal, 500);

        yield return R("Manager.Start.NotRegistered", async () =>
            Err(await ProjectionManager(registered: false).Sut.StartAsync<ManagerReadModel>()),
            ProjectionErrorCodes.NotRegistered, ErrorCategory.Internal, 500);

        yield return R("Manager.Stop.NotRegistered", async () =>
            Err(await ProjectionManager(registered: false).Sut.StopAsync<ManagerReadModel>()),
            ProjectionErrorCodes.NotRegistered, ErrorCategory.Internal, 500);

        yield return R("Manager.Pause.NotRegistered", async () =>
            Err(await ProjectionManager(registered: false).Sut.PauseAsync<ManagerReadModel>()),
            ProjectionErrorCodes.NotRegistered, ErrorCategory.Internal, 500);

        yield return R("Manager.Resume.NotRegistered", async () =>
            Err(await ProjectionManager(registered: false).Sut.ResumeAsync<ManagerReadModel>()),
            ProjectionErrorCodes.NotRegistered, ErrorCategory.Internal, 500);

        yield return R("Manager.Status.NotAvailable", async () =>
        {
            // Registered after the manager initialized its statuses: the status table has no entry for it
            var (_, registry, sut) = ProjectionManager(registered: false);
            registry.Register<ManagerProjection, ManagerReadModel>();
            return Err(await sut.GetStatusAsync<ManagerReadModel>());
        }, ProjectionErrorCodes.StatusFailed, ErrorCategory.Internal, 500);

        yield return R("Manager.Rebuild.Failed", async () =>
        {
            var (store, _, sut) = ProjectionManager(registered: true);
            store.LightweightSession().Throws(Boom);
            return Err(await sut.RebuildAsync<ManagerReadModel>());
        }, ProjectionErrorCodes.RebuildFailed, ErrorCategory.Internal, 500);

        yield return R("Manager.Rebuild.Cancelled", async () =>
        {
            var (store, _, sut) = ProjectionManager(registered: true);
            store.LightweightSession().Throws(new OperationCanceledException());
            return Err(await sut.RebuildAsync<ManagerReadModel>());
        }, ProjectionErrorCodes.Cancelled, ErrorCategory.Cancelled, 499);

        // A cancelled batch that still reports events: ProcessSingleBatchAsync cannot produce it today (#2159)
        yield return R("Manager.Rebuild.BatchCancelled", async () =>
            Err(await RunBatches(
                ProjectionManager(registered: true).Sut,
                new RebuildOptions(),
                [],
                CancellationToken.None,
                new MartenProjectionManager.BatchResult(1, 1, true))),
            ProjectionErrorCodes.Cancelled, ErrorCategory.Cancelled, 499);
    }

    // Runs the rebuild loop over scripted batches, recording the position each batch was asked from
    private static Task<Either<EncinaError, long>> RunBatches(
        MartenProjectionManager sut,
        RebuildOptions options,
        List<long> positions,
        CancellationToken cancellationToken,
        params MartenProjectionManager.BatchResult[] batches)
    {
        var queue = new Queue<MartenProjectionManager.BatchResult>(batches);
        return sut.ProcessEventBatchesAsync(
            "projection",
            options,
            totalEvents: 4,
            position =>
            {
                positions.Add(position);
                return Task.FromResult(queue.Dequeue());
            },
            cancellationToken);
    }

    [Fact]
    public async Task RebuildLoop_ProcessesBatchesUntilAnEmptyOne()
    {
        var positions = new List<long>();
        var progress = new List<(int Percent, long Events)>();
        var options = new RebuildOptions { OnProgress = (percent, events) => progress.Add((percent, events)) };

        var result = await RunBatches(
            ProjectionManager(registered: true).Sut,
            options,
            positions,
            CancellationToken.None,
            new MartenProjectionManager.BatchResult(2, 2, false),
            new MartenProjectionManager.BatchResult(2, 4, false),
            MartenProjectionManager.BatchResult.Empty);

        result.Match(Right: processed => processed, Left: _ => -1L).ShouldBe(4);
        positions.ShouldBe([0L, 2L, 4L]);
        progress.ShouldBe([(50, 2L), (100, 4L)]);
    }

    [Fact]
    public async Task RebuildLoop_StopsAtTheEndPosition()
    {
        var positions = new List<long>();

        var result = await RunBatches(
            ProjectionManager(registered: true).Sut,
            new RebuildOptions { StartPosition = 5, EndPosition = 7 },
            positions,
            CancellationToken.None,
            new MartenProjectionManager.BatchResult(2, 7, false));

        result.Match(Right: processed => processed, Left: _ => -1L).ShouldBe(2);
        positions.ShouldBe([5L]);
    }

    [Fact]
    public async Task RebuildLoop_CancelledToken_ProcessesNoBatch()
    {
        // The outcome returned here is the subject of #2159 and is deliberately not asserted
        var positions = new List<long>();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await RunBatches(
            ProjectionManager(registered: true).Sut, new RebuildOptions(), positions, cancellation.Token);

        positions.ShouldBeEmpty();
    }

    [Fact]
    public void ToEventResult_ExistingEvent_ReturnsItsMetadata()
    {
        var eventData = new Event<ForeignEvent>(new ForeignEvent()) { Id = Guid.NewGuid(), Version = 3 };

        var result = MartenEventMetadataQuery.ToEventResult(eventData, eventData.Id);

        result.Match(Right: found => (found.Id, found.Version), Left: _ => (Guid.Empty, 0L))
            .ShouldBe((eventData.Id, 3L));
    }

    private static IEnumerable<Row> InlineProjectionRows()
    {
        yield return R("Relay.Dispatch.Failed", async () =>
        {
            var session = Substitute.For<IDocumentSession>();
            var streamId = Guid.NewGuid();
            session.Events
                .FetchStreamAsync(streamId, Arg.Any<long>(), Arg.Any<DateTimeOffset?>(), Arg.Any<long>(), Arg.Any<CancellationToken>())
                .ThrowsAsync(Boom);
            var relay = new InlineProjectionRelay(
                session,
                Substitute.For<IInlineProjectionDispatcher>(),
                new ProjectionOptions { ThrowOnProjectionError = true },
                NullLogger.Instance);
            return Err(await relay.ProjectAsync("Agg", streamId, 0, CancellationToken.None));
        }, ProjectionErrorCodes.ApplyFailed, ErrorCategory.Internal, 500);

        yield return R("Dispatcher.Apply.Failed", async () =>
        {
            // The substitute service provider resolves no projection, so GetRequiredService throws
            var registry = new ProjectionRegistry();
            registry.Register<ManagerProjection, ManagerReadModel>();
            var dispatcher = new MartenInlineProjectionDispatcher(
                Substitute.For<IDocumentSession>(),
                Substitute.For<IServiceProvider>(),
                NullLogger<MartenInlineProjectionDispatcher>.Instance,
                registry);
            return Err(await dispatcher.DispatchAsync(new ManagerEvent("n"), new ProjectionContext()));
        }, ProjectionErrorCodes.ApplyFailed, ErrorCategory.Internal, 500);
    }

    // ---- Snapshot store ---------------------------------------------------------------------------------

    private static MartenSnapshotStore<SnapshotAggregate> SnapshotStore(IDocumentSession session) =>
        new(session, NullLogger<MartenSnapshotStore<SnapshotAggregate>>.Instance);

    private static IDocumentSession FailingQuerySession()
    {
        var session = Substitute.For<IDocumentSession>();
        session.Query<SnapshotEnvelope<SnapshotAggregate>>().Throws(Boom);
        return session;
    }

    private static IEnumerable<Row> SnapshotStoreRows()
    {
        yield return R("SnapshotStore.GetLatest.Failed", async () =>
            Err(await SnapshotStore(FailingQuerySession()).GetLatestAsync(Guid.NewGuid())),
            SnapshotErrorCodes.LoadFailed, ErrorCategory.Internal, 500);

        yield return R("SnapshotStore.GetAtVersion.Failed", async () =>
            Err(await SnapshotStore(FailingQuerySession()).GetAtVersionAsync(Guid.NewGuid(), 3)),
            SnapshotErrorCodes.LoadFailed, ErrorCategory.Internal, 500);

        yield return R("SnapshotStore.Save.Failed", async () =>
        {
            var session = Substitute.For<IDocumentSession>();
            session.When(s => s.Store(Arg.Any<SnapshotEnvelope<SnapshotAggregate>>())).Do(_ => throw Boom);
            var aggregate = new SnapshotAggregate { Id = Guid.NewGuid(), Version = 10 };
            var snapshot = new Snapshot<SnapshotAggregate>(aggregate.Id, 10, aggregate, DateTime.UtcNow);
            return Err(await SnapshotStore(session).SaveAsync(snapshot));
        }, SnapshotErrorCodes.SaveFailed, ErrorCategory.Internal, 500);

        yield return R("SnapshotStore.Prune.Failed", async () =>
            Err(await SnapshotStore(FailingQuerySession()).PruneAsync(Guid.NewGuid(), 3)),
            SnapshotErrorCodes.PruneFailed, ErrorCategory.Internal, 500);

        yield return R("SnapshotStore.DeleteAll.Failed", async () =>
            Err(await SnapshotStore(FailingQuerySession()).DeleteAllAsync(Guid.NewGuid())),
            SnapshotErrorCodes.DeleteFailed, ErrorCategory.Internal, 500);

        yield return R("SnapshotStore.Exists.Failed", async () =>
            Err(await SnapshotStore(FailingQuerySession()).ExistsAsync(Guid.NewGuid())),
            SnapshotErrorCodes.LoadFailed, ErrorCategory.Internal, 500);

        yield return R("SnapshotStore.Count.Failed", async () =>
            Err(await SnapshotStore(FailingQuerySession()).CountAsync(Guid.NewGuid())),
            SnapshotErrorCodes.LoadFailed, ErrorCategory.Internal, 500);
    }

    // ---- Event publishing behavior ----------------------------------------------------------------------

    private static IEnumerable<Row> EventPublishingRows()
    {
        yield return R("EventPublishing.PublishFailed", async () =>
        {
            var session = Substitute.For<IDocumentSession>();
            var listeners = new List<IDocumentSessionListener>();
            session.Listeners.Returns(listeners);
            var encina = Substitute.For<IEncina>();
            encina.Publish(Arg.Any<INotification>(), Arg.Any<CancellationToken>())
                .Returns(new ValueTask<Either<EncinaError, Unit>>(
                    Left<EncinaError, Unit>(EncinaErrors.Create("test.publish", "publish failed"))));
            var sut = new EventPublishingPipelineBehavior<PublishingCommand, PublishingResponse>(
                session,
                encina,
                NullLogger<EventPublishingPipelineBehavior<PublishingCommand, PublishingResponse>>.Instance,
                Options.Create(new EncinaMartenOptions()));

            RequestHandlerCallback<PublishingResponse> next = async () =>
            {
                var commit = Substitute.For<IChangeSet>();
                commit.GetEvents().Returns([(IEvent)new Event<object>(new PublishingNotification("n"))]);
                await listeners.Single().AfterCommitAsync(session, commit, CancellationToken.None);
                return Right<EncinaError, PublishingResponse>(new PublishingResponse());
            };

            return Err(await sut.Handle(
                new PublishingCommand(), Substitute.For<IRequestContext>(), next, CancellationToken.None));
        }, MartenErrorCodes.PublishEventsFailed, ErrorCategory.Internal, 500);
    }

    private static IEnumerable<Row> Rows() =>
        AggregateRepositoryRows()
            .Concat(SnapshotAwareRepositoryRows())
            .Concat(EventMetadataQueryRows())
            .Concat(ReadModelRepositoryRows())
            .Concat(ProjectionManagerRows())
            .Concat(InlineProjectionRows())
            .Concat(SnapshotStoreRows())
            .Concat(EventPublishingRows());

    [Fact]
    public async Task EveryProducer_DeclaresTheDecidedCodeCategoryAndStatus()
    {
        var mismatches = new List<string>();

        foreach (var row in Rows())
        {
            var error = await row.Produce();
            var code = error.GetCode().IfNone("<none>");
            var category = error.GetCategory();
            var status = ErrorCategoryHttp.GetStatusCode(error);

            if (code != row.Code || category != row.Category || status != row.Status)
            {
                mismatches.Add($"{row.Name}: code {code} category {category} status {status}, expected {row.Code} {row.Category} {row.Status}");
            }
        }

        mismatches.ShouldBeEmpty(string.Join(Environment.NewLine, mismatches));
    }

    public sealed record PublishingCommand : ICommand<PublishingResponse>;

    public sealed record PublishingResponse;

    public sealed record PublishingNotification(string Message) : INotification;

    private sealed class ConcurrencyTestException(string message) : Exception(message);

    private sealed class ExistingStreamTestException(string message) : Exception(message);
}
