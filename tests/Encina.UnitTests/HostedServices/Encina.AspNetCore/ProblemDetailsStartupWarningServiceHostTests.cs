using Encina.AspNetCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

namespace Encina.UnitTests.HostedServices.AspNetCoreHost;

/// <summary>
/// Host tests for <see cref="ProblemDetailsStartupWarningService"/>: the service is registered through
/// <c>AddEncinaAspNetCore</c> and run by a real <see cref="IHost"/>. It logs once in
/// <see cref="IHostedService.StartAsync"/> and has no background loop, scope or timer.
/// </summary>
public sealed class ProblemDetailsStartupWarningServiceHostTests
{
    private const int OptionIgnoredEventId = 205;
    private const int OptionHonouredEventId = 206;

    [Theory]
    [InlineData("Production", OptionIgnoredEventId)]
    [InlineData("Staging", OptionIgnoredEventId)]
    [InlineData("Development", OptionHonouredEventId)]
    public async Task OptionOn_HostStartsWarnsOnceAndStopsWithoutError(string environment, int expectedEventId)
    {
        using var host = BuildHost(environment, includeErrorMessage: true);

        await host.StartAsync();

        var warning = ServiceRecords(host).ShouldHaveSingleItem();
        warning.Level.ShouldBe(LogLevel.Warning);
        warning.Id.Id.ShouldBe(expectedEventId);

        await host.StopAsync();

        AssertStoppedCleanly(host, expectedServiceRecords: 1);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task OptionOff_HostStartsAndStopsWithoutLoggingTheWarning(string environment)
    {
        using var host = BuildHost(environment, includeErrorMessage: false);

        await host.StartAsync();
        await host.StopAsync();

        AssertStoppedCleanly(host, expectedServiceRecords: 0);
    }

    private static IHost BuildHost(string environment, bool includeErrorMessage)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = environment });
        builder.ConfigureContainer(new DefaultServiceProviderFactory(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Information);
        builder.Services.AddFakeLogging();
        builder.Services.AddSingleton<TimeProvider>(new FakeTimeProvider());

        builder.Services.AddEncinaAspNetCore(options => options.IncludeErrorMessageInProblemDetails = includeErrorMessage);

        return builder.Build();
    }

    private static void AssertStoppedCleanly(IHost host, int expectedServiceRecords)
    {
        host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopped.IsCancellationRequested.ShouldBeTrue();
        ServiceRecords(host).Count.ShouldBe(expectedServiceRecords);
        Records(host).ShouldNotContain(record => record.Level >= LogLevel.Error);
    }

    private static List<FakeLogRecord> ServiceRecords(IHost host) =>
        [.. Records(host).Where(record => record.Category == typeof(ProblemDetailsStartupWarningService).FullName)];

    private static IReadOnlyList<FakeLogRecord> Records(IHost host) =>
        host.Services.GetRequiredService<FakeLogCollector>().GetSnapshot();
}
