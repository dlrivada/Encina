using Encina.OpenTelemetry.BulkOperations;
using Microsoft.Extensions.Hosting;
using static Encina.UnitTests.HostedServices.OpenTelemetryHost.MetricsInitializerHostSupport;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>
/// Issue #4315: <see cref="BulkOperationsMetricsInitializer"/> on a real host. It is a one-shot initializer, with no loop, no
/// scope and no store call, so the host tests prove that it starts and stops on the host, that stopping
/// does not log a failure and that the host can run it again.
/// </summary>
[Trait("Category", "Unit")]
public sealed class BulkOperationsMetricsInitializerHostTests
{
    [Fact]
    public async Task HostStartAndStop_CompletesWithoutWarningOrError()
    {
        using var host = BuildHost<BulkOperationsMetricsInitializer>();

        await host.StartAsync();
        ShouldNotBeStopping(host);
        await host.StopAsync();

        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task StopWithACancelledToken_DoesNotThrowBecauseNothingIsAwaited()
    {
        using var host = BuildHost<BulkOperationsMetricsInitializer>();
        await host.StartAsync();
        var service = host.Services.GetServices<IHostedService>().OfType<BulkOperationsMetricsInitializer>().Single();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Should.NotThrowAsync(() => service.StopAsync(cancelled.Token));

        await host.StopAsync();
    }

    [Fact]
    public async Task StartAfterStop_RunsTheInitializerAgain()
    {
        using var host = BuildHost<BulkOperationsMetricsInitializer>();
        var service = host.Services.GetServices<IHostedService>().OfType<BulkOperationsMetricsInitializer>().Single();

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);
        await Should.NotThrowAsync(() => service.StartAsync(CancellationToken.None));
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StopWithoutStart_DoesNotThrow()
    {
        using var host = BuildHost<BulkOperationsMetricsInitializer>();
        var service = host.Services.GetServices<IHostedService>().OfType<BulkOperationsMetricsInitializer>().Single();

        await Should.NotThrowAsync(() => service.StopAsync(CancellationToken.None));
    }

    [Fact]
    public async Task TwoHostsInOneProcess_BothStartOnTheSharedMeter()
    {
        using var first = BuildHost<BulkOperationsMetricsInitializer>();
        using var second = BuildHost<BulkOperationsMetricsInitializer>();

        await first.StartAsync();
        await second.StartAsync();

        ShouldNotBeStopping(first);
        ShouldNotBeStopping(second);
        await second.StopAsync();
        await first.StopAsync();
    }
}