using Encina.Messaging.Outbox;
using Encina.MongoDB;
using Encina.MongoDB.Outbox;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using MongoDB.Driver;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Encina.ContractTests.MongoDB;

/// <summary>
/// Contract tests of <see cref="OutboxStoreMongoDB"/> against the <see cref="IOutboxStore"/> contract, run on the
/// real store over a substituted driver: every operation returns an <c>Either</c> (a driver failure is a
/// <c>Left</c>, never an exception) and the operations report their result through the stored documents (#4607).
/// </summary>
[Trait("Category", "Contract")]
[Trait("Provider", "MongoDB")]
public sealed class OutboxStoreMongoDBContractTests
{
    private readonly IMongoCollection<OutboxMessage> _collection = Substitute.For<IMongoCollection<OutboxMessage>>();
    private readonly OutboxStoreMongoDB _store;

    public OutboxStoreMongoDBContractTests()
    {
        var client = Substitute.For<IMongoClient>();
        var database = Substitute.For<IMongoDatabase>();
        client.GetDatabase(Arg.Any<string>(), Arg.Any<MongoDatabaseSettings>()).Returns(database);
        database.GetCollection<OutboxMessage>(Arg.Any<string>(), Arg.Any<MongoCollectionSettings>()).Returns(_collection);
        _store = new OutboxStoreMongoDB(
            client,
            Options.Create(new EncinaMongoDbOptions { DatabaseName = "contract" }),
            NullLogger<OutboxStoreMongoDB>.Instance);
    }

    private static OutboxMessage NewMessage() => new()
    {
        Id = Guid.NewGuid(),
        NotificationType = "Contract.Notification",
        Content = "{}",
        CreatedAtUtc = new DateTime(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc)
    };

    private void ArrangeUpdate() =>
        _collection.UpdateOneAsync(
                Arg.Any<FilterDefinition<OutboxMessage>>(),
                Arg.Any<UpdateDefinition<OutboxMessage>>(),
                Arg.Any<UpdateOptions>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<UpdateResult>(new UpdateResult.Acknowledged(1, 1, null)));

    [Fact]
    public async Task AddAsync_StoresTheMessageAndReturnsRight()
    {
        var message = NewMessage();

        var result = await _store.AddAsync(message);

        result.IsRight.ShouldBeTrue();
        await _collection.Received(1).InsertOneAsync(message, Arg.Any<InsertOneOptions>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddAsync_DriverFailure_IsALeftNotAnException()
    {
        _collection.InsertOneAsync(
                Arg.Any<OutboxMessage>(), Arg.Any<InsertOneOptions>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("driver failure"));

        var result = await _store.AddAsync(NewMessage());

        result.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task StatusTransitions_AreRightWhenTheDriverSucceeds()
    {
        ArrangeUpdate();
        var id = Guid.NewGuid();

        (await _store.MarkAsProcessedAsync(id)).IsRight.ShouldBeTrue();
        (await _store.MarkAsFailedAsync(id, "failure", null)).IsRight.ShouldBeTrue();
        (await _store.MarkAsExhaustedAsync(id, "failure", 5)).IsRight.ShouldBeTrue();
        (await _store.SaveChangesAsync()).IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task StatusTransitions_AreLeftWhenTheDriverFails()
    {
        _collection.UpdateOneAsync(
                Arg.Any<FilterDefinition<OutboxMessage>>(),
                Arg.Any<UpdateDefinition<OutboxMessage>>(),
                Arg.Any<UpdateOptions>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("driver failure"));
        var id = Guid.NewGuid();

        (await _store.MarkAsProcessedAsync(id)).IsLeft.ShouldBeTrue();
        (await _store.MarkAsFailedAsync(id, "failure", null)).IsLeft.ShouldBeTrue();
        (await _store.MarkAsExhaustedAsync(id, "failure", 5)).IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task Counts_ReportTheDriverCount()
    {
        _collection.CountDocumentsAsync(
                Arg.Any<FilterDefinition<OutboxMessage>>(), Arg.Any<CountOptions>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(3L));

        (await _store.GetPendingCountAsync(5)).IfLeft(_ => -1).ShouldBe(3);
        (await _store.GetExhaustedCountAsync(5)).IfLeft(_ => -1).ShouldBe(3);
    }

    [Fact]
    public async Task RequeueExhaustedAsync_ReportsTheModifiedCount()
    {
        _collection.UpdateManyAsync(
                Arg.Any<FilterDefinition<OutboxMessage>>(),
                Arg.Any<UpdateDefinition<OutboxMessage>>(),
                Arg.Any<UpdateOptions>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<UpdateResult>(new UpdateResult.Acknowledged(2, 2, null)));

        (await _store.RequeueExhaustedAsync(5, null)).IfLeft(_ => -1).ShouldBe(2);
    }
}
