using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Encina.Diagnostics;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using static LanguageExt.Prelude;

namespace Encina.AzureServiceBus;

/// <summary>
/// Azure Service Bus-based implementation of the message publisher.
/// </summary>
/// <remarks>
/// The publisher does not own the injected <see cref="ServiceBusClient"/>; the DI container owns
/// and disposes it, so ending a scope that resolved the publisher leaves the client usable.
/// </remarks>
public sealed class AzureServiceBusMessagePublisher : IAzureServiceBusMessagePublisher
{
    private readonly ServiceBusClient _client;
    private readonly ILogger<AzureServiceBusMessagePublisher> _logger;
    private readonly EncinaAzureServiceBusOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="AzureServiceBusMessagePublisher"/> class.
    /// </summary>
    /// <param name="client">The Azure Service Bus client.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="options">The configuration options.</param>
    public AzureServiceBusMessagePublisher(
        ServiceBusClient client,
        ILogger<AzureServiceBusMessagePublisher> logger,
        IOptions<EncinaAzureServiceBusOptions> options)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(options);

        _client = client;
        _logger = logger;
        _options = options.Value;
    }

    private static string ResolveMessageId(string? messageId) =>
        string.IsNullOrEmpty(messageId) ? Guid.NewGuid().ToString() : messageId;

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> SendToQueueAsync<TMessage>(
        TMessage message,
        string? queueName = null,
        string? messageId = null,
        CancellationToken cancellationToken = default)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(message);

        var effectiveQueueName = queueName ?? _options.DefaultQueueName;

        try
        {
            Log.SendingToQueue(_logger, typeof(TMessage).Name, effectiveQueueName);

            await using var sender = _client.CreateSender(effectiveQueueName);

            var serviceBusMessage = new ServiceBusMessage(JsonSerializer.SerializeToUtf8Bytes(message))
            {
                ContentType = "application/json",
                MessageId = ResolveMessageId(messageId),
                Subject = typeof(TMessage).Name
            };

            await sender.SendMessageAsync(serviceBusMessage, cancellationToken).ConfigureAwait(false);

            Log.SuccessfullySentToQueue(_logger, typeof(TMessage).Name, effectiveQueueName);

            return Right<EncinaError, Unit>(Unit.Default); // NOSONAR S6966: LanguageExt Right is a pure function
        }
        catch (Exception ex)
        {
            Log.FailedToSendToQueue(_logger, ex.ForLogging(), typeof(TMessage).Name, effectiveQueueName);

            return Left<EncinaError, Unit>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.FromException(
                    "AZURE_SB_SEND_FAILED", ErrorCategory.Internal,
                    ex,
                    $"Failed to send message of type {typeof(TMessage).Name} to queue {effectiveQueueName}."));
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> PublishToTopicAsync<TMessage>(
        TMessage message,
        string? topicName = null,
        string? messageId = null,
        CancellationToken cancellationToken = default)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(message);

        var effectiveTopicName = topicName ?? _options.DefaultTopicName;

        try
        {
            Log.PublishingToTopic(_logger, typeof(TMessage).Name, effectiveTopicName);

            await using var sender = _client.CreateSender(effectiveTopicName);

            var serviceBusMessage = new ServiceBusMessage(JsonSerializer.SerializeToUtf8Bytes(message))
            {
                ContentType = "application/json",
                MessageId = ResolveMessageId(messageId),
                Subject = typeof(TMessage).Name
            };

            await sender.SendMessageAsync(serviceBusMessage, cancellationToken).ConfigureAwait(false);

            Log.SuccessfullyPublishedToTopic(_logger, typeof(TMessage).Name, effectiveTopicName);

            return Right<EncinaError, Unit>(Unit.Default); // NOSONAR S6966: LanguageExt Right is a pure function
        }
        catch (Exception ex)
        {
            Log.FailedToPublishToTopic(_logger, ex.ForLogging(), typeof(TMessage).Name, effectiveTopicName);

            return Left<EncinaError, Unit>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.FromException(
                    "AZURE_SB_PUBLISH_FAILED", ErrorCategory.Internal,
                    ex,
                    $"Failed to publish message of type {typeof(TMessage).Name} to topic {effectiveTopicName}."));
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, long>> ScheduleAsync<TMessage>(
        TMessage message,
        DateTimeOffset scheduledEnqueueTime,
        string? queueName = null,
        string? messageId = null,
        CancellationToken cancellationToken = default)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(message);

        var effectiveQueueName = queueName ?? _options.DefaultQueueName;

        try
        {
            Log.SchedulingMessage(_logger, typeof(TMessage).Name, scheduledEnqueueTime, effectiveQueueName);

            await using var sender = _client.CreateSender(effectiveQueueName);

            var serviceBusMessage = new ServiceBusMessage(JsonSerializer.SerializeToUtf8Bytes(message))
            {
                ContentType = "application/json",
                MessageId = ResolveMessageId(messageId),
                Subject = typeof(TMessage).Name
            };

            var sequenceNumber = await sender.ScheduleMessageAsync(
                serviceBusMessage,
                scheduledEnqueueTime,
                cancellationToken).ConfigureAwait(false);

            Log.SuccessfullyScheduledMessage(_logger, typeof(TMessage).Name, sequenceNumber);

            return Right<EncinaError, long>(sequenceNumber); // NOSONAR S6966: LanguageExt Right is a pure function
        }
        catch (Exception ex)
        {
            Log.FailedToScheduleMessage(_logger, ex.ForLogging(), typeof(TMessage).Name);

            return Left<EncinaError, long>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.FromException(
                    "AZURE_SB_SCHEDULE_FAILED", ErrorCategory.Internal,
                    ex,
                    $"Failed to schedule message of type {typeof(TMessage).Name} for {scheduledEnqueueTime}."));
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> CancelScheduledAsync(
        long sequenceNumber,
        string? queueName = null,
        CancellationToken cancellationToken = default)
    {
        var effectiveQueueName = queueName ?? _options.DefaultQueueName;

        try
        {
            Log.CancellingScheduledMessage(_logger, sequenceNumber, effectiveQueueName);

            await using var sender = _client.CreateSender(effectiveQueueName);
            await sender.CancelScheduledMessageAsync(sequenceNumber, cancellationToken).ConfigureAwait(false);

            Log.SuccessfullyCancelledMessage(_logger, sequenceNumber);

            return Right<EncinaError, Unit>(Unit.Default); // NOSONAR S6966: LanguageExt Right is a pure function
        }
        catch (Exception ex)
        {
            Log.FailedToCancelMessage(_logger, ex.ForLogging(), sequenceNumber);

            return Left<EncinaError, Unit>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.FromException(
                    "AZURE_SB_CANCEL_FAILED", ErrorCategory.Internal,
                    ex,
                    $"Failed to cancel scheduled message with sequence number {sequenceNumber}."));
        }
    }
}
