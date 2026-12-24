using Encina.Security;
using Encina.Security.Health;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Encina.UnitTests.Security;

/// <summary>
/// Unit tests for <see cref="ServiceCollectionExtensions"/>.
/// </summary>
public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddEncinaSecurity_ShouldRegisterAllRequiredServices()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        services.AddEncinaSecurity();
        var provider = services.BuildServiceProvider();

        // Assert
        provider.GetService<ISecurityContextAccessor>().ShouldNotBeNull();
        provider.GetService<IPermissionEvaluator>().ShouldNotBeNull();
        provider.GetService<IResourceOwnershipEvaluator>().ShouldNotBeNull();
        provider.GetService<IOptions<SecurityOptions>>().ShouldNotBeNull();
    }

    [Fact]
    public void AddEncinaSecurity_ShouldRegisterDefaultImplementations()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        services.AddEncinaSecurity();
        var provider = services.BuildServiceProvider();

        // Assert
        provider.GetRequiredService<IPermissionEvaluator>()
            .ShouldBeOfType<DefaultPermissionEvaluator>();
        provider.GetRequiredService<IResourceOwnershipEvaluator>()
            .ShouldBeOfType<DefaultResourceOwnershipEvaluator>();
    }

    [Fact]
    public void AddEncinaSecurity_ShouldNotRegisterADefaultOwnerResolver()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddEncinaSecurity();

        services.ShouldNotContain(d => d.ServiceType == typeof(IResourceOwnerResolver));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AddEncinaSecurity_ProviderBuildsWithAndWithoutAnOwnerResolver(bool registerResolver)
    {
        var context = NSubstitute.Substitute.For<ISecurityContext>();
        context.IsAuthenticated.Returns(true);
        context.UserId.Returns("owner");
        var accessor = NSubstitute.Substitute.For<ISecurityContextAccessor>();
        accessor.SecurityContext.Returns(context);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncinaSecurity();
        services.AddScoped(_ => accessor);
        if (registerResolver)
        {
            services.AddScoped<IResourceOwnerResolver, CustomOwnerResolver>();
        }

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });
        using var scope = provider.CreateScope();

        (scope.ServiceProvider.GetService<IResourceOwnerResolver>() is not null).ShouldBe(registerResolver);
        var behavior = scope.ServiceProvider
            .GetServices<IPipelineBehavior<OwnedResourceCommand, LanguageExt.Unit>>()
            .First(b => b is SecurityPipelineBehavior<OwnedResourceCommand, LanguageExt.Unit>);

        // The registered resolver reaches the behavior: its stored owner ("owner") equals the caller, so the
        // request is allowed end to end; without a resolver the same request is denied.
        var result = await behavior.Handle(
            new OwnedResourceCommand { ResourceId = "res-1" },
            RequestContext.CreateForTest(),
            () => new ValueTask<LanguageExt.Either<EncinaError, LanguageExt.Unit>>(LanguageExt.Unit.Default),
            CancellationToken.None);

        result.IsRight.ShouldBe(registerResolver);
    }

    [Fact]
    public void AddEncinaSecurity_ShouldApplyCustomConfiguration()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        services.AddEncinaSecurity(options =>
        {
            options.RequireAuthenticatedByDefault = true;
            options.UserIdClaimType = "custom_uid";
            options.ThrowOnMissingSecurityContext = true;
        });

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<SecurityOptions>>().Value;

        // Assert
        options.RequireAuthenticatedByDefault.ShouldBeTrue();
        options.UserIdClaimType.ShouldBe("custom_uid");
        options.ThrowOnMissingSecurityContext.ShouldBeTrue();
    }

    [Fact]
    public void AddEncinaSecurity_WithoutConfiguration_ShouldUseDefaults()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        services.AddEncinaSecurity();
        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<SecurityOptions>>().Value;

        // Assert
        options.RequireAuthenticatedByDefault.ShouldBeFalse();
        options.ThrowOnMissingSecurityContext.ShouldBeFalse();
        options.UserIdClaimType.ShouldBe("sub");
        options.RoleClaimType.ShouldBe("role");
        options.PermissionClaimType.ShouldBe("permission");
        options.TenantIdClaimType.ShouldBe("tenant_id");
        options.AddHealthCheck.ShouldBeFalse();
    }

    [Fact]
    public void AddEncinaSecurity_ShouldAllowCustomPermissionEvaluatorOverride()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped<IPermissionEvaluator, CustomPermissionEvaluator>();

        // Act
        services.AddEncinaSecurity();
        var provider = services.BuildServiceProvider();

        // Assert - Custom evaluator should be used (TryAdd doesn't override)
        provider.GetRequiredService<IPermissionEvaluator>()
            .ShouldBeOfType<CustomPermissionEvaluator>();
    }

    [Fact]
    public void AddEncinaSecurity_ShouldAllowCustomOwnershipEvaluatorOverride()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped<IResourceOwnershipEvaluator, CustomOwnershipEvaluator>();

        // Act
        services.AddEncinaSecurity();
        var provider = services.BuildServiceProvider();

        // Assert
        provider.GetRequiredService<IResourceOwnershipEvaluator>()
            .ShouldBeOfType<CustomOwnershipEvaluator>();
    }

    [Fact]
    public void AddEncinaSecurity_ShouldRegisterContextAccessorAsScoped()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        services.AddEncinaSecurity();

        // Assert
        var descriptor = services.First(d => d.ServiceType == typeof(ISecurityContextAccessor));
        descriptor.Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddEncinaSecurity_ShouldRegisterPermissionEvaluatorAsScoped()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        services.AddEncinaSecurity();

        // Assert
        var descriptor = services.First(d => d.ServiceType == typeof(IPermissionEvaluator));
        descriptor.Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddEncinaSecurity_ShouldRegisterOwnershipEvaluatorAsScoped()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        services.AddEncinaSecurity();

        // Assert
        var descriptor = services.First(d => d.ServiceType == typeof(IResourceOwnershipEvaluator));
        descriptor.Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddEncinaSecurity_ShouldRegisterPipelineBehaviorAsTransient()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        services.AddEncinaSecurity();

        // Assert
        var descriptor = services.First(d => d.ServiceType == typeof(IPipelineBehavior<,>));
        descriptor.Lifetime.ShouldBe(ServiceLifetime.Transient);
    }

    [Fact]
    public void AddEncinaSecurity_ShouldReturnServicesForChaining()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddEncinaSecurity();

        // Assert
        result.ShouldBeSameAs(services);
    }

    [Fact]
    public void AddEncinaSecurity_WithNullServices_ShouldThrowArgumentNullException()
    {
        // Arrange
        IServiceCollection services = null!;

        // Act
        var act = () => services.AddEncinaSecurity();

        // Assert
        Should.Throw<ArgumentNullException>(act)
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaSecurity_CalledMultipleTimes_ShouldNotThrow()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        var act = () =>
        {
            services.AddEncinaSecurity();
            services.AddEncinaSecurity();
        };

        // Assert
        Should.NotThrow(act);
    }

    [Fact]
    public void AddEncinaSecurity_WithHealthCheckEnabled_ShouldRegisterHealthCheck()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        services.AddEncinaSecurity(options => options.AddHealthCheck = true);

        // Assert — verify via the IOptions pattern that health checks are configured
        var provider = services.BuildServiceProvider();
        var healthCheckOptions = provider.GetService<IOptions<HealthCheckServiceOptions>>();
        healthCheckOptions.ShouldNotBeNull();
        healthCheckOptions!.Value.Registrations
            .ShouldContain(r => r.Name == SecurityHealthCheck.DefaultName);
    }

    [Fact]
    public void AddEncinaSecurity_WithHealthCheckDisabled_ShouldNotRegisterHealthCheck()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        services.AddEncinaSecurity(options => options.AddHealthCheck = false);

        // Assert
        var provider = services.BuildServiceProvider();
        var healthCheckOptions = provider.GetService<IOptions<HealthCheckServiceOptions>>();

        // When AddHealthCheck is false, health checks service is not added at all
        if (healthCheckOptions is not null)
        {
            healthCheckOptions.Value.Registrations
                .ShouldNotContain(r => r.Name == SecurityHealthCheck.DefaultName);
        }
    }

    [Fact]
    public void AddEncinaSecurity_Default_ShouldNotRegisterHealthCheck()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();

        // Act
        services.AddEncinaSecurity();

        // Assert — AddHealthCheck defaults to false
        var provider = services.BuildServiceProvider();
        var healthCheckOptions = provider.GetService<IOptions<HealthCheckServiceOptions>>();

        if (healthCheckOptions is not null)
        {
            healthCheckOptions.Value.Registrations
                .ShouldNotContain(r => r.Name == SecurityHealthCheck.DefaultName);
        }
    }

    #region Custom Test Implementations

    private sealed class CustomPermissionEvaluator : IPermissionEvaluator
    {
        public ValueTask<bool> HasPermissionAsync(ISecurityContext context, string permission, CancellationToken cancellationToken = default)
            => ValueTask.FromResult(true);

        public ValueTask<bool> HasAnyPermissionAsync(ISecurityContext context, IEnumerable<string> permissions, CancellationToken cancellationToken = default)
            => ValueTask.FromResult(true);

        public ValueTask<bool> HasAllPermissionsAsync(ISecurityContext context, IEnumerable<string> permissions, CancellationToken cancellationToken = default)
            => ValueTask.FromResult(true);
    }

    private sealed class CustomOwnershipEvaluator : IResourceOwnershipEvaluator
    {
        public ValueTask<bool> IsOwnerAsync(ISecurityContext context, string? ownerId, CancellationToken cancellationToken = default)
            => ValueTask.FromResult(true);
    }

    private sealed class CustomOwnerResolver : IResourceOwnerResolver
    {
        public ValueTask<LanguageExt.Either<EncinaError, LanguageExt.Option<string>>> ResolveOwnerIdAsync(
            Type requestType, object resourceId, CancellationToken cancellationToken = default)
            => new(LanguageExt.Prelude.Right<EncinaError, LanguageExt.Option<string>>(LanguageExt.Prelude.Some("owner")));
    }

    [RequireOwnership("ResourceId")]
    private sealed class OwnedResourceCommand : ICommand<LanguageExt.Unit>
    {
        public string ResourceId { get; init; } = string.Empty;
    }

    [Fact]
    public async Task AddEncinaSecurity_OwnershipCheckWithoutRegisteredResolver_ShouldBeDenied()
    {
        var context = NSubstitute.Substitute.For<ISecurityContext>();
        context.IsAuthenticated.Returns(true);
        context.UserId.Returns("user-1");
        var accessor = NSubstitute.Substitute.For<ISecurityContextAccessor>();
        accessor.SecurityContext.Returns(context);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncinaSecurity();
        services.AddScoped(_ => accessor);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var behavior = scope.ServiceProvider
            .GetServices<IPipelineBehavior<OwnedResourceCommand, LanguageExt.Unit>>()
            .First(b => b is SecurityPipelineBehavior<OwnedResourceCommand, LanguageExt.Unit>);

        var result = await behavior.Handle(
            new OwnedResourceCommand { ResourceId = "res-1" },
            RequestContext.CreateForTest(),
            () => new ValueTask<LanguageExt.Either<EncinaError, LanguageExt.Unit>>(LanguageExt.Unit.Default),
            CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
    }

    #endregion
}
