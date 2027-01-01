using Encina.Caching.Memory;
using Encina.EntityFrameworkCore;
using Encina.EntityFrameworkCore.Caching;
using Encina.TestInfrastructure.Fixtures.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Encina.IntegrationTests.Infrastructure.EntityFrameworkCore.Caching;

/// <summary>
/// With the query cache on, a write must always reach the database, and only LINQ queries are looked up
/// or stored (#5617). The cache is the real in-memory provider behind a substitute that records the calls.
/// Data is arranged and verified through contexts without the interceptor.
/// </summary>
public abstract class QueryCacheWriteBypassTestsBase : IAsyncLifetime
{
    private ServiceProvider _services = null!;
    private ICacheProvider _cache = null!;

    protected abstract IEFCoreFixture Fixture { get; }

    protected abstract void UseProvider(DbContextOptionsBuilder<WriteBypassDbContext> builder, string connectionString);

    public async ValueTask InitializeAsync()
    {
        // Skips the whole class when the provider is not available for EF Core (MySQL).
        await Fixture.EnsureSchemaCreatedAsync<WriteBypassDbContext>();

        await using (var context = Direct())
        {
            await context.Items.ExecuteDeleteAsync();
            await context.Tokens.ExecuteDeleteAsync();
        }

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncinaMemoryCache();
        services.Replace(ServiceDescriptor.Singleton<ICacheProvider>(sp =>
            Recording(ActivatorUtilities.CreateInstance<MemoryCacheProvider>(sp))));
        services.AddQueryCaching(options => options.Enabled = true);
        _services = services.BuildServiceProvider();
        _cache = _services.GetRequiredService<ICacheProvider>();
    }

    public async ValueTask DisposeAsync()
    {
        if (_services is not null)
        {
            await _services.DisposeAsync();
        }

        await Fixture.ClearAllDataAsync();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task SaveChanges_WritingAThenBThenA_StoresTheLastValue()
    {
        await SeedTokenAsync(1, "seed");
        await using var context = Cached();
        var token = Attach(context, 1, "seed");

        foreach (var status in new[] { "A", "B", "A" })
        {
            token.Status = status;
            context.SaveChanges();
        }

        (await ReadTokenStatusAsync(1)).ShouldBe("A");
        await ShouldNotHaveUsedTheCacheAsync();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SaveChangesAsync_WritingAThenBThenA_StoresTheLastValue(bool firstWriteIsSynchronous)
    {
        await SeedTokenAsync(1, "seed");
        await using var context = Cached();
        var token = Attach(context, 1, "seed");

        token.Status = "A";
        if (firstWriteIsSynchronous)
        {
            context.SaveChanges();
        }
        else
        {
            await context.SaveChangesAsync();
        }

        token.Status = "B";
        await context.SaveChangesAsync();
        token.Status = "A";
        await context.SaveChangesAsync();

        (await ReadTokenStatusAsync(1)).ShouldBe("A");
        await ShouldNotHaveUsedTheCacheAsync();
    }

    [Fact]
    public async Task SaveChanges_InsertingTheSameValuesTwice_InsertsTwoRows()
    {
        var first = Insert();
        var second = Insert();

        second.ShouldNotBe(first);
        await ShouldHaveItemsAsync(2);
        await ShouldNotHaveUsedTheCacheAsync();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SaveChangesAsync_InsertingTheSameValuesTwice_InsertsTwoRows(bool firstWriteIsSynchronous)
    {
        var first = firstWriteIsSynchronous ? Insert() : await InsertAsync();
        var second = await InsertAsync();

        second.ShouldNotBe(first);
        await ShouldHaveItemsAsync(2);
        await ShouldNotHaveUsedTheCacheAsync();
    }

    [Fact]
    public async Task SaveChanges_DeletingTheSameKeyTwice_DeletesBothTimes()
    {
        for (var round = 0; round < 2; round++)
        {
            await SeedTokenAsync(1, "seed");
            Delete(1);
            (await ReadTokenStatusAsync(1)).ShouldBeNull($"delete number {round + 1} must reach the database");
        }

        await ShouldNotHaveUsedTheCacheAsync();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SaveChangesAsync_DeletingTheSameKeyTwice_DeletesBothTimes(bool firstWriteIsSynchronous)
    {
        await SeedTokenAsync(1, "seed");
        if (firstWriteIsSynchronous)
        {
            Delete(1);
        }
        else
        {
            await DeleteAsync(1);
        }

        await SeedTokenAsync(1, "seed");
        await DeleteAsync(1);

        (await ReadTokenStatusAsync(1)).ShouldBeNull();
        await ShouldNotHaveUsedTheCacheAsync();
    }

    [Fact]
    public async Task ExecuteUpdate_IsNeitherLookedUpNorStored()
    {
        await SeedTokenAsync(1, "seed");
        await using var context = Cached();

        context.Tokens.Where(t => t.Id == 1).ExecuteUpdate(s => s.SetProperty(t => t.Status, "A")).ShouldBe(1);
        (await context.Tokens.Where(t => t.Id == 1)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.Status, "B"))).ShouldBe(1);

        (await ReadTokenStatusAsync(1)).ShouldBe("B");
        await ShouldNotHaveUsedTheCacheAsync();
    }

    [Fact]
    public async Task ExecuteDelete_IsNeitherLookedUpNorStored()
    {
        await using var context = Cached();

        await SeedTokenAsync(1, "seed");
        context.Tokens.Where(t => t.Id == 1).ExecuteDelete().ShouldBe(1);
        await SeedTokenAsync(1, "seed");
        (await context.Tokens.Where(t => t.Id == 1).ExecuteDeleteAsync()).ShouldBe(1);

        (await ReadTokenStatusAsync(1)).ShouldBeNull();
        await ShouldNotHaveUsedTheCacheAsync();
    }

    [Fact]
    public async Task ExecuteSqlRaw_IsNeitherLookedUpNorStored()
    {
        await SeedTokenAsync(1, "seed");
        await using var context = Cached();
        var sql = $"UPDATE {Table(context)} SET {Column(context, "Status")} = {{0}} WHERE {Column(context, "Id")} = 1";

        context.Database.ExecuteSqlRaw(sql, "A").ShouldBe(1);
        (await context.Database.ExecuteSqlRawAsync(sql, "B")).ShouldBe(1);

        (await ReadTokenStatusAsync(1)).ShouldBe("B");
        await ShouldNotHaveUsedTheCacheAsync();
    }

    [Fact]
    public async Task FromSqlRaw_RunAsWritten_IsNeitherLookedUpNorStored()
    {
        // Nothing is composed over the SQL: with LINQ composed over it, EF Core reports a LINQ query (#5617).
        await SeedTokenAsync(1, "seed");
        await using var context = Cached();
        var sql = $"SELECT * FROM {Table(context)}";

        context.Tokens.FromSqlRaw(sql).AsNoTracking().ToList().Single().Status.ShouldBe("seed");
        await SetTokenStatusDirectlyAsync(1, "changed");

        context.Tokens.FromSqlRaw(sql).AsNoTracking().ToList().Single().Status.ShouldBe("changed");
        (await context.Tokens.FromSqlRaw(sql).AsNoTracking().ToListAsync()).Single().Status.ShouldBe("changed");
        await ShouldNotHaveUsedTheCacheAsync();
    }

    [Fact]
    public async Task SqlQueryRaw_RunAsWritten_IsNeitherLookedUpNorStored()
    {
        await SeedTokenAsync(1, "seed");
        await using var context = Cached();
        var sql = $"SELECT {Column(context, "Status")} AS {Column(context, "Value")} FROM {Table(context)}";

        context.Database.SqlQueryRaw<string>(sql).ToList().ShouldBe(["seed"]);
        await SetTokenStatusDirectlyAsync(1, "changed");

        context.Database.SqlQueryRaw<string>(sql).ToList().ShouldBe(["changed"]);
        (await context.Database.SqlQueryRaw<string>(sql).ToListAsync()).ShouldBe(["changed"]);
        await ShouldNotHaveUsedTheCacheAsync();
    }

    [Fact]
    public async Task LinqQuery_IsStillAnsweredFromTheCache()
    {
        // Control: proves that the cache of this class is live, so the tests above are not passing vacuously.
        await SeedTokenAsync(1, "seed");
        await using var context = Cached();

        context.Tokens.AsNoTracking().Where(t => t.Id == 1).Select(t => t.Status).ToList().ShouldBe(["seed"]);
        await SetTokenStatusDirectlyAsync(1, "changed");

        context.Tokens.AsNoTracking().Where(t => t.Id == 1).Select(t => t.Status).ToList().ShouldBe(["seed"]);
    }

    private static ICacheProvider Recording(MemoryCacheProvider real)
    {
        var recording = Substitute.For<ICacheProvider>();
        recording.GetAsync<CachedQueryResult>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => real.GetAsync<CachedQueryResult>(call.Arg<string>(), call.Arg<CancellationToken>()));
        recording.SetAsync(
                Arg.Any<string>(), Arg.Any<CachedQueryResult>(), Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>())
            .Returns(call => real.SetAsync(
                call.ArgAt<string>(0),
                call.ArgAt<CachedQueryResult>(1),
                call.ArgAt<TimeSpan?>(2),
                call.ArgAt<CancellationToken>(3)));
        recording.RemoveByPatternAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => real.RemoveByPatternAsync(call.Arg<string>(), call.Arg<CancellationToken>()));
        return recording;
    }

    private async Task ShouldNotHaveUsedTheCacheAsync()
    {
        await _cache.DidNotReceiveWithAnyArgs().GetAsync<CachedQueryResult>(default!, default);
        await _cache.DidNotReceiveWithAnyArgs().SetAsync<CachedQueryResult>(default!, default!, default, default);
    }

    private WriteBypassDbContext Cached()
    {
        var builder = new DbContextOptionsBuilder<WriteBypassDbContext>();
        UseProvider(builder, Fixture.ConnectionString);
        builder.UseQueryCaching(_services);
        return new WriteBypassDbContext(builder.Options);
    }

    private WriteBypassDbContext Direct() => Fixture.CreateDbContext<WriteBypassDbContext>();

    private static WriteBypassToken Attach(WriteBypassDbContext context, int id, string status)
    {
        var token = new WriteBypassToken { Id = id, Status = status };
        context.Attach(token);
        return token;
    }

    private int Insert()
    {
        using var context = Cached();
        var item = new WriteBypassItem { Status = "A" };
        context.Items.Add(item);
        context.SaveChanges();
        return item.Id;
    }

    private async Task<int> InsertAsync()
    {
        await using var context = Cached();
        var item = new WriteBypassItem { Status = "A" };
        context.Items.Add(item);
        await context.SaveChangesAsync();
        return item.Id;
    }

    private void Delete(int id)
    {
        using var context = Cached();
        context.Tokens.Remove(Attach(context, id, "seed"));
        context.SaveChanges();
    }

    private async Task DeleteAsync(int id)
    {
        await using var context = Cached();
        context.Tokens.Remove(Attach(context, id, "seed"));
        await context.SaveChangesAsync();
    }

    private async Task SeedTokenAsync(int id, string status)
    {
        await using var context = Direct();
        context.Tokens.Add(new WriteBypassToken { Id = id, Status = status });
        await context.SaveChangesAsync();
    }

    private async Task SetTokenStatusDirectlyAsync(int id, string status)
    {
        await using var context = Direct();
        await context.Tokens.Where(t => t.Id == id).ExecuteUpdateAsync(s => s.SetProperty(t => t.Status, status));
    }

    private async Task<string?> ReadTokenStatusAsync(int id)
    {
        await using var context = Direct();
        return await context.Tokens.AsNoTracking().Where(t => t.Id == id).Select(t => t.Status).SingleOrDefaultAsync();
    }

    private async Task ShouldHaveItemsAsync(int expected)
    {
        await using var context = Direct();
        (await context.Items.CountAsync()).ShouldBe(expected);
    }

    private static string Table(DbContext context) =>
        context.GetService<ISqlGenerationHelper>()
            .DelimitIdentifier(context.Model.FindEntityType(typeof(WriteBypassToken))!.GetTableName()!);

    private static string Column(DbContext context, string name) =>
        context.GetService<ISqlGenerationHelper>().DelimitIdentifier(name);

    /// <summary>Row with a database-generated key.</summary>
    public sealed class WriteBypassItem
    {
        public int Id { get; set; }

        public string Status { get; set; } = string.Empty;
    }

    /// <summary>Row with a key set by the test, so the same delete can be issued twice.</summary>
    public sealed class WriteBypassToken
    {
        public int Id { get; set; }

        public string Status { get; set; } = string.Empty;
    }

    /// <summary>The context of these tests; its tables are its own.</summary>
    public sealed class WriteBypassDbContext(DbContextOptions<WriteBypassDbContext> options) : DbContext(options)
    {
        public DbSet<WriteBypassItem> Items => Set<WriteBypassItem>();

        public DbSet<WriteBypassToken> Tokens => Set<WriteBypassToken>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<WriteBypassItem>(entity =>
            {
                entity.ToTable("QueryCacheWriteBypassItems");
                entity.Property(e => e.Status).HasMaxLength(50);
            });
            modelBuilder.Entity<WriteBypassToken>(entity =>
            {
                entity.ToTable("QueryCacheWriteBypassTokens");
                entity.Property(e => e.Id).ValueGeneratedNever();
                entity.Property(e => e.Status).HasMaxLength(50);
            });
        }
    }
}
