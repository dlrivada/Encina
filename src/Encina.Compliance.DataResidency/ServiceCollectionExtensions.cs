using System.Reflection;

using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Health;
using Encina.Compliance.DataResidency.Services;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Encina.Compliance.DataResidency;

/// <summary>
/// Extension methods for configuring Encina Data Residency compliance services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds Encina Data Residency (GDPR Chapter V — International Transfers) services
    /// to the specified <see cref="IServiceCollection"/>.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configure">Optional action to configure <see cref="DataResidencyOptions"/>.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <remarks>
    /// <para>
    /// This method registers the following services:
    /// <list type="bullet">
    /// <item><see cref="DataResidencyOptions"/> — Configured via the provided action, validated at first access</item>
    /// <item><see cref="IResidencyPolicyService"/> → <see cref="DefaultResidencyPolicyService"/> (Scoped, using TryAdd)</item>
    /// <item><see cref="IDataLocationService"/> → <see cref="DefaultDataLocationService"/> (Scoped, using TryAdd)</item>
    /// <item><see cref="ICrossBorderTransferValidator"/> → <see cref="DefaultCrossBorderTransferValidator"/> (Singleton, using TryAdd)</item>
    /// <item><see cref="IRegionContextProvider"/> → <see cref="DefaultRegionContextProvider"/> (Singleton, using TryAdd)</item>
    /// <item><see cref="IAdequacyDecisionProvider"/> → <see cref="DefaultAdequacyDecisionProvider"/> (Singleton, using TryAdd)</item>
    /// <item><see cref="IRegionRouter"/> → <see cref="DefaultRegionRouter"/> (Scoped, using TryAdd)</item>
    /// <item><see cref="DataResidencyPipelineBehavior{TRequest, TResponse}"/> (Transient, using TryAddEnumerable)</item>
    /// </list>
    /// </para>
    /// <para>
    /// <b>Default registrations:</b>
    /// All service registrations use <c>TryAdd</c>, allowing you to register custom
    /// implementations before calling this method. The default implementations use
    /// Marten event-sourced aggregates (command side) and read model repositories (query side).
    /// </para>
    /// <para>
    /// <b>Marten aggregates:</b>
    /// Call <see cref="DataResidencyMartenExtensions.AddDataResidencyAggregates"/>
    /// separately to register the event-sourced aggregate repositories with Marten.
    /// </para>
    /// <para>
    /// <b>Conditional registrations:</b>
    /// <list type="bullet">
    /// <item>Health check: Only registered when <see cref="DataResidencyOptions.AddHealthCheck"/> is <c>true</c></item>
    /// <item>Auto-registration: Only registered when <see cref="DataResidencyOptions.AutoRegisterFromAttributes"/> is <c>true</c></item>
    /// </list>
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// // Basic setup with Marten event sourcing
    /// services.AddEncinaDataResidency(options =>
    /// {
    ///     options.DefaultRegion = RegionRegistry.DE;
    ///     options.EnforcementMode = DataResidencyEnforcementMode.Block;
    ///     options.AddHealthCheck = true;
    ///     options.AssembliesToScan.Add(typeof(Program).Assembly);
    ///     options.AddPolicy("healthcare-data", p => p.AllowEU().RequireAdequacyDecision());
    /// });
    ///
    /// // Register Marten aggregate repositories
    /// services.AddDataResidencyAggregates();
    /// </code>
    /// </example>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> is null.</exception>
    public static IServiceCollection AddEncinaDataResidency(
        this IServiceCollection services,
        Action<DataResidencyOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Configure and validate options
        ConfigureOptions(services, configure);

        services.TryAddSingleton<IValidateOptions<DataResidencyOptions>, DataResidencyOptionsValidator>();

        // Ensure TimeProvider is available (generic host registers it, but standalone DI may not)
        services.TryAddSingleton(TimeProvider.System);

        // Ensure the request context accessor is available (AddEncina() registers it, but
        // Encina.Compliance.DataResidency can also be added standalone) — DefaultResidencyPolicyService
        // needs it to scope policy queries by the ambient tenant (#5246).
        services.TryAddSingleton<IRequestContextAccessor, RequestContextAccessor>();

        // Register CQRS service implementations (TryAdd allows override by custom implementations)
        services.TryAddScoped<IResidencyPolicyService, DefaultResidencyPolicyService>();
        services.TryAddScoped<IDataLocationService, DefaultDataLocationService>();

        // Register stateless high-level service implementations
        services.TryAddSingleton<ICrossBorderTransferValidator, DefaultCrossBorderTransferValidator>();
        services.TryAddSingleton<IRegionContextProvider, DefaultRegionContextProvider>();
        services.TryAddSingleton<IAdequacyDecisionProvider, DefaultAdequacyDecisionProvider>();
        services.TryAddSingleton<IRecipientCertificationResolver, NullRecipientCertificationResolver>();
        services.TryAddScoped<IRegionRouter, DefaultRegionRouter>();

        // Register pipeline behavior
        services.TryAddEnumerable(ServiceDescriptor.Transient(typeof(IPipelineBehavior<,>), typeof(DataResidencyPipelineBehavior<,>)));

        // Instantiate options to inspect flags for conditional registrations
        var optionsInstance = new DataResidencyOptions();
        configure?.Invoke(optionsInstance);

        AddHealthCheck(services, optionsInstance);
        AddAutoRegistration(services, optionsInstance, Assembly.GetCallingAssembly());
        AddFluentPolicies(services, optionsInstance);

        return services;
    }

    private static void ConfigureOptions(IServiceCollection services, Action<DataResidencyOptions>? configure)
    {
        if (configure is not null)
        {
            services.Configure(configure);
        }
        else
        {
            services.Configure<DataResidencyOptions>(_ => { });
        }
    }

    private static void AddHealthCheck(IServiceCollection services, DataResidencyOptions options)
    {
        if (options.AddHealthCheck)
        {
            services.AddHealthChecks()
                .AddCheck<DataResidencyHealthCheck>(
                    DataResidencyHealthCheck.DefaultName,
                    tags: DataResidencyHealthCheck.Tags);
        }
    }

    private static void AddAutoRegistration(IServiceCollection services, DataResidencyOptions options, Assembly callingAssembly)
    {
        // Auto-registration from [DataResidency] attributes
        if (options.AutoRegisterFromAttributes)
        {
            var assembliesToScan = options.AssembliesToScan.Count > 0
                ? options.AssembliesToScan
                : [Assembly.GetEntryAssembly() ?? callingAssembly];

            // Register descriptor and hosted service for deferred auto-registration
            services.AddSingleton(new DataResidencyAutoRegistrationDescriptor(assembliesToScan));
            services.AddHostedService<DataResidencyAutoRegistrationHostedService>();
        }
    }

    private static void AddFluentPolicies(IServiceCollection services, DataResidencyOptions options)
    {
        // Register fluent-configured policies for auto-creation at startup
        if (options.ConfiguredPolicies.Count > 0)
        {
            services.AddSingleton(new DataResidencyFluentPolicyDescriptor(options.ConfiguredPolicies));
            // The auto-registration hosted service or a separate initializer will create these
            if (!options.AutoRegisterFromAttributes)
            {
                // If auto-registration is disabled but fluent policies exist,
                // still register the auto-registration service to process fluent policies
                var assembliesToScan = options.AssembliesToScan.Count > 0
                    ? options.AssembliesToScan
                    : (IReadOnlyList<Assembly>)[];

                services.TryAddSingleton(new DataResidencyAutoRegistrationDescriptor(assembliesToScan));
                services.AddHostedService<DataResidencyFluentPolicyHostedService>();
            }
        }
    }
}
