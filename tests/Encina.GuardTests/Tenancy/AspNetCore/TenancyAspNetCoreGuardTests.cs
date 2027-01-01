using Encina.Tenancy;
using Encina.Tenancy.AspNetCore;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Encina.GuardTests.Tenancy.AspNetCore;

/// <summary>
/// Guard tests for Encina.Tenancy.AspNetCore covering constructor and method null guards
/// for resolvers, middleware, health checks, and service collection extensions.
/// </summary>
[Trait("Category", "Guard")]
public sealed class TenancyAspNetCoreGuardTests
{
    // ─── ClaimTenantResolver guards ───

    [Fact]
    public void ClaimTenantResolver_NullOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ClaimTenantResolver(null!, Substitute.For<IRequestIdentityFactory>()))
            .ParamName.ShouldBe("options");
    }

    [Fact]
    public void ClaimTenantResolver_NullIdentityFactory_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new ClaimTenantResolver(Options.Create(new TenancyAspNetCoreOptions()), null!))
            .ParamName.ShouldBe("identityFactory");
    }

    [Fact]
    public void ClaimTenantResolver_ValidArguments_Constructs()
    {
        var sut = new ClaimTenantResolver(Options.Create(new TenancyAspNetCoreOptions()), Substitute.For<IRequestIdentityFactory>());
        sut.ShouldNotBeNull();
    }

    [Fact]
    public async Task ClaimTenantResolver_NullContext_Throws()
    {
        var sut = new ClaimTenantResolver(Options.Create(new TenancyAspNetCoreOptions()), Substitute.For<IRequestIdentityFactory>());
        (await Should.ThrowAsync<ArgumentNullException>(
            () => sut.ResolveAsync(null!).AsTask())).ParamName.ShouldBe("context");
    }

    [Fact]
    public async Task ClaimTenantResolver_ContextWithoutClaims_ReturnsNull()
    {
        var sut = new ClaimTenantResolver(
            Options.Create(new TenancyAspNetCoreOptions()),
            new ClaimsRequestIdentityFactory(Options.Create(new RequestIdentityOptions())));

        (await sut.ResolveAsync(new DefaultHttpContext())).ShouldBeNull();
    }

    // ─── HeaderTenantResolver guards ───

    [Fact]
    public void HeaderTenantResolver_NullOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new HeaderTenantResolver(null!, NullLogger<HeaderTenantResolver>.Instance))
            .ParamName.ShouldBe("options");
    }

    [Fact]
    public void HeaderTenantResolver_NullLogger_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new HeaderTenantResolver(Options.Create(new TenancyAspNetCoreOptions()), null!))
            .ParamName.ShouldBe("logger");
    }

    [Fact]
    public void HeaderTenantResolver_ValidOptions_Constructs()
    {
        var sut = new HeaderTenantResolver(Options.Create(new TenancyAspNetCoreOptions()), NullLogger<HeaderTenantResolver>.Instance);
        sut.ShouldNotBeNull();
    }

    [Fact]
    public async Task HeaderTenantResolver_NullContext_Throws()
    {
        var sut = new HeaderTenantResolver(Options.Create(new TenancyAspNetCoreOptions()), NullLogger<HeaderTenantResolver>.Instance);
        (await Should.ThrowAsync<ArgumentNullException>(
            () => sut.ResolveAsync(null!).AsTask())).ParamName.ShouldBe("context");
    }

    // ─── RouteTenantResolver guards ───

    [Fact]
    public void RouteTenantResolver_NullOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new RouteTenantResolver(null!))
            .ParamName.ShouldBe("options");
    }

    [Fact]
    public void RouteTenantResolver_ValidOptions_Constructs()
    {
        var sut = new RouteTenantResolver(Options.Create(new TenancyAspNetCoreOptions()));
        sut.ShouldNotBeNull();
    }

    [Fact]
    public async Task RouteTenantResolver_NullContext_Throws()
    {
        var sut = new RouteTenantResolver(Options.Create(new TenancyAspNetCoreOptions()));
        (await Should.ThrowAsync<ArgumentNullException>(
            () => sut.ResolveAsync(null!).AsTask())).ParamName.ShouldBe("context");
    }

    // ─── SubdomainTenantResolver guards ───

    [Fact]
    public void SubdomainTenantResolver_NullOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new SubdomainTenantResolver(null!))
            .ParamName.ShouldBe("options");
    }

    [Fact]
    public void SubdomainTenantResolver_ValidOptions_Constructs()
    {
        var sut = new SubdomainTenantResolver(Options.Create(new TenancyAspNetCoreOptions()));
        sut.ShouldNotBeNull();
    }

    [Fact]
    public async Task SubdomainTenantResolver_NullContext_Throws()
    {
        var sut = new SubdomainTenantResolver(Options.Create(new TenancyAspNetCoreOptions()));
        (await Should.ThrowAsync<ArgumentNullException>(
            () => sut.ResolveAsync(null!).AsTask())).ParamName.ShouldBe("context");
    }

    // ─── ApplicationBuilderExtensions guard ───

    [Fact]
    public void UseTenantResolution_NullApp_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ApplicationBuilderExtensions.UseTenantResolution(null!))
            .ParamName.ShouldBe("app");
    }

    // ─── TenantResolutionMiddleware guards ───

    private static TenantResolutionMiddleware CreateMiddleware() =>
        new(
            _ => Task.CompletedTask,
            [],
            Options.Create(new TenancyOptions()),
            Options.Create(new TenancyAspNetCoreOptions()),
            Substitute.For<ITenantStore>(),
            NullLogger<TenantResolutionMiddleware>.Instance,
            Substitute.For<IInternalRequestContextScopeFactory>());

    [Fact]
    public void TenantResolutionMiddleware_Constructor_NullParameter_Throws()
    {
        RequestDelegate next = _ => Task.CompletedTask;
        var tenancy = Options.Create(new TenancyOptions());
        var aspNetCore = Options.Create(new TenancyAspNetCoreOptions());
        var store = Substitute.For<ITenantStore>();
        var logger = NullLogger<TenantResolutionMiddleware>.Instance;
        var scopes = Substitute.For<IInternalRequestContextScopeFactory>();

        Should.Throw<ArgumentNullException>(() => new TenantResolutionMiddleware(null!, [], tenancy, aspNetCore, store, logger, scopes))
            .ParamName.ShouldBe("next");
        Should.Throw<ArgumentNullException>(() => new TenantResolutionMiddleware(next, null!, tenancy, aspNetCore, store, logger, scopes))
            .ParamName.ShouldBe("resolvers");
        Should.Throw<ArgumentNullException>(() => new TenantResolutionMiddleware(next, [], null!, aspNetCore, store, logger, scopes))
            .ParamName.ShouldBe("tenancyOptions");
        Should.Throw<ArgumentNullException>(() => new TenantResolutionMiddleware(next, [], tenancy, null!, store, logger, scopes))
            .ParamName.ShouldBe("aspNetCoreOptions");
        Should.Throw<ArgumentNullException>(() => new TenantResolutionMiddleware(next, [], tenancy, aspNetCore, null!, logger, scopes))
            .ParamName.ShouldBe("tenantStore");
        Should.Throw<ArgumentNullException>(() => new TenantResolutionMiddleware(next, [], tenancy, aspNetCore, store, null!, scopes))
            .ParamName.ShouldBe("logger");
        Should.Throw<ArgumentNullException>(() => new TenantResolutionMiddleware(next, [], tenancy, aspNetCore, store, logger, null!))
            .ParamName.ShouldBe("scopes");
    }

    [Fact]
    public async Task TenantResolutionMiddleware_InvokeAsync_NullContext_Throws()
    {
        var sut = CreateMiddleware();

        (await Should.ThrowAsync<ArgumentNullException>(() =>
            sut.InvokeAsync(null!, Substitute.For<IRequestContextAccessor>(), TimeProvider.System)))
            .ParamName.ShouldBe("context");
    }

    [Fact]
    public async Task TenantResolutionMiddleware_InvokeAsync_NullAccessor_Throws()
    {
        var sut = CreateMiddleware();

        (await Should.ThrowAsync<ArgumentNullException>(() =>
            sut.InvokeAsync(new DefaultHttpContext(), null!, TimeProvider.System)))
            .ParamName.ShouldBe("contextAccessor");
    }

    [Fact]
    public async Task TenantResolutionMiddleware_InvokeAsync_NullTimeProvider_Throws()
    {
        var sut = CreateMiddleware();

        (await Should.ThrowAsync<ArgumentNullException>(() =>
            sut.InvokeAsync(new DefaultHttpContext(), Substitute.For<IRequestContextAccessor>(), null!)))
            .ParamName.ShouldBe("timeProvider");
    }

    // ─── HealthCheckBuilderExtensions guard ───

    [Fact]
    public void AddEncinaTenancy_NullBuilder_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            global::Encina.Tenancy.AspNetCore.Health.HealthCheckBuilderExtensions.AddEncinaTenancy(null!))
            .ParamName.ShouldBe("builder");
    }

    [Fact]
    public void AddEncinaTenancy_ValidBuilder_Succeeds()
    {
        var services = new ServiceCollection();
        var builder = services.AddHealthChecks();
        Should.NotThrow(() =>
            global::Encina.Tenancy.AspNetCore.Health.HealthCheckBuilderExtensions.AddEncinaTenancy(builder));
    }

    // ─── ServiceCollectionExtensions guards ───

    // Equivalent mutant: without the check, services.Configure throws the same type and ParamName.
    [Fact]
    public void AddEncinaTenancyAspNetCore_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaTenancyAspNetCore(_ => { }))
            .ParamName.ShouldBe("services");
    }

    // Equivalent mutant: the overload delegates to the checked one, whose framework call throws the same type and ParamName.
    [Fact]
    public void AddEncinaTenancyAspNetCore_OneArgument_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaTenancyAspNetCore())
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaTenancyAspNetCore_NullConfigure_Throws()
    {
        var services = new ServiceCollection();
        Should.Throw<ArgumentNullException>(() =>
            services.AddEncinaTenancyAspNetCore(null!))
            .ParamName.ShouldBe("configure");
    }

    [Fact]
    public void AddEncinaTenancyAspNetCore_ValidArgs_Registers()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();

        var result = services.AddEncinaTenancyAspNetCore(_ => { });
        result.ShouldNotBeNull();
    }

    // Equivalent mutant: without the check, TryAddEnumerable throws the same type and ParamName.
    [Fact]
    public void AddTenantResolver_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddTenantResolver<HeaderTenantResolver>())
            .ParamName.ShouldBe("services");
    }

    // Equivalent mutant: without the check, AddSingleton throws the same type and ParamName.
    [Fact]
    public void AddTenantResolverInstance_NullServices_Throws()
    {
        var resolver = Substitute.For<ITenantResolver>();
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddTenantResolver(resolver))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddTenantResolverInstance_NullResolver_Throws()
    {
        var services = new ServiceCollection();
        Should.Throw<ArgumentNullException>(() =>
            services.AddTenantResolver((ITenantResolver)null!))
            .ParamName.ShouldBe("resolver");
    }

    // Equivalent mutant: without the check, AddSingleton throws the same type and ParamName.
    [Fact]
    public void AddTenantResolverFactory_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddTenantResolver(_ => Substitute.For<ITenantResolver>()))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddTenantResolverFactory_NullFactory_Throws()
    {
        var services = new ServiceCollection();
        Should.Throw<ArgumentNullException>(() =>
            services.AddTenantResolver((Func<IServiceProvider, ITenantResolver>)null!))
            .ParamName.ShouldBe("factory");
    }

    // ─── TenancyAspNetCoreOptions defaults ───

    [Fact]
    public void TenancyAspNetCoreOptions_Defaults()
    {
        var options = new TenancyAspNetCoreOptions();

        options.ShouldNotBeNull();
        options.Return400WhenTenantRequired.ShouldBeTrue();
        options.HeaderResolver.ShouldNotBeNull();
        options.HeaderResolver.Enabled.ShouldBeFalse();
        options.ClaimResolver.ShouldNotBeNull();
        options.ClaimResolver.Enabled.ShouldBeTrue();
        options.RouteResolver.ShouldNotBeNull();
        options.RouteResolver.Enabled.ShouldBeFalse();
        options.SubdomainResolver.ShouldNotBeNull();
        options.SubdomainResolver.Enabled.ShouldBeFalse();
    }
}
