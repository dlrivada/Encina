using Encina.Sharding.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Encina.OpenTelemetry.Migrations;

/// <summary>
/// Hosted service that initializes <see cref="MigrationMetrics"/> on application startup.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="MigrationMetrics"/> registers <c>ObservableGauge</c> instruments on the
/// static <c>Encina</c> meter during construction. This hosted service ensures the metrics
/// instance is created during application startup so that gauge callbacks are active when
/// an OpenTelemetry meter listener starts collecting.
/// </para>
/// <para>
/// The service creates the <see cref="MigrationMetrics"/> instance when
/// <see cref="MigrationMetricsCallbacks"/> is registered, or, with no-op callbacks, when
/// <see cref="IShardedMigrationCoordinator"/> is registered. Otherwise it completes without
/// creating any metrics. The coordinator is never resolved.
/// </para>
/// </remarks>
internal sealed class MigrationMetricsInitializer : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private MigrationMetrics? _metrics;

    public MigrationMetricsInitializer(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        // Check for explicit callbacks (registered by user or migration coordination setup)
        var callbacks = _serviceProvider.GetService<MigrationMetricsCallbacks>();

        if (callbacks is null)
        {
            // Auto-create a no-op callback if migration coordination is registered
            // but no explicit callbacks were provided. This ensures counters and histograms
            // are still active for recording, even without an observable gauge data source.
            // Ask whether it is registered instead of resolving it: the coordinator is scoped and
            // its factory needs provider services, so resolving it here would fail the host start.
            var registrations = _serviceProvider.GetService<IServiceProviderIsService>();

            if (registrations?.IsService(typeof(IShardedMigrationCoordinator)) == true)
            {
                callbacks = new MigrationMetricsCallbacks(
                    driftDetectedCountCallback: () => 0);
            }
        }

        if (callbacks is not null)
        {
            _metrics = new MigrationMetrics(callbacks);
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
