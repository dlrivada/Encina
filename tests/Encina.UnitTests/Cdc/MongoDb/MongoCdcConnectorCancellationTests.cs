using Encina.Cdc;
using Encina.Cdc.Abstractions;
using Encina.Cdc.MongoDb;
using LanguageExt;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using NSubstitute;
using Shouldly;

namespace Encina.UnitTests.Cdc.MongoDb;

/// <summary>
/// A cancelled change stream must always throw, wherever the cancellation is seen (#5704, ADR-052).
/// The cursor is a fake, so the cancellation point is fixed and nothing depends on timing.
/// </summary>
public sealed class MongoCdcConnectorCancellationTests
{
    [Fact]
    public async Task ReadChangesAsync_CancelledBetweenTwoBatches_ThrowsOperationCanceledException()
    {
        // Arrange: the read returns an empty batch and the token is cancelled when the loop goes back to its condition.
        using var cts = new CancellationTokenSource();
        var cursor = Substitute.For<IAsyncCursor<ChangeStreamDocument<BsonDocument>>>();
        var reads = 0;
        cursor.MoveNextAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            // A second read fails instead of looping for ever if the check at the loop top is lost.
            if (++reads > 1)
            {
                return Task.FromException<bool>(new InvalidOperationException("Read after cancellation."));
            }

            cts.Cancel();
            return Task.FromResult(true);
        });
        cursor.Current.Returns([]);

        // Act
        var enumerate = async () =>
        {
            await foreach (var _ in CreateConnector().ReadChangesAsync(cursor, cts.Token))
            {
            }
        };

        // Assert
        await enumerate.ShouldThrowAsync<OperationCanceledException>();
        await cursor.Received(1).MoveNextAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReadChangesAsync_CancelledBetweenTwoChangesOfABatch_ThrowsOperationCanceledException()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        var cursor = Substitute.For<IAsyncCursor<ChangeStreamDocument<BsonDocument>>>();
        cursor.MoveNextAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(true));
        cursor.Current.Returns([Insert("first"), Insert("second")]);
        var received = new List<Either<EncinaError, ChangeEvent>>();

        // Act: the consumer cancels while it handles the first change.
        var enumerate = async () =>
        {
            await foreach (var item in CreateConnector().ReadChangesAsync(cursor, cts.Token))
            {
                received.Add(item);
                await cts.CancelAsync();
            }
        };

        // Assert
        await enumerate.ShouldThrowAsync<OperationCanceledException>();
        received.Count.ShouldBe(1);
        received[0].IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task ReadChangesAsync_CancelledWhileTheReadFails_ThrowsOperationCanceledException()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        var cursor = Substitute.For<IAsyncCursor<ChangeStreamDocument<BsonDocument>>>();
        cursor.MoveNextAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            cts.Cancel();
            return Task.FromException<bool>(new MongoException("The read failed."));
        });
        var received = new List<Either<EncinaError, ChangeEvent>>();

        // Act
        var enumerate = async () =>
        {
            await foreach (var item in CreateConnector().ReadChangesAsync(cursor, cts.Token))
            {
                received.Add(item);
            }
        };

        // Assert
        await enumerate.ShouldThrowAsync<OperationCanceledException>();
        received.ShouldBeEmpty();
    }

    [Fact]
    public async Task ReadChangesAsync_CancelledAfterTheStreamError_ThrowsOperationCanceledException()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        var cursor = Substitute.For<IAsyncCursor<ChangeStreamDocument<BsonDocument>>>();
        cursor.MoveNextAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<bool>(new MongoException("The read failed.")));
        var received = new List<Either<EncinaError, ChangeEvent>>();

        // Act: the consumer cancels while it handles the error item.
        var enumerate = async () =>
        {
            await foreach (var item in CreateConnector().ReadChangesAsync(cursor, cts.Token))
            {
                received.Add(item);
                await cts.CancelAsync();
            }
        };

        // Assert
        await enumerate.ShouldThrowAsync<OperationCanceledException>();
        received.Count.ShouldBe(1);
        received[0].IsLeft.ShouldBeTrue();
    }

    private static MongoCdcConnector CreateConnector() =>
        new(
            new MongoCdcOptions { ConnectionString = "mongodb://localhost", DatabaseName = "db" },
            Substitute.For<ICdcPositionStore>(),
            NullLogger<MongoCdcConnector>.Instance);

    private static ChangeStreamDocument<BsonDocument> Insert(string name) =>
        new(
            new BsonDocument
            {
                { "_id", new BsonDocument("_data", name) },
                { "operationType", "insert" },
                { "ns", new BsonDocument { { "db", "db" }, { "coll", "items" } } },
                { "fullDocument", new BsonDocument("name", name) },
            },
            BsonDocumentSerializer.Instance);
}
