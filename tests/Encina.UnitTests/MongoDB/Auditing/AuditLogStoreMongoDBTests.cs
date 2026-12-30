using Encina.DomainModeling.Auditing;
using Encina.MongoDB;
using Encina.MongoDB.Auditing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using NSubstitute;

namespace Encina.UnitTests.MongoDB.Auditing;

/// <summary>
/// Unit tests for <see cref="AuditLogStoreMongoDB"/>.
/// </summary>
public sealed class AuditLogStoreMongoDBTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_ValidParameters_CreatesInstance()
    {
        // Arrange
        var mongoClient = Substitute.For<IMongoClient>();
        var mongoDatabase = Substitute.For<IMongoDatabase>();
        var mongoCollection = Substitute.For<IMongoCollection<AuditLogDocument>>();
        var options = Options.Create(new EncinaMongoDbOptions());
        var logger = Substitute.For<ILogger<AuditLogStoreMongoDB>>();

        mongoClient.GetDatabase(Arg.Any<string>(), Arg.Any<MongoDatabaseSettings>())
            .Returns(mongoDatabase);
        mongoDatabase.GetCollection<AuditLogDocument>(Arg.Any<string>(), Arg.Any<MongoCollectionSettings>())
            .Returns(mongoCollection);

        // Act
        var store = new AuditLogStoreMongoDB(mongoClient, options, logger);

        // Assert
        store.ShouldNotBeNull();
    }

    #endregion

    #region SaveChangesAsync Tests

    [Fact]
    public async Task SaveChangesAsync_ShouldCompleteImmediately()
    {
        // Arrange
        var mongoClient = Substitute.For<IMongoClient>();
        var mongoDatabase = Substitute.For<IMongoDatabase>();
        var mongoCollection = Substitute.For<IMongoCollection<AuditLogDocument>>();
        var options = Options.Create(new EncinaMongoDbOptions());
        var logger = Substitute.For<ILogger<AuditLogStoreMongoDB>>();

        mongoClient.GetDatabase(Arg.Any<string>(), Arg.Any<MongoDatabaseSettings>())
            .Returns(mongoDatabase);
        mongoDatabase.GetCollection<AuditLogDocument>(Arg.Any<string>(), Arg.Any<MongoCollectionSettings>())
            .Returns(mongoCollection);

        var store = new AuditLogStoreMongoDB(mongoClient, options, logger);

        // Act & Assert - should not throw and complete immediately
        await store.SaveChangesAsync();
    }

    #endregion
}
