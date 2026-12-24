using Encina.DomainModeling;
using Encina.DomainModeling.Auditing;
using Encina.EntityFrameworkCore;
using Encina.EntityFrameworkCore.Auditing;
using Encina.EntityFrameworkCore.SoftDelete;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Time.Testing;

namespace Encina.UnitTests.EntityFrameworkCore;

/// <summary>
/// Proves that <c>UseAuditing</c> and <c>UseSoftDelete</c> reach the <see cref="DbContext"/> through
/// <c>AddEncinaEntityFrameworkCore</c> alone (#5612): nothing is attached by hand, the context comes from
/// <c>AddDbContext</c>, <c>AddDbContextPool</c> or <c>AddDbContextFactory</c>, in either registration order,
/// against a real SQLite database. The provider is built with <c>ValidateOnBuild</c> and <c>ValidateScopes</c>.
/// </summary>
public sealed class InterceptorWiringRegistrationTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection;

    public InterceptorWiringRegistrationTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    public void Dispose()
    {
        _connection.Dispose();
        GC.SuppressFinalize(this);
    }

    public enum ContextStyle
    {
        AddDbContext,
        AddDbContextPool,
        AddDbContextFactory
    }

    public static TheoryData<ContextStyle, bool> Registrations => new()
    {
        { ContextStyle.AddDbContext, true },
        { ContextStyle.AddDbContext, false },
        { ContextStyle.AddDbContextPool, true },
        { ContextStyle.AddDbContextPool, false },
        { ContextStyle.AddDbContextFactory, true },
        { ContextStyle.AddDbContextFactory, false },
    };

    [Theory]
    [MemberData(nameof(Registrations))]
    public async Task UseSoftDelete_RemoveAndSave_KeepsTheRowMarkedAsDeleted(ContextStyle style, bool encinaFirst)
    {
        // Arrange
        using var provider = BuildProvider(style, encinaFirst);
        using var scope = provider.CreateScope();
        await using var lease = CreateContext(style, scope.ServiceProvider);
        await lease.Context.Database.EnsureCreatedAsync();
        var doc = new SoftDoc { Id = Guid.NewGuid(), Name = "to delete" };
        lease.Context.SoftDocs.Add(doc);
        await lease.Context.SaveChangesAsync();

        // Act
        lease.Context.SoftDocs.Remove(doc);
        await lease.Context.SaveChangesAsync();

        // Assert
        ScalarLong("SELECT COUNT(*) FROM SoftDocs").ShouldBe(1);
        ScalarLong("SELECT IsDeleted FROM SoftDocs").ShouldBe(1);
        doc.DeletedAtUtc.ShouldBe(Now.UtcDateTime);
    }

    [Theory]
    [MemberData(nameof(Registrations))]
    public async Task UseAuditing_AddAndSave_FillsTheAuditedProperties(ContextStyle style, bool encinaFirst)
    {
        // Arrange
        using var provider = BuildProvider(style, encinaFirst);
        using var scope = provider.CreateScope();
        await using var lease = CreateContext(style, scope.ServiceProvider);
        await lease.Context.Database.EnsureCreatedAsync();
        var doc = new AuditedDoc { Id = Guid.NewGuid(), Name = "audited" };

        // Act
        lease.Context.AuditedDocs.Add(doc);
        await lease.Context.SaveChangesAsync();

        // Assert
        doc.CreatedAtUtc.ShouldBe(Now.UtcDateTime);
    }

    [Fact]
    public void ApplicationAlreadyAttachedTheInterceptor_TheContextHasItOnce()
    {
        // Arrange
        var services = NewServices();
        services.AddDbContext<WiringDbContext>((sp, options) => options
            .UseSqlite(_connection)
            .AddInterceptors(sp.GetRequiredService<SoftDeleteInterceptor>()));

        // Act
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config => config.UseSoftDelete = true);

        // Assert
        CountInterceptors<SoftDeleteInterceptor>(services).ShouldBe(1);
    }

    [Fact]
    public void EncinaRegisteredTwice_TheContextHasEachInterceptorOnce()
    {
        // Arrange
        var services = NewServices();
        services.AddDbContext<WiringDbContext>(options => options.UseSqlite(_connection));

        // Act
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config => config.UseSoftDelete = true);
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config => config.UseSoftDelete = true);

        // Assert
        CountInterceptors<SoftDeleteInterceptor>(services).ShouldBe(1);
    }

    [Fact]
    public async Task UseAuditing_WithTheAuditLogStore_WritesOneLogRowPerChange()
    {
        // Arrange: no ValidateOnBuild, the way a production host without validation builds it
        var services = NewServices();
        services.AddDbContext<WiringDbContext>(options => options.UseSqlite(_connection));
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseAuditLogStore = true;
            config.AuditingOptions.LogChangesToStore = true;
        });
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await context.Database.EnsureCreatedAsync();

        // Act
        context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "logged" });
        await context.SaveChangesAsync();

        // Assert
        ScalarLong("SELECT COUNT(*) FROM AuditLogs").ShouldBe(1);
    }

    [Fact]
    public void UseAuditing_WithTheAuditLogStore_SynchronousSaveWritesOneLogRowPerChange()
    {
        // Arrange
        var services = NewServices();
        services.AddDbContext<WiringDbContext>(options => options.UseSqlite(_connection));
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseAuditLogStore = true;
            config.AuditingOptions.LogChangesToStore = true;
        });
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        context.Database.EnsureCreated();

        // Act
        context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "logged" });
        context.SaveChanges();

        // Assert
        ScalarLong("SELECT COUNT(*) FROM AuditLogs").ShouldBe(1);
    }

    [Fact]
    public async Task UseAuditingAndSoftDelete_WithTheAuditLogStore_AsyncSaveWritesOneLogRowPerChange()
    {
        // Arrange: two save interceptors make EF Core run them through its composite interceptor, which is async
        var services = NewServices();
        services.AddDbContext<WiringDbContext>(options => options.UseSqlite(_connection));
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseSoftDelete = true;
            config.UseAuditLogStore = true;
            config.AuditingOptions.LogChangesToStore = true;
        });
        using var provider = Build(services);
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await context.Database.EnsureCreatedAsync();

        // Act
        context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "logged" });
        await context.SaveChangesAsync();

        // Assert
        ScalarLong("SELECT COUNT(*) FROM AuditLogs").ShouldBe(1);
    }

    [Fact]
    public void UseAuditing_SynchronousSaveWithAFailingStore_KeepsTheSavedRowAndLogsTheFailure()
    {
        // Arrange
        var services = NewServices();
        services.AddDbContext<WiringDbContext>(options => options.UseSqlite(_connection));
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseAuditLogStore = true;
            config.AuditingOptions.LogChangesToStore = true;
            config.AuditingOptions.LogAuditChanges = true;
        });
        var failingStore = Substitute.For<IAuditLogStore>();
        failingStore.LogAsync(Arg.Any<AuditLogEntry>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("store down")));
        services.AddScoped(_ => failingStore);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        context.Database.EnsureCreated();

        // Act
        context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "kept" });
        context.SaveChanges();

        // Assert
        ScalarLong("SELECT COUNT(*) FROM AuditedDocs").ShouldBe(1);
        failingStore.ReceivedCalls().ShouldNotBeEmpty();
    }

    // Pins a known limitation: a pooled context takes its options from the root provider, so the scoped store cannot
    // be resolved for it (scope validation refuses it); the save succeeds and the log rows are not written.
    [Fact]
    public async Task UseAuditing_PooledContextWithTheAuditLogStore_SavesButWritesNoLogRows()
    {
        // Arrange
        var services = NewServices();
        services.AddDbContextPool<WiringDbContext>(options => options.UseSqlite(_connection));
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseAuditLogStore = true;
            config.AuditingOptions.LogChangesToStore = true;
        });
        using var provider = Build(services);
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await context.Database.EnsureCreatedAsync();

        // Act
        context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "pooled" });
        await context.SaveChangesAsync();

        // Assert
        ScalarLong("SELECT COUNT(*) FROM AuditedDocs").ShouldBe(1);
        ScalarLong("SELECT COUNT(*) FROM AuditLogs").ShouldBe(0);
    }

    // Without scope validation nothing stops the root provider from building a scoped store: it must still never be
    // used, because it would be one long-lived store over a context shared across threads (#5716).
    [Theory]
    [InlineData(ContextStyle.AddDbContextPool)]
    [InlineData(ContextStyle.AddDbContextFactory)]
    public async Task UseAuditing_RootProviderContextWithoutScopeValidation_NeverUsesTheScopedStore(ContextStyle style)
    {
        // Arrange
        var services = NewServices();
        if (style == ContextStyle.AddDbContextPool)
        {
            services.AddDbContextPool<WiringDbContext>(options => options.UseSqlite(_connection));
        }
        else
        {
            services.AddDbContextFactory<WiringDbContext>(options => options.UseSqlite(_connection));
        }

        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseAuditLogStore = true;
            config.AuditingOptions.LogChangesToStore = true;
        });
        var recordingStore = Substitute.For<IAuditLogStore>();
        services.AddScoped(_ => recordingStore);
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = false });
        using var scope = provider.CreateScope();
        await using var lease = CreateContext(style, scope.ServiceProvider);
        await lease.Context.Database.EnsureCreatedAsync();

        // Act
        lease.Context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "root" });
        await lease.Context.SaveChangesAsync();

        // Assert
        ScalarLong("SELECT COUNT(*) FROM AuditedDocs").ShouldBe(1);
        recordingStore.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task UseAuditing_LogChangesToStoreWithoutAStore_SavesWithoutLogRows()
    {
        // Arrange
        var services = NewServices();
        services.AddDbContext<WiringDbContext>(options => options.UseSqlite(_connection));
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.AuditingOptions.LogChangesToStore = true;
        });
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await context.Database.EnsureCreatedAsync();

        // Act
        context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "unlogged" });
        await context.SaveChangesAsync();

        // Assert
        ScalarLong("SELECT COUNT(*) FROM AuditedDocs").ShouldBe(1);
        ScalarLong("SELECT COUNT(*) FROM AuditLogs").ShouldBe(0);
    }

    private static int CountInterceptors<TInterceptor>(IServiceCollection services)
    {
        using var provider = Build(services);
        using var scope = provider.CreateScope();
        return scope.ServiceProvider.GetRequiredService<DbContextOptions<WiringDbContext>>()
            .FindExtension<CoreOptionsExtension>()!
            .Interceptors!
            .OfType<TInterceptor>()
            .Count();
    }

    private static ServiceCollection NewServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
        return services;
    }

    private ServiceProvider BuildProvider(ContextStyle style, bool encinaFirst)
    {
        var services = NewServices();

        void AddEncina() => services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseSoftDelete = true;
        });

        void AddContext()
        {
            switch (style)
            {
                case ContextStyle.AddDbContext:
                    services.AddDbContext<WiringDbContext>(o => o.UseSqlite(_connection));
                    break;
                case ContextStyle.AddDbContextPool:
                    services.AddDbContextPool<WiringDbContext>(o => o.UseSqlite(_connection));
                    break;
                default:
                    services.AddDbContextFactory<WiringDbContext>(o => o.UseSqlite(_connection));
                    break;
            }
        }

        if (encinaFirst)
        {
            AddEncina();
            AddContext();
        }
        else
        {
            AddContext();
            AddEncina();
        }

        return Build(services);
    }

    private static ServiceProvider Build(IServiceCollection services) =>
        services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

    private static ContextLease CreateContext(ContextStyle style, IServiceProvider scopeProvider) =>
        style == ContextStyle.AddDbContextFactory
            ? new ContextLease(scopeProvider.GetRequiredService<IDbContextFactory<WiringDbContext>>().CreateDbContext())
            : new ContextLease(scopeProvider.GetRequiredService<WiringDbContext>());

    private long ScalarLong(string sql)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private sealed class ContextLease(WiringDbContext context) : IAsyncDisposable
    {
        public WiringDbContext Context { get; } = context;

        public ValueTask DisposeAsync() => Context.DisposeAsync();
    }

    public sealed class SoftDoc : ISoftDeletableEntity
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAtUtc { get; set; }
        public string? DeletedBy { get; set; }
    }

    public sealed class AuditedDoc : IAuditableEntity
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? ModifiedAtUtc { get; set; }
        public string? ModifiedBy { get; set; }
    }

    public sealed class WiringDbContext(DbContextOptions<WiringDbContext> options) : DbContext(options)
    {
        public DbSet<SoftDoc> SoftDocs => Set<SoftDoc>();
        public DbSet<AuditedDoc> AuditedDocs => Set<AuditedDoc>();

        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.ApplyConfiguration(new AuditLogEntryEntityConfiguration());
    }
}
