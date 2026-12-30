using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Encina.Cdc;

/// <summary>
/// High-performance logging methods using LoggerMessage source generators
/// for CDC processing infrastructure.
/// </summary>
/// <remarks>
/// This class uses source generators to create optimized logging methods.
/// Excluded from code coverage as the generated code is boilerplate.
/// </remarks>
[ExcludeFromCodeCoverage]
internal static partial class CdcLog
{
    // =========================================================================
    // CDC Processor Lifecycle (EventIds 11812-11818)
    // =========================================================================

    /// <summary>Logs when the CDC processor is disabled.</summary>
    [LoggerMessage(
        EventId = 11812,
        Level = LogLevel.Information,
        Message = "CDC processor is disabled")]
    public static partial void ProcessorDisabled(ILogger logger);

    /// <summary>Logs when the CDC processor starts.</summary>
    [LoggerMessage(
        EventId = 11813,
        Level = LogLevel.Information,
        Message = "CDC processor started. PollingInterval: {PollingInterval}, BatchSize: {BatchSize}")]
    public static partial void ProcessorStarted(
        ILogger logger,
        TimeSpan pollingInterval,
        int batchSize);

    /// <summary>Logs when the CDC processor stops gracefully.</summary>
    [LoggerMessage(
        EventId = 11814,
        Level = LogLevel.Information,
        Message = "CDC processor stopped")]
    public static partial void ProcessorStopped(ILogger logger);

    /// <summary>Logs when processing a batch of change events.</summary>
    [LoggerMessage(
        EventId = 11815,
        Level = LogLevel.Debug,
        Message = "Processing {Count} change events from connector '{ConnectorId}'")]
    public static partial void ProcessingChangeEvents(
        ILogger logger,
        int count,
        string connectorId);

    /// <summary>Logs when a batch of change events has been processed.</summary>
    [LoggerMessage(
        EventId = 11816,
        Level = LogLevel.Information,
        Message = "Processed {SuccessCount}/{TotalCount} change events (Failed: {FailureCount}) from connector '{ConnectorId}'")]
    public static partial void ProcessedChangeEvents(
        ILogger logger,
        int successCount,
        int totalCount,
        int failureCount,
        string connectorId);

    /// <summary>Logs when an error occurs during CDC processing.</summary>
    [LoggerMessage(
        EventId = 11817,
        Level = LogLevel.Error,
        Message = "Error processing CDC change events from connector '{ConnectorId}'")]
    public static partial void ErrorProcessingChangeEvents(
        ILogger logger,
        Exception exception,
        string connectorId);

    /// <summary>Logs when retrying after a transient failure.</summary>
    [LoggerMessage(
        EventId = 11818,
        Level = LogLevel.Warning,
        Message = "CDC processing error for connector '{ConnectorId}'. Retry {RetryCount}/{MaxRetries} after {Delay}")]
    public static partial void RetryingAfterError(
        ILogger logger,
        Exception? exception,
        string connectorId,
        int retryCount,
        int maxRetries,
        TimeSpan delay);

    // =========================================================================
    // CDC Dispatcher (EventIds 11819-11823)
    // =========================================================================

    /// <summary>Logs when dispatching a change event to a handler.</summary>
    [LoggerMessage(
        EventId = 11819,
        Level = LogLevel.Debug,
        Message = "Dispatching {Operation} event for table '{TableName}' to handler '{HandlerType}'")]
    public static partial void DispatchingChangeEvent(
        ILogger logger,
        ChangeOperation operation,
        string tableName,
        string handlerType);

    /// <summary>Logs when no handler is found for a table.</summary>
    [LoggerMessage(
        EventId = 11820,
        Level = LogLevel.Warning,
        Message = "No handler registered for table '{TableName}'. Skipping {Operation} event")]
    public static partial void NoHandlerForTable(
        ILogger logger,
        string tableName,
        ChangeOperation operation);

    /// <summary>Logs when a handler fails to process a change event.</summary>
    [LoggerMessage(
        EventId = 11821,
        Level = LogLevel.Error,
        Message = "Handler '{HandlerType}' failed to process {Operation} event for table '{TableName}'")]
    public static partial void HandlerFailed(
        ILogger logger,
        Exception exception,
        string handlerType,
        ChangeOperation operation,
        string tableName);

    /// <summary>Logs when deserialization of a change event fails.</summary>
    [LoggerMessage(
        EventId = 11822,
        Level = LogLevel.Error,
        Message = "Failed to deserialize {Operation} event for table '{TableName}' to type '{TargetType}'")]
    public static partial void DeserializationFailed(
        ILogger logger,
        Exception exception,
        ChangeOperation operation,
        string tableName,
        string targetType);

    /// <summary>Logs when a change event is successfully dispatched.</summary>
    [LoggerMessage(
        EventId = 11823,
        Level = LogLevel.Debug,
        Message = "Successfully dispatched {Operation} event for table '{TableName}'")]
    public static partial void DispatchedChangeEvent(
        ILogger logger,
        ChangeOperation operation,
        string tableName);

    // =========================================================================
    // CDC Position Tracking (EventIds 11824-11826)
    // =========================================================================

    /// <summary>Logs when a position is saved.</summary>
    [LoggerMessage(
        EventId = 11824,
        Level = LogLevel.Debug,
        Message = "Saved CDC position for connector '{ConnectorId}': {Position}")]
    public static partial void PositionSaved(
        ILogger logger,
        string connectorId,
        string position);

    /// <summary>Logs when a position is restored on startup.</summary>
    [LoggerMessage(
        EventId = 11825,
        Level = LogLevel.Information,
        Message = "Restored CDC position for connector '{ConnectorId}': {Position}")]
    public static partial void PositionRestored(
        ILogger logger,
        string connectorId,
        string position);

    /// <summary>Logs when no saved position is found.</summary>
    [LoggerMessage(
        EventId = 11826,
        Level = LogLevel.Information,
        Message = "No saved position found for connector '{ConnectorId}'. Starting from beginning")]
    public static partial void NoSavedPosition(
        ILogger logger,
        string connectorId);

    // =========================================================================
    // Sharded CDC Connector (EventIds 11827-11833)
    // =========================================================================

    /// <summary>Logs when the sharded CDC connector initializes.</summary>
    [LoggerMessage(
        EventId = 11827,
        Level = LogLevel.Information,
        Message = "Sharded CDC connector '{ConnectorId}' initialized with {ShardCount} shard(s): [{ShardIds}]")]
    public static partial void ShardedConnectorInitialized(
        ILogger logger,
        string connectorId,
        int shardCount,
        string shardIds);

    /// <summary>Logs when a per-shard CDC stream starts.</summary>
    [LoggerMessage(
        EventId = 11828,
        Level = LogLevel.Information,
        Message = "Started CDC stream for shard '{ShardId}' in connector '{ConnectorId}'")]
    public static partial void ShardStreamStarted(
        ILogger logger,
        string shardId,
        string connectorId);

    /// <summary>Logs when a per-shard CDC stream stops.</summary>
    [LoggerMessage(
        EventId = 11829,
        Level = LogLevel.Information,
        Message = "Stopped CDC stream for shard '{ShardId}' in connector '{ConnectorId}'")]
    public static partial void ShardStreamStopped(
        ILogger logger,
        string shardId,
        string connectorId);

    /// <summary>Logs when a per-shard CDC stream encounters an error.</summary>
    [LoggerMessage(
        EventId = 11830,
        Level = LogLevel.Error,
        Message = "CDC stream error for shard '{ShardId}' in connector '{ConnectorId}'")]
    public static partial void ShardStreamError(
        ILogger logger,
        Exception exception,
        string shardId,
        string connectorId);

    /// <summary>Logs when a shard connector is added dynamically.</summary>
    [LoggerMessage(
        EventId = 11831,
        Level = LogLevel.Information,
        Message = "Added CDC connector for shard '{ShardId}' in connector '{ConnectorId}'")]
    public static partial void ShardConnectorAdded(
        ILogger logger,
        string shardId,
        string connectorId);

    /// <summary>Logs when a shard connector is removed dynamically.</summary>
    [LoggerMessage(
        EventId = 11832,
        Level = LogLevel.Information,
        Message = "Removed CDC connector for shard '{ShardId}' in connector '{ConnectorId}'")]
    public static partial void ShardConnectorRemoved(
        ILogger logger,
        string shardId,
        string connectorId);

    /// <summary>Logs when the sharded CDC connector is disposed.</summary>
    [LoggerMessage(
        EventId = 11833,
        Level = LogLevel.Information,
        Message = "Sharded CDC connector '{ConnectorId}' disposed")]
    public static partial void ShardedConnectorDisposed(
        ILogger logger,
        string connectorId);

    // =========================================================================
    // Sharded CDC Processor (EventIds 11834-11837)
    // =========================================================================

    /// <summary>Logs when the sharded CDC processor starts.</summary>
    [LoggerMessage(
        EventId = 11834,
        Level = LogLevel.Information,
        Message = "Sharded CDC processor started. PollingInterval: {PollingInterval}, BatchSize: {BatchSize}")]
    public static partial void ShardedProcessorStarted(
        ILogger logger,
        TimeSpan pollingInterval,
        int batchSize);

    /// <summary>Logs when the sharded CDC processor stops gracefully.</summary>
    [LoggerMessage(
        EventId = 11835,
        Level = LogLevel.Information,
        Message = "Sharded CDC processor stopped")]
    public static partial void ShardedProcessorStopped(ILogger logger);

    /// <summary>Logs when a batch of sharded change events has been processed.</summary>
    [LoggerMessage(
        EventId = 11836,
        Level = LogLevel.Information,
        Message = "Sharded CDC processed {SuccessCount}/{TotalCount} events (Failed: {FailureCount}) from connector '{ConnectorId}'")]
    public static partial void ShardedProcessedChangeEvents(
        ILogger logger,
        int successCount,
        int totalCount,
        int failureCount,
        string connectorId);

    /// <summary>Logs when a per-shard CDC position is saved.</summary>
    [LoggerMessage(
        EventId = 11837,
        Level = LogLevel.Debug,
        Message = "Saved sharded CDC position for shard '{ShardId}' connector '{ConnectorId}': {Position}")]
    public static partial void ShardPositionSaved(
        ILogger logger,
        string shardId,
        string connectorId,
        string position);

    // =========================================================================
    // Sharded CDC Observability (EventIds 11838-11842)
    // =========================================================================

    /// <summary>Logs when a shard CDC connector starts capturing changes.</summary>
    [LoggerMessage(
        EventId = 11838,
        Level = LogLevel.Information,
        Message = "Shard CDC connector started for shard '{ShardId}' in connector '{ConnectorId}'")]
    public static partial void ShardCdcConnectorStarted(
        ILogger logger,
        string shardId,
        string connectorId);

    /// <summary>Logs when a shard CDC connector stops capturing changes.</summary>
    [LoggerMessage(
        EventId = 11839,
        Level = LogLevel.Information,
        Message = "Shard CDC connector stopped for shard '{ShardId}' in connector '{ConnectorId}'")]
    public static partial void ShardCdcConnectorStopped(
        ILogger logger,
        string shardId,
        string connectorId);

    /// <summary>Logs when a shard's replication lag exceeds the configured threshold.</summary>
    [LoggerMessage(
        EventId = 11840,
        Level = LogLevel.Warning,
        Message = "Shard CDC lag exceeded threshold for shard '{ShardId}' in connector '{ConnectorId}'. Current lag: {LagMs}ms, Threshold: {ThresholdMs}ms")]
    public static partial void ShardCdcLagExceeded(
        ILogger logger,
        string shardId,
        string connectorId,
        double lagMs,
        double thresholdMs);

    /// <summary>Logs when a shard CDC position is checkpointed to persistent storage.</summary>
    [LoggerMessage(
        EventId = 11841,
        Level = LogLevel.Debug,
        Message = "Shard CDC position checkpointed for shard '{ShardId}' in connector '{ConnectorId}': {Position}")]
    public static partial void ShardCdcPositionCheckpointed(
        ILogger logger,
        string shardId,
        string connectorId,
        string position);

    /// <summary>Logs when the shard topology changes (shards added or removed).</summary>
    [LoggerMessage(
        EventId = 11842,
        Level = LogLevel.Information,
        Message = "Shard topology changed for connector '{ConnectorId}'. Active shards: {ActiveShardCount}. Added: [{AddedShardIds}], Removed: [{RemovedShardIds}]")]
    public static partial void ShardTopologyChanged(
        ILogger logger,
        string connectorId,
        int activeShardCount,
        string addedShardIds,
        string removedShardIds);

    // =========================================================================
    // CDC Dead Letter Queue (EventIds 11843-11846)
    // =========================================================================

    /// <summary>Logs when a failed event is persisted to the dead letter queue.</summary>
    [LoggerMessage(
        EventId = 11843,
        Level = LogLevel.Warning,
        Message = "Event for table '{TableName}' from connector '{ConnectorId}' moved to dead letter queue after {RetryCount} retries. Entry ID: {EntryId}")]
    public static partial void EventDeadLettered(
        ILogger logger,
        string tableName,
        string connectorId,
        int retryCount,
        Guid entryId);

    /// <summary>Logs when persisting to the dead letter queue itself fails.</summary>
    [LoggerMessage(
        EventId = 11844,
        Level = LogLevel.Error,
        Message = "Failed to write to the CDC dead letter queue for connector '{ConnectorId}' (error code {ErrorCode}). No position is saved past the failure; a failed change event stays held and is retried")]
    public static partial void DeadLetterStoreFailed(
        ILogger logger,
        Exception? exception,
        string connectorId,
        string errorCode);

    /// <summary>Logs when retries are exhausted and no dead letter queue is configured.</summary>
    [LoggerMessage(
        EventId = 11845,
        Level = LogLevel.Error,
        Message = "Retries exhausted for connector '{ConnectorId}' (error code {ErrorCode}) and no dead letter queue is configured. No position is saved past the failure; a failed change event stays held and is retried")]
    public static partial void RetriesExhaustedNoDeadLetter(
        ILogger logger,
        Exception? exception,
        string connectorId,
        string errorCode);

    /// <summary>Logs when a dead letter entry is resolved (replayed or discarded).</summary>
    [LoggerMessage(
        EventId = 11846,
        Level = LogLevel.Information,
        Message = "Dead letter entry '{EntryId}' from connector '{ConnectorId}' resolved as {ResolutionType}")]
    public static partial void DeadLetterResolved(
        ILogger logger,
        Guid entryId,
        string connectorId,
        string resolutionType);

    // =========================================================================
    // CDC Processor Failures (EventIds 11892-11893)
    // =========================================================================

    /// <summary>Logs when a change event cannot be read from the stream or dispatched.</summary>
    [LoggerMessage(
        EventId = 11892,
        Level = LogLevel.Error,
        Message = "Failed to read or dispatch a CDC change event for table '{TableName}' from connector '{ConnectorId}' (error code {ErrorCode})")]
    public static partial void ChangeEventFailed(
        ILogger logger,
        Exception? exception,
        string tableName,
        string connectorId,
        string errorCode);

    /// <summary>Logs when the position of a dead-lettered event cannot be saved.</summary>
    [LoggerMessage(
        EventId = 11893,
        Level = LogLevel.Error,
        Message = "Failed to save the CDC position of a dead-lettered event for connector '{ConnectorId}' (error code {ErrorCode})")]
    public static partial void PositionSaveFailed(
        ILogger logger,
        Exception? exception,
        string connectorId,
        string errorCode);
}
