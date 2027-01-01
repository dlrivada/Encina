using Encina.OpenTelemetry.ReferenceTable;
using static Encina.UnitTests.HostedServices.OpenTelemetryHost.OpenTelemetryBHostHarness;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>Issue #4316: <c>ReferenceTableMetricsInitializer</c> on a real host.</summary>
[Trait("Category", "Unit")]
public sealed class ReferenceTableMetricsInitializerHostTests
{
    [Fact]
    public async Task HostStartWithoutCallbacks_CreatesNoMetrics()
    {
        using var host = Build();

        await host.StartAsync();

        HoldsMetrics(Initializer<ReferenceTableMetricsInitializer>(host)).ShouldBeFalse();
        ShouldNotBeStopping(host);
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task HostStartWithCallbacks_RegistersTheReferenceTableGauges()
    {
        var reads = 0;
        var callbacks = new ReferenceTableMetricsCallbacks(
            () => 0,
            () =>
            {
                Interlocked.Increment(ref reads);
                return [];
            });
        using var host = Build(s => s.AddSingleton(callbacks));
        await host.StartAsync();

        ObserveEncinaGauges();

        reads.ShouldBeGreaterThan(0);
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }
}
