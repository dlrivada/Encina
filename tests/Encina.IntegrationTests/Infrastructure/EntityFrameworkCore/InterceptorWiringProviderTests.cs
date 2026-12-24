using Encina.DomainModeling;
using Encina.EntityFrameworkCore;
using Encina.TestInfrastructure.Fixtures.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Encina.IntegrationTests.Infrastructure.EntityFrameworkCore;

/// <summary>
/// Proves on real databases that <c>UseSoftDelete</c> and <c>UseAuditing</c> reach the <see cref="DbContext"/> through
/// <c>AddEncinaEntityFrameworkCore</c> alone (#5612): nothing is attached by hand, a <c>Remove</c> becomes an update
/// that keeps the row, and the audit columns are filled. The MySQL class skips with the rest of the EF Core MySQL
/// suite until Pomelo ships EF Core 10 support (#2450).
/// </summary>
public abstract class InterceptorWiringProviderTestsBase : IAsyncLifetime
{
    private readonly IEFCoreFixture _fixture;

    protected InterceptorWiringProviderTestsBase(IEFCoreFixture fixture)
    {
        _fixture = fixture;
    }

    // The collection owns the fixture's lifecycle; each test starts from a clean shared database. The MySQL fixture
    // skips here, before anything else runs, until Pomelo ships EF Core 10 support (#2450).
    public async ValueTask InitializeAsync()
    {
        await _fixture.EnsureSchemaCreatedAsync<WiredDbContext>();
        await _fixture.ClearAllDataAsync();
        await using var context = _fixture.CreateDbContext<WiredDbContext>();
        await context.Orders.ExecuteDeleteAsync();
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    protected abstract void ConfigureProvider(DbContextOptionsBuilder options, string connectionString);

    [Fact]
    public async Task UseSoftDelete_Remove_KeepsTheRowMarkedAsDeleted()
    {
        // Arrange
        await _fixture.EnsureSchemaCreatedAsync<WiredDbContext>();
        using var provider = BuildProvider();
        var id = Guid.NewGuid();
        using (var scope = provider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<WiredDbContext>();
            context.Orders.Add(new WiredOrder { Id = id, Name = "to delete" });
            await context.SaveChangesAsync();
        }

        // Act
        using (var scope = provider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<WiredDbContext>();
            var order = await context.Orders.SingleAsync(o => o.Id == id);
            context.Orders.Remove(order);
            await context.SaveChangesAsync();
        }

        // Assert
        using var verify = provider.CreateScope();
        var stored = await verify.ServiceProvider.GetRequiredService<WiredDbContext>().Orders
            .AsNoTracking()
            .SingleAsync(o => o.Id == id);
        stored.IsDeleted.ShouldBeTrue();
        stored.DeletedAtUtc.ShouldNotBeNull();
        stored.Name.ShouldBe("to delete");
    }

    [Fact]
    public async Task UseAuditing_AddAndModify_FillTheAuditColumns()
    {
        // Arrange
        await _fixture.EnsureSchemaCreatedAsync<WiredDbContext>();
        using var provider = BuildProvider();
        var id = Guid.NewGuid();

        // Act
        using (var scope = provider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<WiredDbContext>();
            context.Orders.Add(new WiredOrder { Id = id, Name = "audited" });
            await context.SaveChangesAsync();
        }

        using (var scope = provider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<WiredDbContext>();
            var order = await context.Orders.SingleAsync(o => o.Id == id);
            order.Name = "changed";
            await context.SaveChangesAsync();
        }

        // Assert
        using var verify = provider.CreateScope();
        var stored = await verify.ServiceProvider.GetRequiredService<WiredDbContext>().Orders
            .AsNoTracking()
            .SingleAsync(o => o.Id == id);
        stored.CreatedAtUtc.ShouldNotBe(default);
        stored.ModifiedAtUtc.ShouldNotBeNull();
    }

    private ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<WiredDbContext>(options => ConfigureProvider(options, _fixture.ConnectionString));
        services.AddEncinaEntityFrameworkCore<WiredDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseSoftDelete = true;
        });
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    public sealed class WiredOrder : IAuditableEntity, ISoftDeletableEntity
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? ModifiedAtUtc { get; set; }
        public string? ModifiedBy { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAtUtc { get; set; }
        public string? DeletedBy { get; set; }
    }

    public sealed class WiredDbContext(DbContextOptions<WiredDbContext> options) : DbContext(options)
    {
        public DbSet<WiredOrder> Orders => Set<WiredOrder>();

        // A table of its own: the shared SQL Server base schema already creates "Orders" with other columns.
        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.Entity<WiredOrder>().ToTable("InterceptorWiringOrders");
    }
}

/// <summary>The wiring tests on SQL Server.</summary>
[Trait("Category", "Integration")]
[Trait("Database", "SqlServer")]
[Collection("EFCore-SqlServer")]
public sealed class InterceptorWiringSqlServerTests(EFCoreSqlServerFixture fixture) : InterceptorWiringProviderTestsBase(fixture)
{
    protected override void ConfigureProvider(DbContextOptionsBuilder options, string connectionString) =>
        options.UseSqlServer(connectionString);
}

/// <summary>The wiring tests on PostgreSQL.</summary>
[Trait("Category", "Integration")]
[Trait("Database", "PostgreSQL")]
[Collection("EFCore-PostgreSQL")]
public sealed class InterceptorWiringPostgreSqlTests(EFCorePostgreSqlFixture fixture) : InterceptorWiringProviderTestsBase(fixture)
{
    protected override void ConfigureProvider(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString);
}

/// <summary>
/// The wiring tests on MySQL: skipped, not failed, by <see cref="EFCoreMySqlFixture"/> until Pomelo ships EF Core 10
/// support (#2450); the provider call is added with the other MySQL EF Core tests when it does.
/// </summary>
[Trait("Category", "Integration")]
[Trait("Database", "MySQL")]
[Collection("EFCore-MySQL")]
public sealed class InterceptorWiringMySqlTests(EFCoreMySqlFixture fixture) : InterceptorWiringProviderTestsBase(fixture)
{
    protected override void ConfigureProvider(DbContextOptionsBuilder options, string connectionString) =>
        throw new NotSupportedException("MySQL EF Core support requires Pomelo.EntityFrameworkCore.MySql for EF Core 10 (#2450).");
}
