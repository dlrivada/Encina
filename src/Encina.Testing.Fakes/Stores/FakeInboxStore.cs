using System.Collections.Concurrent;
using Encina.Messaging.Inbox;
using Encina.Testing.Fakes.Models;
using LanguageExt;
using static Encina.Testing.Fakes.Stores.UtcInstants;
using static LanguageExt.Prelude;

namespace Encina.Testing.Fakes.Stores;

/// <summary>
/// Thread-safe in-memory implementation of <see cref="IInboxStore"/> for testing.
/// </summary>
/// <remarks>
/// <para>
/// Provides full implementation of the inbox store interface using an in-memory
/// concurrent dictionary. All operations are synchronous but return completed tasks
/// for interface compatibility.
/// </para>
/// </remarks>
public sealed class FakeInboxStore : IInboxStore
{
    private readonly ConcurrentDictionary<string, FakeInboxMessage> _messages = new();
    private readonly ConcurrentBag<IInboxMessage> _addedMessages = new();
    private readonly ConcurrentBag<string> _processedMessageIds = new();
    private readonly ConcurrentBag<string> _failedMessageIds = new();
    private readonly ConcurrentBag<string> _removedMessageIds = new();
    private readonly object _lock = new();
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="FakeInboxStore"/> class.
    /// </summary>
    /// <param name="timeProvider">Optional time provider for controlling time in tests. Defaults to <see cref="TimeProvider.System"/>.</param>
    public FakeInboxStore(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// Gets a snapshot of all messages currently in the store.
    /// </summary>
    /// <returns>A point-in-time copy of all messages.</returns>
    public IReadOnlyCollection<FakeInboxMessage> GetMessages() => _messages.Values.ToList().AsReadOnly();

    /// <summary>
    /// Gets a snapshot of all messages that have been added (for verification).
    /// </summary>
    /// <returns>A point-in-time copy of added messages.</returns>
    public IReadOnlyList<IInboxMessage> GetAddedMessages() => _addedMessages.ToList().AsReadOnly();

    /// <summary>
    /// Gets a snapshot of the IDs of messages that have been marked as processed.
    /// </summary>
    /// <returns>A point-in-time copy of processed message IDs.</returns>
    public IReadOnlyList<string> GetProcessedMessageIds() => _processedMessageIds.ToList().AsReadOnly();

    /// <summary>
    /// Gets a snapshot of the IDs of messages that have been marked as failed.
    /// </summary>
    /// <returns>A point-in-time copy of failed message IDs.</returns>
    public IReadOnlyList<string> GetFailedMessageIds() => _failedMessageIds.ToList().AsReadOnly();

    /// <summary>
    /// Gets a snapshot of the IDs of messages that have been removed.
    /// </summary>
    /// <returns>A point-in-time copy of removed message IDs.</returns>
    public IReadOnlyList<string> GetRemovedMessageIds() => _removedMessageIds.ToList().AsReadOnly();

    /// <summary>
    /// Gets the number of times <see cref="SaveChangesAsync"/> was called.
    /// </summary>
    public int SaveChangesCallCount { get; private set; }

    /// <inheritdoc />
    public Task<Either<EncinaError, Option<IInboxMessage>>> GetMessageAsync(string messageId, CancellationToken cancellationToken = default)
    {
        _messages.TryGetValue(messageId, out var message);
        var option = message is not null
            ? Option<IInboxMessage>.Some(message)
            : Option<IInboxMessage>.None;
        return Task.FromResult<Either<EncinaError, Option<IInboxMessage>>>(option);
    }

    /// <inheritdoc />
    /// <remarks>
    /// The stored instants are normalized to UTC: a <see cref="DateTimeKind.Local"/> one becomes its UTC equivalent
    /// and an <see cref="DateTimeKind.Unspecified"/> one is taken as UTC. A <see cref="FakeInboxMessage"/> argument is
    /// stored itself, so it is changed in place; any other implementation is copied and left unchanged.
    /// </remarks>
    public Task<Either<EncinaError, Unit>> AddAsync(IInboxMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var fakeMessage = message as FakeInboxMessage ?? new FakeInboxMessage
        {
            MessageId = message.MessageId,
            RequestType = message.RequestType,
            Response = message.Response,
            ErrorMessage = message.ErrorMessage,
            ReceivedAtUtc = message.ReceivedAtUtc,
            ProcessedAtUtc = message.ProcessedAtUtc,
            ExpiresAtUtc = message.ExpiresAtUtc,
            RetryCount = message.RetryCount,
            NextRetryAtUtc = message.NextRetryAtUtc
        };

        fakeMessage.ReceivedAtUtc = ToUtc(fakeMessage.ReceivedAtUtc);
        fakeMessage.ProcessedAtUtc = ToUtc(fakeMessage.ProcessedAtUtc);
        fakeMessage.ExpiresAtUtc = ToUtc(fakeMessage.ExpiresAtUtc);
        fakeMessage.NextRetryAtUtc = ToUtc(fakeMessage.NextRetryAtUtc);

        _messages[fakeMessage.MessageId] = fakeMessage;

        lock (_lock)
        {
            _addedMessages.Add(fakeMessage.Clone());
        }

        return Task.FromResult<Either<EncinaError, Unit>>(Right(unit));
    }

    /// <inheritdoc />
    public Task<Either<EncinaError, Unit>> MarkAsProcessedAsync(string messageId, string response, CancellationToken cancellationToken = default)
    {
        if (_messages.TryGetValue(messageId, out var message))
        {
            message.ProcessedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
            message.Response = response;
            message.ErrorMessage = null;

            lock (_lock)
            {
                _processedMessageIds.Add(messageId);
            }
        }

        return Task.FromResult<Either<EncinaError, Unit>>(Right(unit));
    }

    /// <inheritdoc />
    public Task<Either<EncinaError, Unit>> CacheHandlerErrorAsync(string messageId, string response, CancellationToken cancellationToken = default)
    {
        if (_messages.TryGetValue(messageId, out var message))
        {
            message.ProcessedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
            message.Response = response;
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
        string messageId,
        string errorMessage,
        DateTime? nextRetryAtUtc,
        CancellationToken cancellationToken = default)
    {
        if (_messages.TryGetValue(messageId, out var message))
        {
            message.ErrorMessage = errorMessage;
            message.NextRetryAtUtc = ToUtc(nextRetryAtUtc);
            message.RetryCount++;

            lock (_lock)
            {
                _failedMessageIds.Add(messageId);
            }
        }

        return Task.FromResult<Either<EncinaError, Unit>>(Right(unit));
    }

    /// <inheritdoc />
    public Task<Either<EncinaError, IEnumerable<IInboxMessage>>> GetExpiredMessagesAsync(
        int batchSize,
        CancellationToken cancellationToken = default)
    {
        var expiredMessages = _messages.Values
            .Where(m => m.IsExpired())
            .Take(batchSize)
            .Cast<IInboxMessage>()
            .ToList();

        return Task.FromResult<Either<EncinaError, IEnumerable<IInboxMessage>>>(expiredMessages);
    }

    /// <inheritdoc />
    public Task<Either<EncinaError, Unit>> RemoveExpiredMessagesAsync(
        IEnumerable<string> messageIds,
        CancellationToken cancellationToken = default)
    {
        foreach (var messageId in messageIds)
        {
            if (_messages.TryRemove(messageId, out _))
            {
                lock (_lock)
                {
                    _removedMessageIds.Add(messageId);
                }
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
    public FakeInboxMessage? GetMessage(string messageId) =>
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
            _removedMessageIds.Clear();
            SaveChangesCallCount = 0;
        }
    }

    /// <summary>
    /// Checks if a message with the given ID has already been processed.
    /// </summary>
    /// <param name="messageId">The message ID to check.</param>
    /// <returns>True if the message exists and is processed.</returns>
    public bool IsMessageProcessed(string messageId) =>
        _messages.TryGetValue(messageId, out var message) && message.IsProcessed;
}
