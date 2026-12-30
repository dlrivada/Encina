using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading.Channels;
using Encina.Cdc;
using Encina.Cdc.Abstractions;
using Encina.Cdc.Errors;
using Encina.Cdc.MongoDb;
using Encina.Cdc.Processing;
using Encina.IntegrationTests.Infrastructure.MongoDB.ReadWriteSeparation;
using Encina.TestInfrastructure.Fixtures;
using LanguageExt;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using MongoDB.Driver;
using Shouldly;
using Xunit;

namespace Encina.IntegrationTests.Cdc.MongoDb;

/// <summary>
/// Integration tests for <see cref="MongoCdcConnector"/> against a real single-node MongoDB replica set
/// (change streams need one), shared through the <c>MongoDB-ReplicaSet</c> collection (#2862).
/// Every test watches its own database and collection, so other tests cannot add events to its stream.
/// </summary>
[Collection(MongoDbReplicaSetCollection.Name)]
[Trait("Category", "Integration")]
[Trait("Database", "MongoDB")]
[Trait("Feature", "CDC")]
public sealed class MongoCdcConnectorIntegrationTests
{
    private const string Items = "items";
    private const string Other = "other";

    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(60);

    private readonly MongoDbReplicaSetFixture _fixture;

    public MongoCdcConnectorIntegrationTests(MongoDbReplicaSetFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task StreamChangesAsync_InsertUpdateDelete_ProducesEventsWithOperationCollectionAndFields()
    {
        // Arrange
        await using var scope = new Scope(_fixture, [Items]);
        var stream = await scope.StartStreamAsync(new InMemoryCdcPositionStore());
        var id = ObjectId.GenerateNewId();
        var items = scope.Collection(Items);

        // Act
        await items.InsertOneAsync(new BsonDocument { { "_id", id }, { "name", "first" }, { "qty", 1 } }, cancellationToken: Ct);
        var inserted = await stream.NextAsync();
        await items.UpdateOneAsync(
            new BsonDocument("_id", id), Builders<BsonDocument>.Update.Set("name", "second"), cancellationToken: Ct);
        var updated = await stream.NextAsync();
        await items.DeleteOneAsync(new BsonDocument("_id", id), Ct);
        var deleted = await stream.NextAsync();

        // Assert
        inserted.Operation.ShouldBe(ChangeOperation.Insert);
        inserted.TableName.ShouldBe(Items);
        inserted.Metadata.SourceDatabase.ShouldBe(scope.DatabaseName);
        inserted.Metadata.Position.ShouldBeOfType<MongoCdcPosition>();
        inserted.Before.ShouldBeNull();
        var insertedDoc = ToDocument(inserted.After)!;
        insertedDoc["name"].AsString.ShouldBe("first");
        insertedDoc["qty"].AsInt32.ShouldBe(1);

        updated.Operation.ShouldBe(ChangeOperation.Update);
        updated.TableName.ShouldBe(Items);
        var updatedDoc = ToDocument(updated.After)!;
        updatedDoc["name"].AsString.ShouldBe("second");
        updatedDoc["qty"].AsInt32.ShouldBe(1);

        deleted.Operation.ShouldBe(ChangeOperation.Delete);
        deleted.TableName.ShouldBe(Items);
        deleted.After.ShouldBeNull();
    }

    [Fact]
    public async Task GetCurrentPositionAsync_WithSavedPosition_ReturnsTheSavedPosition()
    {
        // Arrange
        await using var scope = new Scope(_fixture, [Items]);
        var store = new InMemoryCdcPositionStore();
        var saved = new MongoCdcPosition(new BsonDocument("_data", "saved-token"));
        (await store.SavePositionAsync(Scope.ConnectorId, saved, Ct)).IsRight.ShouldBeTrue();
        var connector = scope.CreateConnector(store);

        // Act
        var result = await connector.GetCurrentPositionAsync(Ct);

        // Assert
        var position = Right(result).ShouldBeOfType<MongoCdcPosition>();
        position.ResumeToken["_data"].AsString.ShouldBe("saved-token");
    }

    [Fact]
    public async Task GetCurrentPositionAsync_WithEmptyStore_ReturnsTheStartSentinel()
    {
        // Arrange
        await using var scope = new Scope(_fixture, [Items]);
        var connector = scope.CreateConnector(new InMemoryCdcPositionStore());

        // Act
        var result = await connector.GetCurrentPositionAsync(Ct);

        // Assert
        var position = Right(result).ShouldBeOfType<MongoCdcPosition>();
        position.ResumeToken["_data"].AsString.ShouldBe("start");
    }

    [Fact]
    public async Task StreamChangesAsync_ResumeFromSavedPositionBytes_ReceivesOnlyLaterChanges()
    {
        // Arrange
        await using var scope = new Scope(_fixture, [Items]);
        var items = scope.Collection(Items);
        var first = await scope.StartStreamAsync(new InMemoryCdcPositionStore());
        await items.InsertOneAsync(new BsonDocument("name", "a"), cancellationToken: Ct);
        await first.NextAsync();
        await items.InsertOneAsync(new BsonDocument("name", "b"), cancellationToken: Ct);
        var second = await first.NextAsync();
        var bytes = second.Metadata.Position.ToBytes();
        await first.StopAsync();

        await items.InsertOneAsync(new BsonDocument("name", "c"), cancellationToken: Ct);
        await items.InsertOneAsync(new BsonDocument("name", "d"), cancellationToken: Ct);

        var store = new InMemoryCdcPositionStore();
        (await store.SavePositionAsync(Scope.ConnectorId, MongoCdcPosition.FromBytes(bytes), Ct)).IsRight.ShouldBeTrue();

        // Act
        var resumed = await scope.StartStreamAsync(store, waitUntilReady: false);
        var third = await resumed.NextAsync();
        var fourth = await resumed.NextAsync();

        // Assert
        ToDocument(third.After)!["name"].AsString.ShouldBe("c");
        ToDocument(fourth.After)!["name"].AsString.ShouldBe("d");
    }

    [Fact]
    public async Task StreamChangesAsync_WithCollectionFilter_HidesChangesOfOtherCollections()
    {
        // Arrange
        await using var scope = new Scope(_fixture, [Items]);
        var stream = await scope.StartStreamAsync(new InMemoryCdcPositionStore());

        // Act
        await scope.Collection(Other).InsertOneAsync(new BsonDocument("name", "hidden"), cancellationToken: Ct);
        await scope.Collection(Items).InsertOneAsync(new BsonDocument("name", "visible"), cancellationToken: Ct);
        var received = await stream.NextAsync();

        // Assert: events are ordered, so the hidden insert would have arrived first.
        received.TableName.ShouldBe(Items);
        ToDocument(received.After)!["name"].AsString.ShouldBe("visible");
    }

    [Fact]
    public async Task StreamChangesAsync_WithNoCollectionFilter_ReceivesChangesOfEveryCollection()
    {
        // Arrange
        await using var scope = new Scope(_fixture, []);
        var stream = await scope.StartStreamAsync(new InMemoryCdcPositionStore(), markerCollection: Items);

        // Act
        await scope.Collection(Other).InsertOneAsync(new BsonDocument("name", "one"), cancellationToken: Ct);
        await scope.Collection(Items).InsertOneAsync(new BsonDocument("name", "two"), cancellationToken: Ct);
        var first = await stream.NextAsync();
        var second = await stream.NextAsync();

        // Assert
        first.TableName.ShouldBe(Other);
        second.TableName.ShouldBe(Items);
    }

    [Fact]
    public async Task GetCurrentPositionAsync_RefusedPort_ReturnsConnectionFailedError()
    {
        // Arrange
        await using var scope = new Scope(_fixture, [Items], RefusedConnectionString());
        var connector = scope.CreateConnector(new InMemoryCdcPositionStore());

        // Act
        var result = await connector.GetCurrentPositionAsync(Ct);

        // Assert
        var error = Left(result);
        error.Message.ShouldContain(CdcErrorCodes.ConnectionFailed);
    }

    [Fact]
    public async Task StreamChangesAsync_RefusedPort_YieldsConnectionFailedErrorFirst()
    {
        // Arrange
        await using var scope = new Scope(_fixture, [Items], RefusedConnectionString());
        var connector = scope.CreateConnector(new InMemoryCdcPositionStore());
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        timeout.CancelAfter(WaitTimeout);

        // Act
        Either<EncinaError, ChangeEvent>? first = null;
        await foreach (var item in connector.StreamChangesAsync(timeout.Token))
        {
            first = item;
            break;
        }

        // Assert
        first.ShouldNotBeNull();
        var error = Left(first.Value);
        error.Message.ShouldContain(CdcErrorCodes.ConnectionFailed);
    }

    [Fact]
    public async Task StreamChangesAsync_CancelledAfterTheConnectionError_ThrowsOperationCanceledException()
    {
        // Arrange
        await using var scope = new Scope(_fixture, [Items], RefusedConnectionString());
        var connector = scope.CreateConnector(new InMemoryCdcPositionStore());
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        cts.CancelAfter(WaitTimeout);
        var received = 0;

        // Act: the consumer cancels while it handles the error item.
        var enumerate = async () =>
        {
            await foreach (var item in connector.StreamChangesAsync(cts.Token))
            {
                received++;
                await cts.CancelAsync();
            }
        };

        // Assert
        await enumerate.ShouldThrowAsync<OperationCanceledException>();
        received.ShouldBe(1);
    }

    [Fact]
    public async Task StreamChangesAsync_CancelledWhileIdle_ThrowsOperationCanceledException()
    {
        // Arrange
        await using var scope = new Scope(_fixture, [Items]);
        var stream = await scope.StartStreamAsync(new InMemoryCdcPositionStore());

        // Act
        var failure = await stream.CancelAndGetFailureAsync();

        // Assert
        failure.ShouldNotBeNull();
        failure.ShouldBeAssignableTo<OperationCanceledException>();
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string RefusedConnectionString()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return $"mongodb://127.0.0.1:{port}/?serverSelectionTimeoutMS=1000&connectTimeoutMS=1000&directConnection=true";
    }

    private static T Right<T>(Either<EncinaError, T> either) =>
        either.Match(r => r, Left: e => throw new InvalidOperationException($"Expected Right: {e.Message}"));

    private static EncinaError Left<T>(Either<EncinaError, T> either) =>
        either.Match(_ => throw new InvalidOperationException("Expected Left"), Left: e => e);

    /// <summary>
    /// Reads the document of an event image, which is JSON text today and may become a <see cref="JsonElement"/> (#5229).
    /// </summary>
    private static BsonDocument? ToDocument(object? image) => image switch
    {
        null => null,
        string text => BsonDocument.Parse(text),
        JsonElement element => BsonDocument.Parse(element.GetRawText()),
        BsonDocument document => document,
        _ => throw new InvalidOperationException($"Unexpected image type {image.GetType()}"),
    };

    private static ChangeEvent Unwrap(Either<EncinaError, ChangeEvent> item) =>
        item.Match(c => c, Left: e => throw new InvalidOperationException($"The stream yielded an error: {e.Message} {e.Exception}"));

    private static bool IsMarker(ChangeEvent change) =>
        ToDocument(change.After) is { } doc && doc.Contains("marker");

    /// <summary>A unique database watched by one test, with the streams it started.</summary>
    private sealed class Scope : IAsyncDisposable
    {
        private readonly MongoDbReplicaSetFixture _fixture;
        private readonly string[] _collectionNames;
        private readonly string _connectionString;
        private readonly List<StreamProbe> _streams = [];

        public Scope(MongoDbReplicaSetFixture fixture, string[] collectionNames, string? connectionString = null)
        {
            _fixture = fixture;
            _collectionNames = collectionNames;
            _connectionString = connectionString ?? fixture.ConnectionString;
            DatabaseName = $"cdc_{Guid.NewGuid():N}";
        }

        public string DatabaseName { get; }

        public const string ConnectorId = "encina-cdc-mongodb";

        public IMongoCollection<BsonDocument> Collection(string name) =>
            _fixture.Client!.GetDatabase(DatabaseName).GetCollection<BsonDocument>(name);

        public MongoCdcConnector CreateConnector(ICdcPositionStore store) =>
            new(
                new MongoCdcOptions
                {
                    ConnectionString = _connectionString,
                    DatabaseName = DatabaseName,
                    CollectionNames = _collectionNames,
                },
                store,
                NullLogger<MongoCdcConnector>.Instance);

        /// <summary>
        /// Starts a stream. Without a saved position the connector opens the change stream at "now" and only when the
        /// first read runs, so marker documents are inserted until the first event arrives, then drained.
        /// </summary>
        public async Task<StreamProbe> StartStreamAsync(
            ICdcPositionStore store, bool waitUntilReady = true, string markerCollection = Items)
        {
            var stream = new StreamProbe(CreateConnector(store));
            _streams.Add(stream);
            if (waitUntilReady)
            {
                await stream.WaitUntilReadyAsync(Collection(markerCollection));
            }

            return stream;
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                foreach (var stream in _streams)
                {
                    await stream.StopAsync();
                    stream.Dispose();
                }
            }
            finally
            {
                if (_fixture.Client is not null)
                {
                    await _fixture.Client.DropDatabaseAsync(DatabaseName);
                }
            }
        }
    }

    /// <summary>Runs <c>StreamChangesAsync</c> in the background and exposes its items through a channel.</summary>
    private sealed class StreamProbe : IDisposable
    {
        private readonly CancellationTokenSource _cts = new();
        private readonly Channel<Either<EncinaError, ChangeEvent>> _channel =
            Channel.CreateUnbounded<Either<EncinaError, ChangeEvent>>();
        private readonly Task<Exception?> _pump;

        public StreamProbe(MongoCdcConnector connector)
        {
            _pump = Task.Run(() => PumpAsync(connector));
        }

        private async Task<Exception?> PumpAsync(MongoCdcConnector connector)
        {
            try
            {
                await foreach (var item in connector.StreamChangesAsync(_cts.Token))
                {
                    _channel.Writer.TryWrite(item);
                }

                return null;
            }
            catch (Exception ex)
            {
                // Wrapped so that a reader never takes a cancellation from the driver for its own read timeout.
                _channel.Writer.TryComplete(new InvalidOperationException("The stream failed.", ex));
                return ex;
            }
            finally
            {
                _channel.Writer.TryComplete();
            }
        }

        public async Task WaitUntilReadyAsync(IMongoCollection<BsonDocument> markers)
        {
            using var timeout = new CancellationTokenSource(WaitTimeout);
            var gotFirst = false;
            while (!gotFirst)
            {
                await markers.InsertOneAsync(new BsonDocument("marker", true), cancellationToken: timeout.Token);
                using var step = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token);
                step.CancelAfter(TimeSpan.FromMilliseconds(200));
                try
                {
                    Unwrap(await _channel.Reader.ReadAsync(step.Token));
                    gotFirst = true;
                }
                catch (OperationCanceledException) when (!timeout.IsCancellationRequested)
                {
                    // No event yet: the stream is not open. Insert another marker.
                }
            }

            // The sentinel is the last marker; reading up to it drains every marker inserted before.
            await markers.InsertOneAsync(new BsonDocument { { "marker", true }, { "sentinel", true } }, cancellationToken: timeout.Token);
            while (true)
            {
                var change = Unwrap(await _channel.Reader.ReadAsync(timeout.Token));
                if (ToDocument(change.After) is { } doc && doc.Contains("sentinel"))
                {
                    return;
                }
            }
        }

        public async Task<ChangeEvent> NextAsync()
        {
            using var timeout = new CancellationTokenSource(WaitTimeout);
            while (true)
            {
                var change = Unwrap(await _channel.Reader.ReadAsync(timeout.Token));
                if (!IsMarker(change))
                {
                    return change;
                }
            }
        }

        public async Task<Exception?> CancelAndGetFailureAsync()
        {
            await _cts.CancelAsync();
            return await _pump.WaitAsync(WaitTimeout);
        }

        public async Task StopAsync()
        {
            await _cts.CancelAsync();
            if (await _pump.WaitAsync(WaitTimeout) is { } failure and not OperationCanceledException)
            {
                throw new InvalidOperationException("The stream failed.", failure);
            }
        }

        public void Dispose() => _cts.Dispose();
    }
}
