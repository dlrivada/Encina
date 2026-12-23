#pragma warning disable CA2012

using Encina.Caching;
using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Attributes;
using Encina.Compliance.DataResidency.Aggregates;
using Encina.Compliance.DataResidency.Model;
using Encina.Compliance.DataResidency.ReadModels;
using Encina.Compliance.DataResidency.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.DataResidency.Services;

public class DefaultDataLocationServiceTests
{
    private readonly IAggregateRepository<DataLocationAggregate> _repository;
    private readonly IReadModelRepository<DataLocationReadModel> _readModelRepository;
    private readonly ICacheProvider _cache;
    private readonly DefaultDataLocationService _sut;

    public DefaultDataLocationServiceTests()
    {
        _repository = Substitute.For<IAggregateRepository<DataLocationAggregate>>();
        _readModelRepository = Substitute.For<IReadModelRepository<DataLocationReadModel>>();
        _cache = Substitute.For<ICacheProvider>();

        _sut = new DefaultDataLocationService(
            _repository, _readModelRepository, _cache, TimeProvider.System,
            Substitute.For<IRequestContextAccessor>(),
            Microsoft.Extensions.Options.Options.Create(new DataResidencyOptions()),
            NullLogger<DefaultDataLocationService>.Instance);
    }

    #region RegisterLocationAsync

    [Fact]
    public async Task RegisterLocationAsync_ValidParams_ReturnsGuid()
    {
        _repository.CreateAsync(Arg.Any<DataLocationAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Right<EncinaError, LanguageExt.Unit>(unit)));
        _cache.RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var result = await _sut.RegisterLocationAsync(
            "entity-1", "personal-data", "DE", StorageType.Primary,
            null, null, null, CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        result.Match(id => id.ShouldNotBe(Guid.Empty), _ => { });
    }

    [Fact]
    public async Task RegisterLocationAsync_RepositoryError_ReturnsLeft()
    {
        var error = EncinaErrors.Create("repo.error", "Failed");
        _repository.CreateAsync(Arg.Any<DataLocationAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Left<EncinaError, LanguageExt.Unit>(error)));

        var result = await _sut.RegisterLocationAsync(
            "entity-1", "personal-data", "DE", StorageType.Primary,
            null, null, null, CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task RegisterLocationAsync_Exception_ReturnsStoreError()
    {
        _repository.CreateAsync(Arg.Any<DataLocationAggregate>(), Arg.Any<CancellationToken>())
            .Throws(new InvalidOperationException("DB down"));

        var result = await _sut.RegisterLocationAsync(
            "entity-1", "personal-data", "DE", StorageType.Primary,
            null, null, null, CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
    }

    #endregion

    #region GetLocationAsync

    [Fact]
    public async Task GetLocationAsync_CacheHit_ReturnsCached()
    {
        var locationId = Guid.NewGuid();
        var cached = new DataLocationReadModel
        {
            Id = locationId,
            EntityId = "entity-1",
            DataCategory = "data",
            RegionCode = "DE",
            StorageType = StorageType.Primary,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            LastModifiedAtUtc = DateTimeOffset.UtcNow
        };
        _cache.GetAsync<DataLocationReadModel>(
                $"dr:location:{locationId}", Arg.Any<CancellationToken>())
            .Returns(cached);

        var result = await _sut.GetLocationAsync(locationId, CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        await _repository.DidNotReceive().LoadAsync(locationId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetLocationAsync_CacheMiss_LoadsFromReadModelRepository()
    {
        var locationId = Guid.NewGuid();
        var readModel = new DataLocationReadModel
        {
            Id = locationId,
            EntityId = "entity-1",
            DataCategory = "data",
            RegionCode = "DE",
            StorageType = StorageType.Primary,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            LastModifiedAtUtc = DateTimeOffset.UtcNow
        };
        _cache.GetAsync<DataLocationReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((DataLocationReadModel?)null);
        _readModelRepository.GetByIdAsync(locationId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Right<EncinaError, DataLocationReadModel>(readModel)));
        _cache.SetAsync(
                Arg.Any<string>(), Arg.Any<DataLocationReadModel>(),
                Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var result = await _sut.GetLocationAsync(locationId, CancellationToken.None);

        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task GetLocationAsync_NotFound_ReturnsError()
    {
        var error = EncinaErrors.Create("not.found", "Not found");
        _cache.GetAsync<DataLocationReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((DataLocationReadModel?)null);
        _readModelRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Left<EncinaError, DataLocationReadModel>(error)));

        var result = await _sut.GetLocationAsync(Guid.NewGuid(), CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task GetLocationAsync_StoreException_ReturnsError()
    {
        _cache.GetAsync<DataLocationReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((DataLocationReadModel?)null);
        _readModelRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Throws(new InvalidOperationException("DB down"));

        var result = await _sut.GetLocationAsync(Guid.NewGuid(), CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
    }

    #endregion
}

/// <summary>
/// The pipeline behavior records each data location under the tenant of the request (#5329).
/// </summary>
public class DataResidencyPipelineLocationTenantTests
{
    private readonly IDataLocationService _locations = Substitute.For<IDataLocationService>();

    private DataResidencyPipelineBehavior<TrackedRequest, TrackedResponse> CreateBehavior()
    {
        var regions = Substitute.For<IRegionContextProvider>();
        regions.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Region>(RegionRegistry.DE));

        return new DataResidencyPipelineBehavior<TrackedRequest, TrackedResponse>(
            regions,
            Substitute.For<IResidencyPolicyService>(),
            Substitute.For<ICrossBorderTransferValidator>(),
            _locations,
            Substitute.For<IAdequacyDecisionProvider>(),
            Substitute.For<IRecipientCertificationResolver>(),
            Microsoft.Extensions.Options.Options.Create(new DataResidencyOptions
            {
                EnforcementMode = DataResidencyEnforcementMode.Warn,
                TrackDataLocations = true
            }),
            TimeProvider.System,
            NullLogger<DataResidencyPipelineBehavior<TrackedRequest, TrackedResponse>>.Instance);
    }

    private Task<LanguageExt.Either<EncinaError, TrackedResponse>> RunAsync(string? tenantId, string entityId = "customer-42") =>
        CreateBehavior().Handle(
            new TrackedRequest(),
            RequestContext.CreateForTest(tenantId: tenantId),
            () => ValueTask.FromResult<LanguageExt.Either<EncinaError, TrackedResponse>>(new TrackedResponse(entityId)),
            CancellationToken.None).AsTask();

    [Fact]
    public async Task Handle_RequestOfATenant_RecordsTheLocationUnderThatTenant()
    {
        _locations.RegisterLocationAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<StorageType>(),
                Arg.Any<IReadOnlyDictionary<string, string>?>(), Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));

        var result = await RunAsync("tenant-a");

        result.IsRight.ShouldBeTrue();
        await _locations.Received(1).RegisterLocationAsync(
            "customer-42", Arg.Any<string>(), "DE", StorageType.Primary,
            Arg.Any<IReadOnlyDictionary<string, string>?>(), "tenant-a", Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_RecordingFails_StillReturnsTheHandlerResponse()
    {
        _locations.RegisterLocationAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<StorageType>(),
                Arg.Any<IReadOnlyDictionary<string, string>?>(), Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, Guid>(DataResidencyErrors.TenantRequired("RegisterLocation")));

        var result = await RunAsync("tenant-a");

        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_ResponseWithoutEntityId_RecordsNothing()
    {
        var result = await RunAsync("tenant-a", entityId: " ");

        result.IsRight.ShouldBeTrue();
        await _locations.DidNotReceiveWithAnyArgs().RegisterLocationAsync(
            default!, default!, default!, default, default, default, default, default);
    }

    [NoCrossBorderTransfer]
    private sealed record TrackedRequest : IRequest<TrackedResponse>;

    private sealed record TrackedResponse(string EntityId);
}

/// <summary>
/// Tenant scoping of <see cref="DefaultDataLocationService"/> (#5329): two tenants share the same
/// entity id and each operation must see, change and remove only the ambient tenant's locations.
/// </summary>
public class DefaultDataLocationServiceTenantScopeTests
{
    private const string EntityId = "customer-42";

    private readonly Dictionary<Guid, DataLocationAggregate> _aggregates = [];
    private readonly List<DataLocationReadModel> _readModels = [];
    private readonly Dictionary<string, DataLocationReadModel> _cacheEntries = [];
    private readonly ICacheProvider _cache = Substitute.For<ICacheProvider>();

    public DefaultDataLocationServiceTenantScopeTests()
    {
        _cache.GetAsync<DataLocationReadModel>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(_cacheEntries.GetValueOrDefault(call.Arg<string>())));
        _cache.SetAsync(Arg.Any<string>(), Arg.Any<DataLocationReadModel>(), Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                _cacheEntries[call.ArgAt<string>(0)] = call.ArgAt<DataLocationReadModel>(1);
                return Task.CompletedTask;
            });
        _cache.RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                _cacheEntries.Remove(call.Arg<string>());
                return Task.CompletedTask;
            });
    }

    private DefaultDataLocationService CreateService(
        string? tenantId,
        bool multiTenant = true,
        bool? requireTenantContext = null)
    {
        var repository = Substitute.For<IAggregateRepository<DataLocationAggregate>>();
        repository.CreateAsync(Arg.Any<DataLocationAggregate>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var aggregate = call.Arg<DataLocationAggregate>();
                _aggregates[aggregate.Id] = aggregate;
                _readModels.Add(ProjectionOf(aggregate));
                return Task.FromResult(Right<EncinaError, LanguageExt.Unit>(unit));
            });
        repository.LoadAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(_aggregates.TryGetValue(call.Arg<Guid>(), out var found)
                ? Right<EncinaError, DataLocationAggregate>(found)
                : Left<EncinaError, DataLocationAggregate>(EncinaErrors.Create("test.not_found", "not found"))));
        repository.SaveAsync(Arg.Any<DataLocationAggregate>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var aggregate = call.Arg<DataLocationAggregate>();
                var model = _readModels.Single(m => m.Id == aggregate.Id);
                model.IsRemoved = aggregate.IsRemoved;
                model.HasViolation = aggregate.HasViolation;
                model.RegionCode = aggregate.RegionCode;
                return Task.FromResult(Right<EncinaError, LanguageExt.Unit>(unit));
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
        accessor.RequestContext.Returns(tenantId is null ? null : RequestContext.CreateForTest(tenantId: tenantId));

        return new DefaultDataLocationService(
            repository,
            readModels,
            _cache,
            TimeProvider.System,
            accessor,
            Microsoft.Extensions.Options.Options.Create(new DataResidencyOptions { RequireTenantContext = requireTenantContext }),
            NullLogger<DefaultDataLocationService>.Instance,
            multiTenant ? Substitute.For<ITenantProvider>() : null);
    }

    private static DataLocationReadModel ProjectionOf(DataLocationAggregate aggregate) => new()
    {
        Id = aggregate.Id,
        EntityId = aggregate.EntityId,
        DataCategory = aggregate.DataCategory,
        RegionCode = aggregate.RegionCode,
        TenantId = aggregate.TenantId,
        HasViolation = aggregate.HasViolation,
        IsRemoved = aggregate.IsRemoved
    };

    private async Task<Guid> RegisterAsync(string? tenantId, string entityId = EntityId, string category = "personal-data")
    {
        var result = await CreateService(tenantId, multiTenant: tenantId is not null).RegisterLocationAsync(
            entityId, category, "DE", StorageType.Primary, null, null, null, CancellationToken.None);
        return result.Match(id => id, e => throw new InvalidOperationException(e.GetCode().IfNone("?")));
    }

    private static string CodeOf(LanguageExt.Either<EncinaError, LanguageExt.Unit> result) =>
        result.Match(_ => "ok", e => e.GetCode().IfNone("?"));

    [Fact]
    public async Task RegisterLocationAsync_AmbientTenant_RecordsTheLocationUnderThatTenant()
    {
        var id = await RegisterAsync("tenant-a");

        _aggregates[id].TenantId.ShouldBe("tenant-a");
        _readModels.Single().TenantId.ShouldBe("tenant-a");
    }

    [Fact]
    public async Task RegisterLocationAsync_ExplicitTenantContradictingAmbient_IsRefusedAndNothingIsStored()
    {
        var result = await CreateService("tenant-a").RegisterLocationAsync(
            EntityId, "personal-data", "DE", StorageType.Primary, null, "tenant-b", null, CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
        result.IfLeft(e => e.GetCode().IfSome(c => c.ShouldBe(DataResidencyErrors.TenantMismatchCode)));
        _aggregates.ShouldBeEmpty();
    }

    [Fact]
    public async Task RegisterLocationAsync_ExplicitTenantMatchingAmbient_IsRecorded()
    {
        var result = await CreateService("tenant-a").RegisterLocationAsync(
            EntityId, "personal-data", "DE", StorageType.Primary, null, "tenant-a", null, CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        _readModels.Single().TenantId.ShouldBe("tenant-a");
    }

    [Fact]
    public async Task RegisterLocationAsync_NoAmbientTenant_SingleTenantApplication_StoresTheExplicitTenant()
    {
        var result = await CreateService(null, multiTenant: false).RegisterLocationAsync(
            EntityId, "personal-data", "DE", StorageType.Primary, null, "explicit-tenant", null, CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        _readModels.Single().TenantId.ShouldBe("explicit-tenant");
    }

    [Fact]
    public async Task EveryOperation_NoTenant_MultiTenantApplication_FailsClosed()
    {
        var sut = CreateService(null);
        var id = Guid.NewGuid();
        const string required = DataResidencyErrors.TenantRequiredCode;

        (await sut.RegisterLocationAsync(EntityId, "personal-data", "DE", StorageType.Primary, null, null, null, CancellationToken.None))
            .Match(_ => "ok", e => e.GetCode().IfNone("?")).ShouldBe(required);
        CodeOf(await sut.MigrateLocationAsync(id, "FR", "why", CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.VerifyLocationAsync(id, CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.RemoveLocationAsync(id, "why", CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.DetectViolationAsync(id, "personal-data", "US", "d", CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.ResolveViolationAsync(id, "fixed", CancellationToken.None)).ShouldBe(required);
        (await sut.RemoveByEntityAsync(EntityId, "why", CancellationToken.None))
            .Match(_ => "ok", e => e.GetCode().IfNone("?")).ShouldBe(required);
        (await sut.GetLocationAsync(id, CancellationToken.None))
            .Match(_ => "ok", e => e.GetCode().IfNone("?")).ShouldBe(required);
        (await sut.GetByEntityAsync(EntityId, CancellationToken.None))
            .Match(_ => "ok", e => e.GetCode().IfNone("?")).ShouldBe(required);
        (await sut.GetByRegionAsync("DE", CancellationToken.None))
            .Match(_ => "ok", e => e.GetCode().IfNone("?")).ShouldBe(required);
        (await sut.GetByCategoryAsync("personal-data", CancellationToken.None))
            .Match(_ => "ok", e => e.GetCode().IfNone("?")).ShouldBe(required);
        (await sut.GetViolationsAsync(CancellationToken.None))
            .Match(_ => "ok", e => e.GetCode().IfNone("?")).ShouldBe(required);
    }

    [Fact]
    public async Task Queries_TwoTenantsSameEntityId_EachTenantSeesOnlyItsOwnLocations()
    {
        var idA = await RegisterAsync("tenant-a");
        var idB = await RegisterAsync("tenant-b");

        var byEntityA = await CreateService("tenant-a").GetByEntityAsync(EntityId, CancellationToken.None);
        var byRegionB = await CreateService("tenant-b").GetByRegionAsync("DE", CancellationToken.None);
        var byCategoryA = await CreateService("tenant-a").GetByCategoryAsync("personal-data", CancellationToken.None);

        byEntityA.IfRight(rows => rows.Select(r => r.Id).ShouldBe([idA]));
        byRegionB.IfRight(rows => rows.Select(r => r.Id).ShouldBe([idB]));
        byCategoryA.IfRight(rows => rows.Select(r => r.Id).ShouldBe([idA]));
    }

    [Fact]
    public async Task GetViolationsAsync_ViolationOfAnotherTenant_IsNotReturned()
    {
        var idB = await RegisterAsync("tenant-b");
        (await CreateService("tenant-b").DetectViolationAsync(idB, "personal-data", "US", "details", CancellationToken.None))
            .IsRight.ShouldBeTrue();

        var forA = await CreateService("tenant-a").GetViolationsAsync(CancellationToken.None);
        var forB = await CreateService("tenant-b").GetViolationsAsync(CancellationToken.None);

        forA.IfRight(rows => rows.ShouldBeEmpty());
        forB.IfRight(rows => rows.Select(r => r.Id).ShouldBe([idB]));
    }

    [Fact]
    public async Task RemoveByEntityAsync_SameEntityIdInTwoTenants_RemovesOnlyTheCallersLocations()
    {
        var idA = await RegisterAsync("tenant-a");
        var idB = await RegisterAsync("tenant-b");

        var result = await CreateService("tenant-a").RemoveByEntityAsync(EntityId, "erasure", CancellationToken.None);

        result.IfRight(count => count.ShouldBe(1));
        _aggregates[idA].IsRemoved.ShouldBeTrue();
        _aggregates[idB].IsRemoved.ShouldBeFalse();
    }

    [Fact]
    public async Task ByIdOperations_LocationOfAnotherTenant_AreReportedNotFoundAndChangeNothing()
    {
        var idB = await RegisterAsync("tenant-b");
        var sut = CreateService("tenant-a");
        const string notFound = DataResidencyErrors.LocationNotFoundCode;

        CodeOf(await sut.MigrateLocationAsync(idB, "FR", "why", CancellationToken.None)).ShouldBe(notFound);
        CodeOf(await sut.VerifyLocationAsync(idB, CancellationToken.None)).ShouldBe(notFound);
        CodeOf(await sut.RemoveLocationAsync(idB, "why", CancellationToken.None)).ShouldBe(notFound);
        CodeOf(await sut.DetectViolationAsync(idB, "personal-data", "US", "d", CancellationToken.None)).ShouldBe(notFound);
        CodeOf(await sut.ResolveViolationAsync(idB, "fixed", CancellationToken.None)).ShouldBe(notFound);
        (await sut.GetLocationAsync(idB, CancellationToken.None))
            .Match(_ => "ok", e => e.GetCode().IfNone("?")).ShouldBe(notFound);

        _aggregates[idB].RegionCode.ShouldBe("DE");
        _aggregates[idB].IsRemoved.ShouldBeFalse();
    }

    [Fact]
    public async Task GetLocationAsync_CacheEntryOfAnotherTenant_IsNeverServed()
    {
        var idA = await RegisterAsync("tenant-a");
        (await CreateService("tenant-a").GetLocationAsync(idA, CancellationToken.None)).IsRight.ShouldBeTrue();
        var keyOfA = _cacheEntries.Keys.Single();

        // Even a poisoned entry under the key of tenant B for A's location is refused by the tenant check.
        _cacheEntries[keyOfA.Replace("tenant-a", "tenant-b", StringComparison.Ordinal)] = _cacheEntries[keyOfA];
        var forB = await CreateService("tenant-b").GetLocationAsync(idA, CancellationToken.None);

        keyOfA.ShouldContain("tenant-a");
        forB.IsLeft.ShouldBeTrue();
        forB.IfLeft(e => e.GetCode().IfSome(c => c.ShouldBe(DataResidencyErrors.LocationNotFoundCode)));
    }

    [Fact]
    public async Task GetLocationAsync_OwnTenant_IsCachedUnderATenantScopedKeyAndInvalidatedOnChange()
    {
        var idA = await RegisterAsync("tenant-a");
        var sut = CreateService("tenant-a");

        (await sut.GetLocationAsync(idA, CancellationToken.None)).IsRight.ShouldBeTrue();
        var key = _cacheEntries.Keys.Single();
        (await sut.VerifyLocationAsync(idA, CancellationToken.None)).IsRight.ShouldBeTrue();

        key.ShouldBe($"dr:location:tenant-a:{idA}");
        _cacheEntries.ShouldBeEmpty();
    }

    [Fact]
    public async Task NoAmbientTenant_SingleTenantApplication_SeesOnlyTenantlessLocations()
    {
        var tenantless = await RegisterAsync(null);
        await RegisterAsync("tenant-a");
        var sut = CreateService(null, multiTenant: false);

        var rows = await sut.GetByEntityAsync(EntityId, CancellationToken.None);

        rows.IfRight(r => r.Select(x => x.Id).ShouldBe([tenantless]));
    }

    [Fact]
    public async Task NoAmbientTenant_ExplicitOptOut_SeesOnlyTenantlessLocationsInsteadOfFailingClosed()
    {
        var tenantless = await RegisterAsync(null);
        await RegisterAsync("tenant-a");
        var sut = CreateService(null, multiTenant: true, requireTenantContext: false);

        var rows = await sut.GetByEntityAsync(EntityId, CancellationToken.None);

        rows.IfRight(r => r.Select(x => x.Id).ShouldBe([tenantless]));
    }

    [Fact]
    public async Task RequireTenantContextTrue_SingleTenantApplication_FailsClosedWithoutTenant()
    {
        var sut = CreateService(null, multiTenant: false, requireTenantContext: true);

        var rows = await sut.GetViolationsAsync(CancellationToken.None);

        rows.IsLeft.ShouldBeTrue();
        rows.IfLeft(e => e.GetCode().IfSome(c => c.ShouldBe(DataResidencyErrors.TenantRequiredCode)));
    }

    [Fact]
    public void AddDataResidencyAggregates_RegistersTheLocationProjectionAndItsReadModelRepository()
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();

        services.AddDataResidencyAggregates();

        services.ShouldContain(d => d.ServiceType == typeof(DataLocationProjection));
        services.ShouldContain(d => d.ServiceType == typeof(IReadModelRepository<DataLocationReadModel>));
    }

    [Fact]
    public void TenantMismatch_Error_CarriesCodeAndOperationButNoTenant()
    {
        var error = DataResidencyErrors.TenantMismatch("RegisterLocation");

        error.GetCode().IfNone("?").ShouldBe(DataResidencyErrors.TenantMismatchCode);
        error.Message.ShouldContain("RegisterLocation");
    }
}
