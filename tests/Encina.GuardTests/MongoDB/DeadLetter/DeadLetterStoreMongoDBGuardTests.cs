using Encina.Messaging.DeadLetter;
using Encina.MongoDB;
using Encina.MongoDB.DeadLetter;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Shouldly;

namespace Encina.GuardTests.MongoDB.DeadLetter;

/// <summary>
/// Pins the <see cref="ArgumentException.ParamName"/> of every argument check of the MongoDB dead letter store
/// and factory. A violation must be rejected before any driver call.
/// </summary>
public sealed class DeadLetterStoreMongoDBGuardTests
{
    private readonly IMongoClient _client = Substitute.For<IMongoClient>();
    private readonly IMongoCollection<DeadLetterMessage> _collection = Substitute.For<IMongoCollection<DeadLetterMessage>>();
    private readonly DeadLetterStoreMongoDB _store;

    public DeadLetterStoreMongoDBGuardTests()
    {
        var database = Substitute.For<IMongoDatabase>();
        _client.GetDatabase(Arg.Any<string>(), Arg.Any<MongoDatabaseSettings>()).Returns(database);
        database.GetCollection<DeadLetterMessage>(Arg.Any<string>(), Arg.Any<MongoCollectionSettings>()).Returns(_collection);
        _store = new DeadLetterStoreMongoDB(_client, Options.Create(new EncinaMongoDbOptions()), NullLogger<DeadLetterStoreMongoDB>.Instance);
    }

    [Fact]
    public void Constructor_NullMongoClient_NamesTheParameter()
        => Should.Throw<ArgumentNullException>(() => new DeadLetterStoreMongoDB(
                null!, Options.Create(new EncinaMongoDbOptions()), NullLogger<DeadLetterStoreMongoDB>.Instance))
            .ParamName.ShouldBe("mongoClient");

    [Fact]
    public void Constructor_NullOptions_NamesTheParameter()
        => Should.Throw<ArgumentNullException>(() => new DeadLetterStoreMongoDB(
                _client, null!, NullLogger<DeadLetterStoreMongoDB>.Instance))
            .ParamName.ShouldBe("options");

    [Fact]
    public void Constructor_NullLogger_NamesTheParameter()
        => Should.Throw<ArgumentNullException>(() => new DeadLetterStoreMongoDB(
                _client, Options.Create(new EncinaMongoDbOptions()), null!))
            .ParamName.ShouldBe("logger");

    [Fact]
    public async Task AddAsync_NullMessage_NamesTheParameter()
    {
        (await Should.ThrowAsync<ArgumentNullException>(() => _store.AddAsync(null!))).ParamName.ShouldBe("message");

        _collection.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task AddAsync_NullOrEmptySourceMessageId_NamesTheProperty(string? sourceMessageId)
    {
        var message = new DeadLetterMessage { SourceMessageId = sourceMessageId! };

        (await Should.ThrowAsync<ArgumentException>(() => _store.AddAsync(message)))
            .ParamName.ShouldBe("message.SourceMessageId");

        _collection.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Operations_EmptyMessageId_NameTheParameter()
    {
        Func<Task>[] operations =
        [
            () => _store.GetAsync(Guid.Empty),
            () => _store.TryClaimForReplayAsync(Guid.Empty, DateTime.UnixEpoch),
            () => _store.MarkAsReplayedAsync(Guid.Empty, "success"),
            () => _store.DeleteAsync(Guid.Empty)
        ];

        foreach (var operation in operations)
        {
            (await Should.ThrowAsync<ArgumentOutOfRangeException>(operation)).ParamName.ShouldBe("messageId");
        }

        _collection.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(-1, 10, "skip")]
    [InlineData(0, 0, "take")]
    [InlineData(0, DeadLetterStoreLimits.MaxPageSize + 1, "take")]
    public async Task GetMessagesAsync_SkipOrTakeOutOfRange_NamesTheParameter(int skip, int take, string paramName)
    {
        (await Should.ThrowAsync<ArgumentOutOfRangeException>(() => _store.GetMessagesAsync(null, skip, take)))
            .ParamName.ShouldBe(paramName);

        _collection.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task MarkAsReplayedAsync_BlankResult_NamesTheParameter(string? replayResult)
    {
        (await Should.ThrowAsync<ArgumentException>(() => _store.MarkAsReplayedAsync(Guid.NewGuid(), replayResult!)))
            .ParamName.ShouldBe("replayResult");

        _collection.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task DeleteManyAsync_NullFilter_NamesTheParameter()
    {
        (await Should.ThrowAsync<ArgumentNullException>(() => _store.DeleteManyAsync(null!))).ParamName.ShouldBe("filter");

        _collection.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public void FactoryCreate_NullData_NamesTheParameter()
        => Should.Throw<ArgumentNullException>(() => new DeadLetterMessageFactory().Create(null!)).ParamName.ShouldBe("data");
}
