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

using FsCheck;
using FsCheck.Xunit;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using static LanguageExt.Prelude;

namespace Encina.PropertyTests.Compliance.DataResidency;

/// <summary>
/// Property-based proof of the tenant isolation invariant of <see cref="DefaultResidencyPolicyService"/>
/// (#5246): a policy of tenant X never decides, and is never returned to, tenant Y, whatever the
/// tenant identifiers, data category and regions are.
/// </summary>
public class ResidencyPolicyTenantIsolationPropertyTests
{
#pragma warning disable CA1859 // Typed as the interface on purpose: the property drives the public contract and its default parameters.
    private static IResidencyPolicyService CreateService(List<ResidencyPolicyReadModel> store, string tenantId)
    {
        var readModels = Substitute.For<IReadModelRepository<ResidencyPolicyReadModel>>();
        readModels.QueryAsync(
                Arg.Any<Func<IQueryable<ResidencyPolicyReadModel>, IQueryable<ResidencyPolicyReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var query = call.Arg<Func<IQueryable<ResidencyPolicyReadModel>, IQueryable<ResidencyPolicyReadModel>>>();
                IReadOnlyList<ResidencyPolicyReadModel> rows = query(store.AsQueryable()).ToList();
                return Task.FromResult(Right<EncinaError, IReadOnlyList<ResidencyPolicyReadModel>>(rows));
            });
        readModels.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var row = store.FirstOrDefault(p => p.Id == call.Arg<Guid>());
                return Task.FromResult(row is null
                    ? Left<EncinaError, ResidencyPolicyReadModel>(EncinaErrors.Create("test.not_found", "not found"))
                    : Right<EncinaError, ResidencyPolicyReadModel>(row));
            });

        var accessor = Substitute.For<IRequestContextAccessor>();
        accessor.RequestContext.Returns(RequestContext.CreateForTest(tenantId: tenantId));

        return new DefaultResidencyPolicyService(
            Substitute.For<IAggregateRepository<ResidencyPolicyAggregate>>(),
            readModels,
            Substitute.For<ICacheProvider>(),
            TimeProvider.System,
            accessor,
            Options.Create(new DataResidencyOptions()),
            NullLogger<DefaultResidencyPolicyService>.Instance,
            Substitute.For<ITenantProvider>());
    }
#pragma warning restore CA1859

    [Property(MaxTest = 50)]
    public bool StartupSeeding_CreatesOnlyWhenTheLookupSaysPolicyNotFound(NonEmptyString code)
    {
        var policyService = Substitute.For<IResidencyPolicyService>();
        policyService.GetPolicyByCategoryAsync("data", Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, ResidencyPolicyReadModel>(EncinaErrors.Create(code.Get, "no")));
        policyService.CreatePolicyAsync(default!, default!, default, default!)
            .ReturnsForAnyArgs(Right<EncinaError, Guid>(Guid.NewGuid()));

        var created = DataResidencyAutoRegistrationHostedService.SeedPolicyAsync(
            policyService, "data", [], false, [], NullLogger.Instance, CancellationToken.None).Result;

        return created == (code.Get == DataResidencyErrors.PolicyNotFoundCode);
    }

    [Property(MaxTest = 50)]
    public bool PolicyOfTenantX_NeverDecidesTenantY(NonEmptyString tenant, NonEmptyString category)
    {
        var tenantX = $"x-{tenant.Get}";
        var tenantY = $"y-{tenant.Get}";
        var store = new List<ResidencyPolicyReadModel>
        {
            new()
            {
                Id = Guid.NewGuid(),
                DataCategory = category.Get,
                AllowedRegionCodes = ["DE"],
                IsActive = true,
                TenantId = tenantX
            }
        };
        var id = store[0].Id;
        var forY = CreateService(store, tenantY);
        var forX = CreateService(store, tenantX);

        var isAllowedY = forY.IsAllowedAsync(category.Get, RegionRegistry.US).AsTask().Result;
        var regionsY = forY.GetAllowedRegionsAsync(category.Get).AsTask().Result;
        var byCategoryY = forY.GetPolicyByCategoryAsync(category.Get).AsTask().Result;
        var byIdY = forY.GetPolicyAsync(id).AsTask().Result;
        var allY = forY.GetAllPoliciesAsync().AsTask().Result;
        var isAllowedX = forX.IsAllowedAsync(category.Get, RegionRegistry.DE).AsTask().Result;

        return isAllowedY.IsLeft
            && regionsY.IsLeft
            && byCategoryY.IsLeft
            && byIdY.IsLeft
            && allY.Match(rows => rows.Count == 0, _ => false)
            && isAllowedX.Match(allowed => allowed, _ => false);
    }
}
