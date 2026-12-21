using System.Data;
using Encina.Dapper.MySQL;
using Encina.Dapper.MySQL.Sagas;
using Encina.Messaging.Sagas;

namespace Encina.GuardTests.Dapper.MySQL;

/// <summary>
/// Guard tests for <see cref="SagaStoreDapper"/> to verify null parameter handling.
/// </summary>
public class SagaStoreDapperGuardsTests
{
    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when connection is null.
    /// </summary>
    [Fact]
    public void Constructor_NullConnection_ThrowsArgumentNullException()
    {
        // Arrange
        IDbConnection connection = null!;

        // Act & Assert
        var act = () => new SagaStoreDapper(connection);
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("connection");
    }

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when tableName is null.
    /// </summary>
    [Fact]
    public void Constructor_NullTableName_ThrowsArgumentNullException()
    {
        // Arrange
        var connection = Substitute.For<IDbConnection>();
        string tableName = null!;

        // Act & Assert
        var act = () => new SagaStoreDapper(connection, tableName);
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("tableName");
    }

    /// <summary>
    /// Verifies that AddAsync throws ArgumentNullException when sagaState is null.
    /// </summary>
    [Fact]
    public async Task AddAsync_NullSagaState_ThrowsArgumentNullException()
    {
        // Arrange
        var connection = Substitute.For<IDbConnection>();
        var store = new SagaStoreDapper(connection);
        ISagaState sagaState = null!;

        // Act & Assert
        var act = () => store.AddAsync(sagaState);
        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("sagaState");
    }

    /// <summary>
    /// Verifies that UpdateAsync throws ArgumentNullException when sagaState is null.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_NullSagaState_ThrowsArgumentNullException()
    {
        // Arrange
        var connection = Substitute.For<IDbConnection>();
        var store = new SagaStoreDapper(connection);
        ISagaState sagaState = null!;

        // Act & Assert
        var act = () => store.UpdateAsync(sagaState);
        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("sagaState");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_BlankTableName_ThrowsArgumentException(string tableName)
    {
        var connection = Substitute.For<IDbConnection>();

        var act = () => new SagaStoreDapper(connection, tableName);

        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("tableName");
    }

    [Fact]
    public async Task GetAsync_EmptySagaId_ThrowsArgumentException()
    {
        var store = CreateStore();

        var act = () => store.GetAsync(Guid.Empty);

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("sagaId");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetStuckSagasAsync_InvalidOlderThan_ThrowsArgumentException(int seconds)
    {
        var store = CreateStore();

        var act = () => store.GetStuckSagasAsync(TimeSpan.FromSeconds(seconds), 10);

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("olderThan");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetStuckSagasAsync_InvalidBatchSize_ThrowsArgumentException(int batchSize)
    {
        var store = CreateStore();

        var act = () => store.GetStuckSagasAsync(TimeSpan.FromMinutes(30), batchSize);

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("batchSize");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetExpiredSagasAsync_InvalidBatchSize_ThrowsArgumentException(int batchSize)
    {
        var store = CreateStore();

        var act = () => store.GetExpiredSagasAsync(batchSize);

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("batchSize");
    }

    private static SagaStoreDapper CreateStore() => new(Substitute.For<IDbConnection>());
}
