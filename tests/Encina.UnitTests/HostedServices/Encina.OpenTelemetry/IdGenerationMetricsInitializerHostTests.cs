using Encina.OpenTelemetry.IdGeneration;
using Microsoft.Extensions.Hosting;
using static Encina.UnitTests.HostedServices.OpenTelemetryHost.MetricsInitializerHostSupport;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>
/// Issue #4315: <see cref="IdGenerationMetricsInitializer"/> on a real host. It is a one-shot initializer with
/// no iteration, scope or store call, so there is no faulting iteration to drive.
/// </summary>
[Collection(MetricsInitializerHostSupport.CollectionName)]
[Trait("Category", "Unit")]
public sealed class IdGenerationMetricsInitializerHostTests
{
    [Fact]
    public async Task HostStart_PublishesTheIdGenerationInstrumentsAndStopsWithoutWarningOrError()
    {
        using var host = BuildHost<IdGenerationMetricsInitializer>();
        var initializer = OpenTelemetryBHostHarness.Initializer<IdGenerationMetricsInitializer>(host);
        OpenTelemetryBHostHarness.HoldsMetrics(initializer).ShouldBeFalse();

        await host.StartAsync();
        // The instruments below may come from an earlier host; the field is what this start created.
        OpenTelemetryBHostHarness.HoldsMetrics(initializer).ShouldBeTrue();
        var published = PublishedInstruments("encina.id_generation.").Select(instrument => instrument.Name).ToList();
        ShouldNotBeStopping(host);
        await host.StopAsync();

        published.ShouldContain("encina.id_generation.generated_total");
        published.ShouldContain("encina.id_generation.collisions_total");
        published.ShouldContain("encina.id_generation.generation_duration_ms");
        published.ShouldContain("encina.id_generation.sequence_exhausted_total");
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task Stop_WithoutStartOrWithACancelledToken_DoesNotThrow()
    {
        using var host = BuildHost<IdGenerationMetricsInitializer>();
        var service = host.Services.GetServices<IHostedService>().OfType<IdGenerationMetricsInitializer>().Single();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Should.NotThrowAsync(() => service.StopAsync(cancelled.Token));
        await service.StartAsync(CancellationToken.None);
        await Should.NotThrowAsync(() => service.StopAsync(cancelled.Token));
    }
}
