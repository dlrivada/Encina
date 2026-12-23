using System.Diagnostics;

using Encina.Diagnostics;
using Encina.Security.Audit.Diagnostics;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Security.Audit;

/// <summary>
/// Background service that automatically purges old read audit entries based on retention policy.
/// </summary>
/// <remarks>
/// <para>
/// This service runs periodically to remove read audit entries older than the configured
/// <see cref="ReadAuditOptions.RetentionDays"/>. The purge interval is controlled by
/// <see cref="ReadAuditOptions.PurgeIntervalHours"/>.
/// </para>
/// <para>
/// <b>Activation:</b>
/// The service only runs when <see cref="ReadAuditOptions.EnableAutoPurge"/> is <c>true</c>.
/// If disabled, the service exits immediately after startup.
/// </para>
/// <para>
/// <b>Error Handling:</b>
/// Exceptions and errors during purge operations are logged but do not crash the service.
/// The service continues running and will retry on the next scheduled interval.
/// A purge interrupted by the host stopping is logged as cancelled, not as a failure.
/// </para>
/// <para>
/// <b>Observability:</b>
/// Emits OpenTelemetry traces via <see cref="ReadAuditActivitySource"/> and
/// metrics via <see cref="ReadAuditMeter"/> for monitoring purge performance
/// and retention enforcement.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// services.AddEncinaReadAuditing(options =>
/// {
///     options.EnableAutoPurge = true;
///     options.PurgeIntervalHours = 24;
///     options.RetentionDays = 2555; // 7 years for SOX
/// });
/// </code>
/// </example>
public sealed class ReadAuditRetentionService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ReadAuditOptions _options;
    private readonly ILogger<ReadAuditRetentionService> _logger;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReadAuditRetentionService"/> class.
    /// </summary>
    /// <param name="scopeFactory">
    /// The scope factory used to resolve the <see cref="IReadAuditStore"/> once per purge run,
    /// because database stores are scoped and this service is a singleton.
    /// </param>
    /// <param name="options">The read audit options containing retention configuration.</param>
    /// <param name="logger">The logger for recording purge operations.</param>
    /// <param name="timeProvider">Optional time provider for testability. Defaults to system time.</param>
    /// <exception cref="ArgumentNullException">Thrown when any required parameter is null.</exception>
    public ReadAuditRetentionService(
        IServiceScopeFactory scopeFactory,
        IOptions<ReadAuditOptions> options,
        ILogger<ReadAuditRetentionService> logger,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.EnableAutoPurge)
        {
            ReadAuditLog.RetentionServiceDisabled(_logger);
            return;
        }

        ReadAuditLog.RetentionServiceStarted(_logger, _options.PurgeIntervalHours, _options.RetentionDays);

        var interval = TimeSpan.FromHours(_options.PurgeIntervalHours);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(interval, _timeProvider, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            await ExecutePurgeAsync(stoppingToken).ConfigureAwait(false);
        }

        ReadAuditLog.RetentionServiceStopped(_logger);
    }

    private async Task ExecutePurgeAsync(CancellationToken cancellationToken)
    {
        // Disposed on every path; a cancelled purge ends the activity without an error status.
        using var activity = ReadAuditActivitySource.StartPurge();

        try
        {
            // Success is recorded only after the purge scope is disposed, so a failing disposal fails the activity.
            if (await PurgeExpiredEntriesAsync(activity, cancellationToken).ConfigureAwait(false))
            {
                ReadAuditActivitySource.Complete(activity);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The stop is not a failure (ADR-052).
            ReadAuditLog.PurgeCancelled(_logger);
        }
        catch (Exception ex)
        {
            ReadAuditLog.PurgeError(_logger, ex.ForLogging());
            ReadAuditActivitySource.Failed(activity, ActivityStatusDescriptions.ForException(ex));
        }
    }

    private async Task<bool> PurgeExpiredEntriesAsync(Activity? activity, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var cutoffDate = _timeProvider.GetUtcNow().AddDays(-_options.RetentionDays);

        ReadAuditLog.PurgeStarted(_logger, cutoffDate);

        await using var scope = _scopeFactory.CreateAsyncScope();
        var readAuditStore = scope.ServiceProvider.GetRequiredService<IReadAuditStore>();

        var result = await readAuditStore.PurgeEntriesAsync(cutoffDate, cancellationToken).ConfigureAwait(false);

        // A Left returned because the host is stopping is not a failure (ADR-052); a completed purge is still
        // reported.
        if (result.IsLeft)
        {
            cancellationToken.ThrowIfCancellationRequested();
        }

        stopwatch.Stop();
        ReadAuditMeter.PurgeDuration.Record(stopwatch.Elapsed.TotalMilliseconds);

        return result.Match(
            Right: count =>
            {
                if (count > 0)
                {
                    ReadAuditLog.PurgeCompleted(_logger, count, cutoffDate);
                    ReadAuditMeter.EntriesPurgedTotal.Add(count);
                }
                else
                {
                    ReadAuditLog.NothingToPurge(_logger);
                }

                return true;
            },
            Left: error =>
            {
                var errorCode = ActivityStatusDescriptions.ForError(error);
                ReadAuditLog.PurgeFailed(_logger, errorCode);
                ReadAuditActivitySource.Failed(activity, errorCode);
                return false;
            });
    }
}
