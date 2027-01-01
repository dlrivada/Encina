using System.ComponentModel.DataAnnotations;
using Encina.IntegrationTests.Infrastructure.MongoDB;
using Encina.MongoDB.Sharding.ReferenceTables;
using Encina.Sharding.ReferenceTables;
using Encina.TestInfrastructure.Fixtures;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Shouldly;
using Xunit;

namespace Encina.IntegrationTests.Infrastructure.MongoDB.Sharding;

/// <summary>
/// Integration tests for <see cref="ReferenceTableStoreMongoDB"/> and
/// <see cref="ReferenceTableStoreFactoryMongoDB"/> using real MongoDB via Testcontainers.
/// </summary>
[Collection(MongoDbTestCollection.Name)]
[Trait("Category", "Integration")]
[Trait("Database", "MongoDB")]
public sealed class ReferenceTableStoreMongoDBIntegrationTests : IAsyncLifetime
{
    private readonly MongoDbFixture _fixture;
    private ReferenceTableStoreMongoDB? _store;

    public ReferenceTableStoreMongoDBIntegrationTests(MongoDbFixture fixture)
    {
        _fixture = fixture;
    }

    public ValueTask InitializeAsync()
    {
        if (!_fixture.IsAvailable)
        {
            return ValueTask.CompletedTask;
        }

        _store = new ReferenceTableStoreMongoDB(_fixture.Database!);

        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (_fixture.IsAvailable)
        {
            // Clean up the collection used by EntityMetadataCache (based on entity type name)
            var collection = _fixture.Database!.GetCollection<ReferenceCountry>(
                nameof(ReferenceCountry));
            await collection.DeleteManyAsync(Builders<ReferenceCountry>.Filter.Empty);
        }
    }

    private async Task ClearDataAsync()
    {
        if (_fixture.IsAvailable)
        {
            var collection = _fixture.Database!.GetCollection<ReferenceCountry>(
                nameof(ReferenceCountry));
            await collection.DeleteManyAsync(Builders<ReferenceCountry>.Filter.Empty);
        }
    }

    private void SkipIfNotAvailable()
    {
        if (!_fixture.IsAvailable || _store is null)
        {
            Assert.Skip("MongoDB container is not available");
        }
    }

    #region UpsertAsync Tests

    [Fact]
    public async Task UpsertAsync_NewEntities_InsertsAll()
    {
        SkipIfNotAvailable();
        await ClearDataAsync();

        // Arrange
        var countries = new[]
        {
            new ReferenceCountry { Id = "US", Name = "United States", IsoCode = "USA" },
            new ReferenceCountry { Id = "GB", Name = "United Kingdom", IsoCode = "GBR" },
            new ReferenceCountry { Id = "DE", Name = "Germany", IsoCode = "DEU" }
        };

        // Act
        var result = await _store!.UpsertAsync(countries);

        // Assert
        result.IsRight.ShouldBeTrue();
        result.IfRight(count => count.ShouldBe(3));
    }

    [Fact]
    public async Task UpsertAsync_ExistingEntities_UpdatesThem()
    {
        SkipIfNotAvailable();
        await ClearDataAsync();

        // Arrange - insert initial data
        var initial = new[]
        {
            new ReferenceCountry { Id = "FR", Name = "France", IsoCode = "FRA" }
        };
        await _store!.UpsertAsync(initial);

        // Update name
        var updated = new[]
        {
            new ReferenceCountry { Id = "FR", Name = "French Republic", IsoCode = "FRA" }
        };

        // Act
        var result = await _store.UpsertAsync(updated);

        // Assert
        result.IsRight.ShouldBeTrue();

        var allResult = await _store.GetAllAsync<ReferenceCountry>();
        allResult.IsRight.ShouldBeTrue();
        allResult.IfRight(entities =>
        {
            entities.ShouldHaveSingleItem();
            entities[0].Name.ShouldBe("French Republic");
        });
    }

    [Fact]
    public async Task UpsertAsync_EmptyCollection_ReturnsZero()
    {
        SkipIfNotAvailable();
        await ClearDataAsync();

        // Act
        var result = await _store!.UpsertAsync(Array.Empty<ReferenceCountry>());

        // Assert
        result.IsRight.ShouldBeTrue();
        result.IfRight(count => count.ShouldBe(0));
    }

    [Fact]
    public async Task UpsertAsync_MixOfNewAndExisting_HandlesCorrectly()
    {
        SkipIfNotAvailable();
        await ClearDataAsync();

        // Arrange - insert initial data
        var initial = new[]
        {
            new ReferenceCountry { Id = "JP", Name = "Japan", IsoCode = "JPN" }
        };
        await _store!.UpsertAsync(initial);

        // Mix of update and insert
        var mixed = new[]
        {
            new ReferenceCountry { Id = "JP", Name = "Japan (Updated)", IsoCode = "JPN" },
            new ReferenceCountry { Id = "KR", Name = "South Korea", IsoCode = "KOR" }
        };

        // Act
        var result = await _store.UpsertAsync(mixed);

        // Assert
        result.IsRight.ShouldBeTrue();
        result.IfRight(count => count.ShouldBeGreaterThanOrEqualTo(2));

        var allResult = await _store.GetAllAsync<ReferenceCountry>();
        allResult.IsRight.ShouldBeTrue();
        allResult.IfRight(entities =>
        {
            entities.Count.ShouldBe(2);
            entities.ShouldContain(e => e.Id == "JP" && e.Name == "Japan (Updated)");
            entities.ShouldContain(e => e.Id == "KR" && e.Name == "South Korea");
        });
    }

    #endregion

    #region GetAllAsync Tests

    [Fact]
    public async Task GetAllAsync_EmptyCollection_ReturnsEmptyList()
    {
        SkipIfNotAvailable();
        await ClearDataAsync();

        // Act
        var result = await _store!.GetAllAsync<ReferenceCountry>();

        // Assert
        result.IsRight.ShouldBeTrue();
        result.IfRight(entities => entities.ShouldBeEmpty());
    }

    [Fact]
    public async Task GetAllAsync_WithData_ReturnsAllEntities()
    {
        SkipIfNotAvailable();
        await ClearDataAsync();

        // Arrange
        var countries = new[]
        {
            new ReferenceCountry { Id = "IT", Name = "Italy", IsoCode = "ITA" },
            new ReferenceCountry { Id = "ES", Name = "Spain", IsoCode = "ESP" }
        };
        await _store!.UpsertAsync(countries);

        // Act
        var result = await _store.GetAllAsync<ReferenceCountry>();

        // Assert
        result.IsRight.ShouldBeTrue();
        result.IfRight(entities =>
        {
            entities.Count.ShouldBe(2);
            entities.ShouldContain(e => e.Id == "IT");
            entities.ShouldContain(e => e.Id == "ES");
        });
    }

    #endregion

    #region GetHashAsync Tests

    [Fact]
    public async Task GetHashAsync_EmptyCollection_ReturnsHash()
    {
        SkipIfNotAvailable();
        await ClearDataAsync();

        // Act
        var result = await _store!.GetHashAsync<ReferenceCountry>();

        // Assert
        result.IsRight.ShouldBeTrue();
        result.IfRight(hash =>
        {
            hash.ShouldNotBeNullOrWhiteSpace();
        });
    }

    [Fact]
    public async Task GetHashAsync_SameData_ReturnsSameHash()
    {
        SkipIfNotAvailable();
        await ClearDataAsync();

        // Arrange
        var countries = new[]
        {
            new ReferenceCountry { Id = "AU", Name = "Australia", IsoCode = "AUS" }
        };
        await _store!.UpsertAsync(countries);

        // Act
        var hash1 = await _store.GetHashAsync<ReferenceCountry>();
        var hash2 = await _store.GetHashAsync<ReferenceCountry>();

        // Assert
        var hashValue1 = hash1.ShouldBeRight();
        var hashValue2 = hash2.ShouldBeRight();

        hashValue1.ShouldBe(hashValue2);
    }

    [Fact]
    public async Task GetHashAsync_DifferentData_ReturnsDifferentHash()
    {
        SkipIfNotAvailable();
        await ClearDataAsync();

        // Arrange - first dataset
        var countries1 = new[]
        {
            new ReferenceCountry { Id = "CA", Name = "Canada", IsoCode = "CAN" }
        };
        await _store!.UpsertAsync(countries1);

        var hash1 = (await _store.GetHashAsync<ReferenceCountry>()).ShouldBeRight();

        // Modify data
        var countries2 = new[]
        {
            new ReferenceCountry { Id = "CA", Name = "Canada (Modified)", IsoCode = "CAN" }
        };
        await _store.UpsertAsync(countries2);

        // Act
        var hash2 = (await _store.GetHashAsync<ReferenceCountry>()).ShouldBeRight();

        // Assert
        hash1.ShouldNotBeNull();
        hash2.ShouldNotBeNull();
        hash1.ShouldNotBe(hash2);
    }

    #endregion

    #region Factory Tests

    [Fact]
    public async Task Factory_CreateForShard_ShouldReturnWorkingStore()
    {
        SkipIfNotAvailable();
        var databaseName = NewShardDatabaseName();
        using var factory = new ReferenceTableStoreFactoryMongoDB();

        try
        {
            // Act
            var store = factory.CreateForShard(ShardConnectionString(databaseName));
            var upserted = await store.UpsertAsync(
                new[] { new ReferenceCountry { Id = "PT", Name = "Portugal", IsoCode = "PRT" } });
            var read = await store.GetAllAsync<ReferenceCountry>();

            // Assert
            store.ShouldBeOfType<ReferenceTableStoreMongoDB>();
            upserted.ShouldBeSuccess().ShouldBe(1);
            var country = read.ShouldBeSuccess().ShouldHaveSingleItem();
            country.Id.ShouldBe("PT");
            country.Name.ShouldBe("Portugal");
            country.IsoCode.ShouldBe("PRT");
        }
        finally
        {
            await _fixture.Client!.DropDatabaseAsync(databaseName);
        }
    }

    [Fact]
    public async Task Factory_CreatedStores_ShouldWriteAndReadOnlyTheirOwnDatabase()
    {
        SkipIfNotAvailable();
        var database1 = NewShardDatabaseName();
        var database2 = NewShardDatabaseName();
        using var factory = new ReferenceTableStoreFactoryMongoDB();

        try
        {
            var store1 = factory.CreateForShard(ShardConnectionString(database1));
            var store2 = factory.CreateForShard(ShardConnectionString(database2));

            // Act
            var upserted1 = await store1.UpsertAsync(
                new[] { new ReferenceCountry { Id = "A1", Name = "Alpha", IsoCode = "ALP" } });
            var upserted2 = await store2.UpsertAsync(
                new[] { new ReferenceCountry { Id = "B1", Name = "Beta", IsoCode = "BET" } });

            // Assert
            upserted1.ShouldBeSuccess().ShouldBe(1);
            upserted2.ShouldBeSuccess().ShouldBe(1);

            var country1 = (await store1.GetAllAsync<ReferenceCountry>()).ShouldBeSuccess().ShouldHaveSingleItem();
            var country2 = (await store2.GetAllAsync<ReferenceCountry>()).ShouldBeSuccess().ShouldHaveSingleItem();
            country1.Id.ShouldBe("A1");
            country1.Name.ShouldBe("Alpha");
            country2.Id.ShouldBe("B1");
            country2.Name.ShouldBe("Beta");

            // Read each database directly, so the isolation does not rely on the store under test.
            var document1 = (await ReadDatabaseAsync(database1)).ShouldHaveSingleItem();
            var document2 = (await ReadDatabaseAsync(database2)).ShouldHaveSingleItem();
            document1.Id.ShouldBe("A1");
            document1.Name.ShouldBe("Alpha");
            document2.Id.ShouldBe("B1");
            document2.Name.ShouldBe("Beta");
        }
        finally
        {
            await _fixture.Client!.DropDatabaseAsync(database1);
            await _fixture.Client!.DropDatabaseAsync(database2);
        }
    }

    [Fact]
    public async Task Factory_CreateForShard_WithoutDatabaseName_ShouldUseEncinaDatabase()
    {
        SkipIfNotAvailable();
        const string defaultDatabaseName = "encina";
        var collection = _fixture.Client!.GetDatabase(defaultDatabaseName)
            .GetCollection<ReferenceCountry>(nameof(ReferenceCountry));
        await collection.DeleteManyAsync(Builders<ReferenceCountry>.Filter.Empty);
        using var factory = new ReferenceTableStoreFactoryMongoDB();

        try
        {
            // Act
            var store = factory.CreateForShard(ShardConnectionString(databaseName: null));
            var upserted = await store.UpsertAsync(
                new[] { new ReferenceCountry { Id = "NO", Name = "Norway", IsoCode = "NOR" } });

            // Assert
            upserted.ShouldBeSuccess().ShouldBe(1);
            var country = (await ReadDatabaseAsync(defaultDatabaseName)).ShouldHaveSingleItem();
            country.Id.ShouldBe("NO");
            country.Name.ShouldBe("Norway");
        }
        finally
        {
            await collection.DeleteManyAsync(Builders<ReferenceCountry>.Filter.Empty);
        }
    }

    private static string NewShardDatabaseName() => $"reftable_shard_{Guid.NewGuid():N}";

    private string ShardConnectionString(string? databaseName)
    {
        // The container user lives in "admin"; without authSource the driver would authenticate
        // against the database named in the connection string.
        var builder = new MongoUrlBuilder(_fixture.ConnectionString)
        {
            DatabaseName = databaseName,
            AuthenticationSource = "admin"
        };

        return builder.ToMongoUrl().ToString();
    }

    private async Task<List<ReferenceCountry>> ReadDatabaseAsync(string databaseName) =>
        await _fixture.Client!.GetDatabase(databaseName)
            .GetCollection<ReferenceCountry>(nameof(ReferenceCountry))
            .Find(Builders<ReferenceCountry>.Filter.Empty)
            .ToListAsync();

    #endregion
}

#region Test Entity

/// <summary>
/// Reference table entity for integration tests.
/// Uses string Id convention detected by <see cref="EntityMetadataCache"/>.
/// </summary>
public class ReferenceCountry
{
    /// <summary>
    /// ISO 3166-1 alpha-2 country code (e.g., "US", "GB").
    /// Detected as primary key by convention (property named "Id").
    /// </summary>
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string IsoCode { get; set; } = string.Empty;
}

#endregion
