using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Encina.EntityFrameworkCore;

/// <summary>
/// High-performance logging methods using LoggerMessage source generators.
/// </summary>
/// <remarks>
/// This class uses source generators to create optimized logging methods.
/// Excluded from code coverage as the generated code is boilerplate.
/// </remarks>
[ExcludeFromCodeCoverage]
internal static partial class Log
{
    // Transaction Pipeline Behavior (1-5)
    [LoggerMessage(EventId = 20162, Level = LogLevel.Debug, Message = "Request {RequestType} is already in a transaction, reusing existing transaction (CorrelationId: {CorrelationId})")]
    public static partial void ReusingExistingTransaction(ILogger logger, string requestType, string correlationId);

    [LoggerMessage(EventId = 20163, Level = LogLevel.Debug, Message = "Beginning transaction for request {RequestType} with isolation level {IsolationLevel} (CorrelationId: {CorrelationId})")]
    public static partial void BeginningTransaction(ILogger logger, string requestType, System.Data.IsolationLevel? isolationLevel, string correlationId);

    [LoggerMessage(EventId = 20164, Level = LogLevel.Debug, Message = "Committing transaction for request {RequestType} (CorrelationId: {CorrelationId})")]
    public static partial void CommittingTransaction(ILogger logger, string requestType, string correlationId);

    [LoggerMessage(EventId = 20165, Level = LogLevel.Warning, Message = "Rolling back transaction for request {RequestType} due to error: {ErrorCode} (CorrelationId: {CorrelationId})")]
    public static partial void RollingBackTransactionDueToError(ILogger logger, string requestType, string errorCode, string correlationId);

    [LoggerMessage(EventId = 20166, Level = LogLevel.Error, Message = "Rolling back transaction for request {RequestType} due to exception (CorrelationId: {CorrelationId})")]
    public static partial void RollingBackTransactionDueToException(ILogger logger, Exception exception, string requestType, string correlationId);

    // Inbox Pipeline Behavior (10-17)
    [LoggerMessage(EventId = 20167, Level = LogLevel.Warning, Message = "Idempotent request {RequestType} received without MessageId/IdempotencyKey (CorrelationId: {CorrelationId})")]
    public static partial void MissingIdempotencyKey(ILogger logger, string requestType, string correlationId);

    [LoggerMessage(EventId = 20168, Level = LogLevel.Debug, Message = "Processing idempotent request {RequestType} with MessageId {MessageId} (CorrelationId: {CorrelationId})")]
    public static partial void ProcessingIdempotentRequest(ILogger logger, string requestType, string messageId, string correlationId);

    [LoggerMessage(EventId = 20169, Level = LogLevel.Information, Message = "Returning cached response for duplicate message {MessageId} (CorrelationId: {CorrelationId})")]
    public static partial void ReturningCachedResponse(ILogger logger, string messageId, string correlationId);

    [LoggerMessage(EventId = 20170, Level = LogLevel.Warning, Message = "Message {MessageId} exceeded max retries ({MaxRetries}) (CorrelationId: {CorrelationId})")]
    public static partial void MaxRetriesExceeded(ILogger logger, string messageId, int maxRetries, string correlationId);

    [LoggerMessage(EventId = 20171, Level = LogLevel.Information, Message = "Successfully processed and cached message {MessageId} (CorrelationId: {CorrelationId})")]
    public static partial void ProcessedAndCachedMessage(ILogger logger, string messageId, string correlationId);

    [LoggerMessage(EventId = 20172, Level = LogLevel.Error, Message = "Error processing message {MessageId} (CorrelationId: {CorrelationId})")]
    public static partial void ErrorProcessingMessage(ILogger logger, Exception exception, string messageId, string correlationId);

    // Outbox Post Processor (20-23)
    [LoggerMessage(EventId = 20173, Level = LogLevel.Debug, Message = "Storing {Count} notifications in outbox for request {RequestType} (CorrelationId: {CorrelationId})")]
    public static partial void StoringNotificationsInOutbox(ILogger logger, int count, string requestType, string correlationId);

    [LoggerMessage(EventId = 20174, Level = LogLevel.Information, Message = "Stored {Count} notifications in outbox (CorrelationId: {CorrelationId})")]
    public static partial void StoredNotificationsInOutbox(ILogger logger, int count, string correlationId);

    [LoggerMessage(EventId = 20175, Level = LogLevel.Debug, Message = "Skipping outbox storage for {Count} notifications due to error: {ErrorCode} (CorrelationId: {CorrelationId})")]
    public static partial void SkippingOutboxStorageDueToError(ILogger logger, int count, string errorCode, string correlationId);

    // Outbox Processor: EventIds 20176-20184 were retired when the EF Core processor moved onto
    // Encina.Messaging.Outbox.OutboxProcessorBase, which logs through MessagingLog (11577-11583, 11708).
    // 20178 was then reused by the wiring start check below; 20176 and 20177 by the audit interceptor
    // (Auditing/AuditInterceptor.cs, once the audit log write of #2477 lands); 20179-20184 stay free.
    [LoggerMessage(EventId = 20178, Level = LogLevel.Warning, Message = "The audit and soft delete wiring of {ContextType} could not be checked at host start because its options or context could not be built; the interceptors are not verified")]
    public static partial void WiringCheckSkipped(ILogger logger, Type contextType, Exception exception);

    // Module Isolation (40-49)
    [LoggerMessage(EventId = 20185, Level = LogLevel.Error, Message = "Module isolation violation detected: Module '{ModuleName}' attempted to access unauthorized schemas [{UnauthorizedSchemas}]. Allowed schemas: [{AllowedSchemas}]")]
    public static partial void ModuleIsolationViolationDetected(ILogger logger, string moduleName, string unauthorizedSchemas, string allowedSchemas);

    [LoggerMessage(EventId = 20186, Level = LogLevel.Trace, Message = "Module '{ModuleName}' schema access validated. Accessed schemas: [{AccessedSchemas}]")]
    public static partial void ModuleSchemaAccessValidated(ILogger logger, string moduleName, string accessedSchemas);

    [LoggerMessage(EventId = 20187, Level = LogLevel.Debug, Message = "Setting module execution context to '{ModuleName}' for request {RequestType} (CorrelationId: {CorrelationId})")]
    public static partial void SettingModuleContext(ILogger logger, string moduleName, string requestType, string correlationId);

    [LoggerMessage(EventId = 20188, Level = LogLevel.Debug, Message = "Clearing module execution context after request {RequestType} (CorrelationId: {CorrelationId})")]
    public static partial void ClearingModuleContext(ILogger logger, string requestType, string correlationId);

    [LoggerMessage(EventId = 20189, Level = LogLevel.Debug, Message = "No module found for handler {HandlerType}, skipping module context (CorrelationId: {CorrelationId})")]
    public static partial void NoModuleFoundForHandler(ILogger logger, string handlerType, string correlationId);

    // Domain Event Dispatcher (50-59)
    [LoggerMessage(EventId = 20190, Level = LogLevel.Debug, Message = "Dispatching {EventCount} domain events after SaveChanges")]
    public static partial void DispatchingDomainEvents(ILogger logger, int eventCount);

    [LoggerMessage(EventId = 20191, Level = LogLevel.Debug, Message = "Domain event {EventType} (EventId: {EventId}) published successfully")]
    public static partial void DomainEventPublished(ILogger logger, string eventType, Guid eventId);

    [LoggerMessage(EventId = 20192, Level = LogLevel.Warning, Message = "Domain event {EventType} does not implement INotification, skipping")]
    public static partial void DomainEventNotNotification(ILogger logger, string eventType);

    [LoggerMessage(EventId = 20193, Level = LogLevel.Debug, Message = "Skipping non-INotification domain event {EventType}")]
    public static partial void SkippingNonNotificationEvent(ILogger logger, string eventType);

    [LoggerMessage(EventId = 20194, Level = LogLevel.Warning, Message = "Failed to publish domain event {EventType} (EventId: {EventId}): {ErrorCode}")]
    public static partial void DomainEventPublishFailed(ILogger logger, string eventType, Guid eventId, string errorCode);

    [LoggerMessage(EventId = 20195, Level = LogLevel.Error, Message = "Exception while publishing domain event {EventType} (EventId: {EventId})")]
    public static partial void DomainEventPublishException(ILogger logger, Exception exception, string eventType, Guid eventId);

    [LoggerMessage(EventId = 20196, Level = LogLevel.Information, Message = "Domain event dispatch completed, {RemainingCount} events remaining (if any, they were skipped)")]
    public static partial void DomainEventsDispatchCompleted(ILogger logger, int remainingCount);

    [LoggerMessage(EventId = 20197, Level = LogLevel.Debug, Message = "Pre-save event collection: {EventCount} domain events collected from change tracker")]
    public static partial void PreSaveEventCollected(ILogger logger, int eventCount);

    // Shared transaction accessor (20211-20212, #718)
    [LoggerMessage(EventId = 20211, Level = LogLevel.Warning, Message = "The transaction was refused because the context uses a retrying execution strategy ({StrategyType}); disable EnableRetryOnFailure for contexts that use the transactional outbox, or begin the transaction yourself")]
    public static partial void ExecutionStrategyRejectsTransaction(ILogger logger, string strategyType);

    [LoggerMessage(EventId = 20212, Level = LogLevel.Debug, Message = "Joined a transaction the application began (isolation level {IsolationLevel}); Encina will not commit it")]
    public static partial void ExternalTransactionJoined(ILogger logger, System.Data.IsolationLevel isolationLevel);
}
