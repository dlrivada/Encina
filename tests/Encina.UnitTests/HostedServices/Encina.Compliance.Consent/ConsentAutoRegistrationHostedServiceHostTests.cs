using System.Reflection;
using System.Reflection.Emit;

using Encina.Compliance.Consent;
using Encina.Compliance.Consent.Aggregates;
using Encina.Compliance.Consent.ReadModels;
using Encina.Marten;
using Encina.Marten.Projections;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

namespace Encina.UnitTests.HostedServices.ConsentHost;

/// <summary>
/// Runs <c>ConsentAutoRegistrationHostedService</c> in a real host, registered through the public
/// <c>AddEncinaConsent</c>: the one-shot start-up validation succeeds or fails as designed, a
/// cancelled start propagates and stopping the host never throws (#4302).
/// </summary>
[Trait("Category", "Unit")]
[Trait("Feature", "Consent")]
public sealed class ConsentAutoRegistrationHostedServiceHostTests
{
    private const int CompletedEvent = 8240;
    private const int UnknownPurposeEvent = 8241;
    private const int FailedEvent = 8242;
    private const int SkippedEvent = 8243;

    private const string KnownPurpose = "marketing";
    private const string UnknownPurpose = "profiling";

    [Fact]
    public async Task StartAndStop_EveryPurposeIsDefined_LogsTheScanAndNoError()
    {
        using var host = BuildHost(BuildAssembly(KnownPurpose), failOnUnknownPurpose: true);

        await host.StartAsync();
        await host.StopAsync();

        var records = Records(host);
        records.Single(r => r.Id.Id == CompletedEvent).Message
            .ShouldContain("PurposesDiscovered=1, AssembliesScanned=1");
        records.ShouldNotContain(r => r.Id.Id == UnknownPurposeEvent);
        records.ShouldNotContain(r => r.Level >= LogLevel.Error);
    }

    [Fact]
    public async Task StartAsync_UnknownPurposeWithoutFailOnUnknownPurpose_StartsAndWarns()
    {
        using var host = BuildHost(BuildAssembly(UnknownPurpose), failOnUnknownPurpose: false);

        await host.StartAsync();
        await host.StopAsync();

        var records = Records(host);
        var warning = records.Single(r => r.Id.Id == UnknownPurposeEvent);
        warning.Level.ShouldBe(LogLevel.Warning);
        warning.Message.ShouldContain(UnknownPurpose);
        records.ShouldNotContain(r => r.Level >= LogLevel.Error);
    }

    [Fact]
    public async Task StartAsync_UnknownPurposeWithFailOnUnknownPurpose_FailsTheStartAndStopDoesNotThrow()
    {
        using var host = BuildHost(BuildAssembly(UnknownPurpose), failOnUnknownPurpose: true);

        var failure = await Should.ThrowAsync<InvalidOperationException>(() => host.StartAsync());

        failure.Message.ShouldContain(UnknownPurpose);
        failure.Message.ShouldContain("FailOnUnknownPurpose");
        var logged = Records(host).Single(r => r.Id.Id == FailedEvent);
        logged.Level.ShouldBe(LogLevel.Error);
        logged.Message.ShouldContain("UnknownPurposeCount=1");

        await Should.NotThrowAsync(() => host.StopAsync());
    }

    [Fact]
    public async Task StartAsync_WithACancelledToken_PropagatesTheCancellationAndNoScanRuns()
    {
        using var host = BuildHost(BuildAssembly(UnknownPurpose), failOnUnknownPurpose: true);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => host.StartAsync(cancellation.Token));

        var records = Records(host);
        records.ShouldNotContain(r => r.Id.Id == CompletedEvent || r.Id.Id == FailedEvent);
        records.ShouldNotContain(r => r.Level >= LogLevel.Error);
    }

    [Fact]
    public async Task StartAsync_AutoRegistrationTurnedOffAfterRegistration_SkipsTheScan()
    {
        using var host = BuildHost(
            BuildAssembly(UnknownPurpose),
            failOnUnknownPurpose: true,
            configureServices: services => services.Configure<ConsentOptions>(
                options => options.AutoRegisterFromAttributes = false));

        await host.StartAsync();
        await host.StopAsync();

        var records = Records(host);
        records.Single(r => r.Id.Id == SkippedEvent).Level.ShouldBe(LogLevel.Debug);
        records.ShouldNotContain(r => r.Id.Id == CompletedEvent);
        records.ShouldNotContain(r => r.Level >= LogLevel.Error);
    }

    private static IReadOnlyList<FakeLogRecord> Records(IHost host) =>
        host.Services.GetFakeLogCollector().GetSnapshot();

    private static IHost BuildHost(
        Assembly assembly,
        bool failOnUnknownPurpose,
        Action<IServiceCollection>? configureServices = null)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.ConfigureContainer(new DefaultServiceProviderFactory(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Debug);
        builder.Logging.AddFakeLogging();
        builder.Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        builder.Services.AddScoped(_ => Substitute.For<IAggregateRepository<ConsentAggregate>>());
        builder.Services.AddScoped(_ => Substitute.For<IReadModelRepository<ConsentReadModel>>());
        builder.Services.AddEncinaConsent(options =>
        {
            options.DefinePurpose(KnownPurpose);
            options.FailOnUnknownPurpose = failOnUnknownPurpose;
            options.AssembliesToScan.Add(assembly);
        });
        configureServices?.Invoke(builder.Services);

        return builder.Build();
    }

    // A dynamic assembly holding exactly one [RequireConsent(purpose)] type
    private static AssemblyBuilder BuildAssembly(string purpose)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName($"ConsentHost_{Guid.NewGuid():N}"), AssemblyBuilderAccess.Run);
        var type = assembly.DefineDynamicModule("main")
            .DefineType("ConsentHost.Request", TypeAttributes.Public | TypeAttributes.Class);
        type.SetCustomAttribute(new CustomAttributeBuilder(
            typeof(RequireConsentAttribute).GetConstructor([typeof(string[])])!,
            [new[] { purpose }]));
        type.CreateType();

        return assembly;
    }
}
