using Encina.DomainModeling.Auditing;
using Encina.EntityFrameworkCore;
using Encina.EntityFrameworkCore.Auditing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Time.Testing;
using AuditedDoc = Encina.UnitTests.EntityFrameworkCore.InterceptorWiringRegistrationTests.AuditedDoc;
using ContextStyle = Encina.UnitTests.EntityFrameworkCore.InterceptorWiringRegistrationTests.ContextStyle;
using WiringDbContext = Encina.UnitTests.EntityFrameworkCore.InterceptorWiringRegistrationTests.WiringDbContext;

namespace Encina.UnitTests.EntityFrameworkCore;

/// <summary>
/// Proves the audit log write (#5612, #2477): per-context pending entries, the audit log store written through the
/// saved context, failed and cancelled saves that leave no stale entries behind, and the start check of the audit
/// log, all through the real <c>AddEncinaEntityFrameworkCore</c> registration against a real SQLite database.
/// The provider is built with <c>ValidateOnBuild</c> and <c>ValidateScopes</c> unless a test says otherwise.
/// </summary>
public sealed class InterceptorAuditLogTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection;

    public InterceptorAuditLogTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    public void Dispose()
    {
        _connection.Dispose();
        GC.SuppressFinalize(this);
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
    public async Task StartupCheck_ContextThatDoesNotMapTheAuditLog_FailsNamingTheOption()
    {
        // Arrange
        var services = NewServices();
        services.AddDbContext<UnmappedDbContext>(options => options.UseSqlite(_connection));
        services.AddEncinaEntityFrameworkCore<UnmappedDbContext>(config =>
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
        failure.Message.ShouldContain("AuditLogEntryEntity");
    }

    [Theory]
    [InlineData(ContextStyle.AddDbContextPool)]
    [InlineData(ContextStyle.AddDbContextFactory)]
    public async Task StartupCheck_RootProviderContextWithOnlyACustomStore_FailsNamingTheOption(ContextStyle style)
    {
        // Arrange
        var services = NewServices();
        AddContextOf(services, style);
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.AuditingOptions.LogChangesToStore = true;
        });
        services.AddScoped(_ => Substitute.For<IAuditLogStore>());
        using var provider = Build(services);

        // Act
        var check = provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>().Single();
        var failure = await Should.ThrowAsync<InvalidOperationException>(() => check.StartAsync(CancellationToken.None));

        // Assert
        failure.Message.ShouldContain("UseAuditLogStore");
    }

    [Theory]
    [InlineData(ContextStyle.AddDbContextPool)]
    [InlineData(ContextStyle.AddDbContextFactory)]
    public async Task StartupCheck_RootProviderContextWithTheBuiltInStore_Passes(ContextStyle style)
    {
        // Arrange
        var services = NewServices();
        AddContextOf(services, style);
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseAuditLogStore = true;
            config.AuditingOptions.LogChangesToStore = true;
        });
        using var provider = Build(services);

        // Act and assert
        await provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>().Single().StartAsync(CancellationToken.None);
    }

    [Fact]
    public async Task UseAuditing_BuiltInStoreFails_DetachesTheStaleAuditRowAndKeepsTheBusinessRow()
    {
        // Arrange
        using var provider = BuildAuditLogProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await context.Database.EnsureCreatedAsync();
        await context.Database.ExecuteSqlRawAsync("DROP TABLE AuditLogs");

        // Act
        context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "kept" });
        await context.SaveChangesAsync();

        // Assert
        ScalarLong("SELECT COUNT(*) FROM AuditedDocs").ShouldBe(1);
        context.ChangeTracker.Entries<AuditLogEntryEntity>().ShouldBeEmpty();
    }

    [Fact]
    public async Task UseAuditing_CallerCancelsAfterTheCommit_StillWritesTheAuditRows()
    {
        // Arrange: the application's interceptor runs first and cancels the caller's token once the save is committed
        using var cancellation = new CancellationTokenSource();
        var services = NewServices();
        services.AddDbContext<WiringDbContext>(options => options
            .UseSqlite(_connection)
            .AddInterceptors(new CancelAfterSaveInterceptor(cancellation)));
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
        context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "logged" });
        await context.SaveChangesAsync(cancellation.Token);

        // Assert
        cancellation.IsCancellationRequested.ShouldBeTrue();
        ScalarLong("SELECT COUNT(*) FROM AuditLogs").ShouldBe(1);
    }

    [Fact]
    public async Task UseAuditing_SaveThatDoesNotAcceptItsChanges_WritesNoAuditRowsAndNoDuplicates()
    {
        // Arrange
        using var provider = BuildAuditLogProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await context.Database.EnsureCreatedAsync();

        // Act
        context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "unaccepted" });
        await context.SaveChangesAsync(acceptAllChangesOnSuccess: false);

        // Assert: the entity is stored once, and no audit row is written through the context that still tracks it
        ScalarLong("SELECT COUNT(*) FROM AuditedDocs").ShouldBe(1);
        ScalarLong("SELECT COUNT(*) FROM AuditLogs").ShouldBe(0);
    }

    [Fact]
    public async Task UseAuditing_SaveAbortedByALaterInterceptor_DoesNotLeakItsEntriesIntoTheNextSave()
    {
        // Arrange: the application's interceptor runs after the audit one and aborts the first save
        var abort = new AbortOnceInterceptor();
        var services = NewServices();
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseAuditLogStore = true;
            config.AuditingOptions.LogChangesToStore = true;
        });
        services.AddDbContext<WiringDbContext>(options => options.UseSqlite(_connection).AddInterceptors(abort));
        using var provider = Build(services);
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await context.Database.EnsureCreatedAsync();
        var aborted = new AuditedDoc { Id = Guid.NewGuid(), Name = "aborted" };
        context.AuditedDocs.Add(aborted);
        await Should.ThrowAsync<InvalidOperationException>(() => context.SaveChangesAsync());
        context.Entry(aborted).State = EntityState.Detached;

        // Act
        context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "next" });
        await context.SaveChangesAsync();

        // Assert
        ScalarLong("SELECT COUNT(*) FROM AuditLogs").ShouldBe(1);
    }

    [Fact]
    public async Task UseAuditing_StoreThatCannotBeBuilt_DoesNotAbortTheBusinessSave()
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
        services.AddScoped<IAuditLogStore>(_ => throw new InvalidOperationException("the store constructor throws"));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await context.Database.EnsureCreatedAsync();

        // Act
        context.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "kept" });
        await context.SaveChangesAsync();

        // Assert
        ScalarLong("SELECT COUNT(*) FROM AuditedDocs").ShouldBe(1);
    }

    [Fact]
    public async Task UseAuditing_FailedSaveOfAnotherContext_LeavesThePendingEntriesOfThisOneIntact()
    {
        // Arrange: while context B is between SavingChanges and SavedChanges, context A fails a save
        var nested = new NestedSaveInterceptor();
        var services = NewServices();
        services.AddEncinaEntityFrameworkCore<WiringDbContext>(config =>
        {
            config.UseAuditing = true;
            config.UseAuditLogStore = true;
            config.AuditingOptions.LogChangesToStore = true;
        });
        services.AddDbContext<WiringDbContext>(options => options.UseSqlite(_connection).AddInterceptors(nested));
        using var provider = Build(services);
        using var scope = provider.CreateScope();
        var contextB = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await contextB.Database.EnsureCreatedAsync();
        var contextA = new WiringDbContext(scope.ServiceProvider.GetRequiredService<DbContextOptions<WiringDbContext>>());
        var duplicateId = Guid.NewGuid();
        contextA.AuditedDocs.Add(new AuditedDoc { Id = duplicateId, Name = "first" });
        await contextA.SaveChangesAsync();
        contextA.ChangeTracker.Clear();
        nested.Trigger = contextB;
        nested.Action = async () =>
        {
            contextA.AuditedDocs.Add(new AuditedDoc { Id = duplicateId, Name = "duplicate" });
            await Should.ThrowAsync<DbUpdateException>(() => contextA.SaveChangesAsync());
        };

        // Act
        contextB.AuditedDocs.Add(new AuditedDoc { Id = Guid.NewGuid(), Name = "b" });
        await contextB.SaveChangesAsync();

        // Assert: one audit row for A's first save and one for B's save
        ScalarLong("SELECT COUNT(*) FROM AuditLogs").ShouldBe(2);
        await contextA.DisposeAsync();
    }

    [Fact]
    public async Task AuditLogIndexFilters_QuoteTheColumnIdentifiers()
    {
        // Arrange
        using var provider = BuildAuditLogProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WiringDbContext>();
        await Task.CompletedTask;

        // Act
        var filters = context.GetService<IDesignTimeModel>().Model
            .FindEntityType(typeof(AuditLogEntryEntity))!
            .GetIndexes()
            .Select(index => index.GetFilter())
            .OfType<string>()
            .ToList();

        // Assert: PostgreSQL folds an unquoted identifier to lower case, so the filters must be quoted
        filters.ShouldContain("\"UserId\" IS NOT NULL");
        filters.ShouldContain("\"CorrelationId\" IS NOT NULL");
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

    private void AddContextOf(IServiceCollection services, ContextStyle style)
    {
        if (style == ContextStyle.AddDbContextPool)
        {
            services.AddDbContextPool<WiringDbContext>(o => o.UseSqlite(_connection));
        }
        else
        {
            services.AddDbContextFactory<WiringDbContext>(o => o.UseSqlite(_connection));
        }
    }

    private sealed class CancelAfterSaveInterceptor(CancellationTokenSource cancellation) : SaveChangesInterceptor
    {
        public override ValueTask<int> SavedChangesAsync(
            SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            cancellation.Cancel();
            return ValueTask.FromResult(result);
        }
    }

    private sealed class AbortOnceInterceptor : SaveChangesInterceptor
    {
        private bool _aborted;

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (_aborted)
            {
                return ValueTask.FromResult(result);
            }

            _aborted = true;
            throw new InvalidOperationException("aborted by a later interceptor");
        }
    }

    private sealed class NestedSaveInterceptor : SaveChangesInterceptor
    {
        public DbContext? Trigger { get; set; }

        public Func<Task>? Action { get; set; }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            var action = Action;
            if (action is not null && ReferenceEquals(eventData.Context, Trigger))
            {
                Action = null;
                await action();
            }

            return result;
        }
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

    private static ServiceCollection NewServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
        return services;
    }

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

    public sealed class UnmappedDbContext(DbContextOptions<UnmappedDbContext> options) : DbContext(options)
    {
        public DbSet<AuditedDoc> AuditedDocs => Set<AuditedDoc>();
    }

    public sealed class OtherDbContext(DbContextOptions<OtherDbContext> options) : DbContext(options)
    {
        public DbSet<AuditedDoc> AuditedDocs => Set<AuditedDoc>();

        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.ApplyConfiguration(new AuditLogEntryEntityConfiguration());
    }
}
