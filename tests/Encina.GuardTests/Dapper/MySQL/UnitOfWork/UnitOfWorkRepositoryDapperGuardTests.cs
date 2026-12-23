using System.Data;
using Encina.Dapper.MySQL.Repository;
using Encina.Dapper.MySQL.UnitOfWork;
using Encina.EntityFrameworkCore.BulkOperations;
using Encina.Messaging.Transactions;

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
