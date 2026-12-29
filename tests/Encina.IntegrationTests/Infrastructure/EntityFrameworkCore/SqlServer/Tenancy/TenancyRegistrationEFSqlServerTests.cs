using Encina.EntityFrameworkCore;
using Encina.EntityFrameworkCore.Tenancy;
using Encina.IntegrationTests.Infrastructure.EntityFrameworkCore.Tenancy;
using Encina.Tenancy;
using Encina.TestInfrastructure.Fixtures.EntityFrameworkCore;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Encina.IntegrationTests.Infrastructure.EntityFrameworkCore.SqlServer.Tenancy;

/// <summary>
/// <c>AddEncinaEntityFrameworkCore</c> with <c>UseTenancy = true</c> keeps the
/// <see cref="TenancyOptions"/> configured by <c>AddEncinaTenancy</c>, in either registration order,
/// and the configured default connection string reaches a real SQL Server database (#5733).
/// </summary>
[Trait("Category", "Integration")]
[Trait("Database", "SqlServer")]
[Collection("EFCore-SqlServer")]
public sealed class TenancyRegistrationEFSqlServerTests : IAsyncLifetime
{
    private const string TenantId = "registration-tenant";

    private readonly EFCoreSqlServerFixture _fixture;

    public TenancyRegistrationEFSqlServerTests(EFCoreSqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public async ValueTask InitializeAsync()
    {
        if (_fixture.IsAvailable)
        {
            await _fixture.ClearAllDataAsync();
        }
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UseTenancy_WithConfiguredTenancyOptions_ConnectsWithTheConfiguredConnectionString(bool tenancyFirst)
    {
        // Arrange
        var connectionString = _fixture.ConnectionString;
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<TenantTestDbContext>((sp, options) =>
            options.UseSqlServer(sp.GetRequiredService<IOptions<TenancyOptions>>().Value.DefaultConnectionString));

        void AddTenancy() => services.AddEncinaTenancy(options =>
        {
            options.RequireTenant = false;
            options.DefaultConnectionString = connectionString;
            options.Tenants.Add(new TenantInfo(TenantId, "Registration Tenant", TenantIsolationStrategy.SharedSchema));
        });

        void AddEntityFrameworkCore() =>
            services.AddEncinaEntityFrameworkCore<TenantTestDbContext>(config => config.UseTenancy = true);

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

        // Act
        var resolved = scope.ServiceProvider.GetRequiredService<IOptions<TenancyOptions>>().Value;
        var factory = scope.ServiceProvider.GetRequiredService<TenantDbContextFactory<TenantTestDbContext>>();
        var factoryConnectionString = (await factory.GetConnectionStringAsync())
            .Match(Right: value => value, Left: error => $"Left: {error.GetCode()}");

        await using var connection = new SqlConnection(factoryConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new SqlCommand("SELECT 1", connection);
        var fromFactory = await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);

        var context = scope.ServiceProvider.GetRequiredService<TenantTestDbContext>();
        var canConnect = await context.Database.CanConnectAsync(TestContext.Current.CancellationToken);

        // Assert
        resolved.RequireTenant.ShouldBeFalse();
        resolved.DefaultConnectionString.ShouldBe(connectionString);
        resolved.Tenants.Select(t => t.TenantId).ShouldBe([TenantId]);
        factoryConnectionString.ShouldBe(connectionString);
        fromFactory.ShouldBe(1);
        canConnect.ShouldBeTrue();
    }
}
