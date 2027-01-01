using Encina.EntityFrameworkCore.Sharding.ReferenceTables;
using Encina.TestInfrastructure.Fixtures.Sharding;

using Microsoft.EntityFrameworkCore;

using Xunit;

namespace Encina.IntegrationTests.Sharding.ReferenceTables.EFCore.SqlServer;

/// <summary>
/// Integration tests for <see cref="ReferenceTableStoreEF"/> and its factory on SQL Server shards.
/// </summary>
[Collection("Sharding-EFCore-SqlServer")]
[Trait("Category", "Integration")]
[Trait("Database", "SqlServer")]
public sealed class ReferenceTableStoreEFCoreSqlServerTests(ShardedSqlServerFixture fixture)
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
        string connectionString) => builder.UseSqlServer(connectionString);

    protected override Task ClearAllDataAsync() => fixture.ClearAllDataAsync();
}
