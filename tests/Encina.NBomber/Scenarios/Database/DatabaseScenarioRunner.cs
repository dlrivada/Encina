using NBomber.Contracts;

namespace Encina.NBomber.Scenarios.Database;

/// <summary>
/// Runner for database load test scenarios. Initialises the selected providers (each one starts its own
/// Testcontainers container) and builds the scenarios of one feature for each provider that came up.
/// </summary>
internal sealed class DatabaseScenarioRunner : IAsyncDisposable
{
    private readonly DatabaseFeature _feature;
    private readonly IReadOnlyList<string> _providers;
    private Dictionary<string, DatabaseScenarioContext> _contexts = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new instance of the <see cref="DatabaseScenarioRunner"/> class.
    /// </summary>
    /// <param name="feature">The database feature to test.</param>
    /// <param name="providers">The provider names to run (validated by the caller against <see cref="DatabaseProviderRegistry.AllProviders"/>).</param>
    public DatabaseScenarioRunner(DatabaseFeature feature, IReadOnlyList<string> providers)
    {
        ArgumentNullException.ThrowIfNull(providers);
        _feature = feature;
        _providers = DistinctProviders(providers);
    }

    /// <summary>Gets the providers the runner starts, without duplicates.</summary>
    internal IReadOnlyList<string> Providers => _providers;

    /// <summary>
    /// Removes duplicated provider names (case-insensitive), keeping the first spelling and the order.
    /// </summary>
    /// <param name="providers">The requested names.</param>
    /// <returns>The names without duplicates.</returns>
    internal static IReadOnlyList<string> DistinctProviders(IEnumerable<string> providers)
        => providers.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>
    /// Creates the scenarios of the feature for every provider that initialised.
    /// </summary>
    /// <returns>
    /// The scenarios to run; empty when every provider failed to initialise (the caller fails the run).
    /// </returns>
    public async Task<ScenarioProps[]> CreateScenariosAsync()
    {
        _contexts = await DatabaseWarmup.InitializeProvidersAsync(_providers).ConfigureAwait(false);

        var missing = FindMissingProviders(_providers, _contexts.Keys);
        if (missing.Count > 0)
        {
            // A provider that did not come up would be silently unmeasured: fail the run (zero scenarios, exit 1).
            Console.Error.WriteLine($"Provider(s) not initialised: {string.Join(", ", missing)}.");
            await DisposeAsync().ConfigureAwait(false);
            return [];
        }

        var scenarios = new List<ScenarioProps>();
        foreach (var context in _contexts.Values)
        {
            scenarios.AddRange(CreateFeatureScenarios(context));
        }

        return scenarios.ToArray();
    }

    /// <summary>
    /// Disposes the provider contexts (and their containers).
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        await DatabaseWarmup.DisposeProvidersAsync(_contexts.Values).ConfigureAwait(false);
        _contexts.Clear();
    }

    /// <summary>
    /// Gets the requested providers that are not among the initialised ones.
    /// </summary>
    /// <param name="requested">The provider names asked for with <c>--provider</c>.</param>
    /// <param name="initialised">The provider names that initialised.</param>
    /// <returns>The missing names, in request order (empty when every requested provider is up).</returns>
    internal static IReadOnlyList<string> FindMissingProviders(IEnumerable<string> requested, IEnumerable<string> initialised)
    {
        var up = new HashSet<string>(initialised, StringComparer.OrdinalIgnoreCase);
        return requested.Where(name => !up.Contains(name)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private IEnumerable<ScenarioProps> CreateFeatureScenarios(DatabaseScenarioContext context)
    {
        switch (_feature)
        {
            case DatabaseFeature.UnitOfWork:
                return new UnitOfWorkScenarioFactory(context).CreateScenarios();
            case DatabaseFeature.Tenancy:
                return new TenancyScenarioFactory(context).CreateScenarios();
            case DatabaseFeature.ReadWrite when !context.SupportsReadWriteSeparation:
                // The caller rejects these providers before initialisation (exit 2); never omit one silently.
                throw new InvalidOperationException($"Provider '{context.ProviderName}' does not support read/write separation.");
            case DatabaseFeature.ReadWrite:
                return new ReadWriteSeparationScenarioFactory(context).CreateScenarios();
            default:
                throw new InvalidOperationException($"Unknown database feature '{_feature}'.");
        }
    }
}
