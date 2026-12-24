using System.Data;
using Encina.Dapper.MySQL.Repository;
using Encina.Dapper.MySQL.Tenancy;
using Encina.Dapper.MySQL.UnitOfWork;
using Encina.DomainModeling;
using Encina.EntityFrameworkCore.BulkOperations;
using Encina.Messaging.Transactions;
using Encina.Tenancy;

namespace Encina.GuardTests.Dapper.MySQL.UnitOfWork;

/// <summary>
/// Guard tests for the constructor of <see cref="UnitOfWorkRepositoryDapper{TEntity, TId}"/>.
/// </summary>
[Trait("Category", "Guard")]
public sealed class UnitOfWorkRepositoryDapperGuardTests
{
    private sealed class GuardEntity
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }

    private static IEntityMapping<GuardEntity, Guid> CreateMapping() =>
        new EntityMappingBuilder<GuardEntity, Guid>()
            .ToTable("TestEntities")
            .HasId(e => e.Id)
            .MapProperty(e => e.Name)
            .Build()
            .ShouldBeSuccess();

    private static UnitOfWorkDapper CreateUnitOfWork() =>
        new(Substitute.For<IDbTransactionAccessor>(), Substitute.For<IServiceProvider>());

    [Fact]
    public void Constructor_NullConnection_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new UnitOfWorkRepositoryDapper<GuardEntity, Guid>(null!, CreateMapping(), CreateUnitOfWork()));
        ex.ParamName.ShouldBe("connection");
    }

    [Fact]
    public void Constructor_NullMapping_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new UnitOfWorkRepositoryDapper<GuardEntity, Guid>(
                Substitute.For<IDbConnection>(), null!, CreateUnitOfWork()));
        ex.ParamName.ShouldBe("mapping");
    }

    [Fact]
    public void Constructor_NullUnitOfWork_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new UnitOfWorkRepositoryDapper<GuardEntity, Guid>(
                Substitute.For<IDbConnection>(), CreateMapping(), null!));
        ex.ParamName.ShouldBe("unitOfWork");
    }

    [Theory]
    [MemberData(nameof(RepositoryGuardTargets.Targets), MemberType = typeof(RepositoryGuardTargets))]
    public async Task AddAsync_NullEntity_ThrowsArgumentNullException(RepositoryGuardTarget target)
    {
        var repository = RepositoryGuardTargets.Create(target);

        var ex = await Should.ThrowAsync<ArgumentNullException>(() => repository.AddAsync(null!));
        ex.ParamName.ShouldBe("entity");
    }

    [Theory]
    [MemberData(nameof(RepositoryGuardTargets.Targets), MemberType = typeof(RepositoryGuardTargets))]
    public async Task AddRangeAsync_NullEntities_ThrowsArgumentNullException(RepositoryGuardTarget target)
    {
        var repository = RepositoryGuardTargets.Create(target);

        var ex = await Should.ThrowAsync<ArgumentNullException>(() => repository.AddRangeAsync(null!));
        ex.ParamName.ShouldBe("entities");
    }
}

public enum RepositoryGuardTarget
{
    Repository,
    TenantAware,
    UnitOfWork,
}

internal sealed class GuardTenantEntity : ITenantEntity
{
    public Guid Id { get; set; }

    public string TenantId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
}

internal static class RepositoryGuardTargets
{
    public static TheoryData<RepositoryGuardTarget> Targets => new()
    {
        RepositoryGuardTarget.Repository,
        RepositoryGuardTarget.TenantAware,
        RepositoryGuardTarget.UnitOfWork,
    };

    public static IFunctionalRepository<GuardTenantEntity, Guid> Create(RepositoryGuardTarget target)
    {
        var connection = Substitute.For<IDbConnection>();
        switch (target)
        {
            case RepositoryGuardTarget.TenantAware:
                var tenantMapping = new TenantEntityMappingBuilder<GuardTenantEntity, Guid>()
                    .ToTable("TestEntities")
                    .HasId(e => e.Id)
                    .HasTenantId(e => e.TenantId)
                    .MapProperty(e => e.Name)
                    .Build()
                    .ShouldBeSuccess();
                return new TenantAwareFunctionalRepositoryDapper<GuardTenantEntity, Guid>(
                    connection, tenantMapping, Substitute.For<ITenantProvider>(), new DapperTenancyOptions());

            case RepositoryGuardTarget.UnitOfWork:
                return new UnitOfWorkRepositoryDapper<GuardTenantEntity, Guid>(connection, CreateMapping(), CreateUnitOfWork());

            default:
                return new FunctionalRepositoryDapper<GuardTenantEntity, Guid>(connection, CreateMapping());
        }
    }

    private static IEntityMapping<GuardTenantEntity, Guid> CreateMapping() =>
        new EntityMappingBuilder<GuardTenantEntity, Guid>()
            .ToTable("TestEntities")
            .HasId(e => e.Id)
            .MapProperty(e => e.Name)
            .Build()
            .ShouldBeSuccess();

    private static UnitOfWorkDapper CreateUnitOfWork() =>
        new(Substitute.For<IDbTransactionAccessor>(), Substitute.For<IServiceProvider>());
}

/// <summary>
/// Guard tests for <see cref="MySqlUniqueViolation"/>.
/// </summary>
[Trait("Category", "Guard")]
public sealed class MySqlUniqueViolationGuardTests
{
    [Fact]
    public void IsUniqueViolation_NullException_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() => MySqlUniqueViolation.IsUniqueViolation(null!));
        ex.ParamName.ShouldBe("exception");
    }
}

/// <summary>
/// Guard tests for the duplicate-key predicate of <c>BulkOperationsEFMySql</c>.
/// </summary>
[Trait("Category", "Guard")]
public sealed class BulkOperationsEFMySqlGuardTests
{
    private sealed class Row
    {
        public Guid Id { get; set; }
    }

    [Fact]
    public void Constructor_NullDbContext_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() => new BulkOperationsEFMySql<Row>(null!));
        ex.ParamName.ShouldBe("dbContext");
    }

    [Fact]
    public void IsDuplicateKeyException_NullException_ThrowsArgumentNullException()
    {
        var ex = Should.Throw<ArgumentNullException>(() => BulkOperationsEFMySql<Row>.IsDuplicateKeyException(null!));
        ex.ParamName.ShouldBe("ex");
    }
}
