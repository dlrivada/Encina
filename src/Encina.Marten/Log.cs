using Microsoft.Extensions.Logging;

namespace Encina.Marten;

/// <summary>
/// High-performance logging methods using LoggerMessage source generators.
/// <para>Event IDs: 11350-11366 (see <see cref="Encina.Diagnostics.EventIdRanges.Marten"/>).</para>
/// </summary>
internal static partial class Log
{
    // Aggregate Repository - Loading
    [LoggerMessage(EventId = 11350, Level = LogLevel.Debug, Message = "Loading aggregate {AggregateType} with ID {AggregateId}")]
    public static partial void LoadingAggregate(ILogger logger, string aggregateType, Guid aggregateId);

    [LoggerMessage(EventId = 11351, Level = LogLevel.Warning, Message = "Aggregate {AggregateType} with ID {AggregateId} not found")]
    public static partial void AggregateNotFound(ILogger logger, string aggregateType, Guid aggregateId);

    [LoggerMessage(EventId = 11352, Level = LogLevel.Debug, Message = "Loaded aggregate {AggregateType} with ID {AggregateId} at version {Version}")]
    public static partial void LoadedAggregate(ILogger logger, string aggregateType, Guid aggregateId, int version);

    [LoggerMessage(EventId = 11353, Level = LogLevel.Error, Message = "Error loading aggregate {AggregateType} with ID {AggregateId}")]
    public static partial void ErrorLoadingAggregate(ILogger logger, Exception exception, string aggregateType, Guid aggregateId);

    [LoggerMessage(EventId = 11354, Level = LogLevel.Debug, Message = "Loading aggregate {AggregateType} with ID {AggregateId} at version {Version}")]
    public static partial void LoadingAggregateAtVersion(ILogger logger, string aggregateType, Guid aggregateId, int version);

    // Aggregate Repository - Saving
    [LoggerMessage(EventId = 11355, Level = LogLevel.Debug, Message = "No uncommitted events for aggregate {AggregateType} with ID {AggregateId}")]
    public static partial void NoUncommittedEvents(ILogger logger, string aggregateType, Guid aggregateId);

    [LoggerMessage(EventId = 11356, Level = LogLevel.Debug, Message = "Saving {EventCount} events for aggregate {AggregateType} with ID {AggregateId}")]
    public static partial void SavingEvents(ILogger logger, int eventCount, string aggregateType, Guid aggregateId);

    [LoggerMessage(EventId = 11357, Level = LogLevel.Information, Message = "Saved {EventCount} events for aggregate {AggregateType} with ID {AggregateId}")]
    public static partial void SavedEvents(ILogger logger, int eventCount, string aggregateType, Guid aggregateId);

    [LoggerMessage(EventId = 11358, Level = LogLevel.Warning, Message = "Concurrency conflict saving aggregate {AggregateType} with ID {AggregateId}")]
    public static partial void ConcurrencyConflict(ILogger logger, Exception exception, string aggregateType, Guid aggregateId);

    [LoggerMessage(EventId = 11359, Level = LogLevel.Error, Message = "Error saving aggregate {AggregateType} with ID {AggregateId}")]
    public static partial void ErrorSavingAggregate(ILogger logger, Exception exception, string aggregateType, Guid aggregateId);

    // Aggregate Repository - Creating
    [LoggerMessage(EventId = 11360, Level = LogLevel.Debug, Message = "Creating aggregate {AggregateType} with ID {AggregateId} with {EventCount} events")]
    public static partial void CreatingAggregate(ILogger logger, string aggregateType, Guid aggregateId, int eventCount);

    [LoggerMessage(EventId = 11361, Level = LogLevel.Information, Message = "Created aggregate {AggregateType} with ID {AggregateId}")]
    public static partial void CreatedAggregate(ILogger logger, string aggregateType, Guid aggregateId);

    [LoggerMessage(EventId = 11362, Level = LogLevel.Warning, Message = "Stream already exists for aggregate {AggregateType} with ID {AggregateId}")]
    public static partial void StreamAlreadyExists(ILogger logger, Exception exception, string aggregateType, Guid aggregateId);

    [LoggerMessage(EventId = 11363, Level = LogLevel.Error, Message = "Error creating aggregate {AggregateType} with ID {AggregateId}")]
    public static partial void ErrorCreatingAggregate(ILogger logger, Exception exception, string aggregateType, Guid aggregateId);

    // Event Publishing Pipeline Behavior
    [LoggerMessage(EventId = 11364, Level = LogLevel.Debug, Message = "Publishing {EventCount} domain events after command {CommandType}")]
    public static partial void PublishingDomainEvents(ILogger logger, int eventCount, string commandType);

    [LoggerMessage(EventId = 11365, Level = LogLevel.Error, Message = "Failed to publish domain event {EventType}: {ErrorCode}")]
    public static partial void FailedToPublishDomainEvent(ILogger logger, string eventType, string errorCode);

    [LoggerMessage(EventId = 11366, Level = LogLevel.Information, Message = "Successfully published {EventCount} domain events after command {CommandType}")]
    public static partial void PublishedDomainEvents(ILogger logger, int eventCount, string commandType);
}
