using Encina.OpenTelemetry.Migrations;
using Encina.Sharding.Migrations;
using static Encina.UnitTests.HostedServices.OpenTelemetryHost.OpenTelemetryBHostHarness;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>Issue #4316: <c>MigrationMetricsInitializer</c> on a real host.</summary>
[Trait("Category", "Unit")]
public sealed class MigrationMetricsInitializerHostTests
{
    [Fact]
    public async Task HostStartWithoutACoordinatorOrCallbacks_CreatesNoMetrics()
    {
        using var host = Build();

        await host.StartAsync();

        HoldsMetrics(Initializer<MigrationMetricsInitializer>(host)).ShouldBeFalse();
        ShouldNotBeStopping(host);
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task HostStartWithCallbacks_RegistersTheDriftGauge()
    {
        var reads = 0;
        var callbacks = new MigrationMetricsCallbacks(() => Interlocked.Increment(ref reads));
        using var host = Build(s => s.AddSingleton(callbacks));
        await host.StartAsync();

        ObserveEncinaGauges();

        reads.ShouldBeGreaterThan(0);
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task HostStartWithTheScopedCoordinator_UnderScopeValidation_Starts()
    {
        using var host = Build(s => s.AddEncinaShardMigrationCoordination());

        await host.StartAsync();

        HoldsMetrics(Initializer<MigrationMetricsInitializer>(host)).ShouldBeTrue();
        ShouldNotBeStopping(host);
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task HostStartWithACoordinatorWhoseProviderServicesAreMissing_Starts()
    {
        using var host = Build(
            s => s.AddEncinaShardMigrationCoordination(),
            validateScopes: false,
            validateOnBuild: false);

        await host.StartAsync();

        HoldsMetrics(Initializer<MigrationMetricsInitializer>(host)).ShouldBeTrue();
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }
}
