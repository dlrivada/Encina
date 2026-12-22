using System.Data;
using Encina.ADO.PostgreSQL.Repository;
using Encina.ADO.PostgreSQL.Tenancy;
using Encina.ADO.PostgreSQL.UnitOfWork;
using Encina.DomainModeling;
using Encina.Messaging.Transactions;
using Encina.Tenancy;
using Encina.Testing.Shouldly;
using Encina.UnitTests.ADO.PostgreSQL.Tenancy;
using LanguageExt;
using Npgsql;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using Xunit;

namespace Encina.UnitTests.ADO.PostgreSQL.Repository;

/// <summary>
/// Regression tests for #4806: the PostgreSQL ADO repositories report <c>Repository.AlreadyExists</c> only for a
/// real unique violation (SQLSTATE 23505), never because of text in an exception message.
/// </summary>
[Trait("Category", "Unit")]
public sealed class PostgresUniqueViolationTests
{
    private const string AlreadyExistsCode = "Repository.AlreadyExists";
    private const string PersistenceErrorCode = "Repository.PersistenceError";

    public enum Target
    {
        Repository,
        TenantAware,
        UnitOfWork,
    }

    public static TheoryData<Target> Targets => new() { Target.Repository, Target.TenantAware, Target.UnitOfWork };

    private static PostgresException Violation(string sqlState = PostgresErrorCodes.UniqueViolation) =>
        new("duplicate key value violates unique constraint", "ERROR", "ERROR", sqlState);

    private static Task<string> AddAsync(Target target, Exception failure) => AddAsync(target, failure, range: false);

    private static async Task<string> AddAsync(Target target, Exception failure, bool range)
    {
        var command = Substitute.For<IDbCommand>();
        command.Parameters.Returns(Substitute.For<IDataParameterCollection>());
        command.CreateParameter().Returns(Substitute.For<IDbDataParameter>());
        command.ExecuteNonQuery().Throws(failure);

        var connection = Substitute.For<IDbConnection>();
        connection.State.Returns(ConnectionState.Open);
        connection.CreateCommand().Returns(command);

        Either<EncinaError, object> result;
        switch (target)
        {
            case Target.TenantAware:
                var tenantMapping = new TenantEntityMappingBuilder<PostgreSQLTenantTestOrder, Guid>()
                    .ToTable("Orders")
                    .HasId(o => o.Id)
                    .HasTenantId(o => o.TenantId)
                    .MapProperty(o => o.CustomerId)
                    .MapProperty(o => o.Total)
                    .Build()
                    .ShouldBeSuccess();
                var tenantProvider = Substitute.For<ITenantProvider>();
                tenantProvider.GetCurrentTenantId().Returns("tenant-1");
                var tenantRepository = new TenantAwareFunctionalRepositoryADO<PostgreSQLTenantTestOrder, Guid>(
                    connection, tenantMapping, tenantProvider, new ADOTenancyOptions());
                var order = new PostgreSQLTenantTestOrder { Id = Guid.NewGuid() };
                result = range
                    ? (await tenantRepository.AddRangeAsync([order])).Map(o => (object)o)
                    : (await tenantRepository.AddAsync(order)).Map(o => (object)o);
                break;

            case Target.UnitOfWork:
                var unitOfWork = new UnitOfWorkADO(
                    Substitute.For<IDbTransactionAccessor>(), Substitute.For<IServiceProvider>());
                var uowRepository = new UnitOfWorkRepositoryADO<TestEntityPgADO, Guid>(
                    connection, BuildMapping(), unitOfWork);
                var uowEntity = new TestEntityPgADO { Id = Guid.NewGuid() };
                result = range
                    ? (await uowRepository.AddRangeAsync([uowEntity])).Map(o => (object)o)
                    : (await uowRepository.AddAsync(uowEntity)).Map(o => (object)o);
                break;

            default:
                var repository = new FunctionalRepositoryADO<TestEntityPgADO, Guid>(connection, BuildMapping());
                var entity = new TestEntityPgADO { Id = Guid.NewGuid() };
                result = range
                    ? (await repository.AddRangeAsync([entity])).Map(o => (object)o)
                    : (await repository.AddAsync(entity)).Map(o => (object)o);
                break;
        }

        result.IsLeft.ShouldBeTrue();
        return ((EncinaError)result).GetCode().IfNone(string.Empty);
    }

    private static IEntityMapping<TestEntityPgADO, Guid> BuildMapping() =>
        new EntityMappingBuilder<TestEntityPgADO, Guid>()
            .ToTable("TestEntities")
            .HasId(e => e.Id)
            .MapProperty(e => e.Name, "Name")
            .MapProperty(e => e.Amount, "Amount")
            .MapProperty(e => e.IsActive, "IsActive")
            .MapProperty(e => e.CreatedAtUtc, "CreatedAtUtc")
            .Build()
            .ShouldBeSuccess();

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddAsync_NonPostgresExceptionWithUniqueViolationText_ReturnsPersistenceError(Target target)
    {
        var failure = new InvalidOperationException("23505 duplicate key value violates unique constraint");

        (await AddAsync(target, failure)).ShouldBe(PersistenceErrorCode);
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddAsync_PostgresUniqueViolation_ReturnsAlreadyExists(Target target)
    {
        (await AddAsync(target, Violation())).ShouldBe(AlreadyExistsCode);
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddAsync_WrappedPostgresUniqueViolation_ReturnsAlreadyExists(Target target)
    {
        var failure = new InvalidOperationException("insert failed", Violation());

        (await AddAsync(target, failure)).ShouldBe(AlreadyExistsCode);
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddAsync_UniqueViolationInSecondAggregateInner_ReturnsAlreadyExists(Target target)
    {
        var failure = new AggregateException(new InvalidOperationException("first"), Violation());

        (await AddAsync(target, failure)).ShouldBe(AlreadyExistsCode);
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddAsync_PostgresExceptionWithOtherSqlState_ReturnsPersistenceError(Target target)
    {
        (await AddAsync(target, Violation(PostgresErrorCodes.ForeignKeyViolation))).ShouldBe(PersistenceErrorCode);
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddRangeAsync_PostgresUniqueViolation_ReturnsAlreadyExists(Target target)
    {
        (await AddAsync(target, Violation(), range: true)).ShouldBe(AlreadyExistsCode);
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddRangeAsync_NonPostgresExceptionWithUniqueViolationText_ReturnsPersistenceError(Target target)
    {
        var failure = new InvalidOperationException("23505 duplicate key value violates unique constraint");

        (await AddAsync(target, failure, range: true)).ShouldBe(PersistenceErrorCode);
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddAsync_Cancelled_PropagatesCancellation(Target target)
    {
        await Should.ThrowAsync<OperationCanceledException>(() => AddAsync(target, new OperationCanceledException()));
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddRangeAsync_Cancelled_PropagatesCancellation(Target target)
    {
        await Should.ThrowAsync<OperationCanceledException>(
            () => AddAsync(target, new OperationCanceledException(), range: true));
    }

    [Fact]
    public void IsUniqueViolation_NullException_ThrowsArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(() => PostgresUniqueViolation.IsUniqueViolation(null!));
    }

    [Fact]
    public void IsUniqueViolation_NestedAggregateWithViolation_ReturnsTrue()
    {
        var failure = new AggregateException(
            new InvalidOperationException("first"),
            new AggregateException(new InvalidOperationException("inner", Violation())));

        PostgresUniqueViolation.IsUniqueViolation(failure).ShouldBeTrue();
    }

    [Fact]
    public void IsUniqueViolation_NoPostgresException_ReturnsFalse()
    {
        PostgresUniqueViolation.IsUniqueViolation(new InvalidOperationException("23505")).ShouldBeFalse();
    }
}
