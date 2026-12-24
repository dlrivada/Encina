#pragma warning disable CA2012

using Encina.Caching;
using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Aggregates;
using Encina.Compliance.DataResidency.Attributes;
using Encina.Compliance.DataResidency.Model;
using Encina.Compliance.DataResidency.ReadModels;
using Encina.Compliance.DataResidency.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;
using Encina.Testing.Shouldly;
using Microsoft.Extensions.Logging;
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

    private readonly System.Collections.Generic.HashSet<Guid> _failingSaves = [];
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
        bool? requireTenantContext = null,
        ILogger<DefaultDataLocationService>? logger = null)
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
                if (_failingSaves.Contains(aggregate.Id))
                {
                    return Task.FromResult(Left<EncinaError, LanguageExt.Unit>(EncinaErrors.Create($"test.save_failed.{aggregate.Id}", "save failed")));
                }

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
            logger ?? NullLogger<DefaultDataLocationService>.Instance,
            multiTenant && tenantId is not null ? Substitute.For<ITenantProvider>() : null,
            multiTenant && tenantId is null ? new MultiTenancyMarker() : null); // both signals mark a multi-tenant application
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

    private static string CodeOf<T>(LanguageExt.Either<EncinaError, T> result) =>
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

        CodeOf(await sut.RegisterLocationAsync(EntityId, "personal-data", "DE", StorageType.Primary, null, null, null, CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.MigrateLocationAsync(id, "FR", "why", CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.VerifyLocationAsync(id, CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.RemoveLocationAsync(id, "why", CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.DetectViolationAsync(id, "personal-data", "US", "d", CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.ResolveViolationAsync(id, "fixed", CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.RemoveByEntityAsync(EntityId, "why", CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.GetLocationAsync(id, CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.GetByEntityAsync(EntityId, CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.GetByRegionAsync("DE", CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.GetByCategoryAsync("personal-data", CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.GetViolationsAsync(CancellationToken.None)).ShouldBe(required);
    }

    [Fact]
    public async Task Queries_TwoTenantsSameEntityId_EachTenantSeesOnlyItsOwnLocations()
    {
        var idA = await RegisterAsync("tenant-a");
        var idB = await RegisterAsync("tenant-b");

        var byEntityA = await CreateService("tenant-a").GetByEntityAsync(EntityId, CancellationToken.None);
        var byRegionB = await CreateService("tenant-b").GetByRegionAsync("DE", CancellationToken.None);
        var byCategoryA = await CreateService("tenant-a").GetByCategoryAsync("personal-data", CancellationToken.None);

        byEntityA.ShouldBeSuccess(rows => rows.Select(r => r.Id).ShouldBe([idA]));
        byRegionB.ShouldBeSuccess(rows => rows.Select(r => r.Id).ShouldBe([idB]));
        byCategoryA.ShouldBeSuccess(rows => rows.Select(r => r.Id).ShouldBe([idA]));
    }

    [Fact]
    public async Task RemoveByEntityAsync_SameEntityIdInTwoTenants_RemovesOnlyTheCallersLocations()
    {
        var idA = await RegisterAsync("tenant-a");
        var idB = await RegisterAsync("tenant-b");

        var result = await CreateService("tenant-a").RemoveByEntityAsync(EntityId, "erasure", CancellationToken.None);

        result.ShouldBeSuccess(count => count.ShouldBe(1));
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
        CodeOf(await sut.GetLocationAsync(idB, CancellationToken.None)).ShouldBe(notFound);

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

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, false)]
    public async Task NoAmbientTenant_SingleTenantOrExplicitOptOut_SeesOnlyTenantlessLocations(bool multiTenant, bool? requireTenantContext)
    {
        var tenantless = await RegisterAsync(null);
        await RegisterAsync("tenant-a");
        var sut = CreateService(null, multiTenant, requireTenantContext);

        var rows = await sut.GetByEntityAsync(EntityId, CancellationToken.None);

        rows.ShouldBeSuccess(r => r.Select(x => x.Id).ShouldBe([tenantless]));
    }

    [Fact]
    public async Task RemoveByEntityAsync_OneRemovalFails_RemovesTheOthersAndReturnsTheFirstFailure()
    {
        var first = await RegisterAsync("tenant-a");
        var second = await RegisterAsync("tenant-a");
        var third = await RegisterAsync("tenant-a");
        _failingSaves.Add(second);

        var result = await CreateService("tenant-a").RemoveByEntityAsync(EntityId, "erasure", CancellationToken.None);

        CodeOf(result).ShouldBe($"test.save_failed.{second}");
        _aggregates[first].IsRemoved.ShouldBeTrue();
        _aggregates[third].IsRemoved.ShouldBeTrue();
    }

    [Fact]
    public async Task RemoveByEntityAsync_SeveralRemovalsFail_ReturnsTheFirstFailure()
    {
        var first = await RegisterAsync("tenant-a");
        var second = await RegisterAsync("tenant-a");
        _failingSaves.Add(first);
        _failingSaves.Add(second);

        var result = await CreateService("tenant-a").RemoveByEntityAsync(EntityId, "erasure", CancellationToken.None);

        CodeOf(result).ShouldBe($"test.save_failed.{first}");
    }

    [Fact]
    public async Task RemoveByEntityAsync_FailedRemoval_IsLoggedByErrorCodeWithoutTenantOrEntityId()
    {
        const string tenant = "tenant-owner-7f3a91";
        const string entity = "entity-sensitive-5d21c8";
        var logger = new CapturingLogger();
        var okId = await RegisterAsync(tenant, entity);
        var failedId = await RegisterAsync(tenant, entity);
        _failingSaves.Add(failedId);

        var result = await CreateService(tenant, logger: logger).RemoveByEntityAsync(entity, "erasure", CancellationToken.None);

        CodeOf(result).ShouldBe($"test.save_failed.{failedId}");
        var failures = logger.Entries.Where(e => e.StartsWith("52350|", StringComparison.Ordinal)).ToList();
        failures.Count.ShouldBe(1);
        failures[0].ShouldContain($"test.save_failed.{failedId}");
        failures[0].ShouldContain(failedId.ToString());
        failures[0].ShouldNotContain(okId.ToString());
        failures[0].ShouldStartWith("52350|");
        failures[0].ShouldContain("|Warning|");
        failures[0].ShouldNotContain("save failed"); // the error message never reaches the log
        failures[0].ShouldNotContain(tenant);
        failures[0].ShouldNotContain(entity);
        logger.Entries.ShouldAllBe(e => !e.Contains(tenant, StringComparison.Ordinal));
    }

    [Fact]
    public async Task RemoveByEntityAsync_AllRemovalsSucceed_LogsNoFailure()
    {
        var logger = new CapturingLogger();
        await RegisterAsync("tenant-a");

        (await CreateService("tenant-a", logger: logger).RemoveByEntityAsync(EntityId, "erasure", CancellationToken.None))
            .ShouldBeSuccess(count => count.ShouldBe(1));

        logger.Entries.ShouldNotContain(e => e.StartsWith("52350|", StringComparison.Ordinal));
    }

    [Fact]
    public async Task EveryOperation_WhitespaceOnlyTenant_MultiTenantApplication_IsTreatedAsNoTenantAndFailsClosed()
    {
        var sut = CreateService("  ");
        var id = Guid.NewGuid();
        const string required = DataResidencyErrors.TenantRequiredCode;

        CodeOf(await sut.RegisterLocationAsync(EntityId, "personal-data", "DE", StorageType.Primary, null, null, null, CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.VerifyLocationAsync(id, CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.GetLocationAsync(id, CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.GetByEntityAsync(EntityId, CancellationToken.None)).ShouldBe(required);
        CodeOf(await sut.RemoveByEntityAsync(EntityId, "why", CancellationToken.None)).ShouldBe(required);
        _aggregates.ShouldBeEmpty();
    }

    [Fact]
    public async Task Queries_WhitespaceOnlyTenant_SingleTenantApplication_IsNotMatchedAsATenant()
    {
        var tenantless = await RegisterAsync(null);
        _readModels.Add(new DataLocationReadModel
        {
            Id = Guid.NewGuid(),
            EntityId = EntityId,
            DataCategory = "personal-data",
            RegionCode = "DE",
            TenantId = "  "
        });

        var rows = await CreateService("  ", multiTenant: false).GetByEntityAsync(EntityId, CancellationToken.None);

        rows.ShouldBeSuccess(r => r.Select(x => x.Id).ShouldBe([tenantless]));
    }

    [Fact]
    public async Task RegisterLocationAsync_ExplicitTenantContradictingAmbient_ReturnsAForbiddenError()
    {
        var result = await CreateService("tenant-a").RegisterLocationAsync(
            EntityId, "personal-data", "DE", StorageType.Primary, null, "tenant-b", null, CancellationToken.None);

        var error = result.Match(_ => throw new InvalidOperationException("expected a refusal"), e => e);
        error.GetCode().IfNone("?").ShouldBe(DataResidencyErrors.TenantMismatchCode);
        error.GetCategory().ShouldBe(ErrorCategory.Forbidden);
    }

    [Fact]
    public async Task TenantIdentifiers_NeverReachTheLogs_OnRefusalCacheHitInvalidationAndMismatch()
    {
        const string owner = "tenant-owner-7f3a91";
        const string caller = "tenant-caller-c04e52";
        var logger = new CapturingLogger();
        var ownerId = await RegisterAsync(owner);

        // refused cross-tenant by-id access
        CodeOf(await CreateService(caller, logger: logger).GetLocationAsync(ownerId, CancellationToken.None))
            .ShouldBe(DataResidencyErrors.LocationNotFoundCode);
        // cache miss, cache hit, then change that invalidates the cache entry
        var sut = CreateService(owner, logger: logger);
        (await sut.GetLocationAsync(ownerId, CancellationToken.None)).IsRight.ShouldBeTrue();
        (await sut.GetLocationAsync(ownerId, CancellationToken.None)).IsRight.ShouldBeTrue();
        (await sut.VerifyLocationAsync(ownerId, CancellationToken.None)).IsRight.ShouldBeTrue();
        // tenant mismatch on registration
        CodeOf(await CreateService(owner, logger: logger).RegisterLocationAsync(
            EntityId, "personal-data", "DE", StorageType.Primary, null, caller, null, CancellationToken.None))
            .ShouldBe(DataResidencyErrors.TenantMismatchCode);

        logger.Entries.ShouldNotBeEmpty();
        foreach (var entry in logger.Entries)
        {
            entry.ShouldNotContain(owner);
            entry.ShouldNotContain(caller);
        }
    }

    private sealed class CapturingLogger : ILogger<DefaultDataLocationService>
    {
        public List<string> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var rendered = formatter(state, exception);
            var pairs = state is IEnumerable<KeyValuePair<string, object?>> kvs
                ? string.Join(";", kvs.Select(kv => $"{kv.Key}={kv.Value}"))
                : string.Empty;
            Entries.Add($"{eventId.Id}|{logLevel}|{rendered}|{pairs}|{exception}");
        }
    }

    [Fact]
    public void AddDataResidencyAggregates_RegistersTheLocationProjectionAndItsReadModelRepository()
    {
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();

        services.AddDataResidencyAggregates();

        services.ShouldContain(d => d.ServiceType == typeof(DataLocationProjection));
        services.ShouldContain(d => d.ServiceType == typeof(IReadModelRepository<DataLocationReadModel>));
    }
}
