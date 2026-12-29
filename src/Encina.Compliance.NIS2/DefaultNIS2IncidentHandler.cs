using System.Diagnostics;

using Encina.Compliance.BreachNotification.Abstractions;
using Encina.Compliance.BreachNotification.Model;
using Encina.Compliance.NIS2.Abstractions;
using Encina.Compliance.NIS2.Diagnostics;
using Encina.Compliance.NIS2.Model;
using Encina.Diagnostics;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using static LanguageExt.Prelude;

namespace Encina.Compliance.NIS2;

/// <summary>
/// Default implementation of <see cref="INIS2IncidentHandler"/> providing stateless
/// timeline validation for NIS2 incident notification obligations (Art. 23).
/// </summary>
/// <remarks>
/// <para>
/// Records OpenTelemetry metrics for incident reports, deadline checks, and notification phases.
/// </para>
/// <para>
/// Every incident report is forwarded to <see cref="IBreachNotificationService"/> from
/// <c>Encina.Compliance.BreachNotification</c>, which NIS2 requires (ADR-050), for persistent
/// event-sourced lifecycle tracking. This bridges NIS2 Art. 23 incident notification with GDPR
/// Art. 33 breach notification. A report succeeds only when the breach service reports that it
/// recorded the breach; that does not prove the breach is in the read model that the deadline
/// queries use (#2162, #5411).
/// </para>
/// <para>
/// The breach write is not retried and does not go through the <c>nis2-external</c> resilience
/// pipeline: each call creates a new breach, so a retry would record duplicates. It is bounded by
/// <see cref="NIS2Options.ExternalCallTimeout"/>.
/// </para>
/// </remarks>
internal sealed class DefaultNIS2IncidentHandler : INIS2IncidentHandler
{
    private readonly IOptions<NIS2Options> _options;
    private readonly TimeProvider _timeProvider;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DefaultNIS2IncidentHandler> _logger;

    public DefaultNIS2IncidentHandler(
        IOptions<NIS2Options> options,
        TimeProvider timeProvider,
        IServiceProvider serviceProvider,
        ILogger<DefaultNIS2IncidentHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _options = options;
        _timeProvider = timeProvider;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> ReportIncidentAsync(
        NIS2Incident incident,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(incident);

        var incidentIdStr = incident.Id.ToString();
        var severityName = incident.Severity.ToString();

        using var activity = NIS2Diagnostics.StartIncidentReport(incidentIdStr, severityName);

        try
        {
            WarnIfEarlyWarningOverdue(incident, incidentIdStr);

            // Forward to BreachNotificationService for persistent event-sourced tracking:
            // bridges NIS2 Art. 23 with GDPR Art. 33. A failure fails the report.
            var forwarded = await ForwardToBreachNotificationAsync(incident, cancellationToken).ConfigureAwait(false);

            return forwarded.Match<Either<EncinaError, Unit>>(
                Right: _ =>
                {
                    RecordOutcomeMetric(severityName, "reported");
                    _logger.IncidentReported(incidentIdStr, severityName, incident.IsSignificant);
                    NIS2Diagnostics.RecordCompleted(activity);
                    return Unit.Default;
                },
                Left: error =>
                {
                    RecordOutcomeMetric(severityName, "error");
                    NIS2Diagnostics.RecordFailed(activity, error.GetCode().IfNone("encina.unknown"));
                    return error;
                });
        }
        catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
        {
            // Caller cancellation propagates, but the breach may already be stored: leave a trace.
            _logger.IncidentReportCancelled(incidentIdStr, ex.ForLogging());
            RecordOutcomeMetric(severityName, "cancelled");
            activity?.SetTag(NIS2Diagnostics.TagOutcome, "cancelled");
            activity?.SetStatus(ActivityStatusCode.Error, "cancelled");
            throw;
        }
        catch (Exception ex)
        {
            // An OperationCanceledException here without caller cancellation is the forwarding timeout.
            _logger.IncidentHandlingError(incidentIdStr, ex.ForLogging());
            NIS2Diagnostics.RecordFailed(activity, NIS2Errors.IncidentReportFailedCode);
            RecordOutcomeMetric(severityName, "error");

            return NIS2Errors.IncidentReportFailed(incident.Id, ex.Message, ex);
        }
    }

    private void WarnIfEarlyWarningOverdue(NIS2Incident incident, string incidentIdStr)
    {
        var now = _timeProvider.GetUtcNow();
        if (!incident.IsSignificant || now <= incident.EarlyWarningDeadlineUtc)
        {
            return;
        }

        _logger.IncidentDeadlineExceeded(incidentIdStr,
            NIS2NotificationPhase.EarlyWarning.ToString(),
            (now - incident.EarlyWarningDeadlineUtc).TotalHours);
    }

    private static void RecordOutcomeMetric(string severityName, string outcome) =>
        NIS2Diagnostics.IncidentReportsTotal.Add(1,
            new KeyValuePair<string, object?>(NIS2Diagnostics.TagIncidentSeverity, severityName),
            new KeyValuePair<string, object?>(NIS2Diagnostics.TagOutcome, outcome));

    /// <summary>
    /// Records the incident as a breach through <see cref="IBreachNotificationService"/>, bounded by
    /// <see cref="NIS2Options.ExternalCallTimeout"/> and never retried. Returns the breach service's
    /// <c>Left</c> unchanged; a thrown exception or the timeout propagates to the caller of this method.
    /// Caller cancellation is thrown even when the service returned it as a <c>Left</c>.
    /// </summary>
    private async ValueTask<Either<EncinaError, Unit>> ForwardToBreachNotificationAsync(
        NIS2Incident incident,
        CancellationToken cancellationToken)
    {
        var breachService = _serviceProvider.GetRequiredService<IBreachNotificationService>();
        var incidentIdStr = incident.Id.ToString();

        using var timeoutCts = new CancellationTokenSource(_options.Value.ExternalCallTimeout, _timeProvider);
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        var result = await breachService.RecordBreachAsync(
            nature: $"NIS2 Incident: {incident.Description}",
            severity: ToBreachSeverity(incident.Severity),
            detectedByRule: "NIS2IncidentHandler",
            estimatedAffectedSubjects: 0,
            // RecordBreachAsync takes no detection time, so the breach clock starts now; keep the
            // incident's detection time in the text.
            description: $"NIS2 incident '{incidentIdStr}' detected at {incident.DetectedAtUtc.ToUniversalTime():O} — "
                + $"{incident.InitialAssessment}. "
                + $"Affected services: {string.Join(", ", incident.AffectedServices)}.",
            // Passed unresolved: the breach service takes the context tenant when this is empty and
            // refuses a contradiction.
            tenantId: incident.TenantId,
            cancellationToken: linkedCts.Token).ConfigureAwait(false);

        return result.Match<Either<EncinaError, Unit>>(
            Right: breachId =>
            {
                _logger.IncidentForwardedToBreachNotification(incidentIdStr, breachId.ToString());
                return Unit.Default;
            },
            Left: error =>
            {
                _logger.IncidentBreachForwardingFailed(incidentIdStr, error.GetCode().IfNone("encina.unknown"));
                // An event store can turn caller cancellation into a Left; report it as cancellation.
                cancellationToken.ThrowIfCancellationRequested();
                return error;
            });
    }

    private static BreachSeverity ToBreachSeverity(NIS2IncidentSeverity severity) =>
        severity switch
        {
            NIS2IncidentSeverity.Critical => BreachSeverity.Critical,
            NIS2IncidentSeverity.High => BreachSeverity.High,
            NIS2IncidentSeverity.Medium => BreachSeverity.Medium,
            _ => BreachSeverity.Low
        };

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, bool>> IsWithinNotificationDeadlineAsync(
        NIS2Incident incident,
        NIS2NotificationPhase phase,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(incident);

        var incidentIdStr = incident.Id.ToString();
        var phaseName = phase.ToString();

        try
        {
            var now = _timeProvider.GetUtcNow();
            var deadline = GetDeadlineForPhase(incident, phase);

            if (deadline is null)
            {
                NIS2Diagnostics.DeadlineChecksTotal.Add(1,
                    new KeyValuePair<string, object?>(NIS2Diagnostics.TagNotificationPhase, phaseName),
                    new KeyValuePair<string, object?>(NIS2Diagnostics.TagOutcome, "no_deadline"));

                return ValueTask.FromResult(Right<EncinaError, bool>(false));
            }

            var isWithin = now <= deadline.Value;

            NIS2Diagnostics.DeadlineChecksTotal.Add(1,
                new KeyValuePair<string, object?>(NIS2Diagnostics.TagNotificationPhase, phaseName),
                new KeyValuePair<string, object?>(NIS2Diagnostics.TagOutcome, isWithin ? "within" : "exceeded"));

            _logger.IncidentDeadlineChecked(incidentIdStr, phaseName, isWithin);

            if (!isWithin)
            {
                var hoursOverdue = (now - deadline.Value).TotalHours;
                _logger.IncidentDeadlineExceeded(incidentIdStr, phaseName, hoursOverdue);
            }

            return ValueTask.FromResult(Right<EncinaError, bool>(isWithin));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.IncidentHandlingError(incidentIdStr, ex.ForLogging());

            return ValueTask.FromResult<Either<EncinaError, bool>>(
                NIS2Errors.IncidentReportFailed(incident.Id, ex.Message, ex));
        }
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, (NIS2NotificationPhase Phase, DateTimeOffset Deadline)>> GetNextDeadlineAsync(
        NIS2Incident incident,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(incident);

        var incidentIdStr = incident.Id.ToString();

        // Check phases in order: EarlyWarning → IncidentNotification → FinalReport
        if (incident.EarlyWarningAtUtc is null)
        {
            _logger.IncidentNextDeadline(incidentIdStr,
                NIS2NotificationPhase.EarlyWarning.ToString(),
                incident.EarlyWarningDeadlineUtc.ToString("O"));

            return ValueTask.FromResult(
                Right<EncinaError, (NIS2NotificationPhase, DateTimeOffset)>(
                    (NIS2NotificationPhase.EarlyWarning, incident.EarlyWarningDeadlineUtc)));
        }

        if (incident.IncidentNotificationAtUtc is null)
        {
            _logger.IncidentNextDeadline(incidentIdStr,
                NIS2NotificationPhase.IncidentNotification.ToString(),
                incident.IncidentNotificationDeadlineUtc.ToString("O"));

            return ValueTask.FromResult(
                Right<EncinaError, (NIS2NotificationPhase, DateTimeOffset)>(
                    (NIS2NotificationPhase.IncidentNotification, incident.IncidentNotificationDeadlineUtc)));
        }

        if (incident.FinalReportAtUtc is null && incident.FinalReportDeadlineUtc is not null)
        {
            _logger.IncidentNextDeadline(incidentIdStr,
                NIS2NotificationPhase.FinalReport.ToString(),
                incident.FinalReportDeadlineUtc.Value.ToString("O"));

            return ValueTask.FromResult(
                Right<EncinaError, (NIS2NotificationPhase, DateTimeOffset)>(
                    (NIS2NotificationPhase.FinalReport, incident.FinalReportDeadlineUtc.Value)));
        }

        _logger.IncidentAllPhasesComplete(incidentIdStr);

        return ValueTask.FromResult<Either<EncinaError, (NIS2NotificationPhase, DateTimeOffset)>>(
            NIS2Errors.AllPhasesComplete(incident.Id));
    }

    private static DateTimeOffset? GetDeadlineForPhase(NIS2Incident incident, NIS2NotificationPhase phase) =>
        phase switch
        {
            NIS2NotificationPhase.EarlyWarning => incident.EarlyWarningDeadlineUtc,
            NIS2NotificationPhase.IncidentNotification => incident.IncidentNotificationDeadlineUtc,
            NIS2NotificationPhase.FinalReport => incident.FinalReportDeadlineUtc,
            NIS2NotificationPhase.IntermediateReport => null, // On-demand, no fixed deadline
            _ => null
        };
}
