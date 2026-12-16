using Azure.Messaging.ServiceBus;
using Encina.AzureServiceBus;
using NSubstitute.ExceptionExtensions;

namespace Encina.UnitTests.Transports;

/// <summary>
/// Runs every <c>EncinaErrors</c> producer of <c>Encina.AzureServiceBus</c> and reads the declared category back
/// (#3731, ADR-062 R4: a wrapped client exception is <c>Internal</c>).
/// </summary>
[Trait("Category", "Unit")]
public sealed class AzureServiceBusErrorCategoryTests
{
    private readonly ServiceBusSender _sender = Substitute.For<ServiceBusSender>();

    private AzureServiceBusMessagePublisher CreatePublisher()
    {
        var client = Substitute.For<ServiceBusClient>();
        client.CreateSender(Arg.Any<string>()).Returns(_sender);
        return new AzureServiceBusMessagePublisher(
            client,
            Substitute.For<ILogger<AzureServiceBusMessagePublisher>>(),
            Options.Create(new EncinaAzureServiceBusOptions { DefaultQueueName = "q", DefaultTopicName = "t" }));
    }

    private sealed record Message(int Id);

    [Fact]
    public async Task SendToQueueAsync_SenderThrows_DeclaresInternal()
    {
        _sender.SendMessageAsync(Arg.Any<ServiceBusMessage>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("boom"));

        var result = await CreatePublisher().SendToQueueAsync(new Message(1));

        TransportErrorAssert.Declares(result, "AZURE_SB_SEND_FAILED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task PublishToTopicAsync_SenderThrows_DeclaresInternal()
    {
        _sender.SendMessageAsync(Arg.Any<ServiceBusMessage>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("boom"));

        var result = await CreatePublisher().PublishToTopicAsync(new Message(1));

        TransportErrorAssert.Declares(result, "AZURE_SB_PUBLISH_FAILED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task ScheduleAsync_SenderThrows_DeclaresInternal()
    {
        _sender.ScheduleMessageAsync(Arg.Any<ServiceBusMessage>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("boom"));

        var result = await CreatePublisher().ScheduleAsync(new Message(1), DateTimeOffset.UnixEpoch);

        TransportErrorAssert.Declares(result, "AZURE_SB_SCHEDULE_FAILED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task CancelScheduledAsync_SenderThrows_DeclaresInternal()
    {
        _sender.CancelScheduledMessageAsync(Arg.Any<long>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("boom"));

        var result = await CreatePublisher().CancelScheduledAsync(1L);

        TransportErrorAssert.Declares(result, "AZURE_SB_CANCEL_FAILED", ErrorCategory.Internal);
    }
}
