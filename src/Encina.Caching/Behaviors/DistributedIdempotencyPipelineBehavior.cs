using System.Text.Json;
using Encina.Diagnostics;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Caching;

/// <summary>
/// Pipeline behavior that implements distributed idempotency using the cache provider.
/// </summary>
/// <typeparam name="TRequest">The type of request.</typeparam>
/// <typeparam name="TResponse">The type of response.</typeparam>
/// <remarks>
/// <para>
/// This behavior ensures exactly-once processing of requests that implement
/// <see cref="IDistributedIdempotentRequest"/>. It uses the cache provider for
/// idempotency state, making it work across multiple application instances.
/// </para>
/// <para>
/// <b>Differences from EF Core InboxPipelineBehavior</b>:
/// </para>
/// <list type="bullet">
/// <item><description>Uses cache instead of database - faster but less durable</description></item>
/// <item><description>No automatic cleanup - relies on TTL expiration</description></item>
/// <item><description>Works with any cache provider (Redis, Garnet, Memory, etc.)</description></item>
/// </list>
/// <para>
/// For durable idempotency with full audit trail, use the database-based Inbox pattern.
/// For high-throughput scenarios where some idempotency loss is acceptable, use this.
/// </para>
/// <para>
/// A request sent from inside another dispatch inherits no idempotency key (see
/// <see cref="RequestContextDispatchExtensions.IsNestedDispatch"/>); without a key of its own it runs
/// without an idempotency entry, covered by the entry point's one. To deduplicate it separately,
/// send it with an explicit context that carries its own key.
/// </para>
/// </remarks>
public sealed partial class DistributedIdempotencyPipelineBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly ICacheProvider _cacheProvider;
    private readonly CachingOptions _options;
    private readonly ILogger<DistributedIdempotencyPipelineBehavior<TRequest, TResponse>> _logger;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="DistributedIdempotencyPipelineBehavior{TRequest, TResponse}"/> class.
    /// </summary>
    /// <param name="cacheProvider">The cache provider.</param>
    /// <param name="options">The caching options.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="timeProvider">The time provider for testing.</param>
    public DistributedIdempotencyPipelineBehavior(
        ICacheProvider cacheProvider,
        IOptions<CachingOptions> options,
        ILogger<DistributedIdempotencyPipelineBehavior<TRequest, TResponse>> logger,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(cacheProvider);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _cacheProvider = cacheProvider;
        _options = options.Value;
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc/>
    public async ValueTask<Either<EncinaError, TResponse>> Handle(
        TRequest request,
        IRequestContext context,
        RequestHandlerCallback<TResponse> nextStep,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(nextStep);

        // Check if idempotency is enabled and request implements the interface
        if (!_options.EnableDistributedIdempotency || request is not IDistributedIdempotentRequest)
        {
            return await nextStep().ConfigureAwait(false);
        }

        // Get idempotency key from context
        var idempotencyKey = context.IdempotencyKey;
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            if (context.IsNestedDispatch())
            {
                // A request sent from inside another dispatch without a key of its own: the key belongs
                // to the entry point, whose idempotency check already covers this nested work.
                return await nextStep().ConfigureAwait(false);
            }

            LogMissingIdempotencyKey(_logger, typeof(TRequest).Name, context.CorrelationId);

            return EncinaErrors.Create(
                "idempotency.missing_key",
                ErrorCategory.InvalidRequest,
                "Distributed idempotent requests require an IdempotencyKey in the request context");
        }

        var cacheKey = $"{_options.IdempotencyKeyPrefix}:{context.TenantId}:{idempotencyKey}";

        var (isDuplicate, duplicateResult) = await ClaimKeyAsync(cacheKey, idempotencyKey, context, cancellationToken)
            .ConfigureAwait(false);
        if (isDuplicate)
        {
            return duplicateResult;
        }

        // Execute the handler
        var result = await nextStep().ConfigureAwait(false);

        await StoreResultAsync(cacheKey, idempotencyKey, context, result, cancellationToken).ConfigureAwait(false);

        return result;
    }

    /// <summary>
    /// Looks for an existing entry and, when there is none, marks the key as in progress.
    /// </summary>
    /// <returns>
    /// <c>IsDuplicate = true</c> with the result to return when an entry exists; otherwise
    /// <c>IsDuplicate = false</c> (also after a swallowed cache error).
    /// </returns>
    private async ValueTask<(bool IsDuplicate, Either<EncinaError, TResponse> Result)> ClaimKeyAsync(
        string cacheKey,
        string idempotencyKey,
        IRequestContext context,
        CancellationToken cancellationToken)
    {
        try
        {
            // Check for existing entry
            var existing = await _cacheProvider.GetAsync<IdempotencyEntry<TResponse>>(cacheKey, cancellationToken)
                .ConfigureAwait(false);

            if (existing is not null)
            {
                LogIdempotentDuplicate(_logger, typeof(TRequest).Name, idempotencyKey, context.CorrelationId);

                return (true, ResultOf(existing));
            }

            // Mark as in progress
            var inProgressEntry = new IdempotencyEntry<TResponse>
            {
                StartedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
                IsSuccess = false
            };

            await _cacheProvider.SetAsync(cacheKey, inProgressEntry, _options.IdempotencyTtl, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            LogIdempotencyError(_logger, typeof(TRequest).Name, idempotencyKey, ex.ForLogging());

            if (_options.ThrowOnCacheErrors)
            {
                throw;
            }

            // Continue without idempotency on cache error
        }

        return (false, default);
    }

    private static Either<EncinaError, TResponse> ResultOf(IdempotencyEntry<TResponse> existing)
    {
        if (existing.IsSuccess && existing.Response is not null)
        {
            return existing.Response;
        }

        if (existing.HasError)
        {
            return existing.Error?.ToEncinaError() ?? EncinaErrors.Unknown;
        }

        // Entry exists but no response yet - request is in progress
        return EncinaErrors.Create(
            "idempotency.in_progress",
            ErrorCategory.Conflict,
            "Request is already being processed");
    }

    private async ValueTask StoreResultAsync(
        string cacheKey,
        string idempotencyKey,
        IRequestContext context,
        Either<EncinaError, TResponse> result,
        CancellationToken cancellationToken)
    {
        try
        {
            var (hasError, errorValue) = result.Match(
                Right: _ => (false, (StoredIdempotencyError?)null),
                Left: e => (true, (StoredIdempotencyError?)StoredIdempotencyError.From(e)));

            // Not Match(Left: _ => default): LanguageExt rejects a null result, which a reference-type
            // TResponse yields on the Left branch, so a failed request would never be stored (#4646).
            TResponse? response = default;
            result.IfRight(value => response = value);

            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var entry = new IdempotencyEntry<TResponse>
            {
                StartedAtUtc = nowUtc,
                CompletedAtUtc = nowUtc,
                IsSuccess = result.IsRight,
                Response = response,
                HasError = hasError,
                Error = errorValue
            };

            await _cacheProvider.SetAsync(cacheKey, entry, _options.IdempotencyTtl, cancellationToken)
                .ConfigureAwait(false);

            LogIdempotencyStored(_logger, typeof(TRequest).Name, idempotencyKey, context.CorrelationId);
        }
        catch (Exception ex)
        {
            LogIdempotencyError(_logger, typeof(TRequest).Name, idempotencyKey, ex.ForLogging());

            if (_options.ThrowOnCacheErrors)
            {
                throw;
            }
        }
    }

    [LoggerMessage(
        EventId = 30004,
        Level = LogLevel.Warning,
        Message = "Idempotent request {RequestType} received without IdempotencyKey (CorrelationId: {CorrelationId})")]
    private static partial void LogMissingIdempotencyKey(
        ILogger logger,
        string requestType,
        string correlationId);

    [LoggerMessage(
        EventId = 30005,
        Level = LogLevel.Information,
        Message = "Returning cached response for duplicate idempotent request {RequestType} with key {IdempotencyKey} (CorrelationId: {CorrelationId})")]
    private static partial void LogIdempotentDuplicate(
        ILogger logger,
        string requestType,
        string idempotencyKey,
        string correlationId);

    [LoggerMessage(
        EventId = 30006,
        Level = LogLevel.Debug,
        Message = "Stored idempotency result for {RequestType} with key {IdempotencyKey} (CorrelationId: {CorrelationId})")]
    private static partial void LogIdempotencyStored(
        ILogger logger,
        string requestType,
        string idempotencyKey,
        string correlationId);

    [LoggerMessage(
        EventId = 30007,
        Level = LogLevel.Warning,
        Message = "Idempotency cache error for {RequestType} with key {IdempotencyKey}")]
    private static partial void LogIdempotencyError(
        ILogger logger,
        string requestType,
        string idempotencyKey,
        Exception exception);
}

/// <summary>
/// Marker interface for requests that should be processed with distributed idempotency.
/// </summary>
/// <remarks>
/// <para>
/// Implement this interface on commands that should only be processed once across all
/// application instances. The idempotency key is provided via <see cref="IRequestContext.IdempotencyKey"/>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public record ProcessPaymentCommand(decimal Amount, string Reference)
///     : ICommand&lt;PaymentResult&gt;, IDistributedIdempotentRequest;
///
/// // In your API controller
/// [HttpPost]
/// public async Task&lt;IActionResult&gt; ProcessPayment(
///     ProcessPaymentCommand command,
///     [FromHeader(Name = "Idempotency-Key")] string idempotencyKey)
/// {
///     // IdempotencyKey flows through via IRequestContext
///     var result = await _Encina.Send(command);
///     return result.ToActionResult();
/// }
/// </code>
/// </example>
public interface IDistributedIdempotentRequest
{
}

/// <summary>
/// Internal entry for storing idempotency state.
/// </summary>
internal sealed class IdempotencyEntry<TResponse>
{
    /// <summary>
    /// Gets or sets when processing started.
    /// </summary>
    public DateTime StartedAtUtc { get; init; }

    /// <summary>
    /// Gets or sets when processing completed.
    /// </summary>
    public DateTime? CompletedAtUtc { get; init; }

    /// <summary>
    /// Gets or sets whether the request succeeded.
    /// </summary>
    public bool IsSuccess { get; init; }

    /// <summary>
    /// Gets or sets the cached response (if successful).
    /// </summary>
    public TResponse? Response { get; init; }

    /// <summary>
    /// Gets or sets whether there is an error.
    /// </summary>
    public bool HasError { get; init; }

    /// <summary>
    /// Gets or sets the stored description of the error (if failed): its code and category, never its message.
    /// </summary>
    public StoredIdempotencyError? Error { get; init; }
}

/// <summary>
/// What a distributed idempotency entry keeps of a failed request's <see cref="EncinaError"/>: its code and its
/// ADR-062 category. The error itself is not a serialization contract (private constructor, internal metadata),
/// and its message must never reach the cache, which is plaintext storage (#4660).
/// </summary>
/// <remarks>
/// The error details (for example a retry-after hint or a validation field list) are not stored, so a replayed
/// error carries its code and category only.
/// </remarks>
internal sealed record StoredIdempotencyError
{
    /// <summary>Gets the error code.</summary>
    public string? Code { get; init; }

    /// <summary>Gets the protocol-neutral category of the error.</summary>
    public ErrorCategory Category { get; init; }

    /// <summary>
    /// Describes <paramref name="error"/> by its code and category.
    /// </summary>
    /// <param name="error">The error of the failed request.</param>
    /// <returns>The description to store.</returns>
    public static StoredIdempotencyError From(EncinaError error)
        => new() { Code = error.GetCode().IfNone(string.Empty), Category = error.GetCategory() };

    /// <summary>
    /// Rebuilds an error from the stored description, with a message that names the code.
    /// </summary>
    /// <returns>The error to replay; <see cref="EncinaErrors.Unknown"/> when the entry holds no code.</returns>
    public EncinaError ToEncinaError()
        => string.IsNullOrWhiteSpace(Code)
            ? EncinaErrors.Unknown
            : EncinaErrors.Create(Code, category: Category, $"The request failed with error '{Code}' when it was first processed.");
}
