using System.Reflection;
using System.Reflection.Emit;

using Encina.Compliance.GDPR;
using Encina.UnitTests.Compliance;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

namespace Encina.UnitTests.HostedServices.GDPRHost;

/// <summary>
/// Runs <see cref="GDPRAutoRegistrationHostedService"/> in a real host built through
/// <c>AddEncinaGDPR</c>, with scope validation on (#4305).
/// </summary>
[Trait("Category", "Unit")]
[Trait("Feature", "GDPR")]
public sealed class GDPRAutoRegistrationHostedServiceHostTests
{
    private const int CompletedEvent = 8107;
    private const int SkippedEvent = 8108;

    private readonly ComplianceLogCapture<GDPRAutoRegistrationHostedService> _logger = new();

    [Fact]
    public async Task StartAsync_ScopedRegistryAndScopeValidation_TheHostStartsAndAutoRegisters()
    {
        using var host = BuildHost(services =>
            services.AddScoped<IProcessingActivityRegistry, InMemoryProcessingActivityRegistry>());

        await host.StartAsync();
        await host.StopAsync();

        _logger.Entries.Single(e => e.EventId.Id == CompletedEvent).Message.ShouldContain("ActivitiesRegistered=1");
    }

    [Fact]
    public async Task StartAsync_InMemorySingletonRegistry_AutoRegistersAndStopLogsNoError()
    {
        var hostLog = new ComplianceLogCapture<object>();
        using var host = BuildHost(services => services.AddSingleton<ILoggerProvider>(new CaptureProvider(hostLog)));

        await host.StartAsync();
        await host.StopAsync();

        _logger.Entries.Single(e => e.EventId.Id == CompletedEvent).Message.ShouldContain("ActivitiesRegistered=1");
        hostLog.Entries.ShouldNotBeEmpty();
        hostLog.Entries.ShouldNotContain(e => e.Level >= LogLevel.Error);
        var all = await host.Services.GetRequiredService<IProcessingActivityRegistry>().GetAllActivitiesAsync();
        all.Match(Right: a => a.Count, Left: _ => -1).ShouldBe(1);
    }

    [Fact]
    public async Task StartAsync_ScopedCustomRegistry_SkipsAndDisposesTheScope()
    {
        var registry = Substitute.For<IProcessingActivityRegistry, IAsyncDisposable>();
        using var host = BuildHost(services => services.AddScoped(_ => registry));

        await host.StartAsync();

        _logger.Entries.Single(e => e.EventId.Id == SkippedEvent).Level.ShouldBe(LogLevel.Warning);
        _logger.Entries.ShouldNotContain(e => e.EventId.Id == CompletedEvent);
        await ((IAsyncDisposable)registry).Received(1).DisposeAsync();
        await host.StopAsync();
    }

    // Records what the rest of the host logs, the host lifetime included
    private sealed class CaptureProvider(ILogger logger) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => logger;

        public void Dispose()
        {
        }
    }

    private IHost BuildHost(Action<IServiceCollection> registerRegistry)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.ConfigureContainer(new DefaultServiceProviderFactory(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<ILogger<GDPRAutoRegistrationHostedService>>(_logger);
        builder.Services.AddSingleton<TimeProvider>(new FakeTimeProvider());

        // Registered before AddEncinaGDPR, whose registry default uses TryAdd
        registerRegistry(builder.Services);
        var assembly = BuildAssemblyWithOneActivity();
        builder.Services.AddEncinaGDPR(options =>
        {
            options.ControllerName = "Acme";
            options.ControllerEmail = "privacy@acme.test";
            options.AutoRegisterFromAttributes = true;
            options.AssembliesToScan.Add(assembly);
        });

        return builder.Build();
    }

    // A dynamic assembly holding exactly one type decorated with [ProcessingActivity]
    private static AssemblyBuilder BuildAssemblyWithOneActivity()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName($"GdprHost_{Guid.NewGuid():N}"), AssemblyBuilderAccess.Run);
        var type = assembly.DefineDynamicModule("main")
            .DefineType("GdprHost.Activity", TypeAttributes.Public | TypeAttributes.Class);

        var attributeType = typeof(ProcessingActivityAttribute);
        string[] names =
        [
            nameof(ProcessingActivityAttribute.Purpose),
            nameof(ProcessingActivityAttribute.LawfulBasis),
            nameof(ProcessingActivityAttribute.DataCategories),
            nameof(ProcessingActivityAttribute.DataSubjects),
            nameof(ProcessingActivityAttribute.RetentionDays)
        ];
        object[] values = ["Host test", LawfulBasis.Contract, new[] { "Email" }, new[] { "Customers" }, 30];
        type.SetCustomAttribute(new CustomAttributeBuilder(
            attributeType.GetConstructor(Type.EmptyTypes)!,
            [],
            [.. names.Select(name => attributeType.GetProperty(name)!)],
            values));
        type.CreateType();

        return assembly;
    }
}
