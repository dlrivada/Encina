using Encina.Caching;
using Encina.Compliance.ProcessorAgreements.Abstractions;
using Encina.Compliance.ProcessorAgreements.Aggregates;
using Encina.Compliance.ProcessorAgreements.Diagnostics;
using Encina.Compliance.ProcessorAgreements.Model;
using Encina.Compliance.ProcessorAgreements.ReadModels;
using Encina.Diagnostics;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Compliance.ProcessorAgreements.Services;

/// <summary>
/// Default implementation of <see cref="IDPAService"/> that manages DPA lifecycle
/// operations via event-sourced aggregates.
/// </summary>
/// <remarks>
/// <para>
/// Wraps <see cref="IAggregateRepository{TAggregate}"/> for <see cref="DPAAggregate"/> (command side)
/// and <see cref="IReadModelRepository{TReadModel}"/> for <see cref="DPAReadModel"/> (query side)
/// to provide a clean CQRS API for managing Data Processing Agreements.
/// </para>
/// <para>
/// <b>Tenant isolation (#3517, #3680):</b> every query filters <see cref="DPAReadModel.TenantId"/>
/// against the ambient tenant of <see cref="IRequestContextAccessor.RequestContext"/> (the null-tenant
/// scope when there is none, never an unfiltered query). A DPA of another tenant read or mutated by id
/// is reported as not found and never saved, and a DPA cannot be executed for a processor that is
/// missing or belongs to another tenant. <see cref="ProcessorAgreementOptions.RequireTenantContext"/>
/// decides whether a missing tenant fails closed with <see cref="ProcessorAgreementErrors.TenantRequiredCode"/>.
/// </para>
/// <para>
/// Cache key pattern: <c>"pa:tenant:{tenantId|-}:dpa:{id}"</c> for individual DPA lookup by ID and
/// <c>"pa:tenant:{tenantId|-}:dpa:active:{processorId}"</c> for active DPA lookup by processor, so a
/// cached DPA of one tenant is never served to another. A mutation invalidates the keys of the tenant
/// stored on the aggregate. Cache invalidation is fire-and-forget — cache misses are acceptable. A cached
/// active DPA is re-checked against <see cref="TimeProvider"/> and discarded once it has expired.
/// </para>
/// </remarks>
internal sealed class DefaultDPAService : IDPAService
{
    private static readonly TimeSpan DefaultCacheTtl = TimeSpan.FromMinutes(5);

    private readonly IAggregateRepository<DPAAggregate> _repository;
    private readonly IReadModelRepository<DPAReadModel> _readModelRepository;
    private readonly IAggregateRepository<ProcessorAggregate> _processorRepository;
    private readonly ICacheProvider _cache;
    private readonly TimeProvider _timeProvider;
    private readonly IOptions<ProcessorAgreementOptions> _options;
    private readonly ILogger<DefaultDPAService> _logger;
    private readonly ProcessorAgreementTenantScope _tenantScope;

    /// <summary>
    /// Initializes a new instance of <see cref="DefaultDPAService"/>.
    /// </summary>
    /// <param name="repository">The aggregate repository for DPA aggregates.</param>
    /// <param name="readModelRepository">The read model repository for DPA projections.</param>
    /// <param name="processorRepository">
    /// The aggregate repository for processor aggregates, used to check that the processor of a new
    /// DPA exists and belongs to the resolved tenant.
    /// </param>
    /// <param name="cache">The cache provider for read model caching.</param>
    /// <param name="timeProvider">The time provider for UTC timestamps.</param>
    /// <param name="options">The processor agreement options.</param>
    /// <param name="requestContextAccessor">The accessor of the ambient request context, the source of the tenant.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="tenantProvider">
    /// Present only when <c>Encina.Tenancy</c> is registered; used solely to detect a multi-tenant
    /// application for <see cref="ProcessorAgreementOptions.RequireTenantContext"/> auto-detection.
    /// </param>
    public DefaultDPAService(
        IAggregateRepository<DPAAggregate> repository,
        IReadModelRepository<DPAReadModel> readModelRepository,
        IAggregateRepository<ProcessorAggregate> processorRepository,
        ICacheProvider cache,
        TimeProvider timeProvider,
        IOptions<ProcessorAgreementOptions> options,
        IRequestContextAccessor requestContextAccessor,
        ILogger<DefaultDPAService> logger,
        ITenantProvider? tenantProvider = null)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(readModelRepository);
        ArgumentNullException.ThrowIfNull(processorRepository);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(requestContextAccessor);
        ArgumentNullException.ThrowIfNull(logger);

        _repository = repository;
        _readModelRepository = readModelRepository;
        _processorRepository = processorRepository;
        _cache = cache;
        _timeProvider = timeProvider;
        _options = options;
        _logger = logger;
        _tenantScope = new ProcessorAgreementTenantScope(
            requestContextAccessor, options.Value, tenantProvider is not null, logger);
    }

    // ========================================================================
    // Command operations
    // ========================================================================

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Guid>> ExecuteDPAAsync(
        Guid processorId,
        DPAMandatoryTerms mandatoryTerms,
        bool hasSCCs,
        IReadOnlyList<string> processingPurposes,
        DateTimeOffset signedAtUtc,
        DateTimeOffset? expiresAtUtc,
        string? tenantId = null,
        string? moduleId = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Executing DPA for processor '{ProcessorId}'", processorId);

        if (!_tenantScope.TryResolveWrite("ExecuteDPA", tenantId, out var effectiveTenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            // A DPA is only executed for a processor of the same tenant; a processor that is missing
            // or belongs to another tenant is reported as not found (#3517 D19).
            if (await FindProcessorErrorAsync(processorId, effectiveTenantId, cancellationToken) is { } processorError)
            {
                return processorError;
            }

            var id = Guid.NewGuid();
            var occurredAtUtc = _timeProvider.GetUtcNow();

            var aggregate = DPAAggregate.Execute(
                id, processorId, mandatoryTerms, hasSCCs, processingPurposes,
                signedAtUtc, expiresAtUtc, occurredAtUtc, effectiveTenantId, moduleId);

            var result = await _repository.CreateAsync(aggregate, cancellationToken);

            return result.Match<Either<EncinaError, Guid>>(
                Right: _ =>
                {
                    _logger.DPAAdded(id.ToString(), processorId.ToString(), DPAStatus.Active.ToString());
                    ProcessorAgreementDiagnostics.DPAOperationTotal.Add(1);
                    InvalidateActiveDPACache(processorId, effectiveTenantId);
                    return id;
                },
                Left: error => error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.DPAAdditionFailed(processorId.ToString(), ex.GetType().Name);
            return ProcessorAgreementErrors.StoreError("ExecuteDPA", ex.Message, ex);
        }
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, Unit>> AmendDPAAsync(
        Guid dpaId,
        DPAMandatoryTerms updatedTerms,
        bool hasSCCs,
        IReadOnlyList<string> processingPurposes,
        string amendmentReason,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Amending DPA '{DPAId}'", dpaId);

        return MutateAsync(
            "AmendDPA",
            dpaId,
            (aggregate, occurredAtUtc) =>
                aggregate.Amend(updatedTerms, hasSCCs, processingPurposes, amendmentReason, occurredAtUtc),
            cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> AuditDPAAsync(
        Guid dpaId,
        string auditorId,
        string auditFindings,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Auditing DPA '{DPAId}' by '{AuditorId}'", dpaId, auditorId);

        var result = await MutateAsync(
            "AuditDPA",
            dpaId,
            (aggregate, occurredAtUtc) => aggregate.Audit(auditorId, auditFindings, occurredAtUtc),
            cancellationToken);

        if (result.IsRight)
        {
            ProcessorAgreementDiagnostics.AuditEntryTotal.Add(1);
        }

        return result;
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, Unit>> RenewDPAAsync(
        Guid dpaId,
        DateTimeOffset newExpiresAtUtc,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Renewing DPA '{DPAId}' with new expiration {ExpiresAtUtc}", dpaId, newExpiresAtUtc);

        return MutateAsync(
            "RenewDPA",
            dpaId,
            (aggregate, occurredAtUtc) => aggregate.Renew(newExpiresAtUtc, occurredAtUtc),
            cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, Unit>> TerminateDPAAsync(
        Guid dpaId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Terminating DPA '{DPAId}'", dpaId);

        return MutateAsync(
            "TerminateDPA",
            dpaId,
            (aggregate, occurredAtUtc) => aggregate.Terminate(reason, occurredAtUtc),
            cancellationToken);
    }

    // ========================================================================
    // Query operations
    // ========================================================================

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, DPAReadModel>> GetDPAAsync(
        Guid dpaId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting DPA '{DPAId}'", dpaId);

        if (!_tenantScope.TryResolve("GetDPA", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        var cacheKey = DPACacheKey(dpaId, tenantId);

        try
        {
            var cached = await _cache.GetAsync<DPAReadModel>(cacheKey, cancellationToken);

            // A tenant-mismatched cache entry is treated as a miss and re-read below.
            if (cached is not null && ProcessorAgreementTenantScope.Matches(cached.TenantId, tenantId))
            {
                return cached;
            }

            var result = await _readModelRepository.GetByIdAsync(dpaId, cancellationToken);

            return await result.MatchAsync<Either<EncinaError, DPAReadModel>>(
                RightAsync: async readModel =>
                {
                    // A DPA of another tenant is reported as not found, never returned.
                    if (!ProcessorAgreementTenantScope.Matches(readModel.TenantId, tenantId))
                    {
                        return ProcessorAgreementErrors.DPANotFound(dpaId.ToString());
                    }

                    await _cache.SetAsync(cacheKey, readModel, DefaultCacheTtl, cancellationToken);
                    return readModel;
                },
                Left: _ => ProcessorAgreementErrors.DPANotFound(dpaId.ToString()));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return ProcessorAgreementErrors.StoreError("GetDPA", ex.Message, ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, IReadOnlyList<DPAReadModel>>> GetDPAsByProcessorIdAsync(
        Guid processorId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting DPAs for processor '{ProcessorId}'", processorId);

        if (!_tenantScope.TryResolve("GetDPAsByProcessorId", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            return await _readModelRepository.QueryAsync(
                q => q.Where(d => d.ProcessorId == processorId && d.TenantId == tenantId),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return ProcessorAgreementErrors.StoreError("GetDPAsByProcessorId", ex.Message, ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, DPAReadModel>> GetActiveDPAByProcessorIdAsync(
        Guid processorId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting active DPA for processor '{ProcessorId}'", processorId);

        if (!_tenantScope.TryResolve("GetActiveDPAByProcessorId", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            var now = _timeProvider.GetUtcNow();
            var currentDpaResult = await FindCurrentDPAAsync(processorId, tenantId, now, cancellationToken);

            return currentDpaResult.Bind<DPAReadModel>(dpa => IsExpired(dpa, now)
                ? ProcessorAgreementErrors.DPAExpired(processorId.ToString(), dpa.Id.ToString(), dpa.ExpiresAtUtc ?? now)
                : dpa);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return ProcessorAgreementErrors.StoreError("GetActiveDPAByProcessorId", ex.Message, ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, IReadOnlyList<DPAReadModel>>> GetDPAsByStatusAsync(
        DPAStatus status,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting DPAs by status '{Status}'", status);

        if (!_tenantScope.TryResolve("GetDPAsByStatus", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            return await _readModelRepository.QueryAsync(
                q => q.Where(d => d.Status == status && d.TenantId == tenantId),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return ProcessorAgreementErrors.StoreError("GetDPAsByStatus", ex.Message, ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, IReadOnlyList<DPAReadModel>>> GetExpiringDPAsAsync(
        CancellationToken cancellationToken = default)
    {
        var warningDays = _options.Value.ExpirationWarningDays;
        var now = _timeProvider.GetUtcNow();
        var threshold = now.AddDays(warningDays);

        _logger.ExpiringDPAsRetrieved(0, threshold);

        if (!_tenantScope.TryResolve("GetExpiringDPAs", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            var result = await _readModelRepository.QueryAsync(
                q => q.Where(d =>
                    d.Status == DPAStatus.Active
                    && d.ExpiresAtUtc != null
                    && d.ExpiresAtUtc <= threshold
                    && d.ExpiresAtUtc > now
                    && d.TenantId == tenantId),
                cancellationToken);

            return result.Match<Either<EncinaError, IReadOnlyList<DPAReadModel>>>(
                Right: dpas =>
                {
                    _logger.ExpiringDPAsRetrieved(dpas.Count, threshold);
                    return Either<EncinaError, IReadOnlyList<DPAReadModel>>.Right(dpas);
                },
                Left: error => error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return ProcessorAgreementErrors.StoreError("GetExpiringDPAs", ex.Message, ex);
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// No DPA (<see cref="ProcessorAgreementErrors.DPAMissingCode"/>) and an expired DPA are
    /// <c>false</c> results; every other error (tenant refused, store failure) is returned as is, so the
    /// pipeline never mistakes an infrastructure failure for a normal denial.
    /// </remarks>
    public async ValueTask<Either<EncinaError, bool>> HasValidDPAAsync(
        Guid processorId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Checking valid DPA for processor '{ProcessorId}'", processorId);

        if (!_tenantScope.TryResolve("HasValidDPA", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            var now = _timeProvider.GetUtcNow();
            var currentDpaResult = await FindCurrentDPAAsync(processorId, tenantId, now, cancellationToken);

            return currentDpaResult.Match<Either<EncinaError, bool>>(
                Right: dpa => !IsExpired(dpa, now) && dpa.MandatoryTerms.IsFullyCompliant,
                Left: error => IsDPAMissing(error) ? false : error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ValidationError(processorId.ToString(), ex.ForLogging());
            return ProcessorAgreementErrors.StoreError("HasValidDPA", ex.Message, ex);
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// No DPA (<see cref="ProcessorAgreementErrors.DPAMissingCode"/>) and an expired DPA become an invalid
    /// <see cref="DPAValidationResult"/>, the latter carrying the DPA and its expiration date; every other
    /// error (tenant refused, store failure) is returned as is.
    /// </remarks>
    public async ValueTask<Either<EncinaError, DPAValidationResult>> ValidateDPAAsync(
        Guid processorId,
        CancellationToken cancellationToken = default)
    {
        _logger.ValidationStarted(processorId.ToString());

        if (!_tenantScope.TryResolve("ValidateDPA", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            var now = _timeProvider.GetUtcNow();
            var currentDpaResult = await FindCurrentDPAAsync(processorId, tenantId, now, cancellationToken);

            return currentDpaResult.Match<Either<EncinaError, DPAValidationResult>>(
                Right: dpa => BuildValidationResult(processorId, dpa, now),
                Left: error => IsDPAMissing(error) ? BuildMissingDPAResult(processorId, now) : error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ValidationError(processorId.ToString(), ex.ForLogging());
            return ProcessorAgreementErrors.StoreError("ValidateDPA", ex.Message, ex);
        }
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, IReadOnlyList<object>>> GetDPAHistoryAsync(
        Guid dpaId,
        CancellationToken cancellationToken = default)
    {
        // Event history retrieval requires direct Marten event stream access,
        // which is not available through the generic IAggregateRepository.
        // This will be implemented when Marten-specific integration is configured (Phase 4+).
        _logger.LogDebug("Event history requested for DPA '{DPAId}' (not yet available)", dpaId);
        return ValueTask.FromResult<Either<EncinaError, IReadOnlyList<object>>>(
            ProcessorAgreementErrors.StoreError("GetDPAHistory", "Event history retrieval is not yet available via the generic aggregate repository."));
    }

    // ========================================================================
    // Private helpers
    // ========================================================================

    /// <summary>
    /// Runs a by-id mutation of a DPA within the resolved tenant: loads the aggregate through the
    /// tenant check, applies <paramref name="mutate"/>, saves it and invalidates its cache keys.
    /// </summary>
    private async ValueTask<Either<EncinaError, Unit>> MutateAsync(
        string operation,
        Guid dpaId,
        Action<DPAAggregate, DateTimeOffset> mutate,
        CancellationToken cancellationToken)
    {
        if (!_tenantScope.TryResolve(operation, out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            var loadResult = await LoadScopedAsync(dpaId, tenantId, cancellationToken);

            return await loadResult.MatchAsync<Either<EncinaError, Unit>>(
                RightAsync: async aggregate =>
                {
                    mutate(aggregate, _timeProvider.GetUtcNow());
                    var saveResult = await _repository.SaveAsync(aggregate, cancellationToken);

                    return saveResult.Match<Either<EncinaError, Unit>>(
                        Right: _ =>
                        {
                            _logger.DPAUpdated(dpaId.ToString(), aggregate.Status.ToString());
                            ProcessorAgreementDiagnostics.DPAOperationTotal.Add(1);
                            InvalidateDPACache(dpaId, aggregate.ProcessorId, aggregate.TenantId);
                            return Unit.Default;
                        },
                        Left: error => error);
                },
                Left: error => error);
        }
        catch (InvalidOperationException ex)
        {
            _logger.DPAUpdateFailed(dpaId.ToString(), ex.GetType().Name);
            return ProcessorAgreementErrors.InvalidStateTransition(dpaId.ToString(), operation);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.DPAUpdateFailed(dpaId.ToString(), ex.GetType().Name);
            return ProcessorAgreementErrors.StoreError(operation, ex.Message, ex);
        }
    }

    /// <summary>
    /// Loads a DPA aggregate for a mutation. A DPA that does not exist, or that belongs to another
    /// tenant, is reported as not found.
    /// </summary>
    /// <remarks>
    /// Every <c>Left</c> of the load is reported as not found, as before #3680 and as
    /// <c>DefaultProcessorService.LoadScopedAsync</c> does; telling a store fault apart is tracked by #3782.
    /// </remarks>
    private async ValueTask<Either<EncinaError, DPAAggregate>> LoadScopedAsync(
        Guid dpaId, string? tenantId, CancellationToken cancellationToken)
    {
        var loadResult = await _repository.LoadAsync(dpaId, cancellationToken);

        return loadResult.Match<Either<EncinaError, DPAAggregate>>(
            Right: aggregate => ProcessorAgreementTenantScope.Matches(aggregate.TenantId, tenantId)
                ? aggregate
                : ProcessorAgreementErrors.DPANotFound(dpaId.ToString()),
            Left: _ => ProcessorAgreementErrors.DPANotFound(dpaId.ToString()));
    }

    /// <summary>
    /// Returns the not-found error when the processor of a new DPA is missing or belongs to another
    /// tenant, the load error itself when the store fails, or <c>null</c> when it is in scope.
    /// </summary>
    private async ValueTask<EncinaError?> FindProcessorErrorAsync(
        Guid processorId, string? tenantId, CancellationToken cancellationToken)
    {
        var loadResult = await _processorRepository.LoadAsync(processorId, cancellationToken);

        if (loadResult.IsLeft)
        {
            var loadError = (EncinaError)loadResult;
            return IsAggregateNotFound(loadError) ? ProcessorAgreementErrors.NotFound(processorId.ToString()) : loadError;
        }

        var processor = (ProcessorAggregate)loadResult;
        return ProcessorAgreementTenantScope.Matches(processor.TenantId, tenantId)
            ? (EncinaError?)null
            : ProcessorAgreementErrors.NotFound(processorId.ToString());
    }

    /// <summary>
    /// Finds the DPA that answers for a processor within the resolved tenant, cache first: an unexpired
    /// one (<see cref="DPAStatus.Active"/> or <see cref="DPAStatus.PendingRenewal"/>) or, when there is
    /// none, the one with the latest expiration date. The result may therefore be expired or lack
    /// mandatory terms; callers decide with <see cref="IsExpired"/> and the terms. A terminated DPA is
    /// never returned.
    /// </summary>
    /// <remarks>
    /// Only an unexpired DPA is cached. A cached entry of another tenant, or one that has expired since it
    /// was cached, is treated as a miss, so a newly signed DPA wins over it.
    /// </remarks>
    private async ValueTask<Either<EncinaError, DPAReadModel>> FindCurrentDPAAsync(
        Guid processorId, string? tenantId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var cacheKey = ActiveDPACacheKey(processorId, tenantId);

        var cached = await _cache.GetAsync<DPAReadModel>(cacheKey, cancellationToken);
        if (IsUsableCacheEntry(cached, tenantId, now))
        {
            _logger.ActiveDPARetrieved(processorId.ToString(), true);
            return cached!;
        }

        var result = await _readModelRepository.QueryAsync(
            q => q.Where(d =>
                d.ProcessorId == processorId
                && (d.Status == DPAStatus.Active
                    || d.Status == DPAStatus.PendingRenewal
                    || d.Status == DPAStatus.Expired)
                && d.TenantId == tenantId),
            cancellationToken);

        return await result.MatchAsync<Either<EncinaError, DPAReadModel>>(
            RightAsync: async dpas => await SelectAndCacheDPAAsync(processorId, cacheKey, dpas, now, cancellationToken),
            Left: error => error);
    }

    private async ValueTask<Either<EncinaError, DPAReadModel>> SelectAndCacheDPAAsync(
        Guid processorId,
        string cacheKey,
        IReadOnlyList<DPAReadModel> dpas,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var unexpired = SelectUnexpiredDPA(dpas, now);
        if (unexpired is not null)
        {
            await _cache.SetAsync(cacheKey, unexpired, DefaultCacheTtl, cancellationToken);
            _logger.ActiveDPARetrieved(processorId.ToString(), true);
            return unexpired;
        }

        _logger.ActiveDPARetrieved(processorId.ToString(), false);

        return dpas.Count == 0
            ? ProcessorAgreementErrors.DPAMissing(processorId.ToString())
            : SelectLastExpiredDPA(dpas);
    }

    /// <summary>
    /// Picks the unexpired DPA that answers for the processor, in a deterministic order: fully compliant
    /// first, then <see cref="DPAStatus.Active"/> before <see cref="DPAStatus.PendingRenewal"/>, then
    /// the longest remaining term, the latest signature and the identifier. When none is fully compliant,
    /// the one returned lacks mandatory terms.
    /// </summary>
    private static DPAReadModel? SelectUnexpiredDPA(IReadOnlyList<DPAReadModel> dpas, DateTimeOffset now) =>
        dpas.Where(d => !IsExpired(d, now))
            .OrderByDescending(d => d.MandatoryTerms.IsFullyCompliant)
            .ThenBy(d => d.Status)
            .ThenByDescending(d => d.ExpiresAtUtc ?? DateTimeOffset.MaxValue)
            .ThenByDescending(d => d.SignedAtUtc)
            .ThenBy(d => d.Id)
            .FirstOrDefault();

    /// <summary>Picks the DPA with the latest expiration date, in a deterministic order.</summary>
    private static DPAReadModel SelectLastExpiredDPA(IReadOnlyList<DPAReadModel> dpas) =>
        dpas.OrderByDescending(d => d.ExpiresAtUtc)
            .ThenByDescending(d => d.SignedAtUtc)
            .ThenBy(d => d.Id)
            .First();

    private static bool IsUsableCacheEntry(DPAReadModel? cached, string? tenantId, DateTimeOffset now) =>
        cached is not null
        && ProcessorAgreementTenantScope.Matches(cached.TenantId, tenantId)
        && !IsExpired(cached, now);

    /// <summary>
    /// A DPA is expired when it is in <see cref="DPAStatus.Expired"/> status or its expiration date
    /// has been reached, whatever its status says.
    /// </summary>
    private static bool IsExpired(DPAReadModel dpa, DateTimeOffset now) =>
        dpa.Status == DPAStatus.Expired || dpa.ExpiresAtUtc <= now;

    private DPAValidationResult BuildValidationResult(Guid processorId, DPAReadModel dpa, DateTimeOffset now)
    {
        var isExpired = IsExpired(dpa, now);
        var isValid = !isExpired && dpa.MandatoryTerms.IsFullyCompliant;
        var missingTerms = dpa.MandatoryTerms.MissingTerms;

        LogValidationOutcome(processorId, isValid, isExpired, missingTerms.Count);

        return new DPAValidationResult
        {
            ProcessorId = processorId.ToString(),
            DPAId = dpa.Id.ToString(),
            IsValid = isValid,
            Status = dpa.Status,
            MissingTerms = missingTerms,
            Warnings = BuildWarnings(dpa, isExpired, now),
            DaysUntilExpiration = DaysUntilExpiration(dpa, now),
            ExpiresAtUtc = dpa.ExpiresAtUtc,
            ValidatedAtUtc = now
        };
    }

    private void LogValidationOutcome(Guid processorId, bool isValid, bool isExpired, int missingTermCount)
    {
        if (isValid)
        {
            _logger.ValidationPassed(processorId.ToString());
            return;
        }

        _logger.ValidationFailed(
            processorId.ToString(),
            isExpired ? "Agreement expired" : $"Missing {missingTermCount} mandatory terms");
    }

    private static int? DaysUntilExpiration(DPAReadModel dpa, DateTimeOffset now) =>
        dpa.ExpiresAtUtc is { } expiresAtUtc ? (int)(expiresAtUtc - now).TotalDays : null;

    private List<string> BuildWarnings(DPAReadModel dpa, bool isExpired, DateTimeOffset now)
    {
        var warnings = new List<string>();

        if (isExpired)
        {
            warnings.Add("Agreement has expired. A renewed or new agreement is required per Article 28(3).");
        }
        else if (DaysUntilExpiration(dpa, now) is { } days && days <= _options.Value.ExpirationWarningDays)
        {
            warnings.Add($"Agreement expires in {days} days (threshold: {_options.Value.ExpirationWarningDays} days).");
        }

        if (!dpa.HasSCCs)
        {
            warnings.Add("Standard Contractual Clauses (SCCs) are not included. Required for non-EEA transfers per Articles 46(2)(c)-(d).");
        }

        return warnings;
    }

    private DPAValidationResult BuildMissingDPAResult(Guid processorId, DateTimeOffset now)
    {
        _logger.ValidationFailed(processorId.ToString(), "No active DPA found");
        return new DPAValidationResult
        {
            ProcessorId = processorId.ToString(),
            IsValid = false,
            MissingTerms = [],
            Warnings = ["No active Data Processing Agreement exists for this processor per Article 28(3)."],
            ValidatedAtUtc = now
        };
    }

    private static bool IsDPAMissing(EncinaError error) =>
        error.GetCode().Exists(code => code == ProcessorAgreementErrors.DPAMissingCode);

    private static bool IsAggregateNotFound(EncinaError error) =>
        error.GetCode().Exists(code => code == MartenErrorCodes.AggregateNotFound);

    private static string DPACacheKey(Guid dpaId, string? tenantId) =>
        ProcessorAgreementTenantScope.CacheKey(tenantId, $"dpa:{dpaId}");

    private static string ActiveDPACacheKey(Guid processorId, string? tenantId) =>
        ProcessorAgreementTenantScope.CacheKey(tenantId, $"dpa:active:{processorId}");

    private void InvalidateDPACache(Guid dpaId, Guid processorId, string? tenantId)
    {
        // Fire-and-forget cache invalidation — cache misses are acceptable. The keys are the ones of
        // the tenant stored on the aggregate, which the mutation already matched.
        _ = _cache.RemoveAsync(DPACacheKey(dpaId, tenantId), CancellationToken.None);
        _ = _cache.RemoveAsync(ActiveDPACacheKey(processorId, tenantId), CancellationToken.None);
    }

    private void InvalidateActiveDPACache(Guid processorId, string? tenantId)
    {
        // Fire-and-forget cache invalidation — cache misses are acceptable
        _ = _cache.RemoveAsync(ActiveDPACacheKey(processorId, tenantId), CancellationToken.None);
    }
}
