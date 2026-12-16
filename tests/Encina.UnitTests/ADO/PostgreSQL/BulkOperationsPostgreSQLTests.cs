using System.Data;
using Encina.ADO.PostgreSQL.BulkOperations;
using Encina.ADO.PostgreSQL.Repository;
using Encina.DomainModeling;
using NSubstitute;
using Shouldly;

namespace Encina.UnitTests.ADO.PostgreSQL;

/// <summary>
/// Unit tests for <see cref="BulkOperationsPostgreSQL{TEntity, TId}"/> that need no live PostgreSQL:
/// the constructor and the "connection is not an NpgsqlConnection" failure path of each operation.
/// </summary>
public sealed class BulkOperationsPostgreSQLTests
{
    private static readonly TestEntity[] OneEntity = [new TestEntity { Id = Guid.NewGuid(), Name = "a" }];

    [Fact]
    public void Constructor_ValidArguments_CreatesInstance()
    {
        // Arrange & Act
        var sut = CreateSut();

        // Assert
        sut.ShouldNotBeNull();
        sut.ShouldBeAssignableTo<IBulkOperations<TestEntity>>();
    }

    [Fact]
    public async Task BulkInsertAsync_NonNpgsqlConnection_ReturnsBulkInsertFailed()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var result = await sut.BulkInsertAsync(OneEntity);

        // Assert
        AssertLeftCode(result, RepositoryErrors.BulkInsertFailedErrorCode);
    }

    [Fact]
    public async Task BulkUpdateAsync_NonNpgsqlConnection_ReturnsBulkUpdateFailed()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var result = await sut.BulkUpdateAsync(OneEntity);

        // Assert
        AssertLeftCode(result, RepositoryErrors.BulkUpdateFailedErrorCode);
    }

    [Fact]
    public async Task BulkDeleteAsync_NonNpgsqlConnection_ReturnsBulkDeleteFailed()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var result = await sut.BulkDeleteAsync(OneEntity);

        // Assert
        AssertLeftCode(result, RepositoryErrors.BulkDeleteFailedErrorCode);
    }

    [Fact]
    public async Task BulkMergeAsync_NonNpgsqlConnection_ReturnsBulkMergeFailed()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var result = await sut.BulkMergeAsync(OneEntity);

        // Assert
        AssertLeftCode(result, RepositoryErrors.BulkMergeFailedErrorCode);
    }

    [Fact]
    public async Task BulkReadAsync_NonNpgsqlConnection_ReturnsBulkReadFailed()
    {
        // Arrange
        var sut = CreateSut();

        // Act
        var result = await sut.BulkReadAsync([Guid.NewGuid()]);

        // Assert
        AssertLeftCode(result, RepositoryErrors.BulkReadFailedErrorCode);
    }

    [Fact]
    public async Task BulkInsertAsync_ClosedNonNpgsqlConnection_OpensItThenReturnsBulkInsertFailed()
    {
        // Arrange: a closed IDbConnection that is not a DbConnection takes the synchronous Open path.
        var connection = Substitute.For<IDbConnection>();
        connection.State.Returns(ConnectionState.Closed);
        var sut = CreateSut(connection);

        // Act
        var result = await sut.BulkInsertAsync(OneEntity);

        // Assert
        connection.Received(1).Open();
        AssertLeftCode(result, RepositoryErrors.BulkInsertFailedErrorCode);
    }

    private static void AssertLeftCode<T>(LanguageExt.Either<EncinaError, T> result, string expectedCode)
    {
        result.IsLeft.ShouldBeTrue();
        result.IfLeft(error =>
        {
            error.GetCode().IsSome.ShouldBeTrue();
            error.GetCode().IfSome(code => code.ShouldBe(expectedCode));
            // The reason detail exists only on the "not an NpgsqlConnection" branch, not on the catch-all one.
            var details = error.GetDetails();
            details.ShouldContainKey("Reason");
            (details["Reason"] as string).ShouldNotBeNull().ShouldContain("NpgsqlConnection");
        });
    }

    private static BulkOperationsPostgreSQL<TestEntity, Guid> CreateSut(IDbConnection? connection = null)
    {
        connection ??= OpenConnection();
        var mapping = Substitute.For<IEntityMapping<TestEntity, Guid>>();
        mapping.ColumnMappings.Returns(new Dictionary<string, string> { ["Id"] = "id", ["Name"] = "name" });
        return new BulkOperationsPostgreSQL<TestEntity, Guid>(connection, mapping);
    }

    private static IDbConnection OpenConnection()
    {
        var connection = Substitute.For<IDbConnection>();
        connection.State.Returns(ConnectionState.Open);
        return connection;
    }

    public sealed class TestEntity
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
