using Encina.Compliance.BreachNotification.Abstractions;
using Encina.Compliance.BreachNotification.Diagnostics;
using Encina.Compliance.BreachNotification.Model;
using Encina.Diagnostics;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Compliance.BreachNotification;

/// <summary>
/// Background hosted service that periodically monitors breach notification deadlines
/// and publishes <see cref="DeadlineWarningNotification"/> alerts at configurable thresholds.
/// </summary>
/// <remarks>
/// <para>
/// The service runs monitoring cycles at a configurable interval (default: 15 minutes),
/// each cycle performing the following steps:
/// <list type="number">
/// <item><description>Create a new <see cref="IServiceScope"/> to resolve scoped dependencies.</description></item>
/// <item><description>Resolve <see cref="IBreachNotificationService"/> from the scoped service provider.</description></item>
/// <item><description>Query breaches approaching their deadline via
/// <see cref="IBreachNotificationService.GetApproachingDeadlineBreachesAsync"/>.</description></item>
/// <item><description>Publish <see cref="DeadlineWarningNotification"/> for each matching breach.</description></item>
/// <item><description>Log overdue breaches.</description></item>
/// </list>
/// </para>
/// <para>
/// The service uses <see cref="PeriodicTimer"/> for scheduling, which is more efficient
/// than <c>Task.Delay</c> for periodic work as it doesn't drift and handles elapsed
/// periods gracefully.
/// </para>
/// <para>
/// Graceful error handling: individual monitoring cycle failures are logged but never crash
/// the host. The service continues running and attempts monitoring again on the next cycle.
/// </para>
/// <para>
/// Controlled by <see cref="BreachNotificationOptions.EnableDeadlineMonitoring"/> (default: <c>false</c>).
/// When disabled, the service is not registered. When registered, the service starts immediately
/// and runs until the host shuts down.
/// </para>
/// <para>
/// Per GDPR Article 33(1), the controller must notify the supervisory authority
/// "not later than 72 hours after having become aware of it." This service ensures
/// proactive deadline tracking so notifications are not missed.
/// </para>
/// </remarks>
internal sealed class BreachDeadlineMonitorService : BackgroundService
{
    // Hard bound of the wait for one publish. A notification handler is third-party code and can ignore its
    // token: without a bound, a handler that never finishes would stop this cycle and every later one with
    // no log line. At the bound the wait is abandoned, the handler's token is cancelled and the next breach
    // goes on. An abandoned handler keeps running and can outlive the cycle's scope.
    // The bound covers the wait, not a handler that blocks synchronously before its first await: the call
    // has not returned a task yet, so nothing is waiting on it (the publish is not moved to another thread),
    // and the loop stops. A cancellation callback of the application that never returns holds one thread and
    // its token source for each abandoned publish, and nothing logs that it is still running.
    private static readonly TimeSpan PublishTimeout = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly BreachNotificationOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<BreachDeadlineMonitorService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="BreachDeadlineMonitorService"/> class.
    /// </summary>
    /// <param name="scopeFactory">Factory for creating service scopes to resolve scoped dependencies.</param>
    /// <param name="options">Breach notification options controlling monitoring behavior.</param>
    /// <param name="timeProvider">The time provider for UTC timestamps.</param>
    /// <param name="logger">Logger for diagnostic messages.</param>
    public BreachDeadlineMonitorService(
        IServiceScopeFactory scopeFactory,
        IOptions<BreachNotificationOptions> options,
        TimeProvider timeProvider,
        ILogger<BreachDeadlineMonitorService> logger)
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
        _logger.LogInformation(
            "Breach deadline monitoring service started with check interval {Interval}",
            _options.DeadlineCheckInterval);

        using var timer = new PeriodicTimer(_options.DeadlineCheckInterval, _timeProvider);

        // Execute first cycle immediately, then wait for timer ticks
        await ExecuteMonitoringCycleAsync(stoppingToken).ConfigureAwait(false);

        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
        {
            await ExecuteMonitoringCycleAsync(stoppingToken).ConfigureAwait(false);
        }
    }

    private async Task ExecuteMonitoringCycleAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();

            var breachService = scope.ServiceProvider.GetRequiredService<IBreachNotificationService>();

            // Query breaches approaching deadline (within 24h or overdue)
            var approachingResult = await breachService
                .GetApproachingDeadlineBreachesAsync(cancellationToken)
                .ConfigureAwait(false);

            var approaching = approachingResult.IfLeft(error =>
            {
                // Shutdown can surface as a Left: it is not a failure
                cancellationToken.ThrowIfCancellationRequested();
                _logger.LogWarning(
                    "Failed to query approaching deadline breaches: {ErrorCode}",
                    error.GetCode().IfNone("encina.unknown"));
                return System.Array.Empty<ReadModels.BreachReadModel>();
            });

            if (approaching.Count == 0)
            {
                return;
            }

            var now = _timeProvider.GetUtcNow();
            LogDeadlineStatus(approaching, now);

            // Publish inside the scope: the scope is disposed only after every warning was handled
            if (_options.PublishNotifications)
            {
                await PublishDeadlineWarningsAsync(approaching, scope.ServiceProvider, now, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.DeadlineMonitorCycleCancelled();
        }
        catch (Exception ex)
        {
            // Graceful error handling: log + continue, never crash the host
            _logger.LogError(ex.ForLogging(), "Unhandled exception during breach deadline monitoring cycle");
        }
    }

    private void LogDeadlineStatus(IReadOnlyList<ReadModels.BreachReadModel> approaching, DateTimeOffset now)
    {
        foreach (var breach in approaching)
        {
            var remainingHours = (breach.DeadlineUtc - now).TotalHours;

            if (remainingHours <= 0)
            {
                // Overdue
                _logger.LogError(
                    "Breach '{BreachId}' has exceeded the {Deadline}-hour notification deadline "
                    + "by {OverdueHours:F1} hours. Delay reasons must be documented per Article 33(1).",
                    breach.Id, _options.NotificationDeadlineHours, Math.Abs(remainingHours));
                continue;
            }

            // Check each alert threshold
            foreach (var threshold in _options.AlertAtHoursRemaining)
            {
                if (remainingHours <= threshold)
                {
                    _logger.LogWarning(
                        "Breach '{BreachId}' approaching notification deadline "
                        + "(within {Hours}h remaining, {RemainingHours:F1}h left)",
                        breach.Id, threshold, remainingHours);
                    break; // Only log the most urgent threshold
                }
            }
        }
    }

    private async Task PublishDeadlineWarningsAsync(
        IReadOnlyList<ReadModels.BreachReadModel> approaching,
        IServiceProvider scopedProvider,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var encina = scopedProvider.GetService<IEncina>();
        if (encina is null)
        {
            _logger.DeadlineWarningsSkippedNoEncina(approaching.Count);
            return;
        }

        foreach (var breach in approaching)
        {
            var breachId = breach.Id.ToString();
            var notification = new DeadlineWarningNotification(
                breachId,
                (breach.DeadlineUtc - now).TotalHours,
                breach.DeadlineUtc);

            await PublishWarningAsync(encina, breachId, notification, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task PublishWarningAsync(
        IEncina encina,
        string breachId,
        DeadlineWarningNotification notification,
        CancellationToken cancellationToken)
    {
        // Shutdown: the real dispatcher reports it as a Left, so stop before anything is logged as a failure
        cancellationToken.ThrowIfCancellationRequested();

        // Not linked to the stopping token and without a timer: it is only cancelled through CancelAsync, so
        // neither the stopping thread nor a timer runs the application's cancellation callbacks
        var handler = new CancellationTokenSource();
        Task<Either<EncinaError, Unit>>? call = null;
        Task? stopCancellation = null;
        var onStop = cancellationToken.Register(() => stopCancellation = handler.CancelAsync());

        try
        {
            call = encina.Publish(notification, handler.Token).AsTask();

            var publish = await WaitWithinBoundAsync(call, PublishTimeout, _timeProvider, cancellationToken)
                .ConfigureAwait(false);

            cancellationToken.ThrowIfCancellationRequested();

            RecordPublish(publish, breachId);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Shutdown: the cycle ends and its handler reports the cancellation
            throw;
        }
        catch (Exception ex)
        {
            // One failing breach never stops the warnings of the others; the next cycle retries
            _logger.DeadlineWarningPublishThrew(ex.ForLogging(), breachId);
        }
        finally
        {
            // A publish still running is abandoned: its token is cancelled, without running the callbacks here
            var abandonedCancellation = call is { IsCompleted: false } ? handler.CancelAsync() : null;

            // Waits for a running registration, so that stopCancellation is final
            onStop.Dispose();
            Release(call, handler, Combine(stopCancellation, abandonedCancellation), breachId);
        }
    }

    /// <summary>
    /// Waits for a publish for at most <paramref name="bound"/>. Only the monitor's own callbacks are registered
    /// on the wait's tokens, so no application code runs on the timer, and the yield at the end keeps what
    /// follows (the next publish, the scope disposal) off the thread that ended the wait, the timer's or the
    /// stopping one.
    /// A <c>Left</c> that completed around the bound is timed out and keeps its code; a <c>Right</c> is a
    /// delivered warning, never an abandoned one.
    /// </summary>
    internal static async Task<BoundedPublish> WaitWithinBoundAsync(
        Task<Either<EncinaError, Unit>> call,
        TimeSpan bound,
        TimeProvider timeProvider,
        CancellationToken stoppingToken)
    {
        ArgumentNullException.ThrowIfNull(call);

        using var timer = new CancellationTokenSource(bound, timeProvider);
        using var wait = CancellationTokenSource.CreateLinkedTokenSource(timer.Token, stoppingToken);

        try
        {
            var result = await call.WaitAsync(wait.Token).ConfigureAwait(false);
            return Answered(result, HasTimedOut());
        }
        catch (OperationCanceledException) when (HasTimedOut())
        {
            return call.IsCompletedSuccessfully ? Answered(call.Result, timedOut: true) : new BoundedPublish(true, null);
        }
        finally
        {
            // ForceYielding only acts here on a completed task: on the wait itself it would not stop the
            // continuation from running inside the call that cancels the token
            await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
        }

        bool HasTimedOut() => timer.IsCancellationRequested && !stoppingToken.IsCancellationRequested;
    }

    // Only a Left can be late: a Right delivered the warning, so nothing was abandoned
    private static BoundedPublish Answered(Either<EncinaError, Unit> result, bool timedOut)
        => new(timedOut && result.IsLeft, ErrorCodeOf(result));

    private static string? ErrorCodeOf(Either<EncinaError, Unit> result)
    {
        // Not Match: LanguageExt throws when a branch returns null
        string? errorCode = null;
        result.IfLeft(error => errorCode = error.GetCode().IfNone("encina.unknown"));
        return errorCode;
    }

    /// <summary>Logs a publish that failed: a <c>Left</c> by its code, otherwise the bound.</summary>
    private void RecordPublish(BoundedPublish publish, string breachId)
    {
        if (publish.ErrorCode is { } errorCode)
        {
            _logger.DeadlineWarningPublishFailed(breachId, errorCode);
        }
        else if (publish.TimedOut)
        {
            _logger.DeadlineWarningPublishTimedOut(breachId, (int)PublishTimeout.TotalSeconds);
        }
    }

    /// <summary>How a bounded publish ended: whether the bound was reached and the code of a <c>Left</c>.</summary>
    internal readonly record struct BoundedPublish(bool TimedOut, string? ErrorCode);

    // Only one of the two started the cancellation and carries the callbacks' failures
    private static Task? Combine(Task? first, Task? second)
        => first is null || second is null ? first ?? second : Task.WhenAll(first, second);

    /// <summary>
    /// Observes a late fault of the publish and releases the handler's token source. The source is cancelled
    /// only through <see cref="CancellationTokenSource.CancelAsync"/>, at the bound and when the host stops, so
    /// the application's callbacks run neither on the monitor's, the stopping nor a timer thread; their
    /// failure is logged and the source disposed once they ran.
    /// </summary>
    private void Release(Task? call, CancellationTokenSource handler, Task? cancellation, string breachId)
    {
        _ = call?.ContinueWith(
            static faulted => _ = faulted.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

        if (cancellation is null)
        {
            handler.Dispose();
            return;
        }

        _ = ObserveCancellationAsync(cancellation, handler, breachId);
    }

    private async Task ObserveCancellationAsync(Task cancellation, CancellationTokenSource handler, string breachId)
    {
        try
        {
            await cancellation.ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.DeadlineWarningCancellationFailed(ex.ForLogging(), breachId);
        }
        finally
        {
            handler.Dispose();
        }
    }
}
