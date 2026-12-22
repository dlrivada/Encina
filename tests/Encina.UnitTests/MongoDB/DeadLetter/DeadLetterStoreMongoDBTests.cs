using System.Net;
using System.Reflection;
using Encina.Messaging.DeadLetter;
using Encina.MongoDB;
using Encina.MongoDB.DeadLetter;
using Encina.UnitTests.Support;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using MongoDB.Driver.Core.Clusters;
using MongoDB.Driver.Core.Connections;
using MongoDB.Driver.Core.Servers;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using static Encina.UnitTests.Messaging.DeadLetter.DeadLetterStoreAssertions;

namespace Encina.UnitTests.MongoDB.DeadLetter;

/// <summary>
/// Unit tests for <see cref="DeadLetterStoreMongoDB"/> against substituted driver interfaces.
/// </summary>
[Collection(ProcessTimeZoneIsolation.Name)]
public sealed class DeadLetterStoreMongoDBTests
{
    private static readonly DateTimeOffset FakeNow = new(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly IMongoClient _client = Substitute.For<IMongoClient>();
    private readonly IMongoDatabase _database = Substitute.For<IMongoDatabase>();
    private readonly IMongoCollection<DeadLetterMessage> _collection = Substitute.For<IMongoCollection<DeadLetterMessage>>();
    private readonly FakeTimeProvider _time = new(FakeNow);
    private readonly DeadLetterStoreMongoDB _store;

    public DeadLetterStoreMongoDBTests()
    {
        _client.GetDatabase(Arg.Any<string>(), Arg.Any<MongoDatabaseSettings>()).Returns(_database);
        _database.GetCollection<DeadLetterMessage>(Arg.Any<string>(), Arg.Any<MongoCollectionSettings>()).Returns(_collection);
        _store = new DeadLetterStoreMongoDB(
            _client,
            Options.Create(new EncinaMongoDbOptions { DatabaseName = "TestDb" }),
            Substitute.For<ILogger<DeadLetterStoreMongoDB>>(),
            _time);
    }

    #region Constructor

    [Fact]
    public void Constructor_ResolvesConfiguredDatabaseAndCollection()
    {
        var options = new EncinaMongoDbOptions { DatabaseName = "Custom" };
        options.Collections.DeadLetterMessages = "custom_dlq";

        _ = new DeadLetterStoreMongoDB(_client, Options.Create(options), Substitute.For<ILogger<DeadLetterStoreMongoDB>>());

        _client.Received(1).GetDatabase("Custom", Arg.Any<MongoDatabaseSettings>());
        _database.Received(1).GetCollection<DeadLetterMessage>("custom_dlq", Arg.Any<MongoCollectionSettings>());
    }

    [Fact]
    public void Constructor_WithoutTimeProvider_UsesSystemClock()
    {
        var store = new DeadLetterStoreMongoDB(
            _client, Options.Create(new EncinaMongoDbOptions()), Substitute.For<ILogger<DeadLetterStoreMongoDB>>());

        // The default clock has no observable effect that is deterministic, so the field is read.
        var clock = typeof(DeadLetterStoreMongoDB)
            .GetField("_timeProvider", BindingFlags.Instance | BindingFlags.NonPublic)
            .ShouldNotBeNull("DeadLetterStoreMongoDB renamed its TimeProvider field; update this test.")
            .GetValue(store);

        clock.ShouldBeSameAs(TimeProvider.System);
    }

    #endregion

    #region Clock

    [Fact]
    public async Task Writes_UseTheUtcInstantOfTheProviderNotItsLocalTime()
    {
        _time.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("plus0517", new TimeSpan(5, 17, 0), "plus0517", "plus0517"));
        var update = ArrangeUpdate(matched: 1);
        FilterDefinition<DeadLetterMessage>? deleted = null;
        _collection.DeleteManyAsync(Arg.Do<FilterDefinition<DeadLetterMessage>>(f => deleted = f), Arg.Any<CancellationToken>())
            .Returns(new DeleteResult.Acknowledged(0));
        var now = new BsonDateTime(FakeNow.UtcDateTime);

        await _store.TryClaimForReplayAsync(Guid.NewGuid(), FakeNow.UtcDateTime);
        Render(update.Update!)["$set"]["replayClaimedAtUtc"].ShouldBe(now);
        await _store.MarkAsReplayedAsync(Guid.NewGuid(), "success");
        Render(update.Update!)["$set"]["replayedAtUtc"].ShouldBe(now);
        await _store.DeleteExpiredAsync();
        Render(deleted!)["expiresAtUtc"]["$lte"].ShouldBe(now);
    }

    #endregion

    #region Cancellation

    [Theory]
    [InlineData(nameof(IDeadLetterStore.AddAsync))]
    [InlineData(nameof(IDeadLetterStore.GetAsync))]
    [InlineData(nameof(IDeadLetterStore.GetMessagesAsync))]
    [InlineData(nameof(IDeadLetterStore.GetCountAsync))]
    [InlineData(nameof(IDeadLetterStore.TryClaimForReplayAsync))]
    [InlineData(nameof(IDeadLetterStore.MarkAsReplayedAsync))]
    [InlineData(nameof(IDeadLetterStore.DeleteAsync))]
    [InlineData(nameof(IDeadLetterStore.DeleteManyAsync))]
    [InlineData(nameof(IDeadLetterStore.DeleteExpiredAsync))]
    public async Task Operation_CancelledToken_ReachesTheDriverAndPropagates(string operation)
    {
        ArrangeDriverHonoringCancellation();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var token = cts.Token;
        var id = Guid.NewGuid();
        Func<Task> call = operation switch
        {
            nameof(IDeadLetterStore.AddAsync) => () => _store.AddAsync(NewMessage(), token),
            nameof(IDeadLetterStore.GetAsync) => () => _store.GetAsync(id, token),
            nameof(IDeadLetterStore.GetMessagesAsync) => () => _store.GetMessagesAsync(cancellationToken: token),
            nameof(IDeadLetterStore.GetCountAsync) => () => _store.GetCountAsync(cancellationToken: token),
            nameof(IDeadLetterStore.TryClaimForReplayAsync) => () => _store.TryClaimForReplayAsync(id, FakeNow.UtcDateTime, token),
            nameof(IDeadLetterStore.MarkAsReplayedAsync) => () => _store.MarkAsReplayedAsync(id, "success", token),
            nameof(IDeadLetterStore.DeleteAsync) => () => _store.DeleteAsync(id, token),
            nameof(IDeadLetterStore.DeleteManyAsync) => () => _store.DeleteManyAsync(DeadLetterFilter.All, token),
            nameof(IDeadLetterStore.DeleteExpiredAsync) => () => _store.DeleteExpiredAsync(token),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };

        var exception = await Should.ThrowAsync<OperationCanceledException>(call);

        exception.CancellationToken.ShouldBe(token);
        // The cancellation came from the driver call, not from a check in front of it.
        _collection.ReceivedCalls().ShouldHaveSingleItem();
    }

    #endregion

    #region AddAsync

    [Fact]
    public async Task AddAsync_DeadLetterMessage_InsertsSameInstanceAndReturnsTrue()
    {
        var message = NewMessage();
        DeadLetterMessage? inserted = null;
        using var cts = new CancellationTokenSource();
        _collection.InsertOneAsync(
                Arg.Do<DeadLetterMessage>(m => inserted = m),
                Arg.Any<InsertOneOptions>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var result = await _store.AddAsync(message, cts.Token);

        Right(result).ShouldBeTrue();
        inserted.ShouldBeSameAs(message);
        await _collection.Received(1).InsertOneAsync(
            message, Arg.Any<InsertOneOptions>(), cts.Token);
    }

    [Fact]
    public async Task AddAsync_ForeignMessage_InsertsCopyOfEveryField()
    {
        var source = NewMessage();
        source.ReplayClaimedAtUtc = FakeNow.UtcDateTime.AddMinutes(1);
        source.ReplayedAtUtc = FakeNow.UtcDateTime.AddMinutes(2);
        source.ReplayResult = "success";
        var foreign = Substitute.For<IDeadLetterMessage>();
        CopyInto(foreign, source);
        DeadLetterMessage? inserted = null;
        _collection.InsertOneAsync(
                Arg.Do<DeadLetterMessage>(m => inserted = m),
                Arg.Any<InsertOneOptions>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var result = await _store.AddAsync(foreign);

        Right(result).ShouldBeTrue();
        inserted.ShouldNotBeNull();
        inserted.ShouldNotBeSameAs(source);
        inserted.ToBsonDocument().ShouldBe(source.ToBsonDocument());
    }

    [Fact]
    public async Task AddAsync_DuplicateKey_ReturnsFalse()
    {
        _collection.InsertOneAsync(
                Arg.Any<DeadLetterMessage>(), Arg.Any<InsertOneOptions>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(DuplicateKeyException());

        var result = await _store.AddAsync(NewMessage());

        Right(result).ShouldBeFalse();
    }

    [Fact]
    public async Task AddAsync_OtherWriteError_ReturnsLeftStoreFailed()
    {
        _collection.InsertOneAsync(
                Arg.Any<DeadLetterMessage>(), Arg.Any<InsertOneOptions>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(WriteException(ServerErrorCategory.ExecutionTimeout));

        var result = await _store.AddAsync(NewMessage());

        CodeOf(result).ShouldBe(DeadLetterErrorCodes.StoreFailed);
    }

    [Fact]
    public async Task AddAsync_DriverThrows_ReturnsLeftStoreFailed()
    {
        _collection.InsertOneAsync(
                Arg.Any<DeadLetterMessage>(), Arg.Any<InsertOneOptions>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("boom"));

        var result = await _store.AddAsync(NewMessage());

        CodeOf(result).ShouldBe(DeadLetterErrorCodes.StoreFailed);
    }

    #endregion

    #region GetAsync

    [Fact]
    public async Task GetAsync_Found_ReturnsSomeAndFiltersById()
    {
        var message = NewMessage();
        var capture = ArrangeFind(message);

        var result = await _store.GetAsync(message.Id);

        var option = Right(result);
        option.IsSome.ShouldBeTrue();
        option.IfSome(m => m.ShouldBeSameAs(message));
        Render(capture.Filter!).ShouldBe(IdFilter(message.Id));
        capture.Options!.Limit.ShouldBe(1);
    }

    [Fact]
    public async Task GetAsync_NotFound_ReturnsNone()
    {
        ArrangeFind();

        var result = await _store.GetAsync(Guid.NewGuid());

        Right(result).IsNone.ShouldBeTrue();
    }

    [Fact]
    public async Task GetAsync_DriverThrows_ReturnsLeftGetFailed()
    {
        _collection.FindAsync(
                Arg.Any<FilterDefinition<DeadLetterMessage>>(),
                Arg.Any<FindOptions<DeadLetterMessage, DeadLetterMessage>>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(new TimeoutException());

        var result = await _store.GetAsync(Guid.NewGuid());

        CodeOf(result).ShouldBe(DeadLetterErrorCodes.GetFailed);
    }

    #endregion

    #region GetMessagesAsync

    [Fact]
    public async Task GetMessagesAsync_NullFilter_UsesEmptyFilterAscendingOrder()
    {
        var first = NewMessage();
        var second = NewMessage();
        var capture = ArrangeFind(first, second);

        var result = await _store.GetMessagesAsync(skip: 5, take: 20);

        Right(result).ToList().ShouldBe([first, second]);
        Render(capture.Filter!).ShouldBe(new BsonDocument());
        capture.Options!.Skip.ShouldBe(5);
        capture.Options.Limit.ShouldBe(20);
        RenderSort(capture.Options.Sort!).ShouldBe(new BsonDocument { { "deadLetteredAtUtc", 1 }, { "_id", 1 } });
    }

    [Fact]
    public async Task GetMessagesAsync_NewestFirst_SortsDescending()
    {
        var capture = ArrangeFind();

        await _store.GetMessagesAsync(newestFirst: true);

        RenderSort(capture.Options!.Sort!).ShouldBe(new BsonDocument { { "deadLetteredAtUtc", -1 }, { "_id", -1 } });
    }

    [Fact]
    public async Task GetMessagesAsync_AllFilterFields_AreSentToTheDriver()
    {
        var capture = ArrangeFind();
        var after = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var before = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc);
        var expires = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        var filter = new DeadLetterFilter
        {
            SourcePattern = "Outbox",
            RequestType = "Orders.Create",
            ErrorCode = "orders.failed",
            CorrelationId = "corr-1",
            TenantId = "tenant-1",
            SourceMessageId = "src-1",
            ExcludeReplayed = true,
            DeadLetteredAfterUtc = after,
            DeadLetteredBeforeUtc = before,
            ExpiresAtOrBeforeUtc = expires
        };

        await _store.GetMessagesAsync(filter);

        Render(capture.Filter!).ShouldBe(new BsonDocument
        {
            { "sourcePattern", "Outbox" },
            { "requestType", "Orders.Create" },
            { "errorCode", "orders.failed" },
            { "correlationId", "corr-1" },
            { "tenantId", "tenant-1" },
            { "sourceMessageId", "src-1" },
            { "replayedAtUtc", BsonNull.Value },
            { "deadLetteredAtUtc", new BsonDocument { { "$gte", new BsonDateTime(after) }, { "$lte", new BsonDateTime(before) } } },
            { "expiresAtUtc", new BsonDocument { { "$ne", BsonNull.Value }, { "$lte", new BsonDateTime(expires) } } }
        });
    }

    [Fact]
    public async Task GetMessagesAsync_ExcludeReplayedTrue_FiltersNotReplayedOnly()
    {
        var capture = ArrangeFind();

        await _store.GetMessagesAsync(new DeadLetterFilter { ExcludeReplayed = true });

        Render(capture.Filter!).ShouldBe(new BsonDocument("replayedAtUtc", BsonNull.Value));
    }

    [Fact]
    public async Task GetMessagesAsync_ExcludeReplayedFalse_FiltersReplayedOnly()
    {
        var capture = ArrangeFind();

        await _store.GetMessagesAsync(new DeadLetterFilter { ExcludeReplayed = false });

        Render(capture.Filter!).ShouldBe(
            new BsonDocument("replayedAtUtc", new BsonDocument("$ne", BsonNull.Value)));
    }

    [Fact]
    public async Task GetMessagesAsync_EmptyFilterValues_MatchEverything()
    {
        var capture = ArrangeFind();

        await _store.GetMessagesAsync(new DeadLetterFilter { SourcePattern = "", TenantId = null });

        Render(capture.Filter!).ShouldBe(new BsonDocument());
    }

    [Theory]
    [InlineData(DateTimeKind.Utc)]
    [InlineData(DateTimeKind.Unspecified)]
    [InlineData(DateTimeKind.Local)]
    public async Task Instants_OfAnyKind_ReachTheDriverAsUtc(DateTimeKind kind)
    {
        // The driver reads an Unspecified or Local value with the machine time zone, so on a UTC machine the
        // rendered BSON cannot show a missing conversion. The Local case moves the process to a non-UTC zone, so a
        // store that only relabels the Kind hands the serializer the wrong instant.
        using var zone = new ProcessTimeZoneOverride();
        var find = ArrangeFind();
        var update = ArrangeUpdate(matched: 1);
        var utc = new DateTime(2026, 1, 1, 8, 30, 0, DateTimeKind.Utc);
        if (kind == DateTimeKind.Local)
        {
            ProcessTimeZoneOverride.SkipWhenLocalIsUtc(utc);
        }

        var instant = kind switch
        {
            DateTimeKind.Utc => utc,
            DateTimeKind.Local => utc.ToLocalTime(),
            _ => DateTime.SpecifyKind(utc, DateTimeKind.Unspecified)
        };

        await _store.GetMessagesAsync(new DeadLetterFilter { DeadLetteredAfterUtc = instant });
        var after = SerializedInstants(find.Filter!);
        await _store.GetMessagesAsync(new DeadLetterFilter { DeadLetteredBeforeUtc = instant });
        var before = SerializedInstants(find.Filter!);
        await _store.GetMessagesAsync(new DeadLetterFilter { ExpiresAtOrBeforeUtc = instant });
        var expires = SerializedInstants(find.Filter!);
        await _store.TryClaimForReplayAsync(Guid.NewGuid(), instant);
        var claimCutoff = SerializedInstants(update.Filter!);

        foreach (var sent in new[] { after, before, expires, claimCutoff })
        {
            var value = sent.ShouldHaveSingleItem();
            value.Kind.ShouldBe(DateTimeKind.Utc);
            value.ShouldBe(utc);
        }
    }

    [Fact]
    public async Task GetMessagesAsync_DriverThrows_ReturnsLeftQueryFailed()
    {
        _collection.FindAsync(
                Arg.Any<FilterDefinition<DeadLetterMessage>>(),
                Arg.Any<FindOptions<DeadLetterMessage, DeadLetterMessage>>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException());

        var result = await _store.GetMessagesAsync();

        CodeOf(result).ShouldBe(DeadLetterErrorCodes.QueryFailed);
    }

    #endregion

    #region GetCountAsync

    [Fact]
    public async Task GetCountAsync_ReturnsDriverCountForFilter()
    {
        FilterDefinition<DeadLetterMessage>? sent = null;
        _collection.CountDocumentsAsync(
                Arg.Do<FilterDefinition<DeadLetterMessage>>(f => sent = f),
                Arg.Any<CountOptions>(),
                Arg.Any<CancellationToken>())
            .Returns(7L);

        var result = await _store.GetCountAsync(new DeadLetterFilter { SourcePattern = "Inbox" });

        Right(result).ShouldBe(7);
        Render(sent!).ShouldBe(new BsonDocument("sourcePattern", "Inbox"));
    }

    [Fact]
    public async Task GetCountAsync_NullFilter_SendsEmptyFilter()
    {
        FilterDefinition<DeadLetterMessage>? sent = null;
        _collection.CountDocumentsAsync(
                Arg.Do<FilterDefinition<DeadLetterMessage>>(f => sent = f),
                Arg.Any<CountOptions>(),
                Arg.Any<CancellationToken>())
            .Returns(0L);

        var result = await _store.GetCountAsync();

        Right(result).ShouldBe(0);
        Render(sent!).ShouldBe(new BsonDocument());
    }

    [Fact]
    public async Task GetCountAsync_DriverThrows_ReturnsLeftQueryFailed()
    {
        _collection.CountDocumentsAsync(
                Arg.Any<FilterDefinition<DeadLetterMessage>>(), Arg.Any<CountOptions>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException());

        var result = await _store.GetCountAsync();

        CodeOf(result).ShouldBe(DeadLetterErrorCodes.QueryFailed);
    }

    #endregion

    #region TryClaimForReplayAsync

    [Fact]
    public async Task TryClaimForReplayAsync_Matched_ReturnsTrueAndSetsClaimToNow()
    {
        var id = Guid.NewGuid();
        var staleBefore = FakeNow.UtcDateTime.AddMinutes(-5);
        var capture = ArrangeUpdate(matched: 1);

        var result = await _store.TryClaimForReplayAsync(id, staleBefore);

        Right(result).ShouldBeTrue();
        Render(capture.Filter!).ShouldBe(new BsonDocument
        {
            { "_id", id.ToString() },
            { "replayedAtUtc", BsonNull.Value },
            {
                "$or", new BsonArray
                {
                    new BsonDocument("replayClaimedAtUtc", BsonNull.Value),
                    new BsonDocument("replayClaimedAtUtc", new BsonDocument("$lte", new BsonDateTime(staleBefore)))
                }
            }
        });
        Render(capture.Update!).ShouldBe(
            new BsonDocument("$set", new BsonDocument("replayClaimedAtUtc", new BsonDateTime(FakeNow.UtcDateTime))));
    }

    [Fact]
    public async Task TryClaimForReplayAsync_AdvancedClock_ClaimsAtTheNewInstant()
    {
        var capture = ArrangeUpdate(matched: 1);
        _time.Advance(TimeSpan.FromMinutes(10));

        await _store.TryClaimForReplayAsync(Guid.NewGuid(), FakeNow.UtcDateTime);

        Render(capture.Update!)["$set"]["replayClaimedAtUtc"].ToUniversalTime()
            .ShouldBe(FakeNow.UtcDateTime.AddMinutes(10));
    }

    [Fact]
    public async Task TryClaimForReplayAsync_NotMatched_ReturnsFalse()
    {
        ArrangeUpdate(matched: 0);

        var result = await _store.TryClaimForReplayAsync(Guid.NewGuid(), FakeNow.UtcDateTime);

        Right(result).ShouldBeFalse();
    }

    [Fact]
    public async Task TryClaimForReplayAsync_DriverThrows_ReturnsLeftClaimFailed()
    {
        ArrangeUpdateThrows(new InvalidOperationException());

        var result = await _store.TryClaimForReplayAsync(Guid.NewGuid(), FakeNow.UtcDateTime);

        CodeOf(result).ShouldBe(DeadLetterErrorCodes.ClaimFailed);
    }

    #endregion

    #region MarkAsReplayedAsync

    [Fact]
    public async Task MarkAsReplayedAsync_Matched_ReturnsTrueAndSetsReplayState()
    {
        var id = Guid.NewGuid();
        var capture = ArrangeUpdate(matched: 1);

        var result = await _store.MarkAsReplayedAsync(id, "success");

        Right(result).ShouldBeTrue();
        Render(capture.Filter!).ShouldBe(new BsonDocument { { "_id", id.ToString() }, { "replayedAtUtc", BsonNull.Value } });
        Render(capture.Update!).ShouldBe(new BsonDocument("$set", new BsonDocument
        {
            { "replayedAtUtc", new BsonDateTime(FakeNow.UtcDateTime) },
            { "replayResult", "success" }
        }));
    }

    [Fact]
    public async Task MarkAsReplayedAsync_NotMatched_ReturnsFalse()
    {
        ArrangeUpdate(matched: 0);

        var result = await _store.MarkAsReplayedAsync(Guid.NewGuid(), "success");

        Right(result).ShouldBeFalse();
    }

    [Fact]
    public async Task MarkAsReplayedAsync_DriverThrows_ReturnsLeftMarkReplayedFailed()
    {
        ArrangeUpdateThrows(new InvalidOperationException());

        var result = await _store.MarkAsReplayedAsync(Guid.NewGuid(), "success");

        CodeOf(result).ShouldBe(DeadLetterErrorCodes.MarkReplayedFailed);
    }

    #endregion

    #region DeleteAsync

    [Theory]
    [InlineData(1L, true)]
    [InlineData(0L, false)]
    public async Task DeleteAsync_ReturnsWhetherADocumentWasDeleted(long deleted, bool expected)
    {
        var id = Guid.NewGuid();
        FilterDefinition<DeadLetterMessage>? sent = null;
        using var cts = new CancellationTokenSource();
        _collection.DeleteOneAsync(Arg.Do<FilterDefinition<DeadLetterMessage>>(f => sent = f), Arg.Any<CancellationToken>())
            .Returns(new DeleteResult.Acknowledged(deleted));

        var result = await _store.DeleteAsync(id, cts.Token);

        Right(result).ShouldBe(expected);
        Render(sent!).ShouldBe(IdFilter(id));
        await _collection.Received(1).DeleteOneAsync(Arg.Any<FilterDefinition<DeadLetterMessage>>(), cts.Token);
    }

    [Fact]
    public async Task DeleteAsync_DriverThrows_ReturnsLeftDeleteFailed()
    {
        _collection.DeleteOneAsync(Arg.Any<FilterDefinition<DeadLetterMessage>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException());

        var result = await _store.DeleteAsync(Guid.NewGuid());

        CodeOf(result).ShouldBe(DeadLetterErrorCodes.DeleteFailed);
    }

    #endregion

    #region DeleteManyAsync

    [Fact]
    public async Task DeleteManyAsync_ReturnsDeletedCountForFilter()
    {
        FilterDefinition<DeadLetterMessage>? sent = null;
        _collection.DeleteManyAsync(Arg.Do<FilterDefinition<DeadLetterMessage>>(f => sent = f), Arg.Any<CancellationToken>())
            .Returns(new DeleteResult.Acknowledged(3));

        var result = await _store.DeleteManyAsync(new DeadLetterFilter { ErrorCode = "x" });

        Right(result).ShouldBe(3);
        Render(sent!).ShouldBe(new BsonDocument("errorCode", "x"));
    }

    [Fact]
    public async Task DeleteManyAsync_DriverThrows_ReturnsLeftDeleteFailed()
    {
        _collection.DeleteManyAsync(Arg.Any<FilterDefinition<DeadLetterMessage>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException());

        var result = await _store.DeleteManyAsync(DeadLetterFilter.All);

        CodeOf(result).ShouldBe(DeadLetterErrorCodes.DeleteFailed);
    }

    #endregion

    #region DeleteExpiredAsync

    [Fact]
    public async Task DeleteExpiredAsync_DeletesMessagesExpiringAtOrBeforeNow()
    {
        FilterDefinition<DeadLetterMessage>? sent = null;
        _collection.DeleteManyAsync(Arg.Do<FilterDefinition<DeadLetterMessage>>(f => sent = f), Arg.Any<CancellationToken>())
            .Returns(new DeleteResult.Acknowledged(2));

        var result = await _store.DeleteExpiredAsync();

        Right(result).ShouldBe(2);
        Render(sent!).ShouldBe(ExpiredFilter(FakeNow.UtcDateTime));
        _time.Advance(TimeSpan.FromHours(1));
        await _store.DeleteExpiredAsync();
        Render(sent!).ShouldBe(ExpiredFilter(FakeNow.UtcDateTime.AddHours(1)));
    }

    [Fact]
    public async Task DeleteExpiredAsync_DriverThrows_ReturnsLeftCleanupFailed()
    {
        _collection.DeleteManyAsync(Arg.Any<FilterDefinition<DeadLetterMessage>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException());

        var result = await _store.DeleteExpiredAsync();

        CodeOf(result).ShouldBe(DeadLetterErrorCodes.CleanupFailed);
    }

    #endregion

    #region SaveChangesAsync

    [Fact]
    public async Task SaveChangesAsync_ReturnsUnitWithoutTouchingTheCollection()
    {
        var result = await _store.SaveChangesAsync();

        result.IsRight.ShouldBeTrue();
        _collection.ReceivedCalls().ShouldBeEmpty();
    }

    #endregion

    #region Helpers

    private sealed class FindCapture
    {
        public FilterDefinition<DeadLetterMessage>? Filter { get; set; }

        public FindOptions<DeadLetterMessage, DeadLetterMessage>? Options { get; set; }
    }

    private sealed class UpdateCapture
    {
        public FilterDefinition<DeadLetterMessage>? Filter { get; set; }

        public UpdateDefinition<DeadLetterMessage>? Update { get; set; }
    }

    private FindCapture ArrangeFind(params DeadLetterMessage[] documents)
    {
        var capture = new FindCapture();
        var cursor = Substitute.For<IAsyncCursor<DeadLetterMessage>>();
        var consumed = false;
        cursor.Current.Returns(_ => documents);
        cursor.MoveNextAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            var hasMore = !consumed && documents.Length > 0;
            consumed = true;
            return hasMore;
        });
        _collection.FindAsync(
                Arg.Do<FilterDefinition<DeadLetterMessage>>(f => capture.Filter = f),
                Arg.Do<FindOptions<DeadLetterMessage, DeadLetterMessage>>(o => capture.Options = o),
                Arg.Any<CancellationToken>())
            .Returns(cursor);
        return capture;
    }

    private UpdateCapture ArrangeUpdate(long matched)
    {
        var capture = new UpdateCapture();
        _collection.UpdateOneAsync(
                Arg.Do<FilterDefinition<DeadLetterMessage>>(f => capture.Filter = f),
                Arg.Do<UpdateDefinition<DeadLetterMessage>>(u => capture.Update = u),
                Arg.Any<UpdateOptions>(),
                Arg.Any<CancellationToken>())
            .Returns(new UpdateResult.Acknowledged(matched, matched, null));
        return capture;
    }

    private void ArrangeUpdateThrows(Exception exception)
        => _collection.UpdateOneAsync(
                Arg.Any<FilterDefinition<DeadLetterMessage>>(),
                Arg.Any<UpdateDefinition<DeadLetterMessage>>(),
                Arg.Any<UpdateOptions>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(exception);

    private static DeadLetterMessage NewMessage() => new()
    {
        Id = Guid.NewGuid(),
        RequestType = "Orders.Create",
        RequestContent = "{}",
        ErrorCode = "orders.failed",
        ExceptionType = "System.Exception",
        ExceptionStackTrace = "stack",
        CorrelationId = "corr-1",
        SourcePattern = "Outbox",
        SourceMessageId = Guid.NewGuid().ToString(),
        TenantId = "tenant-1",
        TotalRetryAttempts = 3,
        FirstFailedAtUtc = FakeNow.UtcDateTime.AddHours(-1),
        DeadLetteredAtUtc = FakeNow.UtcDateTime,
        ExpiresAtUtc = FakeNow.UtcDateTime.AddDays(7)
    };

    private static void CopyInto(IDeadLetterMessage target, DeadLetterMessage source)
    {
        target.Id.Returns(source.Id);
        target.RequestType.Returns(source.RequestType);
        target.RequestContent.Returns(source.RequestContent);
        target.ErrorCode.Returns(source.ErrorCode);
        target.ExceptionType.Returns(source.ExceptionType);
        target.ExceptionStackTrace.Returns(source.ExceptionStackTrace);
        target.CorrelationId.Returns(source.CorrelationId);
        target.SourcePattern.Returns(source.SourcePattern);
        target.SourceMessageId.Returns(source.SourceMessageId);
        target.TenantId.Returns(source.TenantId);
        target.TotalRetryAttempts.Returns(source.TotalRetryAttempts);
        target.FirstFailedAtUtc.Returns(source.FirstFailedAtUtc);
        target.DeadLetteredAtUtc.Returns(source.DeadLetteredAtUtc);
        target.ExpiresAtUtc.Returns(source.ExpiresAtUtc);
        target.ReplayClaimedAtUtc.Returns(source.ReplayClaimedAtUtc);
        target.ReplayedAtUtc.Returns(source.ReplayedAtUtc);
        target.ReplayResult.Returns(source.ReplayResult);
    }

    private static BsonDocument Render(FilterDefinition<DeadLetterMessage> filter)
    {
        var registry = BsonSerializer.SerializerRegistry;
        return filter.Render(new RenderArgs<DeadLetterMessage>(registry.GetSerializer<DeadLetterMessage>(), registry));
    }

    private static BsonDocument Render(UpdateDefinition<DeadLetterMessage> update)
    {
        var registry = BsonSerializer.SerializerRegistry;
        return update.Render(new RenderArgs<DeadLetterMessage>(registry.GetSerializer<DeadLetterMessage>(), registry)).AsBsonDocument;
    }

    private static BsonDocument RenderSort(SortDefinition<DeadLetterMessage> sort)
    {
        var registry = BsonSerializer.SerializerRegistry;
        return sort.Render(new RenderArgs<DeadLetterMessage>(registry.GetSerializer<DeadLetterMessage>(), registry));
    }

    private static MongoWriteException DuplicateKeyException() => WriteException(ServerErrorCategory.DuplicateKey);

    private static MongoWriteException WriteException(ServerErrorCategory category)
    {
        var connectionId = new ConnectionId(new ServerId(new ClusterId(1), new DnsEndPoint("localhost", 27017)));
        return new MongoWriteException(connectionId, CreateWriteError(category), null, null);
    }

    // WriteError has no public constructor (the driver builds it from a server reply), so this is the one
    // place that depends on the driver's internal signature.
    private static WriteError CreateWriteError(ServerErrorCategory category)
    {
        var constructor = typeof(WriteError).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            [typeof(ServerErrorCategory), typeof(int), typeof(string), typeof(BsonDocument)])
            ?? throw new InvalidOperationException(
                "The MongoDB driver changed the internal WriteError(ServerErrorCategory, int, string, BsonDocument) " +
                "constructor. Update CreateWriteError in DeadLetterStoreMongoDBTests.");

        return (WriteError)constructor.Invoke([category, 11000, "duplicate key", new BsonDocument()]);
    }

    private static BsonDocument IdFilter(Guid id) => new("_id", id.ToString());

    private static BsonDocument ExpiredFilter(DateTime atOrBefore) => new(
        "expiresAtUtc", new BsonDocument { { "$ne", BsonNull.Value }, { "$lte", new BsonDateTime(atOrBefore) } });

    private void ArrangeDriverHonoringCancellation()
    {
        static T Honor<T>(NSubstitute.Core.CallInfo call, T value)
        {
            call.Arg<CancellationToken>().ThrowIfCancellationRequested();
            return value;
        }

        _collection.InsertOneAsync(Arg.Any<DeadLetterMessage>(), Arg.Any<InsertOneOptions>(), Arg.Any<CancellationToken>())
            .Returns(call => Honor(call, Task.CompletedTask));
        _collection.FindAsync(
                Arg.Any<FilterDefinition<DeadLetterMessage>>(),
                Arg.Any<FindOptions<DeadLetterMessage, DeadLetterMessage>>(),
                Arg.Any<CancellationToken>())
            .Returns(call => Honor(call, Task.FromResult(Substitute.For<IAsyncCursor<DeadLetterMessage>>())));
        _collection.CountDocumentsAsync(
                Arg.Any<FilterDefinition<DeadLetterMessage>>(), Arg.Any<CountOptions>(), Arg.Any<CancellationToken>())
            .Returns(call => Honor(call, Task.FromResult(0L)));
        _collection.UpdateOneAsync(
                Arg.Any<FilterDefinition<DeadLetterMessage>>(),
                Arg.Any<UpdateDefinition<DeadLetterMessage>>(),
                Arg.Any<UpdateOptions>(),
                Arg.Any<CancellationToken>())
            .Returns(call => Honor(call, Task.FromResult<UpdateResult>(new UpdateResult.Acknowledged(0, 0, null))));
        _collection.DeleteOneAsync(Arg.Any<FilterDefinition<DeadLetterMessage>>(), Arg.Any<CancellationToken>())
            .Returns(call => Honor(call, Task.FromResult<DeleteResult>(new DeleteResult.Acknowledged(0))));
        _collection.DeleteManyAsync(Arg.Any<FilterDefinition<DeadLetterMessage>>(), Arg.Any<CancellationToken>())
            .Returns(call => Honor(call, Task.FromResult<DeleteResult>(new DeleteResult.Acknowledged(0))));
    }

    // Renders the filter with a serializer that records every DateTime it is handed, Kind included.
    private static List<DateTime> SerializedInstants(FilterDefinition<DeadLetterMessage> filter)
    {
        var registry = BsonSerializer.SerializerRegistry;
        var serializer = new InstantRecordingSerializer(registry.GetSerializer<DeadLetterMessage>());
        filter.Render(new RenderArgs<DeadLetterMessage>(serializer, registry));
        return serializer.Instants;
    }

    private sealed class InstantRecordingSerializer(IBsonSerializer<DeadLetterMessage> inner)
        : SerializerBase<DeadLetterMessage>, IBsonDocumentSerializer
    {
        public List<DateTime> Instants { get; } = [];

        public bool TryGetMemberSerializationInfo(string memberName, out BsonSerializationInfo serializationInfo)
        {
            if (!((IBsonDocumentSerializer)inner).TryGetMemberSerializationInfo(memberName, out serializationInfo))
            {
                return false;
            }

            IBsonSerializer? recording = serializationInfo.NominalType switch
            {
                var type when type == typeof(DateTime) => new Recorder<DateTime>(serializationInfo.Serializer, Instants),
                var type when type == typeof(DateTime?) => new Recorder<DateTime?>(serializationInfo.Serializer, Instants),
                _ => null
            };

            if (recording is not null)
            {
                serializationInfo = new BsonSerializationInfo(
                    serializationInfo.ElementName, recording, serializationInfo.NominalType);
            }

            return true;
        }
    }

    private sealed class Recorder<T>(IBsonSerializer inner, List<DateTime> instants) : SerializerBase<T>
    {
        public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, T value)
        {
            if (value is DateTime instant)
            {
                instants.Add(instant);
            }

            inner.Serialize(context, args, value);
        }
    }

    #endregion
}
