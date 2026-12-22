using System.Data;
using Encina.Dapper.MySQL.Repository;
using Encina.Dapper.MySQL.Tenancy;
using Encina.Dapper.MySQL.UnitOfWork;
using Encina.DomainModeling;
using Encina.Messaging.Transactions;
using Encina.Tenancy;
using Encina.Testing.Shouldly;
using Encina.UnitTests.Dapper.MySQL.Tenancy;
using LanguageExt;
using MySqlConnector;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Encina.UnitTests.Dapper.MySQL.Repository;

/// <summary>
/// Regression tests for #4808: the MySQL Dapper repositories report <c>Repository.AlreadyExists</c> only for a real
/// duplicate-key error (<see cref="MySqlException.Number"/> 1062), never because of text in an exception message.
/// </summary>
[Trait("Category", "Unit")]
public sealed class MySqlDuplicateKeyMappingTests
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

    private static MySqlException DuplicateEntry(MySqlErrorCode code = MySqlErrorCode.DuplicateKeyEntry) =>
        MySqlExceptionFactory.Create(code);

    private static async Task<string> AddAsync(Target target, Exception failure, bool range = false)
    {
        var connection = new ThrowingMySqlDbConnection(failure);
        Either<EncinaError, object> result;

        switch (target)
        {
            case Target.TenantAware:
                var tenantMapping = new TenantEntityMappingBuilder<DapperMySQLTenantTestOrder, Guid>()
                    .ToTable("Orders")
                    .HasId(o => o.Id)
                    .HasTenantId(o => o.TenantId)
                    .MapProperty(o => o.CustomerId)
                    .MapProperty(o => o.Total)
                    .Build()
                    .ShouldBeSuccess();
                var tenantProvider = Substitute.For<ITenantProvider>();
                tenantProvider.GetCurrentTenantId().Returns("tenant-1");
                var tenantRepository = new TenantAwareFunctionalRepositoryDapper<DapperMySQLTenantTestOrder, Guid>(
                    connection, tenantMapping, tenantProvider, new DapperTenancyOptions());
                var order = new DapperMySQLTenantTestOrder { Id = Guid.NewGuid() };
                result = range
                    ? (await tenantRepository.AddRangeAsync([order])).Map(o => (object)o)
                    : (await tenantRepository.AddAsync(order)).Map(o => (object)o);
                break;

            case Target.UnitOfWork:
                var accessor = Substitute.For<IDbTransactionAccessor>();
                accessor.Current.Returns((IDbTransaction?)null);
                var unitOfWork = new UnitOfWorkDapper(accessor, Substitute.For<IServiceProvider>());
                var uowRepository = new UnitOfWorkRepositoryDapper<TestEntityDapperMySQL, Guid>(
                    connection, BuildMapping(), unitOfWork);
                var uowEntity = new TestEntityDapperMySQL { Id = Guid.NewGuid() };
                result = range
                    ? (await uowRepository.AddRangeAsync([uowEntity])).Map(o => (object)o)
                    : (await uowRepository.AddAsync(uowEntity)).Map(o => (object)o);
                break;

            default:
                var repository = new FunctionalRepositoryDapper<TestEntityDapperMySQL, Guid>(connection, BuildMapping());
                var entity = new TestEntityDapperMySQL { Id = Guid.NewGuid() };
                result = range
                    ? (await repository.AddRangeAsync([entity])).Map(o => (object)o)
                    : (await repository.AddAsync(entity)).Map(o => (object)o);
                break;
        }

        result.IsLeft.ShouldBeTrue();
        return ((EncinaError)result).GetCode().IfNone(string.Empty);
    }

    private static IEntityMapping<TestEntityDapperMySQL, Guid> BuildMapping() =>
        new EntityMappingBuilder<TestEntityDapperMySQL, Guid>()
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
    public async Task AddAsync_UnrelatedFailureWhoseMessageContains1062_ReturnsPersistenceError(Target target)
    {
        var failure = new InvalidOperationException("Unable to connect to host db:1062 (timeout)");

        (await AddAsync(target, failure)).ShouldBe(PersistenceErrorCode);
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddRangeAsync_UnrelatedFailureWhoseMessageContains1062_ReturnsPersistenceError(Target target)
    {
        var failure = new InvalidOperationException("Unable to connect to host db:1062 (timeout)");

        (await AddAsync(target, failure, range: true)).ShouldBe(PersistenceErrorCode);
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddAsync_MySqlDuplicateKey_ReturnsAlreadyExists(Target target)
    {
        (await AddAsync(target, DuplicateEntry())).ShouldBe(AlreadyExistsCode);
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddRangeAsync_MySqlDuplicateKey_ReturnsAlreadyExists(Target target)
    {
        (await AddAsync(target, DuplicateEntry(), range: true)).ShouldBe(AlreadyExistsCode);
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddAsync_WrappedMySqlDuplicateKey_ReturnsAlreadyExists(Target target)
    {
        var failure = new InvalidOperationException("insert failed", DuplicateEntry());

        (await AddAsync(target, failure)).ShouldBe(AlreadyExistsCode);
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddAsync_MySqlExceptionWithOtherNumber_ReturnsPersistenceError(Target target)
    {
        (await AddAsync(target, DuplicateEntry(MySqlErrorCode.NoReferencedRow2))).ShouldBe(PersistenceErrorCode);
    }

    [Fact]
    public void IsUniqueViolation_DirectDuplicateKey_ReturnsTrue()
    {
        MySqlUniqueViolation.IsUniqueViolation(DuplicateEntry()).ShouldBeTrue();
    }

    [Fact]
    public void IsUniqueViolation_NestedAggregateWithDuplicateKey_ReturnsTrue()
    {
        var failure = new AggregateException(
            new InvalidOperationException("first"),
            new AggregateException(new InvalidOperationException("inner", DuplicateEntry())));

        MySqlUniqueViolation.IsUniqueViolation(failure).ShouldBeTrue();
    }

    [Fact]
    public void IsUniqueViolation_OtherErrorCode_ReturnsFalse()
    {
        MySqlUniqueViolation.IsUniqueViolation(DuplicateEntry(MySqlErrorCode.NoReferencedRow2)).ShouldBeFalse();
    }

    [Fact]
    public void IsUniqueViolation_MessageOnly_ReturnsFalse()
    {
        MySqlUniqueViolation.IsUniqueViolation(new InvalidOperationException("Duplicate entry 'x' 1062")).ShouldBeFalse();
    }
}
