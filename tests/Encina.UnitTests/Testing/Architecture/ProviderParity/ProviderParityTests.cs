using Shouldly;

namespace Encina.UnitTests.Testing.Architecture.ProviderParity;

/// <summary>
/// Issue #5167: a provider package that lacks an implementation, a registration or a shared contract run of an
/// interface its siblings have fails here, unless <c>provider-parity-gaps.json</c> lists the gap with its issue.
/// A listed gap that was closed fails too, so the file never keeps a stale row. The check is structural; behaviour
/// stays with the contract tests (AGENTS.md section 5).
/// </summary>
public sealed class ProviderParityTests
{
    private static readonly Lazy<IReadOnlyList<ParityCell>> Actual = new(ComputeActual);

    [Fact]
    public void EveryGap_IsListedInTheGapFile()
    {
        var listed = ListedCells();

        var unlisted = ProviderParityCatalog.Unlisted(Actual.Value, listed);

        unlisted.ShouldBeEmpty(string.Join(Environment.NewLine, unlisted));
    }

    [Fact]
    public void EveryListedGap_StillExists()
    {
        var listed = ListedCells();

        var stale = ProviderParityCatalog.Stale(Actual.Value, listed);

        stale.ShouldBeEmpty(string.Join(Environment.NewLine, stale));
    }

    [Fact]
    public void Scan_SeesTheImplementationsOfTheFiveMessagingStoresInEveryPackage()
    {
        // The matrix proves nothing if the scan cannot see the classes it is looking for.
        foreach (var provider in ProviderParityCatalog.Providers)
        {
            foreach (var item in ProviderParityCatalog.Items.Where(i => i.IsStore).Take(5))
            {
                ProviderParityCatalog.HasImplementation(item, provider)
                    .ShouldBeTrue($"{item.Name} should be implemented in {provider.Id}");
            }
        }
    }

    [Fact]
    public void Scan_SeesTheContractClassesOfTheOutboxAndDeadLetterStores()
    {
        var index = ScanContracts();

        foreach (var contractBase in new[] { "OutboxStoreContract", "DeadLetterStoreContract" })
        {
            index.DerivedClassCount(contractBase).ShouldBeGreaterThanOrEqualTo(
                8, $"{contractBase} should have a derived class for each of the eight packages");
        }
    }

    [Fact]
    public void Catalog_NamesOnlyContractBasesThatExist()
    {
        // A base that was renamed or deleted would otherwise read as "every provider lacks it", hidden by a listed row.
        var repositoryRoot = ProviderParityCatalog.FindRepositoryRoot();
        var declared = Directory.EnumerateFiles(Path.Combine(repositoryRoot, "tests"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .Select(File.ReadAllText)
            .ToList();

        foreach (var contractBase in ProviderParityCatalog.Items.Select(i => i.ContractBase).OfType<string>())
        {
            declared.ShouldContain(
                text => text.Contains($"abstract class {contractBase}", StringComparison.Ordinal),
                $"the contract base {contractBase} named by the catalog is not declared under tests/");
        }
    }

    [Fact]
    public void EveryProviderRegistration_RunsWithoutOpeningAConnection()
    {
        foreach (var provider in ProviderParityCatalog.Providers)
        {
            foreach (var recipe in provider.Recipes.Keys.Where(r => r != "bulk"))
            {
                var services = Should.NotThrow(
                    () => ProviderParityCatalog.RunRecipe(provider, recipe),
                    $"the {recipe} recipe of {provider.Id} should run");

                services.ShouldNotBeEmpty($"{provider.Id} / {recipe}");
            }
        }
    }

    [Fact]
    public void EveryPublicStoreInterface_IsInTheCatalogOrExcludedWithAReason()
    {
        var problems = ProviderParityCatalog.CheckStoreCoverage(
            ProviderParityCatalog.DiscoverStoreInterfaces(),
            ProviderParityCatalog.Items.Select(i => i.Name),
            ProviderParityCatalog.ExcludedStores);

        problems.ShouldBeEmpty(string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void StoreDiscovery_SeesTheKnownStoreInterfaces()
    {
        var names = ProviderParityCatalog.DiscoverStoreInterfaces().Select(t => t.Name).ToList();

        names.ShouldContain("IOutboxStore");
        names.ShouldContain("IAuditLogStore");
        names.ShouldContain("IShardDirectoryStore");
    }

    [Fact]
    public void ExcludedStores_HaveAReasonEach()
    {
        ProviderParityCatalog.ExcludedStores.Values.ShouldAllBe(reason => !string.IsNullOrWhiteSpace(reason));
    }

    [Fact]
    public void CheckStoreCoverage_ReportsAnInterfaceNobodyAccountedFor()
    {
        var problems = ProviderParityCatalog.CheckStoreCoverage([typeof(INewStore)], [], new Dictionary<string, string>());

        problems.ShouldHaveSingleItem().ShouldContain("neither in the catalog nor in ExcludedStores");
    }

    [Fact]
    public void CheckStoreCoverage_ReportsAStaleExclusion()
    {
        var excluded = new Dictionary<string, string> { ["IGoneStore"] = "reason" };

        ProviderParityCatalog.CheckStoreCoverage([], [], excluded)
            .ShouldHaveSingleItem().ShouldContain("no such public store interface");
    }

    [Fact]
    public void CheckStoreCoverage_ReportsAnExclusionTheCatalogNowCovers()
    {
        var excluded = new Dictionary<string, string> { ["INewStore"] = "reason" };

        ProviderParityCatalog.CheckStoreCoverage([typeof(INewStore)], ["INewStore"], excluded)
            .ShouldHaveSingleItem().ShouldContain("the catalog covers it");
    }

    [Fact]
    public void CheckStoreCoverage_IsEmptyWhenEveryInterfaceIsAccountedFor()
    {
        var excluded = new Dictionary<string, string> { ["INewStore"] = "reason" };

        ProviderParityCatalog.CheckStoreCoverage([typeof(INewStore)], [], excluded).ShouldBeEmpty();
    }

    private interface INewStore;

    [Fact]
    public void Unlisted_ReportsAGapThatTheFileDoesNotList()
    {
        var gap = new ParityCell("IOutboxStore", "ADO.MySQL", ProviderParityCatalog.Registration);

        var messages = ProviderParityCatalog.Unlisted([gap], []);

        messages.ShouldHaveSingleItem().ShouldContain("add the row");
    }

    [Fact]
    public void Stale_ReportsAListedGapThatIsNoLongerOne()
    {
        var listed = new ParityCell("IBulkOperations", "ADO.MySQL", ProviderParityCatalog.Registration);

        var messages = ProviderParityCatalog.Stale([], [listed]);

        messages.ShouldHaveSingleItem().ShouldContain("remove the row");
    }

    [Fact]
    public void UnlistedAndStale_AreEmptyWhenTheListMatchesTheGaps()
    {
        var cell = new ParityCell("IRoutingSlipStore", "MongoDB", ProviderParityCatalog.Implementation);

        ProviderParityCatalog.Unlisted([cell], [cell]).ShouldBeEmpty();
        ProviderParityCatalog.Stale([cell], [cell]).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("ADO/SqlServer/DeadLetter/DeadLetterStoreADOTests.cs", "DeadLetterStoreADOTests", "ADO.SqlServer")]
    [InlineData("Dapper/PostgreSQL/DeadLetter/DeadLetterStoreDapperTests.cs", "DeadLetterStoreDapperTests", "Dapper.PostgreSQL")]
    [InlineData("Messaging/Outbox/OutboxStoreContractImplementations.cs", "OutboxStoreDapperMySqlContractTests", "Dapper.MySQL")]
    [InlineData("Messaging/Outbox/OutboxStoreContractImplementations.cs", "OutboxStoreADOPostgreSqlContractTests", "ADO.PostgreSQL")]
    [InlineData("Messaging/Outbox/OutboxStoreContractImplementations.cs", "OutboxStoreEFContractTests", "EFCore")]
    [InlineData("Infrastructure/EntityFrameworkCore/MySQL/DeadLetter/DeadLetterStoreEFMySqlTests.cs", "DeadLetterStoreEFMySqlTests", "EFCore")]
    [InlineData("Infrastructure/MongoDB/Stores/DeadLetterStoreMongoDBIntegrationTests.cs", "DeadLetterStoreMongoDBIntegrationTests", "MongoDB")]
    public void ProviderOf_ReadsTheProviderFromThePathAndTheClassName(string path, string className, string expected)
    {
        ContractIndex.ProviderOf(path, className).ShouldBe(expected);
    }

    [Fact]
    public void ProviderOf_IgnoresAClassThatNamesNoProvider()
    {
        ContractIndex.ProviderOf("Messaging/DeadLetter/FakeDeadLetterStoreContractTests.cs", "FakeDeadLetterStoreContractTests")
            .ShouldBeNull();
    }

    private static IReadOnlyList<ParityCell> ComputeActual() =>
        ProviderParityCatalog.ComputeGaps(ScanContracts());

    private static ContractIndex ScanContracts() =>
        ContractIndex.Scan(
            ProviderParityCatalog.FindRepositoryRoot(),
            ProviderParityCatalog.Items.Select(i => i.ContractBase).OfType<string>());

    private static IEnumerable<ParityCell> ListedCells() =>
        ProviderParityCatalog.ParseGapFile(File.ReadAllText(ProviderParityCatalog.GapFilePath()))
            .SelectMany(ProviderParityCatalog.CellsOf);
}
