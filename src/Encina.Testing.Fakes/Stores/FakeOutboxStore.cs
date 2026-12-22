using System.Collections.Concurrent;
using Encina.Messaging.Outbox;
using Encina.Testing.Fakes.Models;
using LanguageExt;
using static Encina.Testing.Fakes.Stores.UtcInstants;
using static LanguageExt.Prelude;

namespace Encina.Testing.Fakes.Stores;

/// <summary>
/// Thread-safe in-memory implementation of <see cref="IOutboxStore"/> for testing.
/// </summary>
/// <remarks>
/// <para>
/// Provides full implementation of the outbox store interface using an in-memory
/// concurrent dictionary. All operations are synchronous but return completed tasks
/// for interface compatibility.
/// </para>
/// <para>
/// This store tracks all operations for verification in tests:
/// <list type="bullet">
/// <item><description><see cref="GetAddedMessages"/>: All messages added to the store</description></item>
/// <item><description><see cref="GetProcessedMessageIds"/>: IDs of messages marked as processed</description></item>
/// <item><description><see cref="GetFailedMessageIds"/>: IDs of messages marked as failed</description></item>
/// </list>
/// </para>
/// </remarks>
public sealed class FakeOutboxStore : IOutboxStore
{
    private readonly ConcurrentDictionary<Guid, FakeOutboxMessage> _messages = new();
    private readonly ConcurrentBag<IOutboxMessage> _addedMessages = new();
    private readonly ConcurrentBag<Guid> _processedMessageIds = new();
    private readonly ConcurrentBag<Guid> _failedMessageIds = new();
    private readonly object _lock = new();
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="FakeOutboxStore"/> class.
    /// </summary>
    /// <param name="timeProvider">Optional time provider for controlling time in tests. Defaults to <see cref="TimeProvider.System"/>.</param>
    public FakeOutboxStore(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// Gets a snapshot of all messages currently in the store.
    /// </summary>
    /// <returns>A point-in-time copy of all messages.</returns>
    public IReadOnlyCollection<FakeOutboxMessage> GetMessages() => _messages.Values.ToList().AsReadOnly();

    /// <summary>
    /// Gets a snapshot of all messages that have been added (for verification).
    /// </summary>
    /// <returns>A point-in-time copy of added messages.</returns>
    public IReadOnlyList<IOutboxMessage> GetAddedMessages() => _addedMessages.ToList().AsReadOnly();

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
    /// Gets the number of times <see cref="SaveChangesAsync"/> was called.
    /// </summary>
    public int SaveChangesCallCount { get; private set; }

    /// <inheritdoc />
    /// <remarks>
    /// The stored instants are normalized to UTC: a <see cref="DateTimeKind.Local"/> one becomes its UTC equivalent
    /// and an <see cref="DateTimeKind.Unspecified"/> one is taken as UTC. A <see cref="FakeOutboxMessage"/> argument is
    /// stored itself, so it is changed in place; any other implementation is copied and left unchanged.
    /// </remarks>
    public Task<Either<EncinaError, Unit>> AddAsync(IOutboxMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var fakeMessage = message as FakeOutboxMessage ?? new FakeOutboxMessage
        {
            Id = message.Id,
            NotificationType = message.NotificationType,
            Content = message.Content,
            CreatedAtUtc = message.CreatedAtUtc,
            ProcessedAtUtc = message.ProcessedAtUtc,
            ErrorMessage = message.ErrorMessage,
            RetryCount = message.RetryCount,
            NextRetryAtUtc = message.NextRetryAtUtc
        };

        fakeMessage.CreatedAtUtc = ToUtc(fakeMessage.CreatedAtUtc);
        fakeMessage.ProcessedAtUtc = ToUtc(fakeMessage.ProcessedAtUtc);
        fakeMessage.NextRetryAtUtc = ToUtc(fakeMessage.NextRetryAtUtc);

        _messages[fakeMessage.Id] = fakeMessage;

        lock (_lock)
        {
            _addedMessages.Add(fakeMessage.Clone());
        }

        return Task.FromResult<Either<EncinaError, Unit>>(Right(unit));
    }

    /// <inheritdoc />
    public Task<Either<EncinaError, IEnumerable<IOutboxMessage>>> GetPendingMessagesAsync(
        int batchSize,
        int maxRetries,
        CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var pendingMessages = _messages.Values
            .Where(m => !m.IsProcessed &&
                        !m.IsDeadLettered(maxRetries) &&
                        (m.NextRetryAtUtc == null || m.NextRetryAtUtc <= now))
            .OrderBy(m => m.CreatedAtUtc)
            .Take(batchSize)
            .Cast<IOutboxMessage>()
            .ToList();

        return Task.FromResult<Either<EncinaError, IEnumerable<IOutboxMessage>>>(pendingMessages);
    }

    /// <inheritdoc />
    public Task<Either<EncinaError, Unit>> MarkAsProcessedAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        if (_messages.TryGetValue(messageId, out var message))
        {
            message.ProcessedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
            message.ErrorMessage = null;

            lock (_lock)
            {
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
        if (_messages.TryGetValue(messageId, out var message))
        {
            message.ErrorMessage = errorMessage;
            message.RetryCount++;
            message.NextRetryAtUtc = ToUtc(nextRetryAtUtc);

            lock (_lock)
            {
                _failedMessageIds.Add(messageId);
            }
        }

        return Task.FromResult<Either<EncinaError, Unit>>(Right(unit));
    }

    /// <inheritdoc />
    public Task<Either<EncinaError, Unit>> MarkAsExhaustedAsync(
        Guid messageId,
        string errorMessage,
        int maxRetries,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxRetries);

        if (_messages.TryGetValue(messageId, out var message))
        {
            message.ErrorMessage = errorMessage;
            message.RetryCount = Math.Max(message.RetryCount + 1, maxRetries);
            message.NextRetryAtUtc = null;

            lock (_lock)
            {
                _failedMessageIds.Add(messageId);
            }
        }

        return Task.FromResult<Either<EncinaError, Unit>>(Right(unit));
    }

    /// <inheritdoc />
    public Task<Either<EncinaError, int>> GetPendingCountAsync(int maxRetries, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxRetries);

        var count = _messages.Values.Count(m => m.ProcessedAtUtc is null && m.RetryCount < maxRetries);
        return Task.FromResult<Either<EncinaError, int>>(count);
    }

    /// <inheritdoc />
    public Task<Either<EncinaError, int>> GetExhaustedCountAsync(int maxRetries, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxRetries);

        var count = _messages.Values.Count(m => IsExhausted(m, maxRetries));
        return Task.FromResult<Either<EncinaError, int>>(count);
    }

    /// <inheritdoc />
    public Task<Either<EncinaError, int>> RequeueExhaustedAsync(
        int maxRetries,
        IReadOnlyCollection<Guid>? messageIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxRetries);

        var requested = messageIds?.ToHashSet();
        var requeued = 0;

        foreach (var message in _messages.Values)
        {
            if (!IsExhausted(message, maxRetries) || (requested is not null && !requested.Contains(message.Id)))
            {
                continue;
            }

            message.RetryCount = 0;
            message.NextRetryAtUtc = null;
            message.ErrorMessage = null;
            requeued++;
        }

        return Task.FromResult<Either<EncinaError, int>>(requeued);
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
    public FakeOutboxMessage? GetMessage(Guid messageId) =>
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
            SaveChangesCallCount = 0;
        }
    }

    /// <summary>
    /// Clears only the tracking collections while leaving persisted messages intact.
    /// </summary>
    /// <remarks>
    /// Use this method to reset tracking state (AddedMessages, ProcessedMessageIds, FailedMessageIds)
    /// without removing the actual messages from the store. This is useful for setting up
    /// "historical" messages in tests where the tracking should start fresh.
    /// </remarks>
    public void ClearTracking()
    {
        lock (_lock)
        {
            _addedMessages.Clear();
            _processedMessageIds.Clear();
            _failedMessageIds.Clear();
            SaveChangesCallCount = 0;
        }
    }

    /// <summary>
    /// Verifies that a message was added with the specified notification type.
    /// </summary>
    /// <param name="notificationType">The notification type to look for.</param>
    /// <returns>True if a message with the specified type was added.</returns>
    public bool WasMessageAdded(string notificationType)
    {
        lock (_lock)
        {
            return _addedMessages.Any(m => m.NotificationType == notificationType);
        }
    }

    /// <summary>
    /// Verifies that a message was added with the specified notification type.
    /// </summary>
    /// <typeparam name="TNotification">The notification type to look for.</typeparam>
    /// <returns>True if a message with the specified type was added.</returns>
    public bool WasMessageAdded<TNotification>()
    {
        lock (_lock)
        {
            return _addedMessages.Any(m => m.NotificationType == typeof(TNotification).FullName);
        }
    }

    // Same predicate as the database stores: not processed and no retries left.
    private static bool IsExhausted(FakeOutboxMessage message, int maxRetries)
        => message.ProcessedAtUtc is null && message.RetryCount >= maxRetries;
}
