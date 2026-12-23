using System.Data;
using Encina.ADO.PostgreSQL.Repository;
using Encina.ADO.PostgreSQL.UnitOfWork;
using Encina.DomainModeling;
using Encina.GuardTests.ADO.PostgreSQL.Repository;
using Encina.Messaging.Transactions;

namespace Encina.GuardTests.ADO.PostgreSQL.UnitOfWork;

/// <summary>
/// Guard tests for <see cref="UnitOfWorkRepositoryADO{TEntity, TId}"/>: every checked argument of the
/// constructor and of the public methods.
/// </summary>
[Trait("Category", "Guard")]
public sealed class UnitOfWorkRepositoryADOGuardTests
{
    private static IEntityMapping<FunctionalRepositoryGuardTestEntity, Guid> CreateMapping() =>
        new EntityMappingBuilder<FunctionalRepositoryGuardTestEntity, Guid>()
            .ToTable("TestEntities")
            .HasId(e => e.Id)
            .MapProperty(e => e.Name)
            .Build()
            .ShouldBeSuccess();

    private static UnitOfWorkADO CreateUnitOfWork() =>
        new(Substitute.For<IDbTransactionAccessor>(), Substitute.For<IServiceProvider>());

    private static UnitOfWorkRepositoryADO<FunctionalRepositoryGuardTestEntity, Guid> CreateRepository() =>
        new(Substitute.For<IDbConnection>(), CreateMapping(), CreateUnitOfWork());

    [Fact]
    public void Constructor_NullConnection_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new UnitOfWorkRepositoryADO<FunctionalRepositoryGuardTestEntity, Guid>(
                null!, CreateMapping(), CreateUnitOfWork()));
        ex.ParamName.ShouldBe("connection");
    }

    [Fact]
    public void Constructor_NullMapping_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new UnitOfWorkRepositoryADO<FunctionalRepositoryGuardTestEntity, Guid>(
                Substitute.For<IDbConnection>(), null!, CreateUnitOfWork()));
        ex.ParamName.ShouldBe("mapping");
    }

    [Fact]
    public void Constructor_NullUnitOfWork_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new UnitOfWorkRepositoryADO<FunctionalRepositoryGuardTestEntity, Guid>(
                Substitute.For<IDbConnection>(), CreateMapping(), null!));
        ex.ParamName.ShouldBe("unitOfWork");
    }

    [Fact]
    public async Task ListAsync_NullSpecification_ThrowsArgumentNullException()
    {
        var repository = CreateRepository();
        Specification<FunctionalRepositoryGuardTestEntity> specification = null!;

        var ex = await Should.ThrowAsync<ArgumentNullException>(() => repository.ListAsync(specification));
        ex.ParamName.ShouldBe("specification");
    }

    [Fact]
    public async Task FirstOrDefaultAsync_NullSpecification_ThrowsArgumentNullException()
    {
        var repository = CreateRepository();

        var ex = await Should.ThrowAsync<ArgumentNullException>(() => repository.FirstOrDefaultAsync(null!));
        ex.ParamName.ShouldBe("specification");
    }

    [Fact]
    public async Task CountAsync_NullSpecification_ThrowsArgumentNullException()
    {
        var repository = CreateRepository();
        Specification<FunctionalRepositoryGuardTestEntity> specification = null!;

        var ex = await Should.ThrowAsync<ArgumentNullException>(() => repository.CountAsync(specification));
        ex.ParamName.ShouldBe("specification");
    }

    [Fact]
    public async Task AnyAsync_NullSpecification_ThrowsArgumentNullException()
    {
        var repository = CreateRepository();
        Specification<FunctionalRepositoryGuardTestEntity> specification = null!;

        var ex = await Should.ThrowAsync<ArgumentNullException>(() => repository.AnyAsync(specification));
        ex.ParamName.ShouldBe("specification");
    }

    [Fact]
    public async Task GetPagedAsync_NullPagination_ThrowsArgumentNullException()
    {
        var repository = CreateRepository();

        var ex = await Should.ThrowAsync<ArgumentNullException>(() => repository.GetPagedAsync((PaginationOptions)null!));
        ex.ParamName.ShouldBe("pagination");
    }

    [Fact]
    public async Task GetPagedAsync_SpecificationOverload_NullSpecification_ThrowsArgumentNullException()
    {
        var repository = CreateRepository();
        Specification<FunctionalRepositoryGuardTestEntity> specification = null!;

        var ex = await Should.ThrowAsync<ArgumentNullException>(() =>
            repository.GetPagedAsync(specification, new PaginationOptions(1, 10)));
        ex.ParamName.ShouldBe("specification");
    }

    [Fact]
    public async Task GetPagedAsync_SpecificationOverload_NullPagination_ThrowsArgumentNullException()
    {
        var repository = CreateRepository();
        Specification<FunctionalRepositoryGuardTestEntity> specification =
            Substitute.For<Specification<FunctionalRepositoryGuardTestEntity>>();

        var ex = await Should.ThrowAsync<ArgumentNullException>(() =>
            repository.GetPagedAsync(specification, null!));
        ex.ParamName.ShouldBe("pagination");
    }

    [Fact]
    public async Task GetPagedAsync_PagedSpecification_Null_ThrowsArgumentNullException()
    {
        var repository = CreateRepository();

        var ex = await Should.ThrowAsync<ArgumentNullException>(() =>
            repository.GetPagedAsync((IPagedSpecification<FunctionalRepositoryGuardTestEntity>)null!));
        ex.ParamName.ShouldBe("specification");
    }

    [Fact]
    public async Task AddAsync_NullEntity_ThrowsArgumentNullException()
    {
        var repository = CreateRepository();

        var ex = await Should.ThrowAsync<ArgumentNullException>(() => repository.AddAsync(null!));
        ex.ParamName.ShouldBe("entity");
    }

    [Fact]
    public async Task UpdateAsync_NullEntity_ThrowsArgumentNullException()
    {
        var repository = CreateRepository();

        var ex = await Should.ThrowAsync<ArgumentNullException>(() => repository.UpdateAsync(null!));
        ex.ParamName.ShouldBe("entity");
    }

    [Fact]
    public async Task DeleteAsync_NullEntity_ThrowsArgumentNullException()
    {
        var repository = CreateRepository();

        var ex = await Should.ThrowAsync<ArgumentNullException>(() =>
            repository.DeleteAsync((FunctionalRepositoryGuardTestEntity)null!));
        ex.ParamName.ShouldBe("entity");
    }

    [Fact]
    public async Task AddRangeAsync_NullEntities_ThrowsArgumentNullException()
    {
        var repository = CreateRepository();

        var ex = await Should.ThrowAsync<ArgumentNullException>(() => repository.AddRangeAsync(null!));
        ex.ParamName.ShouldBe("entities");
    }

    [Fact]
    public async Task UpdateRangeAsync_NullEntities_ThrowsArgumentNullException()
    {
        var repository = CreateRepository();

        var ex = await Should.ThrowAsync<ArgumentNullException>(() => repository.UpdateRangeAsync(null!));
        ex.ParamName.ShouldBe("entities");
    }

    [Fact]
    public async Task DeleteRangeAsync_NullSpecification_ThrowsArgumentNullException()
    {
        var repository = CreateRepository();

        var ex = await Should.ThrowAsync<ArgumentNullException>(() => repository.DeleteRangeAsync(null!));
        ex.ParamName.ShouldBe("specification");
    }

    [Fact]
    public async Task UpdateImmutableAsync_NullModified_ThrowsArgumentNullException()
    {
        var repository = CreateRepository();

        var ex = await Should.ThrowAsync<ArgumentNullException>(() => repository.UpdateImmutableAsync(null!));
        ex.ParamName.ShouldBe("modified");
    }
}
