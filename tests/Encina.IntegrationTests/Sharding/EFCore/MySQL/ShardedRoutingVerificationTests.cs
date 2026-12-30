using Encina.EntityFrameworkCore.Sharding;
using Encina.Sharding;
using Encina.Sharding.Data;
using Encina.TestInfrastructure.Fixtures.Sharding;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using Xunit;

namespace Encina.IntegrationTests.Sharding.EFCore.MySQL;

/// <summary>
/// Integration tests verifying routing correctness using EF Core with MySQL.
/// Skipped until Pomelo supports the EF Core version in use (#2086).
/// </summary>
[Collection("Sharding-EFCore-MySQL")]
[Trait("Category", "Integration")]
[Trait("Database", "MySQL")]
public sealed class ShardedRoutingVerificationTests : IAsyncLifetime
{
    private const string Reason = ShardingEFCoreMySqlCollection.SkipReason;

    private readonly ShardedMySqlFixture _fixture;
    private ServiceProvider _serviceProvider = null!;

    public ShardedRoutingVerificationTests(ShardedMySqlFixture fixture)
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
    public async Task DataIsolation_EntitiesOnlyExistInRoutedShard()
    {
        // Arrange
        using var scope = _serviceProvider.CreateScope();
        var repo = ResolveRepository(scope);
        var contextFactory = scope.ServiceProvider.GetRequiredService<IShardedDbContextFactory<ShardedTestDbContext>>();

        var entity = new ShardedTestEntity
        {
            Id = Guid.NewGuid().ToString(),
            ShardKey = "isolation-test",
            Name = "Isolated Entity"
        };

        (await repo.AddAsync(entity)).ShouldBeSuccess();
        var targetShard = repo.GetShardIdForEntity(entity).ShouldBeSuccess();

        // Act & Assert: the entity exists only in the shard it was routed to.
        foreach (var shardId in new[] { "shard-1", "shard-2", "shard-3" })
        {
            await using var ctx = contextFactory.CreateContextForShard(shardId).ShouldBeSuccess();
            var found = await ctx.ShardedEntities.FirstOrDefaultAsync(e => e.Id == entity.Id);

            if (shardId == targetShard)
            {
                found.ShouldNotBeNull($"Entity should exist in shard {shardId}");
            }
            else
            {
                found.ShouldBeNull($"Entity should NOT exist in shard {shardId}");
            }
        }
    }

    [Fact(Skip = Reason)]
    public void ConsistentRouting_SameKeyAlwaysRoutesToSameShard()
    {
        // Arrange
        using var scope = _serviceProvider.CreateScope();
        var repo = ResolveRepository(scope);

        // Act
        var shardIds = Enumerable.Range(0, 10)
            .Select(i => new ShardedTestEntity { Id = $"id-{i}", ShardKey = "same-key", Name = $"Entity {i}" })
            .Select(entity => repo.GetShardIdForEntity(entity).ShouldBeSuccess())
            .ToHashSet();

        // Assert
        shardIds.Count.ShouldBe(1, "Same shard key should always route to the same shard");
    }

    [Fact(Skip = Reason)]
    public void MultipleEntities_ShouldDistributeAcrossShards()
    {
        // Arrange
        using var scope = _serviceProvider.CreateScope();
        var repo = ResolveRepository(scope);

        // Act
        var shardIds = Enumerable.Range(0, 100)
            .Select(i => new ShardedTestEntity { Id = $"dist-{i}", ShardKey = $"unique-key-{i}", Name = $"Entity {i}" })
            .Select(entity => repo.GetShardIdForEntity(entity).ShouldBeSuccess())
            .ToHashSet();

        // Assert
        shardIds.Count.ShouldBeGreaterThan(1, "100 unique keys should distribute across multiple shards");
    }

    [Fact(Skip = Reason)]
    public async Task AddAndRetrieve_AcrossMultipleShards_ShouldWork()
    {
        // Arrange
        using var scope = _serviceProvider.CreateScope();
        var repo = ResolveRepository(scope);

        var entities = Enumerable.Range(0, 15).Select(i => new ShardedTestEntity
        {
            Id = Guid.NewGuid().ToString(),
            ShardKey = $"customer-{i}",
            Name = $"Cross-Shard Entity {i}",
            Value = $"value-{i}"
        }).ToList();

        // Act: add all entities
        foreach (var entity in entities)
        {
            (await repo.AddAsync(entity)).ShouldBeSuccess();
        }

        // Assert: retrieve each from its shard
        foreach (var entity in entities)
        {
            var retrieved = (await repo.GetByIdAsync(entity.Id, entity.ShardKey)).ShouldBeSuccess();
            retrieved.Name.ShouldBe(entity.Name);
        }
    }

    private static IFunctionalShardedRepository<ShardedTestEntity, string> ResolveRepository(IServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<IFunctionalShardedRepository<ShardedTestEntity, string>>();
}
