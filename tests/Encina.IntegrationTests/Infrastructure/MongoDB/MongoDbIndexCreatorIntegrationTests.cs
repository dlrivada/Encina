using Encina.MongoDB;
using Encina.MongoDB.DeadLetter;
using Encina.MongoDB.Inbox;
using Encina.TestInfrastructure.Fixtures;

using Microsoft.Extensions.Hosting;

using MongoDB.Bson;
using MongoDB.Driver;

namespace Encina.IntegrationTests.Infrastructure.MongoDB;

/// <summary>
/// Runs <see cref="MongoDbIndexCreator"/> against a real MongoDB via Testcontainers: the server accepts
/// the index models and reports the options the service asked for.
/// </summary>
/// <remarks>
/// Every test has its own database, dropped afterwards: clearing documents keeps indexes, so a shared
/// database would carry one test's indexes into the next.
/// </remarks>
[Collection(MongoDbTestCollection.Name)]
[Trait("Category", "Integration")]
[Trait("Database", "MongoDB")]
public sealed class MongoDbIndexCreatorIntegrationTests : IAsyncLifetime
{
    private static readonly string[] ExpectedIndexes =
    [
        "audit_logs/_id_",
        "audit_logs/IX_AuditLogs_CorrelationId",
        "audit_logs/IX_AuditLogs_Entity",
        "audit_logs/IX_AuditLogs_Timestamp",
        "audit_logs/IX_AuditLogs_UserId",
        "dead_letter_messages/_id_",
        "dead_letter_messages/IX_DeadLetterMessages_CorrelationId",
        "dead_letter_messages/IX_DeadLetterMessages_DeadLetteredAt",
        "dead_letter_messages/IX_DeadLetterMessages_ExpiresAt",
        "dead_letter_messages/IX_DeadLetterMessages_Pending",
        "dead_letter_messages/IX_DeadLetterMessages_Tenant",
        "dead_letter_messages/UX_DeadLetterMessages_Source",
        "inbox_messages/_id_",
        "inbox_messages/IX_Inbox_Expires",
        "inbox_messages/IX_Inbox_RequestType",
        "operation_audit_entries/_id_",
        "operation_audit_entries/IX_OperationAuditEntries_Action",
        "operation_audit_entries/IX_OperationAuditEntries_CorrelationId",
        "operation_audit_entries/IX_OperationAuditEntries_Entity",
        "operation_audit_entries/IX_OperationAuditEntries_Outcome",
        "operation_audit_entries/IX_OperationAuditEntries_TenantId",
        "operation_audit_entries/IX_OperationAuditEntries_Timestamp",
        "operation_audit_entries/IX_OperationAuditEntries_UserId",
        "outbox_messages/_id_",
        "outbox_messages/IX_Outbox_NotificationType",
        "outbox_messages/IX_Outbox_Pending",
        "saga_states/_id_",
        "saga_states/IX_Saga_Status",
        "saga_states/IX_Saga_Stuck",
        "saga_states/IX_Saga_Type",
        "scheduled_messages/_id_",
        "scheduled_messages/IX_Scheduled_Due",
        "scheduled_messages/IX_Scheduled_Recurring",
        "scheduled_messages/IX_Scheduled_RequestType"
    ];

    private readonly MongoDbFixture _fixture;
    private readonly string _databaseName = $"idx_{Guid.NewGuid():N}";

    public MongoDbIndexCreatorIntegrationTests(MongoDbFixture fixture)
    {
        _fixture = fixture;
    }

    private IMongoDatabase Database => _fixture.Client!.GetDatabase(_databaseName);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync() => await _fixture.Client!.DropDatabaseAsync(_databaseName);

    [Fact]
    public async Task StartAsync_AllFeaturesEnabled_CreatesTheExpectedIndexesWithTheirOptions()
    {
        await CreateSut(AllFeatures()).StartAsync(CancellationToken.None);

        var indexes = await ReadIndexesAsync();

        indexes.Keys.ShouldBe(ExpectedIndexes, ignoreOrder: true);
        NamesWithFlag(indexes, "unique").ShouldBe(["dead_letter_messages/UX_DeadLetterMessages_Source"]);
        NamesWithFlag(indexes, "sparse").ShouldBe(
            [
                "audit_logs/IX_AuditLogs_CorrelationId",
                "audit_logs/IX_AuditLogs_UserId",
                "operation_audit_entries/IX_OperationAuditEntries_TenantId",
                "operation_audit_entries/IX_OperationAuditEntries_UserId"
            ],
            ignoreOrder: true);

        // No TTL index anywhere: expired rows are deleted by the cleanup and purge services (#3016).
        indexes.Where(i => i.Value.Contains("expireAfterSeconds")).Select(i => i.Key).ShouldBeEmpty();
    }

    [Fact]
    public async Task StartAsync_DeadLetterIndexes_RejectASecondDocumentFromTheSameSource()
    {
        var options = Options(o => o.UseDeadLetterQueue = true);
        await CreateSut(options).StartAsync(CancellationToken.None);
        var collection = Database.GetCollection<DeadLetterMessage>(options.Collections.DeadLetterMessages);
        await collection.InsertOneAsync(DeadLetter("source-1"));
        await collection.InsertOneAsync(DeadLetter("source-2"));

        var ex = await Should.ThrowAsync<MongoWriteException>(() => collection.InsertOneAsync(DeadLetter("source-1")));

        ex.WriteError.Category.ShouldBe(ServerErrorCategory.DuplicateKey);
    }

    [Fact]
    public async Task StartAsync_CalledTwice_KeepsTheSameIndexes()
    {
        var sut = CreateSut(AllFeatures());
        await sut.StartAsync(CancellationToken.None);
        var first = await ReadIndexesAsync();

        await sut.StartAsync(CancellationToken.None);

        var second = await ReadIndexesAsync();
        first.Keys.ShouldBe(ExpectedIndexes, ignoreOrder: true);
        Describe(second).ShouldBe(Describe(first));
    }

    [Theory]
    [InlineData("outbox_messages")]
    [InlineData("inbox_messages")]
    [InlineData("saga_states")]
    [InlineData("scheduled_messages")]
    [InlineData("dead_letter_messages")]
    [InlineData("audit_logs")]
    [InlineData("operation_audit_entries")]
    public async Task StartAsync_OneFeatureEnabled_CreatesOnlyItsCollection(string expectedCollection)
    {
        var options = Options(o =>
        {
            o.UseOutbox = expectedCollection == "outbox_messages";
            o.UseInbox = expectedCollection == "inbox_messages";
            o.UseSagas = expectedCollection == "saga_states";
            o.UseScheduling = expectedCollection == "scheduled_messages";
            o.UseDeadLetterQueue = expectedCollection == "dead_letter_messages";
            o.UseAuditLogStore = expectedCollection == "audit_logs";
            o.UseOperationAuditStore = expectedCollection == "operation_audit_entries";
        });

        await CreateSut(options).StartAsync(CancellationToken.None);

        (await ReadCollectionNamesAsync()).ShouldBe([expectedCollection]);
    }

    [Fact]
    public async Task StartAsync_AllFeaturesDisabled_CreatesNoCollection()
    {
        await CreateSut(Options(_ => { })).StartAsync(CancellationToken.None);

        (await ReadCollectionNamesAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task StopAsync_AfterStart_LeavesTheIndexesUnchanged()
    {
        var sut = CreateSut(AllFeatures());
        await sut.StartAsync(CancellationToken.None);
        var started = await ReadIndexesAsync();

        await sut.StopAsync(CancellationToken.None);

        started.Keys.ShouldBe(ExpectedIndexes, ignoreOrder: true);
        Describe(await ReadIndexesAsync()).ShouldBe(Describe(started));
    }

    [Fact]
    public async Task StartAsync_SameKeyIndexUnderAnotherName_ThrowsIndexOptionsConflict()
    {
        var options = Options(o => o.UseInbox = true);
        await Database.GetCollection<InboxMessage>(options.Collections.Inbox).Indexes.CreateOneAsync(
            new CreateIndexModel<InboxMessage>(
                Builders<InboxMessage>.IndexKeys.Ascending(m => m.ExpiresAtUtc),
                new CreateIndexOptions { Name = "IX_Conflicting_Expires" }));

        var ex = await Should.ThrowAsync<MongoCommandException>(
            () => CreateSut(options).StartAsync(CancellationToken.None));

        ex.Code.ShouldBe(85); // IndexOptionsConflict
    }

    [Fact]
    public async Task AddEncinaMongoDB_ValidatedProvider_HostsTheIndexCreatorThatCreatesTheIndexes()
    {
        // A distinct application name gives this provider its own cluster, apart from the fixture client's.
        var url = new MongoUrlBuilder(_fixture.ConnectionString) { ApplicationName = _databaseName };
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncinaMongoDB(o =>
        {
            o.ConnectionString = url.ToString();
            o.DatabaseName = _databaseName;
            o.UseInbox = true;
        });
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        var creator = provider.GetServices<IHostedService>().OfType<MongoDbIndexCreator>().ShouldHaveSingleItem();
        await creator.StartAsync(CancellationToken.None);

        (await ReadIndexesAsync()).Keys.ShouldBe(
            ["inbox_messages/_id_", "inbox_messages/IX_Inbox_Expires", "inbox_messages/IX_Inbox_RequestType"],
            ignoreOrder: true);
    }

    private MongoDbIndexCreator CreateSut(EncinaMongoDbOptions options) =>
        new(_fixture.Client!, Microsoft.Extensions.Options.Options.Create(options),
            NullLogger<MongoDbIndexCreator>.Instance);

    private EncinaMongoDbOptions Options(Action<EncinaMongoDbOptions> configure)
    {
        var options = new EncinaMongoDbOptions { DatabaseName = _databaseName };
        configure(options);
        return options;
    }

    private EncinaMongoDbOptions AllFeatures() => Options(o =>
    {
        o.UseOutbox = true;
        o.UseInbox = true;
        o.UseSagas = true;
        o.UseScheduling = true;
        o.UseDeadLetterQueue = true;
        o.UseAuditLogStore = true;
        o.UseOperationAuditStore = true;
    });

    private async Task<List<string>> ReadCollectionNamesAsync()
    {
        using var cursor = await Database.ListCollectionNamesAsync();
        return await cursor.ToListAsync();
    }

    // Keyed by "collection/index"; the value is the index document as the server reports it.
    private async Task<Dictionary<string, BsonDocument>> ReadIndexesAsync()
    {
        var indexes = new Dictionary<string, BsonDocument>();
        foreach (var collection in await ReadCollectionNamesAsync())
        {
            using var cursor = await Database.GetCollection<BsonDocument>(collection).Indexes.ListAsync();
            foreach (var index in await cursor.ToListAsync())
            {
                indexes.Add($"{collection}/{index["name"].AsString}", index);
            }
        }

        return indexes;
    }

    private static IEnumerable<string> NamesWithFlag(Dictionary<string, BsonDocument> indexes, string flag) =>
        indexes.Where(i => i.Value.GetValue(flag, false).ToBoolean()).Select(i => i.Key);

    private static List<string> Describe(Dictionary<string, BsonDocument> indexes) =>
        indexes.OrderBy(i => i.Key, StringComparer.Ordinal).Select(i => $"{i.Key} {i.Value.ToJson()}").ToList();

    private static DeadLetterMessage DeadLetter(string sourceMessageId) => new()
    {
        Id = Guid.NewGuid(),
        SourcePattern = "Inbox",
        SourceMessageId = sourceMessageId
    };
}
