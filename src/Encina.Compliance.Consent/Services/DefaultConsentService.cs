using Encina.Caching;
using Encina.Compliance.Consent.Abstractions;
using Encina.Compliance.Consent.Aggregates;
using Encina.Compliance.Consent.Diagnostics;
using Encina.Compliance.Consent.ReadModels;
using Encina.Diagnostics;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Compliance.Consent.Services;

/// <summary>
/// Default implementation of <see cref="IConsentService"/> that manages consent lifecycle
/// operations via event-sourced aggregates.
/// </summary>
/// <remarks>
/// <para>
/// Wraps <see cref="IAggregateRepository{TAggregate}"/> for <see cref="ConsentAggregate"/> and
/// <see cref="IReadModelRepository{TReadModel}"/> for <see cref="ConsentReadModel"/> to provide
/// a clean CQRS API for managing consent. All write operations go through the aggregate
/// (command side), while read operations use the projected read model (query side).
/// </para>
/// <para>
/// Cache key patterns:
/// <list type="bullet">
///   <item><description><c>"consent:{id}"</c> — Individual consent lookup by ID</description></item>
///   <item><description><c>"consent:tenant:{tenantId}:subject:{subjectId}:purpose:{purpose}"</c> —
///   lookup by subject + purpose, keyed under the ambient tenant (or the literal <c>"-"</c> when
///   no tenant is present) so that a cached read model from one tenant is never served to
///   another (#1315)</description></item>
/// </list>
/// Cache invalidation is fire-and-forget — cache misses are acceptable.
/// </para>
/// <para>
/// <b>Tenant isolation (#1315):</b> Every query reads the ambient tenant from
/// <see cref="IRequestContextAccessor.RequestContext"/> and filters
/// <see cref="ConsentReadModel.TenantId"/> against it, so a request scoped to one tenant can never
/// observe another tenant's consent record. This uses an explicit query predicate rather than
/// Marten's own conjoined tenancy, consistent with the rest of the Encina.Compliance.* modules,
/// none of which currently use conjoined tenancy either. When
/// <see cref="ConsentOptions.RequireTenantContext"/> controls whether a missing ambient tenant
/// fails closed with <see cref="ConsentErrors.TenantRequiredCode"/> instead of running an unscoped
/// query. Its default (<c>null</c>) auto-detects: it fails closed when <c>Encina.Tenancy</c> is
/// registered (<see cref="ITenantProvider"/> resolvable) — a multi-tenant application — and allows
/// the unscoped query when it is not, so a single-tenant application, which never populates
/// <see cref="IRequestContext.TenantId"/> and never registers <c>Encina.Tenancy</c>, keeps working
/// without configuration (SPEC-002 DEC-006, DEC-009). An explicit <c>false</c> is an opt-out that
/// is logged once so it is never silent.
/// </para>
/// </remarks>
internal sealed class DefaultConsentService : IConsentService
{
    private readonly IAggregateRepository<ConsentAggregate> _repository;
    private readonly IReadModelRepository<ConsentReadModel> _readModelRepository;
    private readonly ICacheProvider _cache;
    private readonly TimeProvider _timeProvider;
    private readonly IRequestContextAccessor _requestContextAccessor;
    private readonly ConsentOptions _options;
    private readonly bool _isMultiTenantApplication;
    private readonly ILogger<DefaultConsentService> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="DefaultConsentService"/>.
    /// </summary>
    /// <param name="repository">The aggregate repository for consent aggregates.</param>
    /// <param name="readModelRepository">The read model repository for consent projections.</param>
    /// <param name="cache">The cache provider for read model caching.</param>
    /// <param name="timeProvider">The time provider for UTC timestamps.</param>
    /// <param name="requestContextAccessor">Provides the ambient tenant for query scoping (#1315).</param>
    /// <param name="options">Consent configuration options, including tenant enforcement.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="tenantProvider">
    /// Present only when <c>Encina.Tenancy</c> is registered in the application. Used solely to
    /// detect a multi-tenant application for <see cref="ConsentOptions.RequireTenantContext"/>
    /// auto-detection (#1315); consent queries scope by the ambient <see cref="IRequestContext"/>
    /// directly, never through this provider.
    /// </param>
    public DefaultConsentService(
        IAggregateRepository<ConsentAggregate> repository,
        IReadModelRepository<ConsentReadModel> readModelRepository,
        ICacheProvider cache,
        TimeProvider timeProvider,
        IRequestContextAccessor requestContextAccessor,
        IOptions<ConsentOptions> options,
        ILogger<DefaultConsentService> logger,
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

        // An explicit opt-out (RequireTenantContext == false) while the application is
        // multi-tenant is exactly the case SPEC-002 DEC-006 requires to be logged, never silent.
        if (_options.RequireTenantContext == false && _isMultiTenantApplication)
        {
            _logger.ConsentTenantEnforcementOptedOut();
        }
    }

    /// <summary>
    /// Reads the ambient tenant id from the request context, or <c>null</c> when no tenant is
    /// present.
    /// </summary>
    private string? CurrentTenantId => _requestContextAccessor.RequestContext?.TenantId;

    /// <summary>
    /// Resolves whether a missing ambient tenant should fail a query closed: the explicit
    /// <see cref="ConsentOptions.RequireTenantContext"/> value when set, otherwise auto-detected
    /// from whether the application registered <c>Encina.Tenancy</c> (#1315, SPEC-002 DEC-006/DEC-009).
    /// </summary>
    private bool IsTenantContextRequired => _options.RequireTenantContext ?? _isMultiTenantApplication;

    // ========================================================================
    // Command operations
    // ========================================================================

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Guid>> GrantConsentAsync(
        string dataSubjectId,
        string purpose,
        string consentVersionId,
        string source,
        string grantedBy,
        string? ipAddress = null,
        string? proofOfConsent = null,
        IReadOnlyDictionary<string, object?>? metadata = null,
        DateTimeOffset? expiresAtUtc = null,
        string? tenantId = null,
        string? moduleId = null,
        DateTimeOffset? occurredAtUtc = null,
        CancellationToken cancellationToken = default)
    {
        // Neither the data subject's own identifier nor the actor (which is frequently the data
        // subject itself for a self-service grant) is logged; correlate via purpose only (#1314).
        _logger.LogDebug("Granting consent for purpose '{Purpose}'", purpose);

        if (!TryResolveWriteTenantScope("GrantConsent", tenantId, out var effectiveTenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            // The stream id is derived from (effective tenant, subject, purpose), so the event
            // store itself rejects a second stream for the same key, atomically and also under
            // concurrent grants (#3769). A null subject or purpose throws here and is reported
            // as a service error, as Grant reports blank ones.
            var id = ConsentStreamId.For(effectiveTenantId, dataSubjectId, purpose);

            // The act's own timestamp (when the data subject acted) orders acts on the same key;
            // it defaults to the injected clock (#3771). An act dated beyond the tolerance in the
            // future is refused: as the ordering watermark it would turn every later act on the
            // key into a late one and lock the consent in its current state.
            var now = _timeProvider.GetUtcNow();
            var actAtUtc = (occurredAtUtc ?? now).ToUniversalTime();
            if (actAtUtc > now + MaxActClockAhead)
            {
                _logger.ConsentGrantActInFuture(purpose);
                return ConsentErrors.ActInFuture(purpose, MaxActClockAhead);
            }

            var act = new GrantAct(
                consentVersionId, source, grantedBy, ipAddress, proofOfConsent,
                metadata ?? new Dictionary<string, object?>(), expiresAtUtc, actAtUtc);

            // Grant validates every argument of the act, so the existing-stream path below
            // receives an act that is already valid.
            var aggregate = ConsentAggregate.Grant(
                id, dataSubjectId, purpose, act.ConsentVersionId, act.Source,
                act.IpAddress, act.ProofOfConsent, act.Metadata, act.ExpiresAtUtc,
                act.GrantedBy, act.OccurredAtUtc, effectiveTenantId, moduleId);

            var result = await _repository.CreateAsync(aggregate, cancellationToken);

            if (result.Match(Right: _ => false, Left: error => HasCode(error, MartenErrorCodes.StreamAlreadyExists)))
            {
                // A sequential repeat, or the loser of a concurrent first grant: continue as a
                // grant on the existing stream, never an error for a valid grant (#3771, D3).
                return await GrantOnExistingConsentAsync(id, purpose, act, cancellationToken);
            }

            return result.Match<Either<EncinaError, Guid>>(
                Right: _ =>
                {
                    _logger.ConsentGrantedService(purpose);
                    ConsentDiagnostics.ConsentGrantedTotal.Add(1);
                    return id;
                },
                Left: error => error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ConsentServiceError("GrantConsent", ex.ForLogging());
            return ConsentErrors.ServiceError("GrantConsent", ex);
        }
    }

    /// <summary>
    /// The arguments of one grant act, validated by <see cref="ConsentAggregate.Grant"/> before
    /// they reach an existing stream.
    /// </summary>
    private sealed record GrantAct(
        string ConsentVersionId,
        string Source,
        string GrantedBy,
        string? IpAddress,
        string? ProofOfConsent,
        IReadOnlyDictionary<string, object?> Metadata,
        DateTimeOffset? ExpiresAtUtc,
        DateTimeOffset OccurredAtUtc);

    /// <summary>
    /// The transition a grant on an existing consent records, chosen by the consent's status.
    /// </summary>
    private enum GrantTransition
    {
        Renewal,
        Regrant,
        Reconsent
    }

    /// <summary>
    /// Records a grant whose deterministic consent stream already exists: a sequential repeat or
    /// the loser of a concurrent first grant for the same (tenant, subject, purpose) key
    /// (#3769, #3771).
    /// </summary>
    /// <remarks>
    /// An optimistic concurrency conflict on save (another grant, withdrawal or other write
    /// appended to the stream between the load and the save) is retried on the reloaded stream, so
    /// the act is evaluated against the state that won the race. Every conflict means another
    /// write to the same consent committed, so with up to <see cref="MaxGrantAttempts"/> concurrent
    /// writes on one key every grant is recorded. Beyond that the last conflict is returned
    /// unchanged (<see cref="MartenErrorCodes.ConcurrencyConflict"/>): the act was not recorded and
    /// the caller may retry it.
    /// </remarks>
    private async Task<Either<EncinaError, Guid>> GrantOnExistingConsentAsync(
        Guid consentId,
        string purpose,
        GrantAct act,
        CancellationToken cancellationToken)
    {
        var result = await RecordGrantOnExistingAsync(consentId, purpose, act, cancellationToken);

        for (var attempt = 1; attempt < MaxGrantAttempts && IsConcurrencyConflict(result); attempt++)
        {
            _logger.ConsentGrantConcurrencyRetry(purpose);
            result = await RecordGrantOnExistingAsync(consentId, purpose, act, cancellationToken);
        }

        return result;
    }

    /// <summary>
    /// How many times a grant on an existing consent is attempted when other writes to the same
    /// consent keep winning the optimistic concurrency race (#3771).
    /// </summary>
    private const int MaxGrantAttempts = 5;

    /// <summary>
    /// How far ahead of the injected clock a grant act's own timestamp may be before the grant is
    /// refused (#3771): enough for ordinary client clock drift, never enough to lock a consent.
    /// </summary>
    internal static readonly TimeSpan MaxActClockAhead = TimeSpan.FromMinutes(5);

    private static bool IsConcurrencyConflict(Either<EncinaError, Guid> result) =>
        result.Match(Right: _ => false, Left: error => HasCode(error, MartenErrorCodes.ConcurrencyConflict));

    /// <summary>
    /// Loads the existing consent and records the grant act on it as a renewal (Active), a regrant
    /// (Withdrawn or Expired) or a reconsent (RequiresReconsent with the current version).
    /// </summary>
    private async Task<Either<EncinaError, Guid>> RecordGrantOnExistingAsync(
        Guid consentId,
        string purpose,
        GrantAct act,
        CancellationToken cancellationToken)
    {
        var loadResult = await _repository.LoadAsync(consentId, cancellationToken);

        return await loadResult.MatchAsync<Either<EncinaError, Guid>>(
            RightAsync: async aggregate =>
            {
                // The checks of a first grant apply to every grant on an existing record: the
                // tenant is resolved (fail closed) before the stream id is derived. The minor rule
                // (#1255) and the channel/basis checks (#1199) are not in this package yet; when
                // they land they are enforced here as well, or a regrant would bypass them.
                if (aggregate.Status == ConsentStatus.RequiresReconsent
                    && !string.Equals(act.ConsentVersionId, aggregate.ConsentVersionId, StringComparison.Ordinal))
                {
                    _logger.ConsentGrantReconsentRequired(purpose);
                    return ConsentErrors.ReconsentRequired(purpose, aggregate.ConsentVersionId, act.ConsentVersionId);
                }

                // An act older than the latest act is recorded in the history without changing
                // the current state (the aggregate and the projection apply the same rule).
                var appliedToState = !ConsentAggregate.IsLateAct(act.OccurredAtUtc, aggregate.LastActAtUtc, aggregate.Status);
                var transition = RecordTransition(aggregate, act);
                var saveResult = await _repository.SaveAsync(aggregate, cancellationToken);

                return await saveResult.MatchAsync<Either<EncinaError, Guid>>(
                    RightAsync: async _ =>
                    {
                        _logger.ConsentGrantOnExistingRecorded(purpose, transition.ToString(), appliedToState);
                        RecordGrantMetric(transition, appliedToState);
                        return await CompleteSavedChangeAsync("GrantConsent", consentId, aggregate, consentId);
                    },
                    Left: error => error);
            },
            Left: error => error);
    }

    /// <summary>
    /// Raises the event of the transition the consent's status calls for. Every status a stored
    /// consent can have maps to one transition; RequiresReconsent was checked for the current
    /// version by the caller.
    /// </summary>
    // crap-exempt: single-question switch — which transition records a grant on a consent in this status.
    private static GrantTransition RecordTransition(ConsentAggregate aggregate, GrantAct act)
    {
        switch (aggregate.Status)
        {
            case ConsentStatus.Active:
                aggregate.RenewByGrant(
                    act.ConsentVersionId, act.Source, act.IpAddress, act.ProofOfConsent,
                    act.Metadata, act.ExpiresAtUtc, act.GrantedBy, act.OccurredAtUtc);
                return GrantTransition.Renewal;

            case ConsentStatus.RequiresReconsent:
                aggregate.ProvideReconsent(
                    act.ConsentVersionId, act.Source, act.IpAddress, act.ProofOfConsent,
                    act.Metadata, act.ExpiresAtUtc, act.GrantedBy, act.OccurredAtUtc);
                return GrantTransition.Reconsent;

            default:
                aggregate.Regrant(
                    act.ConsentVersionId, act.Source, act.IpAddress, act.ProofOfConsent,
                    act.Metadata, act.ExpiresAtUtc, act.GrantedBy, act.OccurredAtUtc);
                return GrantTransition.Regrant;
        }
    }

    /// <summary>
    /// Counts a transition that changed the state; a late act kept only in the history is not
    /// counted as a renewal, regrant or reconsent.
    /// </summary>
    private static void RecordGrantMetric(GrantTransition transition, bool appliedToState)
    {
        if (appliedToState)
        {
            CounterFor(transition).Add(1);
        }
    }

    // crap-exempt: single-question switch — which counter measures this transition.
    private static System.Diagnostics.Metrics.Counter<long> CounterFor(GrantTransition transition) =>
        transition switch
        {
            GrantTransition.Renewal => ConsentDiagnostics.ConsentRenewedTotal,
            GrantTransition.Reconsent => ConsentDiagnostics.ConsentReconsentTotal,
            _ => ConsentDiagnostics.ConsentGrantedTotal
        };


    /// <summary>
    /// Whether a repository error carries the given error code.
    /// </summary>
    private static bool HasCode(EncinaError error, string expectedCode) =>
        error.GetCode().Match(
            Some: code => string.Equals(code, expectedCode, StringComparison.Ordinal),
            None: () => false);

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> WithdrawConsentAsync(
        Guid consentId,
        string withdrawnBy,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        // The actor is frequently the data subject itself for a self-service withdrawal, so it is
        // never logged; correlate via consent id only (#1314).
        _logger.LogDebug("Withdrawing consent '{ConsentId}'", consentId);

        if (!TryResolveTenantScope("WithdrawConsent", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            var loadResult = await _repository.LoadAsync(consentId, cancellationToken);

            return await loadResult.MatchAsync<Either<EncinaError, Unit>>(
                RightAsync: async aggregate =>
                {
                    // A consent loaded by id that belongs to a different tenant is reported as
                    // not found, never mutated (#1315).
                    if (!TenantsMatch(aggregate.TenantId, tenantId))
                    {
                        return ConsentErrors.ConsentNotFound(consentId);
                    }

                    var occurredAtUtc = _timeProvider.GetUtcNow();
                    var applied = ApplyCommand("WithdrawConsent", "Withdrawn",
                        () => aggregate.Withdraw(withdrawnBy, reason, occurredAtUtc));
                    if (applied.IsLeft)
                    {
                        return applied;
                    }

                    var saveResult = await _repository.SaveAsync(aggregate, cancellationToken);

                    return await saveResult.MatchAsync<Either<EncinaError, Unit>>(
                        RightAsync: async _ =>
                        {
                            _logger.ConsentWithdrawnService();
                            ConsentDiagnostics.ConsentWithdrawnTotal.Add(1);
                            return await CompleteSavedChangeAsync("WithdrawConsent", consentId, aggregate, Unit.Default);
                        },
                        Left: error => error);
                },
                Left: _ => ConsentErrors.ConsentNotFound(consentId));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ConsentServiceError("WithdrawConsent", ex.ForLogging());
            return ConsentErrors.ServiceError("WithdrawConsent", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> RenewConsentAsync(
        Guid consentId,
        string consentVersionId,
        string renewedBy,
        DateTimeOffset? newExpiresAtUtc = null,
        string? source = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Renewing consent '{ConsentId}' with version '{VersionId}'", consentId, consentVersionId);

        if (!TryResolveTenantScope("RenewConsent", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            var loadResult = await _repository.LoadAsync(consentId, cancellationToken);

            return await loadResult.MatchAsync<Either<EncinaError, Unit>>(
                RightAsync: async aggregate =>
                {
                    // A consent loaded by id that belongs to a different tenant is reported as
                    // not found, never mutated (#1315).
                    if (!TenantsMatch(aggregate.TenantId, tenantId))
                    {
                        return ConsentErrors.ConsentNotFound(consentId);
                    }

                    var occurredAtUtc = _timeProvider.GetUtcNow();
                    var applied = ApplyCommand("RenewConsent", "Active",
                        () => aggregate.Renew(consentVersionId, newExpiresAtUtc, renewedBy, source, occurredAtUtc));
                    if (applied.IsLeft)
                    {
                        return applied;
                    }

                    var saveResult = await _repository.SaveAsync(aggregate, cancellationToken);

                    return await saveResult.MatchAsync<Either<EncinaError, Unit>>(
                        RightAsync: async _ =>
                        {
                            _logger.ConsentRenewedService(consentVersionId);
                            ConsentDiagnostics.ConsentRenewedTotal.Add(1);
                            return await CompleteSavedChangeAsync("RenewConsent", consentId, aggregate, Unit.Default);
                        },
                        Left: error => error);
                },
                Left: _ => ConsentErrors.ConsentNotFound(consentId));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ConsentServiceError("RenewConsent", ex.ForLogging());
            return ConsentErrors.ServiceError("RenewConsent", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> ProvideReconsentAsync(
        Guid consentId,
        string newConsentVersionId,
        string source,
        string grantedBy,
        string? ipAddress = null,
        string? proofOfConsent = null,
        IReadOnlyDictionary<string, object?>? metadata = null,
        DateTimeOffset? expiresAtUtc = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Providing reconsent for '{ConsentId}' with version '{VersionId}'", consentId, newConsentVersionId);

        if (!TryResolveTenantScope("ProvideReconsent", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            var loadResult = await _repository.LoadAsync(consentId, cancellationToken);

            return await loadResult.MatchAsync<Either<EncinaError, Unit>>(
                RightAsync: async aggregate =>
                {
                    // A consent loaded by id that belongs to a different tenant is reported as
                    // not found, never mutated (#1315).
                    if (!TenantsMatch(aggregate.TenantId, tenantId))
                    {
                        return ConsentErrors.ConsentNotFound(consentId);
                    }

                    var occurredAtUtc = _timeProvider.GetUtcNow();
                    var effectiveMetadata = metadata ?? new Dictionary<string, object?>();

                    var applied = ApplyCommand("ProvideReconsent", "Active",
                        () => aggregate.ProvideReconsent(
                            newConsentVersionId, source, ipAddress, proofOfConsent,
                            effectiveMetadata, expiresAtUtc, grantedBy, occurredAtUtc));
                    if (applied.IsLeft)
                    {
                        return applied;
                    }

                    var saveResult = await _repository.SaveAsync(aggregate, cancellationToken);

                    return await saveResult.MatchAsync<Either<EncinaError, Unit>>(
                        RightAsync: async _ =>
                        {
                            _logger.ReconsentProvidedService(newConsentVersionId);
                            ConsentDiagnostics.ConsentReconsentTotal.Add(1);
                            return await CompleteSavedChangeAsync("ProvideReconsent", consentId, aggregate, Unit.Default);
                        },
                        Left: error => error);
                },
                Left: _ => ConsentErrors.ConsentNotFound(consentId));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ConsentServiceError("ProvideReconsent", ex.ForLogging());
            return ConsentErrors.ServiceError("ProvideReconsent", ex);
        }
    }

    // ========================================================================
    // Query operations
    // ========================================================================

    /// <summary>
    /// Resolves the ambient tenant for a query, failing closed when tenant isolation is required
    /// (<see cref="ConsentOptions.RequireTenantContext"/>) and no tenant is present (#1315,
    /// SPEC-002 DEC-006).
    /// </summary>
    private bool TryResolveTenantScope(string operation, out string? tenantId, out EncinaError? error)
    {
        tenantId = CurrentTenantId;

        if (string.IsNullOrEmpty(tenantId) && IsTenantContextRequired)
        {
            _logger.ConsentTenantContextMissing(operation);
            error = ConsentErrors.TenantRequired(operation);
            return false;
        }

        error = null;
        return true;
    }

    /// <summary>
    /// Resolves the tenant a write should be recorded under, combining an optional explicit
    /// <paramref name="explicitTenantId"/> with the ambient tenant (#1315): defaults to the
    /// ambient tenant when the caller does not pass one explicitly, so a write made under an
    /// ambient tenant is never orphaned outside every tenant-scoped read; fails closed when
    /// tenant isolation is required and neither is present; and rejects an explicit tenant that
    /// does not match the ambient one, so a request scoped to one tenant can never write into
    /// another tenant's data.
    /// </summary>
    private bool TryResolveWriteTenantScope(
        string operation, string? explicitTenantId, out string? tenantId, out EncinaError? error)
    {
        var ambientTenantId = CurrentTenantId;

        if (explicitTenantId is not null
            && !string.IsNullOrEmpty(ambientTenantId)
            && !TenantsMatch(explicitTenantId, ambientTenantId))
        {
            _logger.ConsentTenantContextMissing(operation);
            tenantId = null;
            error = ConsentErrors.TenantRequired(operation);
            return false;
        }

        tenantId = explicitTenantId ?? ambientTenantId;

        if (string.IsNullOrEmpty(tenantId) && IsTenantContextRequired)
        {
            _logger.ConsentTenantContextMissing(operation);
            error = ConsentErrors.TenantRequired(operation);
            return false;
        }

        error = null;
        return true;
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, ConsentReadModel>> GetConsentAsync(
        Guid consentId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting consent '{ConsentId}'", consentId);

        if (!TryResolveTenantScope("GetConsent", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        var cacheKey = $"consent:{consentId}";

        try
        {
            var cached = await _cache.GetAsync<ConsentReadModel>(cacheKey, cancellationToken);
            // A tenant-mismatched cache entry is treated as a miss and re-fetched from the
            // read model, which applies the tenant filter below (#1315).
            if (cached is not null && TenantsMatch(cached.TenantId, tenantId))
            {
                _logger.ConsentCacheHit(cacheKey, "Consent");
                return cached;
            }

            var result = await _readModelRepository.GetByIdAsync(consentId, cancellationToken);

            return await result.MatchAsync<Either<EncinaError, ConsentReadModel>>(
                RightAsync: async readModel =>
                {
                    // A consent read by id that belongs to a different tenant is reported as
                    // not found, never returned (#1315).
                    if (!TenantsMatch(readModel.TenantId, tenantId))
                    {
                        return ConsentErrors.ConsentNotFound(consentId);
                    }

                    await _cache.SetAsync(cacheKey, readModel, TimeSpan.FromMinutes(5), cancellationToken);
                    return readModel;
                },
                Left: _ => ConsentErrors.ConsentNotFound(consentId));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ConsentServiceError("GetConsent", ex.ForLogging());
            return ConsentErrors.ServiceError("GetConsent", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Option<ConsentReadModel>>> GetConsentBySubjectAndPurposeAsync(
        string dataSubjectId,
        string purpose,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting consent for purpose '{Purpose}'", purpose);

        if (!TryResolveTenantScope("GetConsentBySubjectAndPurpose", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        // The cache key is scoped by tenant so a cached read model from one tenant is never
        // served to another (#1315).
        var cacheKey = $"consent:tenant:{TenantCacheSegment(tenantId)}:subject:{dataSubjectId}:purpose:{purpose}";

        try
        {
            var cached = await _cache.GetAsync<ConsentReadModel>(cacheKey, cancellationToken);
            // Re-checked defensively even though the cache key already encodes the tenant, so a
            // hit can never surface a different tenant's record (#1315).
            if (cached is not null && TenantsMatch(cached.TenantId, tenantId))
            {
                _logger.ConsentCacheHit("consent:subject:purpose", "Consent");
                return Option<ConsentReadModel>.Some(cached);
            }

            var result = await _readModelRepository.QueryAsync(
                q => q.Where(c => c.DataSubjectId == dataSubjectId && c.Purpose == purpose && c.TenantId == tenantId),
                cancellationToken);

            return await result.MatchAsync<Either<EncinaError, Option<ConsentReadModel>>>(
                RightAsync: async readModels =>
                {
                    if (readModels.Count > 0)
                    {
                        var match = readModels[0];
                        await _cache.SetAsync(cacheKey, match, TimeSpan.FromMinutes(5), cancellationToken);
                        return Option<ConsentReadModel>.Some(match);
                    }

                    return Option<ConsentReadModel>.None;
                },
                Left: error => error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ConsentServiceError("GetConsentBySubjectAndPurpose", ex.ForLogging());
            return ConsentErrors.ServiceError("GetConsentBySubjectAndPurpose", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, IReadOnlyList<ConsentReadModel>>> GetAllConsentsAsync(
        string dataSubjectId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting all consents for subject.");

        if (!TryResolveTenantScope("GetAllConsents", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            return await _readModelRepository.QueryAsync(
                q => q.Where(c => c.DataSubjectId == dataSubjectId && c.TenantId == tenantId),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ConsentServiceError("GetAllConsents", ex.ForLogging());
            return ConsentErrors.ServiceError("GetAllConsents", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, bool>> HasValidConsentAsync(
        string dataSubjectId,
        string purpose,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Checking valid consent for purpose '{Purpose}'", purpose);

        if (!TryResolveTenantScope("HasValidConsent", out var tenantId, out var tenantError))
        {
            return (EncinaError)tenantError!;
        }

        try
        {
            var now = _timeProvider.GetUtcNow();

            var result = await _readModelRepository.QueryAsync(
                q => q.Where(c =>
                    c.DataSubjectId == dataSubjectId
                    && c.Purpose == purpose
                    && c.TenantId == tenantId
                    && c.Status == ConsentStatus.Active),
                cancellationToken);

            return result.Match<Either<EncinaError, bool>>(
                Right: readModels =>
                {
                    if (readModels.Count == 0)
                    {
                        return false;
                    }

                    var match = readModels[0];

                    // Check runtime expiration
                    if (match.ExpiresAtUtc.HasValue && now >= match.ExpiresAtUtc.Value)
                    {
                        return false;
                    }

                    return true;
                },
                Left: error => error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.ConsentServiceError("HasValidConsent", ex.ForLogging());
            return ConsentErrors.ServiceError("HasValidConsent", ex);
        }
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, IReadOnlyList<object>>> GetConsentHistoryAsync(
        Guid consentId,
        CancellationToken cancellationToken = default)
    {
        // Event history retrieval requires direct Marten event stream access,
        // which is not available through the generic IAggregateRepository.
        // This will be implemented when Marten-specific integration is configured (Phase 4+).
        _logger.LogDebug("Event history requested for consent '{ConsentId}' (not yet available)", consentId);
        return ValueTask.FromResult<Either<EncinaError, IReadOnlyList<object>>>(
            ConsentErrors.EventHistoryUnavailable(consentId));
    }

    // ========================================================================
    // Private helpers
    // ========================================================================

    /// <summary>
    /// Runs one aggregate command and nothing else, so that only a command the aggregate rejects is
    /// reported as an invalid state transition. Load, save and follow-up failures stay outside this
    /// catch, even when they are thrown as <see cref="InvalidOperationException"/> (#4774).
    /// </summary>
    private Either<EncinaError, Unit> ApplyCommand(string operation, string targetState, Action command)
    {
        try
        {
            command();
            return Unit.Default;
        }
        catch (InvalidOperationException ex)
        {
            _logger.ConsentInvalidStateTransition(operation, ex.ForLogging());
            return ConsentErrors.InvalidStateTransition("current", targetState);
        }
    }

    /// <summary>
    /// Removes the cached read models of a consent after a saved change and waits for the cache,
    /// so the change is reported only once the next read can no longer be answered from the old
    /// entry (#4953). Both entries are attempted; a failed removal is logged and returned as
    /// <see cref="ConsentErrors.CacheInvalidationFailed"/>, never discarded.
    /// </summary>
    private async Task<Either<EncinaError, Unit>> InvalidateCacheAsync(
        string operation, Guid consentId, ConsentAggregate aggregate)
    {
        var subjectPurposeKey =
            $"consent:tenant:{TenantCacheSegment(aggregate.TenantId)}:subject:{aggregate.DataSubjectId}:purpose:{aggregate.Purpose}";

        // The change is already saved, so the caller's cancellation does not skip the invalidation.
        var byIdRemoved = await TryRemoveCacheEntryAsync(operation, $"consent:{consentId}", "ById");
        var bySubjectRemoved = await TryRemoveCacheEntryAsync(operation, subjectPurposeKey, "BySubjectAndPurpose");

        return byIdRemoved && bySubjectRemoved
            ? Unit.Default
            : ConsentErrors.CacheInvalidationFailed(operation, consentId);
    }

    /// <summary>
    /// Removes one cache entry, logging a failure by entry kind (never the key, which can carry the
    /// data subject id, nor the exception message).
    /// </summary>
    private async Task<bool> TryRemoveCacheEntryAsync(string operation, string cacheKey, string entry)
    {
        try
        {
            await _cache.RemoveAsync(cacheKey, CancellationToken.None);
            return true;
        }
        catch (Exception ex)
        {
            // Any failure, including a cache-side timeout surfacing as a cancellation, leaves the
            // entry in place and is reported.
            _logger.ConsentCacheInvalidationFailed(operation, entry, ex.ForLogging());
            return false;
        }
    }

    /// <summary>
    /// Completes a saved consent change: the cached read models are invalidated before the result
    /// is returned (#4953).
    /// </summary>
    private async Task<Either<EncinaError, T>> CompleteSavedChangeAsync<T>(
        string operation, Guid consentId, ConsentAggregate aggregate, T result)
    {
        var invalidation = await InvalidateCacheAsync(operation, consentId, aggregate);
        return invalidation.Map(_ => result);
    }

    /// <summary>
    /// Normalizes a tenant id for use in a cache key segment: the literal <c>"-"</c> when no
    /// tenant is present (whether <c>null</c> or empty), so cache keys are stable regardless of
    /// how the absence of a tenant is represented (#1315).
    /// </summary>
    private static string TenantCacheSegment(string? tenantId) =>
        string.IsNullOrEmpty(tenantId) ? "-" : tenantId;

    /// <summary>
    /// Compares two tenant ids treating <c>null</c> and empty string as the same "no tenant"
    /// value, so a read model whose tenant was never populated is not spuriously rejected against
    /// an ambient ("no tenant") context represented differently (#1315).
    /// </summary>
    private static bool TenantsMatch(string? left, string? right) =>
        string.Equals(TenantCacheSegment(left), TenantCacheSegment(right), StringComparison.Ordinal);
}
