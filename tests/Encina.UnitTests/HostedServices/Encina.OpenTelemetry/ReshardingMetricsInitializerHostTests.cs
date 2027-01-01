using Encina.OpenTelemetry.Resharding;
using Encina.Sharding;
using Encina.Sharding.Resharding;
using static Encina.UnitTests.HostedServices.OpenTelemetryHost.OpenTelemetryBHostHarness;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>Issue #4316: <c>ReshardingMetricsInitializer</c> on a real host.</summary>
[Trait("Category", "Unit")]
public sealed class ReshardingMetricsInitializerHostTests
{
    private sealed class Order : IShardable
    {
        public string GetShardKey() => "order";
    }

    [Fact]
    public async Task HostStartWithoutAnOrchestratorOrCallbacks_CreatesNoMetrics()
    {
        using var host = Build();

        await host.StartAsync();

        HoldsMetrics(Initializer<ReshardingMetricsInitializer>(host)).ShouldBeFalse();
        ShouldNotBeStopping(host);
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task HostStartWithCallbacks_RegistersTheReshardingGauges()
    {
        var reads = 0;
        var callbacks = new ReshardingMetricsCallbacks(
            () => Interlocked.Increment(ref reads),
            () => 0.0,
            () => 0);
        using var host = Build(s => s.AddSingleton(callbacks));
        await host.StartAsync();

        ObserveEncinaGauges();

        reads.ShouldBeGreaterThan(0);
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task HostStartWithAnOrchestrator_CreatesTheMetrics()
    {
        using var host = Build(s => s.AddSingleton(Substitute.For<IReshardingOrchestrator>()));

        await host.StartAsync();

        HoldsMetrics(Initializer<ReshardingMetricsInitializer>(host)).ShouldBeTrue();
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task HostStartWithAnOrchestratorThatCannotBeConstructed_Starts()
    {
        using var host = Build(s => s.AddSingleton<IReshardingOrchestrator>(
            _ => throw new InvalidOperationException("missing dependency")));

        await host.StartAsync();

        HoldsMetrics(Initializer<ReshardingMetricsInitializer>(host)).ShouldBeTrue();
        ShouldNotBeStopping(host);
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task HostStartWithReshardingRegisteredByAddEncinaSharding_Starts()
    {
        // ValidateOnBuild is off: the orchestrator registration itself is unbuildable today (#5208),
        // so a validated build fails before any hosted service runs.
        using var host = Build(
            s => s.AddEncinaSharding<Order>(o => o
                .UseHashRouting()
                .AddShard("shard-0", "Server=a")
                .AddShard("shard-1", "Server=b")
                .WithResharding()),
            validateOnBuild: false);

        await host.StartAsync();

        HoldsMetrics(Initializer<ReshardingMetricsInitializer>(host)).ShouldBeTrue();
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }
}
