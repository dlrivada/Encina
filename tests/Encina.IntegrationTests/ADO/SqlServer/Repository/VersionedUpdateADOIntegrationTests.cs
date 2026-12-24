using System.Data;
using Encina.ADO.SqlServer.Repository;
using Encina.ADO.SqlServer.Tenancy;
using Encina.ADO.SqlServer.UnitOfWork;
using Encina.DomainModeling;
using Encina.Messaging.Transactions;
using Encina.TestInfrastructure.Fixtures;
using LanguageExt;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using Xunit;

namespace Encina.IntegrationTests.ADO.SqlServer.Repository;

/// <summary>
/// Integration tests for optimistic concurrency of the ADO.NET SQL Server repositories: an update that does not
/// succeed must leave the entity's <see cref="IVersionedEntity.Version"/> as it was, so that repeating it returns
/// the conflict again instead of overwriting the other writer's change (#5659).
/// </summary>
[Trait("Category", "Integration")]
[Trait("Database", "SqlServer")]
[Collection("ADO-SqlServer")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA1001:Types that own disposable fields should be disposable", Justification = "Disposal handled by IAsyncLifetime.DisposeAsync")]
public class VersionedUpdateADOIntegrationTests : IAsyncLifetime
{
    private const string Tenant = "tenant-001";

    private readonly SqlServerFixture _fixture;
    private IDbConnection _connection = null!;
    private UnitOfWorkADO _unitOfWork = null!;

    public VersionedUpdateADOIntegrationTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public async ValueTask InitializeAsync()
    {
        await _fixture.ClearAllDataAsync();

        using var schemaConnection = (SqlConnection)_fixture.CreateConnection();
        await using (var command = new SqlCommand(
            """
            DROP TABLE IF EXISTS VersionedAdoItems;
            CREATE TABLE VersionedAdoItems (
                Id UNIQUEIDENTIFIER PRIMARY KEY,
                TenantId NVARCHAR(128) NOT NULL,
                Name NVARCHAR(200) NOT NULL,
                Version INT NOT NULL
            );
            """,
            schemaConnection))
        {
            await command.ExecuteNonQueryAsync();
        }

        _connection = _fixture.CreateConnection();

        var services = new ServiceCollection();
        services.AddSingleton(CreateMapping());
        _unitOfWork = new UnitOfWorkADO(
            new DbTransactionAccessor(_connection, NullLogger<DbTransactionAccessor>.Instance),
            services.BuildServiceProvider());
    }

    public async ValueTask DisposeAsync()
    {
        await _unitOfWork.DisposeAsync();
        _connection?.Dispose();
        await _fixture.ClearAllDataAsync();
    }

    public static TheoryData<string> Repositories => ["functional", "tenant", "unitofwork"];

    [Theory]
    [MemberData(nameof(Repositories))]
    public async Task UpdateAsync_RepeatedAfterConflict_ReturnsConflictAndKeepsTheOtherWritersChange(string kind)
    {
        var repository = await CreateRepositoryAsync(kind);
        var id = await InsertAsync(repository);
        var a = await LoadAsync(repository, id);
        var b = await LoadAsync(repository, id);

        b.Name = "b";
        (await repository.UpdateAsync(b)).IsRight.ShouldBeTrue();
        b.Version.ShouldBe(2);

        a.Name = "a";
        ShouldBeConflict(await repository.UpdateAsync(a));

        // Step 5 of the issue: the same call again, without reloading, must not overwrite b's change.
        ShouldBeConflict(await repository.UpdateAsync(a));
        a.Version.ShouldBe(1);

        var stored = await LoadAsync(repository, id);
        stored.Name.ShouldBe("b");
        stored.Version.ShouldBe(2);
    }

    [Theory]
    [MemberData(nameof(Repositories))]
    public async Task UpdateRangeAsync_RepeatedAfterConflict_KeepsTheOtherWritersChangeAndOnlyAppliedEntitiesAdvance(string kind)
    {
        var repository = await CreateRepositoryAsync(kind);
        var conflictedId = await InsertAsync(repository);
        var freshId = await InsertAsync(repository);
        var stale = await LoadAsync(repository, conflictedId);
        var fresh = await LoadAsync(repository, freshId);
        var other = await LoadAsync(repository, conflictedId);

        other.Name = "other";
        (await repository.UpdateAsync(other)).IsRight.ShouldBeTrue();

        stale.Name = "stale";
        fresh.Name = "fresh";
        ShouldBeConflict(await repository.UpdateRangeAsync([stale, fresh]));
        stale.Version.ShouldBe(1);
        fresh.Version.ShouldBe(2);

        ShouldBeConflict(await repository.UpdateRangeAsync([stale]));
        stale.Version.ShouldBe(1);

        (await LoadAsync(repository, conflictedId)).Name.ShouldBe("other");
        (await LoadAsync(repository, freshId)).Name.ShouldBe("fresh");
    }

    private static void ShouldBeConflict<T>(Either<EncinaError, T> result) =>
        result.Match(
            Right: _ => throw new ShouldAssertException("Expected a concurrency conflict but the update succeeded."),
            Left: error => error.GetCode().IfNone(string.Empty).ShouldBe(RepositoryErrors.ConcurrencyConflictErrorCode));

    private static async Task<Guid> InsertAsync(IFunctionalRepository<VersionedAdoItem, Guid> repository)
    {
        var item = new VersionedAdoItem { Id = Guid.NewGuid(), TenantId = Tenant, Name = "original", Version = 1 };
        (await repository.AddAsync(item)).IsRight.ShouldBeTrue();
        return item.Id;
    }

    private static async Task<VersionedAdoItem> LoadAsync(IFunctionalRepository<VersionedAdoItem, Guid> repository, Guid id) =>
        (await repository.GetByIdAsync(id)).Match(
            Right: item => item,
            Left: error => throw new ShouldAssertException($"Load failed: {error.GetCode()}"));

    // The unit of work cases run inside a transaction, so "applied" is checked inside it on a real database.
    private async Task<IFunctionalRepository<VersionedAdoItem, Guid>> CreateRepositoryAsync(string kind)
    {
        if (kind == "unitofwork")
        {
            (await _unitOfWork.BeginTransactionAsync()).IsRight.ShouldBeTrue();
        }

        return CreateRepository(kind);
    }

    private IFunctionalRepository<VersionedAdoItem, Guid> CreateRepository(string kind) => kind switch
    {
        "functional" => new FunctionalRepositoryADO<VersionedAdoItem, Guid>(_connection, CreateMapping()),
        "tenant" => new TenantAwareFunctionalRepositoryADO<VersionedAdoItem, Guid>(
            _connection,
            CreateTenantMapping(),
            new Tenancy.TestTenantProvider(Tenant),
            new ADOTenancyOptions()),
        _ => _unitOfWork.Repository<VersionedAdoItem, Guid>()
    };

    private static IEntityMapping<VersionedAdoItem, Guid> CreateMapping() =>
        new EntityMappingBuilder<VersionedAdoItem, Guid>()
            .ToTable("VersionedAdoItems")
            .HasId(e => e.Id)
            .MapProperty(e => e.TenantId, "TenantId")
            .MapProperty(e => e.Name, "Name")
            .MapProperty(e => e.Version, "Version")
            .Build()
            .ShouldBeSuccess();

    private static ITenantEntityMapping<VersionedAdoItem, Guid> CreateTenantMapping() =>
        new TenantEntityMappingBuilder<VersionedAdoItem, Guid>()
            .ToTable("VersionedAdoItems")
            .HasId(e => e.Id)
            .HasTenantId(e => e.TenantId)
            .MapProperty(e => e.Name, "Name")
            .MapProperty(e => e.Version, "Version")
            .Build()
            .ShouldBeSuccess();

    /// <summary>
    /// Versioned entity used by the concurrency tests.
    /// </summary>
    public sealed class VersionedAdoItem : IVersionedEntity
    {
        /// <summary>Gets or sets the identifier.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets the tenant identifier.</summary>
        public string TenantId { get; set; } = string.Empty;

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <inheritdoc />
        public int Version { get; set; }

        long IVersioned.Version => Version;
    }
}
