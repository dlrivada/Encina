using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Encina.Tenancy.AspNetCore;

/// <summary>
/// Extension methods for configuring Encina tenancy ASP.NET Core integration.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds Encina tenancy ASP.NET Core services including tenant resolvers.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="services"/> is null.
    /// </exception>
    /// <remarks>
    /// <para>
    /// This method registers:
    /// <list type="bullet">
    /// <item>Default tenant resolvers (header, claim, route, subdomain); the header resolver is disabled by default</item>
    /// <item><see cref="TenancyAspNetCoreOptions"/> configuration, validated on start: enabling
    /// the header resolver without <c>TrustedProxies</c> or <c>TrustAnyPeer</c> fails startup</item>
    /// <item>The request identity services (<c>AddEncinaRequestIdentity</c>), which the middleware uses
    /// to open the request-lifetime scope; a custom <c>IRequestContextAccessor</c> fails startup</item>
    /// </list>
    /// </para>
    /// <para>
    /// <b>Note:</b> This method does NOT register core tenancy services.
    /// Call <see cref="Tenancy.ServiceCollectionExtensions.AddEncinaTenancy"/>
    /// before this method.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// services.AddEncinaTenancy();          // Core tenancy (required first)
    /// services.AddEncinaTenancyAspNetCore(); // ASP.NET Core integration
    /// </code>
    /// </example>
    public static IServiceCollection AddEncinaTenancyAspNetCore(this IServiceCollection services)
    {
        return services.AddEncinaTenancyAspNetCore(_ => { });
    }

    /// <summary>
    /// Adds Encina tenancy ASP.NET Core services with custom configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Action to configure tenancy options.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="services"/> or <paramref name="configure"/> is null.
    /// </exception>
    /// <example>
    /// <code>
    /// services.AddEncinaTenancy();
    /// services.AddEncinaTenancyAspNetCore(options =>
    /// {
    ///     options.HeaderResolver.Enabled = true;
    ///     options.HeaderResolver.HeaderName = "X-Organization-ID";
    ///     options.HeaderResolver.TrustedProxies.Add(IPNetwork.Parse("10.0.0.0/24")); // the gateway
    ///     options.SubdomainResolver.Enabled = true;
    ///     options.SubdomainResolver.BaseDomain = "example.com";
    /// });
    /// </code>
    /// </example>
    public static IServiceCollection AddEncinaTenancyAspNetCore(
        this IServiceCollection services,
        Action<TenancyAspNetCoreOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        // Configure options
        services.Configure(configure);

        // Startup fails when the header resolver is enabled with no trust decision
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<TenancyAspNetCoreOptions>, TenancyAspNetCoreOptionsValidator>());
        services.AddOptions<TenancyAspNetCoreOptions>().ValidateOnStart();

        // The header resolver and the middleware log through ILogger<T>
        services.AddLogging();

        // TenantResolutionMiddleware opens a request-lifetime scope (and reads the injected clock,
        // which this call registers too).
        services.AddEncinaRequestIdentity();

        // Register built-in resolvers (they check Enabled flag internally)
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ITenantResolver, HeaderTenantResolver>());
        // A factory: the constructor is internal, because it takes the internal identity factory
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ITenantResolver, ClaimTenantResolver>(
            static provider => new ClaimTenantResolver(
                provider.GetRequiredService<IOptions<TenancyAspNetCoreOptions>>(),
                provider.GetRequiredService<IRequestIdentityFactory>())));
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ITenantResolver, RouteTenantResolver>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ITenantResolver, SubdomainTenantResolver>());

        return services;
    }

    /// <summary>
    /// Adds a custom tenant resolver to the resolver chain.
    /// </summary>
    /// <typeparam name="TResolver">The resolver type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="services"/> is null.
    /// </exception>
    /// <example>
    /// <code>
    /// services.AddEncinaTenancyAspNetCore()
    ///         .AddTenantResolver&lt;ApiKeyTenantResolver&gt;();
    /// </code>
    /// </example>
    public static IServiceCollection AddTenantResolver<TResolver>(this IServiceCollection services)
        where TResolver : class, ITenantResolver
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddEnumerable(ServiceDescriptor.Singleton<ITenantResolver, TResolver>());

        return services;
    }

    /// <summary>
    /// Adds a custom tenant resolver instance to the resolver chain.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="resolver">The resolver instance.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="services"/> or <paramref name="resolver"/> is null.
    /// </exception>
    /// <example>
    /// <code>
    /// services.AddEncinaTenancyAspNetCore()
    ///         .AddTenantResolver(new QueryStringTenantResolver("tenant"));
    /// </code>
    /// </example>
    public static IServiceCollection AddTenantResolver(
        this IServiceCollection services,
        ITenantResolver resolver)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(resolver);

        services.AddSingleton<ITenantResolver>(resolver);

        return services;
    }

    /// <summary>
    /// Adds a custom tenant resolver using a factory function.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="factory">Factory function to create the resolver.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="services"/> or <paramref name="factory"/> is null.
    /// </exception>
    /// <example>
    /// <code>
    /// services.AddEncinaTenancyAspNetCore()
    ///         .AddTenantResolver(sp =>
    ///         {
    ///             var cache = sp.GetRequiredService&lt;IMemoryCache&gt;();
    ///             return new CachedTenantResolver(cache);
    ///         });
    /// </code>
    /// </example>
    public static IServiceCollection AddTenantResolver(
        this IServiceCollection services,
        Func<IServiceProvider, ITenantResolver> factory)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(factory);

        services.AddSingleton<ITenantResolver>(factory);

        return services;
    }
}
