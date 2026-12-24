using Encina.Compliance.CrossBorderTransfer.Abstractions;
using Encina.Compliance.CrossBorderTransfer.Diagnostics;
using Encina.Diagnostics;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Compliance.CrossBorderTransfer.Notifications;

/// <summary>
/// Background hosted service that periodically monitors cross-border transfer compliance
/// artifacts (approved transfers, TIAs, SCC agreements) for approaching or elapsed expiration
/// dates and publishes notification events.
/// </summary>
/// <remarks>
/// <para>
/// The service runs monitoring cycles at a configurable interval (default: 1 hour),
/// each cycle performing the following steps:
/// <list type="number">
/// <item><description>Create a new <see cref="IServiceScope"/> to resolve scoped dependencies.</description></item>
/// <item><description>Query for transfers, TIAs, and SCC agreements approaching their expiration date.</description></item>
/// <item><description>Publish <see cref="TransferExpiringNotification"/>, <see cref="TIAExpiringNotification"/>,
/// or <see cref="SCCAgreementExpiringNotification"/> for items within the alert window.</description></item>
/// <item><description>Publish <see cref="TransferExpiredNotification"/>, <see cref="TIAExpiredNotification"/>,
/// or <see cref="SCCAgreementExpiredNotification"/> for items that have already expired.</description></item>
/// </list>
/// </para>
/// <para>
/// The service uses <see cref="PeriodicTimer"/> driven by the injected <see cref="TimeProvider"/>
/// for scheduling, which is more efficient than <c>Task.Delay</c> for periodic work as it doesn't
/// drift and handles elapsed periods gracefully.
/// </para>
/// <para>
/// Error handling: a failing cycle never crashes the host, and the service attempts monitoring again
/// on the next cycle. A cycle reports as completed only when every part of it succeeded. A <c>Left</c>
/// from a query, a failed or throwing publish, a missing <see cref="IEncina"/> (when publishing is
/// enabled and there is something to notify) or a missing <see cref="ITransferExpirationQueryService"/>
/// makes the cycle failed: it is logged with its counts and counted by the
/// <c>crossborder.expiration_monitor.cycles</c> metric with <c>outcome=failed</c>. Each notification
/// is awaited inside the cycle's scope and handled on its own, so one failing transfer never prevents
/// the notification of the next one. The wait for each publish is limited to 30 seconds (a publish
/// that exceeds it is abandoned and counts as failed). There is no retry inside a cycle: the next cycle queries the same
/// transfers again. A cancellation caused by the host stopping ends the cycle and is not a failure.
/// </para>
/// <para>
/// Controlled by <see cref="CrossBorderTransferOptions.EnableExpirationMonitoring"/> (default: <c>false</c>).
/// When disabled, the service is not registered. When registered, the service starts immediately
/// and runs until the host shuts down.
/// </para>
/// <para>
/// Per GDPR Article 44, ongoing international data transfers require valid legal mechanisms.
/// This service ensures proactive expiration tracking so compliance gaps are detected before
/// transfer authorizations lapse.
/// </para>
/// </remarks>
internal sealed class TransferExpirationMonitor : BackgroundService
{
    private const string OutcomeCompleted = "completed";
    private const string OutcomeFailed = "failed";

    // Hard bound of the wait for one publish. A notification handler is third-party code and can ignore its
    // token: without a bound, a handler that never finishes would stop this cycle and every later one with
    // no log line. At the bound the wait is abandoned, the publish counts as failed and the next transfer
    // goes on. An abandoned handler keeps running and can outlive the cycle's scope.
    // The bound covers the wait, not a handler that blocks synchronously before its first await: the call
    // has not returned a task yet, so nothing is waiting on it, and the publish is not moved to another thread.
    // A cancellation callback of the application that never returns holds one thread and its token source for
    // each abandoned publish, and leaves no trace: nothing logs that it is still running.
    private static readonly TimeSpan PublishTimeout = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CrossBorderTransferOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<TransferExpirationMonitor> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TransferExpirationMonitor"/> class.
    /// </summary>
    /// <param name="scopeFactory">Factory for creating service scopes to resolve scoped dependencies.</param>
    /// <param name="options">Cross-border transfer options controlling monitoring behavior.</param>
    /// <param name="timeProvider">Time provider for UTC timestamps and the monitoring timer.</param>
    /// <param name="logger">Logger for diagnostic messages.</param>
    public TransferExpirationMonitor(
        IServiceScopeFactory scopeFactory,
        IOptions<CrossBorderTransferOptions> options,
        TimeProvider timeProvider,
        ILogger<TransferExpirationMonitor> logger)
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
        _logger.ExpirationMonitorStarted(_options.ExpirationCheckInterval.ToString());

        using var timer = new PeriodicTimer(_options.ExpirationCheckInterval, _timeProvider);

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
            CycleTally tally;

            // Every notification is published before the scope it was resolved from is disposed
            await using (var scope = _scopeFactory.CreateAsyncScope())
            {
                tally = await CheckApprovedTransfersAsync(scope.ServiceProvider, cancellationToken)
                    .ConfigureAwait(false);
            }

            ReportOutcome(tally);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.ExpirationMonitorCycleCancelled();
        }
        catch (Exception ex)
        {
            // Graceful error handling: log + continue, never crash the host
            _logger.ExpirationMonitorCycleError(ex.ForLogging());
            RecordOutcome(OutcomeFailed);
        }
    }

    private void ReportOutcome(CycleTally tally)
    {
        if (tally.Failures == 0)
        {
            _logger.ExpirationMonitorCycleCompleted(tally.Expiring, tally.Expired);
            RecordOutcome(OutcomeCompleted);
            return;
        }

        _logger.ExpirationMonitorCycleFailed(tally.Expiring, tally.Expired, tally.Failures);
        RecordOutcome(OutcomeFailed);
    }

    private static void RecordOutcome(string outcome)
        => CrossBorderTransferDiagnostics.ExpirationMonitorCycles.Add(
            1, new KeyValuePair<string, object?>(CrossBorderTransferDiagnostics.TagOutcome, outcome));

    private async Task<CycleTally> CheckApprovedTransfersAsync(
        IServiceProvider scopedProvider,
        CancellationToken cancellationToken)
    {
        var tally = new CycleTally();

        var queryService = ResolveQueryService(scopedProvider, tally);
        if (queryService is null)
        {
            return tally;
        }

        var encina = ResolvePublisher(scopedProvider);
        var nowUtc = _timeProvider.GetUtcNow();
        var alertWindow = nowUtc.AddDays(_options.AlertBeforeExpirationDays);

        // A failed first query does not prevent the second one
        await RunCheckAsync(
            "GetExpiringTransfers",
            tally,
            () => CheckExpiringTransfersAsync(queryService, encina, nowUtc, alertWindow, tally, cancellationToken),
            cancellationToken)
            .ConfigureAwait(false);
        await RunCheckAsync(
            "GetExpiredTransfers",
            tally,
            () => CheckExpiredTransfersAsync(queryService, encina, nowUtc, tally, cancellationToken),
            cancellationToken)
            .ConfigureAwait(false);

        CountSkippedNotifications(encina, tally);

        return tally;
    }

    /// <summary>Returns the query service; a missing one is logged and counted as a failure.</summary>
    private ITransferExpirationQueryService? ResolveQueryService(IServiceProvider scopedProvider, CycleTally tally)
    {
        var queryService = scopedProvider.GetService<ITransferExpirationQueryService>();
        if (queryService is null)
        {
            _logger.ExpirationQueryServiceNotRegistered();
            tally.Failures++;
        }

        return queryService;
    }

    /// <summary>Returns <see cref="IEncina"/> only when publishing is enabled and it is registered.</summary>
    private IEncina? ResolvePublisher(IServiceProvider scopedProvider)
        => _options.PublishExpirationNotifications ? scopedProvider.GetService<IEncina>() : null;

    /// <summary>Publishing is enabled, there is something to notify and no publisher: the cycle failed.</summary>
    private void CountSkippedNotifications(IEncina? encina, CycleTally tally)
    {
        var toNotify = tally.Expiring + tally.Expired;
        if (_options.PublishExpirationNotifications && encina is null && toNotify > 0)
        {
            _logger.ExpirationNotificationsSkippedNoEncina(toNotify);
            tally.Failures++;
        }
    }

    /// <summary>Runs one of the two checks; a throwing query is logged and counted so the other check still runs.</summary>
    private async Task RunCheckAsync(
        string operation,
        CycleTally tally,
        Func<Task> check,
        CancellationToken cancellationToken)
    {
        try
        {
            await check().ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.TransferStoreError($"{operation}: exception", ex.ForLogging());
            tally.Failures++;
        }
    }

    private async Task CheckExpiringTransfersAsync(
        ITransferExpirationQueryService queryService,
        IEncina? encina,
        DateTimeOffset nowUtc,
        DateTimeOffset alertWindow,
        CycleTally tally,
        CancellationToken cancellationToken)
    {
        var result = await queryService.GetExpiringTransfersAsync(
            nowUtc, alertWindow, cancellationToken).ConfigureAwait(false);

        var transfers = Unwrap(result, "GetExpiringTransfers", tally, cancellationToken);
        tally.Expiring = transfers.Count;

        foreach (var transfer in transfers)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var daysRemaining = (int)(transfer.ExpiresAtUtc - nowUtc).TotalDays;
            _logger.TransferExpiringSoon(
                transfer.Id.ToString(),
                transfer.SourceCountryCode,
                transfer.DestinationCountryCode,
                daysRemaining);

            if (encina is not null)
            {
                var notification = new TransferExpiringNotification(
                    transfer.Id,
                    transfer.SourceCountryCode,
                    transfer.DestinationCountryCode,
                    transfer.DataCategory,
                    transfer.ExpiresAtUtc,
                    daysRemaining,
                    nowUtc);

                await PublishAsync(encina, transfer.Id, notification, tally, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
    }

    private async Task CheckExpiredTransfersAsync(
        ITransferExpirationQueryService queryService,
        IEncina? encina,
        DateTimeOffset nowUtc,
        CycleTally tally,
        CancellationToken cancellationToken)
    {
        var result = await queryService.GetExpiredTransfersAsync(
            nowUtc, cancellationToken).ConfigureAwait(false);

        var transfers = Unwrap(result, "GetExpiredTransfers", tally, cancellationToken);
        tally.Expired = transfers.Count;

        foreach (var transfer in transfers)
        {
            cancellationToken.ThrowIfCancellationRequested();

            _logger.TransferExpired(
                transfer.Id.ToString(),
                transfer.SourceCountryCode,
                transfer.DestinationCountryCode);

            if (encina is not null)
            {
                var notification = new TransferExpiredNotification(
                    transfer.Id,
                    transfer.SourceCountryCode,
                    transfer.DestinationCountryCode,
                    transfer.DataCategory,
                    transfer.ExpiresAtUtc,
                    nowUtc);

                await PublishAsync(encina, transfer.Id, notification, tally, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
    }

    /// <summary>Returns the transfers of a query result; a <c>Left</c> is logged by code, counted and gives none.</summary>
    private IReadOnlyList<ExpiringTransferInfo> Unwrap(
        Either<EncinaError, IReadOnlyList<ExpiringTransferInfo>> result,
        string operation,
        CycleTally tally,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<ExpiringTransferInfo> none = [];

        return result.Match(
            Right: transfers => transfers,
            Left: error =>
            {
                // A store that observed the stopping token may answer with a Left: that is the stop, not a failure
                cancellationToken.ThrowIfCancellationRequested();
                _logger.TransferStoreError($"{operation}: {error.GetCode().IfNone("encina.unknown")}");
                tally.Failures++;
                return none;
            });
    }

    private async Task PublishAsync<TNotification>(
        IEncina encina,
        Guid transferId,
        TNotification notification,
        CycleTally tally,
        CancellationToken cancellationToken)
        where TNotification : INotification
    {
        var notificationName = typeof(TNotification).Name;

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

            // On shutdown the dispatcher returns a Left (encina.notification.cancelled) instead of throwing:
            // that is the stop, not a failed publish
            cancellationToken.ThrowIfCancellationRequested();

            RecordPublish(publish, transferId, notificationName, tally);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Shutdown: the cycle ends and its handler reports the cancellation
            throw;
        }
        catch (Exception ex)
        {
            // One failing transfer never stops the notifications of the others; the next cycle retries
            _logger.ExpirationNotificationThrew(ex.ForLogging(), transferId.ToString(), notificationName);
            tally.Failures++;
        }
        finally
        {
            // A publish still running is abandoned: its token is cancelled, without running the callbacks here
            var abandonedCancellation = call is { IsCompleted: false } ? handler.CancelAsync() : null;

            // Waits for a running registration, so that stopCancellation is final
            onStop.Dispose();
            Release(call, handler, Combine(stopCancellation, abandonedCancellation), transferId);
        }
    }

    /// <summary>
    /// Waits for a publish for at most <paramref name="bound"/>. Only the monitor's own callbacks are registered
    /// on the wait's tokens, so no application code runs on the timer, and the yield at the end keeps what
    /// follows (the next publish, the scope disposal) off the thread that ended the wait, the timer's or the
    /// stopping one.
    /// A publish that completed around the bound is timed out and keeps the code of its <c>Left</c>.
    /// </summary>
    internal static async Task<BoundedPublish> WaitWithinBoundAsync(
        Task<Either<EncinaError, Unit>> call,
        TimeSpan bound,
        TimeProvider timeProvider,
        CancellationToken stoppingToken)
    {
        using var timer = new CancellationTokenSource(bound, timeProvider);
        using var wait = CancellationTokenSource.CreateLinkedTokenSource(timer.Token, stoppingToken);

        try
        {
            var result = await call.WaitAsync(wait.Token).ConfigureAwait(false);
            return new BoundedPublish(HasTimedOut(), ErrorCodeOf(result));
        }
        catch (OperationCanceledException) when (HasTimedOut())
        {
            return new BoundedPublish(true, call.IsCompletedSuccessfully ? ErrorCodeOf(call.Result) : null);
        }
        finally
        {
            // ForceYielding only acts here on a completed task: on the wait itself it would not stop the
            // continuation from running inside the call that cancels the token
            await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
        }

        bool HasTimedOut() => timer.IsCancellationRequested && !stoppingToken.IsCancellationRequested;
    }

    private static string? ErrorCodeOf(Either<EncinaError, Unit> result)
    {
        // Not Match: LanguageExt throws when a branch returns null
        string? errorCode = null;
        result.IfLeft(error => errorCode = error.GetCode().IfNone("encina.unknown"));
        return errorCode;
    }

    /// <summary>Logs and counts a publish that failed: a <c>Left</c> by its code, otherwise the bound.</summary>
    private void RecordPublish(BoundedPublish publish, Guid transferId, string notificationName, CycleTally tally)
    {
        if (publish.ErrorCode is { } errorCode)
        {
            _logger.ExpirationNotificationFailed(transferId.ToString(), notificationName, errorCode);
            tally.Failures++;
        }
        else if (publish.TimedOut)
        {
            _logger.ExpirationNotificationTimedOut(transferId.ToString(), notificationName);
            tally.Failures++;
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
    private void Release(Task? call, CancellationTokenSource handler, Task? cancellation, Guid transferId)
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

        _ = ObserveCancellationAsync(cancellation, handler, transferId);
    }

    private async Task ObserveCancellationAsync(Task cancellation, CancellationTokenSource handler, Guid transferId)
    {
        try
        {
            await cancellation.ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.ExpirationNotificationCancellationFailed(ex.ForLogging(), transferId.ToString());
        }
        finally
        {
            handler.Dispose();
        }
    }

    /// <summary>What a single monitoring cycle found and how many of its parts failed.</summary>
    private sealed class CycleTally
    {
        public int Expiring { get; set; }

        public int Expired { get; set; }

        public int Failures { get; set; }
    }
}
