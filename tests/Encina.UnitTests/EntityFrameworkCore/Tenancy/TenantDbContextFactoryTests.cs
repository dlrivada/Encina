using Encina.EntityFrameworkCore.Tenancy;
using Encina.Tenancy;
using Encina.Testing.Shouldly;
using LanguageExt;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Encina.UnitTests.EntityFrameworkCore.Tenancy;

/// <summary>
/// Unit tests for <see cref="TenantDbContextFactory{TContext}"/>.
/// </summary>
public sealed class TenantDbContextFactoryTests
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ITenantProvider _tenantProvider;
    private readonly ITenantStore _tenantStore;
    private readonly IOptions<TenancyOptions> _tenancyOptions;

    public TenantDbContextFactoryTests()
    {
        _serviceProvider = Substitute.For<IServiceProvider>();
        _tenantProvider = Substitute.For<ITenantProvider>();
        _tenantStore = Substitute.For<ITenantStore>();
        _tenancyOptions = Options.Create(new TenancyOptions
        {
            DefaultConnectionString = "Server=test;Database=default;"
        });
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_NullServiceProvider_ThrowsArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            new TenantDbContextFactory<TestDbContext>(
                null!,
                _tenantProvider,
                _tenantStore,
                _tenancyOptions));
    }

    [Fact]
    public void Constructor_NullTenantProvider_ThrowsArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            new TenantDbContextFactory<TestDbContext>(
                _serviceProvider,
                null!,
                _tenantStore,
                _tenancyOptions));
    }

    [Fact]
    public void Constructor_NullTenantStore_ThrowsArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            new TenantDbContextFactory<TestDbContext>(
                _serviceProvider,
                _tenantProvider,
                null!,
                _tenancyOptions));
    }

    [Fact]
    public void Constructor_NullTenancyOptions_ThrowsArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            new TenantDbContextFactory<TestDbContext>(
                _serviceProvider,
                _tenantProvider,
                _tenantStore,
                null!));
    }

    [Fact]
    public void Constructor_ValidParameters_DoesNotThrow()
    {
        // Act & Assert
        Should.NotThrow(() =>
            new TenantDbContextFactory<TestDbContext>(
                _serviceProvider,
                _tenantProvider,
                _tenantStore,
                _tenancyOptions));
    }

    #endregion

    #region GetConnectionStringAsync Tests

    [Fact]
    public async Task GetConnectionStringAsync_WithDedicatedDatabase_ReturnsTenantConnectionString()
    {
        // Arrange
        var tenantInfo = new TenantInfo(
            TenantId: "tenant-1",
            Name: "Tenant One",
            Strategy: TenantIsolationStrategy.DatabasePerTenant,
            ConnectionString: "Server=tenant1;Database=tenant1_db;");

        SetCurrentTenant("tenant-1", tenantInfo);

        var factory = new TenantDbContextFactory<TestDbContext>(
            _serviceProvider,
            _tenantProvider,
            _tenantStore,
            _tenancyOptions);

        // Act
        var result = await factory.GetConnectionStringAsync();

        // Assert
        result.ShouldBeRight().ShouldBe("Server=tenant1;Database=tenant1_db;");
    }

    [Fact]
    public async Task GetConnectionStringAsync_WithSharedDatabase_ReturnsDefaultConnectionString()
    {
        // Arrange
        var tenantInfo = new TenantInfo(
            TenantId: "tenant-1",
            Name: "Tenant One",
            Strategy: TenantIsolationStrategy.SharedSchema);

        SetCurrentTenant("tenant-1", tenantInfo);

        var factory = new TenantDbContextFactory<TestDbContext>(
            _serviceProvider,
            _tenantProvider,
            _tenantStore,
            _tenancyOptions);

        // Act
        var result = await factory.GetConnectionStringAsync();

        // Assert
        result.ShouldBeRight().ShouldBe("Server=test;Database=default;");
    }

    [Fact]
    public async Task GetConnectionStringAsync_NoConnectionStringAvailable_ReturnsError()
    {
        // Arrange
        SetCurrentTenant(tenantId: null, stored: null);

        var options = Options.Create(new TenancyOptions { DefaultConnectionString = null, RequireTenant = false });
        var factory = new TenantDbContextFactory<TestDbContext>(
            _serviceProvider,
            _tenantProvider,
            _tenantStore,
            options);

        // Act
        var result = await factory.GetConnectionStringAsync();

        // Assert
        var error = result.ShouldBeLeft();
        error.Message.ShouldContain("No connection string available");
    }

    #endregion

    #region ConfigureOptions Tests

    [Fact]
    public void ConfigureOptions_WithCustomConfigurator_UsesCustomConfigurator()
    {
        // Arrange
        var customConfiguratorCalled = false;
        Func<DbContextOptionsBuilder<TestDbContext>, IServiceProvider, TenantInfo?, DbContextOptionsBuilder<TestDbContext>> customConfigurator =
            (builder, sp, tenantInfo) =>
            {
                customConfiguratorCalled = true;
                return builder;
            };

        var tenantInfo = new TenantInfo(
            TenantId: "tenant-1",
            Name: "Tenant One",
            Strategy: TenantIsolationStrategy.SharedSchema);

        _tenantProvider.GetCurrentTenantId().Returns("tenant-1");
#pragma warning disable CA2012 // Use ValueTasks correctly - Required for NSubstitute mocking
        _ = _tenantStore.GetTenantAsync("tenant-1", Arg.Any<CancellationToken>())
            .Returns(new ValueTask<TenantInfo?>(tenantInfo));
#pragma warning restore CA2012

        var factory = new TenantDbContextFactory<TestDbContext>(
            _serviceProvider,
            _tenantProvider,
            _tenantStore,
            _tenancyOptions,
            customConfigurator);

        var optionsBuilder = new DbContextOptionsBuilder<TestDbContext>();

        // Act
        factory.ConfigureOptions(optionsBuilder);

        // Assert
        customConfiguratorCalled.ShouldBeTrue();
    }

    [Fact]
    public void ConfigureOptions_NoConnectionStringAvailable_ThrowsNamingTheSetting()
    {
        // Arrange
        SetCurrentTenant(tenantId: null, stored: null);
        var options = Options.Create(new TenancyOptions { DefaultConnectionString = null, RequireTenant = false });
        var factory = new TenantDbContextFactory<TestDbContext>(
            _serviceProvider,
            _tenantProvider,
            _tenantStore,
            options);

        // Act
        var exception = Should.Throw<InvalidOperationException>(
            () => factory.ConfigureOptions(new DbContextOptionsBuilder<TestDbContext>()));

        // Assert
        exception.Message.ShouldContain("DefaultConnectionString");
    }

    [Fact]
    public void ConfigureOptions_WithNoTenantContext_DoesNotQueryTenantStore()
    {
        // Arrange
        _tenantProvider.GetCurrentTenantId().Returns((string?)null);

        var factory = CreateFactory(requireTenant: false);

        var optionsBuilder = new DbContextOptionsBuilder<TestDbContext>();

        // Act
        factory.ConfigureOptions(optionsBuilder);

        // Assert
#pragma warning disable CA2012 // Use ValueTasks correctly - Required for NSubstitute verification
        _ = _tenantStore.DidNotReceive().GetTenantAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
#pragma warning restore CA2012
    }

    #endregion

    #region Fail-closed tests (#3676)

    private const string UnknownTenantId = "unknown-tenant";
    private const string KnownTenantId = "tenant-1";

    [Fact]
    [Trait("Scenario", "FailClosed")]
    public async Task CreateDbContextAsync_UnknownTenant_ReturnsTenantNotFound()
    {
        SetCurrentTenant(UnknownTenantId, stored: null);
        var factory = CreateFactory();

        var result = await factory.CreateDbContextAsync();

        ShouldBeTenancyError(result.ShouldBeLeft(), TenancyErrors.TenantNotFoundCode);
    }

    [Fact]
    [Trait("Scenario", "FailClosed")]
    public async Task CreateDbContextAsync_UnknownTenantWithConfigureOptions_ReturnsTenantNotFoundAndSkipsTheDelegate()
    {
        SetCurrentTenant(UnknownTenantId, stored: null);
        var calls = new List<TenantInfo?>();
        var factory = CreateFactory(configureOptions: Recording(calls));

        var result = await factory.CreateDbContextAsync();

        ShouldBeTenancyError(result.ShouldBeLeft(), TenancyErrors.TenantNotFoundCode);
        calls.ShouldBeEmpty();
    }

    [Theory]
    [Trait("Scenario", "FailClosed")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateDbContextAsync_BlankTenantIdAndTenantRequired_ReturnsTenantRequired(string? tenantId)
    {
        SetCurrentTenant(tenantId, stored: null);
        var calls = new List<TenantInfo?>();
        var factory = CreateFactory(configureOptions: Recording(calls));

        var result = await factory.CreateDbContextAsync();

        ShouldBeTenancyError(result.ShouldBeLeft(), TenancyErrors.TenantRequiredCode);
        calls.ShouldBeEmpty();
    }

    [Theory]
    [Trait("Scenario", "FailClosed")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankTenantId_AndTenantNotRequired_UsesTheDefaultConnectionString(string? tenantId)
    {
        // "Blank" is string.IsNullOrWhiteSpace: null, empty and whitespace are all an absent tenant.
        SetCurrentTenant(tenantId, stored: null);
        var factory = CreateFactory(requireTenant: false);

        var connectionString = await factory.GetConnectionStringAsync();
        var context = await factory.CreateDbContextAsync();
        var explicitContext = await factory.CreateDbContextForTenantAsync(tenantId!);

        connectionString.ShouldBeRight().ShouldBe("Server=test;Database=default;");
        context.ShouldBeRight();
        explicitContext.ShouldBeRight();
        Should.NotThrow(() => factory.ConfigureOptions(new DbContextOptionsBuilder<TestDbContext>()));
        AssertStoreNotQueried();
    }

    [Theory]
    [Trait("Scenario", "FailClosed")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetConnectionStringAsync_BlankTenantIdAndTenantRequired_ReturnsTenantRequired(string? tenantId)
    {
        SetCurrentTenant(tenantId, stored: null);
        var factory = CreateFactory();

        var result = await factory.GetConnectionStringAsync();

        ShouldBeTenancyError(result.ShouldBeLeft(), TenancyErrors.TenantRequiredCode);
    }

    [Fact]
    [Trait("Scenario", "FailClosed")]
    public async Task GetConnectionStringAsync_UnknownTenant_ReturnsTenantNotFound()
    {
        SetCurrentTenant(UnknownTenantId, stored: null);
        var factory = CreateFactory();

        var result = await factory.GetConnectionStringAsync();

        ShouldBeTenancyError(result.ShouldBeLeft(), TenancyErrors.TenantNotFoundCode);
    }

    [Fact]
    [Trait("Scenario", "FailClosed")]
    public async Task CreateDbContextForTenantAsync_UnknownTenant_ReturnsTenantNotFoundAndSkipsTheDelegate()
    {
        SetCurrentTenant(UnknownTenantId, stored: null);
        var calls = new List<TenantInfo?>();
        var factory = CreateFactory(configureOptions: Recording(calls));

        var result = await factory.CreateDbContextForTenantAsync(UnknownTenantId);

        var error = result.ShouldBeLeft();
        ShouldBeTenancyError(error, TenancyErrors.TenantNotFoundCode);
        error.Message.ShouldNotContain(UnknownTenantId);
        calls.ShouldBeEmpty();
    }

    [Theory]
    [Trait("Scenario", "FailClosed")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateDbContextForTenantAsync_BlankTenantIdAndTenantRequired_ReturnsTenantRequired(string? tenantId)
    {
        var factory = CreateFactory();

        var result = await factory.CreateDbContextForTenantAsync(tenantId!);

        ShouldBeTenancyError(result.ShouldBeLeft(), TenancyErrors.TenantRequiredCode);
        AssertStoreNotQueried();
    }

    [Fact]
    [Trait("Scenario", "FailClosed")]
    public async Task KnownTenant_ResolvesOnEveryPath()
    {
        var tenant = new TenantInfo(KnownTenantId, "Tenant One", TenantIsolationStrategy.SharedSchema);
        SetCurrentTenant(KnownTenantId, tenant);
        var calls = new List<TenantInfo?>();
        var factory = CreateFactory(configureOptions: Recording(calls));

        (await factory.CreateDbContextAsync()).ShouldBeRight();
        (await factory.CreateDbContextForTenantAsync(KnownTenantId)).ShouldBeRight();
        factory.ConfigureOptions(new DbContextOptionsBuilder<TestDbContext>());

        calls.Count.ShouldBe(3);
        calls.ShouldAllBe(info => info == tenant);
    }

    [Fact]
    [Trait("Scenario", "FailClosed")]
    public void ConfigureOptions_UnknownTenant_ThrowsWithTheErrorCodeAndSkipsTheDelegate()
    {
        SetCurrentTenant(UnknownTenantId, stored: null);
        var calls = new List<TenantInfo?>();
        var factory = CreateFactory(configureOptions: Recording(calls));

        var exception = Should.Throw<InvalidOperationException>(
            () => factory.ConfigureOptions(new DbContextOptionsBuilder<TestDbContext>()));

        exception.Message.ShouldContain(TenancyErrors.TenantNotFoundCode);
        exception.Message.ShouldNotContain(UnknownTenantId);
        calls.ShouldBeEmpty();
    }

    [Theory]
    [Trait("Scenario", "FailClosed")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ConfigureOptions_BlankTenantIdAndTenantRequired_ThrowsWithTheErrorCode(string? tenantId)
    {
        SetCurrentTenant(tenantId, stored: null);
        var calls = new List<TenantInfo?>();
        var factory = CreateFactory(configureOptions: Recording(calls));

        var exception = Should.Throw<InvalidOperationException>(
            () => factory.ConfigureOptions(new DbContextOptionsBuilder<TestDbContext>()));

        exception.Message.ShouldContain(TenancyErrors.TenantRequiredCode);
        calls.ShouldBeEmpty();
    }

    [Fact]
    [Trait("Scenario", "FailClosed")]
    public async Task StoreException_PropagatesAndNeverFallsBackToTheDefault()
    {
        _tenantProvider.GetCurrentTenantId().Returns(KnownTenantId);
#pragma warning disable CA2012 // Use ValueTasks correctly - Required for NSubstitute mocking
        _ = _tenantStore.GetTenantAsync(KnownTenantId, Arg.Any<CancellationToken>())
            .Returns<ValueTask<TenantInfo?>>(_ => throw new TimeoutException("store unavailable"));
        _ = _tenantProvider.GetCurrentTenantAsync(Arg.Any<CancellationToken>())
            .Returns<ValueTask<TenantInfo?>>(_ => throw new TimeoutException("store unavailable"));
#pragma warning restore CA2012
        var factory = CreateFactory();

        await Should.ThrowAsync<TimeoutException>(async () => await factory.CreateDbContextAsync());
        await Should.ThrowAsync<TimeoutException>(async () => await factory.CreateDbContextForTenantAsync(KnownTenantId));
        Should.Throw<TimeoutException>(() => factory.ConfigureOptions(new DbContextOptionsBuilder<TestDbContext>()));
    }

    [Fact]
    [Trait("Scenario", "FailClosed")]
    public async Task CreateDbContextAsync_UnknownTenantAndTenantNotRequired_ReturnsTenantNotFoundAndSkipsTheDelegate()
    {
        SetCurrentTenant(UnknownTenantId, stored: null);
        var calls = new List<TenantInfo?>();
        var factory = CreateFactory(requireTenant: false, Recording(calls));

        var result = await factory.CreateDbContextAsync();

        ShouldBeTenancyError(result.ShouldBeLeft(), TenancyErrors.TenantNotFoundCode);
        calls.ShouldBeEmpty();
    }

    [Fact]
    [Trait("Scenario", "FailClosed")]
    public async Task CreateDbContextForTenantAsync_UnknownTenantAndTenantNotRequired_ReturnsTenantNotFoundAndSkipsTheDelegate()
    {
        SetCurrentTenant(UnknownTenantId, stored: null);
        var calls = new List<TenantInfo?>();
        var factory = CreateFactory(requireTenant: false, Recording(calls));

        var result = await factory.CreateDbContextForTenantAsync(UnknownTenantId);

        ShouldBeTenancyError(result.ShouldBeLeft(), TenancyErrors.TenantNotFoundCode);
        calls.ShouldBeEmpty();
    }

    [Fact]
    [Trait("Scenario", "FailClosed")]
    public async Task GetConnectionStringAsync_UnknownTenantAndTenantNotRequired_ReturnsTenantNotFound()
    {
        SetCurrentTenant(UnknownTenantId, stored: null);
        var calls = new List<TenantInfo?>();
        var factory = CreateFactory(requireTenant: false, Recording(calls));

        var result = await factory.GetConnectionStringAsync();

        ShouldBeTenancyError(result.ShouldBeLeft(), TenancyErrors.TenantNotFoundCode);
        calls.ShouldBeEmpty();
    }

    [Fact]
    [Trait("Scenario", "FailClosed")]
    public void ConfigureOptions_UnknownTenantAndTenantNotRequired_ThrowsTenantNotFoundAndSkipsTheDelegate()
    {
        SetCurrentTenant(UnknownTenantId, stored: null);
        var calls = new List<TenantInfo?>();
        var factory = CreateFactory(requireTenant: false, Recording(calls));

        var exception = Should.Throw<InvalidOperationException>(
            () => factory.ConfigureOptions(new DbContextOptionsBuilder<TestDbContext>()));

        exception.Message.ShouldContain(TenancyErrors.TenantNotFoundCode);
        calls.ShouldBeEmpty();
    }

    private void SetCurrentTenant(string? tenantId, TenantInfo? stored)
    {
        _tenantProvider.GetCurrentTenantId().Returns(tenantId);
#pragma warning disable CA2012 // Use ValueTasks correctly - Required for NSubstitute mocking
        _ = _tenantProvider.GetCurrentTenantAsync(Arg.Any<CancellationToken>())
            .Returns(new ValueTask<TenantInfo?>(stored));
        _ = _tenantStore.GetTenantAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<TenantInfo?>(stored));
#pragma warning restore CA2012
    }

    private TenantDbContextFactory<TestDbContext> CreateFactory(
        bool requireTenant = true,
        Func<DbContextOptionsBuilder<TestDbContext>, IServiceProvider, TenantInfo?, DbContextOptionsBuilder<TestDbContext>>? configureOptions = null)
        => new(
            _serviceProvider,
            _tenantProvider,
            _tenantStore,
            Options.Create(new TenancyOptions
            {
                DefaultConnectionString = "Server=test;Database=default;",
                RequireTenant = requireTenant
            }),
            configureOptions);

    private static Func<DbContextOptionsBuilder<TestDbContext>, IServiceProvider, TenantInfo?, DbContextOptionsBuilder<TestDbContext>> Recording(
        List<TenantInfo?> calls)
        => (builder, _, tenantInfo) =>
        {
            calls.Add(tenantInfo);
            return builder;
        };

    private void AssertStoreNotQueried()
    {
#pragma warning disable CA2012 // Use ValueTasks correctly - Required for NSubstitute verification
        _ = _tenantStore.DidNotReceive().GetTenantAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
#pragma warning restore CA2012
    }

    private static void ShouldBeTenancyError(EncinaError error, string expectedCode)
        => error.GetCode().IfNone(string.Empty).ShouldBe(expectedCode);

    #endregion

    /// <summary>
    /// Test DbContext for factory tests.
    /// </summary>
    private sealed class TestDbContext : DbContext
    {
        public TestDbContext(DbContextOptions<TestDbContext> options)
            : base(options)
        {
        }
    }
}
