using System.Data;
using Encina.ADO.PostgreSQL.Repository;
using Encina.ADO.PostgreSQL.Tenancy;
using Encina.ADO.PostgreSQL.UnitOfWork;
using Encina.DomainModeling;
using Encina.IntegrationTests.ADO.PostgreSQL.Tenancy;
using Encina.Messaging.Transactions;
using Encina.TestInfrastructure.Fixtures;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Shouldly;
using Xunit;

namespace Encina.IntegrationTests.ADO.PostgreSQL.Repository;

/// <summary>
/// A duplicate key raised by a real PostgreSQL server (SQLSTATE 23505) reaches the caller of the plain,
/// tenant-aware and unit-of-work repositories as <c>Repository.AlreadyExists</c>, and another constraint
/// violation does not (#4806).
/// </summary>
[Trait("Category", "Integration")]
[Trait("Database", "PostgreSQL")]
[Collection("ADO-PostgreSQL")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA1001:Types that own disposable fields should be disposable", Justification = "Disposal handled by IAsyncLifetime.DisposeAsync")]
public sealed class RepositoryUniqueViolationADOIntegrationTests : IAsyncLifetime
{
    private const string AlreadyExistsCode = "Repository.AlreadyExists";
    private const string PersistenceErrorCode = "Repository.PersistenceError";

    private readonly PostgreSqlFixture _fixture;
    private IDbConnection _connection = null!;
    private ServiceProvider _services = null!;
    private UnitOfWorkADO _unitOfWork = null!;
    private IEntityMapping<UniqueItem, Guid> _mapping = null!;
    private ITenantEntityMapping<UniqueItem, Guid> _tenantMapping = null!;

    public RepositoryUniqueViolationADOIntegrationTests(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    public enum Target
    {
        Repository,
        TenantAware,
        UnitOfWork,
    }

    public static TheoryData<Target> Targets => new() { Target.Repository, Target.TenantAware, Target.UnitOfWork };

    public async ValueTask InitializeAsync()
    {
        await _fixture.ClearAllDataAsync();
        _connection = _fixture.CreateConnection();
        await ExecuteAsync(
            """
            DROP TABLE IF EXISTS unique_violation_items;
            CREATE TABLE unique_violation_items (
                id UUID PRIMARY KEY,
                tenantid TEXT NULL,
                quantity INTEGER NOT NULL CHECK (quantity >= 0)
            );
            """);

        _mapping = new EntityMappingBuilder<UniqueItem, Guid>()
            .ToTable("unique_violation_items")
            .HasId(e => e.Id, "id")
            .MapProperty(e => e.Quantity, "quantity")
            .Build()
            .ShouldBeSuccess();
        _tenantMapping = new TenantEntityMappingBuilder<UniqueItem, Guid>()
            .ToTable("unique_violation_items")
            .HasId(e => e.Id, "id")
            .HasTenantId(e => e.TenantId, "tenantid")
            .MapProperty(e => e.Quantity, "quantity")
            .Build()
            .ShouldBeSuccess();
        _services = new ServiceCollection().AddSingleton(_mapping).BuildServiceProvider();
        _unitOfWork = new UnitOfWorkADO(
            new DbTransactionAccessor(_connection, NullLogger<DbTransactionAccessor>.Instance), _services);
    }

    public async ValueTask DisposeAsync()
    {
        await _unitOfWork.DisposeAsync();
        await _services.DisposeAsync();
        await ExecuteAsync("DROP TABLE IF EXISTS unique_violation_items;");
        _connection.Dispose();
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var command = new NpgsqlCommand(sql, (NpgsqlConnection)_connection);
        await command.ExecuteNonQueryAsync();
    }

    private IFunctionalRepository<UniqueItem, Guid> CreateRepository(Target target) => target switch
    {
        Target.UnitOfWork => _unitOfWork.Repository<UniqueItem, Guid>(),
        Target.TenantAware => new TenantAwareFunctionalRepositoryADO<UniqueItem, Guid>(
            _connection, _tenantMapping, new TestTenantProvider("tenant-001"), new ADOTenancyOptions()),
        _ => new FunctionalRepositoryADO<UniqueItem, Guid>(_connection, _mapping),
    };

    private static string CodeOf<T>(Either<EncinaError, T> result) =>
        result.Match(Right: _ => "none", Left: error => error.GetCode().IfNone(string.Empty));

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddAsync_DuplicateKey_ReturnsAlreadyExists(Target target)
    {
        // Arrange
        var repository = CreateRepository(target);
        var id = Guid.NewGuid();
        CodeOf(await repository.AddAsync(new UniqueItem { Id = id, Quantity = 1 })).ShouldBe("none");

        // Act
        var result = await repository.AddAsync(new UniqueItem { Id = id, Quantity = 2 });

        // Assert
        CodeOf(result).ShouldBe(AlreadyExistsCode);
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddRangeAsync_DuplicateKey_ReturnsAlreadyExists(Target target)
    {
        // Arrange
        var repository = CreateRepository(target);
        var id = Guid.NewGuid();

        // Act
        var result = await repository.AddRangeAsync(
            [new UniqueItem { Id = id, Quantity = 1 }, new UniqueItem { Id = id, Quantity = 2 }]);

        // Assert
        CodeOf(result).ShouldBe(AlreadyExistsCode);
    }

    [Theory]
    [MemberData(nameof(Targets))]
    public async Task AddAsync_CheckConstraintViolation_ReturnsPersistenceError(Target target)
    {
        // Act
        var result = await CreateRepository(target).AddAsync(new UniqueItem { Id = Guid.NewGuid(), Quantity = -1 });

        // Assert
        CodeOf(result).ShouldBe(PersistenceErrorCode);
    }

    public sealed class UniqueItem
    {
        public Guid Id { get; set; }

        public string TenantId { get; set; } = string.Empty;

        public int Quantity { get; set; }
    }
}
