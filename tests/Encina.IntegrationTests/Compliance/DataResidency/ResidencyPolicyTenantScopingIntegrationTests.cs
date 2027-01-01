using Encina.Caching;
using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Aggregates;
using Encina.Compliance.DataResidency.Model;
using Encina.Compliance.DataResidency.ReadModels;
using Encina.Compliance.DataResidency.Services;
using Encina.IntegrationTests.Infrastructure.Marten.Fixtures;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;

using Marten;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Encina.IntegrationTests.Compliance.DataResidency;

/// <summary>
/// Proves that <see cref="DefaultResidencyPolicyService"/> policy queries are scoped by the ambient
/// tenant against a real PostgreSQL/Marten backend (#5246), through
/// <see cref="MartenReadModelRepository{TReadModel}"/>.
/// </summary>
[Collection(MartenCollection.Name)]
[Trait("Category", "Integration")]
[Trait("Database", "PostgreSQL")]
public sealed class ResidencyPolicyTenantScopingIntegrationTests : IAsyncLifetime
{
    private readonly MartenFixture _fixture;

    // Succeeds on create, so a seeding attempt is visible and never ends as a failed Left.
    private readonly IAggregateRepository<ResidencyPolicyAggregate> _repository =
        Substitute.For<IAggregateRepository<ResidencyPolicyAggregate>>();

    public ResidencyPolicyTenantScopingIntegrationTests(MartenFixture fixture)
    {
        _fixture = fixture;
        _repository.CreateAsync(Arg.Any<ResidencyPolicyAggregate>(), Arg.Any<CancellationToken>())
            .Returns(LanguageExt.Prelude.Right<EncinaError, LanguageExt.Unit>(LanguageExt.Unit.Default));
    }

    public ValueTask InitializeAsync()
    {
        Assert.SkipUnless(_fixture.IsAvailable, "Marten PostgreSQL container not available");
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task IsAllowedAsync_TenantAPolicyDeOnly_TenantBWithoutPolicy_IsNotDecidedByTenantA()
    {
        // Arrange: tenant A has a "DE only" policy, tenant B has none.
        var category = $"healthcare-{Guid.NewGuid():N}";
        await StoreAsync(new ResidencyPolicyReadModel
        {
            Id = Guid.NewGuid(),
            DataCategory = category,
            AllowedRegionCodes = ["DE"],
            IsActive = true,
            TenantId = "tenant-a"
        });

        // Act
        var forB = await CreateService("tenant-b").IsAllowedAsync(category, RegionRegistry.US);
        var forA = await CreateService("tenant-a").IsAllowedAsync(category, RegionRegistry.US);

        // Assert
        forB.IsLeft.ShouldBeTrue();
        forB.IfLeft(e => e.GetCode().IfSome(c => c.ShouldBe(DataResidencyErrors.PolicyNotFoundCode)));
        forA.IsRight.ShouldBeTrue();
        forA.IfRight(allowed => allowed.ShouldBeFalse());
    }

    [Fact]
    public async Task GetPolicyByCategoryAsync_TwoTenantsSameCategory_EachSeesOwnPolicy()
    {
        var category = $"financial-{Guid.NewGuid():N}";
        await StoreAsync(new ResidencyPolicyReadModel
        {
            Id = Guid.NewGuid(),
            DataCategory = category,
            AllowedRegionCodes = ["DE"],
            IsActive = true,
            TenantId = "tenant-a"
        });
        await StoreAsync(new ResidencyPolicyReadModel
        {
            Id = Guid.NewGuid(),
            DataCategory = category,
            AllowedRegionCodes = ["US"],
            IsActive = true,
            TenantId = "tenant-b"
        });

        var forA = await CreateService("tenant-a").GetPolicyByCategoryAsync(category);
        var forB = await CreateService("tenant-b").GetPolicyByCategoryAsync(category);

        forA.IfRight(p => p.AllowedRegionCodes.ShouldBe(["DE"]));
        forB.IfRight(p => p.AllowedRegionCodes.ShouldBe(["US"]));
        forA.IsRight.ShouldBeTrue();
        forB.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task IsAllowedAsync_NoTenant_MultiTenantApplication_FailsClosed()
    {
        var result = await CreateService(tenantId: null).IsAllowedAsync("any-category", RegionRegistry.US);

        result.IsLeft.ShouldBeTrue();
        result.IfLeft(e => e.GetCode().IfSome(c => c.ShouldBe(DataResidencyErrors.TenantRequiredCode)));
    }

    [Fact]
    public async Task StartupSeeding_NoTenant_MultiTenantApplication_CreatesNothingOnAnyStart()
    {
        // Regression of #5326, with the real read model repository behind the service.
        var category = $"seeded-{Guid.NewGuid():N}";

        (await SeedAsync(category)).ShouldBeFalse();
        (await SeedAsync(category)).ShouldBeFalse();
        await _repository.DidNotReceiveWithAnyArgs().CreateAsync(default!, default);
    }

    [Fact]
    public async Task StartupSeeding_SingleTenantApplication_ExistingTenantlessPolicy_IsNotCreatedAgain()
    {
        var category = $"seeded-{Guid.NewGuid():N}";
        await StoreAsync(new ResidencyPolicyReadModel
        {
            Id = Guid.NewGuid(),
            DataCategory = category,
            AllowedRegionCodes = ["DE"],
            IsActive = true
        });

        (await SeedAsync(category, multiTenant: false)).ShouldBeFalse();
        await _repository.DidNotReceiveWithAnyArgs().CreateAsync(default!, default);
    }

    [Fact]
    public async Task StartupSeeding_ThroughTheRealRegistration_SecondStartDoesNotCreateAnotherPolicy()
    {
        // Regression of #5326 M1: AddDataResidencyAggregates must register the projections that
        // write the read model the lookup reads, or every start seeds again. The real aggregate
        // repository and registration are used, and the read model is never written by hand.
        var category = $"seeded-di-{Guid.NewGuid():N}";
        await using var provider = BuildRegisteredProvider();

        var first = await SeedInNewScopeAsync(provider, category);
        var second = await SeedInNewScopeAsync(provider, category);

        first.ShouldBeTrue();
        second.ShouldBeFalse();
        using var scope = provider.CreateScope();
        var readModels = scope.ServiceProvider.GetRequiredService<IReadModelRepository<ResidencyPolicyReadModel>>();
        var policies = await readModels.QueryAsync(q => q.Where(p => p.DataCategory == category));
        policies.IsRight.ShouldBeTrue($"the policy read model should be queryable: {policies}");
        policies.IfRight(found => found.Count.ShouldBe(1));
    }

    private ServiceProvider BuildRegisteredProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(_fixture.Store!);
        services.AddScoped(sp => sp.GetRequiredService<IDocumentStore>().LightweightSession());
        services.AddScoped(_ => Substitute.For<IRequestContext>());
        services.AddEncinaMarten(_ => { });
        services.AddDataResidencyAggregates();

        services.AddSingleton(Substitute.For<ICacheProvider>());
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(Substitute.For<IRequestContextAccessor>());
        services.AddSingleton(Options.Create(new DataResidencyOptions()));
        services.AddScoped<IResidencyPolicyService, DefaultResidencyPolicyService>();

        return services.BuildServiceProvider();
    }

    private static async Task<bool> SeedInNewScopeAsync(ServiceProvider provider, string category)
    {
        using var scope = provider.CreateScope();
        return await DataResidencyAutoRegistrationHostedService.SeedPolicyAsync(
            scope.ServiceProvider.GetRequiredService<IResidencyPolicyService>(),
            category, ["DE"], false, [], NullLogger.Instance, CancellationToken.None);
    }

    private async Task<bool> SeedAsync(string category, bool multiTenant = true) =>
        await DataResidencyAutoRegistrationHostedService.SeedPolicyAsync(
            CreateService(tenantId: null, multiTenant), category, ["DE"], false, [], NullLogger.Instance, CancellationToken.None);

    private async Task StoreAsync(ResidencyPolicyReadModel model)
    {
        await using var session = _fixture.Store!.LightweightSession();
        var repo = new MartenReadModelRepository<ResidencyPolicyReadModel>(
            session, NullLogger<MartenReadModelRepository<ResidencyPolicyReadModel>>.Instance);
        var result = await repo.StoreAsync(model);
        result.IsRight.ShouldBeTrue($"Seeding a residency policy read model should succeed: {result}");
    }

#pragma warning disable CA1859 // Typed as the interface on purpose: the tests drive the public contract and its default parameters.
    private IResidencyPolicyService CreateService(string? tenantId, bool multiTenant = true)
    {
        var session = _fixture.Store!.LightweightSession();
        var readModelRepository = new MartenReadModelRepository<ResidencyPolicyReadModel>(
            session, NullLogger<MartenReadModelRepository<ResidencyPolicyReadModel>>.Instance);

        var accessor = Substitute.For<IRequestContextAccessor>();
        accessor.RequestContext.Returns(
            tenantId is null ? null : RequestContext.CreateForTest(tenantId: tenantId));

        return new DefaultResidencyPolicyService(
            _repository,
            readModelRepository,
            Substitute.For<ICacheProvider>(),
            TimeProvider.System,
            accessor,
            Options.Create(new DataResidencyOptions()),
            NullLogger<DefaultResidencyPolicyService>.Instance,
            multiTenant ? Substitute.For<ITenantProvider>() : null);
    }
#pragma warning restore CA1859
}
