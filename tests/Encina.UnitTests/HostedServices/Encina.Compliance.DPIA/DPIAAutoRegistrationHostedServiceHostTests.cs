#pragma warning disable CA2012 // Use ValueTasks correctly (NSubstitute Returns with ValueTask)

using System.Reflection;
using System.Reflection.Emit;

using Encina.Compliance.DPIA;
using Encina.Compliance.DPIA.Abstractions;
using Encina.Compliance.DPIA.Aggregates;
using Encina.Compliance.DPIA.ReadModels;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.UnitTests.Compliance;

using LanguageExt;

using Marten;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using NSubstitute;

using Shouldly;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.HostedServices.DPIAHost;

/// <summary>
/// Runs <see cref="DPIAAutoRegistrationHostedService"/> in a real host: registration is best
/// effort per type and cancellation of the start propagates (#4309).
/// </summary>
[Trait("Category", "Unit")]
[Trait("Feature", "DPIA")]
public sealed class DPIAAutoRegistrationHostedServiceHostTests
{
    private const int FailedWithExceptionEvent = 8824;
    private const int FailedWithCodeEvent = 8825;

    private readonly IDPIAService _service = Substitute.For<IDPIAService>();
    private readonly ComplianceLogCapture<DPIAAutoRegistrationHostedService> _logger = new();

    [Fact]
    public async Task StartAsync_ATypeThatThrows_DoesNotStopStartupAndTheNextTypeIsRegistered()
    {
        SetupLookup(first: _ => throw new InvalidOperationException("store down"));
        SetupCreate();
        using var host = BuildHost();

        await host.StartAsync();
        await host.StopAsync();

        _logger.Entries.Single(e => e.EventId.Id == FailedWithExceptionEvent).Message.ShouldContain("DpiaHost.First");
        await _service.Received(1).CreateAssessmentAsync(
            "DpiaHost.Second", Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_LookupReturnsAnotherError_LogsItsCodeAndSkipsTheType()
    {
        SetupLookup(first: _ => ValueTask.FromResult(Left<EncinaError, DPIAReadModel>(
            EncinaErrors.Create("dpia.store_error", "SENTINEL-lookup-message"))));
        SetupCreate();
        using var host = BuildHost();

        await host.StartAsync();
        await host.StopAsync();

        var failure = _logger.Entries.Single(e => e.EventId.Id == FailedWithCodeEvent);
        failure.Message.ShouldContain("dpia.store_error");
        failure.Message.ShouldNotContain("SENTINEL");
        failure.Exception.ShouldBeNull();
        await _service.DidNotReceive().CreateAssessmentAsync(
            "DpiaHost.First", Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_CancelledDuringARegistration_PropagatesTheCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        SetupLookup(first: token =>
        {
            cancellation.Cancel();
            token.ThrowIfCancellationRequested();
            throw new InvalidOperationException("the start token was not cancelled");
        });
        SetupCreate();
        using var host = BuildHost();

        await Should.ThrowAsync<OperationCanceledException>(() => host.StartAsync(cancellation.Token));

        _logger.Entries.ShouldNotContain(e => e.EventId.Id == FailedWithExceptionEvent);
        await _service.DidNotReceive().CreateAssessmentAsync(
            Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_LookupReturnsLeftBecauseOfCancellation_PropagatesItAndLogsNoFailure()
    {
        using var cancellation = new CancellationTokenSource();
        SetupLookup(first: _ =>
        {
            // What the Marten read model repository does: cancellation comes back as a Left
            cancellation.Cancel();
            return ValueTask.FromResult(Left<EncinaError, DPIAReadModel>(
                EncinaErrors.Create("dpia.store_error", "cancelled")));
        });
        SetupCreate();
        using var host = BuildHost();

        await Should.ThrowAsync<OperationCanceledException>(() => host.StartAsync(cancellation.Token));

        _logger.Entries.ShouldNotContain(e => e.EventId.Id == FailedWithCodeEvent);
    }

    [Fact]
    public async Task StartAsync_CreationReturnsLeftBecauseOfCancellation_PropagatesItAndLogsNoFailure()
    {
        using var cancellation = new CancellationTokenSource();
        SetupLookup(first: _ => ValueTask.FromResult(Left<EncinaError, DPIAReadModel>(
            DPIAErrors.AssessmentNotFoundByRequestType("DpiaHost.First"))));
        _service.CreateAssessmentAsync(
                Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                cancellation.Cancel();
                return ValueTask.FromResult(Left<EncinaError, Guid>(
                    EncinaErrors.Create("dpia.store_error", "cancelled")));
            });
        using var host = BuildHost();

        await Should.ThrowAsync<OperationCanceledException>(() => host.StartAsync(cancellation.Token));

        _logger.Entries.ShouldNotContain(e => e.EventId.Id == FailedWithCodeEvent);
    }

    [Fact]
    public async Task AddEncinaDPIA_WithAutoRegistrationAndScopeValidation_TheHostStarts()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.ConfigureContainer(new DefaultServiceProviderFactory(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<ILogger<DPIAAutoRegistrationHostedService>>(_logger);
        builder.Services.AddScoped(_ => Substitute.For<IAggregateRepository<DPIAAggregate>>());
        builder.Services.AddScoped(_ => Substitute.For<IReadModelRepository<DPIAReadModel>>());
        builder.Services.AddScoped(_ => Substitute.For<IDocumentSession>());
        var assembly = BuildAssemblyWithTwoTypes();
        builder.Services.AddEncinaDPIA(options =>
        {
            options.AutoRegisterFromAttributes = true;
            options.AssembliesToScan.Add(assembly);
        });

        using var host = builder.Build();
        await host.StartAsync();
        await host.StopAsync();

        _logger.Entries.ShouldContain(e => e.EventId.Id == 8821);
    }

    #region Helpers

    private void SetupLookup(Func<CancellationToken, ValueTask<Either<EncinaError, DPIAReadModel>>> first)
        => _service.GetAssessmentByRequestTypeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<string>() == "DpiaHost.First"
                ? first(call.Arg<CancellationToken>())
                : ValueTask.FromResult(Left<EncinaError, DPIAReadModel>(
                    DPIAErrors.AssessmentNotFoundByRequestType("DpiaHost.Second"))));

    private void SetupCreate()
        => _service.CreateAssessmentAsync(
                Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Guid>>(Guid.NewGuid()));

    private IHost BuildHost()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.ConfigureContainer(new DefaultServiceProviderFactory(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
        builder.Logging.ClearProviders();
        builder.Services.AddScoped(_ => _service);
        builder.Services.AddSingleton<ILogger<DPIAAutoRegistrationHostedService>>(_logger);
        builder.Services.AddSingleton(new DPIAAutoRegistrationDescriptor([BuildAssemblyWithTwoTypes()]));
        builder.Services.AddHostedService<DPIAAutoRegistrationHostedService>();
        return builder.Build();
    }

    // A dynamic assembly holding exactly DpiaHost.First then DpiaHost.Second, both [RequiresDPIA]
    private static AssemblyBuilder BuildAssemblyWithTwoTypes()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName($"DpiaHost_{Guid.NewGuid():N}"), AssemblyBuilderAccess.Run);
        var module = assembly.DefineDynamicModule("main");
        var attribute = new CustomAttributeBuilder(
            typeof(RequiresDPIAAttribute).GetConstructor(Type.EmptyTypes)!, []);

        foreach (var name in new[] { "DpiaHost.First", "DpiaHost.Second" })
        {
            var type = module.DefineType(name, TypeAttributes.Public | TypeAttributes.Class);
            type.SetCustomAttribute(attribute);
            type.CreateType();
        }

        return assembly;
    }

    #endregion
}
