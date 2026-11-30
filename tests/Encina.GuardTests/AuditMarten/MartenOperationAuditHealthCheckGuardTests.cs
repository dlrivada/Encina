#pragma warning disable CA2012 // NSubstitute ValueTask stubbing pattern

using Encina.Audit.Marten.Crypto;
using Encina.Audit.Marten.Health;

using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Encina.GuardTests.AuditMarten;

public class MartenOperationAuditHealthCheckGuardTests
{
    private static readonly HealthCheckContext Context = new();

    [Fact]
    public void Constructor_NullServiceProvider_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new MartenOperationAuditHealthCheck(null!))
            .ParamName.ShouldBe("serviceProvider");
    }

    [Fact]
    public async Task CheckHealthAsync_NoKeyProvider_ReturnsUnhealthy()
    {
        var sut = new MartenOperationAuditHealthCheck(new ServiceCollection().BuildServiceProvider());

        var result = await sut.CheckHealthAsync(Context);

        result.Status.ShouldBe(HealthStatus.Unhealthy);
    }

    [Fact]
    public async Task CheckHealthAsync_KeyProviderWithoutKeys_ReturnsDegraded()
    {
        var sut = HealthCheckWith(provider =>
            provider.GetActiveKeysAsync(Arg.Any<CancellationToken>())
                .Returns(ValueTask.FromResult(
                    LanguageExt.Prelude.Right<EncinaError, IReadOnlyList<TemporalKeyInfo>>([]))));

        var result = await sut.CheckHealthAsync(Context);

        result.Status.ShouldBe(HealthStatus.Degraded);
    }

    [Fact]
    public async Task CheckHealthAsync_KeyProviderReturnsLeft_ReturnsDegradedWithTheErrorCode()
    {
        var sut = HealthCheckWith(provider =>
            provider.GetActiveKeysAsync(Arg.Any<CancellationToken>())
                .Returns(ValueTask.FromResult<Either<EncinaError, IReadOnlyList<TemporalKeyInfo>>>(
                    EncinaErrors.Create("test.failed", "internal detail")))
        );

        var result = await sut.CheckHealthAsync(Context);

        result.Status.ShouldBe(HealthStatus.Degraded);
        result.Data["error"].ShouldBe("test.failed");
    }

    [Fact]
    public async Task CheckHealthAsync_KeyProviderThrows_ReturnsUnhealthyWithoutTheMessage()
    {
        var sut = HealthCheckWith(provider =>
            provider.GetActiveKeysAsync(Arg.Any<CancellationToken>())
                .Returns<ValueTask<Either<EncinaError, IReadOnlyList<TemporalKeyInfo>>>>(
                    _ => throw new InvalidOperationException("secret detail")));

        var result = await sut.CheckHealthAsync(Context);

        result.Status.ShouldBe(HealthStatus.Unhealthy);
        result.Description!.ShouldNotContain("secret detail");
    }

    private static MartenOperationAuditHealthCheck HealthCheckWith(Action<ITemporalKeyProvider> configure)
    {
        var provider = Substitute.For<ITemporalKeyProvider>();
        configure(provider);
        var services = new ServiceCollection().AddSingleton(provider).BuildServiceProvider();
        return new MartenOperationAuditHealthCheck(services);
    }
}
