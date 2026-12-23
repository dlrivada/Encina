using Encina.EntityFrameworkCore.Sharding.ReferenceTables;
using Encina.TestInfrastructure.Fixtures.Sharding;

using Microsoft.EntityFrameworkCore;

using Xunit;

namespace Encina.IntegrationTests.Sharding.ReferenceTables.EFCore.PostgreSQL;

/// <summary>
/// Integration tests for <see cref="ReferenceTableStoreEF"/> and its factory on PostgreSQL shards
/// (one schema per shard, selected through the connection string's search path).
/// </summary>
[Collection("Sharding-EFCore-PostgreSQL")]
[Trait("Category", "Integration")]
[Trait("Database", "PostgreSQL")]
public sealed class ReferenceTableStoreEFCorePostgreSqlTests(ShardedPostgreSqlFixture fixture)
    : ReferenceTableStoreEFTestsBase
{
    protected override string GetConnectionString(string shardId) => shardId switch
    {
        "shard-1" => fixture.Shard1ConnectionString,
        "shard-2" => fixture.Shard2ConnectionString,
        "shard-3" => fixture.Shard3ConnectionString,
        _ => throw new ArgumentException($"Unknown shard ID: {shardId}", nameof(shardId))
    };

    protected override void ConfigureProvider(
        DbContextOptionsBuilder<ReferenceTableTestDbContext> builder,
        string connectionString) => builder.UseNpgsql(connectionString);

    protected override Task ClearAllDataAsync() => fixture.ClearAllDataAsync();
}
