using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using Amazon.SQS;
using Amazon.SQS.Model;
using Encina.AmazonSQS;
using NSubstitute.ExceptionExtensions;

namespace Encina.UnitTests.Transports;

/// <summary>
/// Runs every reachable <c>EncinaErrors</c> producer of <c>Encina.AmazonSQS</c> and reads the declared category
/// back (#3731, ADR-062): wrapped client exceptions and missing configuration are <c>Internal</c>, and a FIFO
/// deduplication id that breaks its length or character rule is <c>Validation</c> (status 500 to 400).
/// </summary>
[Trait("Category", "Unit")]
public sealed class AmazonSQSErrorCategoryTests
{
    private const string QueueUrl = "https://sqs.us-east-1.amazonaws.com/123456789012/test-queue";
    private const string TopicArn = "arn:aws:sns:us-east-1:123456789012:test-topic";

    private readonly IAmazonSQS _sqs = Substitute.For<IAmazonSQS>();
    private readonly IAmazonSimpleNotificationService _sns = Substitute.For<IAmazonSimpleNotificationService>();

    private AmazonSQSMessagePublisher CreatePublisher(string? queueUrl = QueueUrl, string? topicArn = TopicArn)
        => new(_sqs, _sns, Substitute.For<ILogger<AmazonSQSMessagePublisher>>(),
            Options.Create(new EncinaAmazonSQSOptions { DefaultQueueUrl = queueUrl, DefaultTopicArn = topicArn }));

    private sealed record Message(int Id);

    [Fact]
    public async Task SendToQueueAsync_NoQueueConfigured_DeclaresInternal()
    {
        var result = await CreatePublisher(queueUrl: null).SendToQueueAsync(new Message(1));

        TransportErrorAssert.Declares(result, "SQS_QUEUE_NOT_CONFIGURED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task SendBatchAsync_NoQueueConfigured_DeclaresInternal()
    {
        var result = await CreatePublisher(queueUrl: null).SendBatchAsync([new Message(1)]);

        TransportErrorAssert.Declares(result, "SQS_QUEUE_NOT_CONFIGURED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task SendToFifoQueueAsync_NoQueueConfigured_DeclaresInternal()
    {
        var result = await CreatePublisher(queueUrl: null).SendToFifoQueueAsync(new Message(1), "group");

        TransportErrorAssert.Declares(result, "SQS_QUEUE_NOT_CONFIGURED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task SendToQueueAsync_ClientThrows_DeclaresInternal()
    {
        _sqs.SendMessageAsync(Arg.Any<SendMessageRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("boom"));

        var result = await CreatePublisher().SendToQueueAsync(new Message(1));

        TransportErrorAssert.Declares(result, "SQS_SEND_FAILED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task PublishToTopicAsync_NoTopicConfigured_DeclaresInternal()
    {
        var result = await CreatePublisher(topicArn: null).PublishToTopicAsync(new Message(1));

        TransportErrorAssert.Declares(result, "SNS_TOPIC_NOT_CONFIGURED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task PublishToTopicAsync_ClientThrows_DeclaresInternal()
    {
        _sns.PublishAsync(Arg.Any<PublishRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("boom"));

        var result = await CreatePublisher().PublishToTopicAsync(new Message(1));

        TransportErrorAssert.Declares(result, "SNS_PUBLISH_FAILED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task SendBatchAsync_ClientThrows_DeclaresInternal()
    {
        _sqs.SendMessageBatchAsync(Arg.Any<SendMessageBatchRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("boom"));

        var result = await CreatePublisher().SendBatchAsync([new Message(1)]);

        TransportErrorAssert.Declares(result, "SQS_BATCH_SEND_FAILED", ErrorCategory.Internal);
    }

    [Fact]
    public async Task SendToFifoQueueAsync_ClientThrows_DeclaresInternal()
    {
        _sqs.SendMessageAsync(Arg.Any<SendMessageRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("boom"));

        var result = await CreatePublisher().SendToFifoQueueAsync(new Message(1), "group");

        TransportErrorAssert.Declares(result, "SQS_FIFO_SEND_FAILED", ErrorCategory.Internal);
    }

    [Theory]
    [InlineData("has space")]
    [InlineData("non-ascii-é")]
    public async Task SendToFifoQueueAsync_InvalidDeduplicationId_DeclaresValidationAnswering400(string deduplicationId)
    {
        var result = await CreatePublisher().SendToFifoQueueAsync(new Message(1), "group", deduplicationId);

        TransportErrorAssert.Declares(result, "SQS_INVALID_DEDUPLICATION_ID", ErrorCategory.Validation);
    }

    [Fact]
    public async Task SendToFifoQueueAsync_TooLongDeduplicationId_DeclaresValidation()
    {
        var result = await CreatePublisher().SendToFifoQueueAsync(new Message(1), "group", new string('a', 129));

        TransportErrorAssert.Declares(result, "SQS_INVALID_DEDUPLICATION_ID", ErrorCategory.Validation);
    }
}
