using Encina.Compliance.DPIA;
using Encina.Compliance.DPIA.Abstractions;
using Encina.Compliance.DPIA.Health;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Encina.GuardTests.Compliance.DPIA;

/// <summary>
/// Guard tests for the <see cref="DPIAHealthCheck"/> constructor. The constructor has no argument checks today
/// (tracked in #3807), so the valid-argument path is run and no null-argument exception is pinned.
/// </summary>
[Trait("Category", "Guard")]
public sealed class DPIAHealthCheckGuardTests
{
    [Fact]
    public async Task CheckHealthAsync_ProviderWithoutOptions_ReturnsUnhealthy()
    {
        var provider = new ServiceCollection().BuildServiceProvider();
        var sut = new DPIAHealthCheck(provider, NullLogger<DPIAHealthCheck>.Instance);

        var result = await sut.CheckHealthAsync(CreateContext());

        result.Status.ShouldBe(HealthStatus.Unhealthy);
    }

    [Fact]
    public async Task CheckHealthAsync_OptionsRegisteredWithoutService_ReturnsUnhealthy()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Options.Create(new DPIAOptions()));
        using var provider = services.BuildServiceProvider();
        var sut = new DPIAHealthCheck(provider, NullLogger<DPIAHealthCheck>.Instance);

        var result = await sut.CheckHealthAsync(CreateContext());

        result.Status.ShouldBe(HealthStatus.Unhealthy);
        result.Data.ShouldContainKey("enforcementMode");
    }

    private static HealthCheckContext CreateContext() => new()
    {
        Registration = new HealthCheckRegistration(
            DPIAHealthCheck.DefaultName,
            Substitute.For<IHealthCheck>(),
            null,
            null)
    };
}
