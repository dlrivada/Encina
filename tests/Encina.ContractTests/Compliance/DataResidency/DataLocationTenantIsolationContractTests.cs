using Encina.Caching;
using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Aggregates;
using Encina.Compliance.DataResidency.Attributes;
using Encina.Compliance.DataResidency.Model;
using Encina.Compliance.DataResidency.ReadModels;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;
using Encina.Testing.Shouldly;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using static LanguageExt.Prelude;

namespace Encina.ContractTests.Compliance.DataResidency;

/// <summary>
/// Contract of the tenant isolation of <see cref="IDataLocationService"/> in a multi-tenant
/// application (#5329): without a tenant every operation fails closed with
/// <see cref="DataResidencyErrors.TenantRequiredCode"/>, a location of another tenant is never
/// returned nor changed, and the pipeline behavior records each location under the request tenant.
/// The service is resolved from the container, so the registration is part of the contract.
/// </summary>
public sealed class DataLocationTenantIsolationContractTests
{
    private const string EntityId = "customer-42";

    private readonly Dictionary<Guid, DataLocationAggregate> _aggregates = [];
    private readonly List<DataLocationReadModel> _readModels = [];
    private string? _ambientTenant;

    private ServiceProvider BuildProvider()
    {
        var repository = Substitute.For<IAggregateRepository<DataLocationAggregate>>();
        repository.CreateAsync(Arg.Any<DataLocationAggregate>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var aggregate = call.Arg<DataLocationAggregate>();
                _aggregates[aggregate.Id] = aggregate;
                _readModels.Add(new DataLocationReadModel
                {
                    Id = aggregate.Id,
                    EntityId = aggregate.EntityId,
                    DataCategory = aggregate.DataCategory,
                    RegionCode = aggregate.RegionCode,
                    TenantId = aggregate.TenantId
                });
                return Task.FromResult(Right<EncinaError, Unit>(unit));
            });
        repository.LoadAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(_aggregates.TryGetValue(call.Arg<Guid>(), out var found)
                ? Right<EncinaError, DataLocationAggregate>(found)
                : Left<EncinaError, DataLocationAggregate>(EncinaErrors.Create("test.not_found", "not found"))));
        repository.SaveAsync(Arg.Any<DataLocationAggregate>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var aggregate = call.Arg<DataLocationAggregate>();
                _readModels.Single(m => m.Id == aggregate.Id).IsRemoved = aggregate.IsRemoved;
                return Task.FromResult(Right<EncinaError, Unit>(unit));
            });

        var readModels = Substitute.For<IReadModelRepository<DataLocationReadModel>>();
        readModels.QueryAsync(
                Arg.Any<Func<IQueryable<DataLocationReadModel>, IQueryable<DataLocationReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var query = call.Arg<Func<IQueryable<DataLocationReadModel>, IQueryable<DataLocationReadModel>>>();
                IReadOnlyList<DataLocationReadModel> rows = query(_readModels.AsQueryable()).ToList();
                return Task.FromResult(Right<EncinaError, IReadOnlyList<DataLocationReadModel>>(rows));
            });
        readModels.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var row = _readModels.FirstOrDefault(m => m.Id == call.Arg<Guid>());
                return Task.FromResult(row is null
                    ? Left<EncinaError, DataLocationReadModel>(EncinaErrors.Create("test.not_found", "not found"))
                    : Right<EncinaError, DataLocationReadModel>(row));
            });

        var accessor = Substitute.For<IRequestContextAccessor>();
        accessor.RequestContext.Returns(_ => _ambientTenant is null ? null : RequestContext.CreateForTest(tenantId: _ambientTenant));

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Substitute.For<IAggregateRepository<ResidencyPolicyAggregate>>());
        services.AddSingleton(Substitute.For<IReadModelRepository<ResidencyPolicyReadModel>>());
        services.AddSingleton(repository);
        services.AddSingleton(readModels);
        services.AddSingleton(Substitute.For<ICacheProvider>());
        services.AddSingleton(accessor);
        services.AddSingleton(Substitute.For<ITenantProvider>());
        services.AddEncinaDataResidency(o => o.AutoRegisterFromAttributes = false);

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private async Task<Guid> RegisterAsync(ServiceProvider provider, string tenantId)
    {
        _ambientTenant = tenantId;
        using var scope = provider.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IDataLocationService>()
            .RegisterLocationAsync(EntityId, "personal-data", "DE", StorageType.Primary);
        return result.Match(id => id, e => throw new InvalidOperationException(e.GetCode().IfNone("?")));
    }

    [Fact]
    public async Task Contract_NoTenant_EveryLocationOperationFailsClosed()
    {
        using var provider = BuildProvider();
        await RegisterAsync(provider, "tenant-a");
        _ambientTenant = null;
        using var scope = provider.CreateScope();
        var sut = scope.ServiceProvider.GetRequiredService<IDataLocationService>();
        var id = Guid.NewGuid();
        const string required = DataResidencyErrors.TenantRequiredCode;

        (await sut.RegisterLocationAsync(EntityId, "personal-data", "DE", StorageType.Primary)).ShouldBeErrorWithCode(required);
        (await sut.MigrateLocationAsync(id, "FR", "why")).ShouldBeErrorWithCode(required);
        (await sut.VerifyLocationAsync(id)).ShouldBeErrorWithCode(required);
        (await sut.RemoveLocationAsync(id, "why")).ShouldBeErrorWithCode(required);
        (await sut.RemoveByEntityAsync(EntityId, "why")).ShouldBeErrorWithCode(required);
        (await sut.DetectViolationAsync(id, "personal-data", "US", "d")).ShouldBeErrorWithCode(required);
        (await sut.ResolveViolationAsync(id, "fixed")).ShouldBeErrorWithCode(required);
        (await sut.GetLocationAsync(id)).ShouldBeErrorWithCode(required);
        (await sut.GetByEntityAsync(EntityId)).ShouldBeErrorWithCode(required);
        (await sut.GetByRegionAsync("DE")).ShouldBeErrorWithCode(required);
        (await sut.GetByCategoryAsync("personal-data")).ShouldBeErrorWithCode(required);
        (await sut.GetViolationsAsync()).ShouldBeErrorWithCode(required);
    }

    [Fact]
    public async Task Contract_OtherTenantsLocation_NeverReturnedNorChanged()
    {
        using var provider = BuildProvider();
        var idA = await RegisterAsync(provider, "tenant-a");
        await RegisterAsync(provider, "tenant-b");
        _ambientTenant = "tenant-b";
        using var scope = provider.CreateScope();
        var sut = scope.ServiceProvider.GetRequiredService<IDataLocationService>();

        (await sut.GetLocationAsync(idA)).ShouldBeErrorWithCode(DataResidencyErrors.LocationNotFoundCode);
        (await sut.MigrateLocationAsync(idA, "FR", "why")).ShouldBeErrorWithCode(DataResidencyErrors.LocationNotFoundCode);
        (await sut.RemoveLocationAsync(idA, "why")).ShouldBeErrorWithCode(DataResidencyErrors.LocationNotFoundCode);
        (await sut.GetByEntityAsync(EntityId)).ShouldBeSuccess(rows => rows.Select(r => r.TenantId).ShouldBe(["tenant-b"]));
        (await sut.GetByCategoryAsync("personal-data")).ShouldBeSuccess(rows => rows.Select(r => r.TenantId).ShouldBe(["tenant-b"]));
        _aggregates[idA].RegionCode.ShouldBe("DE");
        _aggregates[idA].IsRemoved.ShouldBeFalse();
    }

    [Fact]
    public async Task Contract_RemoveByEntity_RemovesOnlyTheCallersTenant()
    {
        using var provider = BuildProvider();
        var idA = await RegisterAsync(provider, "tenant-a");
        var idB = await RegisterAsync(provider, "tenant-b");
        _ambientTenant = "tenant-a";
        using var scope = provider.CreateScope();

        var removed = await scope.ServiceProvider.GetRequiredService<IDataLocationService>()
            .RemoveByEntityAsync(EntityId, "erasure");

        removed.ShouldBeSuccess(count => count.ShouldBe(1));
        _aggregates[idA].IsRemoved.ShouldBeTrue();
        _aggregates[idB].IsRemoved.ShouldBeFalse();
    }

    [Fact]
    public async Task Contract_PipelineBehavior_RecordsTheLocationUnderTheRequestTenant()
    {
        var regionProvider = Substitute.For<IRegionContextProvider>();
        regionProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Region>(RegionRegistry.DE));
        var policyService = Substitute.For<IResidencyPolicyService>();
        policyService.IsAllowedAsync(Arg.Any<string>(), Arg.Any<Region>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, bool>(true));
        var locationService = Substitute.For<IDataLocationService>();
        locationService.RegisterLocationAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<StorageType>(),
                Arg.Any<IReadOnlyDictionary<string, string>?>(), Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));
        var sut = new DataResidencyPipelineBehavior<TrackedRequest, TrackedResponse>(
            regionProvider, policyService, Substitute.For<ICrossBorderTransferValidator>(), locationService,
            Substitute.For<IAdequacyDecisionProvider>(), Substitute.For<IRecipientCertificationResolver>(),
            Options.Create(new DataResidencyOptions { EnforcementMode = DataResidencyEnforcementMode.Block }),
            TimeProvider.System,
            NullLogger<DataResidencyPipelineBehavior<TrackedRequest, TrackedResponse>>.Instance);

        var result = await sut.Handle(
            new TrackedRequest(),
            RequestContext.CreateForTest(tenantId: "tenant-a"),
            () => ValueTask.FromResult<Either<EncinaError, TrackedResponse>>(new TrackedResponse(EntityId)),
            CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        await locationService.Received(1).RegisterLocationAsync(
            EntityId, Arg.Any<string>(), "DE", StorageType.Primary,
            Arg.Any<IReadOnlyDictionary<string, string>?>(), "tenant-a", Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
    }

    [DataResidency("DE")]
    private sealed record TrackedRequest : IRequest<TrackedResponse>;

    private sealed record TrackedResponse(string EntityId);
}
