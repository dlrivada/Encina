using System.Data;
using Encina.ADO.SqlServer.Repository;

namespace Encina.GuardTests.ADO.SqlServer.Repository;

/// <summary>
/// Guard tests for FunctionalRepositoryADO to verify null parameter handling.
/// </summary>
[Trait("Category", "Guard")]
public sealed class FunctionalRepositoryADOGuardTests
{
    [Fact]
    public void Constructor_NullConnection_ThrowsArgumentNullException()
    {
        // Arrange
        IDbConnection connection = null!;
        var mapping = CreateTestMapping();

        // Act & Assert
        var ex = Should.Throw<ArgumentNullException>(() =>
            new FunctionalRepositoryADO<FunctionalRepositoryGuardTestEntity, Guid>(connection, mapping));
        ex.ParamName.ShouldBe("connection");
    }

    [Fact]
    public void Constructor_NullMapping_ThrowsArgumentNullException()
    {
        // Arrange
        var connection = Substitute.For<IDbConnection>();
        IEntityMapping<FunctionalRepositoryGuardTestEntity, Guid> mapping = null!;

        // Act & Assert
        var ex = Should.Throw<ArgumentNullException>(() =>
            new FunctionalRepositoryADO<FunctionalRepositoryGuardTestEntity, Guid>(connection, mapping));
        ex.ParamName.ShouldBe("mapping");
    }

    [Fact]
    public async Task UpdateAsync_NullEntity_ThrowsArgumentNullException()
    {
        var repository = new FunctionalRepositoryADO<FunctionalRepositoryGuardTestEntity, Guid>(
            Substitute.For<IDbConnection>(), CreateTestMapping());

        var ex = await Should.ThrowAsync<ArgumentNullException>(() => repository.UpdateAsync(null!));
        ex.ParamName.ShouldBe("entity");
    }

    [Fact]
    public async Task UpdateRangeAsync_NullEntities_ThrowsArgumentNullException()
    {
        var repository = new FunctionalRepositoryADO<FunctionalRepositoryGuardTestEntity, Guid>(
            Substitute.For<IDbConnection>(), CreateTestMapping());

        var ex = await Should.ThrowAsync<ArgumentNullException>(() => repository.UpdateRangeAsync(null!));
        ex.ParamName.ShouldBe("entities");
    }

    private static IEntityMapping<FunctionalRepositoryGuardTestEntity, Guid> CreateTestMapping()
    {
        return new EntityMappingBuilder<FunctionalRepositoryGuardTestEntity, Guid>()
            .ToTable("TestEntities")
            .HasId(e => e.Id)
            .MapProperty(e => e.Name)
            .Build()
            .ShouldBeSuccess();
    }
}

/// <summary>
/// Test entity for functional repository guard tests.
/// </summary>
public sealed class FunctionalRepositoryGuardTestEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
