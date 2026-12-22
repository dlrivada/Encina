using Encina.Security.Audit;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace Encina.UnitTests.HostedServices.SecurityAuditHost;

/// <summary>
/// Issue #4319: the audit masking validator on a real host is fail-closed. It refuses a configuration that would
/// audit unmasked payloads without the explicit opt-out, before any hosted service starts.
/// </summary>
[Trait("Category", "Unit")]
public sealed class OperationAuditMaskingStartupValidatorHostTests
{
    private const int RunsWithoutMasker = 50211;

    [Fact]
    public async Task NoMasker_RefusesStartup_BeforeAnyHostedServiceStarts()
    {
        var probe = new ProbeHostedService();
        using var host = Build(services =>
        {
            services.AddHostedService(_ => probe);
            services.AddEncinaAudit();
        });

        var ex = await Should.ThrowAsync<InvalidOperationException>(() => host.StartAsync());

        ex.Message.ShouldContain("requires an IPiiMasker");
        probe.Started.ShouldBeFalse();
    }

    [Fact]
    public async Task NullPiiMaskerWithoutTheOptOut_RefusesStartup()
    {
        using var host = Build(services =>
        {
            services.AddSingleton<IPiiMasker, NullPiiMasker>();
            services.AddEncinaAudit();
        });

        await Should.ThrowAsync<InvalidOperationException>(() => host.StartAsync());
    }

    [Fact]
    public async Task RealMasker_Starts_WithoutAWarning()
    {
        using var host = Build(services =>
        {
            services.AddSingleton<IPiiMasker, DefaultSensitiveDataRedactor>();
            services.AddEncinaAudit();
        });

        await host.StartAsync();
        await host.StopAsync();

        host.Services.GetFakeLogCollector().GetSnapshot().ShouldNotContain(r => r.Id.Id == RunsWithoutMasker);
    }

    [Fact]
    public async Task ExplicitOptOut_Starts_AndLogsAWarning()
    {
        using var host = Build(services => services.AddEncinaAudit(o => o.AllowUnmaskedPayloads = true));

        await host.StartAsync();
        await host.StopAsync();

        host.Services.GetFakeLogCollector().GetSnapshot()
            .Single(r => r.Id.Id == RunsWithoutMasker).Level.ShouldBe(LogLevel.Warning);
    }

    [Theory]
    [InlineData("false")]
    [InlineData("")] // .NET 11: an empty value in a later provider overrides the earlier one
    public async Task OptOutOverriddenByALaterConfigurationProvider_DoesNotStartUnmasked(string later)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("Audit:AllowUnmaskedPayloads", "true")])
            .AddInMemoryCollection([new("Audit:AllowUnmaskedPayloads", later)])
            .Build();
        using var host = Build(services =>
        {
            services.AddEncinaAudit(o => o.AllowUnmaskedPayloads = true);
            services.Configure<OperationAuditOptions>(configuration.GetSection("Audit"));
        });

        // "false" is refused by the validator; an empty value cannot be bound to a bool and fails the options build.
        await Should.ThrowAsync<InvalidOperationException>(() => host.StartAsync());
    }

    // No ValidateOnBuild: the container would refuse the missing masker first, and these tests are about what the
    // validator does in a host with the default provider options.
    private static IHost Build(Action<IServiceCollection> register)
    {
        return new HostBuilder()
            .UseDefaultServiceProvider(options => options.ValidateScopes = true)
            .ConfigureServices(services =>
            {
                services.AddLogging(logging => logging.AddFakeLogging());
                register(services);
            })
            .Build();
    }

    private sealed class ProbeHostedService : IHostedService
    {
        public bool Started { get; private set; }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            Started = true;
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
