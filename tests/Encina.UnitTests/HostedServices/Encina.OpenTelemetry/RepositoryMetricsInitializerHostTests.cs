using Encina.OpenTelemetry.Repository;
using static Encina.UnitTests.HostedServices.OpenTelemetryHost.OpenTelemetryBHostHarness;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>Issue #4316: <c>RepositoryMetricsInitializer</c> on a real host; it has no optional dependency.</summary>
[Trait("Category", "Unit")]
public sealed class RepositoryMetricsInitializerHostTests
{
    [Fact]
    public async Task HostStartAndStop_CreatesTheMetricsAndReleasesThem()
    {
        using var host = Build();
        var initializer = Initializer<RepositoryMetricsInitializer>(host);

        await host.StartAsync();
        HoldsMetrics(initializer).ShouldBeTrue();
        ShouldNotBeStopping(host);
        await host.StopAsync();

        HoldsMetrics(initializer).ShouldBeFalse();
        ShouldHaveLoggedNoWarningOrError(host);
    }
}
