using Encina.Caching;
using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Attributes;
using Encina.Compliance.DataResidency.Model;
using Encina.Compliance.DataResidency.ReadModels;
using Encina.IntegrationTests.Infrastructure.Marten.Fixtures;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;

using LanguageExt;

using Marten;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Encina.IntegrationTests.Compliance.DataResidency;

/// <summary>
/// Proves the tenant scoping of <see cref="IDataLocationService"/> (#5329) against a real
/// PostgreSQL/Marten backend. The locations are written through the real registration
/// (<c>AddDataResidencyAggregates</c> registers <see cref="DataLocationProjection"/>), so a
/// location of tenant A is visible to A only, and the provider is built with
/// <c>ValidateOnBuild</c> and <c>ValidateScopes</c>.
/// </summary>
[Collection(MartenCollection.Name)]
[Trait("Category", "Integration")]
[Trait("Database", "PostgreSQL")]
public sealed class DataLocationTenantScopingIntegrationTests : IAsyncLifetime
{
    private readonly MartenFixture _fixture;
    private string? _ambientTenant;

    public DataLocationTenantScopingIntegrationTests(MartenFixture fixture)
    {
        _fixture = fixture;
    }

    public ValueTask InitializeAsync()
    {
        Assert.SkipUnless(_fixture.IsAvailable, "Marten PostgreSQL container not available");
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(_fixture.Store!);
        services.AddScoped(sp => sp.GetRequiredService<IDocumentStore>().LightweightSession());
        services.AddScoped<IRequestContext>(_ => RequestContext.CreateForTest());

        var accessor = Substitute.For<IRequestContextAccessor>();
        accessor.RequestContext.Returns(_ => _ambientTenant is null ? null : RequestContext.CreateForTest(tenantId: _ambientTenant));
        services.AddSingleton(accessor);
        services.AddSingleton(Substitute.For<ITenantProvider>());
        services.AddSingleton(Substitute.For<ICacheProvider>());

        services.AddEncinaMarten();
        services.AddEncinaDataResidency(o =>
        {
            o.AutoRegisterFromAttributes = false;
            o.AddHealthCheck = false;
            o.EnforcementMode = DataResidencyEnforcementMode.Warn;
            o.DefaultRegion = RegionRegistry.DE;
        });
        services.AddDataResidencyAggregates();

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private static string NewId(string prefix) => $"{prefix}-{Guid.NewGuid():N}";

    private async Task<Guid> RegisterAsync(ServiceProvider provider, string tenantId, string entityId)
    {
        _ambientTenant = tenantId;
        await using var scope = provider.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IDataLocationService>()
            .RegisterLocationAsync(entityId, "personal-data", "DE", StorageType.Primary);
        return result.Match(id => id, e => throw new InvalidOperationException($"Register failed: {e.GetCode().IfNone("?")}"));
    }

    private async Task<IReadOnlyList<DataLocationReadModel>> ByEntityAsync(ServiceProvider provider, string tenantId, string entityId)
    {
        _ambientTenant = tenantId;
        await using var scope = provider.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IDataLocationService>().GetByEntityAsync(entityId);
        return result.Match(rows => rows, e => throw new InvalidOperationException($"Query failed: {e.GetCode().IfNone("?")}"));
    }

    [Fact]
    public void AddDataResidencyAggregates_RegistersTheLocationProjection_AndTheProviderValidates()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<DataLocationProjection>().ShouldNotBeNull();
        scope.ServiceProvider.GetRequiredService<IReadModelRepository<DataLocationReadModel>>().ShouldNotBeNull();
        scope.ServiceProvider.GetRequiredService<IDataLocationService>().ShouldNotBeNull();
    }

    [Fact]
    public async Task GetByEntityAsync_LocationOfTenantA_IsVisibleToTenantAOnly()
    {
        using var provider = BuildProvider();
        var entityId = NewId("customer");
        var tenantA = NewId("tenant-a");
        var tenantB = NewId("tenant-b");
        var id = await RegisterAsync(provider, tenantA, entityId);

        var forA = await ByEntityAsync(provider, tenantA, entityId);
        var forB = await ByEntityAsync(provider, tenantB, entityId);

        forA.Select(l => l.Id).ShouldBe([id]);
        forA[0].TenantId.ShouldBe(tenantA);
        forB.ShouldBeEmpty();
    }

    [Fact]
    public async Task RemoveByEntityAsync_SameEntityIdInTwoTenants_RemovesOnlyTheCallersLocation()
    {
        using var provider = BuildProvider();
        var entityId = NewId("customer");
        var tenantA = NewId("tenant-a");
        var tenantB = NewId("tenant-b");
        await RegisterAsync(provider, tenantA, entityId);
        var idB = await RegisterAsync(provider, tenantB, entityId);

        _ambientTenant = tenantA;
        await using (var scope = provider.CreateAsyncScope())
        {
            var removed = await scope.ServiceProvider.GetRequiredService<IDataLocationService>()
                .RemoveByEntityAsync(entityId, "erasure");
            removed.Match(count => count, _ => -1).ShouldBe(1);
        }

        (await ByEntityAsync(provider, tenantA, entityId)).ShouldBeEmpty();
        (await ByEntityAsync(provider, tenantB, entityId)).Select(l => l.Id).ShouldBe([idB]);
    }

    [Fact]
    public async Task ByIdOperations_LocationOfAnotherTenant_AreReportedNotFound()
    {
        using var provider = BuildProvider();
        var entityId = NewId("customer");
        var id = await RegisterAsync(provider, NewId("tenant-a"), entityId);

        _ambientTenant = NewId("tenant-b");
        await using var scope = provider.CreateAsyncScope();
        var sut = scope.ServiceProvider.GetRequiredService<IDataLocationService>();

        (await sut.GetLocationAsync(id)).Match(_ => "ok", e => e.GetCode().IfNone("?"))
            .ShouldBe(DataResidencyErrors.LocationNotFoundCode);
        (await sut.RemoveLocationAsync(id, "why")).Match(_ => "ok", e => e.GetCode().IfNone("?"))
            .ShouldBe(DataResidencyErrors.LocationNotFoundCode);
    }

    [Fact]
    public async Task GetByEntityAsync_NoTenant_MultiTenantApplication_FailsClosed()
    {
        using var provider = BuildProvider();
        _ambientTenant = null;
        await using var scope = provider.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<IDataLocationService>().GetByEntityAsync(NewId("customer"));

        result.Match(_ => "ok", e => e.GetCode().IfNone("?")).ShouldBe(DataResidencyErrors.TenantRequiredCode);
    }

    [Fact]
    public async Task Pipeline_RequestOfTenantA_RecordsTheLocationUnderTenantA()
    {
        using var provider = BuildProvider();
        var entityId = NewId("customer");
        var tenantA = NewId("tenant-a");
        var tenantB = NewId("tenant-b");
        _ambientTenant = tenantA;

        await using (var scope = provider.CreateAsyncScope())
        {
            var behavior = ActivatorUtilities.CreateInstance<
                DataResidencyPipelineBehavior<TrackedRequest, TrackedResponse>>(scope.ServiceProvider);
            var result = await behavior.Handle(
                new TrackedRequest(),
                RequestContext.CreateForTest(tenantId: tenantA),
                () => ValueTask.FromResult<Either<EncinaError, TrackedResponse>>(new TrackedResponse(entityId)),
                CancellationToken.None);
            result.IsRight.ShouldBeTrue();
        }

        var forA = await ByEntityAsync(provider, tenantA, entityId);
        forA.Count.ShouldBe(1);
        forA[0].TenantId.ShouldBe(tenantA);
        (await ByEntityAsync(provider, tenantB, entityId)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Queries_RowsSeededDirectlyForTwoTenants_ReturnOnlyTheAmbientTenantsRows()
    {
        // Seeds the read model directly (no projection), so the isolation of the query itself is
        // proved independently of how the rows were produced.
        using var provider = BuildProvider();
        var entityId = NewId("customer");
        var tenantA = NewId("tenant-a");
        var tenantB = NewId("tenant-b");
        foreach (var tenant in new[] { tenantA, tenantB })
        {
            await using var session = _fixture.Store!.LightweightSession();
            var repo = new MartenReadModelRepository<DataLocationReadModel>(
                session, NullLogger<MartenReadModelRepository<DataLocationReadModel>>.Instance);
            var stored = await repo.StoreAsync(new DataLocationReadModel
            {
                Id = Guid.NewGuid(),
                EntityId = entityId,
                DataCategory = "personal-data",
                RegionCode = "DE",
                TenantId = tenant,
                HasViolation = true
            });
            stored.IsRight.ShouldBeTrue();
        }

        _ambientTenant = tenantA;
        await using var scope = provider.CreateAsyncScope();
        var sut = scope.ServiceProvider.GetRequiredService<IDataLocationService>();

        (await sut.GetByEntityAsync(entityId)).Match(r => r.Select(x => x.TenantId).ToList(), _ => []).ShouldBe([tenantA]);
        (await sut.GetByRegionAsync("DE")).Match(r => r.Where(x => x.EntityId == entityId).Select(x => x.TenantId).ToList(), _ => [])
            .ShouldBe([tenantA]);
        (await sut.GetByCategoryAsync("personal-data")).Match(r => r.Where(x => x.EntityId == entityId).Select(x => x.TenantId).ToList(), _ => [])
            .ShouldBe([tenantA]);
        (await sut.GetViolationsAsync()).Match(r => r.Where(x => x.EntityId == entityId).Select(x => x.TenantId).ToList(), _ => [])
            .ShouldBe([tenantA]);
    }

    [NoCrossBorderTransfer]
    public sealed record TrackedRequest : IRequest<TrackedResponse>;

    public sealed record TrackedResponse(string EntityId);
}
