using Encina.Caching.Sharding.Configuration;
using Encina.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Caching.Sharding.Services;

/// <summary>
/// Background service that periodically refreshes the cached shard topology
/// and optionally the directory store L1 cache.
/// </summary>
/// <remarks>
/// <para>
/// This service uses <see cref="PeriodicTimer"/> to invoke refresh operations at the
/// interval configured in <see cref="ShardingCacheOptions.TopologyRefreshInterval"/>.
/// </para>
/// <para>
/// On each tick, the service:
/// <list type="bullet">
///   <item><description>Calls <see cref="CachedShardTopologyProvider.RefreshAsync"/> to reload topology from the source.</description></item>
///   <item><description>If directory caching is enabled, calls <see cref="CachedShardDirectoryStore.RefreshL1FromInnerAsync"/> to reload mappings.</description></item>
/// </list>
/// </para>
/// <para>
/// A failed refresh cycle is logged and the loop goes on; a failure to unsubscribe from the
/// directory invalidation channel is logged and does not make <see cref="StopAsync"/> throw
/// (ADR-052). The interval is measured on the injected <see cref="TimeProvider"/>.
/// </para>
/// </remarks>
#pragma warning disable CA1848 // Use the LoggerMessage delegates
public sealed class TopologyRefreshHostedService : IHostedService, IDisposable
{
    private readonly CachedShardTopologyProvider _topologyProvider;
    private readonly CachedShardDirectoryStore? _directoryStore;
    private readonly ShardingCacheOptions _options;
    private readonly ILogger<TopologyRefreshHostedService> _logger;
    private readonly TimeProvider _timeProvider;
    private PeriodicTimer? _timer;
    private CancellationTokenSource? _cts;
    private Task? _executingTask;

    /// <summary>
    /// Initializes a new instance of the <see cref="TopologyRefreshHostedService"/> class.
    /// </summary>
    /// <param name="topologyProvider">The cached topology provider to refresh.</param>
    /// <param name="options">The sharding cache configuration options.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="directoryStore">Optional cached directory store to refresh.</param>
    /// <param name="timeProvider">Optional clock of the refresh timer; defaults to <see cref="TimeProvider.System"/>.</param>
    public TopologyRefreshHostedService(
        CachedShardTopologyProvider topologyProvider,
        IOptions<ShardingCacheOptions> options,
        ILogger<TopologyRefreshHostedService> logger,
        CachedShardDirectoryStore? directoryStore = null,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(topologyProvider);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _topologyProvider = topologyProvider;
        _directoryStore = directoryStore;
        _options = options.Value;
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Starting topology refresh service with interval {Interval}",
            _options.TopologyRefreshInterval);

        // Subscribe to directory invalidation channel if applicable
        if (_directoryStore is not null)
        {
            await _directoryStore.SubscribeToInvalidationsAsync(cancellationToken).ConfigureAwait(false);
        }

        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _timer = new PeriodicTimer(_options.TopologyRefreshInterval, _timeProvider);
        _executingTask = ExecuteAsync(_timer, _cts.Token);
    }

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping topology refresh service");

        if (_cts is not null)
        {
            await _cts.CancelAsync().ConfigureAwait(false);
        }

        if (_executingTask is not null)
        {
            await Task.WhenAny(_executingTask, Task.Delay(Timeout.Infinite, cancellationToken))
                .ConfigureAwait(false);
        }

        // Unsubscribe from directory invalidation channel
        if (_directoryStore is not null)
        {
            await UnsubscribeAsync(_directoryStore).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Unsubscribes the directory store; a failure is logged so that shutdown goes on (ADR-052).
    /// </summary>
    private async Task UnsubscribeAsync(CachedShardDirectoryStore directoryStore)
    {
        try
        {
            await directoryStore.UnsubscribeFromInvalidationsAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex.ForLogging(), "Failed to unsubscribe from the directory invalidation channel");
        }
    }

    /// <summary>
    /// Disposes the hosted service resources.
    /// </summary>
    public void Dispose()
    {
        _timer?.Dispose();
        _cts?.Dispose();
    }

    private async Task ExecuteAsync(PeriodicTimer timer, CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested
            && await WaitForNextTickAsync(timer, stoppingToken).ConfigureAwait(false)
            && await RunRefreshCycleAsync(stoppingToken).ConfigureAwait(false))
        {
        }
    }

    /// <summary>
    /// Waits for the next timer tick.
    /// </summary>
    /// <returns><c>true</c> when a tick arrived; <c>false</c> when the timer stopped or the service is stopping.</returns>
    private static async Task<bool> WaitForNextTickAsync(PeriodicTimer timer, CancellationToken stoppingToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return false;
        }
    }

    /// <summary>
    /// Runs one refresh cycle; a failure is logged and the cycle is considered finished.
    /// </summary>
    /// <returns><c>false</c> when the service is stopping; otherwise <c>true</c>.</returns>
    private async Task<bool> RunRefreshCycleAsync(CancellationToken stoppingToken)
    {
        try
        {
            await _topologyProvider.RefreshAsync(stoppingToken).ConfigureAwait(false);

            // The provider handles the cancellation itself and returns, so stop here before the directory.
            stoppingToken.ThrowIfCancellationRequested();

            if (_directoryStore is not null && _options.EnableDirectoryCaching)
            {
                await _directoryStore.RefreshL1FromInnerAsync(stoppingToken).ConfigureAwait(false);
            }

            return true;
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex.ForLogging(), "Error during topology/directory refresh cycle");

            return true;
        }
    }
}
#pragma warning restore CA1848
