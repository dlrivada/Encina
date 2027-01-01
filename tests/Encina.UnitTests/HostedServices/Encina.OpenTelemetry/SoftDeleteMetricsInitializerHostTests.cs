using Encina.OpenTelemetry.SoftDelete;
using static Encina.UnitTests.HostedServices.OpenTelemetryHost.OpenTelemetryBHostHarness;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>
/// Issue #4317: <c>SoftDeleteMetricsInitializer</c> on a real host. It runs once at start and has no
/// optional dependency, so there is no iteration to fail and no present or absent case.
/// </summary>
[Trait("Category", "Unit")]
public sealed class SoftDeleteMetricsInitializerHostTests
{
    [Fact]
    public async Task HostStartAndStop_CreatesTheMetricsAndReleasesThem()
    {
        using var host = Build();
        var initializer = Initializer<SoftDeleteMetricsInitializer>(host);

        await host.StartAsync();
        HoldsMetrics(initializer).ShouldBeTrue();
        ShouldNotBeStopping(host);
        await host.StopAsync();

        HoldsMetrics(initializer).ShouldBeFalse();
        ShouldHaveLoggedNoWarningOrError(host);
    }
}
