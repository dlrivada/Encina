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

    // A pooled or factory context takes its options from the root provider, where the scoped store cannot be resolved
    // (and must not be: it would be one long-lived store over a shared context). The built-in store is built over
    // the context being saved instead, with or without scope validation (#5716).
    [Theory]
    [InlineData(ContextStyle.AddDbContextPool, true)]
    [InlineData(ContextStyle.AddDbContextPool, false)]
    [InlineData(ContextStyle.AddDbContextFactory, true)]
    [InlineData(ContextStyle.AddDbContextFactory, false)]
    public async Task UseAuditing_RootProviderContext_WritesTheLogRowThroughTheSavedContext(ContextStyle style, bool validateScopes)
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
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = validateScopes });
        using var scope = provider.CreateScope();
        await using var lease = CreateContext(style, scope.ServiceProvider);
        await lease.Context.Database.EnsureCreatedAsync();

        // Act
        lease.Context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "root" });
        await lease.Context.SaveChangesAsync();

        // Assert
        ScalarLong("SELECT COUNT(*) FROM AuditedDocs").ShouldBe(1);
        ScalarLong("SELECT COUNT(*) FROM AuditLogs").ShouldBe(1);
    }

    [Fact]
    public async Task UseAuditing_TwoContextTypes_TheRowsGoToTheDatabaseOfTheSavedContext()
    {
        // Arrange: the first registered context (WiringDbContext) is the one the shared DbContext service resolves to
        using var otherConnection = new SqliteConnection("DataSource=:memory:");
        otherConnection.Open();
        var services = NewServices();
        services.AddDbContext<WiringDbContext>(options => options.UseSqlite(_connection));
        services.AddDbContext<OtherDbContext>(options => options.UseSqlite(otherConnection));
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseAuditLogStore = true;
            config.AuditingOptions.LogChangesToStore = true;
        });
        services.AddEncinaEntityFrameworkCore<OtherDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseAuditLogStore = true;
            config.AuditingOptions.LogChangesToStore = true;
        });
        using var provider = Build(services);
        using var scope = provider.CreateScope();
        var first = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        var other = scope.ServiceProvider.GetRequiredService<OtherDbContext>();
        await first.Database.EnsureCreatedAsync();
        await other.Database.EnsureCreatedAsync();

        // Act
        other.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "other" });
        await other.SaveChangesAsync();

        // Assert
        ScalarLong(otherConnection, "SELECT COUNT(*) FROM AuditLogs").ShouldBe(1);
        ScalarLong("SELECT COUNT(*) FROM AuditLogs").ShouldBe(0);
    }

    [Fact]
    public async Task UseSoftDelete_RemovingAStubEntity_WritesOnlyTheSoftDeleteColumns()
    {
        // Arrange
        using var provider = BuildProvider(ContextStyle.AddDbContext, encinaFirst: true);
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await context.Database.EnsureCreatedAsync();
        var id = Guid.NewGuid();
        context.SoftDocs.Add(new SoftDoc { Id = id, Name = "keep me" });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        // Act: a stub carries only the key, every other property is its default
        context.SoftDocs.Remove(new SoftDoc { Id = id });
        await context.SaveChangesAsync();

        // Assert
        ScalarLong("SELECT IsDeleted FROM SoftDocs").ShouldBe(1);
        ScalarLong("SELECT COUNT(*) FROM SoftDocs WHERE Name = 'keep me'").ShouldBe(1);
    }

    [Fact]
    public async Task UseAuditing_CancelledSave_DoesNotLetALaterSaveLogTheCancelledChange()
    {
        // Arrange
        using var provider = BuildAuditLogProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await context.Database.EnsureCreatedAsync();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var first = new AuditedDoc { Id = Guid.NewGuid(), Name = "cancelled" };
        context.AuditedDocs.Add(first);
        await Should.ThrowAsync<OperationCanceledException>(() => context.SaveChangesAsync(cancelled.Token));
        context.Entry(first).State = EntityState.Detached;

        // Act
        context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "kept" });
        await context.SaveChangesAsync();

        // Assert
        ScalarLong("SELECT COUNT(*) FROM AuditedDocs").ShouldBe(1);
        ScalarLong("SELECT COUNT(*) FROM AuditLogs").ShouldBe(1);
    }

    [Fact]
    public async Task UseAuditing_FailedSave_DoesNotLetALaterSaveLogTheFailedChange()
    {
        // Arrange
        using var provider = BuildAuditLogProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await context.Database.EnsureCreatedAsync();
        var id = Guid.NewGuid();
        context.AuditedDocs.Add(new AuditedDoc { Id = id, Name = "first" });
        await context.SaveChangesAsync();
        var duplicate = new AuditedDoc { Id = id, Name = "duplicate" };
        context.ChangeTracker.Clear();
        context.AuditedDocs.Add(duplicate);
        await Should.ThrowAsync<DbUpdateException>(() => context.SaveChangesAsync());
        context.Entry(duplicate).State = EntityState.Detached;

        // Act
        context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "second" });
        await context.SaveChangesAsync();

        // Assert: one row for each saved document, none for the failed one
        ScalarLong("SELECT COUNT(*) FROM AuditLogs").ShouldBe(2);
    }

    [Fact]
    public async Task UseAuditing_FirstFailingStoreEntry_DoesNotDropTheRestOfTheBatch()
    {
        // Arrange: the custom store fails on its first entry only
        var services = NewServices();
        services.AddDbContext<WiringDbContext>(options => options.UseSqlite(_connection));
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseAuditLogStore = true;
            config.AuditingOptions.LogChangesToStore = true;
        });
        var calls = 0;
        var store = Substitute.For<IAuditLogStore>();
        store.LogAsync(Arg.Any<AuditLogEntry>(), Arg.Any<CancellationToken>()).Returns(_ =>
        {
            calls++;
            return calls == 1 ? Task.FromException(new InvalidOperationException("store down")) : Task.CompletedTask;
        });
        services.AddScoped(_ => store);
        using var provider = Build(services);
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await context.Database.EnsureCreatedAsync();

        // Act
        context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "a" });
        context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "b" });
        await context.SaveChangesAsync();

        // Assert: the first failure did not drop the second entry
        calls.ShouldBe(2);
        ScalarLong("SELECT COUNT(*) FROM AuditedDocs").ShouldBe(2);
    }

    [Fact]
    public async Task StartupCheck_DerivedContextRegisteredByItsImplementationType_FailsNamingTheOption()
    {
        // Arrange: AddDbContext<TService, TImplementation> keeps the configurations of the implementation type only
        var services = NewServices();
        services.AddDbContext<WiringDbContext, DerivedWiringDbContext>(options => options.UseSqlite(_connection));
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config => config.UseSoftDelete = true);
        using var provider = Build(services);

        // Act
        var check = provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>().Single();
        var failure = await Should.ThrowAsync<InvalidOperationException>(() => check.StartAsync(CancellationToken.None));

        // Assert
        failure.Message.ShouldContain("UseSoftDelete");
    }

    [Fact]
    public async Task StartupCheck_LogChangesToStoreWithoutAStore_FailsNamingTheOption()
    {
        // Arrange
        var services = NewServices();
        services.AddDbContext<WiringDbContext>(options => options.UseSqlite(_connection));
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.AuditingOptions.LogChangesToStore = true;
        });
        using var provider = Build(services);

        // Act
        var check = provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>().Single();
        var failure = await Should.ThrowAsync<InvalidOperationException>(() => check.StartAsync(CancellationToken.None));

        // Assert
        failure.Message.ShouldContain("LogChangesToStore");
    }

    [Fact]
    public async Task StartupCheck_EveryEnabledOptionWired_Passes()
    {
        // Arrange
        using var provider = BuildAuditLogProvider();
        var check = provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>().Single();

        // Act and assert
        await check.StartAsync(CancellationToken.None);
        await check.StopAsync(CancellationToken.None);
    }

    private ServiceProvider BuildAuditLogProvider()
    {
        var services = NewServices();
        services.AddDbContext<WiringDbContext>(options => options.UseSqlite(_connection));
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseSoftDelete = true;
            config.UseAuditLogStore = true;
            config.AuditingOptions.LogChangesToStore = true;
        });
        return Build(services);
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

    private long ScalarLong(string sql) => ScalarLong(_connection, sql);

    private static long ScalarLong(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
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

    public class WiringDbContext : DbContext
    {
        public WiringDbContext(DbContextOptions<WiringDbContext> options) : base(options)
        {
        }

        protected WiringDbContext(DbContextOptions options) : base(options)
        {
        }

        public DbSet<SoftDoc> SoftDocs => Set<SoftDoc>();
        public DbSet<AuditedDoc> AuditedDocs => Set<AuditedDoc>();

        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.ApplyConfiguration(new AuditLogEntryEntityConfiguration());
    }

    public sealed class DerivedWiringDbContext(DbContextOptions<DerivedWiringDbContext> options) : WiringDbContext(options);

    public sealed class OtherDbContext(DbContextOptions<OtherDbContext> options) : DbContext(options)
    {
        public DbSet<AuditedDoc> AuditedDocs => Set<AuditedDoc>();

        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.ApplyConfiguration(new AuditLogEntryEntityConfiguration());
    }
}
