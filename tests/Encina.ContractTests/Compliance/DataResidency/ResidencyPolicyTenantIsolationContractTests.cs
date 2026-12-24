using Encina.Caching;
using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Aggregates;
using Encina.Compliance.DataResidency.Model;
using Encina.Compliance.DataResidency.ReadModels;
using Encina.Compliance.DataResidency.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;
using Encina.Testing.Shouldly;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using static LanguageExt.Prelude;

namespace Encina.ContractTests.Compliance.DataResidency;

/// <summary>
/// Contract of the tenant isolation of <see cref="IResidencyPolicyService"/> in a multi-tenant
/// application (#5246): without a tenant every policy query fails closed with
/// <see cref="DataResidencyErrors.TenantRequiredCode"/>, and a policy of another tenant never
/// decides a request nor is returned.
/// </summary>
public sealed class ResidencyPolicyTenantIsolationContractTests
{
    private readonly List<ResidencyPolicyReadModel> _store = [];
    private readonly IAggregateRepository<ResidencyPolicyAggregate> _repository = CreateRepository();

    private static IAggregateRepository<ResidencyPolicyAggregate> CreateRepository()
    {
        var repository = Substitute.For<IAggregateRepository<ResidencyPolicyAggregate>>();
        repository.CreateAsync(Arg.Any<ResidencyPolicyAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
        return repository;
    }

#pragma warning disable CA1859 // Typed as the interface on purpose: the contract is the public interface and its default parameters.
    private IResidencyPolicyService CreateService(string? tenantId)
    {
        var readModels = Substitute.For<IReadModelRepository<ResidencyPolicyReadModel>>();
        readModels.QueryAsync(
                Arg.Any<Func<IQueryable<ResidencyPolicyReadModel>, IQueryable<ResidencyPolicyReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var query = call.Arg<Func<IQueryable<ResidencyPolicyReadModel>, IQueryable<ResidencyPolicyReadModel>>>();
                IReadOnlyList<ResidencyPolicyReadModel> rows = query(_store.AsQueryable()).ToList();
                return Task.FromResult(Right<EncinaError, IReadOnlyList<ResidencyPolicyReadModel>>(rows));
            });
        readModels.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var row = _store.FirstOrDefault(p => p.Id == call.Arg<Guid>());
                return Task.FromResult(row is null
                    ? Left<EncinaError, ResidencyPolicyReadModel>(EncinaErrors.Create("test.not_found", "not found"))
                    : Right<EncinaError, ResidencyPolicyReadModel>(row));
            });

        var accessor = Substitute.For<IRequestContextAccessor>();
        accessor.RequestContext.Returns(tenantId is null ? null : RequestContext.CreateForTest(tenantId: tenantId));

        return new DefaultResidencyPolicyService(
            _repository,
            readModels,
            Substitute.For<ICacheProvider>(),
            TimeProvider.System,
            accessor,
            Options.Create(new DataResidencyOptions()),
            NullLogger<DefaultResidencyPolicyService>.Instance,
            Substitute.For<ITenantProvider>());
    }
#pragma warning restore CA1859

    private Guid Seed(string tenantId, params string[] regions)
    {
        var row = new ResidencyPolicyReadModel
        {
            Id = Guid.NewGuid(),
            DataCategory = "healthcare-data",
            AllowedRegionCodes = regions,
            IsActive = true,
            TenantId = tenantId
        };
        _store.Add(row);
        return row.Id;
    }

    [Fact]
    public async Task Contract_NoTenant_EveryPolicyQueryFailsClosed()
    {
        Seed("tenant-a", "US");
        var sut = CreateService(tenantId: null);

        (await sut.GetPolicyAsync(Guid.NewGuid())).ShouldBeErrorWithCode(DataResidencyErrors.TenantRequiredCode);
        (await sut.GetPolicyByCategoryAsync("healthcare-data")).ShouldBeErrorWithCode(DataResidencyErrors.TenantRequiredCode);
        (await sut.GetAllPoliciesAsync()).ShouldBeErrorWithCode(DataResidencyErrors.TenantRequiredCode);
        (await sut.IsAllowedAsync("healthcare-data", RegionRegistry.US)).ShouldBeErrorWithCode(DataResidencyErrors.TenantRequiredCode);
        (await sut.GetAllowedRegionsAsync("healthcare-data")).ShouldBeErrorWithCode(DataResidencyErrors.TenantRequiredCode);
    }

    [Fact]
    public async Task Contract_OtherTenantsPolicy_NeverDecidesNorIsReturned()
    {
        var id = Seed("tenant-a", "DE");
        var sut = CreateService(tenantId: "tenant-b");

        (await sut.GetPolicyAsync(id)).ShouldBeErrorWithCode(DataResidencyErrors.PolicyNotFoundCode);
        (await sut.GetPolicyByCategoryAsync("healthcare-data")).ShouldBeErrorWithCode(DataResidencyErrors.PolicyNotFoundCode);
        (await sut.IsAllowedAsync("healthcare-data", RegionRegistry.US)).ShouldBeErrorWithCode(DataResidencyErrors.PolicyNotFoundCode);
        (await sut.GetAllowedRegionsAsync("healthcare-data")).ShouldBeErrorWithCode(DataResidencyErrors.PolicyNotFoundCode);
        (await sut.GetAllPoliciesAsync()).ShouldBeSuccess(rows => rows.ShouldBeEmpty());
    }

    [Fact]
    public async Task Contract_StartupSeedingWithoutTenant_CreatesNothing()
    {
        // Regression of #5326: the refused lookup of the real service is not "no policy".
        var sut = CreateService(tenantId: null);

        var created = await DataResidencyAutoRegistrationHostedService.SeedPolicyAsync(
            sut, "healthcare-data", ["DE"], false, [], NullLogger.Instance, CancellationToken.None);

        created.ShouldBeFalse();
        await _repository.DidNotReceiveWithAnyArgs().CreateAsync(default!, default);
    }

    [Fact]
    public async Task Contract_OwningTenant_StillSeesItsPolicy()
    {
        var id = Seed("tenant-a", "DE");
        var sut = CreateService(tenantId: "tenant-a");

        (await sut.GetPolicyAsync(id)).ShouldBeSuccess(p => p.Id.ShouldBe(id));
        (await sut.IsAllowedAsync("healthcare-data", RegionRegistry.DE)).ShouldBeSuccess(a => a.ShouldBeTrue());
        (await sut.IsAllowedAsync("healthcare-data", RegionRegistry.US)).ShouldBeSuccess(a => a.ShouldBeFalse());
    }
}
