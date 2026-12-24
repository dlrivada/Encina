using Encina.Caching;
using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Aggregates;
using Encina.Compliance.DataResidency.Diagnostics;
using Encina.Compliance.DataResidency.Model;
using Encina.Compliance.DataResidency.ReadModels;
using Encina.Diagnostics;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Compliance.DataResidency.Services;

/// <summary>
/// Default implementation of <see cref="IDataLocationService"/> that manages data location
/// lifecycle operations via event-sourced aggregates.
/// </summary>
/// <remarks>
/// <para>
/// Wraps <see cref="IAggregateRepository{TAggregate}"/> for <see cref="DataLocationAggregate"/> and
/// <see cref="IReadModelRepository{TReadModel}"/> for <see cref="DataLocationReadModel"/> to provide
/// a clean CQRS API for tracking data storage locations. All write operations go through the aggregate
/// (command side), while read operations use the projected read model (query side).
/// </para>
/// <para>
/// Cache key pattern: <c>"dr:location:{id}"</c> for a location without a tenant and
/// <c>"dr:location:{tenant}:{id}"</c> for a location of a tenant, so two tenants never share an entry.
/// Cache invalidation is fire-and-forget — cache misses are acceptable.
/// </para>
/// <para>
/// The event stream captures the complete data movement history including migrations, verifications,
/// and sovereignty violations, serving as the audit trail for GDPR Article 30 (records of processing
/// activities), Article 5(2) accountability, and Article 58 supervisory authority inquiries.
/// </para>
/// <para>
/// <b>Tenant isolation (#5329):</b> Every operation reads the ambient tenant from
/// <see cref="IRequestContextAccessor.RequestContext"/>. Queries filter
/// <see cref="DataLocationReadModel.TenantId"/> against it; an operation by location id loads the
/// location and reports it as not found when it belongs to another tenant, so a request scoped to
/// one tenant never reads, changes or removes another tenant's locations, even when two tenants use
/// the same entity id. A new location is recorded under the ambient tenant, and an explicit tenant
/// that contradicts it is refused with <see cref="DataResidencyErrors.TenantMismatchCode"/>.
/// <see cref="DataResidencyOptions.RequireTenantContext"/> controls whether a missing ambient tenant
/// fails closed with <see cref="DataResidencyErrors.TenantRequiredCode"/>. Its default (<c>null</c>)
/// auto-detects: it fails closed when <c>Encina.Tenancy</c> is registered
/// (<see cref="ITenantProvider"/> or <see cref="MultiTenancyMarker"/> resolvable) and, when it is not, matches only locations without a
/// tenant, so a single-tenant application keeps working without configuration (SPEC-002 DEC-006,
/// DEC-009). An explicit <c>false</c> is an opt-out that is logged each time the service is created.
/// </para>
/// </remarks>
internal sealed class DefaultDataLocationService : IDataLocationService
{
    private static readonly TimeSpan DefaultCacheTtl = TimeSpan.FromMinutes(5);

    private readonly IAggregateRepository<DataLocationAggregate> _repository;
    private readonly IReadModelRepository<DataLocationReadModel> _readModelRepository;
    private readonly ICacheProvider _cache;
    private readonly TimeProvider _timeProvider;
    private readonly IRequestContextAccessor _requestContextAccessor;
    private readonly DataResidencyOptions _options;
    private readonly bool _isMultiTenantApplication;
    private readonly ILogger<DefaultDataLocationService> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="DefaultDataLocationService"/>.
    /// </summary>
    /// <param name="repository">The aggregate repository for data location aggregates.</param>
    /// <param name="readModelRepository">The read model repository for data location projections.</param>
    /// <param name="cache">The cache provider for read model caching.</param>
    /// <param name="timeProvider">The time provider for UTC timestamps.</param>
    /// <param name="requestContextAccessor">Provides the ambient tenant for scoping (#5329).</param>
    /// <param name="options">Data residency options, including tenant enforcement.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="tenantProvider">
    /// Present only when <c>Encina.Tenancy</c> is registered. With <paramref name="multiTenancy"/>, only detects a
    /// multi-tenant application for <see cref="DataResidencyOptions.RequireTenantContext"/> auto-detection.
    /// </param>
    /// <param name="multiTenancy">The multi-tenancy marker; either it or the tenant provider marks the application as multi-tenant.</param>
    public DefaultDataLocationService(
        IAggregateRepository<DataLocationAggregate> repository,
        IReadModelRepository<DataLocationReadModel> readModelRepository,
        ICacheProvider cache,
        TimeProvider timeProvider,
        IRequestContextAccessor requestContextAccessor,
        IOptions<DataResidencyOptions> options,
        ILogger<DefaultDataLocationService> logger,
        ITenantProvider? tenantProvider = null,
        MultiTenancyMarker? multiTenancy = null)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(readModelRepository);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(requestContextAccessor);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _repository = repository;
        _readModelRepository = readModelRepository;
        _cache = cache;
        _timeProvider = timeProvider;
        _requestContextAccessor = requestContextAccessor;
        _options = options.Value;
        _logger = logger;
        _isMultiTenantApplication = tenantProvider is not null || multiTenancy is not null;

        if (_options.RequireTenantContext == false && _isMultiTenantApplication)
        {
            _logger.ResidencyTenantEnforcementOptedOut();
        }
    }

    /// <summary>
    /// Whether a missing ambient tenant fails an operation closed: the explicit
    /// <see cref="DataResidencyOptions.RequireTenantContext"/> value when set, otherwise
    /// auto-detected from whether the application registered <c>Encina.Tenancy</c>.
    /// </summary>
    private bool IsTenantContextRequired => _options.RequireTenantContext ?? _isMultiTenantApplication;

    /// <summary>
    /// Resolves the ambient tenant for an operation, failing closed when tenant isolation is
    /// required and no tenant is present (#5329, SPEC-002 DEC-006). An empty tenant id is treated
    /// as no tenant.
    /// </summary>
    private bool TryResolveTenantScope(string operation, out string? tenantId, out EncinaError? error)
    {
        var ambient = _requestContextAccessor.RequestContext?.TenantId;
        tenantId = NormalizeTenant(ambient);

        if (tenantId is null && IsTenantContextRequired)
        {
            _logger.ResidencyTenantContextMissing(operation);
            error = DataResidencyErrors.TenantRequired(operation);
            return false;
        }

        error = null;
        return true;
    }

    /// <summary>
    /// Resolves the tenant a new location is recorded under: the ambient tenant; an explicit tenant
    /// that contradicts it is refused, never stored (#5329). With no ambient tenant (single-tenant
    /// application or logged opt-out) the explicit one is stored as given.
    /// </summary>
    private bool TryResolveRegistrationTenant(string? explicitTenantId, out string? tenantId, out EncinaError? error)
    {
        if (!TryResolveTenantScope("RegisterLocation", out var ambientTenant, out error))
        {
            tenantId = null;
            return false;
        }

        var explicitTenant = NormalizeTenant(explicitTenantId);
        if (Contradicts(ambientTenant, explicitTenant))
        {
            _logger.ResidencyTenantMismatch("RegisterLocation");
            tenantId = null;
            error = DataResidencyErrors.TenantMismatch("RegisterLocation");
            return false;
        }

        tenantId = ambientTenant ?? explicitTenant;
        return true;
    }

    private static string? NormalizeTenant(string? tenantId) => string.IsNullOrWhiteSpace(tenantId) ? null : tenantId;

    private static bool TenantsMatch(string? left, string? right) =>
        string.Equals(NormalizeTenant(left), NormalizeTenant(right), StringComparison.Ordinal);

    private static bool Contradicts(string? ambientTenant, string? explicitTenant) =>
        ambientTenant is not null && explicitTenant is not null && !TenantsMatch(ambientTenant, explicitTenant);

    /// <summary>
    /// Builds the cache key of a location: tenant-scoped when the request has a tenant. A
    /// tenantless key has one segment fewer, so it can never equal a tenant's key.
    /// </summary>
    private static string CacheKey(Guid locationId, string? tenantId) =>
        tenantId is null ? $"dr:location:{locationId}" : $"dr:location:{tenantId}:{locationId}";

    // ========================================================================
    // Command operations
    // ========================================================================

    /// <inheritdoc />
    /// <remarks>Recorded under the ambient tenant; a different explicit <paramref name="tenantId" /> is refused (<c>residency.tenant_mismatch</c>), as is a multi-tenant call without one (<c>residency.tenant_required</c>).</remarks>
    public async ValueTask<Either<EncinaError, Guid>> RegisterLocationAsync(
        string entityId,
        string dataCategory,
        string regionCode,
        StorageType storageType,
        IReadOnlyDictionary<string, string>? metadata,
        string? tenantId,
        string? moduleId,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug(
            "Registering data location. EntityId='{EntityId}', DataCategory='{DataCategory}', Region='{Region}'",
            entityId, dataCategory, regionCode);

        if (!TryResolveRegistrationTenant(tenantId, out var recordedTenant, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            var id = Guid.NewGuid();
            var storedAtUtc = _timeProvider.GetUtcNow();

            var aggregate = DataLocationAggregate.Register(
                id, entityId, dataCategory, regionCode, storageType,
                storedAtUtc, metadata, recordedTenant, moduleId);

            var result = await _repository.CreateAsync(aggregate, cancellationToken);

            return result.Match<Either<EncinaError, Guid>>(
                Right: _ =>
                {
                    _logger.DataLocationRegisteredES(id, entityId, regionCode);
                    DataResidencyDiagnostics.LocationRecordsTotal.Add(1);
                    return id;
                },
                Left: error => error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ResidencyServiceError("RegisterLocation", ex.ForLogging());
            return DataResidencyErrors.ServiceError("RegisterLocation", ex);
        }
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, Unit>> MigrateLocationAsync(
        Guid locationId,
        string newRegionCode,
        string reason,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Migrating data location '{LocationId}' to region '{NewRegion}'", locationId, newRegionCode);

        return ModifyLocationAsync(
            locationId,
            "MigrateLocation",
            aggregate => aggregate.Migrate(newRegionCode, reason),
            () => _logger.DataLocationMigratedES(locationId, newRegionCode),
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, Unit>> VerifyLocationAsync(
        Guid locationId,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Verifying data location '{LocationId}'", locationId);

        return ModifyLocationAsync(
            locationId,
            "VerifyLocation",
            aggregate => aggregate.Verify(_timeProvider.GetUtcNow()),
            () => _logger.DataLocationVerifiedES(locationId),
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, Unit>> RemoveLocationAsync(
        Guid locationId,
        string reason,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Removing data location '{LocationId}'", locationId);

        return ModifyLocationAsync(
            locationId,
            "RemoveLocation",
            aggregate => aggregate.Remove(reason),
            () => _logger.DataLocationRemovedES(locationId, reason),
            cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, int>> RemoveByEntityAsync(
        string entityId,
        string reason,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Removing all data locations for entity '{EntityId}'", entityId);

        if (!TryResolveTenantScope("RemoveByEntity", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            var queryResult = await _readModelRepository.QueryAsync(
                q => q.Where(l => l.EntityId == entityId && !l.IsRemoved && l.TenantId == tenantId),
                cancellationToken);

            return await queryResult.MatchAsync<Either<EncinaError, int>>(
                RightAsync: async locations =>
                {
                    var removedCount = 0;
                    EncinaError? firstFailure = null;

                    // Attempt every location, then report the first failure: a failed removal is never reported as success (#5801).
                    foreach (var location in locations)
                    {
                        var removeResult = await RemoveLocationAsync(location.Id, reason, cancellationToken);
                        if (removeResult.IsLeft)
                        {
                            removeResult.IfLeft(error =>
                            {
                                // Error code only: neither the message, the tenant nor the entity id reach the log.
                                _logger.ResidencyRemovalFailed(location.Id, error.GetCode().IfNone("encina.unknown"));
                                firstFailure ??= error;
                            });
                        }
                        else
                        {
                            removedCount++;
                        }
                    }

                    return firstFailure is { } failure
                        ? Either<EncinaError, int>.Left(failure)
                        : Either<EncinaError, int>.Right(removedCount);
                },
                Left: error => error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ResidencyServiceError("RemoveByEntity", ex.ForLogging());
            return DataResidencyErrors.ServiceError("RemoveByEntity", ex);
        }
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, Unit>> DetectViolationAsync(
        Guid locationId,
        string dataCategory,
        string violatingRegionCode,
        string details,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug(
            "Detecting sovereignty violation on location '{LocationId}'", locationId);

        return ModifyLocationAsync(
            locationId,
            "DetectViolation",
            aggregate => aggregate.DetectViolation(dataCategory, violatingRegionCode, details),
            () =>
            {
                _logger.SovereigntyViolationDetectedES(locationId, dataCategory, violatingRegionCode);
                DataResidencyDiagnostics.ViolationsTotal.Add(1);
            },
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, Unit>> ResolveViolationAsync(
        Guid locationId,
        string resolution,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Resolving sovereignty violation on location '{LocationId}'", locationId);

        return ModifyLocationAsync(
            locationId,
            "ResolveViolation",
            aggregate => aggregate.ResolveViolation(resolution),
            () => _logger.SovereigntyViolationResolvedES(locationId, resolution),
            cancellationToken);
    }

    // ========================================================================
    // Query operations
    // ========================================================================

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, DataLocationReadModel>> GetLocationAsync(
        Guid locationId,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Getting data location '{LocationId}'", locationId);

        if (!TryResolveTenantScope("GetLocation", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        var cacheKey = CacheKey(locationId, tenantId);

        try
        {
            var cached = await _cache.GetAsync<DataLocationReadModel>(cacheKey, cancellationToken);
            if (cached is not null)
            {
                _logger.ResidencyCacheHit(CacheKey(locationId, null)); // never log the tenant
                return TenantsMatch(cached.TenantId, tenantId)
                    ? cached
                    : DataResidencyErrors.LocationNotFound(locationId.ToString());
            }

            var result = await _readModelRepository.GetByIdAsync(locationId, cancellationToken);

            return await result.MatchAsync<Either<EncinaError, DataLocationReadModel>>(
                RightAsync: async readModel =>
                {
                    if (!TenantsMatch(readModel.TenantId, tenantId))
                    {
                        return DataResidencyErrors.LocationNotFound(locationId.ToString());
                    }

                    await _cache.SetAsync(cacheKey, readModel, DefaultCacheTtl, cancellationToken);
                    return readModel;
                },
                Left: _ => DataResidencyErrors.LocationNotFound(locationId.ToString()));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ResidencyServiceError("GetLocation", ex.ForLogging());
            return DataResidencyErrors.ServiceError("GetLocation", ex);
        }
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, IReadOnlyList<DataLocationReadModel>>> GetByEntityAsync(
        string entityId,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Getting data locations for entity '{EntityId}'", entityId);

        return QueryScopedAsync(
            "GetByEntity",
            tenantId => q => q.Where(l => l.EntityId == entityId && !l.IsRemoved && l.TenantId == tenantId),
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, IReadOnlyList<DataLocationReadModel>>> GetByRegionAsync(
        string regionCode,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Getting data locations in region '{RegionCode}'", regionCode);

        return QueryScopedAsync(
            "GetByRegion",
            tenantId => q => q.Where(l => l.RegionCode == regionCode && !l.IsRemoved && l.TenantId == tenantId),
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, IReadOnlyList<DataLocationReadModel>>> GetByCategoryAsync(
        string dataCategory,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Getting data locations for category '{DataCategory}'", dataCategory);

        return QueryScopedAsync(
            "GetByCategory",
            tenantId => q => q.Where(l => l.DataCategory == dataCategory && !l.IsRemoved && l.TenantId == tenantId),
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, IReadOnlyList<DataLocationReadModel>>> GetViolationsAsync(
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Getting all data locations with active sovereignty violations");

        return QueryScopedAsync(
            "GetViolations",
            tenantId => q => q.Where(l => l.HasViolation && !l.IsRemoved && l.TenantId == tenantId),
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, IReadOnlyList<object>>> GetLocationHistoryAsync(
        Guid locationId,
        CancellationToken cancellationToken)
    {
        // Event history retrieval requires direct Marten event stream access,
        // which is not available through the generic IAggregateRepository.
        // This will be implemented when Marten-specific integration is configured (Phase 4+).
        _logger.LogDebug("Event history requested for location '{LocationId}' (not yet available)", locationId);
        return ValueTask.FromResult<Either<EncinaError, IReadOnlyList<object>>>(
            DataResidencyErrors.EventHistoryUnavailable(locationId));
    }

    // ========================================================================
    // Private helpers
    // ========================================================================

    /// <summary>
    /// Runs a read model query restricted to the ambient tenant, failing closed when the tenant is
    /// required and absent.
    /// </summary>
    private async ValueTask<Either<EncinaError, IReadOnlyList<DataLocationReadModel>>> QueryScopedAsync(
        string operation,
        Func<string?, Func<IQueryable<DataLocationReadModel>, IQueryable<DataLocationReadModel>>> buildQuery,
        CancellationToken cancellationToken)
    {
        if (!TryResolveTenantScope(operation, out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            return await _readModelRepository.QueryAsync(buildQuery(tenantId), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ResidencyServiceError(operation, ex.ForLogging());
            return DataResidencyErrors.ServiceError(operation, ex);
        }
    }

    /// <summary>
    /// Loads a location by id, refuses it as not found when it belongs to another tenant, applies
    /// the change to the aggregate and saves it (#5329).
    /// </summary>
    private async ValueTask<Either<EncinaError, Unit>> ModifyLocationAsync(
        Guid locationId,
        string operation,
        Action<DataLocationAggregate> apply,
        Action onSaved,
        CancellationToken cancellationToken)
    {
        if (!TryResolveTenantScope(operation, out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            var loadResult = await _repository.LoadAsync(locationId, cancellationToken);

            return await loadResult.MatchAsync<Either<EncinaError, Unit>>(
                RightAsync: async aggregate =>
                {
                    if (!TenantsMatch(aggregate.TenantId, tenantId))
                    {
                        return DataResidencyErrors.LocationNotFound(locationId.ToString());
                    }

                    apply(aggregate);
                    var saveResult = await _repository.SaveAsync(aggregate, cancellationToken);

                    return saveResult.Match<Either<EncinaError, Unit>>(
                        Right: _ =>
                        {
                            onSaved();
                            InvalidateCache(locationId, tenantId);
                            return Unit.Default;
                        },
                        Left: error => error);
                },
                Left: _ => DataResidencyErrors.LocationNotFound(locationId.ToString()));
        }
        catch (InvalidOperationException)
        {
            _logger.ResidencyInvalidStateTransition(locationId, operation);
            return DataResidencyErrors.InvalidStateTransition(locationId, operation);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ResidencyServiceError(operation, ex.ForLogging());
            return DataResidencyErrors.ServiceError(operation, ex);
        }
    }

    private void InvalidateCache(Guid locationId, string? tenantId)
    {
        var cacheKey = CacheKey(locationId, tenantId);
        // Fire-and-forget cache invalidation — cache misses are acceptable
        _ = _cache.RemoveAsync(cacheKey, CancellationToken.None);
        _logger.ResidencyCacheInvalidated(CacheKey(locationId, null)); // never log the tenant
    }
}
