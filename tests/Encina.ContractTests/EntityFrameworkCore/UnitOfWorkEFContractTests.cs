using Encina.DomainModeling;
using Encina.EntityFrameworkCore.Transactions;
using Encina.EntityFrameworkCore.UnitOfWork;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.ContractTests.EntityFrameworkCore;

/// <summary>
/// The <see cref="IUnitOfWork"/> contract run against the real <see cref="UnitOfWorkEF"/> over a SQLite in-memory
/// database with the real <see cref="DbContextTransactionAccessor"/>: repositories are cached per entity type, a
/// commit persists the rows saved inside the transaction, a rollback (explicit or on dispose) discards them,
/// invalid transitions return <c>Left</c>, and a disposed unit of work refuses further use.
/// </summary>
[Trait("Category", "Contract")]
public sealed class UnitOfWorkEFContractTests : IDisposable
{
    private sealed class Widget
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    private sealed class WidgetDb(DbContextOptions<WidgetDb> options) : DbContext(options)
    {
        public DbSet<Widget> Widgets => Set<Widget>();
    }

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly WidgetDb _db;
    private readonly DbContextTransactionAccessor _accessor;
    private readonly UnitOfWorkEF _sut;

    public UnitOfWorkEFContractTests()
    {
        _connection.Open();
        _db = new WidgetDb(new DbContextOptionsBuilder<WidgetDb>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
        _accessor = new DbContextTransactionAccessor(_db, NullLogger<DbContextTransactionAccessor>.Instance);
        _sut = new UnitOfWorkEF(_db, _accessor, new ServiceCollection().BuildServiceProvider());
    }

    public void Dispose()
    {
        _sut.DisposeAsync().AsTask().GetAwaiter().GetResult();
        _accessor.Dispose();
        _db.Dispose();
        _connection.Dispose();
    }

    private async Task<int> CountWidgetsAsync()
    {
        await using var verify = new WidgetDb(new DbContextOptionsBuilder<WidgetDb>().UseSqlite(_connection).Options);
        return await verify.Widgets.CountAsync();
    }

    [Fact]
    public void Implements_IUnitOfWork_AndIAsyncDisposable()
    {
        ((object)_sut).ShouldBeAssignableTo<IUnitOfWork>();
        ((object)_sut).ShouldBeAssignableTo<IAsyncDisposable>();
        _sut.HasActiveTransaction.ShouldBeFalse();
    }

    [Fact]
    public void Repository_SameEntityType_ReturnsTheCachedInstance()
    {
        var first = _sut.Repository<Widget, int>();
        var second = _sut.Repository<Widget, int>();

        first.ShouldNotBeNull();
        second.ShouldBeSameAs(first);
    }

    [Fact]
    public async Task SaveChangesAsync_PersistsTheTrackedEntity_ReturnsTheAffectedRows()
    {
        _db.Widgets.Add(new Widget { Name = "w" });

        var saved = await _sut.SaveChangesAsync();

        saved.ShouldBeRight().ShouldBe(1);
        (await CountWidgetsAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task BeginSaveCommit_PersistsTheRows_AndEndsTheTransaction()
    {
        (await _sut.BeginTransactionAsync()).ShouldBeRight();
        _sut.HasActiveTransaction.ShouldBeTrue();

        _db.Widgets.Add(new Widget { Name = "w" });
        (await _sut.SaveChangesAsync()).ShouldBeRight();
        (await _sut.CommitAsync()).ShouldBeRight();

        _sut.HasActiveTransaction.ShouldBeFalse();
        (await CountWidgetsAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task BeginSaveRollback_DiscardsTheRows_AndEndsTheTransaction()
    {
        (await _sut.BeginTransactionAsync()).ShouldBeRight();
        _db.Widgets.Add(new Widget { Name = "w" });
        (await _sut.SaveChangesAsync()).ShouldBeRight();

        await _sut.RollbackAsync();

        _sut.HasActiveTransaction.ShouldBeFalse();
        (await CountWidgetsAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task BeginTransactionAsync_WhileOneIsActive_ReturnsLeft()
    {
        (await _sut.BeginTransactionAsync()).ShouldBeRight();

        var second = await _sut.BeginTransactionAsync();

        second.ShouldBeLeft();
        _sut.HasActiveTransaction.ShouldBeTrue();
    }

    [Fact]
    public async Task CommitAsync_WithoutATransaction_ReturnsLeft()
    {
        var committed = await _sut.CommitAsync();

        committed.ShouldBeLeft();
    }

    [Fact]
    public async Task RollbackAsync_WithoutATransaction_DoesNothing()
    {
        await _sut.RollbackAsync();

        _sut.HasActiveTransaction.ShouldBeFalse();
    }

    [Fact]
    public async Task DisposeAsync_RollsBackAnOpenTransaction_AndIsIdempotent()
    {
        (await _sut.BeginTransactionAsync()).ShouldBeRight();
        _db.Widgets.Add(new Widget { Name = "w" });
        (await _sut.SaveChangesAsync()).ShouldBeRight();

        await _sut.DisposeAsync();
        await _sut.DisposeAsync();

        _sut.HasActiveTransaction.ShouldBeFalse();
        (await CountWidgetsAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task AfterDispose_EveryOperationThrowsObjectDisposedException()
    {
        await _sut.DisposeAsync();

        Should.Throw<ObjectDisposedException>(() => _sut.Repository<Widget, int>());
        await Should.ThrowAsync<ObjectDisposedException>(() => _sut.SaveChangesAsync());
        await Should.ThrowAsync<ObjectDisposedException>(() => _sut.BeginTransactionAsync());
        await Should.ThrowAsync<ObjectDisposedException>(() => _sut.CommitAsync());
        await Should.ThrowAsync<ObjectDisposedException>(() => _sut.RollbackAsync());
    }

    [Fact]
    public void UpdateImmutable_NullEntity_ThrowsArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(() => _sut.UpdateImmutable<Widget>(null!))
            .ParamName.ShouldBe("modified");
    }
}
