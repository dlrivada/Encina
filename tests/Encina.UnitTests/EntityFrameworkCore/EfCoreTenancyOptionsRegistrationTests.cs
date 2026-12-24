using Encina.EntityFrameworkCore;
using Encina.EntityFrameworkCore.Tenancy;
using Encina.Tenancy;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Shouldly;

using Xunit;

namespace Encina.UnitTests.EntityFrameworkCore;

/// <summary>
/// <c>AddEncinaEntityFrameworkCore</c> with <c>UseTenancy = true</c> keeps the configured
/// <see cref="TenancyOptions"/> of <c>AddEncinaTenancy</c>, in either registration order.
/// </summary>
public sealed class EfCoreTenancyOptionsRegistrationTests
{
    private const string TenantId = "tenant-1";

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AddEncinaEntityFrameworkCore_WithUseTenancy_KeepsConfiguredTenancyOptions(bool tenancyFirst)
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<RegistrationDbContext>(options => options.UseInMemoryDatabase("EfCoreTenancyOptions"));

        void AddTenancy() => services.AddEncinaTenancy(options =>
        {
            options.DefaultStrategy = TenantIsolationStrategy.DatabasePerTenant;
            options.RequireTenant = false;
            options.TenantIdPropertyName = "OrganizationId";
            options.DefaultConnectionString = "Server=shared;Database=Shared";
            options.DefaultSchemaName = "shared";
            options.ValidateTenantOnRequest = true;
            options.Tenants.Add(new TenantInfo(TenantId, "Tenant One", TenantIsolationStrategy.SharedSchema));
        });

        void AddEntityFrameworkCore() =>
            services.AddEncinaEntityFrameworkCore<RegistrationDbContext>(config => config.UseTenancy = true);

        if (tenancyFirst)
        {
            AddTenancy();
            AddEntityFrameworkCore();
        }
        else
        {
            AddEntityFrameworkCore();
            AddTenancy();
        }

        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        // Act
        var resolved = provider.GetRequiredService<IOptions<TenancyOptions>>().Value;
        var stored = await provider.GetRequiredService<InMemoryTenantStore>().GetTenantAsync(TenantId);

        // Assert
        resolved.ShouldSatisfyAllConditions(
            () => resolved.DefaultStrategy.ShouldBe(TenantIsolationStrategy.DatabasePerTenant),
            () => resolved.RequireTenant.ShouldBeFalse(),
            () => resolved.TenantIdPropertyName.ShouldBe("OrganizationId"),
            () => resolved.DefaultConnectionString.ShouldBe("Server=shared;Database=Shared"),
            () => resolved.DefaultSchemaName.ShouldBe("shared"),
            () => resolved.ValidateTenantOnRequest.ShouldBeTrue(),
            () => resolved.Tenants.Select(t => t.TenantId).ShouldBe([TenantId]));
        stored.ShouldNotBeNull();
        stored.Name.ShouldBe("Tenant One");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GetConnectionStringAsync_TenantWithoutDedicatedDatabase_ReturnsConfiguredDefaultConnectionString(bool tenancyFirst)
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<RegistrationDbContext>(options => options.UseInMemoryDatabase("EfCoreTenancyOptions"));

        void AddTenancy() => services.AddEncinaTenancy(options =>
        {
            options.DefaultConnectionString = "Host=app-default";
            options.Tenants.Add(new TenantInfo(TenantId, "Tenant One", TenantIsolationStrategy.SharedSchema));
        });

        void AddEntityFrameworkCore() =>
            services.AddEncinaEntityFrameworkCore<RegistrationDbContext>(config => config.UseTenancy = true);

        if (tenancyFirst)
        {
            AddTenancy();
            AddEntityFrameworkCore();
        }
        else
        {
            AddEntityFrameworkCore();
            AddTenancy();
        }

        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IRequestContextAccessor>().RequestContext =
            global::Encina.RequestContext.CreateAnonymousAt(DateTimeOffset.UnixEpoch, "correlation").WithTenantId(TenantId);
        var factory = scope.ServiceProvider.GetRequiredService<TenantDbContextFactory<RegistrationDbContext>>();

        // Act
        var result = await factory.GetConnectionStringAsync();

        // Assert
        result.Match(Right: value => value, Left: error => $"Left: {error.GetCode()}")
            .ShouldBe("Host=app-default");
    }

    [Fact]
    public void AddEncinaEntityFrameworkCore_WithUseTenancyAlone_ResolvesDefaultTenancyOptions()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddDbContext<RegistrationDbContext>(options => options.UseInMemoryDatabase("EfCoreTenancyOptions"));
        services.AddEncinaEntityFrameworkCore<RegistrationDbContext>(config => config.UseTenancy = true);
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

        // Act
        var resolved = provider.GetRequiredService<IOptions<TenancyOptions>>().Value;

        // Assert
        resolved.RequireTenant.ShouldBeTrue();
        resolved.Tenants.ShouldBeEmpty();
    }

    private sealed class RegistrationDbContext(DbContextOptions<RegistrationDbContext> options) : DbContext(options);
}
