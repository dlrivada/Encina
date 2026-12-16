using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

using Encina.DomainModeling;
using Encina.DomainModeling.Auditing;
using Encina.Messaging;
using Encina.Messaging.Choreography;
using Encina.Messaging.DeadLetter;
using Encina.Messaging.Inbox;
using Encina.Messaging.Outbox;
using Encina.Messaging.RoutingSlip;
using Encina.Messaging.Sagas;
using Encina.Messaging.Scheduling;
using Encina.Sharding.Data;
using Encina.Sharding.Health;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using AdoMySql = Encina.ADO.MySQL.ServiceCollectionExtensions;
using AdoMySqlSharding = Encina.ADO.MySQL.Sharding.ShardingServiceCollectionExtensions;
using AdoPostgres = Encina.ADO.PostgreSQL.ServiceCollectionExtensions;
using AdoPostgresSharding = Encina.ADO.PostgreSQL.Sharding.ShardingServiceCollectionExtensions;
using AdoSqlServer = Encina.ADO.SqlServer.ServiceCollectionExtensions;
using AdoSqlServerSharding = Encina.ADO.SqlServer.Sharding.ShardingServiceCollectionExtensions;
using DapperMySql = Encina.Dapper.MySQL.ServiceCollectionExtensions;
using DapperMySqlSharding = Encina.Dapper.MySQL.Sharding.ShardingServiceCollectionExtensions;
using DapperPostgres = Encina.Dapper.PostgreSQL.ServiceCollectionExtensions;
using DapperPostgresSharding = Encina.Dapper.PostgreSQL.Sharding.ShardingServiceCollectionExtensions;
using DapperSqlServer = Encina.Dapper.SqlServer.ServiceCollectionExtensions;
using DapperSqlServerSharding = Encina.Dapper.SqlServer.Sharding.ShardingServiceCollectionExtensions;
using EfCore = Encina.EntityFrameworkCore.ServiceCollectionExtensions;
using EfCoreSharding = Encina.EntityFrameworkCore.Sharding.ShardingServiceCollectionExtensions;
using Mongo = Encina.MongoDB.ServiceCollectionExtensions;
using MongoSharding = Encina.MongoDB.Sharding.ShardingServiceCollectionExtensions;

namespace Encina.UnitTests.Testing.Architecture.ProviderParity;

/// <summary>Entity used to close the generic registrations of the providers.</summary>
internal sealed class ParityOrder
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

/// <summary>Context used to register the EF Core provider; it is never connected to a database.</summary>
internal sealed class ParityDbContext(DbContextOptions<ParityDbContext> options) : DbContext(options);

/// <summary>One database provider package of the matrix (the EF Core package stands for its three databases).</summary>
/// <param name="Id">The provider name used in the gap file.</param>
/// <param name="Family">ADO, Dapper, EFCore or MongoDB.</param>
/// <param name="Assembly">The package assembly, scanned for implementations.</param>
/// <param name="Recipes">
/// The package's registration calls by recipe name, each run on its own service collection so that one recipe
/// cannot hide a missing registration of another.
/// </param>
internal sealed record ParityProvider(
    string Id,
    string Family,
    Assembly Assembly,
    IReadOnlyDictionary<string, Action<IServiceCollection>> Recipes);

/// <summary>One interface of the matrix and where it applies.</summary>
/// <param name="Name">The name used in the gap file.</param>
/// <param name="Interface">The interface (open when generic), or null when each package defines its own.</param>
/// <param name="PerPackageInterfaceName">Metadata name of the package-local interface, when <paramref name="Interface"/> is null.</param>
/// <param name="CheckImplementation">Whether a class implementing the interface must exist in the package.</param>
/// <param name="Families">The provider families the interface applies to.</param>
/// <param name="Recipe">The registration recipe that must register the interface.</param>
/// <param name="IsStore">Whether the shared contract check applies (the store interfaces).</param>
/// <param name="ContractBase">The abstract contract base class of the store, or null when none exists.</param>
internal sealed record ParityItem(
    string Name,
    Type? Interface,
    string? PerPackageInterfaceName,
    bool CheckImplementation,
    string[] Families,
    string Recipe,
    bool IsStore,
    string? ContractBase);

/// <summary>A cell of the matrix: one interface, one provider, one kind of check.</summary>
internal sealed record ParityCell(string Store, string Provider, string Kind)
{
    public override string ToString() => $"{Store} / {Provider} / {Kind}";
}

/// <summary>A row of <c>provider-parity-gaps.json</c>.</summary>
internal sealed record GapRow(string Store, string[] Providers, string Kind, int Issue, string? Note);

/// <summary>
/// The provider parity matrix of issue #5167: which store and repository interfaces each database provider
/// implements, registers and runs a shared contract against. The check is structural; behaviour stays with the
/// contract tests.
/// </summary>
internal static class ProviderParityCatalog
{
    public const string Implementation = "implementation";
    public const string Registration = "registration";
    public const string Contract = "contract";

    private const string MessagingRecipe = "messaging";
    private const string RepositoryRecipe = "repository";
    private const string UnitOfWorkRecipe = "unit-of-work";
    private const string BulkRecipe = "bulk";
    private const string ShardingRecipe = "sharding";

    public static readonly string[] Kinds = [Implementation, Registration, Contract];

    private static readonly string[] AllFamilies = ["ADO", "Dapper", "EFCore", "MongoDB"];
    private static readonly string[] RelationalSql = ["ADO", "Dapper"];

    public static IReadOnlyList<ParityProvider> Providers { get; } =
    [
        Provider("ADO.SqlServer", "ADO", typeof(AdoSqlServer).Assembly,
            s => AdoSqlServer.AddEncinaADO(s, "Server=parity;", MessagingFlagsOn),
            s => AdoSqlServer.AddEncinaRepository<ParityOrder, Guid>(s, m => m.ToTable("Orders").HasId(o => o.Id).MapProperty(o => o.Name, "Name")),
            s => AdoSqlServer.AddEncinaUnitOfWork(s),
            s => AdoSqlServerSharding.AddEncinaADOSharding<ParityOrder, Guid>(s, m => m.ToTable("Orders").HasId(o => o.Id).MapProperty(o => o.Name, "Name"))),
        Provider("ADO.PostgreSQL", "ADO", typeof(AdoPostgres).Assembly,
            s => AdoPostgres.AddEncinaADO(s, "Host=parity;", MessagingFlagsOn),
            s => AdoPostgres.AddEncinaRepository<ParityOrder, Guid>(s, m => m.ToTable("Orders").HasId(o => o.Id).MapProperty(o => o.Name, "Name")),
            s => AdoPostgres.AddEncinaUnitOfWork(s),
            s => AdoPostgresSharding.AddEncinaADOSharding<ParityOrder, Guid>(s, m => m.ToTable("Orders").HasId(o => o.Id).MapProperty(o => o.Name, "Name"))),
        Provider("ADO.MySQL", "ADO", typeof(AdoMySql).Assembly,
            s => AdoMySql.AddEncinaADO(s, "Server=parity;", MessagingFlagsOn),
            s => AdoMySql.AddEncinaRepository<ParityOrder, Guid>(s, m => m.ToTable("Orders").HasId(o => o.Id).MapProperty(o => o.Name, "Name")),
            s => AdoMySql.AddEncinaUnitOfWork(s),
            s => AdoMySqlSharding.AddEncinaADOSharding<ParityOrder, Guid>(s, m => m.ToTable("Orders").HasId(o => o.Id).MapProperty(o => o.Name, "Name"))),
        Provider("Dapper.SqlServer", "Dapper", typeof(DapperSqlServer).Assembly,
            s => DapperSqlServer.AddEncinaDapper(s, "Server=parity;", MessagingFlagsOn),
            s => DapperSqlServer.AddEncinaRepository<ParityOrder, Guid>(s, m => m.ToTable("Orders").HasId(o => o.Id).MapProperty(o => o.Name, "Name")),
            s => DapperSqlServer.AddEncinaUnitOfWork(s),
            s => DapperSqlServerSharding.AddEncinaDapperSharding<ParityOrder, Guid>(s, m => m.ToTable("Orders").HasId(o => o.Id).MapProperty(o => o.Name, "Name"))),
        Provider("Dapper.PostgreSQL", "Dapper", typeof(DapperPostgres).Assembly,
            s => DapperPostgres.AddEncinaDapper(s, "Host=parity;", MessagingFlagsOn),
            s => DapperPostgres.AddEncinaRepository<ParityOrder, Guid>(s, m => m.ToTable("Orders").HasId(o => o.Id).MapProperty(o => o.Name, "Name")),
            s => DapperPostgres.AddEncinaUnitOfWork(s),
            s => DapperPostgresSharding.AddEncinaDapperSharding<ParityOrder, Guid>(s, m => m.ToTable("Orders").HasId(o => o.Id).MapProperty(o => o.Name, "Name"))),
        Provider("Dapper.MySQL", "Dapper", typeof(DapperMySql).Assembly,
            s => DapperMySql.AddEncinaDapper(s, "Server=parity;", MessagingFlagsOn),
            s => DapperMySql.AddEncinaRepository<ParityOrder, Guid>(s, m => m.ToTable("Orders").HasId(o => o.Id).MapProperty(o => o.Name, "Name")),
            s => DapperMySql.AddEncinaUnitOfWork(s),
            s => DapperMySqlSharding.AddEncinaDapperSharding<ParityOrder, Guid>(s, m => m.ToTable("Orders").HasId(o => o.Id).MapProperty(o => o.Name, "Name"))),
        Provider("EFCore", "EFCore", typeof(EfCore).Assembly,
            s => EfCore.AddEncinaEntityFrameworkCore<ParityDbContext>(s, MessagingFlagsOn),
            s => EfCore.AddEncinaRepository<ParityOrder, Guid>(s),
            s => EfCore.AddEncinaUnitOfWork<ParityDbContext>(s),
            s => EfCoreSharding.AddEncinaEFCoreShardingSqlServer<ParityDbContext, ParityOrder, Guid>(s)),
        Provider("MongoDB", "MongoDB", typeof(Mongo).Assembly,
            s => Mongo.AddEncinaMongoDB(s, o =>
            {
                o.UseOutbox = true;
                o.UseInbox = true;
                o.UseSagas = true;
                o.UseScheduling = true;
                o.UseDeadLetterQueue = true;
                o.UseAuditLogStore = true;
            }),
            s => Mongo.AddEncinaRepository<ParityOrder, Guid>(s, o =>
            {
                o.CollectionName = "orders";
                o.IdProperty = e => e.Id;
            }),
            s => Mongo.AddEncinaUnitOfWork(s),
            s => MongoSharding.AddEncinaMongoDBSharding<ParityOrder, Guid>(s, o =>
            {
                o.UseNativeSharding = false;
                o.CollectionName = "orders";
                o.IdProperty = e => e.Id;
            })),
    ];

    public static IReadOnlyList<ParityItem> Items { get; } =
    [
        Store<IOutboxStore>("IOutboxStore", "OutboxStoreContract"),
        Store<IInboxStore>("IInboxStore", null),
        Store<ISagaStore>("ISagaStore", null),
        Store<IScheduledMessageStore>("IScheduledMessageStore", null),
        Store<IDeadLetterStore>("IDeadLetterStore", "DeadLetterStoreContract"),
        Store<IRoutingSlipStore>("IRoutingSlipStore", null),
        Store<IChoreographyStateStore>("IChoreographyStateStore", null),
        new("IAuditLogStore", typeof(IAuditLogStore), null, true, AllFamilies, MessagingRecipe, false, null),
        new("IBulkOperations", typeof(IBulkOperations<>), null, true, AllFamilies, BulkRecipe, false, null),
        new("IFunctionalRepository", typeof(IFunctionalRepository<,>), null, true, AllFamilies, RepositoryRecipe, false, null),
        new("IUnitOfWork", typeof(IUnitOfWork), null, true, AllFamilies, UnitOfWorkRecipe, false, null),
        new("IEntityMapping", null, "IEntityMapping`2", false, RelationalSql, RepositoryRecipe, false, null),
        new("IShardedConnectionFactory", typeof(IShardedConnectionFactory), null, true, RelationalSql, ShardingRecipe, false, null),
        new("IShardedDatabaseHealthMonitor", typeof(IShardedDatabaseHealthMonitor), null, true, AllFamilies, ShardingRecipe, false, null),
    ];

    /// <summary>
    /// Public <c>I*Store</c> interfaces that are deliberately not in <see cref="Items"/>, each with its reason.
    /// A new store interface must be added to the catalog or listed here; an entry that no longer matches an
    /// interface, or that the catalog now covers, fails.
    /// </summary>
    public static IReadOnlyDictionary<string, string> ExcludedStores { get; } = new Dictionary<string, string>
    {
        ["IDelayedRetryStore"] = "No database provider package implements it; it is not part of the provider matrix.",
        ["IMigrationHistoryStore"] = "Shard migration infrastructure, registered by AddEncina*ShardMigration; sharding parity is not in this matrix yet.",
        ["IReferenceTableStateStore"] = "Sharding reference table state with an in-memory default only; not provider-dependent today.",
        ["IReferenceTableStore"] = "Sharding reference tables, registered through the sharding recipes; sharding parity is not in this matrix yet.",
        ["IReshardingStateStore"] = "Resharding state with no database provider implementation; not part of the provider matrix.",
        ["IShardDirectoryStore"] = "Shard directory with an in-memory default and a caching decorator; no database provider implements it.",
        ["ITierStore"] = "Time-based sharding tiers with an in-memory default; not provider-dependent today.",
    };

    /// <summary>The assemblies the catalog interfaces come from; their <c>I*Store</c> interfaces must be accounted for.</summary>
    public static IEnumerable<Assembly> StoreSourceAssemblies() =>
        Items.Where(i => i.Interface is not null).Select(i => i.Interface!.Assembly).Distinct();

    /// <summary>The public <c>I*Store</c> interfaces of the source assemblies.</summary>
    public static IReadOnlyList<Type> DiscoverStoreInterfaces() =>
    [
        .. StoreSourceAssemblies()
            .SelectMany(a => a.GetExportedTypes())
            .Where(t => t.IsInterface && Regex.IsMatch(t.Name, "^I\\w*Store$"))
            .OrderBy(t => t.Name, StringComparer.Ordinal),
    ];

    /// <summary>Messages for discovered store interfaces nobody accounted for, and for stale exclusions.</summary>
    public static IReadOnlyList<string> CheckStoreCoverage(
        IEnumerable<Type> discovered,
        IEnumerable<string> catalogued,
        IReadOnlyDictionary<string, string> excluded)
    {
        var found = discovered.Select(t => t.Name).ToHashSet();
        var known = catalogued.ToHashSet();
        var problems = new List<string>();

        problems.AddRange(found
            .Where(n => !known.Contains(n) && !excluded.ContainsKey(n))
            .Order(StringComparer.Ordinal)
            .Select(n => $"{n}: a public store interface that is neither in the catalog nor in ExcludedStores; add it to ProviderParityCatalog.Items, or exclude it with a reason"));

        problems.AddRange(excluded.Keys
            .Where(n => !found.Contains(n))
            .Order(StringComparer.Ordinal)
            .Select(n => $"{n}: excluded but no such public store interface exists any more; remove it from ExcludedStores"));

        problems.AddRange(excluded.Keys
            .Where(known.Contains)
            .Order(StringComparer.Ordinal)
            .Select(n => $"{n}: excluded but the catalog covers it; remove it from ExcludedStores"));

        return problems;
    }

    private static ParityProvider Provider(
        string id,
        string family,
        Assembly assembly,
        Action<IServiceCollection> messaging,
        Action<IServiceCollection> repository,
        Action<IServiceCollection> unitOfWork,
        Action<IServiceCollection> sharding) =>
        new(id, family, assembly, new Dictionary<string, Action<IServiceCollection>>
        {
            [MessagingRecipe] = messaging,
            [RepositoryRecipe] = repository,
            [UnitOfWorkRecipe] = unitOfWork,
            [ShardingRecipe] = sharding,
            [BulkRecipe] = s => RegisterBulkOperations(assembly, s),
        });

    private static ParityItem Store<T>(string name, string? contractBase) =>
        new(name, typeof(T), null, true, AllFamilies, MessagingRecipe, true, contractBase);

    private static void MessagingFlagsOn(MessagingConfiguration config)
    {
        config.UseOutbox = true;
        config.UseInbox = true;
        config.UseSagas = true;
        config.UseScheduling = true;
        config.UseDeadLetterQueue = true;
        config.UseAuditLogStore = true;
    }

    /// <summary>
    /// Calls <c>AddEncinaBulkOperations</c> when the package has it. Looked up by reflection because four packages
    /// have no such method yet; a typed call would not compile, and a package that gains it must be seen at once.
    /// </summary>
    private static void RegisterBulkOperations(Assembly assembly, IServiceCollection services)
    {
        var method = assembly.GetTypes()
            .Where(t => t is { IsAbstract: true, IsSealed: true, Name: "ServiceCollectionExtensions" })
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .FirstOrDefault(m => m is { Name: "AddEncinaBulkOperations", IsGenericMethodDefinition: true });

        if (method is null)
        {
            return;
        }

        Type[] arguments = method.GetGenericArguments().Length == 1
            ? [typeof(ParityOrder)]
            : [typeof(ParityOrder), typeof(Guid)];
        method.MakeGenericMethod(arguments).Invoke(null, [services]);
    }

    public static bool Applies(ParityItem item, ParityProvider provider) => item.Families.Contains(provider.Family);

    /// <summary>The interface of the item as the package sees it, or null when the package has none.</summary>
    public static Type? InterfaceFor(ParityItem item, ParityProvider provider) =>
        item.Interface
        ?? provider.Assembly.GetTypes().FirstOrDefault(t => t.IsInterface && t.Name == item.PerPackageInterfaceName);

    public static bool HasImplementation(ParityItem item, ParityProvider provider)
    {
        var contract = InterfaceFor(item, provider);
        if (contract is null)
        {
            return false;
        }

        return provider.Assembly.GetTypes().Any(t => t is { IsClass: true, IsAbstract: false } && Implements(t, contract));
    }

    private static bool Implements(Type type, Type contract) =>
        contract.IsGenericTypeDefinition
            ? type.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == contract)
            : contract.IsAssignableFrom(type);

    /// <summary>Whether the recipe that must register the item left a descriptor for it.</summary>
    public static bool IsRegistered(ParityItem item, ParityProvider provider, IServiceCollection services)
    {
        var contract = InterfaceFor(item, provider);
        if (contract is null)
        {
            return false;
        }

        var closed = contract.IsGenericTypeDefinition
            ? contract.MakeGenericType(contract.GetGenericArguments().Length == 1
                ? [typeof(ParityOrder)]
                : [typeof(ParityOrder), typeof(Guid)])
            : contract;

        return services.Any(d => d.ServiceType == closed);
    }

    /// <summary>Runs one recipe of a provider on a fresh service collection.</summary>
    public static IServiceCollection RunRecipe(ParityProvider provider, string recipe)
    {
        var services = new ServiceCollection();
        provider.Recipes[recipe](services);
        return services;
    }

    /// <summary>Computes every gap of the matrix: the cells where a provider lacks what its siblings have.</summary>
    public static IReadOnlyList<ParityCell> ComputeGaps(ContractIndex contracts)
    {
        var gaps = new List<ParityCell>();
        foreach (var provider in Providers)
        {
            var collections = provider.Recipes.Keys.ToDictionary(recipe => recipe, recipe => RunRecipe(provider, recipe));

            foreach (var item in Items.Where(i => Applies(i, provider)))
            {
                if (item.CheckImplementation && !HasImplementation(item, provider))
                {
                    gaps.Add(new(item.Name, provider.Id, Implementation));
                }

                if (!IsRegistered(item, provider, collections[item.Recipe]))
                {
                    gaps.Add(new(item.Name, provider.Id, Registration));
                }

                if (item.IsStore && !contracts.HasDerivedClass(item.ContractBase, provider.Id))
                {
                    gaps.Add(new(item.Name, provider.Id, Contract));
                }
            }
        }

        return gaps;
    }

    /// <summary>The cells a row of the gap file lists, one per provider of the row.</summary>
    public static IEnumerable<ParityCell> CellsOf(GapRow row) =>
        row.Providers.Select(p => new ParityCell(row.Store, p, row.Kind));

    public static string FindRepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Encina.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException($"Encina.slnx not found above {AppContext.BaseDirectory}.");
    }

    public static string GapFilePath() => Path.Combine(
        FindRepositoryRoot(), "tests", "Encina.UnitTests", "Testing", "Architecture", "ProviderParity", "provider-parity-gaps.json");

    public static IReadOnlyList<GapRow> ParseGapFile(string json)
    {
        using var document = JsonDocument.Parse(json);
        var rows = new List<GapRow>();
        foreach (var element in document.RootElement.GetProperty("gaps").EnumerateArray())
        {
            rows.Add(new GapRow(
                element.GetProperty("store").GetString() ?? string.Empty,
                [.. element.GetProperty("providers").EnumerateArray().Select(p => p.GetString() ?? string.Empty)],
                element.GetProperty("kind").GetString() ?? string.Empty,
                element.TryGetProperty("issue", out var issue) && issue.ValueKind == JsonValueKind.Number ? issue.GetInt32() : 0,
                element.TryGetProperty("note", out var note) ? note.GetString() : null));
        }

        return rows;
    }

    /// <summary>Messages for the rows that are malformed: unknown names, no issue, inapplicable or duplicate cells.</summary>
    public static IReadOnlyList<string> ValidateRows(IReadOnlyList<GapRow> rows)
    {
        var problems = new List<string>();
        var seen = new System.Collections.Generic.HashSet<ParityCell>();

        foreach (var row in rows)
        {
            var label = $"row '{row.Store}' / {row.Kind}";
            var item = Items.FirstOrDefault(i => i.Name == row.Store);

            if (item is null)
            {
                problems.Add($"{label}: unknown store; the catalog knows {string.Join(", ", Items.Select(i => i.Name))}");
                continue;
            }

            if (!Kinds.Contains(row.Kind))
            {
                problems.Add($"{label}: unknown kind; use {string.Join(", ", Kinds)}");
            }
            else if (row.Kind == Contract && !item.IsStore)
            {
                problems.Add($"{label}: the contract kind applies to store interfaces only");
            }
            else if (row.Kind == Implementation && !item.CheckImplementation)
            {
                problems.Add($"{label}: this interface is not checked for an implementation");
            }

            if (row.Issue <= 0)
            {
                problems.Add($"{label}: no issue number; every listed gap needs the open issue that tracks it");
            }

            if (row.Providers.Length == 0)
            {
                problems.Add($"{label}: no providers");
            }

            foreach (var providerId in row.Providers)
            {
                var provider = Providers.FirstOrDefault(p => p.Id == providerId);
                if (provider is null)
                {
                    problems.Add($"{label}: unknown provider '{providerId}'");
                }
                else if (!Applies(item, provider))
                {
                    problems.Add($"{label}: {row.Store} does not apply to {providerId}");
                }
            }

            foreach (var cell in CellsOf(row).Where(cell => !seen.Add(cell)))
            {
                problems.Add($"{label}: the cell {cell} is listed more than once");
            }
        }

        return problems;
    }

    /// <summary>Gaps that exist and are not listed.</summary>
    public static IReadOnlyList<string> Unlisted(IEnumerable<ParityCell> actual, IEnumerable<ParityCell> listed)
    {
        var known = listed.ToHashSet();
        return [.. actual.Where(c => !known.Contains(c)).Select(c => $"{c}: new gap; add the row with an issue to provider-parity-gaps.json, or fix the provider")];
    }

    /// <summary>Listed gaps that no longer exist.</summary>
    public static IReadOnlyList<string> Stale(IEnumerable<ParityCell> actual, IEnumerable<ParityCell> listed)
    {
        var known = actual.ToHashSet();
        return [.. listed.Where(c => !known.Contains(c)).Select(c => $"{c}: listed but no longer a gap; remove the row from provider-parity-gaps.json")];
    }
}

/// <summary>
/// The classes of the test sources that derive from a contract base, found by scanning the source text of
/// <c>tests/**/*.cs</c>: the contract and integration test assemblies cannot be reflected from the unit tests.
/// </summary>
internal sealed partial class ContractIndex
{
    private readonly Dictionary<string, System.Collections.Generic.HashSet<string>> _providersByBase = [];

    private ContractIndex()
    {
    }

    public static ContractIndex Scan(string repositoryRoot, IEnumerable<string> contractBases)
    {
        var bases = contractBases.ToHashSet();
        var index = new ContractIndex();
        foreach (var name in bases)
        {
            index._providersByBase[name] = [];
        }

        var testsRoot = Path.Combine(repositoryRoot, "tests");
        foreach (var file in Directory.EnumerateFiles(testsRoot, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(testsRoot, file).Replace('\\', '/');
            if (relative.Contains("/obj/") || relative.Contains("/bin/"))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            if (!bases.Any(b => text.Contains(b, StringComparison.Ordinal)))
            {
                continue;
            }

            foreach (Match match in DerivedClass().Matches(text))
            {
                var baseName = match.Groups["base"].Value;
                if (!bases.Contains(baseName))
                {
                    continue;
                }

                var provider = ProviderOf(relative, match.Groups["name"].Value);
                if (provider is not null)
                {
                    index._providersByBase[baseName].Add(provider);
                }
            }
        }

        return index;
    }

    public bool HasDerivedClass(string? contractBase, string providerId) =>
        contractBase is not null
        && _providersByBase.TryGetValue(contractBase, out var providers)
        && providers.Contains(providerId);

    public int DerivedClassCount(string contractBase) =>
        _providersByBase.TryGetValue(contractBase, out var providers) ? providers.Count : 0;

    /// <summary>
    /// Reads the provider from the folder and class name of a derived test class: <c>MongoDB</c>; a family
    /// (<c>ADO</c>, <c>Dapper</c>) plus a database; <c>EFCore</c> for any EF Core class. Classes that name no
    /// provider, such as a fake's contract run, are ignored.
    /// </summary>
    public static string? ProviderOf(string relativePath, string className)
    {
        var text = relativePath + " " + className;
        if (text.Contains("Mongo", StringComparison.OrdinalIgnoreCase))
        {
            return "MongoDB";
        }

        string? family = null;
        if (text.Contains("Dapper", StringComparison.Ordinal))
        {
            family = "Dapper";
        }
        else if (AdoToken().IsMatch(text))
        {
            family = "ADO";
        }
        else if (EfToken().IsMatch(text))
        {
            return "EFCore";
        }

        if (family is null)
        {
            return null;
        }

        var database = Database().Match(text);
        if (!database.Success)
        {
            return null;
        }

        var name = database.Value.ToUpperInvariant() switch
        {
            "SQLSERVER" => "SqlServer",
            "MYSQL" => "MySQL",
            _ => "PostgreSQL",
        };
        return $"{family}.{name}";
    }

    [GeneratedRegex(@"\bclass\s+(?<name>\w+)\s*(?:\([^)]*\))?\s*:\s*(?<base>\w+)")]
    private static partial Regex DerivedClass();

    [GeneratedRegex("ADO(?![a-z])")]
    private static partial Regex AdoToken();

    [GeneratedRegex(@"EntityFrameworkCore|EFCore|EF(?=[A-Z/])")]
    private static partial Regex EfToken();

    [GeneratedRegex("sqlserver|postgre|mysql", RegexOptions.IgnoreCase)]
    private static partial Regex Database();
}
