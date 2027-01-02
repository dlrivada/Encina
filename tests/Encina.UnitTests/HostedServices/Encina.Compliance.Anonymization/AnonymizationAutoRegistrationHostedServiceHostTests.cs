using System.Collections.Concurrent;
using System.Reflection;
using System.Reflection.Emit;

using Encina.Compliance.Anonymization;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Shouldly;

namespace Encina.UnitTests.HostedServices.AnonymizationHost;

/// <summary>
/// Runs the anonymization auto-registration hosted service in a real host, registered through
/// <c>AddEncinaAnonymization</c>: it scans at start, logs no error, propagates the cancellation of the
/// start and its stop does not throw (#4300).
/// </summary>
[Trait("Category", "Unit")]
[Trait("Feature", "Anonymization")]
public sealed class AnonymizationAutoRegistrationHostedServiceHostTests
{
    private const int CompletedEvent = 8412;
    private const int EntityDiscoveredEvent = 8415;

    [Fact]
    public async Task StartAndStop_WithDecoratedTypes_LogsTheDiscoveryAndNoError()
    {
        using var logs = new HostLogs();
        using var host = BuildHost(logs);

        await host.StartAsync();
        await host.StopAsync();

        logs.Entries.Single(e => e.EventId == CompletedEvent).Message
            .ShouldContain("FieldsDiscovered=2, AssembliesScanned=1");
        logs.Entries.Count(e => e.EventId == EntityDiscoveredEvent).ShouldBe(2);
        logs.Entries.ShouldNotContain(e => e.Level >= LogLevel.Error);
    }

    [Fact]
    public async Task StartAsync_CancelledDuringTheScan_PropagatesTheCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        using var logs = new HostLogs(eventId =>
        {
            if (eventId == EntityDiscoveredEvent)
            {
                cancellation.Cancel();
            }
        });
        using var host = BuildHost(logs);

        await Should.ThrowAsync<OperationCanceledException>(() => host.StartAsync(cancellation.Token));

        // The scan stops before the second type and is not reported as completed
        logs.Entries.Count(e => e.EventId == EntityDiscoveredEvent).ShouldBe(1);
        logs.Entries.ShouldNotContain(e => e.EventId == CompletedEvent);
    }

    [Fact]
    public async Task StopAsync_WithAnAlreadyCancelledToken_DoesNotThrow()
    {
        using var logs = new HostLogs();
        using var host = BuildHost(logs);
        await host.StartAsync();

        await Should.NotThrowAsync(() => host.StopAsync(new CancellationToken(canceled: true)));

        logs.Entries.ShouldNotContain(e => e.Level >= LogLevel.Error);
    }

    private static IHost BuildHost(HostLogs logs)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.ConfigureContainer(new DefaultServiceProviderFactory(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Debug);
        builder.Logging.AddProvider(logs);
        var assembly = BuildAssemblyWithTwoDecoratedTypes();
        builder.Services.AddEncinaAnonymization(options => options.AssembliesToScan.Add(assembly));
        return builder.Build();
    }

    // A dynamic assembly holding exactly two types, each with one [Anonymize] property
    private static AssemblyBuilder BuildAssemblyWithTwoDecoratedTypes()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName($"AnonymizationHost_{Guid.NewGuid():N}"), AssemblyBuilderAccess.Run);
        var module = assembly.DefineDynamicModule("main");
        var attribute = new CustomAttributeBuilder(
            typeof(AnonymizeAttribute).GetConstructor(Type.EmptyTypes)!, []);

        foreach (var name in new[] { "AnonymizationHost.First", "AnonymizationHost.Second" })
        {
            var type = module.DefineType(name, TypeAttributes.Public | TypeAttributes.Class);
            var getter = type.DefineMethod(
                "get_Email", MethodAttributes.Public | MethodAttributes.SpecialName, typeof(string), Type.EmptyTypes);
            var il = getter.GetILGenerator();
            il.Emit(OpCodes.Ldnull);
            il.Emit(OpCodes.Ret);
            var property = type.DefineProperty("Email", PropertyAttributes.None, typeof(string), null);
            property.SetGetMethod(getter);
            property.SetCustomAttribute(attribute);
            type.CreateType();
        }

        return assembly;
    }

    /// <summary>Records every entry of every category of the host.</summary>
    private sealed class HostLogs(Action<int>? onEntry = null) : ILoggerProvider, ILogger
    {
        private readonly ConcurrentQueue<(LogLevel Level, int EventId, string Message)> _entries = new();

        public IReadOnlyList<(LogLevel Level, int EventId, string Message)> Entries => [.. _entries];

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            _entries.Enqueue((logLevel, eventId.Id, formatter(state, exception)));
            onEntry?.Invoke(eventId.Id);
        }

        public void Dispose()
        {
        }
    }
}
