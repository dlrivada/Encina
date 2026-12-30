using Encina.EntityFrameworkCore.Sharding;
using Encina.Sharding;
using Encina.Sharding.Data;
using Encina.TestInfrastructure.Fixtures.Sharding;

using LanguageExt;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using Xunit;

namespace Encina.IntegrationTests.Sharding.EFCore.MySQL;

/// <summary>
/// Integration tests for sharded repository scatter-gather operations using EF Core with MySQL.
/// Skipped until Pomelo supports the EF Core version in use (#2086).
/// </summary>
[Collection("Sharding-EFCore-MySQL")]
[Trait("Category", "Integration")]
[Trait("Database", "MySQL")]
public sealed class ShardedRepositoryScatterGatherTests : IAsyncLifetime
{
    private const string Reason = ShardingEFCoreMySqlCollection.SkipReason;
    private const int SeedCount = 10;

    private readonly ShardedMySqlFixture _fixture;
    private ServiceProvider _serviceProvider = null!;

    public ShardedRepositoryScatterGatherTests(ShardedMySqlFixture fixture)
    {
        _fixture = fixture;
    }

    public async ValueTask InitializeAsync()
    {
        await _fixture.ClearAllDataAsync();

        var services = new ServiceCollection();
        services.AddLogging();

        services.AddEncinaSharding<ShardedTestEntity>(options =>
        {
            options.UseHashRouting()
                .AddShard("shard-1", _fixture.Shard1ConnectionString)
                .AddShard("shard-2", _fixture.Shard2ConnectionString)
                .AddShard("shard-3", _fixture.Shard3ConnectionString);
        });

        services.AddEncinaEFCoreShardingMySql<ShardedTestDbContext, ShardedTestEntity, string>(
            ShardingEFCoreMySqlCollection.ConfigureProvider);

        _serviceProvider = services.BuildServiceProvider();
    }

    public ValueTask DisposeAsync()
    {
        _serviceProvider?.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact(Skip = Reason)]
    public async Task QueryAllShardsAsync_ShouldReturnResultsFromAllShards()
    {
        // Arrange
        await SeedTestDataAsync();

        // Act
        var result = await QueryEveryShardAsync();

        // Assert
        var queryResult = result.ShouldBeSuccess();
        queryResult.Results.Count.ShouldBe(SeedCount);
        queryResult.IsComplete.ShouldBeTrue("All shards should succeed");
    }

    [Fact(Skip = Reason)]
    public async Task QueryAllShardsAsync_EmptyShards_ShouldReturnEmptyResults()
    {
        // Act
        var result = await QueryEveryShardAsync();

        // Assert
        var queryResult = result.ShouldBeSuccess();
        queryResult.Results.Count.ShouldBe(0, "Should have no results");
        queryResult.IsComplete.ShouldBeTrue("All shards should succeed even with no data");
    }

    private async Task<Either<EncinaError, ShardedQueryResult<ShardedTestEntity>>> QueryEveryShardAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IFunctionalShardedRepository<ShardedTestEntity, string>>();
        var contextFactory = scope.ServiceProvider.GetRequiredService<IShardedDbContextFactory<ShardedTestDbContext>>();

        return await repo.QueryAllShardsAsync(
            async (shardId, ct) => await contextFactory.CreateContextForShard(shardId).MatchAsync(
                RightAsync: async ctx =>
                {
                    await using (ctx)
                    {
                        var entities = await ctx.ShardedEntities.ToListAsync(ct);
                        return Either<EncinaError, IReadOnlyList<ShardedTestEntity>>.Right(entities);
                    }
                },
                Left: error => Either<EncinaError, IReadOnlyList<ShardedTestEntity>>.Left(error)),
            CancellationToken.None);
    }

    private async Task SeedTestDataAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IFunctionalShardedRepository<ShardedTestEntity, string>>();

        for (var i = 0; i < SeedCount; i++)
        {
            var entity = new ShardedTestEntity
            {
                Id = $"seed-{i}",
                ShardKey = $"customer-{i}",
                Name = $"Seeded Entity {i}",
                Value = $"value-{i}"
            };

            (await repo.AddAsync(entity)).ShouldBeSuccess();
        }
    }
}
