namespace Encina.GuardTests.Infrastructure.Caching;

/// <summary>
/// Guard tests for <see cref="MemoryPubSubProvider"/> to verify null parameter handling.
/// </summary>
public class MemoryPubSubProviderGuardTests
{
    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when logger is null.
    /// </summary>
    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        // Act & Assert
        var act = () => new MemoryPubSubProvider(null!);
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("logger");
    }

    /// <summary>
    /// Verifies that SubscribeAsync throws ArgumentNullException when channel is null.
    /// </summary>
    [Fact]
    public async Task SubscribeAsync_NullChannel_ThrowsArgumentNullException()
    {
        // Arrange
        var provider = CreateProvider();
        string channel = null!;

        // Act & Assert
        var act = () => provider.SubscribeAsync(
            channel,
            _ => Task.CompletedTask,
            CancellationToken.None);
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe(nameof(channel));
    }

    /// <summary>
    /// Verifies that SubscribeAsync throws ArgumentNullException when handler is null.
    /// </summary>
    [Fact]
    public async Task SubscribeAsync_NullHandler_ThrowsArgumentNullException()
    {
        // Arrange
        var provider = CreateProvider();
        Func<string, Task> handler = null!;

        // Act & Assert
        var act = () => provider.SubscribeAsync(
            "channel",
            handler,
            CancellationToken.None);
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe(nameof(handler));
    }

    /// <summary>
    /// Verifies that UnsubscribeAsync throws ArgumentNullException when channel is null.
    /// </summary>
    [Fact]
    public async Task UnsubscribeAsync_NullChannel_ThrowsArgumentNullException()
    {
        // Arrange
        var provider = CreateProvider();
        string channel = null!;

        // Act & Assert
        var act = () => provider.UnsubscribeAsync(channel, CancellationToken.None);
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe(nameof(channel));
    }

    /// <summary>
    /// Verifies that PublishAsync throws ArgumentNullException when channel is null.
    /// </summary>
    [Fact]
    public async Task PublishAsync_NullChannel_ThrowsArgumentNullException()
    {
        // Arrange
        var provider = CreateProvider();
        string channel = null!;

        // Act & Assert
        var act = () => provider.PublishAsync(channel, "message", CancellationToken.None);
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe(nameof(channel));
    }

    /// <summary>
    /// Verifies that PublishAsync throws ArgumentNullException when message is null.
    /// </summary>
    [Fact]
    public async Task PublishAsync_NullMessage_ThrowsArgumentNullException()
    {
        // Arrange
        var provider = CreateProvider();
        string message = null!;

        // Act & Assert
        var act = () => provider.PublishAsync("channel", message, CancellationToken.None);
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe(nameof(message));
    }

    /// <summary>
    /// Verifies that the generic PublishAsync throws ArgumentNullException when channel is null.
    /// </summary>
    [Fact]
    public async Task PublishAsyncT_NullChannel_ThrowsArgumentNullException()
    {
        var provider = CreateProvider();
        string channel = null!;
        var message = new GuardMessage(1);

        var act = () => provider.PublishAsync(channel, message, CancellationToken.None);
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe(nameof(channel));
    }

    /// <summary>
    /// Verifies that the generic SubscribeAsync throws ArgumentNullException when channel is null.
    /// </summary>
    [Fact]
    public async Task SubscribeAsyncT_NullChannel_ThrowsArgumentNullException()
    {
        var provider = CreateProvider();
        string channel = null!;

        var act = () => provider.SubscribeAsync<GuardMessage>(channel, _ => Task.CompletedTask, CancellationToken.None);
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe(nameof(channel));
    }

    /// <summary>
    /// Verifies that the generic SubscribeAsync throws ArgumentNullException when handler is null.
    /// </summary>
    [Fact]
    public async Task SubscribeAsyncT_NullHandler_ThrowsArgumentNullException()
    {
        var provider = CreateProvider();
        Func<GuardMessage, Task> handler = null!;

        var act = () => provider.SubscribeAsync("channel", handler, CancellationToken.None);
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe(nameof(handler));
    }

    /// <summary>
    /// Verifies that SubscribePatternAsync throws ArgumentNullException when pattern is null.
    /// </summary>
    [Fact]
    public async Task SubscribePatternAsync_NullPattern_ThrowsArgumentNullException()
    {
        var provider = CreateProvider();
        string pattern = null!;

        var act = () => provider.SubscribePatternAsync(pattern, (_, _) => Task.CompletedTask, CancellationToken.None);
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe(nameof(pattern));
    }

    /// <summary>
    /// Verifies that SubscribePatternAsync throws ArgumentNullException when handler is null.
    /// </summary>
    [Fact]
    public async Task SubscribePatternAsync_NullHandler_ThrowsArgumentNullException()
    {
        var provider = CreateProvider();
        Func<string, string, Task> handler = null!;

        var act = () => provider.SubscribePatternAsync("test:*", handler, CancellationToken.None);
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe(nameof(handler));
    }

    /// <summary>
    /// Verifies that UnsubscribePatternAsync throws ArgumentNullException when pattern is null.
    /// </summary>
    [Fact]
    public async Task UnsubscribePatternAsync_NullPattern_ThrowsArgumentNullException()
    {
        var provider = CreateProvider();
        string pattern = null!;

        var act = () => provider.UnsubscribePatternAsync(pattern, CancellationToken.None);
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe(nameof(pattern));
    }

    /// <summary>
    /// Verifies that GetSubscriberCountAsync throws ArgumentNullException when channel is null.
    /// </summary>
    [Fact]
    public async Task GetSubscriberCountAsync_NullChannel_ThrowsArgumentNullException()
    {
        var provider = CreateProvider();
        string channel = null!;

        var act = () => provider.GetSubscriberCountAsync(channel, CancellationToken.None);
        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe(nameof(channel));
    }

    private static MemoryPubSubProvider CreateProvider()
    {
        return new MemoryPubSubProvider(NullLogger<MemoryPubSubProvider>.Instance);
    }

    private sealed record GuardMessage(int Id);
}
