using Encina.IntegrationTests.Infrastructure.Marten.Fixtures;
using Encina.Marten;
using Encina.Marten.Projections;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Encina.IntegrationTests.Infrastructure.Marten.Projections;

/// <summary>
/// Regression tests for issue #1906: <see cref="MartenProjectionManager"/> rebuilds read models from
/// the event store of a real PostgreSQL database.
/// </summary>
/// <remarks>
/// A rebuild reads every event of the store, so each test uses its own schema.
/// </remarks>
[Collection(MartenCollection.Name)]
[Trait("Category", "Integration")]
[Trait("Database", "PostgreSQL")]
public sealed class MartenProjectionRebuildIntegrationTests : IAsyncLifetime
{
    private readonly MartenFixture _fixture;
    private DocumentStore? _store;
    private ServiceProvider? _provider;

    public MartenProjectionRebuildIntegrationTests(MartenFixture fixture)
    {
        _fixture = fixture;
    }

    public ValueTask InitializeAsync()
    {
        Assert.SkipUnless(_fixture.IsAvailable, "Marten PostgreSQL container not available");

        var schema = $"rebuild_{Guid.NewGuid():N}";
        _store = DocumentStore.For(options =>
        {
            options.Connection(_fixture.ConnectionString);
            options.DatabaseSchemaName = schema;
            options.Events.DatabaseSchemaName = schema;
        });
        _provider = new ServiceCollection().AddSingleton<RebuildLedgerProjection>().BuildServiceProvider();

        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (_provider is not null)
        {
            await _provider.DisposeAsync();
        }

        _store?.Dispose();
    }

    private MartenProjectionManager CreateManager()
    {
        var registry = new ProjectionRegistry();
        registry.Register<RebuildLedgerProjection, RebuildLedgerReadModel>();

        return new MartenProjectionManager(_store!, _provider!, NullLogger<MartenProjectionManager>.Instance, registry);
    }

    private async Task AppendAsync(Guid streamId, params object[] events)
    {
        await using var session = _store!.LightweightSession();
        session.Events.StartStream(streamId, events);
        await session.SaveChangesAsync();
    }

    private async Task<RebuildLedgerReadModel?> LoadAsync(Guid id)
    {
        await using var session = _store!.QuerySession();
        return await session.LoadAsync<RebuildLedgerReadModel>(id);
    }

    private static async Task<long> RebuildShouldSucceedAsync(IProjectionManager manager, RebuildOptions options)
    {
        var result = await manager.RebuildAsync<RebuildLedgerReadModel>(options);

        result.IsRight.ShouldBeTrue($"RebuildAsync should succeed: {result}");

        var status = (await manager.GetStatusAsync<RebuildLedgerReadModel>())
            .Match(static s => s, static _ => throw new InvalidOperationException("Expected Right"));
        status.State.ShouldBe(ProjectionState.Stopped);

        return result.Match(static n => n, static _ => throw new InvalidOperationException("Expected Right"));
    }

    // Batch size 1 saves after every event; 100 puts every event of a stream in one unit of work
    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task RebuildAsync_StreamsWithHandledEvents_WritesTheReadModels(int batchSize)
    {
        var open = Guid.NewGuid();
        var closed = Guid.NewGuid();
        await AppendAsync(
            open,
            new RebuildLedgerOpened("Ada"),
            new RebuildLedgerCredited(10m),
            new RebuildLedgerNoted("not handled"),
            new RebuildLedgerCredited(15m));
        await AppendAsync(closed, new RebuildLedgerOpened("Bob"), new RebuildLedgerClosed(), new RebuildLedgerCredited(1m));

        var processed = await RebuildShouldSucceedAsync(
            CreateManager(),
            new RebuildOptions { BatchSize = batchSize, DeleteExisting = false });

        processed.ShouldBe(7);
        var ledger = await LoadAsync(open);
        ledger.ShouldNotBeNull();
        ledger.Owner.ShouldBe("Ada");
        ledger.Balance.ShouldBe(25m);
        ledger.Credits.ShouldBe(2);
        (await LoadAsync(closed)).ShouldBeNull();
    }

    [Fact]
    public async Task RebuildAsync_StreamReopenedInOneBatch_KeepsTheLastCreatedRow()
    {
        var streamId = Guid.NewGuid();
        await AppendAsync(
            streamId,
            new RebuildLedgerOpened("Ada"),
            new RebuildLedgerClosed(),
            new RebuildLedgerOpened("Grace"));

        await RebuildShouldSucceedAsync(
            CreateManager(),
            new RebuildOptions { BatchSize = 100, DeleteExisting = false });

        var ledger = await LoadAsync(streamId);
        ledger.ShouldNotBeNull();
        ledger.Owner.ShouldBe("Grace");
    }

    [Fact]
    public async Task RebuildAsync_ManagerResolvedFromTheRegistration_WritesTheReadModel()
    {
        var streamId = Guid.NewGuid();
        await AppendAsync(
            streamId,
            new RebuildLedgerOpened("Ada"),
            new RebuildLedgerCredited(10m),
            new RebuildLedgerCredited(15m));

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IDocumentStore>(_store!);
        services.AddProjection<RebuildLedgerProjection, RebuildLedgerReadModel>();

        // Scope validation is off because of #2161: the singleton manager resolves the scoped
        // projection from the root provider.
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = false });

        await RebuildShouldSucceedAsync(provider.GetRequiredService<IProjectionManager>(), new RebuildOptions());

        var ledger = await LoadAsync(streamId);
        ledger.ShouldNotBeNull();
        ledger.Balance.ShouldBe(25m);
        ledger.Credits.ShouldBe(2);
    }

    [Fact]
    public async Task RebuildAsync_DeleteExisting_ReplacesTheStoredReadModels()
    {
        var streamId = Guid.NewGuid();
        var orphan = Guid.NewGuid();
        await AppendAsync(streamId, new RebuildLedgerOpened("Ada"), new RebuildLedgerCredited(10m));

        await using (var session = _store!.LightweightSession())
        {
            session.Store(
                new RebuildLedgerReadModel { Id = streamId, Owner = "stale", Balance = 999m },
                new RebuildLedgerReadModel { Id = orphan, Owner = "orphan" });
            await session.SaveChangesAsync();
        }

        await RebuildShouldSucceedAsync(CreateManager(), new RebuildOptions { DeleteExisting = true });

        var ledger = await LoadAsync(streamId);
        ledger.ShouldNotBeNull();
        ledger.Owner.ShouldBe("Ada");
        ledger.Balance.ShouldBe(10m);
        ledger.Credits.ShouldBe(1);
        (await LoadAsync(orphan)).ShouldBeNull();
    }
}

// Top-level types: Marten derives the document table name from the CLR type name and PostgreSQL
// caps identifiers at 63 characters, which a nested type name would exceed.

/// <summary>The stream starts.</summary>
/// <param name="Owner">The ledger owner.</param>
public sealed record RebuildLedgerOpened(string Owner);

/// <summary>An amount is added.</summary>
/// <param name="Amount">The amount.</param>
public sealed record RebuildLedgerCredited(decimal Amount);

/// <summary>An event no projection handles.</summary>
/// <param name="Text">The note.</param>
public sealed record RebuildLedgerNoted(string Text);

/// <summary>The ledger is closed, which removes its read model.</summary>
public sealed record RebuildLedgerClosed;

/// <summary>Read model of the ledger streams.</summary>
public sealed class RebuildLedgerReadModel : IReadModel
{
    /// <summary>The stream identifier.</summary>
    public Guid Id { get; set; }

    /// <summary>The ledger owner.</summary>
    public string Owner { get; set; } = string.Empty;

    /// <summary>Sum of the credited amounts.</summary>
    public decimal Balance { get; set; }

    /// <summary>Number of credits applied.</summary>
    public int Credits { get; set; }
}

/// <summary>Projection with a creator, a handler and a deleter.</summary>
public sealed class RebuildLedgerProjection :
    IProjection<RebuildLedgerReadModel>,
    IProjectionCreator<RebuildLedgerOpened, RebuildLedgerReadModel>,
    IProjectionHandler<RebuildLedgerCredited, RebuildLedgerReadModel>,
    IProjectionDeleter<RebuildLedgerClosed, RebuildLedgerReadModel>
{
    /// <inheritdoc />
    public string ProjectionName => "RebuildLedger";

    /// <inheritdoc />
    public RebuildLedgerReadModel Create(RebuildLedgerOpened domainEvent, ProjectionContext context) =>
        new() { Id = context.StreamId, Owner = domainEvent.Owner };

    /// <inheritdoc />
    public RebuildLedgerReadModel Apply(RebuildLedgerCredited domainEvent, RebuildLedgerReadModel current, ProjectionContext context)
    {
        current.Balance += domainEvent.Amount;
        current.Credits++;
        return current;
    }

    /// <inheritdoc />
    public bool ShouldDelete(RebuildLedgerClosed domainEvent, RebuildLedgerReadModel current, ProjectionContext context) => true;
}
