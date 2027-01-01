using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Encina;
using Encina.NBomber;
using Encina.NBomber.Scenarios.Brokers;
using Encina.NBomber.Scenarios.Caching;
using Encina.NBomber.Scenarios.Database;
using Encina.NBomber.Scenarios.IdGeneration;
using Encina.NBomber.Scenarios.Locking;
using Encina.NBomber.Scenarios.Messaging;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using NBomber.Contracts;
using NBomber.CSharp;
using static LanguageExt.Prelude;

var options = NbomberOptions.Parse(Environment.GetCommandLineArgs().Skip(1).ToArray());
if (options.HelpRequested)
{
    Console.WriteLine(NbomberOptions.Usage);
    return 0;
}

options.Normalize();

if (options.ArgumentErrors.Count > 0)
{
    return ScenarioRouter.ReportArgumentErrors(options.ArgumentErrors, Console.Error);
}

if (!ScenarioRouter.TryResolve(options.Scenario, out var scenarioFamily))
{
    return ScenarioRouter.ReportUnknown(options.Scenario, Console.Error);
}

var databaseSelectionError = options.ValidateDatabaseSelection();
if (databaseSelectionError is not null)
{
    Console.Error.WriteLine(databaseSelectionError);
    return ScenarioRouter.InvalidArgumentsExitCode;
}

Console.WriteLine("Encina NBomber Harness");
Console.WriteLine($"Scenario: {options.Scenario}");
Console.WriteLine($"Duration: {options.Duration}. Warm-up: {options.WarmUp}. Report interval: {options.ReportingInterval}.");
Console.WriteLine($"Send rate: {options.SendRate} ops/sec. Publish rate: {options.PublishRate} ops/sec.");
if (!string.IsNullOrEmpty(options.ProfilePath))
{
    Console.WriteLine($"Profile: {options.ProfilePath}");
}

var services = new ServiceCollection();
services.AddEncina(config => config.RegisterServicesFromAssemblyContaining<PingCommand>());

using var provider = services.BuildServiceProvider(new ServiceProviderOptions
{
    ValidateOnBuild = false,
    ValidateScopes = false
});

await WarmUpEncinaAsync(provider, options).ConfigureAwait(false);

var reportDirectory = PrepareReportDirectory(options);

// Create scenarios based on scenario type
ScenarioProps[] scenarios;
MessagingScenarioRunner? messagingRunner = null;
CachingScenarioRunner? cachingRunner = null;
LockingScenarioRunner? lockingRunner = null;
BrokerScenarioRunner? brokerRunner = null;
IdGenerationScenarioRunner? idGenRunner = null;
DatabaseScenarioRunner? databaseRunner = null;

if (scenarioFamily == ScenarioFamily.Database)
{
    var databaseFeature = ScenarioRouter.DatabaseFeatureOf(options.Scenario)!.Value;
    Console.WriteLine($"Database Feature: {databaseFeature}");
    Console.WriteLine($"Database Providers: {string.Join(", ", options.ProviderList)}");
    databaseRunner = new DatabaseScenarioRunner(databaseFeature, options.ProviderList);
    scenarios = await databaseRunner.CreateScenariosAsync().ConfigureAwait(false);
}
else if (scenarioFamily == ScenarioFamily.IdGeneration)
{
    // Auto-detect feature from scenario name if not explicitly set via --idgen-feature
    var idGenFeature = options.Scenario switch
    {
        NbomberScenarios.IdGenSnowflake => IdGenerationFeature.Snowflake,
        NbomberScenarios.IdGenUlid => IdGenerationFeature.Ulid,
        NbomberScenarios.IdGenUuidV7 => IdGenerationFeature.UuidV7,
        NbomberScenarios.IdGenShardPrefixed => IdGenerationFeature.ShardPrefixed,
        _ => options.IdGenerationFeature
    };

    Console.WriteLine($"ID Generation Feature: {idGenFeature}");
    idGenRunner = new IdGenerationScenarioRunner(idGenFeature, options.SendRate, options.Duration);
    scenarios = await idGenRunner.CreateScenariosAsync().ConfigureAwait(false);
}
else if (scenarioFamily == ScenarioFamily.Messaging)
{
    Console.WriteLine($"Messaging Feature: {options.MessagingFeature}");
    messagingRunner = new MessagingScenarioRunner(options.MessagingFeature);
    scenarios = await messagingRunner.CreateScenariosAsync().ConfigureAwait(false);
}
else if (scenarioFamily == ScenarioFamily.Caching)
{
    Console.WriteLine($"Caching Feature: {options.CachingFeature}");
    Console.WriteLine($"Caching Provider: {options.CachingProvider ?? "default"}");
    cachingRunner = new CachingScenarioRunner(options.CachingFeature, options.CachingProvider);
    scenarios = await cachingRunner.CreateScenariosAsync().ConfigureAwait(false);
}
else if (scenarioFamily == ScenarioFamily.Locking)
{
    Console.WriteLine($"Locking Feature: {options.LockingFeature}");
    Console.WriteLine($"Locking Provider: {options.LockingProvider ?? "default"}");
    lockingRunner = new LockingScenarioRunner(options.LockingFeature, options.LockingProvider);
    scenarios = await lockingRunner.CreateScenariosAsync().ConfigureAwait(false);
}
else if (scenarioFamily == ScenarioFamily.Brokers)
{
    Console.WriteLine($"Broker Feature: {options.BrokerFeature}");
    Console.WriteLine($"Broker Provider: {options.BrokerProvider ?? "default"}");
    brokerRunner = new BrokerScenarioRunner(options.BrokerFeature, options.BrokerProvider);
    scenarios = await brokerRunner.CreateScenariosAsync().ConfigureAwait(false);
}
else
{
    scenarios = ScenarioFactory.CreateScenarios(options, provider);
}

Console.WriteLine($"Report directory: {reportDirectory}");
Console.WriteLine($"Scenarios to run: {scenarios.Length}");
Console.WriteLine();

var buildExitCode = ScenarioRouter.ExitCodeForBuiltScenarios(scenarios.Length);
if (buildExitCode != 0)
{
    // A run that measures nothing is a failed run, not a green one.
    Console.Error.WriteLine($"Scenario '{options.Scenario}' built no scenario to run (provider unavailable or misconfigured).");
    await DisposeRunnersAsync().ConfigureAwait(false);
    return buildExitCode;
}

var runExitCode = ScenarioExecutor.RunAndGetExitCode(
    scenarios, options.Scenario, reportDirectory, options.ReportingInterval, Console.Error);

await DisposeRunnersAsync().ConfigureAwait(false);

Console.WriteLine();
Console.WriteLine("NBomber run completed.");

// The artifacts are written before the exit code is returned, whatever the code is.
ArtifactWriter.WriteArtifacts(reportDirectory, options);

return runExitCode;

// Cleanup messaging/caching/locking/broker/id generation resources
async Task DisposeRunnersAsync()
{
    if (messagingRunner is not null)
    {
        await messagingRunner.DisposeAsync().ConfigureAwait(false);
    }

    if (cachingRunner is not null)
    {
        await cachingRunner.DisposeAsync().ConfigureAwait(false);
    }

    if (lockingRunner is not null)
    {
        await lockingRunner.DisposeAsync().ConfigureAwait(false);
    }

    if (brokerRunner is not null)
    {
        await brokerRunner.DisposeAsync().ConfigureAwait(false);
    }

    if (idGenRunner is not null)
    {
        await idGenRunner.DisposeAsync().ConfigureAwait(false);
    }

    if (databaseRunner is not null)
    {
        await databaseRunner.DisposeAsync().ConfigureAwait(false);
    }
}

static async Task WarmUpEncinaAsync(IServiceProvider provider, NbomberOptions options)
{
    try
    {
        using var scope = provider.CreateScope();
        var Encina = scope.ServiceProvider.GetRequiredService<IEncina>();

        var sendResult = await Encina.Send(new PingCommand(-1), CancellationToken.None).ConfigureAwait(false);
        if (sendResult.IsLeft)
        {
            Console.WriteLine($"Warm-up send failed: {sendResult.LeftToList().First().Message}");
        }

        if (options.RequiresPublishWarmUp)
        {
            var publishResult = await Encina.Publish(new BroadcastNotification(-1), CancellationToken.None).ConfigureAwait(false);
            if (publishResult.IsLeft)
            {
                Console.WriteLine($"Warm-up publish failed: {publishResult.LeftToList().First().Message}");
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Warm-up threw an exception: {ex.Message}");
    }
}

static string PrepareReportDirectory(NbomberOptions options)
{
    var directory = !string.IsNullOrEmpty(options.OutputDirectory)
        ? Path.GetFullPath(options.OutputDirectory)
        : Path.Combine("artifacts", "load-metrics", $"nbomber-{DateTime.UtcNow:yyyy-MM-dd.HHmmss}");

    Directory.CreateDirectory(directory);
    return directory;
}

internal static class ScenarioFactory
{
    internal static ScenarioProps[] CreateScenarios(NbomberOptions options, IServiceProvider provider)
    {
        var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();
        var scenarios = new List<ScenarioProps>
        {
            CreateSendScenario(scopeFactory, options)
        };

        if (options.Scenario == NbomberScenarios.MixedTraffic && options.PublishRate > 0)
        {
            scenarios.Add(CreatePublishScenario(scopeFactory, options));
        }

        return scenarios.ToArray();
    }

    private static ScenarioProps CreateSendScenario(IServiceScopeFactory scopeFactory, NbomberOptions options)
    {
        return Scenario.Create("send_flow", async context =>
        {
            using var scope = scopeFactory.CreateScope();
            var Encina = scope.ServiceProvider.GetRequiredService<IEncina>();
            var command = new PingCommand(HarnessState.NextSendId());

            var outcome = await Encina.Send(command, CancellationToken.None).ConfigureAwait(false);
            if (outcome.IsLeft)
            {
                var error = outcome.LeftToList().First();
                return Response.Fail(GetErrorMessage(error), statusCode: "Encina_error");
            }

            return Response.Ok();
        })
        .WithWarmUpDuration(options.WarmUp)
        .WithLoadSimulations(Simulation.Inject(rate: options.SendRate, interval: TimeSpan.FromSeconds(1), during: options.Duration));
    }

    private static ScenarioProps CreatePublishScenario(IServiceScopeFactory scopeFactory, NbomberOptions options)
    {
        return Scenario.Create("publish_flow", async context =>
        {
            using var scope = scopeFactory.CreateScope();
            var Encina = scope.ServiceProvider.GetRequiredService<IEncina>();
            var notification = new BroadcastNotification(HarnessState.NextPublishId());

            var outcome = await Encina.Publish(notification, CancellationToken.None).ConfigureAwait(false);
            if (outcome.IsLeft)
            {
                var error = outcome.LeftToList().First();
                return Response.Fail(GetErrorMessage(error), statusCode: "Encina_error");
            }

            return Response.Ok();
        })
        .WithWarmUpDuration(options.WarmUp)
        .WithLoadSimulations(Simulation.Inject(rate: options.PublishRate, interval: TimeSpan.FromSeconds(1), during: options.Duration));
    }

    private static string GetErrorMessage(EncinaError error)
        => string.IsNullOrWhiteSpace(error.Message) ? "Encina failure" : error.Message;
}


internal static class HarnessState
{
    private static long _sendSequence;
    private static long _publishSequence;

    public static long NextSendId() => Interlocked.Increment(ref _sendSequence);

    public static long NextPublishId() => Interlocked.Increment(ref _publishSequence);
}

internal static class NbomberScenarios
{
    internal const string SendBurst = "send-burst";
    internal const string MixedTraffic = "mixed-traffic";

    // Database scenarios: the name selects the feature, --provider selects the providers (required)
    internal const string DbUow = "db-uow";
    internal const string DbTenancy = "db-tenancy";
    internal const string DbReadWrite = "db-readwrite";

    // Family names: the feature and provider come from the --*-feature and --*-provider flags
    internal const string Messaging = "messaging";
    internal const string Caching = "caching";
    internal const string Locking = "locking";
    internal const string Brokers = "brokers";

    // ID generation scenarios
    internal const string IdGenSnowflake = "idgen-snowflake";
    internal const string IdGenUlid = "idgen-ulid";
    internal const string IdGenUuidV7 = "idgen-uuidv7";
    internal const string IdGenShardPrefixed = "idgen-shardprefixed";
    internal const string IdGenAll = "idgen-all";
}

/// <summary>
/// Feature categories for database load testing.
/// </summary>
internal enum DatabaseFeature
{
    /// <summary>Unit of Work - concurrent transactions.</summary>
    UnitOfWork,

    /// <summary>Multi-Tenancy - tenant isolation under load.</summary>
    Tenancy,

    /// <summary>Read/Write Separation - replica distribution.</summary>
    ReadWrite
}


internal sealed class NbomberOptions
{
    private static readonly JsonSerializerOptions ProfileSerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly System.Collections.Generic.HashSet<string> KnownFlags = new(StringComparer.Ordinal)
    {
        "--profile", "--scenario", "--duration", "--warmup", "--send-rate", "--publish-rate",
        "--reporting-interval", "--output", "--provider", "--messaging-feature",
        "--caching-feature", "--caching-provider", "--locking-feature", "--locking-provider",
        "--broker-feature", "--broker-provider", "--idgen-feature"
    };

    public string Scenario { get; set; } = NbomberScenarios.SendBurst;

    public TimeSpan Duration { get; set; } = TimeSpan.FromMinutes(1);

    public TimeSpan WarmUp { get; set; } = TimeSpan.FromSeconds(10);

    public int SendRate { get; set; } = 240_000;

    public int PublishRate { get; set; } = 90_000;

    public TimeSpan ReportingInterval { get; set; } = TimeSpan.FromSeconds(10);

    public string? OutputDirectory { get; set; }

    public string? ProfilePath { get; private set; }

    /// <summary>
    /// Gets the command line errors found by <see cref="Parse"/> (unknown option, option without its value).
    /// They name options only, never values, which may be secrets.
    /// </summary>
    public List<string> ArgumentErrors { get; } = [];

    /// <summary>Gets a value indicating whether <c>--help</c> (or <c>-h</c>) was given.</summary>
    public bool HelpRequested { get; private set; }

    /// <summary>Gets the usage text printed for <c>--help</c>.</summary>
    public static string Usage =>
        "Usage: Encina.NBomber [options]" + Environment.NewLine
        + "Options (each takes a value): " + string.Join(", ", KnownFlags.Order(StringComparer.Ordinal)) + Environment.NewLine
        + "  -h, --help   Print this text and exit with 0." + Environment.NewLine
        + "Scenarios (--scenario): " + string.Join(", ", ScenarioRouter.KnownNames) + Environment.NewLine
        + "Exit codes: 0 run finished, 1 nothing measured or a provider/profile failed, 2 invalid arguments.";

    /// <summary>
    /// Database providers to test (comma-separated, e.g., "efcore-postgresql,dapper-mysql").
    /// </summary>
    public string? Providers { get; set; }

    /// <summary>
    /// Messaging feature to test (inmemorybus, dispatcher, all).
    /// </summary>
    public MessagingFeature MessagingFeature { get; set; } = MessagingFeature.All;

    /// <summary>
    /// Caching feature to test (memory, redis, hybrid, all).
    /// </summary>
    public CachingFeature CachingFeature { get; set; } = CachingFeature.All;

    /// <summary>
    /// Caching provider name (memory, redis, redis-valkey, redis-garnet, hybrid).
    /// </summary>
    public string? CachingProvider { get; set; }

    /// <summary>
    /// Locking feature to test (inmemory, redis, sqlserver, all).
    /// </summary>
    public LockingFeature LockingFeature { get; set; } = LockingFeature.All;

    /// <summary>
    /// Locking provider name (inmemory, redis, sqlserver, valkey, garnet, dragonfly, keydb).
    /// </summary>
    public string? LockingProvider { get; set; }

    /// <summary>
    /// Broker feature to test (rabbitmq, kafka, nats, mqtt, all).
    /// </summary>
    public BrokerFeature BrokerFeature { get; set; } = BrokerFeature.All;

    /// <summary>
    /// Broker provider name (rabbitmq, kafka, nats, mqtt).
    /// </summary>
    public string? BrokerProvider { get; set; }

    /// <summary>
    /// Gets the parsed list of provider names.
    /// </summary>
    public IReadOnlyList<string> ProviderList => Encina.NBomber.Scenarios.Database.DatabaseProviderRegistry.ParseProviderList(Providers);

    /// <summary>
    /// ID generation feature to test (snowflake, ulid, uuidv7, shardprefixed, all).
    /// </summary>
    public IdGenerationFeature IdGenerationFeature { get; set; } = IdGenerationFeature.All;

    public bool RequiresPublishWarmUp => Scenario == NbomberScenarios.MixedTraffic && PublishRate > 0;

    public void Normalize()
    {
        Scenario = Scenario?.Trim().ToLowerInvariant() ?? NbomberScenarios.SendBurst;

        if (Duration <= TimeSpan.Zero)
        {
            Console.WriteLine("Duration must be positive. Falling back to 00:01:00.");
            Duration = TimeSpan.FromMinutes(1);
        }

        if (WarmUp < TimeSpan.Zero)
        {
            Console.WriteLine("Warm-up cannot be negative. Using 00:00:00.");
            WarmUp = TimeSpan.Zero;
        }

        if (ReportingInterval <= TimeSpan.Zero)
        {
            ReportingInterval = TimeSpan.FromSeconds(10);
        }

        if (SendRate <= 0)
        {
            Console.WriteLine("Send rate must be greater than zero. Using 1 ops/sec.");
            SendRate = 1;
        }

        if (PublishRate < 0)
        {
            PublishRate = 0;
        }

        if (WarmUp > Duration)
        {
            Console.WriteLine("Warm-up duration exceeds scenario duration. Clamping warm-up to match the scenario length.");
            WarmUp = Duration;
        }
    }

    public static NbomberOptions Parse(string[] args)
    {
        var options = new NbomberOptions();
        string? profile = null;
        var overrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < args.Length; index++)
        {
            var current = args[index];
            switch (current)
            {
                case "--help" or "-h":
                    options.HelpRequested = true;
                    break;
                case "--profile" when TryReadValue(args, ref index, out var profileValue):
                    profile = profileValue;
                    break;
                case "--scenario" when TryReadValue(args, ref index, out var scenario):
                    overrides[current] = scenario;
                    break;
                case "--duration" when TryReadValue(args, ref index, out var duration):
                    overrides[current] = duration;
                    break;
                case "--warmup" when TryReadValue(args, ref index, out var warmup):
                    overrides[current] = warmup;
                    break;
                case "--send-rate" when TryReadValue(args, ref index, out var sendRate):
                    overrides[current] = sendRate;
                    break;
                case "--publish-rate" when TryReadValue(args, ref index, out var publishRate):
                    overrides[current] = publishRate;
                    break;
                case "--reporting-interval" when TryReadValue(args, ref index, out var reportingInterval):
                    overrides[current] = reportingInterval;
                    break;
                case "--output" when TryReadValue(args, ref index, out var output):
                    overrides[current] = output;
                    break;
                case "--provider" when TryReadValue(args, ref index, out var provider):
                    overrides[current] = provider;
                    break;
                case "--messaging-feature" when TryReadValue(args, ref index, out var msgFeature):
                    overrides[current] = msgFeature;
                    break;
                case "--caching-feature" when TryReadValue(args, ref index, out var cacheFeature):
                    overrides[current] = cacheFeature;
                    break;
                case "--caching-provider" when TryReadValue(args, ref index, out var cacheProvider):
                    overrides[current] = cacheProvider;
                    break;
                case "--locking-feature" when TryReadValue(args, ref index, out var lockFeature):
                    overrides[current] = lockFeature;
                    break;
                case "--locking-provider" when TryReadValue(args, ref index, out var lockProvider):
                    overrides[current] = lockProvider;
                    break;
                case "--broker-feature" when TryReadValue(args, ref index, out var brokerFeature):
                    overrides[current] = brokerFeature;
                    break;
                case "--broker-provider" when TryReadValue(args, ref index, out var brokerProvider):
                    overrides[current] = brokerProvider;
                    break;
                case "--idgen-feature" when TryReadValue(args, ref index, out var idGenFeature):
                    overrides[current] = idGenFeature;
                    break;
                default:
                    // Names only, never the argument itself: a stray value may be a secret.
                    options.ArgumentErrors.Add(KnownFlags.Contains(current)
                        ? $"Option '{current}' is missing its value."
                        : current.StartsWith("--", StringComparison.Ordinal)
                            ? $"Unknown option '{OptionName(current)}'."
                            : $"Unexpected argument at position {index + 1} (not an option name or the value of one).");
                    break;
            }
        }

        // A bad command line is exit 2 before anything else: a profile that cannot load would exit 1 first.
        if (!string.IsNullOrEmpty(profile) && options.ArgumentErrors.Count == 0)
        {
            options.LoadProfile(profile!);
        }

        foreach (var (key, value) in overrides)
        {
            switch (key)
            {
                case "--scenario":
                    options.Scenario = value;
                    break;
                case "--duration" when TimeSpan.TryParse(value, out var parsedDuration):
                    options.Duration = parsedDuration;
                    break;
                case "--duration":
                    Console.WriteLine($"Invalid duration '{value}'.");
                    break;
                case "--warmup" when TimeSpan.TryParse(value, out var parsedWarmup):
                    options.WarmUp = parsedWarmup;
                    break;
                case "--warmup":
                    Console.WriteLine($"Invalid warm-up '{value}'.");
                    break;
                case "--send-rate" when int.TryParse(value, out var parsedSendRate):
                    options.SendRate = parsedSendRate;
                    break;
                case "--send-rate":
                    Console.WriteLine($"Invalid send rate '{value}'.");
                    break;
                case "--publish-rate" when int.TryParse(value, out var parsedPublishRate):
                    options.PublishRate = parsedPublishRate;
                    break;
                case "--publish-rate":
                    Console.WriteLine($"Invalid publish rate '{value}'.");
                    break;
                case "--reporting-interval" when TimeSpan.TryParse(value, out var parsedInterval):
                    options.ReportingInterval = parsedInterval;
                    break;
                case "--reporting-interval":
                    Console.WriteLine($"Invalid reporting interval '{value}'.");
                    break;
                case "--output":
                    options.OutputDirectory = value;
                    break;
                case "--provider":
                    options.Providers = value;
                    break;
                case "--messaging-feature":
                    options.Guarded(key, () => options.MessagingFeature = ParseMessagingFeature(value));
                    break;
                case "--caching-feature":
                    options.Guarded(key, () => options.CachingFeature = ParseCachingFeature(value));
                    break;
                case "--caching-provider":
                    options.CachingProvider = value;
                    ValidateCachingProvider(value);
                    break;
                case "--locking-feature":
                    options.Guarded(key, () => options.LockingFeature = ParseLockingFeature(value));
                    break;
                case "--locking-provider":
                    options.LockingProvider = value;
                    ValidateLockingProvider(value);
                    break;
                case "--broker-feature":
                    options.Guarded(key, () => options.BrokerFeature = ParseBrokerFeature(value));
                    break;
                case "--broker-provider":
                    options.BrokerProvider = value;
                    ValidateBrokerProvider(value);
                    break;
                case "--idgen-feature":
                    options.Guarded(key, () => options.IdGenerationFeature = ParseIdGenerationFeature(value));
                    break;
            }
        }

        return options;
    }

    private static void ValidateCachingProvider(string providerName)
    {
        if (!CacheProviderRegistry.IsKnownProvider(providerName))
        {
            var validList = string.Join(", ", CacheProviderRegistry.GetAllProviderNames());
            Console.Error.WriteLine($"Invalid caching provider: {providerName}");
            Console.Error.WriteLine($"Valid providers: {validList}");
            Environment.Exit(1);
        }
    }

    /// <summary>
    /// Checks the <c>--provider</c> selection of a database scenario (<c>db-uow</c>, <c>db-tenancy</c>,
    /// <c>db-readwrite</c>); call it after <see cref="Normalize"/>.
    /// </summary>
    /// <returns>The error text (with the valid names) when the selection is not usable, otherwise <see langword="null"/>.</returns>
    public string? ValidateDatabaseSelection()
    {
        if (ScenarioRouter.DatabaseFeatureOf(Scenario) is null)
        {
            return null;
        }

        var validList = $"Valid providers: {string.Join(", ", Encina.NBomber.Scenarios.Database.DatabaseProviderRegistry.AllProviders)}";
        var providers = ProviderList;
        if (providers.Count == 0)
        {
            return $"Scenario '{Scenario}' requires --provider.{Environment.NewLine}{validList}";
        }

        var invalid = providers
            .Where(p => !Encina.NBomber.Scenarios.Database.DatabaseProviderRegistry.AllProviders.Contains(p, StringComparer.OrdinalIgnoreCase))
            .ToList();
        if (invalid.Count > 0)
        {
            return $"Invalid provider(s): {string.Join(", ", invalid)}{Environment.NewLine}{validList}";
        }

        // Known before any container starts: reject instead of omitting the provider silently.
        if (Scenario == NbomberScenarios.DbReadWrite)
        {
            var unsupported = providers
                .Where(p => !Encina.NBomber.Scenarios.Database.DatabaseProviderRegistry.ReadWriteProviders.Contains(p, StringComparer.OrdinalIgnoreCase))
                .ToList();
            if (unsupported.Count > 0)
            {
                return $"Provider(s) without read/write separation: {string.Join(", ", unsupported)}{Environment.NewLine}"
                    + $"Providers for {Scenario}: {string.Join(", ", Encina.NBomber.Scenarios.Database.DatabaseProviderRegistry.ReadWriteProviders)}";
            }
        }

        return null;
    }

    private static MessagingFeature ParseMessagingFeature(string value)
    {
        return value.ToLowerInvariant() switch
        {
            "inmemory" or "inmemorybus" or "bus" => MessagingFeature.InMemoryBus,
            "dispatcher" or "dispatch" => MessagingFeature.Dispatcher,
            "all" => MessagingFeature.All,
            _ => throw new ArgumentException($"Invalid messaging feature '{value}'. Valid values: inmemory, dispatcher, all")
        };
    }

    private static CachingFeature ParseCachingFeature(string value)
    {
        return value.ToLowerInvariant() switch
        {
            "memory" or "mem" => CachingFeature.Memory,
            "redis" => CachingFeature.Redis,
            "hybrid" => CachingFeature.Hybrid,
            "all" => CachingFeature.All,
            _ => throw new ArgumentException($"Invalid caching feature '{value}'. Valid values: memory, redis, hybrid, all")
        };
    }

    private static LockingFeature ParseLockingFeature(string value)
    {
        return value.ToLowerInvariant() switch
        {
            "inmemory" or "memory" => LockingFeature.InMemory,
            "redis" => LockingFeature.Redis,
            "sqlserver" or "sql" => LockingFeature.SqlServer,
            "all" => LockingFeature.All,
            _ => throw new ArgumentException($"Invalid locking feature '{value}'. Valid values: inmemory, redis, sqlserver, all")
        };
    }

    private static void ValidateLockingProvider(string providerName)
    {
        if (!LockProviderRegistry.SupportedProviders.Contains(providerName.ToLowerInvariant()))
        {
            var validList = string.Join(", ", LockProviderRegistry.SupportedProviders);
            Console.Error.WriteLine($"Invalid locking provider: {providerName}");
            Console.Error.WriteLine($"Valid providers: {validList}");
            Environment.Exit(1);
        }
    }

    private static BrokerFeature ParseBrokerFeature(string value)
    {
        return value.ToLowerInvariant() switch
        {
            "rabbitmq" or "rabbit" or "rmq" => BrokerFeature.RabbitMQ,
            "kafka" => BrokerFeature.Kafka,
            "nats" => BrokerFeature.NATS,
            "mqtt" => BrokerFeature.MQTT,
            "all" => BrokerFeature.All,
            _ => throw new ArgumentException($"Invalid broker feature '{value}'. Valid values: rabbitmq, kafka, nats, mqtt, all")
        };
    }

    private static IdGenerationFeature ParseIdGenerationFeature(string value)
    {
        return value.ToLowerInvariant() switch
        {
            "snowflake" or "snow" => IdGenerationFeature.Snowflake,
            "ulid" => IdGenerationFeature.Ulid,
            "uuidv7" or "uuid" => IdGenerationFeature.UuidV7,
            "shardprefixed" or "shard" => IdGenerationFeature.ShardPrefixed,
            "all" => IdGenerationFeature.All,
            _ => throw new ArgumentException($"Invalid ID generation feature '{value}'. Valid values: snowflake, ulid, uuidv7, shardprefixed, all")
        };
    }

    private static void ValidateBrokerProvider(string providerName)
    {
        if (!BrokerProviderRegistry.IsKnownProvider(providerName))
        {
            var validList = string.Join(", ", BrokerProviderRegistry.SupportedProviders);
            Console.Error.WriteLine($"Invalid broker provider: {providerName}");
            Console.Error.WriteLine($"Valid providers: {validList}");
            Environment.Exit(1);
        }
    }

    private void LoadProfile(string profilePath)
    {
        var fullPath = Path.GetFullPath(profilePath);
        if (!File.Exists(fullPath))
        {
            Console.Error.WriteLine($"Profile '{fullPath}' not found.");
            Environment.Exit(1);
            return;
        }

        try
        {
            var json = File.ReadAllText(fullPath);
            var profile = JsonSerializer.Deserialize<NbomberProfile>(json, ProfileSerializerOptions);

            if (profile is null)
            {
                Console.Error.WriteLine($"Profile '{fullPath}' could not be parsed.");
                Environment.Exit(1);
                return;
            }

            ApplyProfile(profile);
            ProfilePath = fullPath;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Failed to load profile '{fullPath}': {ex.Message}");
            Environment.Exit(1);
        }
    }

    private void ApplyProfile(NbomberProfile profile)
    {
        if (!string.IsNullOrEmpty(profile.Scenario))
        {
            Scenario = profile.Scenario;
        }

        if (profile.Duration.HasValue)
        {
            Duration = profile.Duration.Value;
        }

        if (profile.WarmUp.HasValue)
        {
            WarmUp = profile.WarmUp.Value;
        }

        if (profile.SendRate.HasValue)
        {
            SendRate = profile.SendRate.Value;
        }

        if (profile.PublishRate.HasValue)
        {
            PublishRate = profile.PublishRate.Value;
        }

        if (profile.ReportingInterval.HasValue)
        {
            ReportingInterval = profile.ReportingInterval.Value;
        }

        if (!string.IsNullOrEmpty(profile.OutputDirectory))
        {
            OutputDirectory = profile.OutputDirectory;
        }

        if (!string.IsNullOrEmpty(profile.Providers))
        {
            Providers = profile.Providers;
        }

        if (!string.IsNullOrEmpty(profile.MessagingFeature))
        {
            MessagingFeature = ParseMessagingFeature(profile.MessagingFeature);
        }

        if (!string.IsNullOrEmpty(profile.CachingFeature))
        {
            CachingFeature = ParseCachingFeature(profile.CachingFeature);
        }

        if (!string.IsNullOrEmpty(profile.CachingProvider))
        {
            CachingProvider = profile.CachingProvider;
            ValidateCachingProvider(profile.CachingProvider);
        }

        if (!string.IsNullOrEmpty(profile.LockingFeature))
        {
            LockingFeature = ParseLockingFeature(profile.LockingFeature);
        }

        if (!string.IsNullOrEmpty(profile.LockingProvider))
        {
            LockingProvider = profile.LockingProvider;
            ValidateLockingProvider(profile.LockingProvider);
        }

        if (!string.IsNullOrEmpty(profile.BrokerFeature))
        {
            BrokerFeature = ParseBrokerFeature(profile.BrokerFeature);
        }

        if (!string.IsNullOrEmpty(profile.BrokerProvider))
        {
            BrokerProvider = profile.BrokerProvider;
            ValidateBrokerProvider(profile.BrokerProvider);
        }

        if (!string.IsNullOrEmpty(profile.IdGenerationFeature))
        {
            IdGenerationFeature = ParseIdGenerationFeature(profile.IdGenerationFeature);
        }
    }

    /// <summary>Applies a value parse; an invalid value is an argument error that names the option, never the value.</summary>
    private void Guarded(string optionName, Action apply)
    {
        try
        {
            apply();
        }
        catch (ArgumentException)
        {
            ArgumentErrors.Add($"Invalid value for option '{optionName}'.");
        }
    }

    /// <summary>Cuts an <c>--name=value</c> token at the first '=' so only the name is ever reported.</summary>
    private static string OptionName(string token)
    {
        var equals = token.IndexOf('=', StringComparison.Ordinal);
        return equals < 0 ? token : token[..equals];
    }

    private static bool TryReadValue(string[] args, ref int index, out string value)
    {
        value = string.Empty;
        if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
        {
            // The next token is another option (known or not), so this one has no value.
            return false;
        }

        value = args[++index];
        return true;
    }
}

internal sealed class NbomberProfile
{
    public string? Scenario { get; set; }

    public TimeSpan? Duration { get; set; }

    public TimeSpan? WarmUp { get; set; }

    public int? SendRate { get; set; }

    public int? PublishRate { get; set; }

    public TimeSpan? ReportingInterval { get; set; }

    public string? OutputDirectory { get; set; }

    /// <summary>
    /// Database providers to test (comma-separated).
    /// </summary>
    public string? Providers { get; set; }

    /// <summary>
    /// Messaging feature to test (inmemory, dispatcher, all).
    /// </summary>
    public string? MessagingFeature { get; set; }

    /// <summary>
    /// Caching feature to test (memory, redis, hybrid, all).
    /// </summary>
    public string? CachingFeature { get; set; }

    /// <summary>
    /// Caching provider name (memory, redis, redis-valkey, redis-garnet, hybrid).
    /// </summary>
    public string? CachingProvider { get; set; }

    /// <summary>
    /// Locking feature to test (inmemory, redis, sqlserver, all).
    /// </summary>
    public string? LockingFeature { get; set; }

    /// <summary>
    /// Locking provider name (inmemory, redis, sqlserver, valkey, garnet, dragonfly, keydb).
    /// </summary>
    public string? LockingProvider { get; set; }

    /// <summary>
    /// Broker feature to test (rabbitmq, kafka, nats, mqtt, all).
    /// </summary>
    public string? BrokerFeature { get; set; }

    /// <summary>
    /// Broker provider name (rabbitmq, kafka, nats, mqtt).
    /// </summary>
    public string? BrokerProvider { get; set; }

    /// <summary>
    /// ID generation feature to test (snowflake, ulid, uuidv7, shardprefixed, all).
    /// </summary>
    public string? IdGenerationFeature { get; set; }
}

internal sealed record PingCommand(long Id) : IRequest<int>;

internal sealed record BroadcastNotification(long Id) : INotification;

internal sealed class PingCommandHandler : IRequestHandler<PingCommand, int>
{
    public Task<Either<EncinaError, int>> Handle(PingCommand request, CancellationToken cancellationToken)
    {
        var computed = unchecked((int)(request.Id % 1_000));
        return Task.FromResult(Right<EncinaError, int>(computed));
    }
}

internal static class ArtifactWriter
{
    private static readonly JsonSerializerOptions SummarySerializerOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static void WriteArtifacts(string reportDirectory, NbomberOptions options)
    {
        try
        {
            var timestampToken = Path.GetFileName(reportDirectory)?.Replace("nbomber-", string.Empty)
                ?? DateTime.UtcNow.ToString("yyyy-MM-dd.HHmmss", CultureInfo.InvariantCulture);
            var summary = ScenarioSummary.Parse(reportDirectory);

            WriteHarnessLog(reportDirectory, timestampToken, summary, options);
            WriteMetricsCsv(reportDirectory, timestampToken);
            WriteSummaryJson(reportDirectory, summary);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Warning: failed to persist NBomber artifacts: {ex.Message}");
        }
    }

    private static void WriteHarnessLog(string directory, string timestampToken, ScenarioSummary summary, NbomberOptions options)
    {
        var logPath = Path.Combine(directory, $"harness-{timestampToken}.log");
        using var writer = new StreamWriter(logPath);
        writer.WriteLine($"=== NBomber Summary ({options.Scenario}) ===");

        if (summary.Send is not null)
        {
            WriteScenario(writer, "Send", summary.Send);
        }

        if (summary.Publish is not null)
        {
            WriteScenario(writer, "Publish", summary.Publish);
        }

        if (summary.Errors.Count > 0)
        {
            writer.WriteLine("Sample errors:");
            foreach (var error in summary.Errors)
            {
                writer.WriteLine("- " + error);
            }
        }
    }

    private static void WriteScenario(StreamWriter writer, string label, ScenarioMetrics metrics)
    {
        writer.WriteLine(FormattableString.Invariant($"{label} throughput: {metrics.MeanOpsPerSecond:F2} ops/sec"));
        writer.WriteLine(FormattableString.Invariant($"{label} throughput P50: {metrics.MeanOpsPerSecond:F2} ops/sec"));
        writer.WriteLine(FormattableString.Invariant($"{label} throughput P95: {metrics.MeanOpsPerSecond:F2} ops/sec"));
        writer.WriteLine(FormattableString.Invariant($"{label} latency mean: {metrics.MeanLatencyMs:F3} ms"));
        writer.WriteLine(FormattableString.Invariant($"{label} latency P50: {metrics.P50LatencyMs:F3} ms"));
        writer.WriteLine(FormattableString.Invariant($"{label} latency P95: {metrics.P95LatencyMs:F3} ms"));
    }

    private static void WriteMetricsCsv(string directory, string timestampToken)
    {
        var csvPath = Path.Combine(directory, $"metrics-{timestampToken}.csv");
        using var writer = new StreamWriter(csvPath);
        writer.WriteLine("timestamp,system_cpu_percent,process_cpu_percent,process_working_set_bytes");
        writer.WriteLine(FormattableString.Invariant($"{DateTimeOffset.UtcNow:O},,,"));
    }

    private static void WriteSummaryJson(string directory, ScenarioSummary summary)
    {
        var summaryPath = Path.Combine(directory, "nbomber-summary.json");
        var json = JsonSerializer.Serialize(summary, SummarySerializerOptions);
        File.WriteAllText(summaryPath, json);
    }
}

internal sealed class ScenarioSummary
{
    public ScenarioMetrics? Send { get; set; }

    public ScenarioMetrics? Publish { get; set; }

    public List<string> Errors { get; } = new();

    public static ScenarioSummary Parse(string reportDirectory)
    {
        var summary = new ScenarioSummary();
        var reportPath = Path.Combine(reportDirectory, "nbomber-report.csv");
        if (!File.Exists(reportPath))
        {
            return summary;
        }

        var lines = File.ReadAllLines(reportPath);
        if (lines.Length < 2)
        {
            return summary;
        }

        var headers = SplitLine(lines[0]);

        foreach (var line in lines.Skip(1))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var columns = SplitLine(line);
            if (columns.Length != headers.Length)
            {
                continue;
            }

            var row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var index = 0; index < headers.Length; index++)
            {
                row[headers[index]] = columns[index];
            }

            if (!row.TryGetValue("scenario", out var scenario))
            {
                continue;
            }

            var metrics = ScenarioMetrics.From(row);

            if (scenario.Equals("send_flow", StringComparison.OrdinalIgnoreCase))
            {
                summary.Send = metrics;
            }
            else if (scenario.Equals("publish_flow", StringComparison.OrdinalIgnoreCase))
            {
                summary.Publish = metrics;
            }
        }

        return summary;
    }

    private static string[] SplitLine(string line)
    {
        return line.Split(',', StringSplitOptions.None)
            .Select(value => value.Trim().Trim('"'))
            .ToArray();
    }
}

internal sealed class ScenarioMetrics
{
    public double MeanOpsPerSecond { get; init; }

    public double MeanLatencyMs { get; init; }

    public double P50LatencyMs { get; init; }

    public double P95LatencyMs { get; init; }

    public static ScenarioMetrics From(IReadOnlyDictionary<string, string> row)
    {
        return new ScenarioMetrics
        {
            MeanOpsPerSecond = ParseDouble(row, "ok_rps"),
            MeanLatencyMs = ParseDouble(row, "ok_mean"),
            P50LatencyMs = ParseDouble(row, "ok_50_percent"),
            P95LatencyMs = ParseDouble(row, "ok_95_percent")
        };
    }

    private static double ParseDouble(IReadOnlyDictionary<string, string> row, string column)
    {
        if (!row.TryGetValue(column, out var value) || string.IsNullOrWhiteSpace(value))
        {
            return double.NaN;
        }

        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var invariant))
        {
            return invariant;
        }

        if (double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out var culture))
        {
            return culture;
        }

        return double.NaN;
    }
}

internal sealed class BroadcastNotificationHandler : INotificationHandler<BroadcastNotification>
{
    public Task<Either<EncinaError, Unit>> Handle(BroadcastNotification notification, CancellationToken cancellationToken)
    {
        return Task.FromResult(Right<EncinaError, Unit>(Unit.Default));
    }
}
