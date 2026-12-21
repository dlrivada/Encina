#pragma warning disable CA2012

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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.DataResidency.Services;

public class DefaultResidencyPolicyServiceTests
{
    private readonly IAggregateRepository<ResidencyPolicyAggregate> _repository;
    private readonly IReadModelRepository<ResidencyPolicyReadModel> _readModelRepository;
    private readonly ICacheProvider _cache;
    private readonly DefaultResidencyPolicyService _sut;

    public DefaultResidencyPolicyServiceTests()
    {
        _repository = Substitute.For<IAggregateRepository<ResidencyPolicyAggregate>>();
        _readModelRepository = Substitute.For<IReadModelRepository<ResidencyPolicyReadModel>>();
        _cache = Substitute.For<ICacheProvider>();

        _sut = new DefaultResidencyPolicyService(
            _repository, _readModelRepository, _cache, TimeProvider.System,
            Substitute.For<IRequestContextAccessor>(),
            Options.Create(new DataResidencyOptions()),
            NullLogger<DefaultResidencyPolicyService>.Instance);
    }

    #region CreatePolicyAsync

    [Fact]
    public async Task CreatePolicyAsync_ValidParams_ReturnsGuid()
    {
        _repository.CreateAsync(Arg.Any<ResidencyPolicyAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Right<EncinaError, LanguageExt.Unit>(unit)));
        _cache.RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var result = await _sut.CreatePolicyAsync(
            "healthcare-data", ["DE", "FR"], false, [],
            null, null, CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        result.Match(id => id.ShouldNotBe(Guid.Empty), _ => { });
    }

    [Fact]
    public async Task CreatePolicyAsync_RepositoryError_ReturnsLeft()
    {
        var error = EncinaErrors.Create("repo.error", "Failed");
        _repository.CreateAsync(Arg.Any<ResidencyPolicyAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Left<EncinaError, LanguageExt.Unit>(error)));

        var result = await _sut.CreatePolicyAsync(
            "data", ["DE"], false, [],
            null, null, CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task CreatePolicyAsync_Exception_ReturnsStoreError()
    {
        _repository.CreateAsync(Arg.Any<ResidencyPolicyAggregate>(), Arg.Any<CancellationToken>())
            .Throws(new InvalidOperationException("DB down"));

        var result = await _sut.CreatePolicyAsync(
            "data", ["DE"], false, [],
            null, null, CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
    }

    #endregion

    #region GetPolicyAsync

    [Fact]
    public async Task GetPolicyAsync_CacheHit_ReturnsCached()
    {
        var policyId = Guid.NewGuid();
        var cached = new ResidencyPolicyReadModel
        {
            Id = policyId,
            DataCategory = "data",
            AllowedRegionCodes = ["DE"],
            CreatedAtUtc = DateTimeOffset.UtcNow,
            LastModifiedAtUtc = DateTimeOffset.UtcNow
        };
        _cache.GetAsync<ResidencyPolicyReadModel>(
                $"dr:policy:{policyId}", Arg.Any<CancellationToken>())
            .Returns(cached);

        var result = await _sut.GetPolicyAsync(policyId, CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        await _repository.DidNotReceive().LoadAsync(policyId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetPolicyAsync_CacheMiss_LoadsFromReadModelRepository()
    {
        var policyId = Guid.NewGuid();
        var readModel = new ResidencyPolicyReadModel
        {
            Id = policyId,
            DataCategory = "healthcare-data",
            AllowedRegionCodes = ["DE", "FR"],
            CreatedAtUtc = DateTimeOffset.UtcNow,
            LastModifiedAtUtc = DateTimeOffset.UtcNow
        };
        _cache.GetAsync<ResidencyPolicyReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((ResidencyPolicyReadModel?)null);
        _readModelRepository.GetByIdAsync(policyId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Right<EncinaError, ResidencyPolicyReadModel>(readModel)));
        _cache.SetAsync(
                Arg.Any<string>(), Arg.Any<ResidencyPolicyReadModel>(),
                Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var result = await _sut.GetPolicyAsync(policyId, CancellationToken.None);

        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task GetPolicyAsync_NotFound_ReturnsError()
    {
        var error = EncinaErrors.Create("not.found", "Not found");
        _cache.GetAsync<ResidencyPolicyReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((ResidencyPolicyReadModel?)null);
        _readModelRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Left<EncinaError, ResidencyPolicyReadModel>(error)));

        var result = await _sut.GetPolicyAsync(Guid.NewGuid(), CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task GetPolicyAsync_StoreException_ReturnsError()
    {
        _cache.GetAsync<ResidencyPolicyReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((ResidencyPolicyReadModel?)null);
        _readModelRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Throws(new InvalidOperationException("DB down"));

        var result = await _sut.GetPolicyAsync(Guid.NewGuid(), CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
    }

    #endregion
}

/// <summary>
/// Tenant isolation rules of <see cref="DefaultResidencyPolicyService"/> (#5246): ambient-tenant
/// query filters, not-found for another tenant's policy, the fail-closed
/// <see cref="DataResidencyOptions.RequireTenantContext"/> auto-detect and the logged opt-out.
/// </summary>
public class DefaultResidencyPolicyServiceTenantScopingTests
{
    private readonly IReadModelRepository<ResidencyPolicyReadModel> _readModels =
        Substitute.For<IReadModelRepository<ResidencyPolicyReadModel>>();
    private readonly ICacheProvider _cache = Substitute.For<ICacheProvider>();
    private readonly IRequestContextAccessor _accessor = Substitute.For<IRequestContextAccessor>();
    private readonly List<ResidencyPolicyReadModel> _store = [];

    public DefaultResidencyPolicyServiceTenantScopingTests()
    {
        // The repository applies the caller's query to the in-memory store, so the tenant
        // predicate of the service is what is exercised.
        _readModels.QueryAsync(
                Arg.Any<Func<IQueryable<ResidencyPolicyReadModel>, IQueryable<ResidencyPolicyReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var query = call.Arg<Func<IQueryable<ResidencyPolicyReadModel>, IQueryable<ResidencyPolicyReadModel>>>();
                IReadOnlyList<ResidencyPolicyReadModel> rows = query(_store.AsQueryable()).ToList();
                return Task.FromResult(Right<EncinaError, IReadOnlyList<ResidencyPolicyReadModel>>(rows));
            });
        _readModels.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var row = _store.FirstOrDefault(p => p.Id == call.Arg<Guid>());
                return Task.FromResult(row is null
                    ? Left<EncinaError, ResidencyPolicyReadModel>(EncinaErrors.Create("test.not_found", "not found"))
                    : Right<EncinaError, ResidencyPolicyReadModel>(row));
            });
    }

    private void SetTenant(string? tenantId) =>
        _accessor.RequestContext.Returns(tenantId is null ? null : RequestContext.CreateForTest(tenantId: tenantId));

#pragma warning disable CA1859 // Typed as the interface on purpose: the tests drive the public contract and its default parameters.
    private IResidencyPolicyService CreateService(
        bool multiTenant = true, bool? requireTenantContext = null, ILogger<DefaultResidencyPolicyService>? logger = null,
        IAggregateRepository<ResidencyPolicyAggregate>? repository = null) =>
        new DefaultResidencyPolicyService(
            repository ?? Substitute.For<IAggregateRepository<ResidencyPolicyAggregate>>(),
            _readModels,
            _cache,
            TimeProvider.System,
            _accessor,
            Options.Create(new DataResidencyOptions { RequireTenantContext = requireTenantContext }),
            logger ?? NullLogger<DefaultResidencyPolicyService>.Instance,
            multiTenant ? Substitute.For<ITenantProvider>() : null);
#pragma warning restore CA1859

    private ResidencyPolicyReadModel Policy(string? tenantId, string category = "healthcare-data", params string[] regions)
    {
        var row = new ResidencyPolicyReadModel
        {
            Id = Guid.NewGuid(),
            DataCategory = category,
            AllowedRegionCodes = regions,
            IsActive = true,
            TenantId = tenantId
        };
        _store.Add(row);
        return row;
    }

    private static string CodeOf(EncinaError error) => error.GetCode().IfNone(string.Empty);

    private static IAggregateRepository<ResidencyPolicyAggregate> RepositoryWith(ResidencyPolicyAggregate aggregate)
    {
        var repository = Substitute.For<IAggregateRepository<ResidencyPolicyAggregate>>();
        repository.LoadAsync(aggregate.Id, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, ResidencyPolicyAggregate>(aggregate));
        repository.SaveAsync(aggregate, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
        repository.CreateAsync(Arg.Any<ResidencyPolicyAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(Unit.Default));
        return repository;
    }

    private static ResidencyPolicyAggregate Aggregate(string tenantId) =>
        ResidencyPolicyAggregate.Create(Guid.NewGuid(), "healthcare-data", ["DE"], false, [], tenantId);

    [Fact]
    public async Task UpdatePolicyAsync_OtherTenantsPolicy_IsNotFoundAndNotChanged()
    {
        var aggregate = Aggregate("tenant-a");
        var repository = RepositoryWith(aggregate);
        SetTenant("tenant-b");

        var result = await CreateService(repository: repository)
            .UpdatePolicyAsync(aggregate.Id, ["US"], false, []);

        result.ShouldBeErrorWithCode(DataResidencyErrors.PolicyNotFoundCode);
        aggregate.AllowedRegionCodes.ShouldBe(["DE"]);
        await repository.DidNotReceiveWithAnyArgs().SaveAsync(default!, default);
    }

    [Fact]
    public async Task DeletePolicyAsync_OtherTenantsPolicy_IsNotFoundAndStaysActive()
    {
        var aggregate = Aggregate("tenant-a");
        var repository = RepositoryWith(aggregate);
        SetTenant("tenant-b");

        var result = await CreateService(repository: repository).DeletePolicyAsync(aggregate.Id, "cleanup");

        result.ShouldBeErrorWithCode(DataResidencyErrors.PolicyNotFoundCode);
        aggregate.IsActive.ShouldBeTrue();
        await repository.DidNotReceiveWithAnyArgs().SaveAsync(default!, default);
    }

    [Fact]
    public async Task UpdateAndDelete_NoTenant_MultiTenantApplication_FailClosed()
    {
        var aggregate = Aggregate("tenant-a");
        var repository = RepositoryWith(aggregate);
        SetTenant(null);
        var sut = CreateService(repository: repository);

        (await sut.UpdatePolicyAsync(aggregate.Id, ["US"], false, []))
            .ShouldBeErrorWithCode(DataResidencyErrors.TenantRequiredCode);
        (await sut.DeletePolicyAsync(aggregate.Id, "cleanup"))
            .ShouldBeErrorWithCode(DataResidencyErrors.TenantRequiredCode);
        await repository.DidNotReceiveWithAnyArgs().LoadAsync(default, default);
    }

    [Fact]
    public async Task UpdateAndDelete_OwnTenant_Succeed()
    {
        var aggregate = Aggregate("tenant-a");
        var repository = RepositoryWith(aggregate);
        SetTenant("tenant-a");
        var sut = CreateService(repository: repository);

        (await sut.UpdatePolicyAsync(aggregate.Id, ["US"], false, [])).ShouldBeSuccess();
        (await sut.DeletePolicyAsync(aggregate.Id, "cleanup")).ShouldBeSuccess();
        aggregate.IsActive.ShouldBeFalse();
    }

    [Theory]
    [InlineData("tenant-a", null, "tenant-a")]
    [InlineData("tenant-a", "tenant-a", "tenant-a")]
    [InlineData(null, "tenant-a", "tenant-a")]
    public async Task CreatePolicyAsync_RecordsThePolicyUnderTheResolvedTenant(
        string? ambient, string? explicitTenant, string expected)
    {
        var repository = RepositoryWith(Aggregate("unused"));
        SetTenant(ambient);

        var result = await CreateService(repository: repository)
            .CreatePolicyAsync("healthcare-data", ["DE"], false, [], explicitTenant);

        result.ShouldBeSuccess();
        await repository.Received(1).CreateAsync(
            Arg.Is<ResidencyPolicyAggregate>(a => a.TenantId == expected), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(null, "")]
    [InlineData("tenant-b", "tenant-a")]
    public async Task CreatePolicyAsync_NoTenantOrAnotherTenant_IsRefused(string? ambient, string? explicitTenant)
    {
        var repository = RepositoryWith(Aggregate("unused"));
        SetTenant(ambient);

        var result = await CreateService(repository: repository)
            .CreatePolicyAsync("healthcare-data", ["DE"], false, [], explicitTenant);

        result.ShouldBeErrorWithCode(DataResidencyErrors.TenantRequiredCode);
        await repository.DidNotReceiveWithAnyArgs().CreateAsync(default!, default);
    }

    [Fact]
    public async Task IsAllowedAsync_OtherTenantsPolicy_DoesNotDecideTheRequest()
    {
        // Regression of #5246: tenant A has "DE only", tenant B has no policy, request region US.
        Policy("tenant-a", regions: "DE");
        SetTenant("tenant-b");

        var result = await CreateService().IsAllowedAsync("healthcare-data", RegionRegistry.US);

        result.ShouldBeErrorWithCode(DataResidencyErrors.PolicyNotFoundCode);
    }

    [Fact]
    public async Task IsAllowedAsync_OwnPolicy_DecidesTheRequest()
    {
        Policy("tenant-a", regions: "DE");
        Policy("tenant-b", regions: "US");
        SetTenant("tenant-b");

        var result = await CreateService().IsAllowedAsync("healthcare-data", RegionRegistry.US);

        result.ShouldBeSuccess(allowed => allowed.ShouldBeTrue());
    }

    [Fact]
    public async Task IsAllowedAsync_NoTenant_MultiTenantApplication_FailsClosed()
    {
        Policy("tenant-a", regions: "US");
        Policy(null, regions: "US");
        SetTenant(null);

        var result = await CreateService(multiTenant: true).IsAllowedAsync("healthcare-data", RegionRegistry.US);

        result.ShouldBeErrorWithCode(DataResidencyErrors.TenantRequiredCode);
    }

    [Fact]
    public async Task IsAllowedAsync_NoTenant_SingleTenantApplication_UsesTenantlessPolicyOnly()
    {
        Policy("tenant-a", regions: "DE");
        Policy(null, regions: "US");
        SetTenant(null);

        var result = await CreateService(multiTenant: false).IsAllowedAsync("healthcare-data", RegionRegistry.US);

        result.ShouldBeSuccess(allowed => allowed.ShouldBeTrue());
    }

    [Fact]
    public async Task GetPolicyByCategory_NoTenant_RequireTrue_FailsClosedEvenWithoutTenancy()
    {
        Policy(null, regions: "US");
        SetTenant(null);

        var result = await CreateService(multiTenant: false, requireTenantContext: true)
            .GetPolicyByCategoryAsync("healthcare-data");

        result.ShouldBeErrorWithCode(DataResidencyErrors.TenantRequiredCode);
    }

    [Fact]
    public async Task GetPolicyByCategory_EmptyTenantId_IsTreatedAsNoTenant()
    {
        Policy(null, regions: "US");
        SetTenant(string.Empty);

        var result = await CreateService(multiTenant: true).GetPolicyByCategoryAsync("healthcare-data");

        result.ShouldBeErrorWithCode(DataResidencyErrors.TenantRequiredCode);
    }

    [Fact]
    public async Task GetPolicyByCategory_NoTenant_RequireFalse_RunsAndLogsOptOutOnce()
    {
        var logger = new FakeLogger<DefaultResidencyPolicyService>();
        Policy(null, regions: "US");
        SetTenant(null);

        var sut = CreateService(multiTenant: true, requireTenantContext: false, logger: logger);
        var result = await sut.GetPolicyByCategoryAsync("healthcare-data");

        result.IsRight.ShouldBeTrue();
        logger.Collector.GetSnapshot().Count(r => r.Level == LogLevel.Warning).ShouldBe(1);
    }

    [Fact]
    public async Task GetAllPolicies_ReturnsOnlyAmbientTenantsPolicies()
    {
        var own = Policy("tenant-b", "cat-1", "DE");
        Policy("tenant-a", "cat-2", "DE");
        Policy(null, "cat-3", "DE");
        SetTenant("tenant-b");

        var result = await CreateService().GetAllPoliciesAsync();

        result.ShouldBeSuccess(rows => rows.Select(r => r.Id).ShouldBe([own.Id]));
    }

    [Fact]
    public async Task GetAllPolicies_NoTenant_MultiTenantApplication_FailsClosed()
    {
        SetTenant(null);

        var result = await CreateService().GetAllPoliciesAsync();

        result.ShouldBeErrorWithCode(DataResidencyErrors.TenantRequiredCode);
    }

    [Fact]
    public async Task GetAllowedRegions_OtherTenantsPolicy_IsNotUsed()
    {
        Policy("tenant-a", regions: "DE");
        SetTenant("tenant-b");

        var result = await CreateService().GetAllowedRegionsAsync("healthcare-data");

        result.ShouldBeErrorWithCode(DataResidencyErrors.PolicyNotFoundCode);
    }

    [Fact]
    public async Task GetAllowedRegions_NoTenant_FailsClosed()
    {
        SetTenant(null);

        var result = await CreateService().GetAllowedRegionsAsync("healthcare-data");

        result.ShouldBeErrorWithCode(DataResidencyErrors.TenantRequiredCode);
    }

    [Fact]
    public async Task GetPolicy_ById_OfOtherTenant_IsNotFoundAndNotCached()
    {
        var other = Policy("tenant-a", regions: "DE");
        SetTenant("tenant-b");

        var result = await CreateService().GetPolicyAsync(other.Id);

        result.ShouldBeErrorWithCode(DataResidencyErrors.PolicyNotFoundCode);
        await _cache.DidNotReceiveWithAnyArgs().SetAsync<ResidencyPolicyReadModel>(default!, default!, default, default);
    }

    [Fact]
    public async Task GetPolicy_ById_TenantNamedDash_DoesNotMatchTenantlessPolicy()
    {
        var tenantless = Policy(null, regions: "DE");
        SetTenant("-");

        var result = await CreateService().GetPolicyAsync(tenantless.Id);

        result.ShouldBeErrorWithCode(DataResidencyErrors.PolicyNotFoundCode);
    }

    [Fact]
    public async Task GetPolicy_CacheHitOfOtherTenant_IsNotFound()
    {
        var other = Policy("tenant-a", regions: "DE");
        _cache.GetAsync<ResidencyPolicyReadModel>($"dr:policy:{other.Id}", Arg.Any<CancellationToken>())
            .Returns(other);
        SetTenant("tenant-b");

        var result = await CreateService().GetPolicyAsync(other.Id);

        result.ShouldBeErrorWithCode(DataResidencyErrors.PolicyNotFoundCode);
    }

    [Fact]
    public async Task GetPolicy_CacheHitOfOwnTenant_IsReturned()
    {
        var own = Policy("tenant-a", regions: "DE");
        _cache.GetAsync<ResidencyPolicyReadModel>($"dr:policy:{own.Id}", Arg.Any<CancellationToken>())
            .Returns(own);
        SetTenant("tenant-a");

        var result = await CreateService().GetPolicyAsync(own.Id);

        result.ShouldBeSuccess(p => p.Id.ShouldBe(own.Id));
    }

    [Fact]
    public async Task GetPolicy_ById_OfOwnTenant_IsReturnedAndCached()
    {
        var own = Policy("tenant-a", regions: "DE");
        SetTenant("tenant-a");

        var result = await CreateService().GetPolicyAsync(own.Id);

        result.ShouldBeSuccess(p => p.Id.ShouldBe(own.Id));
        await _cache.Received(1).SetAsync($"dr:policy:{own.Id}", own, Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetPolicy_NoTenant_MultiTenantApplication_FailsClosed()
    {
        var other = Policy("tenant-a", regions: "DE");
        SetTenant(null);

        var result = await CreateService().GetPolicyAsync(other.Id);

        result.ShouldBeErrorWithCode(DataResidencyErrors.TenantRequiredCode);
    }

    [Fact]
    public void TenantRequired_Error_CarriesCodeAndNoTenantIdentifier()
    {
        var error = DataResidencyErrors.TenantRequired("IsAllowed");

        CodeOf(error).ShouldBe(DataResidencyErrors.TenantRequiredCode);
        error.Message.ShouldContain("IsAllowed");
    }

    [Fact]
    public void AddEncinaDataResidency_Standalone_ResolvesPolicyServiceWithRequestContextAccessor()
    {
        // Registration completeness (AGENTS.md section 3): the policy service needs
        // IRequestContextAccessor, which a standalone AddEncinaDataResidency() must provide.
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Substitute.For<IAggregateRepository<ResidencyPolicyAggregate>>());
        services.AddSingleton(Substitute.For<IReadModelRepository<ResidencyPolicyReadModel>>());
        services.AddSingleton(Substitute.For<IAggregateRepository<DataLocationAggregate>>());
        services.AddSingleton(Substitute.For<IReadModelRepository<DataLocationReadModel>>());
        services.AddSingleton(Substitute.For<ICacheProvider>());
        services.AddEncinaDataResidency(o => o.AutoRegisterFromAttributes = false);

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IResidencyPolicyService>().ShouldBeOfType<DefaultResidencyPolicyService>();
        provider.GetRequiredService<IRequestContextAccessor>().ShouldNotBeNull();
    }
}
