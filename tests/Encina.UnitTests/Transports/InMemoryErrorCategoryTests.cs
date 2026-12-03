using Encina.InMemory;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.UnitTests.Transports;

/// <summary>
/// Runs every <c>EncinaErrors</c> producer of <c>Encina.InMemory</c> and reads the declared category back
/// (#3731, ADR-062 R4: a handler or channel failure is <c>Internal</c>).
/// </summary>
[Trait("Category", "Unit")]
public sealed class InMemoryErrorCategoryTests
{
    private static InMemoryMessageBus CreateBus() =>
        new(NullLogger<InMemoryMessageBus>.Instance,
            Options.Create(new EncinaInMemoryOptions { WorkerCount = 1, UseUnboundedChannel = true }));

    private sealed record Message(string Text);

    [Fact]
    public async Task PublishAsync_HandlerThrows_DeclaresInternal()
    {
        using var bus = CreateBus();
        bus.Subscribe<Message>(_ => throw new InvalidOperationException("boom"));

        var result = await bus.PublishAsync(new Message("hi"));

        TransportErrorAssert.Declares(result, "INMEMORY_PUBLISH_FAILED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task EnqueueAsync_AfterDispose_DeclaresInternal()
    {
        var bus = CreateBus();
        bus.Dispose();

        var result = await bus.EnqueueAsync(new Message("late"));

        TransportErrorAssert.Declares(result, "INMEMORY_ENQUEUE_FAILED", ErrorCategory.Internal);
    }
}
