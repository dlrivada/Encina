using System.Data;
using Encina.Dapper.PostgreSQL.Scheduling;
using NSubstitute;

namespace Encina.UnitTests.Dapper.PostgreSQL.Scheduling;

/// <summary>
/// Unit tests for <see cref="ScheduledMessageStoreDapper"/>.
/// </summary>
public sealed class ScheduledMessageStoreDapperTests
{
    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidConnection_CreatesInstance()
    {
        // Arrange
        var connection = Substitute.For<IDbConnection>();

        // Act
        var store = new ScheduledMessageStoreDapper(connection);

        // Assert
        store.ShouldNotBeNull();
    }

    [Fact]
    public void Constructor_WithCustomTableName_CreatesInstance()
    {
        // Arrange
        var connection = Substitute.For<IDbConnection>();

        // Act
        var store = new ScheduledMessageStoreDapper(connection, "CustomScheduled");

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
        var store = new ScheduledMessageStoreDapper(connection, "ScheduledMessages", timeProvider);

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
        var store = new ScheduledMessageStoreDapper(connection);

        // Act & Assert - should not throw
        await store.SaveChangesAsync();
    }

    #endregion
}
