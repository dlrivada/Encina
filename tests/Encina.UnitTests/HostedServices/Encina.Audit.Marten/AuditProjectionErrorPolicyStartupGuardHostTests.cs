using Encina.Audit.Marten;
using Encina.Audit.Marten.Projections;

using Marten;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

namespace Encina.UnitTests.HostedServices.AuditMartenHost;

/// <summary>
/// Issue #4295: the projection error-policy guard on a real host. It is a startup configuration check, not a loop: it
/// refuses the start on purpose, before any hosted service starts.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Provider", "Marten")]
public sealed class AuditProjectionErrorPolicyStartupGuardHostTests
{
    [Fact]
    public async Task SkippingFlags_HostStartFailsWithTheFailureMessage_BeforeAnyHostedServiceStarts()
    {
        var other = Substitute.For<IHostedService>();
        using var host = BuildHost(new StoreOptions(), allowSkipped: false, other);

        var ex = await Should.ThrowAsync<InvalidOperationException>(() => host.StartAsync());

        ex.Message.ShouldStartWith(AuditProjectionErrorPolicyStartupGuard.FailureMessage);
        await other.DidNotReceive().StartAsync(Arg.Any<CancellationToken>());
        Records(host).ShouldContain(r => r.Id.Id == 11341 && r.Level == LogLevel.Error);
    }

    [Fact]
    public async Task SkippingFlagsWithTheOptOut_HostStartsAndLogsTheOptOut()
    {
        using var host = BuildHost(new StoreOptions(), allowSkipped: true);

        await host.StartAsync();
        await host.StopAsync();

        var entry = Records(host).Single(r => r.Id.Id == 11340);
        entry.Level.ShouldBe(LogLevel.Warning);
        entry.Message.ShouldContain(nameof(MartenOperationAuditOptions.AllowSkippedProjectionErrors));
    }

    [Fact]
    public async Task CleanFlags_HostStartsWithoutAWarning()
    {
        var options = new StoreOptions();
        options.Projections.Errors.SkipApplyErrors = false;
        options.Projections.Errors.SkipSerializationErrors = false;
        options.Projections.RebuildErrors.SkipApplyErrors = false;
        options.Projections.RebuildErrors.SkipSerializationErrors = false;
        using var host = BuildHost(options, allowSkipped: false);

        await host.StartAsync();
        await host.StopAsync();

        Records(host).ShouldNotContain(r => r.Id.Id >= 11340 && r.Id.Id <= 11342);
    }

    private static IHost BuildHost(StoreOptions storeOptions, bool allowSkipped, IHostedService? other = null)
    {
        var store = Substitute.For<IDocumentStore>();
        store.Options.Returns(storeOptions);

        return new HostBuilder()
            .ConfigureServices(services =>
            {
                services.AddLogging(logging => logging.AddFakeLogging());
                services.AddSingleton(store);
                services.Configure<MartenOperationAuditOptions>(o => o.AllowSkippedProjectionErrors = allowSkipped);
                if (other is not null)
                {
                    services.AddSingleton(other);
                }

                services.AddHostedService<AuditProjectionErrorPolicyStartupGuard>();
            })
            .Build();
    }

    private static IReadOnlyList<FakeLogRecord> Records(IHost host) =>
        host.Services.GetFakeLogCollector().GetSnapshot();
}
