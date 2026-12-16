using Encina.EntityFrameworkCore.Transactions;
using Encina.EntityFrameworkCore.UnitOfWork;

namespace Encina.GuardTests.EntityFrameworkCore;

/// <summary>
/// Guard clause tests for <see cref="UnitOfWorkEF"/> <c>UpdateImmutable</c> and <c>UpdateImmutableAsync</c>.
/// </summary>
public sealed class UnitOfWorkEFUpdateImmutableGuardTests : IAsyncDisposable
{
    private sealed class Widget
    {
        public int Id { get; set; }
    }

    private sealed class WidgetDb(DbContextOptions<WidgetDb> options) : DbContext(options)
    {
        public DbSet<Widget> Widgets => Set<Widget>();
    }

    private readonly WidgetDb _db = new(new DbContextOptionsBuilder<WidgetDb>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly UnitOfWorkEF _sut;

    public UnitOfWorkEFUpdateImmutableGuardTests()
    {
        _sut = new UnitOfWorkEF(
            _db,
            new DbContextTransactionAccessor(_db, NullLogger<DbContextTransactionAccessor>.Instance),
            new ServiceCollection().BuildServiceProvider());
    }

    public async ValueTask DisposeAsync()
    {
        await _sut.DisposeAsync();
        await _db.DisposeAsync();
    }

    [Fact]
    public void UpdateImmutable_NullEntity_ThrowsArgumentNullException()
    {
        Action act = () => _sut.UpdateImmutable<Widget>(null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("modified");
    }

    [Fact]
    public async Task UpdateImmutableAsync_NullEntity_ThrowsArgumentNullException()
    {
        var act = () => _sut.UpdateImmutableAsync<Widget>(null!);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("modified");
    }
}
