using Encina.DomainModeling;
using Encina.EntityFrameworkCore.Sharding;
using Encina.Sharding;
using Encina.TestInfrastructure.Fixtures.Sharding;

using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using Xunit;

namespace Encina.IntegrationTests.Sharding.EFCore.MySQL;

/// <summary>
/// Integration tests for sharded repository CRUD operations using EF Core with MySQL.
/// Skipped until Pomelo supports the EF Core version in use (#2086).
/// </summary>
[Collection("Sharding-EFCore-MySQL")]
[Trait("Category", "Integration")]
[Trait("Database", "MySQL")]
public sealed class ShardedRepositoryCrudTests : IAsyncLifetime
{
    private const string Reason = ShardingEFCoreMySqlCollection.SkipReason;

    private readonly ShardedMySqlFixture _fixture;
    private ServiceProvider _serviceProvider = null!;

    public ShardedRepositoryCrudTests(ShardedMySqlFixture fixture)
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
    public async Task AddAsync_ShouldPersistEntityToCorrectShard()
    {
        // Arrange
        using var scope = _serviceProvider.CreateScope();
        var repo = ResolveRepository(scope);
        var entity = CreateEntity("customer-1", "Test Entity 1", "some-value");

        // Act
        var result = await repo.AddAsync(entity);

        // Assert
        result.ShouldBeSuccess();
        var stored = (await repo.GetByIdAsync(entity.Id, entity.ShardKey)).ShouldBeSuccess();
        stored.Name.ShouldBe("Test Entity 1");
    }

    [Fact(Skip = Reason)]
    public async Task GetByIdAsync_AfterAdd_ShouldReturnEntity()
    {
        // Arrange
        using var scope = _serviceProvider.CreateScope();
        var repo = ResolveRepository(scope);
        var entity = CreateEntity("customer-2", "Test Entity 2", "another-value");
        (await repo.AddAsync(entity)).ShouldBeSuccess();

        // Act
        var result = await repo.GetByIdAsync(entity.Id, entity.ShardKey);

        // Assert
        var retrieved = result.ShouldBeSuccess();
        retrieved.Id.ShouldBe(entity.Id);
        retrieved.Name.ShouldBe(entity.Name);
        retrieved.Value.ShouldBe(entity.Value);
    }

    [Fact(Skip = Reason)]
    public async Task UpdateAsync_ShouldModifyExistingEntity()
    {
        // Arrange
        using var scope = _serviceProvider.CreateScope();
        var repo = ResolveRepository(scope);
        var entity = CreateEntity("customer-3", "Original Name", "original-value");
        (await repo.AddAsync(entity)).ShouldBeSuccess();

        // Act
        entity.Name = "Updated Name";
        entity.Value = "updated-value";
        var updateResult = await repo.UpdateAsync(entity);

        // Assert
        updateResult.ShouldBeSuccess();
        var retrieved = (await repo.GetByIdAsync(entity.Id, entity.ShardKey)).ShouldBeSuccess();
        retrieved.Name.ShouldBe("Updated Name");
        retrieved.Value.ShouldBe("updated-value");
    }

    [Fact(Skip = Reason)]
    public async Task DeleteAsync_ShouldRemoveEntity()
    {
        // Arrange
        using var scope = _serviceProvider.CreateScope();
        var repo = ResolveRepository(scope);
        var entity = CreateEntity("customer-4", "To Be Deleted", "delete-me");
        (await repo.AddAsync(entity)).ShouldBeSuccess();

        // Act
        var deleteResult = await repo.DeleteAsync(entity.Id, entity.ShardKey);

        // Assert
        deleteResult.ShouldBeSuccess();
        var getResult = await repo.GetByIdAsync(entity.Id, entity.ShardKey);
        getResult.ShouldBeErrorWithCode(RepositoryErrors.NotFoundErrorCode);
    }

    [Fact(Skip = Reason)]
    public async Task GetByIdAsync_NonExistentEntity_ShouldReturnLeft()
    {
        // Arrange
        using var scope = _serviceProvider.CreateScope();
        var repo = ResolveRepository(scope);

        // Act
        var result = await repo.GetByIdAsync("non-existent-id", "some-key");

        // Assert
        result.ShouldBeErrorWithCode(RepositoryErrors.NotFoundErrorCode);
    }

    [Fact(Skip = Reason)]
    public void GetShardIdForEntity_ShouldReturnValidShardId()
    {
        // Arrange
        using var scope = _serviceProvider.CreateScope();
        var repo = ResolveRepository(scope);
        var entity = CreateEntity("customer-5", "Test", null);

        // Act
        var result = repo.GetShardIdForEntity(entity);

        // Assert
        result.ShouldBeSuccess().ShouldBeOneOf("shard-1", "shard-2", "shard-3");
    }

    [Fact(Skip = Reason)]
    public void GetShardIdForEntity_SameKeyAlwaysGoesToSameShard()
    {
        // Arrange
        using var scope = _serviceProvider.CreateScope();
        var repo = ResolveRepository(scope);

        // Act
        var shard1 = repo.GetShardIdForEntity(CreateEntity("consistent-key", "Entity 1", null));
        var shard2 = repo.GetShardIdForEntity(CreateEntity("consistent-key", "Entity 2", null));

        // Assert
        shard1.ShouldBeSuccess().ShouldBe(shard2.ShouldBeSuccess(), "Same shard key should route to same shard");
    }

    private static IFunctionalShardedRepository<ShardedTestEntity, string> ResolveRepository(IServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<IFunctionalShardedRepository<ShardedTestEntity, string>>();

    private static ShardedTestEntity CreateEntity(string shardKey, string name, string? value) => new()
    {
        Id = Guid.NewGuid().ToString(),
        ShardKey = shardKey,
        Name = name,
        Value = value
    };
}
