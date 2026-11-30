using Encina.MongoDB;
using Encina.MongoDB.Auditing;
using Encina.MongoDB.Outbox;
using Encina.MongoDB.Transactions;
using Encina.Security.Audit;

using Microsoft.Extensions.Logging.Abstractions;

using MongoDB.Driver;

namespace Encina.GuardTests.MongoDB;

/// <summary>
/// Guard tests for the MongoDB index creator, the operation audit document mapping and the session-aware
/// collection helpers (#4607).
/// </summary>
public sealed class MongoInternalHelpersGuardTests
{
    private static readonly IOptions<EncinaMongoDbOptions> Opts = Options.Create(new EncinaMongoDbOptions { DatabaseName = "test" });

    [Fact]
    public void IndexCreator_NullClient_Throws()
        => Should.Throw<ArgumentNullException>(() =>
                new MongoDbIndexCreator(null!, Opts, NullLogger<MongoDbIndexCreator>.Instance))
            .ParamName.ShouldBe("mongoClient");

    [Fact]
    public void IndexCreator_NullOptions_Throws()
        => Should.Throw<ArgumentNullException>(() =>
                new MongoDbIndexCreator(Substitute.For<IMongoClient>(), null!, NullLogger<MongoDbIndexCreator>.Instance))
            .ParamName.ShouldBe("options");

    [Fact]
    public void IndexCreator_NullLogger_Throws()
        => Should.Throw<ArgumentNullException>(() =>
                new MongoDbIndexCreator(Substitute.For<IMongoClient>(), Opts, null!))
            .ParamName.ShouldBe("logger");

    [Fact]
    public async Task IndexCreator_ValidArguments_StartsWithNoFeatureEnabledAndStops()
    {
        var client = Substitute.For<IMongoClient>();
        client.GetDatabase(Arg.Any<string>(), Arg.Any<MongoDatabaseSettings>()).Returns(Substitute.For<IMongoDatabase>());
        var sut = new MongoDbIndexCreator(client, Opts, NullLogger<MongoDbIndexCreator>.Instance);

        await sut.StartAsync(CancellationToken.None);
        await sut.StopAsync(CancellationToken.None);

        client.Received(1).GetDatabase("test", Arg.Any<MongoDatabaseSettings>());
    }

    [Fact]
    public void AuditDocument_FromEntry_NullEntry_Throws()
        => Should.Throw<ArgumentNullException>(() => OperationAuditEntryDocument.FromEntry(null!))
            .ParamName.ShouldBe("entry");

    [Fact]
    public void AuditDocument_FromEntry_ValidEntry_RoundTripsThroughToEntry()
    {
        var now = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);
        var entry = new OperationAuditEntry
        {
            Id = Guid.NewGuid(),
            CorrelationId = "corr-1",
            Action = "Create",
            EntityType = "Order",
            Outcome = AuditOutcome.Success,
            TimestampUtc = now.UtcDateTime,
            StartedAtUtc = now,
            CompletedAtUtc = now
        };

        var back = OperationAuditEntryDocument.FromEntry(entry).ToEntry();

        back.Id.ShouldBe(entry.Id);
        back.Action.ShouldBe("Create");
        back.Outcome.ShouldBe(AuditOutcome.Success);
    }

    [Fact]
    public async Task SessionExtensions_NullSession_InsertsWithoutASession()
    {
        var collection = Substitute.For<IMongoCollection<OutboxMessage>>();
        var message = new OutboxMessage { Id = Guid.NewGuid() };

        await collection.InsertOneInSessionAsync(null, message, CancellationToken.None);

        await collection.Received(1).InsertOneAsync(message, Arg.Any<InsertOneOptions>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SessionExtensions_WithSession_InsertsInTheSession()
    {
        var collection = Substitute.For<IMongoCollection<OutboxMessage>>();
        var session = Substitute.For<IClientSessionHandle>();
        var message = new OutboxMessage { Id = Guid.NewGuid() };

        await collection.InsertOneInSessionAsync(session, message, CancellationToken.None);

        await collection.Received(1).InsertOneAsync(session, message, Arg.Any<InsertOneOptions>(), Arg.Any<CancellationToken>());
    }
}
