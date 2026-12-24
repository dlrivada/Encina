using Encina.NBomber;
using Encina.NBomber.Scenarios.Database;

namespace Encina.UnitTests.LoadTests;

/// <summary>
/// Regression tests for #1760: the NBomber harness must run the workload its <c>--scenario</c> name
/// promises, and must fail on a name it does not know instead of running the default ping.
/// </summary>
public sealed class NBomberScenarioRoutingTests
{
    private const string WorkflowRelativePath = ".github/workflows/load-tests.yml";
    private const string NBomberProject = "tests/Encina.NBomber/Encina.NBomber.csproj";

    public static TheoryData<string> WorkflowScenarioNames()
    {
        var data = new TheoryData<string>();
        foreach (var name in ReadWorkflowScenarioNames())
        {
            data.Add(name);
        }

        return data;
    }

    [Fact]
    public void Workflow_PassesScenarioNamesToTheHarness()
    {
        // Guards the theory below against a parser that silently finds nothing.
        var names = ReadWorkflowScenarioNames();

        names.ShouldContain("messaging");
        names.ShouldContain("caching");
        names.ShouldContain("locking");
        names.ShouldContain("brokers");
    }

    [Theory]
    [MemberData(nameof(WorkflowScenarioNames))]
    public void WorkflowScenarioName_IsKnownToTheRouter(string name)
    {
        // Only the --scenario value is asserted, not the other flags the workflow passes.
        var options = NbomberOptions.Parse(["--scenario", name]);
        options.Normalize();

        var known = ScenarioRouter.TryResolve(options.Scenario, out var family);

        known.ShouldBeTrue($"The workflow passes --scenario {name} but the router does not know it.");
        family.ShouldNotBe(ScenarioFamily.Ping, $"--scenario {name} must run its own workload, not the ping.");
    }

    [Theory]
    [InlineData("db-uow", "UnitOfWork")]
    [InlineData("db-tenancy", "Tenancy")]
    [InlineData("db-readwrite", "ReadWrite")]
    public void DatabaseScenario_WithAKnownProvider_ResolvesToTheDatabaseFamilyAndItsFeature(string name, string feature)
    {
        var options = NbomberOptions.Parse(["--scenario", name, "--provider", "ado-sqlserver"]);
        options.Normalize();

        ScenarioRouter.TryResolve(options.Scenario, out var family).ShouldBeTrue();
        family.ShouldBe(ScenarioFamily.Database);
        ScenarioRouter.DatabaseFeatureOf(options.Scenario)!.Value.ToString().ShouldBe(feature);
        options.ValidateDatabaseSelection().ShouldBeNull();
    }

    [Theory]
    [InlineData("db-uow")]
    [InlineData("db-tenancy")]
    [InlineData("db-readwrite")]
    public void DatabaseScenario_WithoutProvider_IsRejectedWithTheValidList(string name)
    {
        var options = NbomberOptions.Parse(["--scenario", name]);
        options.Normalize();

        var error = options.ValidateDatabaseSelection();

        error.ShouldNotBeNull();
        error.ShouldContain("Valid providers:");
        error.ShouldNotContain("sqlite", Case.Insensitive);
        ScenarioRouter.InvalidArgumentsExitCode.ShouldBe(2);
    }

    [Theory]
    [InlineData("ado-sqlite")]
    [InlineData("dapper-sqlite")]
    [InlineData("efcore-sqlite")]
    [InlineData("nope")]
    [InlineData("efcore-postgresql,nope")]
    public void DatabaseScenario_WithAnUnknownProvider_IsRejected(string provider)
    {
        var options = NbomberOptions.Parse(["--scenario", "db-uow", "--provider", provider]);
        options.Normalize();

        options.ValidateDatabaseSelection().ShouldNotBeNull();
    }

    [Fact]
    public void DatabaseScenario_WithSeveralKnownProviders_IsAccepted()
    {
        var options = NbomberOptions.Parse(["--scenario", "db-readwrite", "--provider", "efcore-postgresql, dapper-mysql"]);
        options.Normalize();

        options.ValidateDatabaseSelection().ShouldBeNull();
        options.ProviderList.ShouldBe(["efcore-postgresql", "dapper-mysql"]);
    }

    [Fact]
    public void ReadWriteScenario_WithAProviderWithoutReadWriteSeparation_IsRejectedNotOmitted()
    {
        var options = NbomberOptions.Parse(["--scenario", "db-readwrite", "--provider", "efcore-postgresql,mongodb"]);
        options.Normalize();

        var error = options.ValidateDatabaseSelection();

        error.ShouldNotBeNull();
        error.ShouldContain("mongodb");
    }

    [Fact]
    public void UnitOfWorkScenario_AcceptsMongoDb()
    {
        var options = NbomberOptions.Parse(["--scenario", "db-uow", "--provider", "mongodb"]);
        options.Normalize();

        options.ValidateDatabaseSelection().ShouldBeNull();
    }

    [Theory]
    [InlineData("a,b", "a", "b")]
    [InlineData("a,b,c", "A", "b,c")]
    [InlineData("a,b", "a,b", "")]
    [InlineData("a,b", "", "a,b")]
    public void FindMissingProviders_NamesEveryRequestedProviderThatDidNotInitialise(string requested, string initialised, string expected)
    {
        var missing = DatabaseScenarioRunner.FindMissingProviders(
            requested.Split(',', StringSplitOptions.RemoveEmptyEntries),
            initialised.Split(',', StringSplitOptions.RemoveEmptyEntries));

        string.Join(",", missing).ShouldBe(expected);
    }

    [Fact]
    public void DistinctProviders_RemovesDuplicatesCaseInsensitively_KeepingOrder()
    {
        var runner = new DatabaseScenarioRunner(
            DatabaseFeature.UnitOfWork, ["efcore-postgresql", "ADO-MySql", "EFCore-PostgreSQL", "ado-mysql"]);

        runner.Providers.ShouldBe(["efcore-postgresql", "ADO-MySql"]);
    }

    [Theory]
    [InlineData("Server=db,1433;User Id=sa;Password=s3cret;Database=x", "s3cret")]
    [InlineData("Host=h;Username=u;Pwd=s3cret;Database=x", "s3cret")]
    [InlineData("Server=h;Password=a;s3cret;Database=x", "s3cret")]
    [InlineData("mongodb://user:s3cret@host:27017/?replicaSet=rs0", "s3cret")]
    public void TruncateConnectionString_NeverPrintsThePassword(string connectionString, string secret)
    {
        var shown = DatabaseWarmup.TruncateConnectionString(connectionString);

        shown.ShouldNotContain(secret);
    }

    [Fact]
    public void TruncateConnectionString_KeepsTheLocationKeys()
    {
        DatabaseWarmup.TruncateConnectionString("Server=db,1433;Password=x;Database=app")
            .ShouldBe("Server=db,1433;Password=***;Database=app");
    }

    [Theory]
    [InlineData(DatabaseType.SqlServer, "TenantId", "OBJECT_ID")]
    [InlineData(DatabaseType.PostgreSQL, "tenant_id", "IF NOT EXISTS")]
    [InlineData(DatabaseType.MySQL, "TenantId", "IF NOT EXISTS")]
    public void TenantTable_IsCreatedIdempotently_WithTheColumnsTheInsertUses(DatabaseType type, string column, string guard)
    {
        var sql = DatabaseSchema.GetCreateTenantTableSql(type);

        sql.ShouldNotBeNull();
        sql.ShouldContain("load_test_tenants");
        sql.ShouldContain(column);
        sql.ShouldContain(guard);
    }

    [Fact]
    public void TenantTable_IsNotCreatedForMongoDb()
    {
        DatabaseSchema.GetCreateTenantTableSql(DatabaseType.MongoDB).ShouldBeNull();
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(5, 0)]
    public void RunStats_WithNoSuccessfulRequest_FailTheRun(int ok, int expected)
    {
        ScenarioRouter.ExitCodeForRunStats([(ok, 0)]).ShouldBe(expected);
    }

    [Fact]
    public void RunStats_WithNoScenario_FailTheRun()
    {
        ScenarioRouter.ExitCodeForRunStats([]).ShouldBe(1);
    }

    [Fact]
    public void RunStats_WhenEveryRequestFailed_FailTheRun()
    {
        ScenarioRouter.ExitCodeForRunStats([(0, 500)]).ShouldBe(1);
    }

    [Fact]
    public void RunStats_WhenOneScenarioHasNoSuccessAmongOthers_FailTheRun()
    {
        ScenarioRouter.ExitCodeForRunStats([(1000, 0), (0, 0), (50, 3)]).ShouldBe(1);
    }

    [Fact]
    public void RunStats_WithFailuresButSuccessesInEveryScenario_PassTheRun_BecauseTheThresholdStepsOwnTheRate()
    {
        ScenarioRouter.ExitCodeForRunStats([(100, 90), (1, 999)]).ShouldBe(0);
    }

    [Fact]
    public void NonDatabaseScenario_NeedsNoProvider()
    {
        var options = NbomberOptions.Parse(["--scenario", "messaging"]);
        options.Normalize();

        options.ValidateDatabaseSelection().ShouldBeNull();
    }

    [Fact]
    public void ProviderList_HoldsTheTenProvidersOfTheMatrix_AndNoSqlite()
    {
        var providers = DatabaseProviderRegistry.AllProviders;

        providers.Count.ShouldBe(10);
        providers.ShouldAllBe(name => !name.Contains("sqlite", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void FeatureOption_IsNoLongerParsed_BecauseTheScenarioNameCarriesIt()
    {
        // The parent threw ArgumentException for an invalid --feature value.
        var options = NbomberOptions.Parse(["--scenario", "db-uow", "--feature", "bogus", "--provider", "ado-mysql"]);
        options.Normalize();

        options.Scenario.ShouldBe("db-uow");
    }

    [Fact]
    public async Task DatabaseRunner_WithNoProviderThatInitialises_BuildsZeroScenarios_SoTheRunFails()
    {
        // An unknown name fails inside DatabaseWarmup (caught, zero contexts, no container started): D5 fails the run.
        await using var runner = new DatabaseScenarioRunner(
            DatabaseFeature.UnitOfWork, ["not-a-provider"]);

        var scenarios = await runner.CreateScenariosAsync();

        scenarios.ShouldBeEmpty();
        ScenarioRouter.ExitCodeForBuiltScenarios(scenarios.Length).ShouldBe(1);
    }

    [Theory]
    [InlineData("nope")]
    [InlineData("msg-inmemory")]
    [InlineData("db-all")]
    [InlineData("")]
    public void UnknownScenario_ReturnsExitCode2_AndListsTheKnownNames(string name)
    {
        // Arrange
        using var error = new StringWriter();

        // Act
        ScenarioRouter.TryResolve(name, out _).ShouldBeFalse();
        var exitCode = ScenarioRouter.ReportUnknown(name, error);

        // Assert
        exitCode.ShouldBe(2);
        var message = error.ToString();
        message.ShouldStartWith($"Unknown scenario '{name}'. Known scenarios: ");
        foreach (var known in ScenarioRouter.KnownNames)
        {
            message.ShouldContain(known);
        }
    }

    [Fact]
    public void Table_HasNoDuplicateNames()
    {
        ScenarioRouter.KnownNames.Distinct(StringComparer.Ordinal).Count()
            .ShouldBe(ScenarioRouter.KnownNames.Count);
    }

    [Fact]
    public void OnlySendBurstAndMixedTraffic_MapToThePing()
    {
        var pingNames = ScenarioRouter.Table
            .Where(entry => entry.Family == ScenarioFamily.Ping)
            .Select(entry => entry.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();

        pingNames.ShouldBe(["mixed-traffic", "send-burst"]);
    }

    [Theory]
    [InlineData("messaging", "Messaging")]
    [InlineData("caching", "Caching")]
    [InlineData("locking", "Locking")]
    [InlineData("brokers", "Brokers")]
    [InlineData("idgen-ulid", "IdGeneration")]
    [InlineData("send-burst", "Ping")]
    public void KnownScenario_ResolvesToItsFamily(string name, string expected)
    {
        ScenarioRouter.TryResolve(name, out var family).ShouldBeTrue();
        family.ToString().ShouldBe(expected);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(3, 0)]
    public void BuiltScenarioCount_MapsToTheExitCode(int count, int expected)
    {
        ScenarioRouter.ExitCodeForBuiltScenarios(count).ShouldBe(expected);
    }

    [Fact]
    public void OmittedScenario_KeepsTheSendBurstDefault()
    {
        var options = NbomberOptions.Parse([]);
        options.Normalize();

        ScenarioRouter.TryResolve(options.Scenario, out var family).ShouldBeTrue();
        family.ShouldBe(ScenarioFamily.Ping);
    }

    private static string[] ReadWorkflowScenarioNames()
    {
        var lines = File.ReadAllLines(Path.Combine(FindRepositoryRoot(), WorkflowRelativePath));
        var names = new SortedSet<string>(StringComparer.Ordinal);
        var inHarnessStep = false;

        foreach (var line in lines)
        {
            var trimmed = line.Trim();

            if (trimmed.StartsWith("- ", StringComparison.Ordinal))
            {
                inHarnessStep = false;
            }

            if (trimmed.Contains(NBomberProject, StringComparison.Ordinal))
            {
                inHarnessStep = true;
            }

            if (!inHarnessStep)
            {
                continue;
            }

            const string flag = "--scenario ";
            var index = trimmed.IndexOf(flag, StringComparison.Ordinal);
            if (index >= 0)
            {
                var value = trimmed[(index + flag.Length)..].Split([' ', '\\'], StringSplitOptions.RemoveEmptyEntries);
                if (value.Length > 0)
                {
                    names.Add(value[0]);
                }
            }
        }

        return names.ToArray();
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, WorkflowRelativePath)))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException(
            $"Could not find {WorkflowRelativePath} above {AppContext.BaseDirectory}.");
    }
}
