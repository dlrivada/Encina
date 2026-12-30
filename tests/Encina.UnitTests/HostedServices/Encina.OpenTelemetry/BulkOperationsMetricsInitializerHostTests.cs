using Encina.OpenTelemetry.BulkOperations;
using Microsoft.Extensions.Hosting;
using static Encina.UnitTests.HostedServices.OpenTelemetryHost.MetricsInitializerHostSupport;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>
/// Issue #4315: <see cref="BulkOperationsMetricsInitializer"/> on a real host. It is a one-shot initializer with
/// no iteration, scope or store call, so there is no faulting iteration to drive.
/// </summary>
[Collection(MetricsInitializerHostSupport.CollectionName)]
[Trait("Category", "Unit")]
public sealed class BulkOperationsMetricsInitializerHostTests
{
    [Fact]
    public async Task HostStart_PublishesTheBulkInstrumentsAndStopsWithoutWarningOrError()
    {
        using var host = BuildHost<BulkOperationsMetricsInitializer>();

        await host.StartAsync();
        var published = PublishedInstruments("encina.bulk.");
        ShouldNotBeStopping(host);
        await host.StopAsync();

        published.ShouldContain("encina.bulk.operations_total");
        published.ShouldContain("encina.bulk.rows_affected_total");
        published.ShouldContain("encina.bulk.operation_duration_ms");
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task Stop_WithoutStartOrWithACancelledToken_DoesNotThrow()
    {
        using var host = BuildHost<BulkOperationsMetricsInitializer>();
        var service = host.Services.GetServices<IHostedService>().OfType<BulkOperationsMetricsInitializer>().Single();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Should.NotThrowAsync(() => service.StopAsync(cancelled.Token));
        await service.StartAsync(CancellationToken.None);
        await Should.NotThrowAsync(() => service.StopAsync(cancelled.Token));
    }
}
