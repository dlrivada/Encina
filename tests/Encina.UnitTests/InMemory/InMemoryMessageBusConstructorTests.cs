using Encina.InMemory;
using Encina.Testing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;

namespace Encina.UnitTests.InMemory;

/// <summary>
/// Unit tests for the <see cref="InMemoryMessageBus"/> constructor: channel selection, every
/// <see cref="InMemoryFullMode"/> mapping and the worker start log. Delivery is awaited through
/// signals raised by the handlers, never through elapsed time.
/// </summary>
public sealed class InMemoryMessageBusConstructorTests
{
    private static readonly TimeSpan SafetyTimeout = TimeSpan.FromSeconds(30);

    [Theory]
    [InlineData(InMemoryFullMode.Wait)]
    [InlineData(InMemoryFullMode.DropOldest)]
    [InlineData(InMemoryFullMode.DropNewest)]
    [InlineData((InMemoryFullMode)99)]
    public async Task Constructor_WithBoundedChannel_ForEachFullMode_CreatesABusThatDeliversQueuedMessages(InMemoryFullMode fullMode)
    {
        // Arrange
        var options = new EncinaInMemoryOptions
        {
            UseUnboundedChannel = false,
            BoundedCapacity = 4,
            FullMode = fullMode,
            WorkerCount = 1,
            AllowSynchronousContinuations = true
        };
        using var bus = new InMemoryMessageBus(new FakeLogger<InMemoryMessageBus>(), Options.Create(options));
        var delivered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        bus.Subscribe<Ping>(_ => { delivered.TrySetResult(); return ValueTask.CompletedTask; });

        // Act
        var result = await bus.EnqueueAsync(new Ping());
        await delivered.Task.WaitAsync(SafetyTimeout);

        // Assert
        result.ShouldBeSuccess();
        bus.SubscriberCount.ShouldBe(1);
    }

    [Fact]
    public async Task Constructor_WithUnboundedChannel_CreatesABusThatDeliversQueuedMessages()
    {
        // Arrange
        var options = new EncinaInMemoryOptions { UseUnboundedChannel = true, WorkerCount = 2 };
        using var bus = new InMemoryMessageBus(new FakeLogger<InMemoryMessageBus>(), Options.Create(options));
        var delivered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        bus.Subscribe<Ping>(_ => { delivered.TrySetResult(); return ValueTask.CompletedTask; });

        // Act
        var result = await bus.EnqueueAsync(new Ping());
        await delivered.Task.WaitAsync(SafetyTimeout);

        // Assert
        result.ShouldBeSuccess();
    }

    [Fact]
    public void Constructor_LogsTheStartOfTheConfiguredNumberOfWorkers()
    {
        // Arrange
        var logger = new FakeLogger<InMemoryMessageBus>();
        var options = new EncinaInMemoryOptions { UseUnboundedChannel = true, WorkerCount = 3 };

        // Act
        using var bus = new InMemoryMessageBus(logger, Options.Create(options));

        // Assert
        var entry = logger.Collector.GetSnapshot().Single(r => r.Id.Id == 40350);
        entry.Level.ShouldBe(LogLevel.Information);
        entry.Message.ShouldContain("3");
        bus.PendingCount.ShouldBe(0);
        bus.SubscriberCount.ShouldBe(0);
    }

    [Fact]
    public void Constructor_WithZeroWorkers_StartsNoWorkers()
    {
        // Arrange
        var options = new EncinaInMemoryOptions { UseUnboundedChannel = true, WorkerCount = 0 };

        // Act
        using var bus = new InMemoryMessageBus(new FakeLogger<InMemoryMessageBus>(), Options.Create(options));

        // Assert
        bus.PendingCount.ShouldBe(0);
    }

    private sealed record Ping;
}
