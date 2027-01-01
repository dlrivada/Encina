using Encina.EntityFrameworkCore.Sharding.ReferenceTables;
using Encina.Sharding.ReferenceTables;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using Xunit;

namespace Encina.IntegrationTests.Sharding.ReferenceTables.EFCore;

/// <summary>
/// Provider-independent integration tests for <see cref="ReferenceTableStoreEF"/> and
/// <see cref="ReferenceTableStoreFactoryEF{TContext}"/>. A concrete subclass per database supplies
/// the shard connection strings and the provider configuration, and carries the collection and traits.
/// </summary>
public abstract class ReferenceTableStoreEFTestsBase : IAsyncLifetime
{
    /// <summary>Returns the connection string of the shard (shard-1, shard-2 or shard-3).</summary>
    protected abstract string GetConnectionString(string shardId);

    /// <summary>Configures the EF Core provider for a shard connection string.</summary>
    protected abstract void ConfigureProvider(
        DbContextOptionsBuilder<ReferenceTableTestDbContext> builder,
        string connectionString);

    /// <summary>Clears the Country table of every shard.</summary>
    protected abstract Task ClearAllDataAsync();

    public async ValueTask InitializeAsync() => await ClearAllDataAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    #region UpsertAsync

    [Fact]
    public virtual async Task UpsertAsync_EmptyCollection_ShouldReturnZeroAndStoreNothing()
    {
        // Arrange
        using var store = CreateStore("shard-1");

        // Act
        var result = await store.UpsertAsync(Array.Empty<CountryRef>());

        // Assert
        result.ShouldBeSuccess().ShouldBe(0);
        (await ReadAllAsync("shard-1")).ShouldBeEmpty();
    }

    [Fact]
    public virtual async Task UpsertAsync_SingleEntity_ShouldInsertRow()
    {
        // Arrange
        using var store = CreateStore("shard-1");

        // Act
        var result = await store.UpsertAsync([new CountryRef { Id = "US", Code = "US", Name = "United States" }]);

        // Assert
        result.ShouldBeSuccess().ShouldBe(1);
        var stored = await ReadAllAsync("shard-1");
        stored.Count.ShouldBe(1);
        stored[0].Id.ShouldBe("US");
        stored[0].Code.ShouldBe("US");
        stored[0].Name.ShouldBe("United States");
    }

    [Fact]
    public virtual async Task UpsertAsync_MultipleEntities_ShouldInsertAll()
    {
        // Arrange
        using var store = CreateStore("shard-1");

        // Act
        var result = await store.UpsertAsync(CreateTestCountries(10));

        // Assert
        result.ShouldBeSuccess().ShouldBe(10);
        var stored = await ReadAllAsync("shard-1");
        stored.Count.ShouldBe(10);
        stored.Select(c => c.Id).Order().ShouldBe(CreateTestCountries(10).Select(c => c.Id).Order());
    }

    [Fact]
    public virtual async Task UpsertAsync_ExistingKeyInSameStore_ShouldUpdateRow()
    {
        // Arrange
        using var store = CreateStore("shard-1");
        (await store.UpsertAsync([new CountryRef { Id = "FR", Code = "FR", Name = "France" }])).ShouldBeSuccess();

        // Act
        var result = await store.UpsertAsync([new CountryRef { Id = "FR", Code = "FR", Name = "French Republic" }]);

        // Assert
        result.ShouldBeSuccess().ShouldBe(1);
        var stored = await ReadAllAsync("shard-1");
        stored.Count.ShouldBe(1);
        stored[0].Name.ShouldBe("French Republic");
    }

    [Fact]
    public virtual async Task UpsertAsync_MixedBatchThroughNewStore_ShouldUpdateExistingAndInsertNew()
    {
        // Arrange: seed two rows with one store, then upsert with a new store that tracks nothing.
        using (var seedStore = CreateStore("shard-1"))
        {
            (await seedStore.UpsertAsync(
            [
                new CountryRef { Id = "DE", Code = "DE", Name = "Germany" },
                new CountryRef { Id = "JP", Code = "JP", Name = "Japan" }
            ])).ShouldBeSuccess();
        }

        using var store = CreateStore("shard-1");

        // Act: DE exists (changed), JP exists (unchanged), IT is new.
        var result = await store.UpsertAsync(
        [
            new CountryRef { Id = "DE", Code = "DE", Name = "Federal Republic of Germany" },
            new CountryRef { Id = "JP", Code = "JP", Name = "Japan" },
            new CountryRef { Id = "IT", Code = "IT", Name = "Italy" }
        ]);

        // Assert: read back through another new instance.
        result.ShouldBeSuccess().ShouldBe(3);
        var stored = (await ReadAllAsync("shard-1")).OrderBy(c => c.Id).ToList();
        stored.Count.ShouldBe(3);
        stored[0].Id.ShouldBe("DE");
        stored[0].Name.ShouldBe("Federal Republic of Germany");
        stored[1].Id.ShouldBe("IT");
        stored[1].Name.ShouldBe("Italy");
        stored[2].Id.ShouldBe("JP");
        stored[2].Name.ShouldBe("Japan");
    }

    [Fact]
    public virtual async Task UpsertAsync_SameKeyTwiceInOneBatch_ShouldStoreLastValue()
    {
        // Arrange
        using var store = CreateStore("shard-1");

        // Act
        var result = await store.UpsertAsync(
        [
            new CountryRef { Id = "PT", Code = "PT", Name = "First" },
            new CountryRef { Id = "PT", Code = "PT", Name = "Last" }
        ]);

        // Assert
        result.ShouldBeSuccess().ShouldBe(2);
        var stored = await ReadAllAsync("shard-1");
        stored.Count.ShouldBe(1);
        stored[0].Name.ShouldBe("Last");
    }

    [Fact]
    public virtual async Task UpsertAsync_DatabaseFailure_ShouldReturnUpsertFailedAndStoreNothingOfBatch()
    {
        // Arrange: the Code column holds at most 10 characters, so the second row fails the batch.
        using var store = CreateStore("shard-1");

        // Act
        var result = await store.UpsertAsync(
        [
            new CountryRef { Id = "OK", Code = "OK", Name = "Valid row" },
            new CountryRef { Id = "BAD", Code = new string('X', 11), Name = "Code too long" }
        ]);

        // Assert
        result.ShouldBeErrorWithCode(ReferenceTableErrorCodes.UpsertFailed);
        (await ReadAllAsync("shard-1")).ShouldBeEmpty();
    }

    [Fact]
    public virtual async Task UpsertAsync_CancelledToken_ShouldThrowOperationCanceledException()
    {
        // Arrange
        using var store = CreateStore("shard-1");
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        // Act & Assert
        await Should.ThrowAsync<OperationCanceledException>(
            () => store.UpsertAsync([new CountryRef { Id = "CL", Code = "CL", Name = "Chile" }], cts.Token));
        (await ReadAllAsync("shard-1")).ShouldBeEmpty();
    }

    #endregion

    #region GetAllAsync

    [Fact]
    public virtual async Task GetAllAsync_EmptyTable_ShouldReturnEmptyList()
    {
        // Arrange
        using var store = CreateStore("shard-1");

        // Act
        var result = await store.GetAllAsync<CountryRef>();

        // Assert
        result.ShouldBeSuccess().Count.ShouldBe(0);
    }

    [Fact]
    public virtual async Task GetAllAsync_AfterUpsertThroughOtherStore_ShouldReturnInsertedEntities()
    {
        // Arrange
        using (var writer = CreateStore("shard-1"))
        {
            (await writer.UpsertAsync(
            [
                new CountryRef { Id = "DE", Code = "DE", Name = "Germany" },
                new CountryRef { Id = "JP", Code = "JP", Name = "Japan" }
            ])).ShouldBeSuccess();
        }

        using var store = CreateStore("shard-1");

        // Act
        var result = await store.GetAllAsync<CountryRef>();

        // Assert
        var all = result.ShouldBeSuccess();
        all.Count.ShouldBe(2);
        all.ShouldContain(c => c.Id == "DE" && c.Code == "DE" && c.Name == "Germany");
        all.ShouldContain(c => c.Id == "JP" && c.Code == "JP" && c.Name == "Japan");
    }

    [Fact]
    public virtual async Task GetAllAsync_CancelledToken_ShouldThrowOperationCanceledException()
    {
        // Arrange
        using var store = CreateStore("shard-1");
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        // Act & Assert
        await Should.ThrowAsync<OperationCanceledException>(() => store.GetAllAsync<CountryRef>(cts.Token));
    }

    [Fact]
    public virtual async Task GetAllAsync_DisposedStore_ShouldReturnGetAllFailed()
    {
        // Arrange: a disposed DbContext cannot query, which is a failure the store must report as Left.
        var store = CreateStore("shard-1");
        store.Dispose();

        // Act
        var result = await store.GetAllAsync<CountryRef>();

        // Assert
        result.ShouldBeErrorWithCode(ReferenceTableErrorCodes.GetAllFailed);
    }

    #endregion

    #region GetHashAsync

    [Fact]
    public virtual async Task GetHashAsync_EmptyTable_ShouldReturnSixteenCharacterHash()
    {
        // Arrange
        using var store = CreateStore("shard-1");

        // Act
        var hash = (await store.GetHashAsync<CountryRef>()).ShouldBeSuccess();

        // Assert
        hash.Length.ShouldBe(16); // XxHash64 = 16 hex chars
    }

    [Fact]
    public virtual async Task GetHashAsync_SameData_ShouldReturnSameHash()
    {
        // Arrange
        using var store = CreateStore("shard-1");
        (await store.UpsertAsync(
        [
            new CountryRef { Id = "BR", Code = "BR", Name = "Brazil" },
            new CountryRef { Id = "AR", Code = "AR", Name = "Argentina" }
        ])).ShouldBeSuccess();

        // Act
        var hash1 = (await store.GetHashAsync<CountryRef>()).ShouldBeSuccess();
        var hash2 = (await store.GetHashAsync<CountryRef>()).ShouldBeSuccess();

        // Assert
        hash1.ShouldBe(hash2);
        hash1.Length.ShouldBe(16);
    }

    [Fact]
    public virtual async Task GetHashAsync_DifferentData_ShouldReturnDifferentHash()
    {
        // Arrange
        using var store1 = CreateStore("shard-1");
        using var store2 = CreateStore("shard-2");
        (await store1.UpsertAsync([new CountryRef { Id = "IT", Code = "IT", Name = "Italy" }])).ShouldBeSuccess();
        (await store2.UpsertAsync([new CountryRef { Id = "ES", Code = "ES", Name = "Spain" }])).ShouldBeSuccess();

        // Act
        var hash1 = (await store1.GetHashAsync<CountryRef>()).ShouldBeSuccess();
        var hash2 = (await store2.GetHashAsync<CountryRef>()).ShouldBeSuccess();

        // Assert
        hash1.ShouldNotBe(hash2);
    }

    #endregion

    #region Cross-shard replication

    [Fact]
    public virtual async Task EndToEnd_WriteToPrimary_ReplicateToAllShards()
    {
        // Arrange
        using var primary = CreateStore("shard-1");
        (await primary.UpsertAsync(
        [
            new CountryRef { Id = "US", Code = "US", Name = "United States" },
            new CountryRef { Id = "CA", Code = "CA", Name = "Canada" },
            new CountryRef { Id = "MX", Code = "MX", Name = "Mexico" }
        ])).ShouldBeSuccess();

        // Act: read the primary, upsert the data to the other shards (what the replicator does).
        var data = (await primary.GetAllAsync<CountryRef>()).ShouldBeSuccess();
        using var shard2 = CreateStore("shard-2");
        using var shard3 = CreateStore("shard-3");
        (await shard2.UpsertAsync(data)).ShouldBeSuccess().ShouldBe(3);
        (await shard3.UpsertAsync(data)).ShouldBeSuccess().ShouldBe(3);

        // Assert
        foreach (var shardId in new[] { "shard-2", "shard-3" })
        {
            var stored = await ReadAllAsync(shardId);
            stored.Count.ShouldBe(3);
            stored.Select(c => c.Id).Order().ShouldBe(["CA", "MX", "US"]);
            stored.Single(c => c.Id == "MX").Name.ShouldBe("Mexico");
        }
    }

    [Fact]
    public virtual async Task EndToEnd_AllShards_ShouldHaveSameHash_AfterReplication()
    {
        // Arrange
        using var primary = CreateStore("shard-1");
        (await primary.UpsertAsync(CreateTestCountries(5))).ShouldBeSuccess();
        var data = (await primary.GetAllAsync<CountryRef>()).ShouldBeSuccess();

        using var shard2 = CreateStore("shard-2");
        using var shard3 = CreateStore("shard-3");
        (await shard2.UpsertAsync(data)).ShouldBeSuccess();
        (await shard3.UpsertAsync(data)).ShouldBeSuccess();

        // Act
        var hash1 = (await primary.GetHashAsync<CountryRef>()).ShouldBeSuccess();
        var hash2 = (await shard2.GetHashAsync<CountryRef>()).ShouldBeSuccess();
        var hash3 = (await shard3.GetHashAsync<CountryRef>()).ShouldBeSuccess();

        // Assert
        hash2.ShouldBe(hash1);
        hash3.ShouldBe(hash1);
    }

    [Fact]
    public virtual async Task EndToEnd_UpdatePrimary_ReReplicateUpdatesOtherShard()
    {
        // Arrange
        using var primary = CreateStore("shard-1");
        using var shard2 = CreateStore("shard-2");
        (await primary.UpsertAsync([new CountryRef { Id = "GB", Code = "GB", Name = "United Kingdom" }])).ShouldBeSuccess();
        (await shard2.UpsertAsync((await primary.GetAllAsync<CountryRef>()).ShouldBeSuccess())).ShouldBeSuccess();

        // Act
        (await primary.UpsertAsync([new CountryRef { Id = "GB", Code = "GB", Name = "Great Britain" }])).ShouldBeSuccess();
        (await shard2.UpsertAsync((await primary.GetAllAsync<CountryRef>()).ShouldBeSuccess())).ShouldBeSuccess();

        // Assert
        var stored = await ReadAllAsync("shard-2");
        stored.Count.ShouldBe(1);
        stored[0].Name.ShouldBe("Great Britain");
    }

    #endregion

    #region Factory

    [Fact]
    public virtual void Factory_CreateForShard_ShouldReturnReferenceTableStoreEF()
    {
        // Arrange
        var factory = CreateFactory();

        // Act
        using var store = (IDisposable)factory.CreateForShard(GetConnectionString("shard-1"));

        // Assert
        store.ShouldBeOfType<ReferenceTableStoreEF>();
    }

    [Fact]
    public virtual async Task Factory_CreatedStores_ShouldWriteToTheirOwnShard()
    {
        // Arrange
        var factory = CreateFactory();
        using var store1 = (ReferenceTableStoreEF)factory.CreateForShard(GetConnectionString("shard-1"));
        using var store2 = (ReferenceTableStoreEF)factory.CreateForShard(GetConnectionString("shard-2"));

        // Act
        (await store1.UpsertAsync([new CountryRef { Id = "A1", Code = "A1", Name = "Alpha" }])).ShouldBeSuccess();
        (await store2.UpsertAsync([new CountryRef { Id = "B1", Code = "B1", Name = "Beta" }])).ShouldBeSuccess();

        // Assert: each shard read back through its own new store holds only its row.
        var shard1 = await ReadAllAsync("shard-1");
        var shard2 = await ReadAllAsync("shard-2");
        shard1.Select(c => c.Id).ShouldBe(["A1"]);
        shard1[0].Name.ShouldBe("Alpha");
        shard2.Select(c => c.Id).ShouldBe(["B1"]);
        shard2[0].Name.ShouldBe("Beta");
        (await ReadAllAsync("shard-3")).ShouldBeEmpty();
    }

    #endregion

    #region Helpers

    private ReferenceTableStoreEF CreateStore(string shardId)
    {
        var builder = new DbContextOptionsBuilder<ReferenceTableTestDbContext>();
        ConfigureProvider(builder, GetConnectionString(shardId));
        return new ReferenceTableStoreEF(new ReferenceTableTestDbContext(builder.Options));
    }

    private ReferenceTableStoreFactoryEF<ReferenceTableTestDbContext> CreateFactory() =>
        new(new ServiceCollection().BuildServiceProvider(), ConfigureProvider);

    private async Task<IReadOnlyList<CountryRef>> ReadAllAsync(string shardId)
    {
        using var reader = CreateStore(shardId);
        return (await reader.GetAllAsync<CountryRef>()).ShouldBeSuccess();
    }

    private static CountryRef[] CreateTestCountries(int count) =>
        Enumerable.Range(1, count)
            .Select(i => new CountryRef
            {
                Id = $"C{i:D4}",
                Code = $"C{i:D4}",
                Name = $"Country {i}"
            })
            .ToArray();

    #endregion
}
