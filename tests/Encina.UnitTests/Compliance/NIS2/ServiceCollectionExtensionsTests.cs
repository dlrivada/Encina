using Encina;
using Encina.Compliance.BreachNotification;
using Encina.Compliance.BreachNotification.Abstractions;
using Encina.Compliance.NIS2;
using Encina.Compliance.NIS2.Abstractions;
using Encina.Compliance.NIS2.Model;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using Shouldly;

namespace Encina.UnitTests.Compliance.NIS2;

/// <summary>
/// Unit tests for <see cref="ServiceCollectionExtensions"/>.
/// </summary>
public class ServiceCollectionExtensionsTests
{
    private static ServiceProvider BuildProvider(bool withBreachService = false)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        if (withBreachService)
        {
            services.AddScoped(_ => Substitute.For<IBreachNotificationService>());
        }

        services.AddEncinaNIS2(o =>
        {
            o.Sector = NIS2Sector.Energy;
            o.CompetentAuthority = "test@authority.eu";
        });
        // Factory registrations are not validated on build: tests resolve the handler explicitly.
        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });
    }

    #region AddEncinaNIS2_ShouldRegisterComplianceValidator

    [Fact]
    public void AddEncinaNIS2_ShouldRegisterComplianceValidator()
    {
        // Arrange & Act
        using var provider = BuildProvider();

        // Assert
        using var scope = provider.CreateScope();
        var validator = scope.ServiceProvider.GetService<INIS2ComplianceValidator>();
        validator.ShouldNotBeNull();
    }

    #endregion

    #region AddEncinaNIS2_ShouldRegisterIncidentHandler

    [Fact]
    public void AddEncinaNIS2_ShouldRegisterIncidentHandler()
    {
        // Arrange & Act
        using var provider = BuildProvider(withBreachService: true);

        // Assert — resolved, not only validated: ValidateOnBuild does not run factories
        using var scope = provider.CreateScope();
        var handler = scope.ServiceProvider.GetService<INIS2IncidentHandler>();
        handler.ShouldNotBeNull();
    }

    #endregion

    #region BreachNotification requirement (ADR-050)

    [Fact]
    public void ResolvingIncidentHandler_WithoutBreachNotification_ThrowsWithTheFix()
    {
        // Arrange
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();

        // Act & Assert
        var exception = Should.Throw<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<INIS2IncidentHandler>());
        AssertNamesTheRequirement(exception);
    }

    [Fact]
    public async Task StartupCheck_WithoutBreachNotification_FailsTheStartAndLogs9288()
    {
        // Arrange
        var logger = new FakeLogger<NIS2BreachForwardingStartupCheck>();
        using var provider = BuildProvider();
        var check = new NIS2BreachForwardingStartupCheck(
            provider.GetRequiredService<IServiceScopeFactory>(), logger);

        // Act & Assert
        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => check.StartAsync(CancellationToken.None));
        AssertNamesTheRequirement(exception);
        var record = logger.Collector.GetSnapshot().Single();
        record.Id.Id.ShouldBe(9288);
        record.Level.ShouldBe(LogLevel.Critical);
    }

    [Fact]
    public async Task StartupCheck_BreachServiceWithMissingDependency_FailsTheStart()
    {
        // Arrange — AddEncinaBreachNotification without aggregates or Marten
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncinaBreachNotification(o => o.AddHealthCheck = false);
        services.AddEncinaNIS2();
        using var provider = services.BuildServiceProvider();
        var check = provider.GetServices<IHostedService>()
            .OfType<NIS2BreachForwardingStartupCheck>()
            .Single();

        // Act & Assert
        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => check.StartAsync(CancellationToken.None));
        AssertNamesTheRequirement(exception);
        exception.InnerException.ShouldNotBeNull();
    }

    [Fact]
    public async Task StartupCheck_BreachServiceFactoryCancels_FailsTheStartAndLogs9288()
    {
        // Arrange — a factory that times out while building the breach service
        var services = new ServiceCollection();
        services.AddScoped<IBreachNotificationService>(_ => throw new TaskCanceledException("factory timed out"));
        using var provider = services.BuildServiceProvider();
        var logger = new FakeLogger<NIS2BreachForwardingStartupCheck>();
        var check = new NIS2BreachForwardingStartupCheck(
            provider.GetRequiredService<IServiceScopeFactory>(), logger);

        // Act & Assert
        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => check.StartAsync(CancellationToken.None));
        exception.InnerException.ShouldBeOfType<TaskCanceledException>();
        logger.Collector.GetSnapshot().Single().Id.Id.ShouldBe(9288);
    }

    [Fact]
    public async Task StartupCheck_WithBreachNotification_Starts()
    {
        // Arrange
        using var provider = BuildProvider(withBreachService: true);
        var check = provider.GetServices<IHostedService>()
            .OfType<NIS2BreachForwardingStartupCheck>()
            .Single();

        // Act & Assert
        await Should.NotThrowAsync(async () =>
        {
            await check.StartAsync(CancellationToken.None);
            await check.StopAsync(CancellationToken.None);
        });
    }

    private static void AssertNamesTheRequirement(InvalidOperationException exception)
    {
        exception.Message.ShouldContain("NIS2");
        exception.Message.ShouldContain("BreachNotification");
        exception.Message.ShouldContain("ADR-050");
        exception.Message.ShouldContain("AddEncinaBreachNotification");
        exception.Message.ShouldContain("AddBreachNotificationAggregates");
    }

    #endregion

    #region AddEncinaNIS2_ShouldRegisterSupplyChainValidator

    [Fact]
    public void AddEncinaNIS2_ShouldRegisterSupplyChainValidator()
    {
        // Arrange & Act
        using var provider = BuildProvider();

        // Assert
        var validator = provider.GetService<ISupplyChainSecurityValidator>();
        validator.ShouldNotBeNull();
    }

    #endregion

    #region AddEncinaNIS2_ShouldRegisterMFAEnforcer

    [Fact]
    public void AddEncinaNIS2_ShouldRegisterMFAEnforcer()
    {
        // Arrange & Act
        using var provider = BuildProvider();

        // Assert
        var enforcer = provider.GetService<IMFAEnforcer>();
        enforcer.ShouldNotBeNull();
    }

    #endregion

    #region AddEncinaNIS2_ShouldRegisterEncryptionValidator

    [Fact]
    public void AddEncinaNIS2_ShouldRegisterEncryptionValidator()
    {
        // Arrange & Act
        using var provider = BuildProvider();

        // Assert
        var validator = provider.GetService<IEncryptionValidator>();
        validator.ShouldNotBeNull();
    }

    #endregion

    #region AddEncinaNIS2_ShouldRegisterMeasureEvaluators

    [Fact]
    public void AddEncinaNIS2_ShouldRegisterMeasureEvaluators()
    {
        // Arrange & Act
        using var provider = BuildProvider();

        // Assert
        var evaluators = provider.GetServices<INIS2MeasureEvaluator>();
        evaluators.Count().ShouldBe(10);
    }

    #endregion

    #region AddEncinaNIS2_ShouldRegisterPipelineBehavior

    [Fact]
    public void AddEncinaNIS2_ShouldRegisterPipelineBehavior()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncinaNIS2(o =>
        {
            o.Sector = NIS2Sector.Energy;
            o.CompetentAuthority = "test@authority.eu";
        });

        // Act & Assert
        var descriptor = services.FirstOrDefault(d =>
            d.ServiceType.IsGenericType &&
            d.ServiceType.GetGenericTypeDefinition() == typeof(IPipelineBehavior<,>));
        descriptor.ShouldNotBeNull();
    }

    #endregion
}
