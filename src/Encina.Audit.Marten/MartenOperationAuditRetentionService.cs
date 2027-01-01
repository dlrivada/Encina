using Encina.Audit.Marten.Diagnostics;
using Encina.Diagnostics;
using Encina.Security.Audit;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Audit.Marten;

/// <summary>
/// Background service that periodically crypto-shreds audit entries older than the
/// configured retention period by destroying their temporal encryption keys.
/// </summary>
/// <remarks>
/// <para>
/// This service is only registered when <see cref="MartenOperationAuditOptions.EnableAutoPurge"/> is <c>true</c>.
/// It runs at intervals defined by <see cref="MartenOperationAuditOptions.PurgeIntervalHours"/>.
/// </para>
/// <para>
/// Unlike database-backed audit stores that DELETE old rows, this service destroys temporal
/// encryption keys via <see cref="IOperationAuditStore.PurgeEntriesAsync"/>. The encrypted events
/// remain in the immutable Marten event store, but their PII fields become permanently
/// unreadable — achieving GDPR data minimization without breaking SOX/NIS2 integrity.
/// </para>
/// </remarks>
internal sealed class MartenOperationAuditRetentionService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly MartenOperationAuditOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MartenOperationAuditRetentionService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MartenOperationAuditRetentionService"/> class.
    /// </summary>
    public MartenOperationAuditRetentionService(
        IServiceProvider serviceProvider,
        IOptions<MartenOperationAuditOptions> options,
        TimeProvider timeProvider,
        ILogger<MartenOperationAuditRetentionService> logger)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _serviceProvider = serviceProvider;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var retentionDays = (int)_options.RetentionPeriod.TotalDays;

        MartenAuditLog.RetentionServiceStarted(
            _logger,
            _options.PurgeIntervalHours,
            retentionDays);

        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromHours(_options.PurgeIntervalHours), _timeProvider);

            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
            {
                await ExecutePurgeCycleAsync(stoppingToken).ConfigureAwait(false);
            }
        }
        finally
        {
            MartenAuditLog.RetentionServiceStopped(_logger);
        }
    }

    // A failed cycle is logged and the next tick retries. A cancellation by the stopping token is not a failure and
    // propagates (ADR-052).
    private async Task ExecutePurgeCycleAsync(CancellationToken cancellationToken)
    {
        try
        {
            await PurgeExpiredEntriesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            MartenAuditLog.RetentionCycleFailed(_logger, ex.ForLogging());
        }
    }

    private async Task PurgeExpiredEntriesAsync(CancellationToken cancellationToken)
    {
        var cutoffUtc = _timeProvider.GetUtcNow().UtcDateTime - _options.RetentionPeriod;

        await using var scope = _serviceProvider.CreateAsyncScope();
        var auditStore = scope.ServiceProvider.GetRequiredService<IOperationAuditStore>();

        var result = await auditStore.PurgeEntriesAsync(cutoffUtc, cancellationToken)
            .ConfigureAwait(false);

        // A Left returned because the host is stopping is not a failure; a completed purge is still reported.
        if (result.IsLeft)
        {
            cancellationToken.ThrowIfCancellationRequested();
        }

        _ = result.Match(
            Right: destroyedCount =>
            {
                MartenAuditLog.RetentionCycleCompleted(_logger, destroyedCount);
                return Unit.Default;
            },
            Left: error =>
            {
                MartenAuditLog.RetentionPurgeReturnedError(_logger, error.GetCode().IfNone("encina.unknown"));
                return Unit.Default;
            });
    }
}
