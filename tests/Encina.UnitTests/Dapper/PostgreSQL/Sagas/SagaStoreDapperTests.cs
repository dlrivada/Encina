using System.Data;
using Encina.Dapper.PostgreSQL.Sagas;
using NSubstitute;

namespace Encina.UnitTests.Dapper.PostgreSQL.Sagas;

/// <summary>
/// Unit tests for <see cref="SagaStoreDapper"/>.
/// </summary>
public sealed class SagaStoreDapperTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidConnection_CreatesInstance()
    {
        // Arrange
        var connection = Substitute.For<IDbConnection>();

        // Act
        var store = new SagaStoreDapper(connection);

        // Assert
        store.ShouldNotBeNull();
    }

    [Fact]
    public void Constructor_WithCustomTableName_CreatesInstance()
    {
        // Arrange
        var connection = Substitute.For<IDbConnection>();

        // Act
        var store = new SagaStoreDapper(connection, "CustomSagas");

        // Assert
        store.ShouldNotBeNull();
    }

    [Fact]
    public void Constructor_WithTimeProvider_CreatesInstance()
    {
        // Arrange
        var connection = Substitute.For<IDbConnection>();
        var timeProvider = TimeProvider.System;

        // Act
        var store = new SagaStoreDapper(connection, "SagaStates", timeProvider);

        // Assert
        store.ShouldNotBeNull();
    }

    #endregion

    #region SaveChangesAsync Tests

    [Fact]
    public async Task SaveChangesAsync_ReturnsCompletedTask()
    {
        // Arrange
        var connection = Substitute.For<IDbConnection>();
        var store = new SagaStoreDapper(connection);

        // Act & Assert - should not throw
        await store.SaveChangesAsync();
    }

    #endregion
}
