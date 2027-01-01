using Encina.DomainModeling;
using Encina.DomainModeling.Auditing;
using Encina.EntityFrameworkCore;
using Encina.EntityFrameworkCore.Auditing;
using Encina.EntityFrameworkCore.SoftDelete;
using Encina.Testing.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Time.Testing;

namespace Encina.UnitTests.EntityFrameworkCore;

/// <summary>
/// Proves that the <c>UseAuditing</c> and <c>UseSoftDelete</c> interceptors are attached to the <see cref="DbContext"/>
/// by <c>AddEncinaEntityFrameworkCore</c> alone (#5612), and that the start check accepts or rejects the configuration.
/// The contexts come from <c>AddDbContext</c>, <c>AddDbContextPool</c> or <c>AddDbContextFactory</c>, in either
/// registration order, against a real SQLite database. The provider is built with <c>ValidateOnBuild</c> and <c>ValidateScopes</c>.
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
    public async Task StartupCheck_LogChangesToStore_IsRejectedUntilTheAuditLogWriteLands()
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
        using var provider = Build(services);

        // Act
        var check = provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>().Single();
        var failure = await Should.ThrowAsync<InvalidOperationException>(() => check.StartAsync(CancellationToken.None));

        // Assert
        failure.Message.ShouldContain("LogChangesToStore");
        failure.Message.ShouldContain("2477");
    }

    [Fact]
    public async Task StartupCheck_EveryEnabledOptionWired_Passes()
    {
        // Arrange
        using var provider = BuildAuditAndSoftDeleteProvider();
        var check = provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>().Single();

        // Act and assert
        await check.StartAsync(CancellationToken.None);
        await check.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartupCheck_OptionsThatCannotBeBuiltAtStart_DoNotStopTheHost()
    {
        // Arrange: the options lambda needs a service that only a request would provide
        var services = NewServices();
        services.AddDbContext<WiringDbContext>((sp, options) =>
        {
            sp.GetRequiredService<MissingPerRequestService>();
            options.UseSqlite(_connection);
        });
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config => config.UseSoftDelete = true);
        using var provider = Build(services);

        // Act and assert
        await provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>().Single().StartAsync(CancellationToken.None);
    }

    [Fact]
    public void RegisteringEncinaTwice_KeepsOneCheckWithTheLastExpectations()
    {
        // Arrange
        var services = NewServices();
        services.AddDbContext<WiringDbContext>(options => options.UseSqlite(_connection));

        // Act
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config => config.UseSoftDelete = true);
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseSoftDelete = true;
            config.UseAuditing = true;
        });

        // Assert
        using var provider = Build(services);
        provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>().Count().ShouldBe(1);
        provider.GetRequiredService<InterceptorWiringExpectations<WiringDbContext>>().Auditing.ShouldBeTrue();
    }

    private sealed class MissingPerRequestService;

    [Fact]
    public async Task UseSoftDelete_RemovingAnEntityWithAnOwnedType_KeepsTheOwnedValuesWithTheirOwner()
    {
        // Arrange
        using var provider = BuildAuditAndSoftDeleteProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await context.Database.EnsureCreatedAsync();
        var id = Guid.NewGuid();
        context.OwnedDocs.Add(new OwnedDoc { Id = id, Home = new HomeAddress { City = "Madrid" } });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        // Act
        var tracked = await context.OwnedDocs.SingleAsync(doc => doc.Id == id);
        context.OwnedDocs.Remove(tracked);
        await context.SaveChangesAsync();

        // Assert: the owner is soft-deleted and its owned values are not erased
        ScalarLong("SELECT IsDeleted FROM OwnedDocs").ShouldBe(1);
        ScalarString("SELECT Home_City FROM OwnedDocs").ShouldBe("Madrid");
    }

    [Fact]
    public async Task UseSoftDelete_EqualOwnedValueRemovedFromAnotherOwner_IsStillDeleted()
    {
        // Arrange: two owners whose owned collections hold equal (but distinct) values
        using var provider = BuildAuditAndSoftDeleteProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await context.Database.EnsureCreatedAsync();
        var first = new OwnedDoc { Id = Guid.NewGuid(), Others = [new HomeAddress { City = "Madrid" }] };
        var second = new OwnedDoc { Id = Guid.NewGuid(), Others = [new HomeAddress { City = "Madrid" }] };
        context.OwnedDocs.AddRange(first, second);
        await context.SaveChangesAsync();

        // Act: soft-delete the first owner and remove the equal value from the second owner's collection
        context.OwnedDocs.Remove(first);
        second.Others.RemoveAt(0);
        await context.SaveChangesAsync();

        // Assert: the first owner keeps its value, the removal for the second owner still happened
        ScalarLong("SELECT COUNT(*) FROM OwnedDocs_Others").ShouldBe(1);
        ScalarLong("SELECT IsDeleted FROM OwnedDocs WHERE IsDeleted = 1").ShouldBe(1);
    }

    [Fact]
    public async Task RegisteringEncinaTwice_ASecondCallWithoutAuditing_KeepsTheAuditExpectations()
    {
        // Arrange: the first call enables the audit log write (rejected here), the second only soft delete
        var services = NewServices();
        services.AddDbContext<WiringDbContext>(options => options.UseSqlite(_connection));
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseAuditLogStore = true;
            config.AuditingOptions.LogChangesToStore = true;
        });
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config => config.UseSoftDelete = true);
        using var provider = Build(services);

        // Act
        var check = provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>().Single();
        var failure = await Should.ThrowAsync<InvalidOperationException>(() => check.StartAsync(CancellationToken.None));

        // Assert: the audit interceptor of the first call is still attached, so its rejection stays
        failure.Message.ShouldContain("LogChangesToStore");
        provider.GetRequiredService<InterceptorWiringExpectations<WiringDbContext>>().SoftDelete.ShouldBeTrue();
    }

    [Fact]
    public async Task UseAuditing_ModifiedWithoutAUser_ClearsModifiedByAndCreatedBy()
    {
        // Arrange: one user adds, another modifies, then an operation without a user modifies
        var accessor = Substitute.For<IRequestContextAccessor>();
        accessor.RequestContext.Returns(TestRequestContext.For(TestIdentity.User("alice")));
        var services = NewServices();
        services.AddSingleton(accessor);
        services.AddDbContext<WiringDbContext>(options => options.UseSqlite(_connection));
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config => config.UseAuditing = true);
        using var provider = Build(services);
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await context.Database.EnsureCreatedAsync();
        var doc = new AuditedDoc { Id = Guid.NewGuid(), Name = "doc" };
        context.AuditedDocs.Add(doc);
        await context.SaveChangesAsync();
        accessor.RequestContext.Returns(TestRequestContext.For(TestIdentity.User("bob")));
        doc.Name = "by bob";
        await context.SaveChangesAsync();
        doc.ModifiedBy.ShouldBe("bob");
        accessor.RequestContext.Returns((IRequestContext?)null);

        // Act
        doc.Name = "by nobody";
        var stale = new AuditedDoc { Id = Guid.NewGuid(), Name = "stale", CreatedBy = "stale user" };
        context.AuditedDocs.Add(stale);
        await context.SaveChangesAsync();

        // Assert: with no user the fields are null, as the interceptor's documentation says
        doc.ModifiedBy.ShouldBeNull();
        doc.CreatedBy.ShouldBe("alice");
        stale.CreatedBy.ShouldBeNull();
    }

    private ServiceProvider BuildAuditAndSoftDeleteProvider()
    {
        var services = NewServices();
        services.AddDbContext<WiringDbContext>(options => options.UseSqlite(_connection));
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseSoftDelete = true;
        });
        return Build(services);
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

    private string? ScalarString(string sql)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToString(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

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
        public DbSet<OwnedDoc> OwnedDocs => Set<OwnedDoc>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfiguration(new AuditLogEntryEntityConfiguration());
            modelBuilder.Entity<OwnedDoc>().OwnsOne(doc => doc.Home);
            modelBuilder.Entity<OwnedDoc>().OwnsMany(doc => doc.Others, owned =>
            {
                owned.Property<int>("Id");
                owned.HasKey("Id");
            });
        }
    }

    public sealed class OwnedDoc : ISoftDeletableEntity
    {
        public Guid Id { get; set; }
        public HomeAddress Home { get; set; } = new();
        public List<HomeAddress> Others { get; set; } = [];
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAtUtc { get; set; }
        public string? DeletedBy { get; set; }
    }

    // Equal by value, like the value objects of Encina.DomainModeling: two distinct instances with the same city are equal.
    public sealed class HomeAddress : IEquatable<HomeAddress>
    {
        public string City { get; set; } = string.Empty;

        public bool Equals(HomeAddress? other) => other is not null && City == other.City;

        public override bool Equals(object? obj) => Equals(obj as HomeAddress);

        public override int GetHashCode() => City.GetHashCode(StringComparison.Ordinal);
    }

    public sealed class DerivedWiringDbContext(DbContextOptions<DerivedWiringDbContext> options) : WiringDbContext(options);
}
