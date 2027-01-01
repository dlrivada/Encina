using Encina.IntegrationTests.Infrastructure.Marten.Fixtures;
using Encina.IntegrationTests.Infrastructure.Marten.Snapshots;
using Encina.Marten;
using JasperFx.MultiTenancy;
using LanguageExt;
using Marten;
using Marten.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using NSubstitute;
using Shouldly;

namespace Encina.IntegrationTests.Infrastructure.Marten.Core;

/// <summary>
/// Integration tests for the stream collision classification of
/// <see cref="MartenAggregateRepository{TAggregate}"/> while another transaction holds an uncommitted insert of
/// the same stream (#3870): the wrapped unique violation is a collision, a lock or statement timeout is not.
/// </summary>
[Collection(MartenCollection.Name)]
[Trait("Category", "Integration")]
[Trait("Database", "PostgreSQL")]
public sealed class MartenStreamCollisionIntegrationTests : IAsyncLifetime
{
    private const string Schema = "stream_collision";

    // The conjoined case gets its own schema: mt_streams has a different primary key there, and a shared schema
    // would let whichever test runs first decide the table shape for the others.
    private const string ConjoinedSchema = "stream_collision_conjoined";

    private readonly MartenFixture _fixture;

    public MartenStreamCollisionIntegrationTests(MartenFixture fixture)
    {
        _fixture = fixture;
    }

    public ValueTask InitializeAsync()
    {
        Assert.SkipUnless(_fixture.IsAvailable, "Marten PostgreSQL container not available");
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task CreateAsync_LoserOfAnUncommittedCreator_ReturnsStreamAlreadyExistsFromTheWrappedViolation()
    {
        var ct = TestContext.Current.CancellationToken;
        var id = Guid.NewGuid();
        using var store = await CreateStoreAsync(serverSettings: null);
        await using var holder = await UncommittedStream.StartAsync(store, _fixture.ConnectionString, id, ct);
        await using var session = store.LightweightSession();

        var creation = CreateRepository(session).CreateAsync(NewAggregate(id), ct);
        await holder.WaitUntilAnotherBackendIsBlockedAsync(ct);
        await holder.CommitAsync(ct);
        var result = await creation;

        var error = ShouldBeError(result, MartenErrorCodes.StreamAlreadyExists);
        // The loser gets Marten's command exception around the violation, not one of Marten's typed collision
        // exceptions: only the SQLSTATE and constraint check recognises this shape.
        error.Exception.Map(e => e.GetType().Name).IfNone(string.Empty).ShouldBe("MartenCommandException");
        var violation = PostgresCause(error);
        violation.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
        violation.ConstraintName.ShouldBe("pkey_mt_streams_id");
    }

    [Fact]
    public async Task CreateAsync_LoserOfAnUncommittedCreatorUnderConjoinedTenancy_ReturnsStreamAlreadyExists()
    {
        var ct = TestContext.Current.CancellationToken;
        var id = Guid.NewGuid();
        using var store = await CreateStoreAsync(serverSettings: null, TenancyStyle.Conjoined, ConjoinedSchema);
        await using var holder = await UncommittedStream.StartAsync(store, _fixture.ConnectionString, id, ct);
        await using var session = store.LightweightSession();

        var creation = CreateRepository(session).CreateAsync(NewAggregate(id), ct);
        await holder.WaitUntilAnotherBackendIsBlockedAsync(ct);
        await holder.CommitAsync(ct);
        var result = await creation;

        // #4857: the conjoined primary key is pkey_mt_streams_tenant_id_id, which must also be recognised.
        var error = ShouldBeError(result, MartenErrorCodes.StreamAlreadyExists);
        PostgresCause(error).ConstraintName.ShouldBe("pkey_mt_streams_tenant_id_id");
    }

    [Theory]
    [InlineData("lock_timeout", PostgresErrorCodes.LockNotAvailable)]
    [InlineData("statement_timeout", PostgresErrorCodes.QueryCanceled)]
    public async Task CreateAsync_TimeoutWaitingOnAnUncommittedCreator_ReturnsCreateFailed(
        string setting,
        string expectedSqlState)
    {
        var ct = TestContext.Current.CancellationToken;
        var id = Guid.NewGuid();
        using var holderStore = await CreateStoreAsync(serverSettings: null);
        using var timingOutStore = await CreateStoreAsync($"-c {setting}=1000");
        await using var holder = await UncommittedStream.StartAsync(holderStore, _fixture.ConnectionString, id, ct);
        await using var session = timingOutStore.LightweightSession();

        var result = await CreateRepository(session).CreateAsync(NewAggregate(id), ct);
        await holder.RollbackAsync(ct);

        var error = ShouldBeError(result, MartenErrorCodes.CreateFailed);
        var timeout = PostgresCause(error);
        timeout.SqlState.ShouldBe(expectedSqlState);
        // The trap of #3870: the error names the stream key although no stream was ever created.
        timeout.Where.ShouldNotBeNull().ShouldContain("pkey_mt_streams_id");
        await using var query = holderStore.QuerySession();
        (await query.Events.FetchStreamStateAsync(id, ct)).ShouldBeNull();
    }

    /// <summary>
    /// A store in its own schema, so that the connection settings of one test never reach the shared store.
    /// The schema objects are created up front: the timed sessions must only wait on the stream row.
    /// </summary>
    private async Task<IDocumentStore> CreateStoreAsync(
        string? serverSettings,
        TenancyStyle tenancyStyle = TenancyStyle.Single,
        string schema = Schema)
    {
        var connectionString = new NpgsqlConnectionStringBuilder(_fixture.ConnectionString)
        {
            Options = serverSettings,
        };

        var store = DocumentStore.For(opts =>
        {
            opts.Connection(connectionString.ConnectionString);
            opts.DatabaseSchemaName = schema;
            opts.Events.DatabaseSchemaName = schema;
            opts.Events.TenancyStyle = tenancyStyle;
        });

        await using var session = store.LightweightSession();
        session.Events.StartStream<TestSnapshotableAggregate>(
            Guid.NewGuid(),
            NewAggregate(Guid.NewGuid()).UncommittedEvents.ToArray());
        await session.SaveChangesAsync(TestContext.Current.CancellationToken);

        return store;
    }

    private static MartenAggregateRepository<TestSnapshotableAggregate> CreateRepository(IDocumentSession session) =>
        new(
            session,
            Substitute.For<IRequestContext>(),
            NullLogger<MartenAggregateRepository<TestSnapshotableAggregate>>.Instance,
            Microsoft.Extensions.Options.Options.Create(new EncinaMartenOptions()));

    private static TestSnapshotableAggregate NewAggregate(Guid id) => new(id, "collision");

    private static EncinaError ShouldBeError(Either<EncinaError, Unit> result, string expectedCode)
    {
        var error = result.Match(
            Right: _ => throw new InvalidOperationException("Expected Left"),
            Left: e => e);
        error.GetCode().IfNone(string.Empty).ShouldBe(expectedCode);
        return error;
    }

    private static PostgresException PostgresCause(EncinaError error)
    {
        var current = error.Exception.Match(Some: e => (Exception?)e, None: () => null);
        while (current is not null and not PostgresException)
        {
            current = current.InnerException;
        }

        return current.ShouldBeOfType<PostgresException>();
    }

    /// <summary>
    /// A stream inserted by a transaction that has not committed yet.
    /// </summary>
    private sealed class UncommittedStream : IAsyncDisposable
    {
        private readonly NpgsqlConnection _connection;
        private readonly NpgsqlTransaction _transaction;
        private readonly string _connectionString;

        private UncommittedStream(NpgsqlConnection connection, NpgsqlTransaction transaction, string connectionString)
        {
            _connection = connection;
            _transaction = transaction;
            _connectionString = connectionString;
        }

        public static async Task<UncommittedStream> StartAsync(
            IDocumentStore store,
            string connectionString,
            Guid id,
            CancellationToken ct)
        {
            var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(ct);
            var transaction = await connection.BeginTransactionAsync(ct);

            await using var session = store.LightweightSession(SessionOptions.ForTransaction(transaction));
            session.Events.StartStream<TestSnapshotableAggregate>(id, NewAggregate(id).UncommittedEvents.ToArray());
            await session.SaveChangesAsync(ct);

            return new UncommittedStream(connection, transaction, connectionString);
        }

        public async Task WaitUntilAnotherBackendIsBlockedAsync(CancellationToken ct)
        {
            await using var observer = new NpgsqlConnection(_connectionString);
            await observer.OpenAsync(ct);
            await using var command = new NpgsqlCommand(
                "SELECT count(*) FROM pg_stat_activity WHERE @holder = ANY(pg_blocking_pids(pid))",
                observer);
            command.Parameters.AddWithValue("holder", _connection.ProcessID);

            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(TimeSpan.FromSeconds(30));
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(50));
            while ((long)(await command.ExecuteScalarAsync(deadline.Token))! == 0)
            {
                await timer.WaitForNextTickAsync(deadline.Token);
            }
        }

        public Task CommitAsync(CancellationToken ct) => _transaction.CommitAsync(ct);

        public Task RollbackAsync(CancellationToken ct) => _transaction.RollbackAsync(ct);

        public async ValueTask DisposeAsync()
        {
            await _transaction.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}
