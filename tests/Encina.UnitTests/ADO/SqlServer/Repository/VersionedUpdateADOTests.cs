using System.Data;
using Encina.ADO.SqlServer.Repository;
using Encina.ADO.SqlServer.Tenancy;
using Encina.ADO.SqlServer.UnitOfWork;
using Encina.DomainModeling;
using Encina.Messaging.Transactions;
using Encina.Tenancy;
using Encina.Testing.Shouldly;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Encina.UnitTests.ADO.SqlServer.Repository;

/// <summary>
/// The <see cref="IVersionedEntity.Version"/> of the caller's object after a versioned update, in the three
/// ADO.NET SQL Server repositories: it advances only when the update was applied (#5659).
/// </summary>
[Trait("Category", "Unit")]
public sealed class VersionedUpdateADOTests : IAsyncLifetime
{
    private const string Tenant = "tenant-001";

    private readonly IDbConnection _connection = Substitute.For<IDbConnection>();
    private readonly IDbCommand _command = Substitute.For<IDbCommand>();
    private readonly List<IDbDataParameter> _parameters = [];
    private readonly DbTransactionAccessor _accessor;
    private readonly UnitOfWorkADO _unitOfWork;

    public VersionedUpdateADOTests()
    {
        var parameterCollection = Substitute.For<IDataParameterCollection>();
        parameterCollection.Add(Arg.Any<object>()).Returns(call =>
        {
            _parameters.Add((IDbDataParameter)call.Arg<object>());
            return _parameters.Count - 1;
        });
        _command.Parameters.Returns(parameterCollection);
        _command.CreateParameter().Returns(_ => Substitute.For<IDbDataParameter>());
        _connection.State.Returns(ConnectionState.Open);
        _connection.CreateCommand().Returns(_command);

        var services = new ServiceCollection();
        services.AddSingleton(CreateMapping());
        services.AddSingleton(CreatePlainMapping());
        _accessor = new DbTransactionAccessor(_connection, NullLogger<DbTransactionAccessor>.Instance);
        _unitOfWork = new UnitOfWorkADO(_accessor, services.BuildServiceProvider());
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        await _unitOfWork.DisposeAsync();
        await _accessor.DisposeAsync();
    }

    public static TheoryData<string> Repositories => ["functional", "tenant", "unitofwork"];

    #region UpdateAsync

    [Theory]
    [MemberData(nameof(Repositories))]
    public async Task UpdateAsync_Applied_AdvancesVersionAndSendsBothVersions(string kind)
    {
        var entity = CreateEntity();
        _command.ExecuteNonQuery().Returns(1);

        var result = await CreateRepository(kind).UpdateAsync(entity);

        result.IsRight.ShouldBeTrue();
        entity.Version.ShouldBe(4);
        ParameterValue("@Version").ShouldBe(4);
        ParameterValue("@OriginalVersion").ShouldBe(3);
    }

    // -1 is an unknown row count (SET NOCOUNT ON): it must not count as an applied update.
    public static MatrixTheoryData<string, int> UnappliedUpdates => new(["functional", "tenant", "unitofwork"], [0, -1]);

    [Theory]
    [MemberData(nameof(UnappliedUpdates))]
    public async Task UpdateAsync_Conflict_KeepsVersion(string kind, int rows)
    {
        var entity = CreateEntity();
        _command.ExecuteNonQuery().Returns(rows);
        _command.ExecuteScalar().Returns(1);

        var result = await CreateRepository(kind).UpdateAsync(entity);

        CodeOf(result).ShouldBe(RepositoryErrors.ConcurrencyConflictErrorCode);
        entity.Version.ShouldBe(3);
    }

    [Theory]
    [MemberData(nameof(Repositories))]
    public async Task UpdateAsync_NotFound_KeepsVersion(string kind)
    {
        var entity = CreateEntity();
        _command.ExecuteNonQuery().Returns(0);
        _command.ExecuteScalar().Returns(0);

        var result = await CreateRepository(kind).UpdateAsync(entity);

        CodeOf(result).ShouldBe(RepositoryErrors.NotFoundErrorCode);
        entity.Version.ShouldBe(3);
    }

    [Theory]
    [MemberData(nameof(Repositories))]
    public async Task UpdateAsync_CommandThrows_KeepsVersion(string kind)
    {
        var entity = CreateEntity();
        _command.ExecuteNonQuery().Returns(_ => throw new InvalidOperationException("boom"));

        var result = await CreateRepository(kind).UpdateAsync(entity);

        result.IsLeft.ShouldBeTrue();
        entity.Version.ShouldBe(3);
    }

    [Theory]
    [MemberData(nameof(Repositories))]
    public async Task UpdateAsync_ExistsCheckThrows_KeepsVersion(string kind)
    {
        var entity = CreateEntity();
        _command.ExecuteNonQuery().Returns(0);
        _command.ExecuteScalar().Returns(_ => throw new InvalidOperationException("boom"));

        var result = await CreateRepository(kind).UpdateAsync(entity);

        result.IsLeft.ShouldBeTrue();
        entity.Version.ShouldBe(3);
    }

    [Theory]
    [MemberData(nameof(Repositories))]
    public async Task UpdateAsync_Cancelled_KeepsVersion(string kind)
    {
        var entity = CreateEntity();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var result = await CreateRepository(kind).UpdateAsync(entity, cts.Token);

        result.IsLeft.ShouldBeTrue();
        entity.Version.ShouldBe(3);
    }

    #endregion

    #region UpdateRangeAsync

    [Theory]
    [MemberData(nameof(Repositories))]
    public async Task UpdateRangeAsync_Applied_AdvancesEveryVersion(string kind)
    {
        var first = CreateEntity();
        var second = CreateEntity();
        _command.ExecuteNonQuery().Returns(1);

        var result = await CreateRepository(kind).UpdateRangeAsync([first, second]);

        result.IsRight.ShouldBeTrue();
        first.Version.ShouldBe(4);
        second.Version.ShouldBe(4);
    }

    [Theory]
    [MemberData(nameof(UnappliedUpdates))]
    public async Task UpdateRangeAsync_OneRowNotAffected_AdvancesOnlyTheAppliedEntity(string kind, int rows)
    {
        var applied = CreateEntity();
        var rejected = CreateEntity();
        _command.ExecuteNonQuery().Returns(1, rows);

        var result = await CreateRepository(kind).UpdateRangeAsync([applied, rejected]);

        CodeOf(result).ShouldBe(RepositoryErrors.ConcurrencyConflictErrorCode);
        applied.Version.ShouldBe(4);
        rejected.Version.ShouldBe(3);
    }

    [Theory]
    [MemberData(nameof(Repositories))]
    public async Task UpdateRangeAsync_NothingFound_KeepsEveryVersion(string kind)
    {
        var first = CreateEntity();
        var second = CreateEntity();
        _command.ExecuteNonQuery().Returns(0);

        var result = await CreateRepository(kind).UpdateRangeAsync([first, second]);

        result.IsLeft.ShouldBeTrue();
        first.Version.ShouldBe(3);
        second.Version.ShouldBe(3);
    }

    [Theory]
    [MemberData(nameof(Repositories))]
    public async Task UpdateRangeAsync_SecondCommandThrows_AdvancesOnlyTheAppliedEntity(string kind)
    {
        var applied = CreateEntity();
        var failed = CreateEntity();
        _command.ExecuteNonQuery().Returns(_ => 1, _ => throw new InvalidOperationException("boom"));

        var result = await CreateRepository(kind).UpdateRangeAsync([applied, failed]);

        result.IsLeft.ShouldBeTrue();
        applied.Version.ShouldBe(4);
        failed.Version.ShouldBe(3);
    }

    [Theory]
    [MemberData(nameof(Repositories))]
    public async Task UpdateRangeAsync_Cancelled_KeepsEveryVersion(string kind)
    {
        var first = CreateEntity();
        var second = CreateEntity();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var result = await CreateRepository(kind).UpdateRangeAsync([first, second], cts.Token);

        result.IsLeft.ShouldBeTrue();
        first.Version.ShouldBe(3);
        second.Version.ShouldBe(3);
    }

    [Theory]
    [MemberData(nameof(Repositories))]
    public async Task UpdateRangeAsync_OneStatementReportsTwoRows_StillReportsTheRejectedEntity(string kind)
    {
        var inflated = CreateEntity();
        var rejected = CreateEntity();
        _command.ExecuteNonQuery().Returns(2, 0);

        var result = await CreateRepository(kind).UpdateRangeAsync([inflated, rejected]);

        CodeOf(result).ShouldBe(RepositoryErrors.ConcurrencyConflictErrorCode);
        rejected.Version.ShouldBe(3);
    }

    [Theory]
    [MemberData(nameof(Repositories))]
    public async Task UpdateRangeAsync_Empty_ReturnsRightWithoutCommands(string kind)
    {
        var result = await CreateRepository(kind).UpdateRangeAsync([]);

        result.IsRight.ShouldBeTrue();
        _connection.DidNotReceive().CreateCommand();
    }

    #endregion

    #region Tenant filter

    [Fact]
    public async Task TenantRepository_VersionedConflict_FiltersUpdateAndExistsCheckByTenant()
    {
        var statements = CaptureStatements();
        _command.ExecuteNonQuery().Returns(0);
        _command.ExecuteScalar().Returns(1);

        await CreateRepository("tenant").UpdateAsync(CreateEntity());

        statements.Count.ShouldBe(2);
        statements.ShouldAllBe(sql => sql.Contains("[TenantId] = @TenantId"));
        _parameters.Count(parameter => parameter.ParameterName == "@TenantId" && Equals(parameter.Value, Tenant))
            .ShouldBeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public async Task TenantRepository_VersionedBatch_FiltersByTenant()
    {
        var statements = CaptureStatements();
        _command.ExecuteNonQuery().Returns(1);

        await CreateRepository("tenant").UpdateRangeAsync([CreateEntity()]);

        statements.ShouldHaveSingleItem().ShouldContain("[TenantId] = @TenantId");
    }

    #endregion

    #region Non-versioned entities

    [Theory]
    [MemberData(nameof(Repositories))]
    public async Task UpdateAsync_NonVersioned_ReturnsRightOrNotFound(string kind)
    {
        var statements = CaptureStatements();
        var repository = CreatePlainRepository(kind);
        _command.ExecuteNonQuery().Returns(1, 0);

        (await repository.UpdateAsync(CreatePlain())).IsRight.ShouldBeTrue();
        CodeOf(await repository.UpdateAsync(CreatePlain())).ShouldBe(RepositoryErrors.NotFoundErrorCode);
        statements.ShouldAllBe(sql => sql.Contains("AND [TenantId] = @TenantId") == (kind == "tenant"));
    }

    [Theory]
    [MemberData(nameof(Repositories))]
    public async Task UpdateRangeAsync_NonVersioned_RunsOneStatementPerEntity(string kind)
    {
        var statements = CaptureStatements();
        _command.ExecuteNonQuery().Returns(1);

        var result = await CreatePlainRepository(kind).UpdateRangeAsync([CreatePlain(), CreatePlain()]);

        result.IsRight.ShouldBeTrue();
        _command.Received(2).ExecuteNonQuery();
        statements.ShouldAllBe(sql => sql.Contains("AND [TenantId] = @TenantId") == (kind == "tenant"));
        _parameters.Count(parameter => parameter.ParameterName == "@TenantId" && Equals(parameter.Value, Tenant))
            .ShouldBe(2);
    }

    #endregion

    #region Helpers

    private List<string> CaptureStatements()
    {
        var statements = new List<string>();
        _command.When(command => command.CommandText = Arg.Any<string>())
            .Do(call => statements.Add(call.Arg<string>()));
        return statements;
    }

    private static PlainUnitItem CreatePlain() => new() { Id = Guid.NewGuid(), TenantId = Tenant, Name = "item" };

    private IFunctionalRepository<PlainUnitItem, Guid> CreatePlainRepository(string kind)
    {
        if (kind == "functional")
        {
            return new FunctionalRepositoryADO<PlainUnitItem, Guid>(_connection, CreatePlainMapping());
        }

        if (kind == "unitofwork")
        {
            return _unitOfWork.Repository<PlainUnitItem, Guid>();
        }

        var tenantProvider = Substitute.For<ITenantProvider>();
        tenantProvider.GetCurrentTenantId().Returns(Tenant);
        var mapping = new TenantEntityMappingBuilder<PlainUnitItem, Guid>()
            .ToTable("PlainUnitItems")
            .HasId(e => e.Id)
            .HasTenantId(e => e.TenantId)
            .MapProperty(e => e.Name, "Name")
            .Build()
            .ShouldBeSuccess();

        return new TenantAwareFunctionalRepositoryADO<PlainUnitItem, Guid>(
            _connection, mapping, tenantProvider, new ADOTenancyOptions());
    }

    private static IEntityMapping<PlainUnitItem, Guid> CreatePlainMapping() =>
        new EntityMappingBuilder<PlainUnitItem, Guid>()
            .ToTable("PlainUnitItems")
            .HasId(e => e.Id)
            .MapProperty(e => e.TenantId, "TenantId")
            .MapProperty(e => e.Name, "Name")
            .Build()
            .ShouldBeSuccess();

    /// <summary>
    /// Entity without a version, used by the non-versioned paths.
    /// </summary>
    public sealed class PlainUnitItem
    {
        /// <summary>Gets or sets the identifier.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets the tenant identifier.</summary>
        public string TenantId { get; set; } = string.Empty;

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    private static string CodeOf<T>(Either<EncinaError, T> result) =>
        ((EncinaError)result).GetCode().IfNone(string.Empty);

    private object? ParameterValue(string name) =>
        _parameters.Single(parameter => parameter.ParameterName == name).Value;

    private static VersionedUnitItem CreateEntity() =>
        new() { Id = Guid.NewGuid(), TenantId = Tenant, Name = "item", Version = 3 };

    private IFunctionalRepository<VersionedUnitItem, Guid> CreateRepository(string kind)
    {
        if (kind == "functional")
        {
            return new FunctionalRepositoryADO<VersionedUnitItem, Guid>(_connection, CreateMapping());
        }

        if (kind == "unitofwork")
        {
            return _unitOfWork.Repository<VersionedUnitItem, Guid>();
        }

        var tenantProvider = Substitute.For<ITenantProvider>();
        tenantProvider.GetCurrentTenantId().Returns(Tenant);
        var mapping = new TenantEntityMappingBuilder<VersionedUnitItem, Guid>()
            .ToTable("VersionedUnitItems")
            .HasId(e => e.Id)
            .HasTenantId(e => e.TenantId)
            .MapProperty(e => e.Name, "Name")
            .MapProperty(e => e.Version, "Version")
            .Build()
            .ShouldBeSuccess();

        return new TenantAwareFunctionalRepositoryADO<VersionedUnitItem, Guid>(
            _connection, mapping, tenantProvider, new ADOTenancyOptions());
    }

    private static IEntityMapping<VersionedUnitItem, Guid> CreateMapping() =>
        new EntityMappingBuilder<VersionedUnitItem, Guid>()
            .ToTable("VersionedUnitItems")
            .HasId(e => e.Id)
            .MapProperty(e => e.TenantId, "TenantId")
            .MapProperty(e => e.Name, "Name")
            .MapProperty(e => e.Version, "Version")
            .Build()
            .ShouldBeSuccess();

    /// <summary>
    /// Versioned entity used by the version tests.
    /// </summary>
    public sealed class VersionedUnitItem : IVersionedEntity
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

    #endregion
}
