using Encina.DomainModeling;
using Encina.MongoDB;
using Encina.MongoDB.Tenancy;
using Encina.Tenancy;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace Encina.GuardTests.MongoDB.Tenancy;

public class TenancyServiceCollectionExtGuardTests
{
    #region AddEncinaMongoDBWithTenancy

    [Fact]
    public void AddEncinaMongoDBWithTenancy_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            TenancyServiceCollectionExtensions.AddEncinaMongoDBWithTenancy(null!, _ => { }));

    [Fact]
    public void AddEncinaMongoDBWithTenancy_NullConfigure_Throws()
    {
        var services = new ServiceCollection();
        Should.Throw<ArgumentNullException>(() =>
            services.AddEncinaMongoDBWithTenancy(null!));
    }

    #endregion

    #region AddTenantAwareRepository

    [Fact]
    public void AddTenantAwareRepository_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            TenancyServiceCollectionExtensions.AddTenantAwareRepository<TestEntity, Guid>(null!, _ => { }));

    [Fact]
    public void AddTenantAwareRepository_NullConfigure_Throws()
    {
        var services = new ServiceCollection();
        Should.Throw<ArgumentNullException>(() =>
            services.AddTenantAwareRepository<TestEntity, Guid>(null!));
    }

    #endregion

    #region AddTenantAwareReadRepository

    [Fact]
    public void AddTenantAwareReadRepository_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            TenancyServiceCollectionExtensions.AddTenantAwareReadRepository<TestEntity, Guid>(null!, _ => { }));

    [Fact]
    public void AddTenantAwareReadRepository_NullConfigure_Throws()
    {
        var services = new ServiceCollection();
        Should.Throw<ArgumentNullException>(() =>
            services.AddTenantAwareReadRepository<TestEntity, Guid>(null!));
    }

    #endregion

    #region Tenant resolution guard of the registered repository

    [Theory]
    [InlineData("unknown-tenant", TenancyErrors.TenantNotFoundCode)]
    [InlineData("", TenancyErrors.TenantRequiredCode)]
    public void ResolvingRepository_TenantDoesNotResolve_Throws(string tenantId, string expectedCode)
    {
        var tenantProvider = Substitute.For<ITenantProvider>();
        tenantProvider.GetCurrentTenantId().Returns(tenantId);
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IMongoClient>());
        services.AddSingleton(tenantProvider);
        services.AddSingleton(Substitute.For<ITenantStore>());
        services.AddSingleton(Options.Create(new EncinaMongoDbOptions { DatabaseName = "test" }));
        services.AddSingleton(Options.Create(new MongoDbTenancyOptions { EnableDatabasePerTenant = true }));
        services.AddTenantAwareReadRepository<TestEntity, Guid>(
            m => m.ToCollection("entities").HasId(e => e.Id).HasTenantId(e => e.TenantId));
        using var provider = services.BuildServiceProvider();

        var exception = Should.Throw<InvalidOperationException>(
            () => provider.GetRequiredService<IFunctionalReadRepository<TestEntity, Guid>>());

        exception.Message.ShouldContain(expectedCode);
    }

    #endregion

    public class TestEntity { public Guid Id { get; set; } public string TenantId { get; set; } = ""; }
}
