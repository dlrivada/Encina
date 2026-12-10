using Microsoft.Extensions.Logging;

namespace Encina.AmazonSQS;

/// <summary>
/// High-performance logging methods using LoggerMessage source generators.
/// </summary>
internal static partial class Log
{
    [LoggerMessage(EventId = 40250, Level = LogLevel.Debug, Message = "Sending message of type {MessageType} to queue {Queue}")]
    public static partial void SendingToQueue(ILogger logger, string messageType, string queue);

    [LoggerMessage(EventId = 40251, Level = LogLevel.Debug, Message = "Successfully sent message of type {MessageType} with ID {MessageId}")]
    public static partial void SuccessfullySentMessage(ILogger logger, string messageType, string messageId);

    [LoggerMessage(EventId = 40252, Level = LogLevel.Error, Message = "Failed to send message of type {MessageType} to queue {Queue}")]
    public static partial void FailedToSendToQueue(ILogger logger, Exception exception, string messageType, string queue);

    [LoggerMessage(EventId = 40253, Level = LogLevel.Debug, Message = "Publishing message of type {MessageType} to topic {Topic}")]
    public static partial void PublishingToTopic(ILogger logger, string messageType, string topic);

    [LoggerMessage(EventId = 40254, Level = LogLevel.Debug, Message = "Successfully published message of type {MessageType} with ID {MessageId}")]
    public static partial void SuccessfullyPublishedMessage(ILogger logger, string messageType, string messageId);

    [LoggerMessage(EventId = 40255, Level = LogLevel.Error, Message = "Failed to publish message of type {MessageType} to topic {Topic}")]
    public static partial void FailedToPublishToTopic(ILogger logger, Exception exception, string messageType, string topic);

    [LoggerMessage(EventId = 40256, Level = LogLevel.Debug, Message = "Sending batch of {Count} messages of type {MessageType}")]
    public static partial void SendingBatch(ILogger logger, int count, string messageType);

    [LoggerMessage(EventId = 40257, Level = LogLevel.Warning, Message = "Batch send partially failed: {FailedCount} of {TotalCount} messages failed")]
    public static partial void BatchPartiallyFailed(ILogger logger, int failedCount, int totalCount);

    [LoggerMessage(EventId = 40258, Level = LogLevel.Debug, Message = "Successfully sent {Count} messages")]
    public static partial void SuccessfullySentBatch(ILogger logger, int count);

    [LoggerMessage(EventId = 40259, Level = LogLevel.Error, Message = "Failed to send batch of messages of type {MessageType}")]
    public static partial void FailedToSendBatch(ILogger logger, Exception exception, string messageType);

    [LoggerMessage(EventId = 40260, Level = LogLevel.Debug, Message = "Sending FIFO message of type {MessageType} to queue {Queue} with group {Group}")]
    public static partial void SendingFifoMessage(ILogger logger, string messageType, string queue, string group);

    [LoggerMessage(EventId = 40261, Level = LogLevel.Debug, Message = "Successfully sent FIFO message with ID {MessageId}")]
    public static partial void SuccessfullySentFifoMessage(ILogger logger, string messageId);

    [LoggerMessage(EventId = 40262, Level = LogLevel.Error, Message = "Failed to send FIFO message of type {MessageType}")]
    public static partial void FailedToSendFifoMessage(ILogger logger, Exception exception, string messageType);

    [LoggerMessage(EventId = 40263, Level = LogLevel.Warning, Message = "EncinaAmazonSQSOptions '{OptionsName}' relaxes endpoint validation (AllowInsecureHttp={AllowInsecureHttp}, AllowLocalEndpoints={AllowLocalEndpoints}); use only for local development")]
    public static partial void EndpointValidationRelaxed(ILogger logger, string optionsName, bool allowInsecureHttp, bool allowLocalEndpoints);
}
