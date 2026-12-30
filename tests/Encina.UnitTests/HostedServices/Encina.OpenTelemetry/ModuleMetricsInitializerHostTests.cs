using Encina.Modules.Diagnostics;
using Encina.OpenTelemetry.Modules;
using static Encina.UnitTests.HostedServices.OpenTelemetryHost.OpenTelemetryBHostHarness;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>Issue #4316: <c>ModuleMetricsInitializer</c> on a real host.</summary>
[Trait("Category", "Unit")]
public sealed class ModuleMetricsInitializerHostTests
{
    [Fact]
    public async Task HostStartWithoutCallbacks_CreatesTheCountersAndStops()
    {
        using var host = Build();

        await host.StartAsync();

        HoldsMetrics(Initializer<ModuleMetricsInitializer>(host)).ShouldBeTrue();
        ShouldNotBeStopping(host);
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task HostStartWithCallbacks_RegistersTheActiveModulesGauge()
    {
        var reads = 0;
        var callbacks = new ModuleMetricsCallbacks(() => Interlocked.Increment(ref reads));
        using var host = Build(s => s.AddSingleton(callbacks));
        await host.StartAsync();

        ObserveEncinaGauges();

        reads.ShouldBeGreaterThan(0);
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }
}
