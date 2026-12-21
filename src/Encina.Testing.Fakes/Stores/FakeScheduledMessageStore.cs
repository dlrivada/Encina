using System.Collections.Concurrent;
using Encina.Messaging.Scheduling;
using Encina.Testing.Fakes.Models;
using LanguageExt;
using static Encina.Testing.Fakes.Stores.UtcInstants;
using static LanguageExt.Prelude;

namespace Encina.Testing.Fakes.Stores;

/// <summary>
/// Thread-safe in-memory implementation of <see cref="IScheduledMessageStore"/> for testing.
/// </summary>
/// <remarks>
/// <para>
/// Provides full implementation of the scheduled message store interface using an in-memory
/// concurrent dictionary. All operations are synchronous but return completed tasks
/// for interface compatibility.
/// </para>
/// </remarks>
public sealed class FakeScheduledMessageStore : IScheduledMessageStore
{
    private readonly ConcurrentDictionary<Guid, FakeScheduledMessage> _messages = new();
    private readonly ConcurrentBag<IScheduledMessage> _addedMessages = new();
    private readonly ConcurrentBag<Guid> _processedMessageIds = new();
    private readonly ConcurrentBag<Guid> _failedMessageIds = new();
    private readonly ConcurrentBag<Guid> _cancelledMessageIds = new();
    private readonly ConcurrentBag<Guid> _rescheduledMessageIds = new();
    private readonly object _lock = new();
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="FakeScheduledMessageStore"/> class.
    /// </summary>
    /// <param name="timeProvider">Optional time provider for controlling time in tests. Defaults to <see cref="TimeProvider.System"/>.</param>
    public FakeScheduledMessageStore(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// Gets a snapshot of all messages currently in the store.
    /// </summary>
    /// <returns>A point-in-time copy of all messages.</returns>
    public IReadOnlyCollection<FakeScheduledMessage> GetMessages()
    {
        lock (_lock)
        {
            return _messages.Values.ToList().AsReadOnly();
        }
    }

    /// <summary>
    /// Gets a snapshot of all messages that have been added (for verification).
    /// </summary>
    /// <returns>A point-in-time copy of added messages.</returns>
    public IReadOnlyList<IScheduledMessage> GetAddedMessages() => _addedMessages.ToList().AsReadOnly();

    /// <summary>
    /// Gets a snapshot of the IDs of messages that have been marked as processed.
    /// </summary>
    /// <returns>A point-in-time copy of processed message IDs.</returns>
    public IReadOnlyList<Guid> GetProcessedMessageIds() => _processedMessageIds.ToList().AsReadOnly();

    /// <summary>
    /// Gets a snapshot of the IDs of messages that have been marked as failed.
    /// </summary>
    /// <returns>A point-in-time copy of failed message IDs.</returns>
    public IReadOnlyList<Guid> GetFailedMessageIds() => _failedMessageIds.ToList().AsReadOnly();

    /// <summary>
    /// Gets a snapshot of the IDs of messages that have been cancelled.
    /// </summary>
    /// <returns>A point-in-time copy of cancelled message IDs.</returns>
    public IReadOnlyList<Guid> GetCancelledMessageIds() => _cancelledMessageIds.ToList().AsReadOnly();

    /// <summary>
    /// Gets a snapshot of the IDs of messages that have been rescheduled.
    /// </summary>
    /// <returns>A point-in-time copy of rescheduled message IDs.</returns>
    public IReadOnlyList<Guid> GetRescheduledMessageIds() => _rescheduledMessageIds.ToList().AsReadOnly();

    /// <summary>
    /// Gets the number of times <see cref="SaveChangesAsync"/> was called.
    /// </summary>
    public int SaveChangesCallCount { get; private set; }

    /// <inheritdoc />
    /// <remarks>
    /// The stored instants are normalized to UTC: a <see cref="DateTimeKind.Local"/> one becomes its UTC equivalent
    /// and an <see cref="DateTimeKind.Unspecified"/> one is taken as UTC. A <see cref="FakeScheduledMessage"/> argument
    /// is stored itself, so it is changed in place; any other implementation is copied and left unchanged.
    /// </remarks>
    public Task<Either<EncinaError, Unit>> AddAsync(IScheduledMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var fakeMessage = message as FakeScheduledMessage ?? new FakeScheduledMessage
        {
            Id = message.Id,
            RequestType = message.RequestType,
            Content = message.Content,
            ScheduledAtUtc = message.ScheduledAtUtc,
            CreatedAtUtc = message.CreatedAtUtc,
            ProcessedAtUtc = message.ProcessedAtUtc,
            ErrorMessage = message.ErrorMessage,
            RetryCount = message.RetryCount,
            NextRetryAtUtc = message.NextRetryAtUtc,
            IsRecurring = message.IsRecurring,
            CronExpression = message.CronExpression,
            LastExecutedAtUtc = message.LastExecutedAtUtc
        };

        fakeMessage.ScheduledAtUtc = ToUtc(fakeMessage.ScheduledAtUtc);
        fakeMessage.CreatedAtUtc = ToUtc(fakeMessage.CreatedAtUtc);
        fakeMessage.ProcessedAtUtc = ToUtc(fakeMessage.ProcessedAtUtc);
        fakeMessage.NextRetryAtUtc = ToUtc(fakeMessage.NextRetryAtUtc);
        fakeMessage.LastExecutedAtUtc = ToUtc(fakeMessage.LastExecutedAtUtc);

        lock (_lock)
        {
            _messages[fakeMessage.Id] = fakeMessage;
            _addedMessages.Add(fakeMessage.Clone());
        }

        return Task.FromResult<Either<EncinaError, Unit>>(Right(unit));
    }

    /// <inheritdoc />
    public Task<Either<EncinaError, IEnumerable<IScheduledMessage>>> GetDueMessagesAsync(
        int batchSize,
        int maxRetries,
        CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var dueMessages = _messages.Values
            .Where(m => !m.IsProcessed &&
                        !m.IsCancelled &&
                        !m.IsDeadLettered(maxRetries) &&
                        m.ScheduledAtUtc <= now &&
                        (m.NextRetryAtUtc == null || m.NextRetryAtUtc <= now))
            .OrderBy(m => m.ScheduledAtUtc)
            .Take(batchSize)
            .Cast<IScheduledMessage>()
            .ToList();

        return Task.FromResult<Either<EncinaError, IEnumerable<IScheduledMessage>>>(dueMessages);
    }

    /// <inheritdoc />
    public Task<Either<EncinaError, Unit>> MarkAsProcessedAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            if (_messages.TryGetValue(messageId, out var message))
            {
                message.ProcessedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
                message.LastExecutedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
                message.ErrorMessage = null;
                _processedMessageIds.Add(messageId);
            }
        }

        return Task.FromResult<Either<EncinaError, Unit>>(Right(unit));
    }

    /// <inheritdoc />
    public Task<Either<EncinaError, Unit>> MarkAsFailedAsync(
        Guid messageId,
        string errorMessage,
        DateTime? nextRetryAtUtc,
        CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            if (_messages.TryGetValue(messageId, out var message))
            {
                message.ErrorMessage = errorMessage;
                message.RetryCount++;
                message.NextRetryAtUtc = ToUtc(nextRetryAtUtc);
                _failedMessageIds.Add(messageId);
            }
        }

        return Task.FromResult<Either<EncinaError, Unit>>(Right(unit));
    }

    /// <inheritdoc />
    public Task<Either<EncinaError, Unit>> RescheduleRecurringMessageAsync(
        Guid messageId,
        DateTime nextScheduledAtUtc,
        CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            if (_messages.TryGetValue(messageId, out var message))
            {
                message.ScheduledAtUtc = ToUtc(nextScheduledAtUtc);
                message.ProcessedAtUtc = null;
                message.ErrorMessage = null;
                message.RetryCount = 0;
                message.NextRetryAtUtc = null;
                _rescheduledMessageIds.Add(messageId);
            }
        }

        return Task.FromResult<Either<EncinaError, Unit>>(Right(unit));
    }

    /// <inheritdoc />
    public Task<Either<EncinaError, Unit>> CancelAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            if (_messages.TryGetValue(messageId, out var message))
            {
                message.IsCancelled = true;
                _cancelledMessageIds.Add(messageId);
            }
        }

        return Task.FromResult<Either<EncinaError, Unit>>(Right(unit));
    }

    /// <inheritdoc />
    public Task<Either<EncinaError, Unit>> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;
        return Task.FromResult<Either<EncinaError, Unit>>(Right(unit));
    }

    /// <summary>
    /// Gets a message by its ID.
    /// </summary>
    /// <param name="messageId">The message ID.</param>
    /// <returns>The message if found, otherwise null.</returns>
    public FakeScheduledMessage? GetMessage(Guid messageId) =>
        _messages.TryGetValue(messageId, out var message) ? message : null;

    /// <summary>
    /// Clears all messages and resets verification state.
    /// </summary>
    public void Clear()
    {
        lock (_lock)
        {
            _messages.Clear();
            _addedMessages.Clear();
            _processedMessageIds.Clear();
            _failedMessageIds.Clear();
            _cancelledMessageIds.Clear();
            _rescheduledMessageIds.Clear();
            SaveChangesCallCount = 0;
        }
    }

    /// <summary>
    /// Verifies that a message was scheduled with the specified request type.
    /// </summary>
    /// <param name="requestType">The request type to look for.</param>
    /// <returns>True if a message with the specified type was scheduled.</returns>
    public bool WasMessageScheduled(string requestType)
    {
        lock (_lock)
        {
            return _addedMessages.Any(m => m.RequestType == requestType);
        }
    }

    /// <summary>
    /// Verifies that a message was scheduled with the specified request type.
    /// </summary>
    /// <typeparam name="TRequest">The request type to look for.</typeparam>
    /// <returns>True if a message with the specified type was scheduled.</returns>
    public bool WasMessageScheduled<TRequest>()
    {
        var typeName = typeof(TRequest).FullName ?? typeof(TRequest).Name;
        lock (_lock)
        {
            return _addedMessages.Any(m => m.RequestType == typeName);
        }
    }
}
