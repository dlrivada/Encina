using Encina.Tenancy;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using Shouldly;

namespace Encina.GuardTests.Tenancy;

/// <summary>
/// Guard tests of the argument checks of <c>DefaultTenantProvider</c>, <c>InMemoryTenantStore</c>,
/// <c>TenantHealthCheck</c> and the tenancy registration extensions that had only a unit test (#3803, #5906).
/// Each test asserts the name of the rejected parameter.
/// </summary>
public sealed class TenancyArgumentGuardTests
{
    // --- DefaultTenantProvider ---

    [Fact]
    public void DefaultTenantProvider_NullRequestContextAccessor_Throws() =>
        Should.Throw<ArgumentNullException>(() => new DefaultTenantProvider(null!, Substitute.For<ITenantStore>()))
            .ParamName.ShouldBe("requestContextAccessor");

    [Fact]
    public void DefaultTenantProvider_NullTenantStore_Throws() =>
        Should.Throw<ArgumentNullException>(() => new DefaultTenantProvider(Substitute.For<IRequestContextAccessor>(), null!))
            .ParamName.ShouldBe("tenantStore");

    // --- InMemoryTenantStore ---

    [Fact]
    public void InMemoryTenantStore_NullTenants_Throws() =>
        Should.Throw<ArgumentNullException>(() => new InMemoryTenantStore(null!))
            .ParamName.ShouldBe("tenants");

    [Fact]
    public async Task InMemoryTenantStore_GetTenantAsync_NullTenantId_Throws()
    {
        var store = new InMemoryTenantStore();

        var ex = await Should.ThrowAsync<ArgumentNullException>(async () => await store.GetTenantAsync(null!));

        ex.ParamName.ShouldBe("tenantId");
    }

    [Fact]
    public async Task InMemoryTenantStore_ExistsAsync_NullTenantId_Throws()
    {
        var store = new InMemoryTenantStore();

        var ex = await Should.ThrowAsync<ArgumentNullException>(async () => await store.ExistsAsync(null!));

        ex.ParamName.ShouldBe("tenantId");
    }

    [Fact]
    public void InMemoryTenantStore_RegisterTenant_NullTenant_Throws() =>
        Should.Throw<ArgumentNullException>(() => new InMemoryTenantStore().RegisterTenant(null!))
            .ParamName.ShouldBe("tenant");

    [Fact]
    public void InMemoryTenantStore_RemoveTenant_NullTenantId_Throws() =>
        Should.Throw<ArgumentNullException>(() => new InMemoryTenantStore().RemoveTenant(null!))
            .ParamName.ShouldBe("tenantId");

    // --- TenantHealthCheck ---

    [Fact]
    public void TenantHealthCheck_NullProvider_Throws() =>
        Should.Throw<ArgumentNullException>(() => new TenantHealthCheck(null!))
            .ParamName.ShouldBe("tenantProvider");

    // --- ServiceCollectionExtensions (Encina.Tenancy) ---

    [Fact]
    public void AddTenantStore_NullServices_Throws() =>
        Should.Throw<ArgumentNullException>(() => ((IServiceCollection)null!).AddTenantStore<InMemoryTenantStore>())
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddTenantStoreFactory_NullServices_Throws() =>
        Should.Throw<ArgumentNullException>(() => ((IServiceCollection)null!).AddTenantStore(_ => new InMemoryTenantStore()))
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddTenantStoreFactory_NullFactory_Throws() =>
        Should.Throw<ArgumentNullException>(() => new ServiceCollection().AddTenantStore(null!))
            .ParamName.ShouldBe("factory");

    [Fact]
    public void ConfigureTenantConnections_NullServices_Throws() =>
        Should.Throw<ArgumentNullException>(() => ((IServiceCollection)null!).ConfigureTenantConnections(_ => { }))
            .ParamName.ShouldBe("services");

    [Fact]
    public void ConfigureTenantConnections_NullConfigure_Throws() =>
        Should.Throw<ArgumentNullException>(() => new ServiceCollection().ConfigureTenantConnections(null!))
            .ParamName.ShouldBe("configure");
}
