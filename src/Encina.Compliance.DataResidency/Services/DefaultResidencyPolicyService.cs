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
/// Default implementation of <see cref="IResidencyPolicyService"/> that manages residency
/// policy lifecycle operations via event-sourced aggregates.
/// </summary>
/// <remarks>
/// <para>
/// Wraps <see cref="IAggregateRepository{TAggregate}"/> for <see cref="ResidencyPolicyAggregate"/> and
/// <see cref="IReadModelRepository{TReadModel}"/> for <see cref="ResidencyPolicyReadModel"/> to provide
/// a clean CQRS API for managing residency policies. All write operations go through the aggregate
/// (command side), while read operations use the projected read model (query side).
/// </para>
/// <para>
/// Cache key pattern: <c>"dr:policy:{id}"</c> for individual policy lookup by ID.
/// Cache invalidation is fire-and-forget — cache misses are acceptable.
/// </para>
/// <para>
/// The evaluation methods (<see cref="IsAllowedAsync"/> and <see cref="GetAllowedRegionsAsync"/>)
/// are absorbed from the legacy <c>IDataResidencyPolicy</c> interface. They query the read model
/// by data category and evaluate the policy's allowed regions, adequacy requirements, and transfer bases.
/// </para>
/// <para>
/// <b>Tenant isolation (#5246):</b> Every policy query reads the ambient tenant from
/// <see cref="IRequestContextAccessor.RequestContext"/> and filters
/// <see cref="ResidencyPolicyReadModel.TenantId"/> against it, so a request scoped to one tenant is
/// never decided by another tenant's policy; a policy read by id that belongs to another tenant is
/// reported as not found. <see cref="DataResidencyOptions.RequireTenantContext"/> controls whether a
/// missing ambient tenant fails closed with <see cref="DataResidencyErrors.TenantRequiredCode"/>.
/// Its default (<c>null</c>) auto-detects: it fails closed when <c>Encina.Tenancy</c> is registered
/// (<see cref="ITenantProvider"/> resolvable) and, when it is not, matches only policies without a
/// tenant, so a single-tenant application keeps working without configuration (SPEC-002 DEC-006,
/// DEC-009). An explicit <c>false</c> is an opt-out that is logged each time the service is created
/// (it is registered scoped), so it is never silent.
/// </para>
/// </remarks>
internal sealed class DefaultResidencyPolicyService : IResidencyPolicyService
{
    private static readonly TimeSpan DefaultCacheTtl = TimeSpan.FromMinutes(5);

    private readonly IAggregateRepository<ResidencyPolicyAggregate> _repository;
    private readonly IReadModelRepository<ResidencyPolicyReadModel> _readModelRepository;
    private readonly ICacheProvider _cache;
    private readonly TimeProvider _timeProvider;
    private readonly IRequestContextAccessor _requestContextAccessor;
    private readonly DataResidencyOptions _options;
    private readonly bool _isMultiTenantApplication;
    private readonly ILogger<DefaultResidencyPolicyService> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="DefaultResidencyPolicyService"/>.
    /// </summary>
    /// <param name="repository">The aggregate repository for residency policy aggregates.</param>
    /// <param name="readModelRepository">The read model repository for residency policy projections.</param>
    /// <param name="cache">The cache provider for read model caching.</param>
    /// <param name="timeProvider">The time provider for UTC timestamps.</param>
    /// <param name="requestContextAccessor">Provides the ambient tenant for query scoping (#5246).</param>
    /// <param name="options">Data residency options, including tenant enforcement.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="tenantProvider">
    /// Present only when <c>Encina.Tenancy</c> is registered in the application. Used solely to
    /// detect a multi-tenant application for <see cref="DataResidencyOptions.RequireTenantContext"/>
    /// auto-detection; policy queries scope by the ambient <see cref="IRequestContext"/> directly.
    /// </param>
    public DefaultResidencyPolicyService(
        IAggregateRepository<ResidencyPolicyAggregate> repository,
        IReadModelRepository<ResidencyPolicyReadModel> readModelRepository,
        ICacheProvider cache,
        TimeProvider timeProvider,
        IRequestContextAccessor requestContextAccessor,
        IOptions<DataResidencyOptions> options,
        ILogger<DefaultResidencyPolicyService> logger,
        ITenantProvider? tenantProvider = null)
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
        _isMultiTenantApplication = tenantProvider is not null;

        // An explicit opt-out while the application is multi-tenant is exactly the case
        // SPEC-002 DEC-006 requires to be logged, never silent.
        if (_options.RequireTenantContext == false && _isMultiTenantApplication)
        {
            _logger.ResidencyTenantEnforcementOptedOut();
        }
    }

    /// <summary>
    /// Whether a missing ambient tenant fails a query closed: the explicit
    /// <see cref="DataResidencyOptions.RequireTenantContext"/> value when set, otherwise
    /// auto-detected from whether the application registered <c>Encina.Tenancy</c>.
    /// </summary>
    private bool IsTenantContextRequired => _options.RequireTenantContext ?? _isMultiTenantApplication;

    /// <summary>
    /// Resolves the ambient tenant for a policy query, failing closed when tenant isolation is
    /// required and no tenant is present (#5246, SPEC-002 DEC-006). An empty tenant id is treated
    /// as no tenant.
    /// </summary>
    private bool TryResolveTenantScope(string operation, out string? tenantId, out EncinaError? error)
    {
        var ambient = _requestContextAccessor.RequestContext?.TenantId;
        tenantId = string.IsNullOrEmpty(ambient) ? null : ambient;

        if (tenantId is null && IsTenantContextRequired)
        {
            _logger.ResidencyTenantContextMissing(operation);
            error = DataResidencyErrors.TenantRequired(operation);
            return false;
        }

        error = null;
        return true;
    }

    private static bool TenantsMatch(string? left, string? right)
    {
        var leftTenant = string.IsNullOrEmpty(left) ? null : left;
        var rightTenant = string.IsNullOrEmpty(right) ? null : right;
        return string.Equals(leftTenant, rightTenant, StringComparison.Ordinal);
    }

    /// <summary>
    /// Resolves the tenant a new policy is recorded under (#5326, same rule as the Consent module):
    /// the explicit tenant, or the ambient one when none is passed, so a policy created inside a
    /// tenant request is never orphaned outside every tenant-scoped read. Fails closed when tenant
    /// isolation is required and neither is present, and refuses an explicit tenant that differs
    /// from the ambient one.
    /// </summary>
    private bool TryResolveWriteTenantScope(
        string operation, string? explicitTenantId, out string? tenantId, out EncinaError? error)
    {
        var ambient = _requestContextAccessor.RequestContext?.TenantId;
        var requested = string.IsNullOrEmpty(explicitTenantId) ? null : explicitTenantId;
        var isCrossTenant = requested is not null && !string.IsNullOrEmpty(ambient) && !TenantsMatch(requested, ambient);

        tenantId = requested ?? (string.IsNullOrEmpty(ambient) ? null : ambient);

        if (isCrossTenant || (tenantId is null && IsTenantContextRequired))
        {
            _logger.ResidencyTenantContextMissing(operation);
            error = DataResidencyErrors.TenantRequired(operation);
            return false;
        }

        error = null;
        return true;
    }

    // ========================================================================
    // Command operations
    // ========================================================================

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Guid>> CreatePolicyAsync(
        string dataCategory,
        IReadOnlyList<string> allowedRegionCodes,
        bool requireAdequacyDecision,
        IReadOnlyList<TransferLegalBasis> allowedTransferBases,
        string? tenantId,
        string? moduleId,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug(
            "Creating residency policy. DataCategory='{DataCategory}'", dataCategory);

        if (!TryResolveWriteTenantScope("CreatePolicy", tenantId, out var effectiveTenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            var id = Guid.NewGuid();

            var aggregate = ResidencyPolicyAggregate.Create(
                id, dataCategory, allowedRegionCodes, requireAdequacyDecision,
                allowedTransferBases, effectiveTenantId, moduleId);

            var result = await _repository.CreateAsync(aggregate, cancellationToken);

            return result.Match<Either<EncinaError, Guid>>(
                Right: _ =>
                {
                    _logger.ResidencyPolicyCreatedES(id, dataCategory);
                    DataResidencyDiagnostics.PolicyChecksTotal.Add(1);
                    return id;
                },
                Left: error => error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ResidencyServiceError("CreatePolicy", ex.ForLogging());
            return DataResidencyErrors.ServiceError("CreatePolicy", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> UpdatePolicyAsync(
        Guid policyId,
        IReadOnlyList<string> allowedRegionCodes,
        bool requireAdequacyDecision,
        IReadOnlyList<TransferLegalBasis> allowedTransferBases,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Updating residency policy '{PolicyId}'", policyId);

        if (!TryResolveTenantScope("UpdatePolicy", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            var loadResult = await _repository.LoadAsync(policyId, cancellationToken);

            return await loadResult.MatchAsync<Either<EncinaError, Unit>>(
                RightAsync: async aggregate =>
                {
                    // A policy loaded by id that belongs to another tenant is reported as not
                    // found and never changed (#5326).
                    if (!TenantsMatch(aggregate.TenantId, tenantId))
                    {
                        return DataResidencyErrors.PolicyNotFound(policyId.ToString());
                    }

                    aggregate.Update(allowedRegionCodes, requireAdequacyDecision, allowedTransferBases);
                    var saveResult = await _repository.SaveAsync(aggregate, cancellationToken);

                    return saveResult.Match<Either<EncinaError, Unit>>(
                        Right: _ =>
                        {
                            _logger.ResidencyPolicyUpdatedES(policyId);
                            InvalidateCache(policyId);
                            return Unit.Default;
                        },
                        Left: error => error);
                },
                Left: _ => DataResidencyErrors.PolicyNotFound(policyId.ToString()));
        }
        catch (InvalidOperationException)
        {
            _logger.ResidencyInvalidStateTransition(policyId, "UpdatePolicy");
            return DataResidencyErrors.InvalidStateTransition(policyId, "UpdatePolicy");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ResidencyServiceError("UpdatePolicy", ex.ForLogging());
            return DataResidencyErrors.ServiceError("UpdatePolicy", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> DeletePolicyAsync(
        Guid policyId,
        string reason,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Deleting residency policy '{PolicyId}'", policyId);

        if (!TryResolveTenantScope("DeletePolicy", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            var loadResult = await _repository.LoadAsync(policyId, cancellationToken);

            return await loadResult.MatchAsync<Either<EncinaError, Unit>>(
                RightAsync: async aggregate =>
                {
                    if (!TenantsMatch(aggregate.TenantId, tenantId))
                    {
                        return DataResidencyErrors.PolicyNotFound(policyId.ToString());
                    }

                    aggregate.Delete(reason);
                    var saveResult = await _repository.SaveAsync(aggregate, cancellationToken);

                    return saveResult.Match<Either<EncinaError, Unit>>(
                        Right: _ =>
                        {
                            _logger.ResidencyPolicyDeletedES(policyId, reason);
                            InvalidateCache(policyId);
                            return Unit.Default;
                        },
                        Left: error => error);
                },
                Left: _ => DataResidencyErrors.PolicyNotFound(policyId.ToString()));
        }
        catch (InvalidOperationException)
        {
            _logger.ResidencyInvalidStateTransition(policyId, "DeletePolicy");
            return DataResidencyErrors.InvalidStateTransition(policyId, "DeletePolicy");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ResidencyServiceError("DeletePolicy", ex.ForLogging());
            return DataResidencyErrors.ServiceError("DeletePolicy", ex);
        }
    }

    // ========================================================================
    // Query operations
    // ========================================================================

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, ResidencyPolicyReadModel>> GetPolicyAsync(
        Guid policyId,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Getting residency policy '{PolicyId}'", policyId);

        if (!TryResolveTenantScope("GetPolicy", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        var cacheKey = $"dr:policy:{policyId}";

        try
        {
            // The cache key is by policy id, so a hit is checked against the ambient tenant: a
            // policy of another tenant is reported as not found, never returned (#5246).
            var cached = await _cache.GetAsync<ResidencyPolicyReadModel>(cacheKey, cancellationToken);
            if (cached is not null)
            {
                _logger.ResidencyCacheHit(cacheKey);
                return TenantsMatch(cached.TenantId, tenantId)
                    ? cached
                    : DataResidencyErrors.PolicyNotFound(policyId.ToString());
            }

            var result = await _readModelRepository.GetByIdAsync(policyId, cancellationToken);

            return await result.MatchAsync<Either<EncinaError, ResidencyPolicyReadModel>>(
                RightAsync: async readModel =>
                {
                    if (!TenantsMatch(readModel.TenantId, tenantId))
                    {
                        return DataResidencyErrors.PolicyNotFound(policyId.ToString());
                    }

                    await _cache.SetAsync(cacheKey, readModel, DefaultCacheTtl, cancellationToken);
                    return readModel;
                },
                Left: _ => DataResidencyErrors.PolicyNotFound(policyId.ToString()));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ResidencyServiceError("GetPolicy", ex.ForLogging());
            return DataResidencyErrors.ServiceError("GetPolicy", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, ResidencyPolicyReadModel>> GetPolicyByCategoryAsync(
        string dataCategory,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Getting residency policy for category '{DataCategory}'", dataCategory);

        if (!TryResolveTenantScope("GetPolicyByCategory", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            var result = await _readModelRepository.QueryAsync(
                q => q.Where(p => p.DataCategory == dataCategory && p.IsActive && p.TenantId == tenantId),
                cancellationToken);

            return result.Match<Either<EncinaError, ResidencyPolicyReadModel>>(
                Right: policies => policies.Count > 0
                    ? policies[0]
                    : DataResidencyErrors.PolicyNotFound(dataCategory),
                Left: error => error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ResidencyServiceError("GetPolicyByCategory", ex.ForLogging());
            return DataResidencyErrors.ServiceError("GetPolicyByCategory", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, IReadOnlyList<ResidencyPolicyReadModel>>> GetAllPoliciesAsync(
        CancellationToken cancellationToken)
    {
        _logger.LogDebug("Getting all active residency policies");

        if (!TryResolveTenantScope("GetAllPolicies", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            return await _readModelRepository.QueryAsync(
                q => q.Where(p => p.IsActive && p.TenantId == tenantId),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ResidencyServiceError("GetAllPolicies", ex.ForLogging());
            return DataResidencyErrors.ServiceError("GetAllPolicies", ex);
        }
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, IReadOnlyList<object>>> GetPolicyHistoryAsync(
        Guid policyId,
        CancellationToken cancellationToken)
    {
        // Event history retrieval requires direct Marten event stream access,
        // which is not available through the generic IAggregateRepository.
        // This will be implemented when Marten-specific integration is configured (Phase 4+).
        _logger.LogDebug("Event history requested for policy '{PolicyId}' (not yet available)", policyId);
        return ValueTask.FromResult<Either<EncinaError, IReadOnlyList<object>>>(
            DataResidencyErrors.EventHistoryUnavailable(policyId));
    }

    // ========================================================================
    // Evaluation operations (absorbed from IDataResidencyPolicy)
    // ========================================================================

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, bool>> IsAllowedAsync(
        string dataCategory,
        Region targetRegion,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug(
            "Evaluating residency policy. DataCategory='{DataCategory}', TargetRegion='{TargetRegion}'",
            dataCategory, targetRegion.Code);

        try
        {
            var policyResult = await GetPolicyByCategoryAsync(dataCategory, cancellationToken);

            return policyResult.Match<Either<EncinaError, bool>>(
                Right: policy =>
                {
                    // Empty AllowedRegionCodes means no restrictions — all regions allowed
                    if (policy.AllowedRegionCodes.Count == 0)
                    {
                        return true;
                    }

                    var isAllowed = policy.AllowedRegionCodes.Any(
                        code => string.Equals(code, targetRegion.Code, StringComparison.OrdinalIgnoreCase));

                    DataResidencyDiagnostics.PolicyChecksTotal.Add(1);
                    return isAllowed;
                },
                Left: error => error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ResidencyServiceError("IsAllowed", ex.ForLogging());
            return DataResidencyErrors.ServiceError("IsAllowed", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, IReadOnlyList<Region>>> GetAllowedRegionsAsync(
        string dataCategory,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug(
            "Resolving allowed regions for category '{DataCategory}'", dataCategory);

        try
        {
            var policyResult = await GetPolicyByCategoryAsync(dataCategory, cancellationToken);

            return policyResult.Match<Either<EncinaError, IReadOnlyList<Region>>>(
                Right: policy =>
                {
                    // Empty AllowedRegionCodes means no restrictions
                    if (policy.AllowedRegionCodes.Count == 0)
                    {
                        return Array.Empty<Region>();
                    }

                    var regions = policy.AllowedRegionCodes
                        .Select(code => RegionRegistry.GetByCode(code))
                        .Where(region => region is not null)
                        .Cast<Region>()
                        .ToList();

                    return regions;
                },
                Left: error => error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ResidencyServiceError("GetAllowedRegions", ex.ForLogging());
            return DataResidencyErrors.ServiceError("GetAllowedRegions", ex);
        }
    }

    // ========================================================================
    // Private helpers
    // ========================================================================

    private void InvalidateCache(Guid policyId)
    {
        var cacheKey = $"dr:policy:{policyId}";
        // Fire-and-forget cache invalidation — cache misses are acceptable
        _ = _cache.RemoveAsync(cacheKey, CancellationToken.None);
        _logger.ResidencyCacheInvalidated(cacheKey);
    }
}
