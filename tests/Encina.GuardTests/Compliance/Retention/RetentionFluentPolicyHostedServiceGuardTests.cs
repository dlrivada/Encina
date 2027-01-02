using Encina.Compliance.Retention;
using Encina.Compliance.Retention.Abstractions;
using Encina.Compliance.Retention.Model;
using Encina.Compliance.Retention.ReadModels;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;

namespace Encina.GuardTests.Compliance.Retention;

/// <summary>
/// Guard tests for <see cref="RetentionFluentPolicyHostedService"/> constructor and lifecycle.
/// </summary>
public sealed class RetentionFluentPolicyHostedServiceGuardTests
{
    private readonly RetentionFluentPolicyDescriptor _descriptor = new([]);
    private readonly IServiceScopeFactory _scopeFactory = Substitute.For<IServiceScopeFactory>();

    private readonly ILogger<RetentionFluentPolicyHostedService> _logger =
        NullLogger<RetentionFluentPolicyHostedService>.Instance;

    [Fact]
    public void Constructor_ValidParameters_DoesNotThrow()
    {
        var act = () => new RetentionFluentPolicyHostedService(
            _descriptor, _scopeFactory, _logger);

        Should.NotThrow(act);
    }

    [Fact]
    public async Task StartAsync_EmptyPolicies_CompletesImmediately()
    {
        var sut = new RetentionFluentPolicyHostedService(
            _descriptor, _scopeFactory, _logger);

        // Should not throw when there is nothing to seed
        await sut.StartAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StopAsync_DoesNotThrow()
    {
        var sut = new RetentionFluentPolicyHostedService(
            _descriptor, _scopeFactory, _logger);

        await sut.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_NullOptionsUnderTenancy_SeedsNothing()
    {
        var policyService = Substitute.For<IRetentionPolicyService>();
        await using var provider = CreateTenancyProvider(policyService);
        var sut = new RetentionFluentPolicyHostedService(
            CreateDescriptorWithOnePolicy(),
            provider.GetRequiredService<IServiceScopeFactory>(),
            _logger,
            options: null);

        await sut.StartAsync(CancellationToken.None);

        policyService.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task AttributeSeeding_UnderTenancy_SeedsNothing()
    {
        var policyService = Substitute.For<IRetentionPolicyService>();
        await using var provider = CreateTenancyProvider(policyService);
        var sut = new RetentionAutoRegistrationHostedService(
            new RetentionAutoRegistrationDescriptor([]),
            Options.Create(new RetentionOptions { AutoRegisterFromAttributes = false }),
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<RetentionAutoRegistrationHostedService>.Instance,
            CreateDescriptorWithOnePolicy());

        await sut.StartAsync(CancellationToken.None);

        policyService.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public void OptOutService_NullArguments_Throw()
    {
        var options = Options.Create(new RetentionOptions());
        var logger = NullLogger<RetentionTenantOptOutHostedService>.Instance;

        Should.Throw<ArgumentNullException>(() => new RetentionTenantOptOutHostedService(null!, _scopeFactory, logger))
            .ParamName.ShouldBe("options");
        Should.Throw<ArgumentNullException>(() => new RetentionTenantOptOutHostedService(options, null!, logger))
            .ParamName.ShouldBe("scopeFactory");
        Should.Throw<ArgumentNullException>(() => new RetentionTenantOptOutHostedService(options, _scopeFactory, null!))
            .ParamName.ShouldBe("logger");
    }

    [Fact]
    public async Task OptOutService_StartAndStop_SeedNothing()
    {
        var policyService = Substitute.For<IRetentionPolicyService>();
        await using var provider = CreateTenancyProvider(policyService);
        var sut = new RetentionTenantOptOutHostedService(
            Options.Create(new RetentionOptions { RequireTenantContext = false }),
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<RetentionTenantOptOutHostedService>.Instance);

        await sut.StartAsync(CancellationToken.None);
        await sut.StopAsync(CancellationToken.None);

        policyService.ReceivedCalls().ShouldBeEmpty();
    }

    private static RetentionFluentPolicyDescriptor CreateDescriptorWithOnePolicy() => new([
        new RetentionPolicyDescriptor("guard-category", TimeSpan.FromDays(30), true, "Reason", null)
    ]);

    private static ServiceProvider CreateTenancyProvider(IRetentionPolicyService policyService)
    {
        var services = new ServiceCollection();
        services.AddSingleton(policyService);
        services.AddSingleton<MultiTenancyMarker>();
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task StartAsync_CancelledToken_ThrowsOperationCanceled()
    {
        var policyService = Substitute.For<IRetentionPolicyService>();
#pragma warning disable CA2012 // NSubstitute mock setup for ValueTask-returning method
        policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Prelude.Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("category"))));
        policyService.CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Prelude.Left<EncinaError, Guid>(
                RetentionErrors.StoreError("Create", "Cancelled"))));
#pragma warning restore CA2012

        var services = new ServiceCollection();
        services.AddSingleton(policyService);
        await using var provider = services.BuildServiceProvider();
        var descriptor = new RetentionFluentPolicyDescriptor(
            [new RetentionPolicyDescriptor("category", TimeSpan.FromDays(30), true, null, null)]);
        var sut = new RetentionFluentPolicyHostedService(
            descriptor, provider.GetRequiredService<IServiceScopeFactory>(), _logger);

        await Should.ThrowAsync<OperationCanceledException>(
            () => sut.StartAsync(new CancellationToken(canceled: true)));
    }

    [Fact]
    public void Constructor_NullDescriptor_CreatesInstanceButMayFailAtRuntime()
    {
        // The constructor does not guard against null descriptor;
        // it would fail at StartAsync time
        var act = () => new RetentionFluentPolicyHostedService(
            null!, _scopeFactory, _logger);

        // This verifies the constructor parameter is stored, not validated
        Should.NotThrow(act);
    }
}
