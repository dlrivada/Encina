using System.Data;
using Encina.Dapper.MySQL;
using Encina.Dapper.MySQL.Scheduling;
using Encina.Messaging.Scheduling;

namespace Encina.GuardTests.Dapper.MySQL;

/// <summary>
/// Guard tests for <see cref="ScheduledMessageStoreDapper"/> to verify null parameter handling.
/// </summary>
public class ScheduledMessageStoreDapperGuardsTests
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
        var act = () => new ScheduledMessageStoreDapper(connection);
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
        var act = () => new ScheduledMessageStoreDapper(connection, tableName);
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("tableName");
    }

    /// <summary>
    /// Verifies that AddAsync throws ArgumentNullException when message is null.
    /// </summary>
    [Fact]
    public async Task AddAsync_NullMessage_ThrowsArgumentNullException()
    {
        // Arrange
        var connection = Substitute.For<IDbConnection>();
        var store = new ScheduledMessageStoreDapper(connection);
        IScheduledMessage message = null!;

        // Act & Assert
        var act = () => store.AddAsync(message);
        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("message");
    }

    /// <summary>
    /// Verifies that MarkAsFailedAsync throws ArgumentNullException when errorMessage is null.
    /// </summary>
    [Fact]
    public async Task MarkAsFailedAsync_NullErrorMessage_ThrowsArgumentNullException()
    {
        // Arrange
        var connection = Substitute.For<IDbConnection>();
        var store = new ScheduledMessageStoreDapper(connection);
        var messageId = Guid.NewGuid();
        string errorMessage = null!;

        // Act & Assert
        var act = () => store.MarkAsFailedAsync(messageId, errorMessage, null);
        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("errorMessage");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_BlankTableName_ThrowsArgumentException(string tableName)
    {
        var connection = Substitute.For<IDbConnection>();

        var act = () => new ScheduledMessageStoreDapper(connection, tableName);

        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("tableName");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task MarkAsFailedAsync_BlankErrorMessage_ThrowsArgumentException(string errorMessage)
    {
        var store = CreateStore();

        var act = () => store.MarkAsFailedAsync(Guid.NewGuid(), errorMessage, null);

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("errorMessage");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetDueMessagesAsync_InvalidBatchSize_ThrowsArgumentException(int batchSize)
    {
        var store = CreateStore();

        var act = () => store.GetDueMessagesAsync(batchSize, 3);

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("batchSize");
    }

    [Fact]
    public async Task GetDueMessagesAsync_NegativeMaxRetries_ThrowsArgumentException()
    {
        var store = CreateStore();

        var act = () => store.GetDueMessagesAsync(10, -1);

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("maxRetries");
    }

    [Fact]
    public async Task MarkAsProcessedAsync_EmptyMessageId_ThrowsArgumentException()
    {
        var store = CreateStore();

        var act = () => store.MarkAsProcessedAsync(Guid.Empty);

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("messageId");
    }

    [Fact]
    public async Task MarkAsFailedAsync_EmptyMessageId_ThrowsArgumentException()
    {
        var store = CreateStore();

        var act = () => store.MarkAsFailedAsync(Guid.Empty, "Error", null);

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("messageId");
    }

    [Fact]
    public async Task RescheduleRecurringMessageAsync_EmptyMessageId_ThrowsArgumentException()
    {
        var store = CreateStore();

        var act = () => store.RescheduleRecurringMessageAsync(Guid.Empty, DateTime.UtcNow.AddHours(1));

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("messageId");
    }

    [Fact]
    public async Task RescheduleRecurringMessageAsync_PastScheduledTime_ThrowsArgumentException()
    {
        var store = CreateStore();

        var act = () => store.RescheduleRecurringMessageAsync(Guid.NewGuid(), DateTime.UtcNow.AddHours(-1));

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("nextScheduledAtUtc");
    }

    [Fact]
    public async Task CancelAsync_EmptyMessageId_ThrowsArgumentException()
    {
        var store = CreateStore();

        var act = () => store.CancelAsync(Guid.Empty);

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("messageId");
    }

    private static ScheduledMessageStoreDapper CreateStore() => new(Substitute.For<IDbConnection>());
}
