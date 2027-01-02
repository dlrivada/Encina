using Encina.OpenTelemetry.Sharding;
using Encina.Sharding;
using Encina.Sharding.Colocation;
using static Encina.UnitTests.HostedServices.OpenTelemetryHost.OpenTelemetryBHostHarness;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>
/// Issue #4317: <c>ColocationMetricsInitializer</c> on a real host. It runs once at start, so there is
/// no iteration to fail; its optional dependency is the <see cref="ColocationGroupRegistry"/>.
/// </summary>
[Trait("Category", "Unit")]
public sealed class ColocationMetricsInitializerHostTests
{
    private sealed class ColocationHostOrder;

    [Fact]
    public async Task HostStartWithoutRegistry_CreatesNoMetrics()
    {
        using var host = Build();
        var initializer = Initializer<ColocationMetricsInitializer>(host);

        await host.StartAsync();

        HoldsMetrics(initializer).ShouldBeFalse();
        ShouldNotBeStopping(host);
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task HostStartWithSharding_CreatesTheMetricsAndReleasesThem()
    {
        using var host = Build(services => services.AddEncinaSharding<ColocationHostOrder>(options =>
            options.UseHashRouting().AddShard("shard-1", "Server=shard1")));
        var initializer = Initializer<ColocationMetricsInitializer>(host);
        host.Services.GetService<ColocationGroupRegistry>().ShouldNotBeNull();

        await host.StartAsync();
        HoldsMetrics(initializer).ShouldBeTrue();
        ShouldNotBeStopping(host);
        await host.StopAsync();

        HoldsMetrics(initializer).ShouldBeFalse();
        ShouldHaveLoggedNoWarningOrError(host);
    }
}
