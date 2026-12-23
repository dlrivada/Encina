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
        _providers = providers;
    }

    /// <summary>
    /// Creates the scenarios of the feature for every provider that initialised.
    /// </summary>
    /// <returns>
    /// The scenarios to run; empty when every provider failed to initialise (the caller fails the run).
    /// </returns>
    public async Task<ScenarioProps[]> CreateScenariosAsync()
    {
        _contexts = await DatabaseWarmup.InitializeProvidersAsync(_providers).ConfigureAwait(false);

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

    private IEnumerable<ScenarioProps> CreateFeatureScenarios(DatabaseScenarioContext context)
    {
        switch (_feature)
        {
            case DatabaseFeature.UnitOfWork:
                return new UnitOfWorkScenarioFactory(context).CreateScenarios();
            case DatabaseFeature.Tenancy:
                return new TenancyScenarioFactory(context).CreateScenarios();
            case DatabaseFeature.ReadWrite when !context.SupportsReadWriteSeparation:
                Console.WriteLine($"Provider {context.ProviderName} does not support read/write separation: skipped.");
                return [];
            case DatabaseFeature.ReadWrite:
                return new ReadWriteSeparationScenarioFactory(context).CreateScenarios();
            default:
                throw new InvalidOperationException($"Unknown database feature '{_feature}'.");
        }
    }
}
