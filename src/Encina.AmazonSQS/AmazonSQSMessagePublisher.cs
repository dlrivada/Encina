using System.Globalization;
using System.Text.Json;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using Amazon.SQS;
using Amazon.SQS.Model;
using Encina.Diagnostics;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using static LanguageExt.Prelude;
using SqsMessageAttributeValue = Amazon.SQS.Model.MessageAttributeValue;

namespace Encina.AmazonSQS;

/// <summary>
/// Amazon SQS/SNS-based implementation of the message publisher.
/// </summary>
public sealed class AmazonSQSMessagePublisher : IAmazonSQSMessagePublisher
{
    private readonly IAmazonSQS _sqsClient;
    private readonly IAmazonSimpleNotificationService _snsClient;
    private readonly ILogger<AmazonSQSMessagePublisher> _logger;
    private readonly EncinaAmazonSQSOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="AmazonSQSMessagePublisher"/> class.
    /// </summary>
    /// <param name="sqsClient">The Amazon SQS client.</param>
    /// <param name="snsClient">The Amazon SNS client.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="options">The configuration options.</param>
    public AmazonSQSMessagePublisher(
        IAmazonSQS sqsClient,
        IAmazonSimpleNotificationService snsClient,
        ILogger<AmazonSQSMessagePublisher> logger,
        IOptions<EncinaAmazonSQSOptions> options)
    {
        ArgumentNullException.ThrowIfNull(sqsClient);
        ArgumentNullException.ThrowIfNull(snsClient);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(options);

        _sqsClient = sqsClient;
        _snsClient = snsClient;
        _logger = logger;
        _options = options.Value;
    }

    internal const string MessageIdAttribute = "MessageId";

    private const int MaxDeduplicationIdLength = 128;

    // SQS allows alphanumerics and punctuation, which is every printable ASCII character except the space.
    private static bool IsValidOrAbsentDeduplicationId(string? id) =>
        id is null || (id.Length is > 0 and <= MaxDeduplicationIdLength && id.All(c => c is > ' ' and <= '~'));

    private static string? ResolveDeduplicationId(string? deduplicationId, string? messageId) =>
        deduplicationId ?? (string.IsNullOrEmpty(messageId) ? null : messageId);

    private static string ResolveMessageId(string? messageId) =>
        string.IsNullOrEmpty(messageId) ? Guid.NewGuid().ToString() : messageId;

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, string>> SendToQueueAsync<TMessage>(
        TMessage message,
        string? queueUrl = null,
        string? messageId = null,
        CancellationToken cancellationToken = default)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(message);

        var effectiveQueueUrl = queueUrl ?? _options.DefaultQueueUrl;

        if (string.IsNullOrEmpty(effectiveQueueUrl))
        {
            return Left<EncinaError, string>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.Create(
                    "SQS_QUEUE_NOT_CONFIGURED", ErrorCategory.Internal,
                    "Queue URL is not configured."));
        }

        try
        {
            Log.SendingToQueue(_logger, typeof(TMessage).Name, effectiveQueueUrl);

            var request = new SendMessageRequest
            {
                QueueUrl = effectiveQueueUrl,
                MessageBody = JsonSerializer.Serialize(message),
                MessageAttributes = new Dictionary<string, SqsMessageAttributeValue>
                {
                    ["MessageType"] = new()
                    {
                        DataType = "String",
                        StringValue = typeof(TMessage).FullName
                    },
                    [MessageIdAttribute] = new()
                    {
                        DataType = "String",
                        StringValue = ResolveMessageId(messageId)
                    }
                }
            };

            var response = await _sqsClient.SendMessageAsync(request, cancellationToken).ConfigureAwait(false);

            Log.SuccessfullySentMessage(_logger, typeof(TMessage).Name, response.MessageId);

            return Right<EncinaError, string>(response.MessageId); // NOSONAR S6966: LanguageExt Right is a pure function
        }
        catch (Exception ex)
        {
            Log.FailedToSendToQueue(_logger, ex.ForLogging(), typeof(TMessage).Name, effectiveQueueUrl);

            return Left<EncinaError, string>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.FromException(
                    "SQS_SEND_FAILED", ErrorCategory.Internal,
                    ex,
                    $"Failed to send message of type {typeof(TMessage).Name} to queue."));
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, string>> PublishToTopicAsync<TMessage>(
        TMessage message,
        string? topicArn = null,
        string? messageId = null,
        CancellationToken cancellationToken = default)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(message);

        var effectiveTopicArn = topicArn ?? _options.DefaultTopicArn;

        if (string.IsNullOrEmpty(effectiveTopicArn))
        {
            return Left<EncinaError, string>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.Create(
                    "SNS_TOPIC_NOT_CONFIGURED", ErrorCategory.Internal,
                    "Topic ARN is not configured."));
        }

        try
        {
            Log.PublishingToTopic(_logger, typeof(TMessage).Name, effectiveTopicArn);

            var request = new PublishRequest
            {
                TopicArn = effectiveTopicArn,
                Message = JsonSerializer.Serialize(message),
                MessageAttributes = new Dictionary<string, Amazon.SimpleNotificationService.Model.MessageAttributeValue>
                {
                    ["MessageType"] = new()
                    {
                        DataType = "String",
                        StringValue = typeof(TMessage).FullName
                    },
                    [MessageIdAttribute] = new()
                    {
                        DataType = "String",
                        StringValue = ResolveMessageId(messageId)
                    }
                }
            };

            var response = await _snsClient.PublishAsync(request, cancellationToken).ConfigureAwait(false);

            Log.SuccessfullyPublishedMessage(_logger, typeof(TMessage).Name, response.MessageId);

            return Right<EncinaError, string>(response.MessageId); // NOSONAR S6966: LanguageExt Right is a pure function
        }
        catch (Exception ex)
        {
            Log.FailedToPublishToTopic(_logger, ex.ForLogging(), typeof(TMessage).Name, effectiveTopicArn);

            return Left<EncinaError, string>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.FromException(
                    "SNS_PUBLISH_FAILED", ErrorCategory.Internal,
                    ex,
                    $"Failed to publish message of type {typeof(TMessage).Name} to topic."));
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, IReadOnlyList<string>>> SendBatchAsync<TMessage>(
        IEnumerable<TMessage> messages,
        string? queueUrl = null,
        CancellationToken cancellationToken = default)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(messages);

        var effectiveQueueUrl = queueUrl ?? _options.DefaultQueueUrl;

        if (string.IsNullOrEmpty(effectiveQueueUrl))
        {
            return Left<EncinaError, IReadOnlyList<string>>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.Create(
                    "SQS_QUEUE_NOT_CONFIGURED", ErrorCategory.Internal,
                    "Queue URL is not configured."));
        }

        try
        {
            var entries = BuildBatchEntries(messages);

            Log.SendingBatch(_logger, entries.Count, typeof(TMessage).Name);

            var request = new SendMessageBatchRequest
            {
                QueueUrl = effectiveQueueUrl,
                Entries = entries
            };

            var response = await _sqsClient.SendMessageBatchAsync(request, cancellationToken).ConfigureAwait(false);

            var messageIds = CollectMessageIds(response, entries.Count);

            Log.SuccessfullySentBatch(_logger, messageIds.Count);

            return Right<EncinaError, IReadOnlyList<string>>(messageIds); // NOSONAR S6966: LanguageExt Right is a pure function
        }
        catch (Exception ex)
        {
            Log.FailedToSendBatch(_logger, ex.ForLogging(), typeof(TMessage).Name);

            return Left<EncinaError, IReadOnlyList<string>>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.FromException(
                    "SQS_BATCH_SEND_FAILED", ErrorCategory.Internal,
                    ex,
                    $"Failed to send batch of messages of type {typeof(TMessage).Name}."));
        }
    }

    private static List<SendMessageBatchRequestEntry> BuildBatchEntries<TMessage>(IEnumerable<TMessage> messages)
        where TMessage : class =>
        messages.Select((m, i) => new SendMessageBatchRequestEntry
        {
            Id = i.ToString(CultureInfo.InvariantCulture),
            MessageBody = JsonSerializer.Serialize(m),
            MessageAttributes = new Dictionary<string, SqsMessageAttributeValue>
            {
                ["MessageType"] = new()
                {
                    DataType = "String",
                    StringValue = typeof(TMessage).FullName
                }
            }
        }).ToList();

    private List<string> CollectMessageIds(SendMessageBatchResponse response, int entryCount)
    {
        if (response.Failed.Count > 0)
        {
            Log.BatchPartiallyFailed(_logger, response.Failed.Count, entryCount);
        }

        return response.Successful.Select(s => s.MessageId).ToList();
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, string>> SendToFifoQueueAsync<TMessage>(
        TMessage message,
        string messageGroupId,
        string? deduplicationId = null,
        string? queueUrl = null,
        string? messageId = null,
        CancellationToken cancellationToken = default)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(messageGroupId);

        var effectiveQueueUrl = queueUrl ?? _options.DefaultQueueUrl;

        if (string.IsNullOrEmpty(effectiveQueueUrl))
        {
            return Left<EncinaError, string>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.Create(
                    "SQS_QUEUE_NOT_CONFIGURED", ErrorCategory.Internal,
                    "Queue URL is not configured."));
        }

        var effectiveDeduplicationId = ResolveDeduplicationId(deduplicationId, messageId);

        if (!IsValidOrAbsentDeduplicationId(effectiveDeduplicationId))
        {
            return Left<EncinaError, string>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.Create(
                    "SQS_INVALID_DEDUPLICATION_ID", ErrorCategory.Validation,
                    $"A FIFO deduplication id must be 1 to {MaxDeduplicationIdLength} printable ASCII characters without spaces."));
        }

        try
        {
            Log.SendingFifoMessage(_logger, typeof(TMessage).Name, effectiveQueueUrl, messageGroupId);

            var request = new SendMessageRequest
            {
                QueueUrl = effectiveQueueUrl,
                MessageBody = JsonSerializer.Serialize(message),
                MessageGroupId = messageGroupId,
                MessageDeduplicationId = effectiveDeduplicationId,
                MessageAttributes = new Dictionary<string, SqsMessageAttributeValue>
                {
                    ["MessageType"] = new()
                    {
                        DataType = "String",
                        StringValue = typeof(TMessage).FullName
                    },
                    [MessageIdAttribute] = new()
                    {
                        DataType = "String",
                        StringValue = ResolveMessageId(messageId)
                    }
                }
            };

            var response = await _sqsClient.SendMessageAsync(request, cancellationToken).ConfigureAwait(false);

            Log.SuccessfullySentFifoMessage(_logger, response.MessageId);

            return Right<EncinaError, string>(response.MessageId); // NOSONAR S6966: LanguageExt Right is a pure function
        }
        catch (Exception ex)
        {
            Log.FailedToSendFifoMessage(_logger, ex.ForLogging(), typeof(TMessage).Name);

            return Left<EncinaError, string>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.FromException(
                    "SQS_FIFO_SEND_FAILED", ErrorCategory.Internal,
                    ex,
                    $"Failed to send FIFO message of type {typeof(TMessage).Name}."));
        }
    }
}
