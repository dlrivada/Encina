using System.Linq.Expressions;
using Encina.DomainModeling.Pagination;
using Encina.EntityFrameworkCore.Extensions;

namespace Encina.GuardTests.EntityFrameworkCore;

/// <summary>
/// Guard clause tests for <see cref="QueryableCursorExtensions"/>: every overload rejects a null query, key selector,
/// encoder, options, selector or direction array and a page size outside <c>1..MaxPageSize</c>, and a null cursor
/// (the first page) is valid.
/// </summary>
public sealed class QueryableCursorExtensionsGuardTests : IDisposable
{
    private sealed class Row
    {
        public int Id { get; set; }
        public int SortOrder { get; set; }
    }

    private sealed class RowDb(DbContextOptions<RowDb> options) : DbContext(options)
    {
        public DbSet<Row> Rows => Set<Row>();
    }

    private readonly RowDb _db;
    private readonly Base64JsonCursorEncoder _encoder = new();
    private readonly Expression<Func<Row, int>> _key = r => r.SortOrder;

    public QueryableCursorExtensionsGuardTests()
    {
        _db = new RowDb(new DbContextOptionsBuilder<RowDb>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        for (var i = 1; i <= 5; i++)
        {
            _db.Rows.Add(new Row { Id = i, SortOrder = i });
        }

        _db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    private IQueryable<Row> Query => _db.Rows.OrderBy(r => r.SortOrder);

    #region ToCursorPaginatedAsync (cursor and page size)

    [Fact]
    public async Task ToCursorPaginatedAsync_NullQuery_Throws()
    {
        IQueryable<Row> query = null!;

        var act = () => query.ToCursorPaginatedAsync(null, 2, _key, _encoder);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("query");
    }

    [Fact]
    public async Task ToCursorPaginatedAsync_NullKeySelector_Throws()
    {
        var act = () => Query.ToCursorPaginatedAsync<Row, int>(null, 2, null!, _encoder);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("keySelector");
    }

    [Fact]
    public async Task ToCursorPaginatedAsync_NullEncoder_Throws()
    {
        var act = () => Query.ToCursorPaginatedAsync(null, 2, _key, null!);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("cursorEncoder");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task ToCursorPaginatedAsync_PageSizeBelowOne_Throws(int pageSize)
    {
        var act = () => Query.ToCursorPaginatedAsync(null, pageSize, _key, _encoder);

        (await Should.ThrowAsync<ArgumentOutOfRangeException>(act)).ParamName.ShouldBe("pageSize");
    }

    [Fact]
    public async Task ToCursorPaginatedAsync_PageSizeAboveTheMaximum_Throws()
    {
        var act = () => Query.ToCursorPaginatedAsync(null, CursorPaginationOptions.MaxPageSize + 1, _key, _encoder);

        (await Should.ThrowAsync<ArgumentOutOfRangeException>(act)).ParamName.ShouldBe("pageSize");
    }

    [Fact]
    public async Task ToCursorPaginatedAsync_NullCursor_ReturnsTheFirstPage()
    {
        var page = await Query.ToCursorPaginatedAsync(null, 2, _key, _encoder);

        page.Items.Select(r => r.SortOrder).ShouldBe([1, 2]);
        page.HasNextPage.ShouldBeTrue();
    }

    #endregion

    #region ToCursorPaginatedDescendingAsync

    [Fact]
    public async Task ToCursorPaginatedDescendingAsync_NullQuery_Throws()
    {
        IQueryable<Row> query = null!;

        var act = () => query.ToCursorPaginatedDescendingAsync(null, 2, _key, _encoder);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("query");
    }

    [Fact]
    public async Task ToCursorPaginatedDescendingAsync_NullKeySelector_Throws()
    {
        var act = () => Query.ToCursorPaginatedDescendingAsync<Row, int>(null, 2, null!, _encoder);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("keySelector");
    }

    [Fact]
    public async Task ToCursorPaginatedDescendingAsync_NullEncoder_Throws()
    {
        var act = () => Query.ToCursorPaginatedDescendingAsync(null, 2, _key, null!);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("cursorEncoder");
    }

    [Fact]
    public async Task ToCursorPaginatedDescendingAsync_PageSizeBelowOne_Throws()
    {
        var act = () => Query.ToCursorPaginatedDescendingAsync(null, 0, _key, _encoder);

        (await Should.ThrowAsync<ArgumentOutOfRangeException>(act)).ParamName.ShouldBe("pageSize");
    }

    [Fact]
    public async Task ToCursorPaginatedDescendingAsync_PageSizeAboveTheMaximum_Throws()
    {
        var act = () => Query.ToCursorPaginatedDescendingAsync(null, CursorPaginationOptions.MaxPageSize + 1, _key, _encoder);

        (await Should.ThrowAsync<ArgumentOutOfRangeException>(act)).ParamName.ShouldBe("pageSize");
    }

    [Fact]
    public async Task ToCursorPaginatedDescendingAsync_NullCursor_ReturnsTheFirstPage()
    {
        var page = await _db.Rows.OrderByDescending(r => r.SortOrder)
            .ToCursorPaginatedDescendingAsync(null, 2, _key, _encoder);

        page.Items.Select(r => r.SortOrder).ShouldBe([5, 4]);
    }

    #endregion

    #region ToCursorPaginatedAsync (options)

    [Fact]
    public async Task ToCursorPaginatedAsync_Options_NullQuery_Throws()
    {
        IQueryable<Row> query = null!;

        var act = () => query.ToCursorPaginatedAsync(new CursorPaginationOptions(null, 2), _key, _encoder);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("query");
    }

    [Fact]
    public async Task ToCursorPaginatedAsync_Options_NullOptions_Throws()
    {
        var act = () => Query.ToCursorPaginatedAsync(null!, _key, _encoder);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("options");
    }

    [Fact]
    public async Task ToCursorPaginatedAsync_Options_NullKeySelector_Throws()
    {
        var act = () => Query.ToCursorPaginatedAsync<Row, int>(new CursorPaginationOptions(null, 2), null!, _encoder);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("keySelector");
    }

    [Fact]
    public async Task ToCursorPaginatedAsync_Options_NullEncoder_Throws()
    {
        var act = () => Query.ToCursorPaginatedAsync(new CursorPaginationOptions(null, 2), _key, null!);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("cursorEncoder");
    }

    #endregion

    #region ToCursorPaginatedAsync (projection)

    [Fact]
    public async Task ToCursorPaginatedAsync_Projection_NullQuery_Throws()
    {
        IQueryable<Row> query = null!;

        var act = () => query.ToCursorPaginatedAsync(r => r.Id, null, 2, _key, _encoder);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("query");
    }

    [Fact]
    public async Task ToCursorPaginatedAsync_Projection_NullSelector_Throws()
    {
        var act = () => Query.ToCursorPaginatedAsync<Row, int, int>(null!, null, 2, _key, _encoder);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("selector");
    }

    [Fact]
    public async Task ToCursorPaginatedAsync_Projection_NullKeySelector_Throws()
    {
        var act = () => Query.ToCursorPaginatedAsync<Row, int, int>(r => r.Id, null, 2, null!, _encoder);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("keySelector");
    }

    [Fact]
    public async Task ToCursorPaginatedAsync_Projection_NullEncoder_Throws()
    {
        var act = () => Query.ToCursorPaginatedAsync(r => r.Id, null, 2, _key, null!);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("cursorEncoder");
    }

    [Fact]
    public async Task ToCursorPaginatedAsync_Projection_PageSizeBelowOne_Throws()
    {
        var act = () => Query.ToCursorPaginatedAsync(r => r.Id, null, 0, _key, _encoder);

        (await Should.ThrowAsync<ArgumentOutOfRangeException>(act)).ParamName.ShouldBe("pageSize");
    }

    [Fact]
    public async Task ToCursorPaginatedAsync_Projection_PageSizeAboveTheMaximum_Throws()
    {
        var act = () => Query.ToCursorPaginatedAsync(r => r.Id, null, CursorPaginationOptions.MaxPageSize + 1, _key, _encoder);

        (await Should.ThrowAsync<ArgumentOutOfRangeException>(act)).ParamName.ShouldBe("pageSize");
    }

    [Fact]
    public async Task ToCursorPaginatedAsync_Projection_NullCursor_ReturnsTheProjectedFirstPage()
    {
        var page = await Query.ToCursorPaginatedAsync(r => r.Id, null, 2, _key, _encoder);

        page.Items.ShouldBe([1, 2]);
    }

    #endregion

    #region ToCursorPaginatedCompositeAsync

    [Fact]
    public async Task ToCursorPaginatedCompositeAsync_NullQuery_Throws()
    {
        IQueryable<Row> query = null!;

        var act = () => query.ToCursorPaginatedCompositeAsync(null, 2, _key, _encoder, [false]);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("query");
    }

    [Fact]
    public async Task ToCursorPaginatedCompositeAsync_NullKeySelector_Throws()
    {
        var act = () => Query.ToCursorPaginatedCompositeAsync<Row, int>(null, 2, null!, _encoder, [false]);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("keySelector");
    }

    [Fact]
    public async Task ToCursorPaginatedCompositeAsync_NullEncoder_Throws()
    {
        var act = () => Query.ToCursorPaginatedCompositeAsync(null, 2, _key, null!, [false]);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("cursorEncoder");
    }

    [Fact]
    public async Task ToCursorPaginatedCompositeAsync_NullKeyDescending_Throws()
    {
        var act = () => Query.ToCursorPaginatedCompositeAsync(null, 2, _key, _encoder, null!);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("keyDescending");
    }

    [Fact]
    public async Task ToCursorPaginatedCompositeAsync_PageSizeBelowOne_Throws()
    {
        var act = () => Query.ToCursorPaginatedCompositeAsync(null, 0, _key, _encoder, [false]);

        (await Should.ThrowAsync<ArgumentOutOfRangeException>(act)).ParamName.ShouldBe("pageSize");
    }

    [Fact]
    public async Task ToCursorPaginatedCompositeAsync_PageSizeAboveTheMaximum_Throws()
    {
        var act = () => Query.ToCursorPaginatedCompositeAsync(
            null, CursorPaginationOptions.MaxPageSize + 1, _key, _encoder, [false]);

        (await Should.ThrowAsync<ArgumentOutOfRangeException>(act)).ParamName.ShouldBe("pageSize");
    }

    #endregion
}
