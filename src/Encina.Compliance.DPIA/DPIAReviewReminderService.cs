using System.Diagnostics;

using Encina.Compliance.DPIA.Abstractions;
using Encina.Compliance.DPIA.Diagnostics;
using Encina.Compliance.DPIA.Model;
using Encina.Compliance.DPIA.ReadModels;
using Encina.Diagnostics;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Compliance.DPIA;

/// <summary>
/// Background service that periodically checks for expired DPIA assessments
/// and logs reminders for review.
/// </summary>
/// <remarks>
/// <para>
/// Per GDPR Article 35(11), the controller must review assessments periodically.
/// This service identifies assessments that have exceeded their review period
/// and publishes <see cref="DPIAAssessmentExpired"/> notifications.
/// </para>
/// <para>
/// The service runs review cycles at a configurable interval
/// (<see cref="DPIAOptions.ExpirationCheckInterval"/>, default: 1 hour),
/// using a <see cref="PeriodicTimer"/> driven by the injected <see cref="TimeProvider"/>.
/// The first cycle runs as soon as the service starts.
/// </para>
/// <para>
/// Graceful error handling: individual cycle failures are logged but never crash
/// the host. The service continues running and attempts the check again on the next cycle.
/// </para>
/// <para>
/// Notifications are published inside the cycle, one at a time and in order, each awaited for at most
/// 30 seconds. A <c>Left</c>, an exception or a timeout is logged with the assessment id and makes the
/// cycle's outcome <c>failed</c>, as does a missing <see cref="IEncina"/>; the remaining
/// notifications are still published.
/// </para>
/// <para>
/// The service is always registered by <c>AddEncinaDPIA</c> and has no switch: the review
/// of a DPIA is a legal obligation (Article 35(11)), so its monitor cannot be turned off.
/// </para>
/// </remarks>
internal sealed class DPIAReviewReminderService : BackgroundService
{
    // The bound of one expiration notification (#5435), so that a handler that never completes cannot
    // stop the loop. It does not cover a handler that blocks synchronously before Publish returns a task.
    private static readonly TimeSpan PublishTimeout = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly DPIAOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DPIAReviewReminderService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DPIAReviewReminderService"/> class.
    /// </summary>
    /// <param name="scopeFactory">Factory for creating service scopes to resolve scoped dependencies.</param>
    /// <param name="options">DPIA configuration options controlling monitoring behavior.</param>
    /// <param name="timeProvider">Clock that drives the cycle timer and stamps the expiry notifications.</param>
    /// <param name="logger">Logger for diagnostic messages.</param>
    public DPIAReviewReminderService(
        IServiceScopeFactory scopeFactory,
        IOptions<DPIAOptions> options,
        TimeProvider timeProvider,
        ILogger<DPIAReviewReminderService> logger)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _scopeFactory = scopeFactory;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.ReviewReminderStarted(_options.ExpirationCheckInterval);

        using var timer = new PeriodicTimer(_options.ExpirationCheckInterval, _timeProvider);

        // Execute first cycle immediately, then wait for timer ticks
        await ExecuteReminderCycleAsync(stoppingToken).ConfigureAwait(false);

        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
        {
            await ExecuteReminderCycleAsync(stoppingToken).ConfigureAwait(false);
        }
    }

    private async Task ExecuteReminderCycleAsync(CancellationToken cancellationToken)
    {
        using var activity = DPIADiagnostics.StartReviewReminderCycle();

        try
        {
            // The outcome is recorded once, after the scope is disposed, so a throwing disposal
            // cannot count the same cycle as both completed and failed
            var failureReason = await RunCycleAsync(cancellationToken).ConfigureAwait(false);

            if (failureReason is null)
            {
                DPIADiagnostics.RecordPassed(activity);
                CountCycle("completed");
            }
            else
            {
                DPIADiagnostics.RecordFailed(activity, failureReason);
                CountCycle("failed");
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.ReviewReminderCycleCancelled();
            DPIADiagnostics.RecordFailed(activity, "cancelled");
            CountCycle("cancelled");
        }
        catch (Exception ex)
        {
            // Graceful error handling: log + continue, never crash the host
            _logger.ReviewReminderCycleFailed(ex.ForLogging());
            DPIADiagnostics.RecordFailed(activity, ex.GetType().Name);
            CountCycle("failed");
        }
    }

    private static void CountCycle(string outcome)
        => DPIADiagnostics.ReviewReminderCyclesTotal.Add(1,
            new KeyValuePair<string, object?>(DPIADiagnostics.TagOutcome, outcome));

    /// <returns><c>null</c> when the cycle succeeded; otherwise why it failed.</returns>
    private async Task<string?> RunCycleAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        var service = scope.ServiceProvider.GetRequiredService<IDPIAService>();
        var nowUtc = _timeProvider.GetUtcNow();

        _logger.ReviewReminderCycleStarting();

        var expiredResult = await service
            .GetExpiredAssessmentsAsync(cancellationToken)
            .ConfigureAwait(false);

        // The store answers a cancellation with a Left (#4539): it is the stop, not a failure
        cancellationToken.ThrowIfCancellationRequested();

        // Awaited here so that the scope stays alive until every publish of the cycle has ended
        // or been abandoned
        return await expiredResult.Match(
            Right: expired => ReviewExpiredAsync(expired, nowUtc, scope.ServiceProvider, cancellationToken),
            Left: error =>
            {
                _logger.ReviewReminderCycleFailed(error.GetCode().IfNone("encina.unknown"));
                return Task.FromResult<string?>(ActivityStatusDescriptions.ForError(error));
            }).ConfigureAwait(false);
    }

    private async Task<string?> ReviewExpiredAsync(
        IReadOnlyList<DPIAReadModel> expired,
        DateTimeOffset nowUtc,
        IServiceProvider scopedProvider,
        CancellationToken cancellationToken)
    {
        if (expired.Count == 0)
        {
            _logger.ReviewReminderCycleEmpty();
            return null;
        }

        _logger.ReviewReminderExpiredFound(expired.Count);

        foreach (var assessment in expired)
        {
            _logger.ReviewReminderAssessmentExpired(
                assessment.RequestTypeName,
                assessment.Id,
                assessment.NextReviewAtUtc);
        }

        DPIADiagnostics.ExpiredAssessmentsDetected.Add(expired.Count);

        return _options.PublishNotifications
            ? await PublishExpiredNotificationsAsync(expired, nowUtc, scopedProvider, cancellationToken)
                .ConfigureAwait(false)
            : null;
    }

    private async Task<string?> PublishExpiredNotificationsAsync(
        IReadOnlyList<DPIAReadModel> expiredAssessments,
        DateTimeOffset nowUtc,
        IServiceProvider scopedProvider,
        CancellationToken cancellationToken)
    {
        var encina = scopedProvider.GetService<IEncina>();
        if (encina is null)
        {
            _logger.ReviewReminderNoEncina(expiredAssessments.Count);
            return "no_encina_registered";
        }

        var failed = false;

        // In order, one at a time: a failed publish does not stop the following ones
        foreach (var assessment in expiredAssessments)
        {
            var notification = new DPIAAssessmentExpired(assessment.Id, assessment.RequestTypeName, nowUtc);
            failed |= !await TryPublishAsync(encina, notification, cancellationToken).ConfigureAwait(false);
        }

        return failed ? "publish_failed" : null;
    }

    private async Task<bool> TryPublishAsync(
        IEncina encina,
        DPIAAssessmentExpired notification,
        CancellationToken stoppingToken)
    {
        stoppingToken.ThrowIfCancellationRequested();

        try
        {
            var attempt = await PublishWithinBoundAsync(encina, notification, stoppingToken).ConfigureAwait(false);

            // On shutdown the dispatcher answers with a NotificationCancelled Left: that is the stop, not a failure
            stoppingToken.ThrowIfCancellationRequested();

            if (attempt.TimedOut)
            {
                _logger.ReviewReminderPublishTimedOut(notification.AssessmentId, PublishTimeout.TotalSeconds);
                return false;
            }

            return attempt.Result.Match(
                Right: _ => true,
                Left: error =>
                {
                    _logger.ReviewReminderPublishFailed(
                        notification.AssessmentId, error.GetCode().IfNone("encina.unknown"), null);
                    return false;
                });
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            _logger.ReviewReminderPublishFailed(notification.AssessmentId, ex.GetType().Name, ex.ForLogging());
            return false;
        }
    }

    private async Task<PublishAttempt> PublishWithinBoundAsync(
        IEncina encina,
        DPIAAssessmentExpired notification,
        CancellationToken stoppingToken)
    {
        // Not linked to the stopping token and without a timer: it is only ever cancelled through
        // CancelAsync, so neither the stopping thread nor a timer runs the handlers' callbacks
        var handlerSource = new CancellationTokenSource();
        Task<LanguageExt.Either<EncinaError, LanguageExt.Unit>>? call = null;
        Task? stopCancellation = null;

        // The only path from the stop to the handlers' token
        var onStop = stoppingToken.Register(() => stopCancellation = handlerSource.CancelAsync());

        try
        {
            call = encina.Publish(notification, handlerSource.Token).AsTask();
            var result = await call.WaitAsync(PublishTimeout, _timeProvider, stoppingToken).ConfigureAwait(false);
            return new PublishAttempt(false, result);
        }
        catch (TimeoutException) when (call is { IsCompleted: false })
        {
            // A TimeoutException of a call that already completed is the application's own failure
            return new PublishAttempt(true, default);
        }
        finally
        {
            // An abandoned call (bound or stop) has its handlers cancelled without running their callbacks
            // inline; after a stop onStop may already have done it, and this second request does nothing
            var abandonedCancellation = call is { IsCompleted: false } ? handlerSource.CancelAsync() : null;

            // Waits for a running registration, so that stopCancellation is final
            onStop.Dispose();
            ReleaseHandlerSource(
                handlerSource, call, Combine(stopCancellation, abandonedCancellation), notification.AssessmentId);
        }
    }

    // Only one of the two started the cancellation and carries the callbacks' failures
    private static Task? Combine(Task? first, Task? second)
        => first is null || second is null ? first ?? second : Task.WhenAll(first, second);

    private void ReleaseHandlerSource(
        CancellationTokenSource handlerSource,
        Task? call,
        Task? handlersCancellation,
        Guid assessmentId)
    {
        if (handlersCancellation is null)
        {
            _ = call?.Exception;
            handlerSource.Dispose();
            return;
        }

        // The call may still be running: observe its late fault, and dispose once the handlers are cancelled
        ObserveLateFault(call);
        DisposeAfterCancellation(handlerSource, handlersCancellation, assessmentId);
    }

    private static void ObserveLateFault(Task? call)
        => _ = call?.ContinueWith(
            static faulted => _ = faulted.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

    private void DisposeAfterCancellation(
        CancellationTokenSource handlerSource,
        Task handlersCancellation,
        Guid assessmentId)
        => _ = handlersCancellation.ContinueWith(
            cancellation =>
            {
                if (cancellation.Exception is { } failure)
                {
                    _logger.ReviewReminderPublishFailed(assessmentId, failure.GetType().Name, failure.ForLogging());
                }

                handlerSource.Dispose();
            },
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

    /// <summary>The end of a publish: the dispatcher's result, or the bound having elapsed.</summary>
    private readonly record struct PublishAttempt(
        bool TimedOut,
        LanguageExt.Either<EncinaError, LanguageExt.Unit> Result);
}
