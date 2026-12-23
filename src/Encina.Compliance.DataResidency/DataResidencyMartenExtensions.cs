using Encina.Compliance.DataResidency.Aggregates;
using Encina.Compliance.DataResidency.ReadModels;
using Encina.Marten;
using Encina.Marten.Projections;

using Microsoft.Extensions.DependencyInjection;

namespace Encina.Compliance.DataResidency;

/// <summary>
/// Extension methods for registering data residency event-sourced aggregate repositories with Marten.
/// </summary>
public static class DataResidencyMartenExtensions
{
    /// <summary>
    /// Registers the data residency aggregate repositories with Marten.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <remarks>
    /// <para>
    /// Registers <see cref="IAggregateRepository{TAggregate}"/> for each data residency aggregate:
    /// <list type="bullet">
    /// <item><see cref="ResidencyPolicyAggregate"/> — Residency policy lifecycle</item>
    /// <item><see cref="DataLocationAggregate"/> — Data location lifecycle</item>
    /// </list>
    /// and registers <see cref="DataLocationProjection"/> for <see cref="DataLocationReadModel"/>,
    /// the read model every data location query filters by tenant (#5329).
    /// </para>
    /// <para>
    /// This method should be called alongside <see cref="ServiceCollectionExtensions.AddEncinaDataResidency"/>
    /// when using Marten as the event store. The aggregate repositories are registered separately to allow
    /// use of data residency services without Marten (e.g., during testing with custom implementations).
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// services.AddEncinaDataResidency(options =>
    /// {
    ///     options.DefaultRegion = RegionRegistry.DE;
    ///     options.EnforcementMode = DataResidencyEnforcementMode.Block;
    /// });
    ///
    /// // Register Marten aggregate repositories
    /// services.AddDataResidencyAggregates();
    /// </code>
    /// </example>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> is null.</exception>
    public static IServiceCollection AddDataResidencyAggregates(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddAggregateRepository<ResidencyPolicyAggregate>();
        services.AddAggregateRepository<DataLocationAggregate>();

        // The data location read model is queried by tenant (#5329), so its projection must run
        // for the tenant filter to find anything.
        services.AddProjection<DataLocationProjection, DataLocationReadModel>();

        return services;
    }
}
