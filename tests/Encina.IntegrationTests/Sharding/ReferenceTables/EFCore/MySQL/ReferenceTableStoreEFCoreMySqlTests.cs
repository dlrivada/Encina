using Encina.TestInfrastructure.Fixtures.Sharding;

using Microsoft.EntityFrameworkCore;

using Xunit;

namespace Encina.IntegrationTests.Sharding.ReferenceTables.EFCore.MySQL;

/// <summary>
/// The <see cref="ReferenceTableStoreEFTestsBase"/> scenarios on MySQL shards. Every test is skipped until
/// Pomelo supports the EF Core version in use (#2086); see
/// <see cref="ShardingEFCoreMySqlCollection.ConfigureProvider{TContext}"/> for how to enable them.
/// </summary>
[Collection("Sharding-EFCore-MySQL")]
[Trait("Category", "Integration")]
[Trait("Database", "MySQL")]
public sealed class ReferenceTableStoreEFCoreMySqlTests(ShardedMySqlFixture fixture)
    : ReferenceTableStoreEFTestsBase
{
    private const string Reason = ShardingEFCoreMySqlCollection.SkipReason;

    protected override string GetConnectionString(string shardId) => shardId switch
    {
        "shard-1" => fixture.Shard1ConnectionString,
        "shard-2" => fixture.Shard2ConnectionString,
        "shard-3" => fixture.Shard3ConnectionString,
        _ => throw new ArgumentException($"Unknown shard ID: {shardId}", nameof(shardId))
    };

    protected override void ConfigureProvider(
        DbContextOptionsBuilder<ReferenceTableTestDbContext> builder,
        string connectionString) => ShardingEFCoreMySqlCollection.ConfigureProvider(builder, connectionString);

    protected override Task ClearAllDataAsync() => fixture.ClearAllDataAsync();

    [Fact(Skip = Reason)]
    public override Task UpsertAsync_EmptyCollection_ShouldReturnZeroAndStoreNothing() =>
        base.UpsertAsync_EmptyCollection_ShouldReturnZeroAndStoreNothing();

    [Fact(Skip = Reason)]
    public override Task UpsertAsync_SingleEntity_ShouldInsertRow() =>
        base.UpsertAsync_SingleEntity_ShouldInsertRow();

    [Fact(Skip = Reason)]
    public override Task UpsertAsync_MultipleEntities_ShouldInsertAll() =>
        base.UpsertAsync_MultipleEntities_ShouldInsertAll();

    [Fact(Skip = Reason)]
    public override Task UpsertAsync_ExistingKeyInSameStore_ShouldUpdateRow() =>
        base.UpsertAsync_ExistingKeyInSameStore_ShouldUpdateRow();

    [Fact(Skip = Reason)]
    public override Task UpsertAsync_MixedBatchThroughNewStore_ShouldUpdateExistingAndInsertNew() =>
        base.UpsertAsync_MixedBatchThroughNewStore_ShouldUpdateExistingAndInsertNew();

    [Fact(Skip = Reason)]
    public override Task UpsertAsync_SameKeyTwiceInOneBatch_ShouldStoreLastValue() =>
        base.UpsertAsync_SameKeyTwiceInOneBatch_ShouldStoreLastValue();

    [Fact(Skip = Reason)]
    public override Task UpsertAsync_DatabaseFailure_ShouldReturnUpsertFailedAndStoreNothingOfBatch() =>
        base.UpsertAsync_DatabaseFailure_ShouldReturnUpsertFailedAndStoreNothingOfBatch();

    [Fact(Skip = Reason)]
    public override Task UpsertAsync_CancelledToken_ShouldThrowOperationCanceledException() =>
        base.UpsertAsync_CancelledToken_ShouldThrowOperationCanceledException();

    [Fact(Skip = Reason)]
    public override Task GetAllAsync_EmptyTable_ShouldReturnEmptyList() =>
        base.GetAllAsync_EmptyTable_ShouldReturnEmptyList();

    [Fact(Skip = Reason)]
    public override Task GetAllAsync_AfterUpsertThroughOtherStore_ShouldReturnInsertedEntities() =>
        base.GetAllAsync_AfterUpsertThroughOtherStore_ShouldReturnInsertedEntities();

    [Fact(Skip = Reason)]
    public override Task GetAllAsync_CancelledToken_ShouldThrowOperationCanceledException() =>
        base.GetAllAsync_CancelledToken_ShouldThrowOperationCanceledException();

    [Fact(Skip = Reason)]
    public override Task GetAllAsync_DisposedStore_ShouldReturnGetAllFailed() =>
        base.GetAllAsync_DisposedStore_ShouldReturnGetAllFailed();

    [Fact(Skip = Reason)]
    public override Task GetHashAsync_EmptyTable_ShouldReturnSixteenCharacterHash() =>
        base.GetHashAsync_EmptyTable_ShouldReturnSixteenCharacterHash();

    [Fact(Skip = Reason)]
    public override Task GetHashAsync_SameData_ShouldReturnSameHash() =>
        base.GetHashAsync_SameData_ShouldReturnSameHash();

    [Fact(Skip = Reason)]
    public override Task GetHashAsync_DifferentData_ShouldReturnDifferentHash() =>
        base.GetHashAsync_DifferentData_ShouldReturnDifferentHash();

    [Fact(Skip = Reason)]
    public override Task EndToEnd_WriteToPrimary_ReplicateToAllShards() =>
        base.EndToEnd_WriteToPrimary_ReplicateToAllShards();

    [Fact(Skip = Reason)]
    public override Task EndToEnd_AllShards_ShouldHaveSameHash_AfterReplication() =>
        base.EndToEnd_AllShards_ShouldHaveSameHash_AfterReplication();

    [Fact(Skip = Reason)]
    public override Task EndToEnd_UpdatePrimary_ReReplicateUpdatesOtherShard() =>
        base.EndToEnd_UpdatePrimary_ReReplicateUpdatesOtherShard();

    [Fact(Skip = Reason)]
    public override void Factory_CreateForShard_ShouldReturnReferenceTableStoreEF() =>
        base.Factory_CreateForShard_ShouldReturnReferenceTableStoreEF();

    [Fact(Skip = Reason)]
    public override Task Factory_CreatedStores_ShouldWriteToTheirOwnShard() =>
        base.Factory_CreatedStores_ShouldWriteToTheirOwnShard();
}
