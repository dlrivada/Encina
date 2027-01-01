using System.Reflection;
using Encina.Database;
using Encina.OpenTelemetry;
using Encina.OpenTelemetry.Cdc;
using Encina.OpenTelemetry.MessagingStores;
using Encina.OpenTelemetry.Migrations;
using Encina.OpenTelemetry.Modules;
using Encina.OpenTelemetry.QueryCache;
using Encina.OpenTelemetry.ReferenceTable;
using Encina.OpenTelemetry.Repository;
using Encina.OpenTelemetry.Resharding;
using Encina.Sharding.Migrations;
using Encina.Sharding.Resharding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Encina.GuardTests.Infrastructure.OpenTelemetry;

/// <summary>
/// Issues #4315 and #4316: the metrics initializers take no checked arguments, so their guard surface is
/// "a missing optional dependency is a valid input": start and stop succeed and create only what the
/// registrations call for.
/// </summary>
public sealed class MetricsInitializerGuardTests
{
    private static bool HoldsMetrics(IHostedService initializer) =>
        initializer.GetType()
            .GetField("_metrics", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(initializer) is not null;

    private static async Task<bool> StartThenStopAsync(IHostedService initializer)
    {
        await initializer.StartAsync(CancellationToken.None);
        var created = HoldsMetrics(initializer);
        await initializer.StopAsync(CancellationToken.None);
        HoldsMetrics(initializer).ShouldBeFalse();
        return created;
    }

    private static ServiceProvider Provider(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        configure?.Invoke(services);
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task OptionalDependencyAbsent_CreatesNothing()
    {
        await using var provider = Provider();

        (await StartThenStopAsync(new MigrationMetricsInitializer(provider))).ShouldBeFalse();
        (await StartThenStopAsync(new ReshardingMetricsInitializer(provider))).ShouldBeFalse();
        (await StartThenStopAsync(new ReferenceTableMetricsInitializer(provider))).ShouldBeFalse();
    }

    [Fact]
    public async Task ContainerWithoutRegistrationLookup_CreatesNothing()
    {
        var provider = Substitute.For<IServiceProvider>();

        (await StartThenStopAsync(new MigrationMetricsInitializer(provider))).ShouldBeFalse();
        (await StartThenStopAsync(new ReshardingMetricsInitializer(provider))).ShouldBeFalse();
    }

    [Fact]
    public async Task CoordinatorAndOrchestratorRegistered_CreatesMetricsWithoutResolvingThem()
    {
        await using var provider = Provider(services =>
        {
            services.AddScoped<IShardedMigrationCoordinator>(_ => throw new InvalidOperationException());
            services.AddSingleton<IReshardingOrchestrator>(_ => throw new InvalidOperationException());
        });

        (await StartThenStopAsync(new MigrationMetricsInitializer(provider))).ShouldBeTrue();
        (await StartThenStopAsync(new ReshardingMetricsInitializer(provider))).ShouldBeTrue();
    }

    [Fact]
    public async Task CallbacksRegistered_CreatesMetrics()
    {
        await using var provider = Provider(services =>
        {
            services.AddSingleton(new MigrationMetricsCallbacks(() => 0));
            services.AddSingleton(new ReshardingMetricsCallbacks(() => 0.0, () => 0.0, () => 0));
            services.AddSingleton(new ReferenceTableMetricsCallbacks(() => 0, () => []));
        });

        (await StartThenStopAsync(new MigrationMetricsInitializer(provider))).ShouldBeTrue();
        (await StartThenStopAsync(new ReshardingMetricsInitializer(provider))).ShouldBeTrue();
        (await StartThenStopAsync(new ReferenceTableMetricsInitializer(provider))).ShouldBeTrue();
    }

    [Fact]
    public async Task InitializersWithoutARequiredDependency_AlwaysCreateMetrics()
    {
        await using var provider = Provider();

        (await StartThenStopAsync(new ModuleMetricsInitializer(provider))).ShouldBeTrue();
        (await StartThenStopAsync(new QueryCacheMetricsInitializer())).ShouldBeTrue();
        (await StartThenStopAsync(new RepositoryMetricsInitializer())).ShouldBeTrue();
    }

    [Fact]
    public async Task DatabasePoolMetricsInitializer_WithoutAHealthMonitor_CreatesNothing()
    {
        await using var provider = Provider();

        (await StartThenStopAsync(new DatabasePoolMetricsInitializer(provider))).ShouldBeFalse();
    }

    [Fact]
    public async Task ShardedCdcMetricsInitializer_WithoutCallbacks_CreatesNothing()
    {
        await using var provider = Provider();

        (await StartThenStopAsync(new ShardedCdcMetricsInitializer(provider))).ShouldBeFalse();
    }

    [Fact]
    public async Task DatabasePoolMetricsInitializer_WithAHealthMonitor_CreatesMetrics()
    {
        var monitor = Substitute.For<IDatabaseHealthMonitor>();
        monitor.GetPoolStatistics().Returns(ConnectionPoolStats.CreateEmpty());
        await using var provider = Provider(services => services.AddSingleton(monitor));

        (await StartThenStopAsync(new DatabasePoolMetricsInitializer(provider))).ShouldBeTrue();
    }

    [Fact]
    public async Task ShardedCdcMetricsInitializer_WithCallbacks_CreatesMetrics()
    {
        await using var provider = Provider(services =>
            services.AddSingleton(new ShardedCdcMetricsCallbacks(() => 0, () => [])));

        (await StartThenStopAsync(new ShardedCdcMetricsInitializer(provider))).ShouldBeTrue();
    }

    [Fact]
    public async Task MessagingStoreMetricsInitializer_WithoutCallbacks_CreatesMetrics()
    {
        await using var provider = Provider();

        (await StartThenStopAsync(new MessagingStoreMetricsInitializer(provider))).ShouldBeTrue();
    }
}
