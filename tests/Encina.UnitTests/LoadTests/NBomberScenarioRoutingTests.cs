using Encina.NBomber;
using Encina.NBomber.Scenarios.Database;
using Encina.Tenancy;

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
    [InlineData(DatabaseType.SqlServer, "TenantId", "EntityId", "CreatedAt", "OBJECT_ID")]
    [InlineData(DatabaseType.PostgreSQL, "tenant_id", "entity_id", "created_at", "IF NOT EXISTS")]
    [InlineData(DatabaseType.MySQL, "TenantId", "EntityId", "CreatedAt", "IF NOT EXISTS")]
    public void TenantTable_IsCreatedIdempotently_WithTheThreeColumnsTheInsertUses(
        DatabaseType type, string tenant, string entity, string created, string guard)
    {
        var sql = DatabaseSchema.GetCreateTenantTableSql(type);

        sql.ShouldNotBeNull();
        sql.ShouldContain("load_test_tenants");
        sql.ShouldContain(tenant);
        sql.ShouldContain(entity);
        sql.ShouldContain(created);
        sql.ShouldContain(guard);
    }

    [Theory]
    [InlineData(DatabaseType.SqlServer, "(TenantId)", "sys.indexes")]
    [InlineData(DatabaseType.PostgreSQL, "(tenant_id)", "IF NOT EXISTS")]
    [InlineData(DatabaseType.MySQL, "(TenantId)", "CREATE INDEX")]
    public void TenantIndex_CoversTheTenantColumn_OfEachEngine(DatabaseType type, string column, string fragment)
    {
        var sql = DatabaseSchema.GetCreateTenantIndexSql(type);

        sql.ShouldNotBeNull();
        sql.ShouldContain("load_test_tenants");
        sql.ShouldContain(column);
        sql.ShouldContain(fragment);
    }

    [Fact]
    public void OnlyMySql_NeedsAnExistenceProbeForTheIndex()
    {
        DatabaseSchema.GetTenantIndexExistsSql(DatabaseType.MySQL)!.ShouldContain("information_schema.statistics");
        DatabaseSchema.GetTenantIndexExistsSql(DatabaseType.PostgreSQL).ShouldBeNull();
        DatabaseSchema.GetTenantIndexExistsSql(DatabaseType.SqlServer).ShouldBeNull();
    }

    [Fact]
    public async Task EnsureAsync_RunsTheTableAndTheIndexStatements_ThroughTheProviderConnection()
    {
        var factory = new FakeProviderFactory(DatabaseType.PostgreSQL);

        await DatabaseSchema.EnsureAsync(factory, CancellationToken.None);

        factory.ExecutedSql.Count.ShouldBe(2);
        factory.ExecutedSql[0].ShouldBe(DatabaseSchema.GetCreateTenantTableSql(DatabaseType.PostgreSQL));
        factory.ExecutedSql[1].ShouldBe(DatabaseSchema.GetCreateTenantIndexSql(DatabaseType.PostgreSQL));
    }

    [Fact]
    public async Task EnsureAsync_ForMongoDb_RunsNothing()
    {
        var factory = new FakeProviderFactory(DatabaseType.MongoDB);

        await DatabaseSchema.EnsureAsync(factory, CancellationToken.None);

        factory.ExecutedSql.ShouldBeEmpty();
    }

    [Fact]
    public async Task InitializeProvider_CreatesTheSchema_AfterTheFactoryInitialised()
    {
        var factory = new FakeProviderFactory(DatabaseType.PostgreSQL);

        var context = await DatabaseWarmup.InitializeProviderAsync(factory, "fake", seedData: false, CancellationToken.None);

        context.ProviderName.ShouldBe("fake");
        factory.ExecutedSql.ShouldContain(DatabaseSchema.GetCreateTenantTableSql(DatabaseType.PostgreSQL)!);
        factory.Disposed.ShouldBeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InitializeProvider_WhenItFailsAfterTheFactoryWasCreated_DisposesTheFactory(bool failInInitialize)
    {
        var factory = new FakeProviderFactory(DatabaseType.PostgreSQL) { FailInitialize = failInInitialize, FailSql = !failInInitialize };

        await Should.ThrowAsync<InvalidOperationException>(
            () => DatabaseWarmup.InitializeProviderAsync(factory, "fake", seedData: false, CancellationToken.None));

        factory.Disposed.ShouldBeTrue();
    }

    [Fact]
    public void TenantTable_IsNotCreatedForMongoDb()
    {
        DatabaseSchema.GetCreateTenantTableSql(DatabaseType.MongoDB).ShouldBeNull();
    }

    [Theory]
    [InlineData("0", 1)]
    [InlineData("-1", 1)]
    [InlineData("5", 0)]
    [InlineData("5,0", 1)]
    [InlineData("0,5", 1)]
    [InlineData("5,7", 0)]
    [InlineData("", 1)]
    public void RunStats_WhenAnyScenarioHasNoSuccessfulRequest_FailTheRun(string okCounts, int expected)
    {
        var counts = okCounts.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse);

        ScenarioRouter.ExitCodeForRunStats(counts).ShouldBe(expected);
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

    private sealed class FakeProviderFactory(DatabaseType databaseType) : IDatabaseProviderFactory
    {
        public List<string> ExecutedSql { get; } = [];

        public bool Disposed { get; private set; }

        public bool FailInitialize { get; init; }

        public bool FailSql { get; init; }

        public string ProviderName => "fake";

        public ProviderCategory Category => ProviderCategory.ADO;

        public DatabaseType DatabaseType => databaseType;

        public bool SupportsReadWriteSeparation => true;

        public string ConnectionString => "Host=h;Password=s3cret";

        public Task InitializeAsync(CancellationToken cancellationToken = default)
            => FailInitialize ? Task.FromException(new InvalidOperationException("init")) : Task.CompletedTask;

        public System.Data.IDbConnection CreateConnection() => new FakeConnection(this);

        public object? CreateUnitOfWork() => null;

        public ITenantProvider CreateTenantProvider() => throw new NotSupportedException();

        public object? CreateReadWriteSelector() => null;

        public Task ClearDataAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public ValueTask DisposeAsync()
        {
            Disposed = true;
            return ValueTask.CompletedTask;
        }

        private sealed class FakeConnection(FakeProviderFactory owner) : System.Data.Common.DbConnection
        {
            [System.Diagnostics.CodeAnalysis.AllowNull]
            public override string ConnectionString { get; set; } = string.Empty;

            public override string Database => "fake";

            public override string DataSource => "fake";

            public override string ServerVersion => "0";

            public override System.Data.ConnectionState State => System.Data.ConnectionState.Open;

            public override void ChangeDatabase(string databaseName)
            {
            }

            public override void Close()
            {
            }

            public override void Open()
            {
            }

            protected override System.Data.Common.DbTransaction BeginDbTransaction(System.Data.IsolationLevel isolationLevel)
                => throw new NotSupportedException();

            protected override System.Data.Common.DbCommand CreateDbCommand() => new FakeCommand(owner, this);
        }

        private sealed class FakeCommand(FakeProviderFactory owner, System.Data.Common.DbConnection connection) : System.Data.Common.DbCommand
        {
            [System.Diagnostics.CodeAnalysis.AllowNull]
            public override string CommandText { get; set; } = string.Empty;

            public override int CommandTimeout { get; set; }

            public override System.Data.CommandType CommandType { get; set; }

            public override bool DesignTimeVisible { get; set; }

            public override System.Data.UpdateRowSource UpdatedRowSource { get; set; }

            protected override System.Data.Common.DbConnection? DbConnection { get; set; } = connection;

            protected override System.Data.Common.DbParameterCollection DbParameterCollection => throw new NotSupportedException();

            protected override System.Data.Common.DbTransaction? DbTransaction { get; set; }

            public override void Cancel()
            {
            }

            public override int ExecuteNonQuery()
            {
                if (owner.FailSql)
                {
                    throw new InvalidOperationException("sql");
                }

                owner.ExecutedSql.Add(CommandText);
                return 0;
            }

            public override object? ExecuteScalar() => 0L;

            public override void Prepare()
            {
            }

            protected override System.Data.Common.DbParameter CreateDbParameter() => throw new NotSupportedException();

            protected override System.Data.Common.DbDataReader ExecuteDbDataReader(System.Data.CommandBehavior behavior)
                => throw new NotSupportedException();
        }
    }
}
