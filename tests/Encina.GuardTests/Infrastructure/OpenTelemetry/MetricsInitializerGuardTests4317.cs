using System.Reflection;
using Encina.OpenTelemetry.Sharding;
using Encina.OpenTelemetry.SoftDelete;
using Encina.OpenTelemetry.Tenancy;
using Encina.OpenTelemetry.UnitOfWork;
using Encina.Sharding.Colocation;
using Encina.Sharding.TimeBased;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Encina.GuardTests.Infrastructure.OpenTelemetry;

/// <summary>
/// Issue #4317: the colocation, time-based sharding, soft delete, tenancy and unit of work metrics
/// initializers take no checked arguments, so their guard surface is "a missing optional dependency is
/// a valid input": start and stop succeed and create only what the registrations call for.
/// </summary>
public sealed class ShardingSoftDeleteTenancyUnitOfWorkMetricsInitializerGuardTests
{
    [Fact]
    public async Task OptionalDependencyAbsent_CreatesNothing()
    {
        await using var provider = Provider();

        (await StartThenStopAsync(new ColocationMetricsInitializer(provider))).ShouldBeFalse();
        (await StartThenStopAsync(new TimeBasedShardingMetricsInitializer(provider))).ShouldBeFalse();
    }

    [Fact]
    public async Task ColocationRegistryRegistered_CreatesMetrics()
    {
        await using var provider = Provider(services => services.AddSingleton(new ColocationGroupRegistry()));

        (await StartThenStopAsync(new ColocationMetricsInitializer(provider))).ShouldBeTrue();
    }

    [Fact]
    public async Task TierStoreRegistered_CreatesMetrics()
    {
        await using var provider = Provider(services => services.AddSingleton(Substitute.For<ITierStore>()));

        (await StartThenStopAsync(new TimeBasedShardingMetricsInitializer(provider))).ShouldBeTrue();
    }

    [Fact]
    public async Task TimeBasedCallbacksRegistered_CreatesMetrics()
    {
        await using var provider = Provider(services =>
            services.AddSingleton(new TimeBasedShardingMetricsCallbacks(() => [], () => null)));

        (await StartThenStopAsync(new TimeBasedShardingMetricsInitializer(provider))).ShouldBeTrue();
    }

    [Fact]
    public async Task InitializersWithoutADependency_AlwaysCreateMetrics()
    {
        (await StartThenStopAsync(new SoftDeleteMetricsInitializer())).ShouldBeTrue();
        (await StartThenStopAsync(new TenancyMetricsInitializer())).ShouldBeTrue();
        (await StartThenStopAsync(new UnitOfWorkMetricsInitializer())).ShouldBeTrue();
    }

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
}
