using Encina.Sharding.Resharding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Encina.OpenTelemetry.Resharding;

/// <summary>
/// Hosted service that initializes <see cref="ReshardingMetrics"/> on application startup.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="ReshardingMetrics"/> registers <c>ObservableGauge</c> instruments on the
/// static <c>Encina</c> meter during construction. This hosted service ensures the metrics
/// instance is created during application startup so that gauge callbacks are active when
/// an OpenTelemetry meter listener starts collecting.
/// </para>
/// <para>
/// The service creates the <see cref="ReshardingMetrics"/> instance when
/// <see cref="ReshardingMetricsCallbacks"/> is registered, or, with no-op callbacks, when
/// <see cref="IReshardingOrchestrator"/> is registered. Otherwise it completes without
/// creating any metrics. The orchestrator is never resolved.
/// </para>
/// </remarks>
internal sealed class ReshardingMetricsInitializer : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private ReshardingMetrics? _metrics;

    public ReshardingMetricsInitializer(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        // Check for explicit callbacks (registered by user or resharding setup)
        var callbacks = _serviceProvider.GetService<ReshardingMetricsCallbacks>();

        if (callbacks is null)
        {
            // Auto-create a no-op callback if resharding orchestrator is registered
            // but no explicit callbacks were provided. This ensures counters and histograms
            // are still active for recording, even without an observable gauge data source.
            // Ask whether it is registered instead of resolving it: building the orchestrator needs
            // services the application may not have, which would fail the host start.
            var registrations = _serviceProvider.GetService<IServiceProviderIsService>();

            if (registrations?.IsService(typeof(IReshardingOrchestrator)) == true)
            {
                callbacks = new ReshardingMetricsCallbacks(
                    rowsPerSecondCallback: () => 0.0,
                    cdcLagMsCallback: () => 0.0,
                    activeReshardingCountCallback: () => 0);
            }
        }

        if (callbacks is not null)
        {
            _metrics = new ReshardingMetrics(callbacks);
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        GC.KeepAlive(_metrics);
        _metrics = null;
        return Task.CompletedTask;
    }
}
