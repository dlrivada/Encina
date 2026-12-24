using Encina.EntityFrameworkCore.Tenancy;
using Encina.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Encina.GuardTests.EntityFrameworkCore.Tenancy;

/// <summary>
/// Guard clause tests for <see cref="TenantDbContextFactory{TContext}"/>.
/// </summary>
[Trait("Category", "Guard")]
[Trait("Provider", "EntityFrameworkCore")]
public sealed class TenantDbContextFactoryGuardTests
{
    #region Constructor Guards

    [Fact]
    public void Constructor_NullServiceProvider_ThrowsArgumentNullException()
    {
        // Arrange
        IServiceProvider serviceProvider = null!;
        var tenantProvider = Substitute.For<ITenantProvider>();
        var tenantStore = Substitute.For<ITenantStore>();
        var tenancyOptions = Options.Create(new TenancyOptions());

        // Act & Assert
        var ex = Should.Throw<ArgumentNullException>(() =>
            new TenantDbContextFactory<TestTenantDbContext>(
                serviceProvider, tenantProvider, tenantStore, tenancyOptions));
        ex.ParamName.ShouldBe("serviceProvider");
    }

    [Fact]
    public void Constructor_NullTenantProvider_ThrowsArgumentNullException()
    {
        // Arrange
        var serviceProvider = Substitute.For<IServiceProvider>();
        ITenantProvider tenantProvider = null!;
        var tenantStore = Substitute.For<ITenantStore>();
        var tenancyOptions = Options.Create(new TenancyOptions());

        // Act & Assert
        var ex = Should.Throw<ArgumentNullException>(() =>
            new TenantDbContextFactory<TestTenantDbContext>(
                serviceProvider, tenantProvider, tenantStore, tenancyOptions));
        ex.ParamName.ShouldBe("tenantProvider");
    }

    [Fact]
    public void Constructor_NullTenantStore_ThrowsArgumentNullException()
    {
        // Arrange
        var serviceProvider = Substitute.For<IServiceProvider>();
        var tenantProvider = Substitute.For<ITenantProvider>();
        ITenantStore tenantStore = null!;
        var tenancyOptions = Options.Create(new TenancyOptions());

        // Act & Assert
        var ex = Should.Throw<ArgumentNullException>(() =>
            new TenantDbContextFactory<TestTenantDbContext>(
                serviceProvider, tenantProvider, tenantStore, tenancyOptions));
        ex.ParamName.ShouldBe("tenantStore");
    }

    [Fact]
    public void Constructor_NullTenancyOptions_ThrowsArgumentNullException()
    {
        // Arrange
        var serviceProvider = Substitute.For<IServiceProvider>();
        var tenantProvider = Substitute.For<ITenantProvider>();
        var tenantStore = Substitute.For<ITenantStore>();
        IOptions<TenancyOptions> tenancyOptions = null!;

        // Act & Assert
        var ex = Should.Throw<ArgumentNullException>(() =>
            new TenantDbContextFactory<TestTenantDbContext>(
                serviceProvider, tenantProvider, tenantStore, tenancyOptions));
        ex.ParamName.ShouldBe("tenancyOptions");
    }

    #endregion

    #region Tenant Id Guards

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateDbContextForTenantAsync_BlankTenantIdAndTenantRequired_ReturnsTenantRequired(string? tenantId)
    {
        // Arrange
        var factory = CreateFactory(requireTenant: true);

        // Act
        var result = await factory.CreateDbContextForTenantAsync(tenantId!);

        // Assert
        result.IsLeft.ShouldBeTrue();
        result.IfLeft(error => error.GetCode().IfNone(string.Empty).ShouldBe(TenancyErrors.TenantRequiredCode));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateDbContextForTenantAsync_BlankTenantIdAndTenantNotRequired_ReturnsContext(string? tenantId)
    {
        // Arrange
        var factory = CreateFactory(requireTenant: false);

        // Act
        var result = await factory.CreateDbContextForTenantAsync(tenantId!);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task CreateDbContextForTenantAsync_UnknownTenantId_ReturnsTenantNotFound()
    {
        // Arrange
        var factory = CreateFactory(requireTenant: true);

        // Act
        var result = await factory.CreateDbContextForTenantAsync("unknown-tenant");

        // Assert
        result.IsLeft.ShouldBeTrue();
        result.IfLeft(error => error.GetCode().IfNone(string.Empty).ShouldBe(TenancyErrors.TenantNotFoundCode));
    }

    [Fact]
    public async Task UnknownTenantIdAndTenantNotRequired_ReturnsTenantNotFoundAndNeverInvokesTheDelegate()
    {
        // Arrange
        var tenantProvider = Substitute.For<ITenantProvider>();
        tenantProvider.GetCurrentTenantId().Returns("unknown-tenant");
        var invocations = 0;
        var factory = new TenantDbContextFactory<TestTenantDbContext>(
            Substitute.For<IServiceProvider>(),
            tenantProvider,
            Substitute.For<ITenantStore>(),
            Options.Create(new TenancyOptions
            {
                DefaultConnectionString = "Server=test;Database=default;",
                RequireTenant = false
            }),
            (builder, _, _) =>
            {
                invocations++;
                return builder;
            });

        // Act
        var results = new[]
        {
            (await factory.CreateDbContextAsync()).Map(_ => true),
            (await factory.CreateDbContextForTenantAsync("unknown-tenant")).Map(_ => true),
            (await factory.GetConnectionStringAsync()).Map(_ => true)
        };
        var ex = Should.Throw<InvalidOperationException>(() =>
            factory.ConfigureOptions(new DbContextOptionsBuilder<TestTenantDbContext>()));

        // Assert
        foreach (var result in results)
        {
            result.IsLeft.ShouldBeTrue();
            result.IfLeft(error => error.GetCode().IfNone(string.Empty).ShouldBe(TenancyErrors.TenantNotFoundCode));
        }

        ex.Message.ShouldContain(TenancyErrors.TenantNotFoundCode);
        invocations.ShouldBe(0);
    }

    [Fact]
    public void ConfigureOptions_NoTenantIdAndTenantRequired_ThrowsInvalidOperationException()
    {
        // Arrange
        var factory = CreateFactory(requireTenant: true);

        // Act & Assert
        var ex = Should.Throw<InvalidOperationException>(() =>
            factory.ConfigureOptions(new DbContextOptionsBuilder<TestTenantDbContext>()));
        ex.Message.ShouldContain(TenancyErrors.TenantRequiredCode);
    }

    private static TenantDbContextFactory<TestTenantDbContext> CreateFactory(bool requireTenant)
        => new(
            Substitute.For<IServiceProvider>(),
            Substitute.For<ITenantProvider>(),
            Substitute.For<ITenantStore>(),
            Options.Create(new TenancyOptions
            {
                DefaultConnectionString = "Server=test;Database=default;",
                RequireTenant = requireTenant
            }));

    #endregion

    #region Test Infrastructure

    private sealed class TestTenantDbContext : DbContext
    {
        public TestTenantDbContext(DbContextOptions<TestTenantDbContext> options) : base(options)
        {
        }
    }

    #endregion
}
