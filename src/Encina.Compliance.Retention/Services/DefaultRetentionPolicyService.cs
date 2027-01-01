using Encina.Compliance.Retention.Abstractions;
using Encina.Compliance.Retention.Aggregates;
using Encina.Compliance.Retention.Diagnostics;
using Encina.Compliance.Retention.Model;
using Encina.Compliance.Retention.ReadModels;
using Encina.Diagnostics;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Compliance.Retention.Services;

/// <summary>
/// Default implementation of <see cref="IRetentionPolicyService"/> that manages retention
/// policy lifecycle operations via event-sourced aggregates.
/// </summary>
/// <remarks>
/// <para>
/// Wraps <see cref="IAggregateRepository{TAggregate}"/> for <see cref="RetentionPolicyAggregate"/> and
/// <see cref="IReadModelRepository{TReadModel}"/> for <see cref="RetentionPolicyReadModel"/> to provide
/// a clean CQRS API for managing retention policies. All write operations go through the aggregate
/// (command side), while read operations use the projected read model (query side).
/// </para>
/// <para>
/// Reads come from the projection, updated inline after the write; there is no cache (#5027).
/// A projection that fails after the commit is only logged by default (#2153).
/// </para>
/// <para>
/// With multi-tenancy, every operation works within the tenant of the request
/// (<see cref="RetentionTenantScope"/>): queries filter by it, a policy of another tenant reached by id is
/// reported as not found, and a required but missing tenant is refused.
/// </para>
/// <para>
/// The <see cref="GetRetentionPeriodAsync"/> method implements a fallback strategy:
/// first checks for a category-specific policy, then falls back to
/// <see cref="RetentionOptions.DefaultRetentionPeriod"/> if configured. With tenant scoping the default
/// is never returned.
/// </para>
/// </remarks>
internal sealed class DefaultRetentionPolicyService : IRetentionPolicyService
{
    private readonly IAggregateRepository<RetentionPolicyAggregate> _repository;
    private readonly IReadModelRepository<RetentionPolicyReadModel> _readModelRepository;
    private readonly IOptions<RetentionOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DefaultRetentionPolicyService> _logger;
    private readonly RetentionTenantScope _tenantScope;

    /// <summary>
    /// Initializes a new instance of <see cref="DefaultRetentionPolicyService"/>.
    /// </summary>
    /// <param name="repository">The aggregate repository for retention policy aggregates.</param>
    /// <param name="readModelRepository">The read model repository for retention policy projections.</param>
    /// <param name="options">The retention module configuration options.</param>
    /// <param name="timeProvider">The time provider for UTC timestamps.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="requestContextAccessor">The accessor of the ambient request context, the source of the tenant.</param>
    /// <param name="tenantProvider">
    /// Present only when <c>Encina.Tenancy</c> is registered; used solely to detect a multi-tenant application.
    /// </param>
    /// <param name="multiTenancy">The container signal of a multi-tenant application, if registered.</param>
    public DefaultRetentionPolicyService(
        IAggregateRepository<RetentionPolicyAggregate> repository,
        IReadModelRepository<RetentionPolicyReadModel> readModelRepository,
        IOptions<RetentionOptions> options,
        TimeProvider timeProvider,
        ILogger<DefaultRetentionPolicyService> logger,
        IRequestContextAccessor requestContextAccessor,
        ITenantProvider? tenantProvider = null,
        MultiTenancyMarker? multiTenancy = null)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(readModelRepository);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(requestContextAccessor);

        _repository = repository;
        _readModelRepository = readModelRepository;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
        _tenantScope = new RetentionTenantScope(
            requestContextAccessor, options.Value, tenantProvider is not null || multiTenancy is not null, logger);
    }

    // ========================================================================
    // Command operations
    // ========================================================================

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Guid>> CreatePolicyAsync(
        string dataCategory,
        TimeSpan retentionPeriod,
        bool autoDelete,
        RetentionPolicyType policyType,
        string? reason = null,
        string? legalBasis = null,
        string? tenantId = null,
        string? moduleId = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug(
            "Creating retention policy. DataCategory='{DataCategory}', RetentionPeriod={RetentionPeriod}",
            dataCategory, retentionPeriod);

        if (!_tenantScope.TryResolveWrite("CreatePolicy", tenantId, out var effectiveTenantId, out var tenantError))
        {
            return tenantError;
        }

        try
        {
            var id = Guid.NewGuid();
            var occurredAtUtc = _timeProvider.GetUtcNow();

            var aggregate = RetentionPolicyAggregate.Create(
                id, dataCategory, retentionPeriod, autoDelete, policyType,
                reason, legalBasis, occurredAtUtc, effectiveTenantId, moduleId);

            var result = await _repository.CreateAsync(aggregate, cancellationToken);

            return result.Match<Either<EncinaError, Guid>>(
                Right: _ =>
                {
                    _logger.RetentionPolicyCreatedES(id, dataCategory, retentionPeriod);
                    RetentionDiagnostics.PolicyResolutionsTotal.Add(1);
                    return id;
                },
                Left: error => error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.RetentionServiceError("CreatePolicy", ex.ForLogging());
            return RetentionErrors.ServiceError("CreatePolicy", ex);
        }
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, Unit>> UpdatePolicyAsync(
        Guid policyId,
        TimeSpan retentionPeriod,
        bool autoDelete,
        string? reason,
        string? legalBasis,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Updating retention policy '{PolicyId}'", policyId);

        return ChangeOwnedPolicyAsync(
            "UpdatePolicy",
            policyId,
            aggregate => aggregate.Update(retentionPeriod, autoDelete, reason, legalBasis, _timeProvider.GetUtcNow()),
            () => _logger.RetentionPolicyUpdatedES(policyId, retentionPeriod),
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, Unit>> DeactivatePolicyAsync(
        Guid policyId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Deactivating retention policy '{PolicyId}'", policyId);

        return ChangeOwnedPolicyAsync(
            "DeactivatePolicy",
            policyId,
            aggregate => aggregate.Deactivate(reason, _timeProvider.GetUtcNow()),
            () => _logger.RetentionPolicyDeactivatedES(policyId, reason),
            cancellationToken);
    }

    // ========================================================================
    // Query operations
    // ========================================================================

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, RetentionPolicyReadModel>> GetPolicyAsync(
        Guid policyId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting retention policy '{PolicyId}'", policyId);

        if (!_tenantScope.TryResolve("GetPolicy", out var tenantId, out var tenantError))
        {
            return tenantError;
        }

        try
        {
            return await LoadOwnedReadModelAsync("GetPolicy", policyId, tenantId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.RetentionServiceError("GetPolicy", ex.ForLogging());
            return RetentionErrors.ServiceError("GetPolicy", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, RetentionPolicyReadModel>> GetPolicyByCategoryAsync(
        string dataCategory,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting retention policy for category '{DataCategory}'", dataCategory);

        if (!_tenantScope.TryResolve("GetPolicyByCategory", out var tenantId, out var tenantError))
        {
            return tenantError;
        }

        try
        {
            return await FindByCategoryAsync(dataCategory, tenantId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.RetentionServiceError("GetPolicyByCategory", ex.ForLogging());
            return RetentionErrors.ServiceError("GetPolicyByCategory", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, IReadOnlyList<RetentionPolicyReadModel>>> GetActivePoliciesAsync(
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting all active retention policies");

        if (!_tenantScope.TryResolve("GetActivePolicies", out var tenantId, out var tenantError))
        {
            return tenantError;
        }

        try
        {
            return await _readModelRepository.QueryAsync(
                q => WithinTenant(q.Where(p => p.IsActive), tenantId),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.RetentionServiceError("GetActivePolicies", ex.ForLogging());
            return RetentionErrors.ServiceError("GetActivePolicies", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, TimeSpan>> GetRetentionPeriodAsync(
        string dataCategory,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Resolving retention period for category '{DataCategory}'", dataCategory);

        if (!_tenantScope.TryResolve("GetRetentionPeriod", out var tenantId, out var tenantError))
        {
            return tenantError;
        }

        try
        {
            var policyResult = await FindByCategoryAsync(dataCategory, tenantId, cancellationToken);

            return policyResult.Match<Either<EncinaError, TimeSpan>>(
                Right: policy =>
                {
                    _logger.RetentionPeriodResolved(dataCategory, policy.RetentionPeriod.TotalDays, policy.Id.ToString());
                    return policy.RetentionPeriod;
                },
                Left: error => ResolveMissingPeriod(error, dataCategory));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.RetentionServiceError("GetRetentionPeriod", ex.ForLogging());
            return RetentionErrors.ServiceError("GetRetentionPeriod", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, IReadOnlyList<object>>> GetPolicyHistoryAsync(
        Guid policyId,
        CancellationToken cancellationToken = default)
    {
        if (!_tenantScope.TryResolve("GetPolicyHistory", out var tenantId, out var tenantError))
        {
            return tenantError;
        }

        try
        {
            // Event history retrieval requires direct Marten event stream access,
            // which is not available through the generic IAggregateRepository.
            // This will be implemented when Marten-specific integration is configured (Phase 4+).
            _logger.LogDebug("Event history requested for policy '{PolicyId}' (not yet available)", policyId);

            // Without tenant scoping there is no owner to check, so nothing is loaded.
            if (!_tenantScope.IsActive)
            {
                return RetentionErrors.EventHistoryUnavailable(policyId);
            }

            var owned = await LoadOwnedReadModelAsync("GetPolicyHistory", policyId, tenantId, cancellationToken);
            return owned.Match<Either<EncinaError, IReadOnlyList<object>>>(
                Right: _ => RetentionErrors.EventHistoryUnavailable(policyId),
                Left: error => error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.RetentionServiceError("GetPolicyHistory", ex.ForLogging());
            return RetentionErrors.ServiceError("GetPolicyHistory", ex);
        }
    }

    // ========================================================================
    // Helpers
    // ========================================================================

    /// <summary>Applies a command to a policy of the tenant and saves it.</summary>
    private async ValueTask<Either<EncinaError, Unit>> ChangeOwnedPolicyAsync(
        string operation,
        Guid policyId,
        Action<RetentionPolicyAggregate> command,
        Action logSuccess,
        CancellationToken cancellationToken)
    {
        if (!_tenantScope.TryResolve(operation, out var tenantId, out var tenantError))
        {
            return tenantError;
        }

        try
        {
            var loadResult = await LoadOwnedAggregateAsync(operation, policyId, tenantId, cancellationToken);

            return await loadResult.MatchAsync<Either<EncinaError, Unit>>(
                RightAsync: async aggregate =>
                {
                    command(aggregate);
                    var saveResult = await _repository.SaveAsync(aggregate, cancellationToken);

                    return saveResult.Match<Either<EncinaError, Unit>>(
                        Right: _ =>
                        {
                            logSuccess();
                            return Unit.Default;
                        },
                        Left: error => error);
                },
                Left: error => error);
        }
        catch (InvalidOperationException)
        {
            _logger.RetentionInvalidStateTransition(policyId, operation);
            return RetentionErrors.InvalidStateTransition(policyId, operation);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.RetentionServiceError(operation, ex.ForLogging());
            return RetentionErrors.ServiceError(operation, ex);
        }
    }

    private async ValueTask<Either<EncinaError, RetentionPolicyAggregate>> LoadOwnedAggregateAsync(
        string operation,
        Guid policyId,
        string? tenantId,
        CancellationToken cancellationToken)
    {
        var result = await _repository.LoadAsync(policyId, cancellationToken);

        return result.Match<Either<EncinaError, RetentionPolicyAggregate>>(
            Right: aggregate => _tenantScope.Owns(aggregate.TenantId, tenantId)
                ? aggregate
                : RetentionErrors.PolicyNotFound(policyId.ToString()),
            Left: error => MapLoadError(error, policyId, operation));
    }

    private async ValueTask<Either<EncinaError, RetentionPolicyReadModel>> LoadOwnedReadModelAsync(
        string operation,
        Guid policyId,
        string? tenantId,
        CancellationToken cancellationToken)
    {
        var result = await _readModelRepository.GetByIdAsync(policyId, cancellationToken);

        return result.Match<Either<EncinaError, RetentionPolicyReadModel>>(
            Right: readModel => _tenantScope.Owns(readModel.TenantId, tenantId)
                ? readModel
                : RetentionErrors.PolicyNotFound(policyId.ToString()),
            Left: error => MapLoadError(error, policyId, operation));
    }

    private async ValueTask<Either<EncinaError, RetentionPolicyReadModel>> FindByCategoryAsync(
        string dataCategory,
        string? tenantId,
        CancellationToken cancellationToken)
    {
        var result = await _readModelRepository.QueryAsync(
            q => WithinTenant(q.Where(p => p.DataCategory == dataCategory && p.IsActive), tenantId),
            cancellationToken);

        return result.Match<Either<EncinaError, RetentionPolicyReadModel>>(
            Right: policies => policies.Count > 0
                ? policies[0]
                : NoPolicyFor(dataCategory, tenantId),
            Left: error => error);
    }

    /// <summary>
    /// The default period stands in only for a missing policy, never for another failure, and never
    /// with tenant scoping (see <see cref="RetentionTenantScope.AllowsDefaultPeriod"/>).
    /// </summary>
    private Either<EncinaError, TimeSpan> ResolveMissingPeriod(EncinaError error, string dataCategory)
    {
        if (!HasCode(error, RetentionErrors.NoPolicyForCategoryCode))
        {
            return error;
        }

        if (_options.Value.DefaultRetentionPeriod is { } defaultPeriod && _tenantScope.AllowsDefaultPeriod)
        {
            _logger.RetentionPeriodResolvedFromDefault(dataCategory, defaultPeriod.TotalDays);
            return defaultPeriod;
        }

        _logger.RetentionNoPolicyForCategory(dataCategory);
        return error;
    }

    /// <summary>Adds the tenant predicate when tenant scoping applies.</summary>
    private IQueryable<RetentionPolicyReadModel> WithinTenant(
        IQueryable<RetentionPolicyReadModel> query, string? tenantId) =>
        !_tenantScope.IsActive ? query
        : tenantId is null ? query.Where(p => p.TenantId == null || p.TenantId == string.Empty)
        : query.Where(p => p.TenantId == tenantId);

    private static EncinaError NoPolicyFor(string dataCategory, string? tenantId) =>
        tenantId is null
            ? RetentionErrors.NoPolicyForCategory(dataCategory)
            : RetentionErrors.NoPolicyForCategoryInTenant(dataCategory);

    /// <summary>
    /// A genuine not-found is reported as such. Another load failure leaves the owner of the policy unknown:
    /// with tenant scoping the caller gets a generic service error and the code is only logged; without
    /// scoping the failure is returned as is.
    /// </summary>
    private EncinaError MapLoadError(EncinaError error, Guid policyId, string operation)
    {
        if (HasCode(error, MartenErrorCodes.AggregateNotFound) || HasCode(error, ProjectionErrorCodes.ReadModelNotFound))
        {
            return RetentionErrors.PolicyNotFound(policyId.ToString());
        }

        if (!_tenantScope.IsActive)
        {
            return error;
        }

        _logger.RetentionPolicyLoadFailed(policyId, operation, error.GetCode().IfNone("unknown"));
        return RetentionErrors.ServiceError(operation);
    }

    private static bool HasCode(EncinaError error, string expected) =>
        error.GetCode().Exists(code => code == expected);
}
