namespace Encina.NBomber;

/// <summary>
/// Workload family that a <c>--scenario</c> name selects.
/// </summary>
internal enum ScenarioFamily
{
    /// <summary>The <c>send_flow</c> (and, for mixed traffic, <c>publish_flow</c>) ping workload.</summary>
    Ping,

    /// <summary>ID generation workloads (<c>IdGenerationScenarioRunner</c>).</summary>
    IdGeneration,

    /// <summary>Messaging workloads (<c>MessagingScenarioRunner</c>).</summary>
    Messaging,

    /// <summary>Caching workloads (<c>CachingScenarioRunner</c>).</summary>
    Caching,

    /// <summary>Distributed locking workloads (<c>LockingScenarioRunner</c>).</summary>
    Locking,

    /// <summary>Message broker workloads (<c>BrokerScenarioRunner</c>).</summary>
    Brokers,

    /// <summary>Database workloads (<c>DatabaseScenarioRunner</c>); <c>--provider</c> is required.</summary>
    Database
}

/// <summary>
/// The one closed table of <c>--scenario</c> names the harness accepts. A name that is not in the table
/// is not run: the harness reports it and exits with <see cref="UnknownScenarioExitCode"/>.
/// </summary>
internal static class ScenarioRouter
{
    /// <summary>Exit code of a run whose <c>--scenario</c> value is not in the table.</summary>
    internal const int UnknownScenarioExitCode = 2;

    /// <summary>Exit code of a run whose arguments are unusable (a database scenario without a valid <c>--provider</c>).</summary>
    internal const int InvalidArgumentsExitCode = 2;

    /// <summary>Exit code of a run whose dispatch built no scenario to execute.</summary>
    internal const int NoScenariosExitCode = 1;

    private static readonly (string Name, ScenarioFamily Family)[] Entries =
    [
        (NbomberScenarios.SendBurst, ScenarioFamily.Ping),
        (NbomberScenarios.MixedTraffic, ScenarioFamily.Ping),
        (NbomberScenarios.IdGenSnowflake, ScenarioFamily.IdGeneration),
        (NbomberScenarios.IdGenUlid, ScenarioFamily.IdGeneration),
        (NbomberScenarios.IdGenUuidV7, ScenarioFamily.IdGeneration),
        (NbomberScenarios.IdGenShardPrefixed, ScenarioFamily.IdGeneration),
        (NbomberScenarios.IdGenAll, ScenarioFamily.IdGeneration),
        (NbomberScenarios.Messaging, ScenarioFamily.Messaging),
        (NbomberScenarios.Caching, ScenarioFamily.Caching),
        (NbomberScenarios.Locking, ScenarioFamily.Locking),
        (NbomberScenarios.Brokers, ScenarioFamily.Brokers),
        (NbomberScenarios.DbUow, ScenarioFamily.Database),
        (NbomberScenarios.DbTenancy, ScenarioFamily.Database),
        (NbomberScenarios.DbReadWrite, ScenarioFamily.Database)
    ];

    /// <summary>
    /// Gets the database feature a <c>db-*</c> scenario name selects.
    /// </summary>
    /// <param name="name">The normalized <c>--scenario</c> value.</param>
    /// <returns>The feature, or <see langword="null"/> when the name is not a database scenario.</returns>
    internal static DatabaseFeature? DatabaseFeatureOf(string? name) => name switch
    {
        NbomberScenarios.DbUow => DatabaseFeature.UnitOfWork,
        NbomberScenarios.DbTenancy => DatabaseFeature.Tenancy,
        NbomberScenarios.DbReadWrite => DatabaseFeature.ReadWrite,
        _ => null
    };

    /// <summary>Gets every known scenario name, in table order.</summary>
    internal static IReadOnlyList<string> KnownNames { get; } = Entries.Select(entry => entry.Name).ToArray();

    /// <summary>Gets the table as name and family pairs, in table order.</summary>
    internal static IReadOnlyList<(string Name, ScenarioFamily Family)> Table => Entries;

    /// <summary>
    /// Resolves a scenario name (already trimmed and lower-cased by <c>NbomberOptions.Normalize</c>).
    /// </summary>
    /// <param name="name">The <c>--scenario</c> value.</param>
    /// <param name="family">The family the name selects when it is known.</param>
    /// <returns><see langword="true"/> when the name is in the table.</returns>
    internal static bool TryResolve(string? name, out ScenarioFamily family)
    {
        foreach (var entry in Entries)
        {
            if (string.Equals(entry.Name, name, StringComparison.Ordinal))
            {
                family = entry.Family;
                return true;
            }
        }

        family = default;
        return false;
    }

    /// <summary>Gets the exit code that a dispatch which built <paramref name="scenarioCount"/> scenarios must return before running.</summary>
    /// <param name="scenarioCount">The number of scenarios the dispatch built.</param>
    /// <returns><see cref="NoScenariosExitCode"/> when nothing was built, otherwise 0.</returns>
    internal static int ExitCodeForBuiltScenarios(int scenarioCount)
        => scenarioCount == 0 ? NoScenariosExitCode : 0;

    /// <summary>
    /// Gets the exit code of a finished run from the request counts of each scenario. The error-rate threshold
    /// is not checked here: no workflow step reads <c>maxErrorRate</c> of <c>.github/ci/*.json</c> today.
    /// </summary>
    /// <param name="scenarios">The successful and failed request counts of every scenario that ran.</param>
    /// <returns>
    /// <see cref="NoScenariosExitCode"/> when no scenario ran or any scenario has no successful request
    /// (it ran no request, or every request failed: nothing was measured), otherwise 0.
    /// </returns>
    internal static int ExitCodeForRunStats(IReadOnlyCollection<(int Ok, int Fail)> scenarios)
        => scenarios.Count == 0 || scenarios.Any(s => s.Ok <= 0) ? NoScenariosExitCode : 0;

    /// <summary>Exit code of a run whose command line has an unknown option or an option without its value.</summary>
    internal const int ArgumentErrorExitCode = 2;

    /// <summary>Writes every command line error and returns <see cref="ArgumentErrorExitCode"/>.</summary>
    /// <param name="errors">The errors collected by <c>NbomberOptions.Parse</c>; they name options, never values.</param>
    /// <param name="error">The error stream.</param>
    internal static int ReportArgumentErrors(IEnumerable<string> errors, TextWriter error)
    {
        foreach (var message in errors)
        {
            error.WriteLine(message);
        }

        return ArgumentErrorExitCode;
    }

    /// <summary>Builds the message printed for an unknown scenario name.</summary>
    /// <param name="name">The unknown name.</param>
    internal static string UnknownScenarioMessage(string? name)
        => $"Unknown scenario '{name}'. Known scenarios: {string.Join(", ", KnownNames)}.";

    /// <summary>Writes the unknown scenario message to <paramref name="error"/> and returns the exit code.</summary>
    /// <param name="name">The unknown name.</param>
    /// <param name="error">The error stream.</param>
    /// <returns><see cref="UnknownScenarioExitCode"/>.</returns>
    internal static int ReportUnknown(string? name, TextWriter error)
    {
        error.WriteLine(UnknownScenarioMessage(name));
        return UnknownScenarioExitCode;
    }
}
