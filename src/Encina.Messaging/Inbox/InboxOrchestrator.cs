using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Encina.Diagnostics;
using Encina.Messaging.DeadLetter;
using Encina.Messaging.Serialization;
using LanguageExt;
using Microsoft.Extensions.Logging;
using static LanguageExt.Prelude;

namespace Encina.Messaging.Inbox;

/// <summary>
/// Orchestrates the Inbox Pattern for idempotent message processing.
/// </summary>
/// <remarks>
/// <para>
/// This orchestrator contains all domain logic for the Inbox Pattern, delegating
/// persistence operations to <see cref="IInboxStore"/>. It ensures exactly-once
/// processing semantics by tracking processed messages.
/// </para>
/// <para>
/// <b>Processing Flow</b>:
/// <list type="number">
/// <item><description>Check if MessageId exists in context (required for idempotent requests)</description></item>
/// <item><description>Look up message in inbox by MessageId</description></item>
/// <item><description>If found and processed, return cached response</description></item>
/// <item><description>If not found, create inbox entry</description></item>
/// <item><description>Process request via callback</description></item>
/// <item><description>Store response in inbox</description></item>
/// </list>
/// </para>
/// </remarks>
public sealed class InboxOrchestrator
{
    // The longest client idempotency key the pipeline accepts (the length of the HTTP header limit).
    private const int MaxClientKeyLength = 255;

    // The error code of a processing attempt that threw.
    private const string InboxProcessingFailed = "inbox.processing_failed";

    private readonly IInboxStore _store;
    private readonly InboxOptions _options;
    private readonly ILogger<InboxOrchestrator> _logger;
    private readonly IInboxMessageFactory _messageFactory;
    private readonly IMessageSerializer _messageSerializer;
    private readonly TimeProvider _timeProvider;
    private readonly DeadLetterSourceCapture? _deadLetterCapture;
    private readonly MultiTenancyMarker? _tenancy;

    /// <summary>
    /// Initializes a new instance of the <see cref="InboxOrchestrator"/> class.
    /// </summary>
    /// <param name="store">The inbox store for persistence.</param>
    /// <param name="options">The inbox options.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="messageFactory">Factory to create inbox messages.</param>
    /// <param name="messageSerializer">The message serializer for response caching.</param>
    /// <param name="timeProvider">Optional time provider for testability.</param>
    /// <param name="deadLetterCapture">
    /// Optional dead letter capture, registered with the dead letter queue: while
    /// <c>DeadLetterOptions.IntegrateWithInbox</c> is on, the failed attempt that uses up
    /// <see cref="InboxOptions.MaxRetries"/> captures the request (keyed by the inbox message id), and a
    /// redelivery rejected afterwards captures it again idempotently, so a failed capture is repaired.
    /// </param>
    /// <param name="tenancy">
    /// The multi-tenancy marker, present when <c>AddEncinaTenancy</c> ran; when it is, a request with no tenant is
    /// refused with <see cref="InboxErrorCodes.TenantRequired"/>. Without it a request with no tenant is scoped to the
    /// fixed <see cref="InboxMessageKey.DefaultTenant"/>; a request that has a tenant always uses it.
    /// </param>
    public InboxOrchestrator(
        IInboxStore store,
        InboxOptions options,
        ILogger<InboxOrchestrator> logger,
        IInboxMessageFactory messageFactory,
        IMessageSerializer messageSerializer,
        TimeProvider? timeProvider = null,
        DeadLetterSourceCapture? deadLetterCapture = null,
        MultiTenancyMarker? tenancy = null)
    {
        _deadLetterCapture = deadLetterCapture;
        _tenancy = tenancy;
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(messageFactory);
        ArgumentNullException.ThrowIfNull(messageSerializer);

        _store = store;
        _options = options;
        _logger = logger;
        _messageFactory = messageFactory;
        _messageSerializer = messageSerializer;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// Processes a request idempotently using the Inbox Pattern.
    /// </summary>
    /// <typeparam name="TResponse">The response type.</typeparam>
    /// <param name="request">
    /// The request being processed; it is what the dead letter queue stores when the message uses up its retries.
    /// </param>
    /// <param name="messageId">
    /// The idempotency key the client sent. The store keeps the message under the key composed from it, the
    /// tenant, the runtime type of <paramref name="request"/> and, for a user identity, the user (see
    /// <see cref="InboxMessageKey"/>), not under this value.
    /// </param>
    /// <param name="requestType">The type of the request, stored as given.</param>
    /// <param name="correlationId">The correlation ID for logging.</param>
    /// <param name="metadata">
    /// Additional metadata to store; its tenant and, when its identity kind is a user, its user id scope the key.
    /// </param>
    /// <param name="processCallback">The callback to process the request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// The result of processing or the cached response. A <c>Left</c> with <see cref="ErrorCategory.InvalidRequest"/>
    /// before any store call when multi-tenancy is on and the request has no tenant
    /// (<see cref="InboxErrorCodes.TenantRequired"/>), a user identity carries no user id
    /// (<see cref="InboxErrorCodes.UserRequired"/>) or an anonymous identity carries one
    /// (<see cref="InboxErrorCodes.IdentityInvalid"/>). When the dead letter capture of a message
    /// that used up its retries fails, its <c>Left</c> is returned instead of the processing error.
    /// </returns>
    public ValueTask<Either<EncinaError, TResponse>> ProcessAsync<TResponse>(
        object request,
        string messageId,
        string requestType,
        string correlationId,
        InboxMetadata? metadata,
        Func<ValueTask<Either<EncinaError, TResponse>>> processCallback,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(messageId);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestType);
        ArgumentNullException.ThrowIfNull(processCallback);

        var composed = ComposeMessageId(request, messageId, metadata);
        if (composed.IsLeft)
            return ValueTask.FromResult<Either<EncinaError, TResponse>>(composed.LeftToArray()[0]);

        Log.ProcessingIdempotentRequest(_logger, requestType, correlationId);

        return ProcessCoreAsync(
            request, composed.RightToArray()[0], requestType, correlationId, metadata, processCallback, cancellationToken);
    }

    // The one place the key is composed: the tenant (the fixed default when multi-tenancy is off, a refusal when
    // it is on and the request has none), the runtime type of the request and the user id of a user identity only.
    private Either<EncinaError, string> ComposeMessageId(object request, string clientKey, InboxMetadata? metadata)
    {
        var tenantId = ResolveTenant(metadata);
        if (tenantId.IsLeft)
            return tenantId.LeftToArray()[0];

        var userId = ResolveUser(metadata);
        if (userId.IsLeft)
            return userId.LeftToArray()[0];

        return InboxMessageKey.Create(
            tenantId.RightToArray()[0],
            request.GetType(),
            clientKey,
            userId.RightToArray()[0].IfNoneUnsafe((string?)null)); // IfNone refuses a null result: no user is null here
    }

    // The user id that scopes the key: only a user identity adds it. Fails closed, so the user scope is never lost
    // silently: a user identity with no user id would share a key with service and anonymous callers, and an
    // anonymous identity that carries a user id contradicts itself. A service identity carries its own subject
    // (service:<name>), which is deliberately not part of the key.
    private static Either<EncinaError, Option<string>> ResolveUser(InboxMetadata? metadata)
    {
        if (metadata is null)
            return Option<string>.None;

        var inconsistent = InconsistentIdentity(metadata);
        if (inconsistent.IsSome)
            return (EncinaError)inconsistent;

        return metadata.IdentityKind == IdentityKind.User ? Some(metadata.UserId!) : Option<string>.None;
    }

    // A user identity with no user id, or an anonymous identity that carries one.
    private static Option<EncinaError> InconsistentIdentity(InboxMetadata metadata)
    {
        var hasUserId = !string.IsNullOrWhiteSpace(metadata.UserId);

        if (metadata.IdentityKind == IdentityKind.User && !hasUserId)
        {
            return Some(EncinaErrors.Create(
                InboxErrorCodes.UserRequired, ErrorCategory.InvalidRequest,
                "A user identity requires a user id to process an idempotent request"));
        }

        if (metadata.IdentityKind == IdentityKind.Anonymous && hasUserId)
        {
            return Some(EncinaErrors.Create(
                InboxErrorCodes.IdentityInvalid, ErrorCategory.InvalidRequest,
                "An anonymous identity cannot carry a user id"));
        }

        return None;
    }

    // The request's tenant; the fixed default when multi-tenancy is off; a refusal when it is on and there is none.
    private Either<EncinaError, string> ResolveTenant(InboxMetadata? metadata)
    {
        var tenantId = metadata?.TenantId;
        if (!string.IsNullOrWhiteSpace(tenantId))
            return tenantId;

        if (_tenancy is null)
            return InboxMessageKey.DefaultTenant;

        return EncinaErrors.Create(
            InboxErrorCodes.TenantRequired, ErrorCategory.InvalidRequest,
            "A tenant is required to process an idempotent request when multi-tenancy is enabled");
    }

    private async ValueTask<Either<EncinaError, TResponse>> ProcessCoreAsync<TResponse>(
        object request,
        string messageId,
        string requestType,
        string correlationId,
        InboxMetadata? metadata,
        Func<ValueTask<Either<EncinaError, TResponse>>> processCallback,
        CancellationToken cancellationToken)
    {
        // Check if message already exists in inbox; a store Left fails the operation.
        var existingResult = await _store.GetMessageAsync(messageId, cancellationToken).ConfigureAwait(false);

        return await existingResult.Match(
            Right: existing => existing.Match(
                Some: message => HandleExistingMessageAsync(
                    message, request, messageId, correlationId, metadata, processCallback, cancellationToken),
                None: () => ProcessNewMessageAsync(
                    request, messageId, requestType, correlationId, metadata, processCallback, cancellationToken)),
            Left: error => ValueTask.FromResult<Either<EncinaError, TResponse>>(error)).ConfigureAwait(false);
    }

    private async ValueTask<Either<EncinaError, TResponse>> ProcessNewMessageAsync<TResponse>(
        object request,
        string messageId,
        string requestType,
        string correlationId,
        InboxMetadata? metadata,
        Func<ValueTask<Either<EncinaError, TResponse>>> processCallback,
        CancellationToken cancellationToken)
    {
        // Create new inbox entry
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var newMessage = _messageFactory.Create(
            messageId,
            requestType,
            now,
            now.Add(_options.MessageRetentionPeriod),
            metadata);

        var addResult = await _store.AddAsync(newMessage, cancellationToken).ConfigureAwait(false);
        if (addResult.IsLeft)
            return addResult.LeftToArray()[0];

        return await ProcessAndCacheResponseAsync(
            new InboxAttempt(request, messageId, correlationId, metadata?.TenantId, FailedAttemptsBefore: 0, now),
            processCallback,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// One processing attempt of an inbox message: what a dead letter of it records.
    /// </summary>
    private sealed record InboxAttempt(
        object Request,
        string MessageId,
        string CorrelationId,
        string? TenantId,
        int FailedAttemptsBefore,
        DateTime ReceivedAtUtc);

    /// <summary>
    /// Validates that a message ID is present for idempotent processing.
    /// </summary>
    /// <param name="messageId">The client idempotency key to validate.</param>
    /// <param name="requestType">The request type for error messages.</param>
    /// <param name="correlationId">The correlation ID for logging.</param>
    /// <returns>
    /// An error if the key is missing (<see cref="InboxErrorCodes.MissingMessageId"/>) or longer than
    /// <see cref="MaxClientKeyLength"/> characters (<see cref="InboxErrorCodes.MessageIdTooLong"/>), otherwise None.
    /// </returns>
    public Option<EncinaError> ValidateMessageId(string? messageId, string requestType, string correlationId)
    {
        if (string.IsNullOrWhiteSpace(messageId))
        {
            Log.MissingIdempotencyKey(_logger, requestType, correlationId);
            return Some(EncinaErrors.Create(
                InboxErrorCodes.MissingMessageId, ErrorCategory.InvalidRequest,
                "Idempotent requests require a MessageId (IdempotencyKey)"));
        }

        // The key is hashed into a fixed-width id, so the stored column never limits it; the cap bounds the work and
        // the memory of the hash input, as the HTTP header limit does.
        if (messageId.Length > MaxClientKeyLength)
        {
            return Some(EncinaErrors.Create(
                InboxErrorCodes.MessageIdTooLong, ErrorCategory.InvalidRequest,
                "The idempotency key is longer than the allowed maximum"));
        }

        return None;
    }

    private async ValueTask<Either<EncinaError, TResponse>> HandleExistingMessageAsync<TResponse>(
        IInboxMessage existingMessage,
        object request,
        string messageId,
        string correlationId,
        InboxMetadata? metadata,
        Func<ValueTask<Either<EncinaError, TResponse>>> processCallback,
        CancellationToken cancellationToken)
    {
        var attempt = new InboxAttempt(
            request, messageId, correlationId, metadata?.TenantId, existingMessage.RetryCount, existingMessage.ReceivedAtUtc);

        // Message already processed - return cached response
        if (existingMessage.IsProcessed && existingMessage.Response != null)
        {
            Log.ReturningCachedResponse(_logger, messageId, correlationId);
            return DeserializeResponse<TResponse>(existingMessage.Response);
        }

        // RetryCount counts failed attempts (the store increments it in MarkAsFailedAsync, once per
        // failed attempt). Once it reaches MaxRetries the handler has already run MaxRetries times.
        if (existingMessage.RetryCount >= _options.MaxRetries)
        {
            Log.MaxRetriesExceeded(_logger, messageId, _options.MaxRetries, correlationId);

            // Captured again, idempotently: a capture that failed on the attempt that used up the retries is
            // repaired by the next redelivery, and an existing dead letter is kept as it is.
            var captured = await CaptureDeadLetterAsync(
                attempt, existingMessage.RetryCount, exception: null, cancellationToken).ConfigureAwait(false);
            if (captured.IsLeft)
                return captured.LeftToArray()[0];

            return EncinaErrors.Create(
                InboxErrorCodes.MaxRetriesExceeded, ErrorCategory.Internal,
                $"Message has failed {existingMessage.RetryCount} times and will not be retried");
        }

        return await ProcessAndCacheResponseAsync(attempt, processCallback, cancellationToken).ConfigureAwait(false);
    }

    // Captures the request of a message that used up its retries; Right when there is nothing to capture.
    // Only a thrown exception consumes a retry, so the dead letter's error code is inbox.processing_failed.
    // A capture the dead letter queue rejects (for example a message id it cannot store) can never succeed: it is
    // logged by the capture and the inbox answers as without a dead letter queue, instead of failing every
    // redelivery with the capture's error.
    private async Task<Either<EncinaError, Unit>> CaptureDeadLetterAsync(
        InboxAttempt attempt,
        int failedAttempts,
        Exception? exception,
        CancellationToken cancellationToken)
    {
        var captured = await CaptureOrSkipAsync(attempt, failedAttempts, exception, cancellationToken).ConfigureAwait(false);
        return captured.IsLeft && !DeadLetterSourceCapture.IsRetryable(captured.LeftToArray()[0])
            ? Unit.Default
            : captured;
    }

    private Task<Either<EncinaError, Unit>> CaptureOrSkipAsync(
        InboxAttempt attempt,
        int failedAttempts,
        Exception? exception,
        CancellationToken cancellationToken)
    {
        if (_deadLetterCapture is null)
            return Task.FromResult<Either<EncinaError, Unit>>(Unit.Default);

        return _deadLetterCapture.CaptureAsync(
            attempt.Request,
            new DeadLetterContext(
                EncinaErrors.Create(InboxProcessingFailed, ErrorCategory.Internal, "Inbox message used up its retries"),
                exception,
                DeadLetterSourcePatterns.Inbox,
                failedAttempts,
                DeadLetterInputs.AsUtc(attempt.ReceivedAtUtc),
                attempt.CorrelationId,
                attempt.MessageId,
                string.IsNullOrEmpty(attempt.TenantId) ? null : attempt.TenantId),
            cancellationToken);
    }

    // A thrown exception is a failed attempt: the store records it and increments RetryCount, and the
    // attempt that uses up MaxRetries is the terminal failure whose request is dead-lettered.
    private async Task<EncinaError> FailAttemptAsync(InboxAttempt attempt, Exception ex, CancellationToken cancellationToken)
    {
        Log.ErrorProcessingMessage(_logger, ex.ForLogging(), attempt.MessageId, attempt.CorrelationId);

        var failed = await _store.MarkAsFailedAsync(
            attempt.MessageId,
            ex.GetType().FullName ?? ex.GetType().Name, // type only: the message may carry personal data
            _timeProvider.GetUtcNow().UtcDateTime.AddMinutes(1), // Simple backoff, can be made configurable
            cancellationToken).ConfigureAwait(false);

        if (failed.IsLeft)
            return failed.LeftToArray()[0];

        var failedAttempts = attempt.FailedAttemptsBefore + 1;
        if (failedAttempts >= _options.MaxRetries)
        {
            var captured = await CaptureDeadLetterAsync(attempt, failedAttempts, ex, cancellationToken).ConfigureAwait(false);
            if (captured.IsLeft)
                return captured.LeftToArray()[0];
        }

        return EncinaErrors.FromException(InboxProcessingFailed, ErrorCategory.Internal, ex,
            $"Error processing inbox message {attempt.MessageId}");
    }

    private async ValueTask<Either<EncinaError, TResponse>> ProcessAndCacheResponseAsync<TResponse>(
        InboxAttempt attempt,
        Func<ValueTask<Either<EncinaError, TResponse>>> processCallback,
        CancellationToken cancellationToken)
    {
        var messageId = attempt.MessageId;
        var correlationId = attempt.CorrelationId;

        Either<EncinaError, TResponse> result;
        string serializedResponse;

        try
        {
            result = await processCallback().ConfigureAwait(false);
            serializedResponse = SerializeResponse(result);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The caller cancelled: that is not a failed attempt and must not consume a retry.
            throw;
        }
        catch (Exception ex)
        {
            return await FailAttemptAsync(attempt, ex, cancellationToken).ConfigureAwait(false);
        }

        // A handler Left is a business outcome (ADR-001): it is cached as the processed response and
        // does not consume retries. The business transaction rolls back on a Left, so the cached Left is
        // written outside it; a Right is marked processed atomically with the business effect (ADR-048).
        // A store Left fails the operation instead of reporting success.
        var processed = result.IsRight
            ? await _store.MarkAsProcessedAsync(messageId, serializedResponse, cancellationToken).ConfigureAwait(false)
            : await _store.CacheHandlerErrorAsync(messageId, serializedResponse, cancellationToken).ConfigureAwait(false);
        if (processed.IsLeft)
            return processed.LeftToArray()[0];

        Log.ProcessedAndCachedMessage(_logger, messageId, correlationId);

        return result;
    }

    private string SerializeResponse<TResponse>(Either<EncinaError, TResponse> response)
    {
        // Only the error code: EncinaError.Message can carry personal data (#1259 review), and the
        // envelope is serialized and cached in the inbox store's response payload.
        var envelope = response.Match(
            Right: value => new ResponseEnvelope<TResponse> { IsSuccess = true, Value = value },
            Left: error => new ResponseEnvelope<TResponse>
            {
                IsSuccess = false,
                ErrorMessage = error.GetCode().IfNone("encina.unknown"),
                ErrorCategory = (int)error.GetCategory()
            });

        return _messageSerializer.Serialize(envelope);
    }

    private Either<EncinaError, TResponse> DeserializeResponse<TResponse>(string json)
    {
        var envelope = _messageSerializer.Deserialize<ResponseEnvelope<TResponse>>(json);
        if (envelope == null)
        {
            return EncinaErrors.Create(
                InboxErrorCodes.DeserializationFailed, ErrorCategory.Internal,
                "Failed to deserialize cached response");
        }

        if (envelope.IsSuccess)
        {
            // A successful response equal to default(TResponse) (0, false, Unit) is still the cached success.
            return Right<EncinaError, TResponse>(envelope.Value!); // NOSONAR S6966: LanguageExt Right is a pure function
        }

        return EncinaErrors.Create(
            InboxErrorCodes.CachedError,
            category: ReadCachedCategory(envelope.ErrorCategory),
            message: envelope.ErrorMessage ?? "Unknown error in cached response");
    }

    // The category is stored as its stable numeric value (ADR-062). A row written before the field existed
    // (null) or a value this build does not know fails toward Internal.
    private static ErrorCategory ReadCachedCategory(int? stored) =>
        stored is { } value && Enum.IsDefined(typeof(ErrorCategory), value)
            ? (ErrorCategory)value
            : ErrorCategory.Internal;

    private sealed class ResponseEnvelope<T>
    {
        public bool IsSuccess { get; set; }
        public T? Value { get; set; }
        public string? ErrorMessage { get; set; }
        public int? ErrorCategory { get; set; }
    }
}

/// <summary>
/// Metadata to store with an inbox message.
/// </summary>
/// <remarks>
/// Within one tenant, anonymous and service callers share the idempotency key of a request type: only a user
/// identity adds its user id to the key, so two services (or an anonymous caller and a service) that send the same
/// client key receive the same cached response.
/// </remarks>
public sealed class InboxMetadata
{
    /// <summary>
    /// Gets or sets the correlation ID.
    /// </summary>
    public string? CorrelationId { get; set; }

    /// <summary>
    /// Gets or sets the user ID.
    /// </summary>
    public string? UserId { get; set; }

    /// <summary>
    /// Gets or sets the tenant ID.
    /// </summary>
    public string? TenantId { get; set; }

    /// <summary>
    /// Gets or sets the kind of caller. Only a <see cref="Encina.IdentityKind.User"/> adds its
    /// <see cref="UserId"/> to the idempotency key; the default is <see cref="Encina.IdentityKind.Anonymous"/>.
    /// </summary>
    public IdentityKind IdentityKind { get; set; }

    /// <summary>
    /// Gets or sets the timestamp.
    /// </summary>
    public DateTimeOffset Timestamp { get; set; }
}

/// <summary>
/// Factory interface for creating inbox messages.
/// </summary>
/// <remarks>
/// Each provider (EF Core, Dapper, ADO.NET) implements this to create their specific message type.
/// </remarks>
public interface IInboxMessageFactory
{
    /// <summary>
    /// Creates a new inbox message.
    /// </summary>
    /// <param name="messageId">The message ID.</param>
    /// <param name="requestType">The request type.</param>
    /// <param name="receivedAtUtc">When the message was received.</param>
    /// <param name="expiresAtUtc">When the message expires.</param>
    /// <param name="metadata">Optional metadata.</param>
    /// <returns>A new inbox message instance.</returns>
    IInboxMessage Create(
        string messageId,
        string requestType,
        DateTime receivedAtUtc,
        DateTime expiresAtUtc,
        InboxMetadata? metadata);
}

/// <summary>
/// Error codes for inbox operations.
/// </summary>
public static class InboxErrorCodes
{
    /// <summary>
    /// Missing message ID for idempotent request.
    /// </summary>
    public const string MissingMessageId = "inbox.missing_message_id";

    /// <summary>
    /// The client idempotency key is longer than the allowed maximum (255 characters).
    /// </summary>
    public const string MessageIdTooLong = "inbox.message_id_too_long";

    /// <summary>
    /// Maximum retries exceeded.
    /// </summary>
    public const string MaxRetriesExceeded = "inbox.max_retries_exceeded";

    /// <summary>
    /// Failed to deserialize cached response.
    /// </summary>
    public const string DeserializationFailed = "inbox.deserialization_failed";

    /// <summary>
    /// Cached error from previous processing.
    /// </summary>
    public const string CachedError = "inbox.cached_error";

    /// <summary>
    /// Multi-tenancy is enabled and the request has no tenant.
    /// </summary>
    public const string TenantRequired = "inbox.tenant_required";

    /// <summary>
    /// The identity is a user but carries no user id.
    /// </summary>
    public const string UserRequired = "inbox.user_required";

    /// <summary>
    /// The identity contradicts itself: an anonymous identity carries a user id.
    /// </summary>
    public const string IdentityInvalid = "inbox.identity_invalid";
}

/// <summary>
/// LoggerMessage definitions for high-performance logging.
/// </summary>
[ExcludeFromCodeCoverage]
internal static partial class Log
{
    [LoggerMessage(
        EventId = 11562,
        Level = LogLevel.Warning,
        Message = "Missing IdempotencyKey for idempotent request {RequestType} (correlation: {CorrelationId})")]
    public static partial void MissingIdempotencyKey(ILogger logger, string requestType, string correlationId);

    [LoggerMessage(
        EventId = 11563,
        Level = LogLevel.Debug,
        Message = "Processing idempotent request {RequestType} (correlation: {CorrelationId})")]
    public static partial void ProcessingIdempotentRequest(ILogger logger, string requestType, string correlationId);

    [LoggerMessage(
        EventId = 11564,
        Level = LogLevel.Debug,
        Message = "Returning cached response for MessageId {MessageId} (correlation: {CorrelationId})")]
    public static partial void ReturningCachedResponse(ILogger logger, string messageId, string correlationId);

    [LoggerMessage(
        EventId = 11565,
        Level = LogLevel.Warning,
        Message = "Max retries ({MaxRetries}) exceeded for MessageId {MessageId} (correlation: {CorrelationId})")]
    public static partial void MaxRetriesExceeded(ILogger logger, string messageId, int maxRetries, string correlationId);

    [LoggerMessage(
        EventId = 11566,
        Level = LogLevel.Debug,
        Message = "Processed and cached response for MessageId {MessageId} (correlation: {CorrelationId})")]
    public static partial void ProcessedAndCachedMessage(ILogger logger, string messageId, string correlationId);

    [LoggerMessage(
        EventId = 11567,
        Level = LogLevel.Error,
        Message = "Error processing message {MessageId} (correlation: {CorrelationId})")]
    public static partial void ErrorProcessingMessage(ILogger logger, Exception ex, string messageId, string correlationId);
}
