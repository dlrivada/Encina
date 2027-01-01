using Encina.SignalR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;

namespace Encina.UnitTests.HostedServices.SignalRHost;

/// <summary>
/// Host tests for <see cref="SignalRAllowListStartupCheck"/>: the service is registered through
/// <c>AddEncinaSignalR</c> and run by a real <see cref="IHost"/> with a mapped hub. It works in
/// <see cref="IHostedLifecycleService.StartingAsync"/> and <see cref="IHostedLifecycleService.StartedAsync"/>
/// only; it has no background loop, scope or timer.
/// </summary>
public sealed class SignalRAllowListStartupCheckHostTests
{
    private const int AnonymousTypeAllowedEventId = 40512;
    private const int EmptyAllowListEventId = 40513;

    [Fact]
    public async Task ValidConfiguration_HostStartsLogsAnonymousEntryOnceAndStopsWithoutError()
    {
        await using var app = BuildApp(options => options
            .AllowRequest<HostCommand>()
            .AllowNotification<HostNotification>(allowAnonymous: true));

        await app.StartAsync();

        var record = ServiceRecords(app).ShouldHaveSingleItem();
        record.Id.Id.ShouldBe(AnonymousTypeAllowedEventId);
        record.GetStructuredStateValue("TypeName").ShouldBe(typeof(HostNotification).FullName);
        Should.Throw<InvalidOperationException>(
            () => app.Services.GetRequiredService<IOptions<SignalROptions>>().Value.AllowRequest<LateCommand>());

        await app.StopAsync();

        AssertStoppedCleanly(app, expectedServiceRecords: 1);
    }

    [Fact]
    public async Task EmptyAllowListWithMappedEncinaHub_HostStartsWarnsOnceAndStopsWithoutError()
    {
        await using var app = BuildApp(_ => { });

        await app.StartAsync();

        var warning = ServiceRecords(app).ShouldHaveSingleItem();
        warning.Id.Id.ShouldBe(EmptyAllowListEventId);
        warning.Level.ShouldBe(LogLevel.Warning);

        await app.StopAsync();

        AssertStoppedCleanly(app, expectedServiceRecords: 1);
    }

    [Fact]
    public async Task DuplicateRegistration_HostStartFailsBeforeAnyHostedServiceStarts()
    {
        var probe = new ProbeHostedService();
        await using var app = BuildApp(
            options => options.AllowRequest<HostCommand>().AllowRequest<HostCommand>(),
            probe);

        var exception = await Should.ThrowAsync<InvalidOperationException>(() => app.StartAsync());

        exception.Message.ShouldContain("already registered");
        probe.Started.ShouldBeFalse();
        ServiceRecords(app).ShouldBeEmpty();
    }

    [Fact]
    public async Task UnsupportedRequestType_HostStartFailsBeforeAnyHostedServiceStarts()
    {
        var probe = new ProbeHostedService();
        await using var app = BuildApp(options => options.AllowRequest(typeof(string)), probe);

        var exception = await Should.ThrowAsync<ArgumentException>(() => app.StartAsync());

        exception.ParamName.ShouldBe("requestType");
        probe.Started.ShouldBeFalse();
        ServiceRecords(app).ShouldBeEmpty();
    }

    private static WebApplication BuildApp(Action<SignalROptions> configure, ProbeHostedService? probe = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Host.UseDefaultServiceProvider(options =>
        {
            options.ValidateOnBuild = true;
            options.ValidateScopes = true;
        });
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Information);
        builder.Services.AddFakeLogging();

        builder.Services.AddSignalR();
        builder.Services.AddEncinaSignalR(configure);
        if (probe is not null)
        {
            builder.Services.AddSingleton<IHostedService>(probe);
        }

        var app = builder.Build();
        app.MapHub<HostHub>("/encina");
        return app;
    }

    private static void AssertStoppedCleanly(WebApplication app, int expectedServiceRecords)
    {
        app.Lifetime.ApplicationStopped.IsCancellationRequested.ShouldBeTrue();
        ServiceRecords(app).Count.ShouldBe(expectedServiceRecords);
        Records(app).ShouldNotContain(record => record.Level >= LogLevel.Error);
    }

    private static List<FakeLogRecord> ServiceRecords(WebApplication app) =>
        [.. Records(app).Where(record => record.Category == typeof(SignalRAllowListStartupCheck).FullName)];

    private static IReadOnlyList<FakeLogRecord> Records(WebApplication app) =>
        app.Services.GetRequiredService<FakeLogCollector>().GetSnapshot();

    private sealed class HostHub(IEncina encina, IOptions<SignalROptions> options, ILogger<HostHub> logger)
        : EncinaHub(encina, options, logger);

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

    public sealed record HostCommand : ICommand<string>;

    public sealed record LateCommand : ICommand<string>;

    public sealed record HostNotification : INotification;
}
