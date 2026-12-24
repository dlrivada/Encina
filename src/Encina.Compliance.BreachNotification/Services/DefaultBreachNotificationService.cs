using Encina.Compliance.BreachNotification.Abstractions;
using Encina.Compliance.BreachNotification.Aggregates;
using Encina.Compliance.BreachNotification.Diagnostics;
using Encina.Compliance.BreachNotification.Model;
using Encina.Compliance.BreachNotification.ReadModels;
using Encina.Diagnostics;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Compliance.BreachNotification.Services;

/// <summary>
/// Default implementation of <see cref="IBreachNotificationService"/> that manages breach
/// notification lifecycle operations via event-sourced aggregates.
/// </summary>
/// <remarks>
/// <para>
/// Wraps <see cref="IAggregateRepository{TAggregate}"/> for <see cref="BreachAggregate"/> and
/// <see cref="IReadModelRepository{TReadModel}"/> for <see cref="BreachReadModel"/> to provide
/// a clean CQRS API for managing breaches. All write operations go through the aggregate
/// (command side), while read operations use the projected read model (query side).
/// </para>
/// <para>
/// The service no longer caches the breach read model, so a failed cache removal can no longer
/// serve a stale state. The read model can still lag behind the event stream when its projection
/// fails after the commit (issue #2153).
/// </para>
/// <para>
/// A new breach takes the tenant of the ambient request context. An explicit tenant that
/// contradicts it is refused, and a breach with no tenant at all is still recorded.
/// </para>
/// </remarks>
internal sealed class DefaultBreachNotificationService : IBreachNotificationService
{
    private readonly IAggregateRepository<BreachAggregate> _repository;
    private readonly IReadModelRepository<BreachReadModel> _readModelRepository;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DefaultBreachNotificationService> _logger;
    private readonly BreachTenantScope _tenantScope;

    /// <summary>
    /// Initializes a new instance of <see cref="DefaultBreachNotificationService"/>.
    /// </summary>
    /// <param name="repository">The aggregate repository for breach aggregates.</param>
    /// <param name="readModelRepository">The read model repository for breach projections.</param>
    /// <param name="options">The module options.</param>
    /// <param name="timeProvider">The time provider for UTC timestamps.</param>
    /// <param name="requestContextAccessor">The accessor of the ambient request context, the source of the tenant.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="tenantProvider">
    /// The tenant provider of <c>Encina.Tenancy</c>, or <c>null</c>; its presence marks a multi-tenant
    /// application for <see cref="BreachNotificationOptions.RequireTenantContext"/> auto-detection.
    /// </param>
    public DefaultBreachNotificationService(
        IAggregateRepository<BreachAggregate> repository,
        IReadModelRepository<BreachReadModel> readModelRepository,
        IOptions<BreachNotificationOptions> options,
        TimeProvider timeProvider,
        IRequestContextAccessor requestContextAccessor,
        ILogger<DefaultBreachNotificationService> logger,
        ITenantProvider? tenantProvider = null)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(readModelRepository);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(requestContextAccessor);
        ArgumentNullException.ThrowIfNull(logger);

        _repository = repository;
        _readModelRepository = readModelRepository;
        _timeProvider = timeProvider;
        _logger = logger;
        _tenantScope = new BreachTenantScope(
            requestContextAccessor, options.Value, tenantProvider is not null, logger);
    }

    // ========================================================================
    // Command operations
    // ========================================================================

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Guid>> RecordBreachAsync(
        string nature,
        BreachSeverity severity,
        string detectedByRule,
        int estimatedAffectedSubjects,
        string description,
        string? detectedByUserId = null,
        string? tenantId = null,
        string? moduleId = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug(
            "Recording breach. Nature='{Nature}', Severity={Severity}, DetectedByRule='{Rule}'",
            nature, severity, detectedByRule);

        try
        {
            if (!_tenantScope.TryResolveWrite("RecordBreach", tenantId, out var resolvedTenantId, out var tenantError))
            {
                return tenantError!;
            }

            var id = Guid.NewGuid();
            var detectedAtUtc = _timeProvider.GetUtcNow();

            var aggregate = BreachAggregate.Detect(
                id, nature, severity, detectedByRule,
                estimatedAffectedSubjects, description,
                detectedByUserId, detectedAtUtc,
                resolvedTenantId, moduleId);

            var result = await _repository.CreateAsync(aggregate, cancellationToken);

            return result.Match<Either<EncinaError, Guid>>(
                Right: _ =>
                {
                    _logger.BreachRecorded(id.ToString(), severity.ToString(), nature);
                    BreachNotificationDiagnostics.BreachesDetectedTotal.Add(1);
                    if (_tenantScope.IsRequiredTenantMissing(resolvedTenantId))
                    {
                        _logger.BreachRecordedWithoutTenant(id.ToString());
                    }

                    return id;
                },
                Left: error => error);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.BreachServiceError("RecordBreach", ex.ForLogging());
            return BreachNotificationErrors.ServiceError("RecordBreach", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> AssessBreachAsync(
        Guid breachId,
        BreachSeverity updatedSeverity,
        int updatedAffectedSubjects,
        string assessmentSummary,
        string assessedByUserId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Assessing breach '{BreachId}'", breachId);

        try
        {
            var loadResult = await _repository.LoadAsync(breachId, cancellationToken);

            return await loadResult.MatchAsync<Either<EncinaError, Unit>>(
                RightAsync: async aggregate =>
                {
                    var assessedAtUtc = _timeProvider.GetUtcNow();
                    var applied = ApplyCommand(breachId, "AssessBreach",
                        () => aggregate.Assess(updatedSeverity, updatedAffectedSubjects, assessmentSummary, assessedByUserId, assessedAtUtc));
                    if (applied.IsLeft)
                    {
                        return applied;
                    }

                    var saveResult = await _repository.SaveAsync(aggregate, cancellationToken);

                    return saveResult.Match<Either<EncinaError, Unit>>(
                        Right: _ =>
                        {
                            _logger.BreachAssessedService(breachId.ToString(), updatedSeverity.ToString());
                            BreachNotificationDiagnostics.BreachesAssessedTotal.Add(1);
                            return Unit.Default;
                        },
                        Left: error => error);
                },
                Left: _ => BreachNotificationErrors.NotFound(breachId.ToString()));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.BreachServiceError("AssessBreach", ex.ForLogging());
            return BreachNotificationErrors.ServiceError("AssessBreach", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> ReportToDPAAsync(
        Guid breachId,
        string authorityName,
        string authorityContactInfo,
        string reportSummary,
        string reportedByUserId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Reporting breach '{BreachId}' to DPA '{Authority}'", breachId, authorityName);

        try
        {
            var loadResult = await _repository.LoadAsync(breachId, cancellationToken);

            return await loadResult.MatchAsync<Either<EncinaError, Unit>>(
                RightAsync: async aggregate =>
                {
                    var reportedAtUtc = _timeProvider.GetUtcNow();
                    var applied = ApplyCommand(breachId, "ReportToDPA",
                        () => aggregate.ReportToDPA(authorityName, authorityContactInfo, reportSummary, reportedByUserId, reportedAtUtc));
                    if (applied.IsLeft)
                    {
                        return applied;
                    }

                    var saveResult = await _repository.SaveAsync(aggregate, cancellationToken);

                    return saveResult.Match<Either<EncinaError, Unit>>(
                        Right: _ =>
                        {
                            _logger.BreachReportedToDPAService(breachId.ToString(), authorityName);
                            BreachNotificationDiagnostics.AuthorityNotificationsTotal.Add(1);
                            return Unit.Default;
                        },
                        Left: error => error);
                },
                Left: _ => BreachNotificationErrors.NotFound(breachId.ToString()));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.BreachServiceError("ReportToDPA", ex.ForLogging());
            return BreachNotificationErrors.ServiceError("ReportToDPA", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> NotifySubjectsAsync(
        Guid breachId,
        int subjectCount,
        string communicationMethod,
        SubjectNotificationExemption exemption,
        string notifiedByUserId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Notifying subjects for breach '{BreachId}', count={SubjectCount}", breachId, subjectCount);

        try
        {
            var loadResult = await _repository.LoadAsync(breachId, cancellationToken);

            return await loadResult.MatchAsync<Either<EncinaError, Unit>>(
                RightAsync: async aggregate =>
                {
                    var notifiedAtUtc = _timeProvider.GetUtcNow();
                    var applied = ApplyCommand(breachId, "NotifySubjects",
                        () => aggregate.NotifySubjects(subjectCount, communicationMethod, exemption, notifiedByUserId, notifiedAtUtc));
                    if (applied.IsLeft)
                    {
                        return applied;
                    }

                    var saveResult = await _repository.SaveAsync(aggregate, cancellationToken);

                    return saveResult.Match<Either<EncinaError, Unit>>(
                        Right: _ =>
                        {
                            _logger.BreachSubjectsNotifiedService(breachId.ToString(), subjectCount);
                            BreachNotificationDiagnostics.SubjectNotificationsTotal.Add(1);
                            return Unit.Default;
                        },
                        Left: error => error);
                },
                Left: _ => BreachNotificationErrors.NotFound(breachId.ToString()));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.BreachServiceError("NotifySubjects", ex.ForLogging());
            return BreachNotificationErrors.ServiceError("NotifySubjects", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> AddPhasedReportAsync(
        Guid breachId,
        string reportContent,
        string submittedByUserId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Adding phased report to breach '{BreachId}'", breachId);

        try
        {
            var loadResult = await _repository.LoadAsync(breachId, cancellationToken);

            return await loadResult.MatchAsync<Either<EncinaError, Unit>>(
                RightAsync: async aggregate =>
                {
                    var submittedAtUtc = _timeProvider.GetUtcNow();
                    var applied = ApplyCommand(breachId, "AddPhasedReport",
                        () => aggregate.AddPhasedReport(reportContent, submittedByUserId, submittedAtUtc));
                    if (applied.IsLeft)
                    {
                        return applied;
                    }

                    var saveResult = await _repository.SaveAsync(aggregate, cancellationToken);

                    return saveResult.Match<Either<EncinaError, Unit>>(
                        Right: _ =>
                        {
                            _logger.BreachPhasedReportAddedService(breachId.ToString());
                            BreachNotificationDiagnostics.PhasedReportsTotal.Add(1);
                            return Unit.Default;
                        },
                        Left: error => error);
                },
                Left: _ => BreachNotificationErrors.NotFound(breachId.ToString()));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.BreachServiceError("AddPhasedReport", ex.ForLogging());
            return BreachNotificationErrors.ServiceError("AddPhasedReport", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> ContainBreachAsync(
        Guid breachId,
        string containmentMeasures,
        string containedByUserId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Containing breach '{BreachId}'", breachId);

        try
        {
            var loadResult = await _repository.LoadAsync(breachId, cancellationToken);

            return await loadResult.MatchAsync<Either<EncinaError, Unit>>(
                RightAsync: async aggregate =>
                {
                    var containedAtUtc = _timeProvider.GetUtcNow();
                    var applied = ApplyCommand(breachId, "ContainBreach",
                        () => aggregate.Contain(containmentMeasures, containedByUserId, containedAtUtc));
                    if (applied.IsLeft)
                    {
                        return applied;
                    }

                    var saveResult = await _repository.SaveAsync(aggregate, cancellationToken);

                    return saveResult.Match<Either<EncinaError, Unit>>(
                        Right: _ =>
                        {
                            _logger.BreachContainedService(breachId.ToString());
                            BreachNotificationDiagnostics.BreachesResolvedTotal.Add(1);
                            return Unit.Default;
                        },
                        Left: error => error);
                },
                Left: _ => BreachNotificationErrors.NotFound(breachId.ToString()));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.BreachServiceError("ContainBreach", ex.ForLogging());
            return BreachNotificationErrors.ServiceError("ContainBreach", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> CloseBreachAsync(
        Guid breachId,
        string resolutionSummary,
        string closedByUserId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Closing breach '{BreachId}'", breachId);

        try
        {
            var loadResult = await _repository.LoadAsync(breachId, cancellationToken);

            return await loadResult.MatchAsync<Either<EncinaError, Unit>>(
                RightAsync: async aggregate =>
                {
                    var closedAtUtc = _timeProvider.GetUtcNow();
                    var applied = ApplyCommand(breachId, "CloseBreach",
                        () => aggregate.Close(resolutionSummary, closedByUserId, closedAtUtc));
                    if (applied.IsLeft)
                    {
                        return applied;
                    }

                    var saveResult = await _repository.SaveAsync(aggregate, cancellationToken);

                    return saveResult.Match<Either<EncinaError, Unit>>(
                        Right: _ =>
                        {
                            _logger.BreachClosedService(breachId.ToString());
                            BreachNotificationDiagnostics.BreachesClosedTotal.Add(1);
                            return Unit.Default;
                        },
                        Left: error => error);
                },
                Left: _ => BreachNotificationErrors.NotFound(breachId.ToString()));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.BreachServiceError("CloseBreach", ex.ForLogging());
            return BreachNotificationErrors.ServiceError("CloseBreach", ex);
        }
    }

    // ========================================================================
    // Query operations
    // ========================================================================

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, BreachReadModel>> GetBreachAsync(
        Guid breachId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting breach '{BreachId}'", breachId);

        try
        {
            var result = await _readModelRepository.GetByIdAsync(breachId, cancellationToken);

            return result.Match<Either<EncinaError, BreachReadModel>>(
                Right: readModel => readModel,
                Left: _ => BreachNotificationErrors.NotFound(breachId.ToString()));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.BreachServiceError("GetBreach", ex.ForLogging());
            return BreachNotificationErrors.ServiceError("GetBreach", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, IReadOnlyList<BreachReadModel>>> GetBreachesByStatusAsync(
        BreachStatus status,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting breaches by status '{Status}'", status);

        try
        {
            return await _readModelRepository.QueryAsync(
                q => q.Where(b => b.Status == status),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.BreachServiceError("GetBreachesByStatus", ex.ForLogging());
            return BreachNotificationErrors.ServiceError("GetBreachesByStatus", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, IReadOnlyList<BreachReadModel>>> GetBreachesByTenantAsync(
        string tenantId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting breaches for tenant '{TenantId}'", tenantId);

        try
        {
            return await _readModelRepository.QueryAsync(
                q => q.Where(b => b.TenantId == tenantId),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.BreachServiceError("GetBreachesByTenant", ex.ForLogging());
            return BreachNotificationErrors.ServiceError("GetBreachesByTenant", ex);
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, IReadOnlyList<BreachReadModel>>> GetApproachingDeadlineBreachesAsync(
        CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting breaches approaching deadline");

        try
        {
            var now = _timeProvider.GetUtcNow();
            var deadlineWindow = now.AddHours(24);

            return await _readModelRepository.QueryAsync(
                q => q.Where(b =>
                    b.ReportedToDPAAtUtc == null
                    && b.Status != BreachStatus.Closed
                    && b.DeadlineUtc <= deadlineWindow),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.BreachServiceError("GetApproachingDeadlineBreaches", ex.ForLogging());
            return BreachNotificationErrors.ServiceError("GetApproachingDeadlineBreaches", ex);
        }
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, IReadOnlyList<object>>> GetBreachHistoryAsync(
        Guid breachId,
        CancellationToken cancellationToken = default)
    {
        // Event history retrieval requires direct Marten event stream access,
        // which is not available through the generic IAggregateRepository.
        // This will be implemented when Marten-specific integration is configured (Phase 4+).
        _logger.LogDebug("Event history requested for breach '{BreachId}' (not yet available)", breachId);
        return ValueTask.FromResult<Either<EncinaError, IReadOnlyList<object>>>(
            BreachNotificationErrors.EventHistoryUnavailable(breachId));
    }

    // ========================================================================
    // Private helpers
    // ========================================================================

    /// <summary>
    /// Runs one aggregate command and nothing else, so that only a command the aggregate rejects is
    /// reported as an invalid state transition. Load, save and follow-up failures stay outside this
    /// catch, even when they are thrown as <see cref="InvalidOperationException"/> (#4774).
    /// </summary>
    private Either<EncinaError, Unit> ApplyCommand(Guid breachId, string operation, Action command)
    {
        try
        {
            command();
            return Unit.Default;
        }
        catch (InvalidOperationException ex)
        {
            _logger.BreachInvalidStateTransition(breachId.ToString(), operation, ex.ForLogging());
            return BreachNotificationErrors.InvalidStateTransition(breachId, operation);
        }
    }
}
