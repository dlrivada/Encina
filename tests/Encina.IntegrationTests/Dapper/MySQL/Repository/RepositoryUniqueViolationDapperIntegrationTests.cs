using System.Data;
using Encina.Dapper.MySQL.Repository;
using Encina.Dapper.MySQL.Tenancy;
using Encina.Dapper.MySQL.UnitOfWork;
using Encina.DomainModeling;
using Encina.IntegrationTests.Dapper.MySQL.Tenancy;
using Encina.Messaging.Transactions;
using Encina.Tenancy;
using Encina.TestInfrastructure.Fixtures;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MySqlConnector;
using Shouldly;

namespace Encina.IntegrationTests.Dapper.MySQL.Repository;

/// <summary>
/// A duplicate key raised by a real MySQL server (error 1062) reaches the caller of the plain, tenant-aware and
/// unit-of-work Dapper repositories as <c>Repository.AlreadyExists</c>, and another constraint violation does not (#4808).
/// </summary>
[Collection("Dapper-MySQL")]
[Trait("Category", "Integration")]
[Trait("Database", "MySQL")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA1001:Types that own disposable fields should be disposable", Justification = "Disposal handled by IAsyncLifetime.DisposeAsync")]
public sealed class RepositoryUniqueViolationDapperIntegrationTests : IAsyncLifetime
{
    private const string AlreadyExistsCode = "Repository.AlreadyExists";
    private const string PersistenceErrorCode = "Repository.PersistenceError";

    private readonly MySqlFixture _fixture;
    private IDbConnection _connection = null!;
    private ServiceProvider _services = null!;
    private UnitOfWorkDapper _unitOfWork = null!;
    private IEntityMapping<UniqueItem, Guid> _mapping = null!;
    private ITenantEntityMapping<UniqueItem, Guid> _tenantMapping = null!;

    public RepositoryUniqueViolationDapperIntegrationTests(MySqlFixture fixture)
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
                id CHAR(36) PRIMARY KEY,
                tenantid VARCHAR(64) NULL,
                quantity INT NOT NULL,
                CONSTRAINT ck_unique_violation_items_quantity CHECK (quantity >= 0)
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
        _unitOfWork = new UnitOfWorkDapper(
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
        await using var command = new MySqlCommand(sql, (MySqlConnection)_connection);
        await command.ExecuteNonQueryAsync();
    }

    private IFunctionalRepository<UniqueItem, Guid> CreateRepository(Target target) => target switch
    {
        Target.UnitOfWork => _unitOfWork.Repository<UniqueItem, Guid>(),
        Target.TenantAware => new TenantAwareFunctionalRepositoryDapper<UniqueItem, Guid>(
            _connection, _tenantMapping, new TestTenantProvider("tenant-001"), new DapperTenancyOptions()),
        _ => new FunctionalRepositoryDapper<UniqueItem, Guid>(_connection, _mapping),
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

    public sealed class UniqueItem : ITenantEntity
    {
        public Guid Id { get; set; }

        public string TenantId { get; set; } = string.Empty;

        public int Quantity { get; set; }
    }
}
