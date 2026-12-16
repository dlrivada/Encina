using Microsoft.Extensions.Logging;

namespace Encina.MongoDB;

/// <summary>
/// High-performance logging methods using LoggerMessage source generators.
/// </summary>
internal static partial class Log
{
    // MongoDbIndexCreator: EventIds 20250-20255
    [LoggerMessage(EventId = 20250, Level = LogLevel.Information, Message = "MongoDB indexes created successfully")]
    public static partial void IndexesCreatedSuccessfully(ILogger logger);

    [LoggerMessage(EventId = 20251, Level = LogLevel.Error, Message = "Failed to create MongoDB indexes")]
    public static partial void FailedToCreateIndexes(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 20252, Level = LogLevel.Debug, Message = "Created outbox indexes")]
    public static partial void CreatedOutboxIndexes(ILogger logger);

    [LoggerMessage(EventId = 20253, Level = LogLevel.Debug, Message = "Created inbox indexes")]
    public static partial void CreatedInboxIndexes(ILogger logger);

    [LoggerMessage(EventId = 20254, Level = LogLevel.Debug, Message = "Created saga indexes")]
    public static partial void CreatedSagaIndexes(ILogger logger);

    [LoggerMessage(EventId = 20255, Level = LogLevel.Debug, Message = "Created scheduling indexes")]
    public static partial void CreatedSchedulingIndexes(ILogger logger);

    // OutboxStoreMongoDB: EventIds 20256-20261
    [LoggerMessage(EventId = 20256, Level = LogLevel.Debug, Message = "Added outbox message {MessageId}")]
    public static partial void AddedOutboxMessage(ILogger logger, Guid messageId);

    [LoggerMessage(EventId = 20257, Level = LogLevel.Debug, Message = "Retrieved {Count} pending outbox messages")]
    public static partial void RetrievedPendingOutboxMessages(ILogger logger, int count);

    [LoggerMessage(EventId = 20258, Level = LogLevel.Debug, Message = "Marked outbox message {MessageId} as processed")]
    public static partial void MarkedOutboxMessageAsProcessed(ILogger logger, Guid messageId);

    [LoggerMessage(EventId = 20259, Level = LogLevel.Warning, Message = "Outbox message {MessageId} not found for marking as processed")]
    public static partial void OutboxMessageNotFoundForProcessed(ILogger logger, Guid messageId);

    [LoggerMessage(EventId = 20260, Level = LogLevel.Debug, Message = "Marked outbox message {MessageId} as failed: {ErrorMessage}")]
    public static partial void MarkedOutboxMessageAsFailed(ILogger logger, Guid messageId, string errorMessage);

    [LoggerMessage(EventId = 20261, Level = LogLevel.Warning, Message = "Outbox message {MessageId} not found for marking as failed")]
    public static partial void OutboxMessageNotFoundForFailed(ILogger logger, Guid messageId);

    // InboxStoreMongoDB: EventIds 20262-20270
    [LoggerMessage(EventId = 20262, Level = LogLevel.Debug, Message = "Added inbox message {MessageId}")]
    public static partial void AddedInboxMessage(ILogger logger, string messageId);

    [LoggerMessage(EventId = 20263, Level = LogLevel.Debug, Message = "Found inbox message {MessageId}")]
    public static partial void FoundInboxMessage(ILogger logger, string messageId);

    [LoggerMessage(EventId = 20264, Level = LogLevel.Debug, Message = "Marked inbox message {MessageId} as processed")]
    public static partial void MarkedInboxMessageAsProcessed(ILogger logger, string messageId);

    [LoggerMessage(EventId = 20265, Level = LogLevel.Warning, Message = "Inbox message {MessageId} not found for marking as processed")]
    public static partial void InboxMessageNotFoundForProcessed(ILogger logger, string messageId);

    [LoggerMessage(EventId = 20266, Level = LogLevel.Debug, Message = "Cleaned up {Count} expired inbox messages")]
    public static partial void CleanedUpExpiredInboxMessages(ILogger logger, long count);

    [LoggerMessage(EventId = 20267, Level = LogLevel.Warning, Message = "Inbox message {MessageId} not found for marking as failed")]
    public static partial void InboxMessageNotFoundForFailed(ILogger logger, string messageId);

    [LoggerMessage(EventId = 20268, Level = LogLevel.Debug, Message = "Marked inbox message {MessageId} as failed: {ErrorMessage}")]
    public static partial void MarkedInboxMessageAsFailed(ILogger logger, string messageId, string errorMessage);

    [LoggerMessage(EventId = 20269, Level = LogLevel.Debug, Message = "Retrieved {Count} expired inbox messages")]
    public static partial void RetrievedExpiredInboxMessages(ILogger logger, int count);

    [LoggerMessage(EventId = 20270, Level = LogLevel.Debug, Message = "Removed {Count} expired inbox messages")]
    public static partial void RemovedExpiredInboxMessages(ILogger logger, long count);

    // SagaStoreMongoDB: EventIds 20271-20285
    [LoggerMessage(EventId = 20271, Level = LogLevel.Debug, Message = "Created saga {SagaId} of type {SagaType}")]
    public static partial void CreatedSaga(ILogger logger, Guid sagaId, string sagaType);

    [LoggerMessage(EventId = 20272, Level = LogLevel.Debug, Message = "Retrieved saga {SagaId}")]
    public static partial void RetrievedSaga(ILogger logger, Guid sagaId);

    [LoggerMessage(EventId = 20273, Level = LogLevel.Debug, Message = "Saga {SagaId} not found")]
    public static partial void SagaNotFound(ILogger logger, Guid sagaId);

    [LoggerMessage(EventId = 20274, Level = LogLevel.Debug, Message = "Updated saga {SagaId} state to step {CurrentStep}")]
    public static partial void UpdatedSagaState(ILogger logger, Guid sagaId, int currentStep);

    [LoggerMessage(EventId = 20275, Level = LogLevel.Warning, Message = "Saga {SagaId} not found for state update")]
    public static partial void SagaNotFoundForStateUpdate(ILogger logger, Guid sagaId);

    [LoggerMessage(EventId = 20276, Level = LogLevel.Debug, Message = "Completed saga {SagaId}")]
    public static partial void CompletedSaga(ILogger logger, Guid sagaId);

    [LoggerMessage(EventId = 20277, Level = LogLevel.Warning, Message = "Saga {SagaId} not found for completion")]
    public static partial void SagaNotFoundForCompletion(ILogger logger, Guid sagaId);

    [LoggerMessage(EventId = 20279, Level = LogLevel.Warning, Message = "Saga {SagaId} not found for failure")]
    public static partial void SagaNotFoundForFailure(ILogger logger, Guid sagaId);

    [LoggerMessage(EventId = 20280, Level = LogLevel.Debug, Message = "Compensating saga {SagaId}")]
    public static partial void CompensatingSaga(ILogger logger, Guid sagaId);

    [LoggerMessage(EventId = 20281, Level = LogLevel.Warning, Message = "Saga {SagaId} not found for compensation")]
    public static partial void SagaNotFoundForCompensation(ILogger logger, Guid sagaId);

    [LoggerMessage(EventId = 20282, Level = LogLevel.Debug, Message = "Compensated saga {SagaId}")]
    public static partial void CompensatedSaga(ILogger logger, Guid sagaId);

    [LoggerMessage(EventId = 20283, Level = LogLevel.Warning, Message = "Saga {SagaId} not found for compensated status")]
    public static partial void SagaNotFoundForCompensated(ILogger logger, Guid sagaId);

    [LoggerMessage(EventId = 20284, Level = LogLevel.Debug, Message = "Retrieved {Count} stuck sagas")]
    public static partial void RetrievedStuckSagas(ILogger logger, int count);

    [LoggerMessage(EventId = 20285, Level = LogLevel.Debug, Message = "Retrieved {Count} expired sagas")]
    public static partial void RetrievedExpiredSagas(ILogger logger, int count);

    // ScheduledMessageStoreMongoDB: EventIds 20286-20295
    [LoggerMessage(EventId = 20286, Level = LogLevel.Debug, Message = "Added scheduled message {MessageId} for {ScheduledAt}")]
    public static partial void AddedScheduledMessage(ILogger logger, Guid messageId, DateTime scheduledAt);

    [LoggerMessage(EventId = 20287, Level = LogLevel.Debug, Message = "Retrieved {Count} due scheduled messages")]
    public static partial void RetrievedDueScheduledMessages(ILogger logger, int count);

    [LoggerMessage(EventId = 20288, Level = LogLevel.Debug, Message = "Marked scheduled message {MessageId} as processed")]
    public static partial void MarkedScheduledMessageAsProcessed(ILogger logger, Guid messageId);

    [LoggerMessage(EventId = 20289, Level = LogLevel.Warning, Message = "Scheduled message {MessageId} not found for marking as processed")]
    public static partial void ScheduledMessageNotFoundForProcessed(ILogger logger, Guid messageId);

    [LoggerMessage(EventId = 20290, Level = LogLevel.Debug, Message = "Marked scheduled message {MessageId} as failed: {ErrorMessage}")]
    public static partial void MarkedScheduledMessageAsFailed(ILogger logger, Guid messageId, string errorMessage);

    [LoggerMessage(EventId = 20291, Level = LogLevel.Warning, Message = "Scheduled message {MessageId} not found for marking as failed")]
    public static partial void ScheduledMessageNotFoundForFailed(ILogger logger, Guid messageId);

    [LoggerMessage(EventId = 20292, Level = LogLevel.Debug, Message = "Rescheduled message {MessageId} for {NextScheduledAtUtc}")]
    public static partial void RescheduledMessage(ILogger logger, Guid messageId, DateTime nextScheduledAtUtc);

    [LoggerMessage(EventId = 20293, Level = LogLevel.Warning, Message = "Scheduled message {MessageId} not found for rescheduling")]
    public static partial void ScheduledMessageNotFoundForRescheduling(ILogger logger, Guid messageId);

    [LoggerMessage(EventId = 20294, Level = LogLevel.Debug, Message = "Cancelled scheduled message {MessageId}")]
    public static partial void CancelledScheduledMessage(ILogger logger, Guid messageId);

    [LoggerMessage(EventId = 20295, Level = LogLevel.Warning, Message = "Scheduled message {MessageId} not found for cancellation")]
    public static partial void ScheduledMessageNotFoundForCancellation(ILogger logger, Guid messageId);

    // Module Isolation: EventIds 20296-20299
    [LoggerMessage(EventId = 20296, Level = LogLevel.Warning, Message = "No module context available when accessing collection '{CollectionName}', falling back to base database")]
    public static partial void NoModuleContextFallingBackToBaseDatabase(ILogger logger, string collectionName);

    [LoggerMessage(EventId = 20297, Level = LogLevel.Debug, Message = "Using module database '{DatabaseName}' for module '{ModuleName}'")]
    public static partial void UsingModuleDatabase(ILogger logger, string databaseName, string moduleName);

    [LoggerMessage(EventId = 20298, Level = LogLevel.Information, Message = "Module isolation enabled with database-per-module strategy")]
    public static partial void ModuleIsolationEnabled(ILogger logger);

    [LoggerMessage(EventId = 20299, Level = LogLevel.Debug, Message = "Module database mapping: '{ModuleName}' -> '{DatabaseName}'")]
    public static partial void ModuleDatabaseMapping(ILogger logger, string moduleName, string databaseName);

    // AuditLogStoreMongoDB: EventIds 20300-20302
    [LoggerMessage(EventId = 20300, Level = LogLevel.Debug, Message = "Added audit log entry {EntryId} for {EntityType}:{EntityId}")]
    public static partial void AddedAuditLogEntry(ILogger logger, string entryId, string entityType, string entityId);

    [LoggerMessage(EventId = 20301, Level = LogLevel.Debug, Message = "Retrieved {Count} audit log entries for {EntityType}:{EntityId}")]
    public static partial void RetrievedAuditLogHistory(ILogger logger, int count, string entityType, string entityId);

    [LoggerMessage(EventId = 20302, Level = LogLevel.Debug, Message = "Created audit log indexes")]
    public static partial void CreatedAuditLogIndexes(ILogger logger);

    // OperationAuditStoreMongoDB (Operation Audit): EventIds 20303-20311
    [LoggerMessage(EventId = 20303, Level = LogLevel.Debug, Message = "Added operation audit entry {EntryId} for {EntityType}:{EntityId}")]
    public static partial void AddedOperationAuditEntry(ILogger logger, Guid entryId, string entityType, string? entityId);

    [LoggerMessage(EventId = 20304, Level = LogLevel.Debug, Message = "Created operation audit indexes")]
    public static partial void CreatedOperationAuditIndexes(ILogger logger);

    [LoggerMessage(EventId = 20305, Level = LogLevel.Error, Message = "Failed to record audit entry {EntryId}")]
    public static partial void FailedToRecordAuditEntry(ILogger logger, Exception exception, Guid entryId);

    [LoggerMessage(EventId = 20306, Level = LogLevel.Error, Message = "Failed to query audit entries by entity type {EntityType}")]
    public static partial void FailedToQueryAuditEntriesByEntity(ILogger logger, Exception exception, string entityType);

    [LoggerMessage(EventId = 20307, Level = LogLevel.Error, Message = "Failed to query audit entries by user {UserId}")]
    public static partial void FailedToQueryAuditEntriesByUser(ILogger logger, Exception exception, string userId);

    [LoggerMessage(EventId = 20308, Level = LogLevel.Error, Message = "Failed to query audit entries by correlation ID {CorrelationId}")]
    public static partial void FailedToQueryAuditEntriesByCorrelationId(ILogger logger, Exception exception, string correlationId);

    [LoggerMessage(EventId = 20309, Level = LogLevel.Error, Message = "Failed to execute audit query")]
    public static partial void FailedToExecuteAuditQuery(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 20310, Level = LogLevel.Information, Message = "Purged {Count} audit entries older than {OlderThanUtc}")]
    public static partial void PurgedAuditEntries(ILogger logger, int count, DateTime olderThanUtc);

    [LoggerMessage(EventId = 20311, Level = LogLevel.Error, Message = "Failed to purge audit entries older than {OlderThanUtc}")]
    public static partial void FailedToPurgeAuditEntries(ILogger logger, Exception exception, DateTime olderThanUtc);

    // MongoSessionAccessor (transactional outbox, #718): EventIds 20313-20314
    [LoggerMessage(EventId = 20313, Level = LogLevel.Error, Message = "MongoDB transactions are unavailable on a standalone server; the request fails closed ({ErrorCode})")]
    public static partial void TransactionsUnavailable(ILogger logger, string errorCode);

    [LoggerMessage(EventId = 20314, Level = LogLevel.Warning, Message = "MongoDB transaction ended with error label {ErrorLabel}")]
    public static partial void TransientTransactionLabel(ILogger logger, string errorLabel);

    // DeadLetterStoreMongoDB: EventIds 20315-20316
    [LoggerMessage(EventId = 20315, Level = LogLevel.Debug, Message = "Added dead letter message {MessageId} from {SourcePattern}")]
    public static partial void AddedDeadLetterMessage(ILogger logger, Guid messageId, string sourcePattern);

    [LoggerMessage(EventId = 20316, Level = LogLevel.Debug, Message = "Created dead letter indexes")]
    public static partial void CreatedDeadLetterIndexes(ILogger logger);

}
