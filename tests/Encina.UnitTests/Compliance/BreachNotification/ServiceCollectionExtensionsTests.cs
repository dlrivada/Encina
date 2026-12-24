using Encina.Compliance.BreachNotification;
using Encina.Compliance.BreachNotification.Abstractions;
using Encina.Compliance.BreachNotification.Aggregates;
using Encina.Compliance.BreachNotification.Model;
using Encina.Compliance.BreachNotification.ReadModels;
using Encina.Compliance.BreachNotification.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;

namespace Encina.UnitTests.Compliance.BreachNotification;

/// <summary>
/// Unit tests for <see cref="ServiceCollectionExtensions.AddEncinaBreachNotification"/>.
/// </summary>
public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddEncinaBreachNotification_DefaultOptions_RegistersCoreServices()
    {
        var services = new ServiceCollection();

        services.AddEncinaBreachNotification();

        services.ShouldContain(s => s.ServiceType == typeof(IBreachDetector));
        services.ShouldContain(s => s.ServiceType == typeof(IBreachNotifier));
        services.ShouldContain(s => s.ServiceType == typeof(IBreachNotificationService));
    }

    [Fact]
    public void AddEncinaBreachNotification_WithConfigure_AppliesOptions()
    {
        var services = new ServiceCollection();

        services.AddEncinaBreachNotification(options =>
        {
            options.EnforcementMode = BreachDetectionEnforcementMode.Block;
            options.NotificationDeadlineHours = 48;
        });

        services.ShouldContain(s => s.ServiceType == typeof(IBreachDetector));
    }

    [Fact]
    public void AddEncinaBreachNotification_WithHealthCheck_RegistersServices()
    {
        var services = new ServiceCollection();

        services.AddEncinaBreachNotification(options =>
        {
            options.AddHealthCheck = true;
        });

        // Health checks are registered — service count should be higher than without
        var withoutHealthCheck = new ServiceCollection();
        withoutHealthCheck.AddEncinaBreachNotification(options =>
        {
            options.AddHealthCheck = false;
        });

        services.Count.ShouldBeGreaterThan(withoutHealthCheck.Count);
    }

    [Fact]
    public void AddEncinaBreachNotification_WithDeadlineMonitoring_RegistersHostedService()
    {
        var services = new ServiceCollection();

        services.AddEncinaBreachNotification(options =>
        {
            options.EnableDeadlineMonitoring = true;
        });

        services.ShouldContain(s =>
            s.ServiceType == typeof(IHostedService) &&
            s.ImplementationType == typeof(BreachDeadlineMonitorService));
    }

    [Fact]
    public void AddEncinaBreachNotification_WithoutDeadlineMonitoring_DoesNotRegisterHostedService()
    {
        var services = new ServiceCollection();

        services.AddEncinaBreachNotification(options =>
        {
            options.EnableDeadlineMonitoring = false;
        });

        services.ShouldNotContain(s =>
            s.ImplementationType == typeof(BreachDeadlineMonitorService));
    }

    [Fact]
    public void AddEncinaBreachNotification_RegistersPipelineBehavior()
    {
        var services = new ServiceCollection();

        services.AddEncinaBreachNotification();

        services.ShouldContain(s =>
            s.ServiceType == typeof(IPipelineBehavior<,>));
    }

    [Fact]
    public void AddEncinaBreachNotification_RegistersBuiltInDetectionRules()
    {
        var services = new ServiceCollection();

        services.AddEncinaBreachNotification();

        services.ShouldContain(s => s.ServiceType == typeof(IBreachDetectionRule));
    }

    [Fact]
    public void AddEncinaBreachNotification_RegistersOptionsValidator()
    {
        var services = new ServiceCollection();

        services.AddEncinaBreachNotification();

        services.ShouldContain(s =>
            s.ServiceType == typeof(IValidateOptions<BreachNotificationOptions>));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AddEncinaBreachNotification_BuildsWithValidateOnBuildAndScopes_AndResolvesTheService(bool withTenancy)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped(_ => Substitute.For<IAggregateRepository<BreachAggregate>>());
        services.AddScoped(_ => Substitute.For<IReadModelRepository<BreachReadModel>>());
        if (withTenancy)
        {
            services.AddEncinaTenancy();
        }

        services.AddEncinaBreachNotification();

        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();

        scope.ServiceProvider.GetRequiredService<IBreachNotificationService>()
            .ShouldBeOfType<DefaultBreachNotificationService>();
        provider.GetRequiredService<IRequestContextAccessor>().ShouldBeOfType<RequestContextAccessor>();
        (scope.ServiceProvider.GetService<ITenantProvider>() is not null).ShouldBe(withTenancy);
    }

    [Fact]
    public void AddEncinaBreachNotification_ApplicationAccessorRegisteredFirst_IsKept()
    {
        var accessor = Substitute.For<IRequestContextAccessor>();
        var services = new ServiceCollection();
        services.AddSingleton(accessor);

        services.AddEncinaBreachNotification();

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IRequestContextAccessor>().ShouldBeSameAs(accessor);
    }

    [Fact]
    public void AddEncinaBreachNotification_ReturnsServiceCollection()
    {
        var services = new ServiceCollection();

        var result = services.AddEncinaBreachNotification();

        result.ShouldBeSameAs(services);
    }
}
