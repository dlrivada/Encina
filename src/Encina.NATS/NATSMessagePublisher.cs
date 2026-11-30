using System.Text.Json;
using Encina.Diagnostics;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NATS.Client.Core;
using NATS.Client.JetStream;
using static LanguageExt.Prelude;

namespace Encina.NATS;

/// <summary>
/// NATS-based implementation of the message publisher.
/// </summary>
/// <remarks>
/// The publisher does not own the injected <see cref="INatsConnection"/>; the DI container owns
/// and disposes it, so ending a scope that resolved the publisher leaves the connection usable.
/// </remarks>
public sealed class NATSMessagePublisher : INATSMessagePublisher
{
    private readonly INatsConnection _connection;
    private readonly INatsJSContext? _jetStream;
    private readonly ILogger<NATSMessagePublisher> _logger;
    private readonly EncinaNATSOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="NATSMessagePublisher"/> class without JetStream.
    /// This is the constructor the container uses when no JetStream context is registered.
    /// </summary>
    /// <param name="connection">The NATS connection.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="options">The configuration options.</param>
    public NATSMessagePublisher(
        INatsConnection connection,
        ILogger<NATSMessagePublisher> logger,
        IOptions<EncinaNATSOptions> options)
        : this(connection, null, logger, options)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NATSMessagePublisher"/> class.
    /// </summary>
    /// <param name="connection">The NATS connection.</param>
    /// <param name="jetStream">The JetStream context (optional).</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="options">The configuration options.</param>
    public NATSMessagePublisher(
        INatsConnection connection,
        INatsJSContext? jetStream,
        ILogger<NATSMessagePublisher> logger,
        IOptions<EncinaNATSOptions> options)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(options);

        _connection = connection;
        _jetStream = jetStream;
        _logger = logger;
        _options = options.Value;
    }

    internal const string MessageIdHeader = "Nats-Msg-Id";

    // Nats-Msg-Id is also the JetStream de-duplication key; duplicates are dropped only inside the stream's
    // Duplicates window (2 minutes by default), so this is not a permanent idempotency guarantee.
    private static NatsHeaders CreateHeaders(string? messageId) => new()
    {
        [MessageIdHeader] = string.IsNullOrEmpty(messageId) ? Guid.NewGuid().ToString() : messageId
    };

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> PublishAsync<TMessage>(
        TMessage message,
        string? subject = null,
        string? messageId = null,
        CancellationToken cancellationToken = default)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(message);

        var effectiveSubject = subject ?? $"{_options.SubjectPrefix}.{typeof(TMessage).Name}";

        try
        {
            Log.PublishingMessage(_logger, typeof(TMessage).Name, effectiveSubject);

            var data = JsonSerializer.SerializeToUtf8Bytes(message);

            await _connection.PublishAsync(
                effectiveSubject,
                data,
                headers: CreateHeaders(messageId),
                cancellationToken: cancellationToken).ConfigureAwait(false);

            Log.SuccessfullyPublishedMessage(_logger, effectiveSubject);

            return Right<EncinaError, Unit>(Unit.Default); // NOSONAR S6966: LanguageExt Right is a pure function
        }
        catch (Exception ex)
        {
            Log.FailedToPublishMessage(_logger, ex.ForLogging(), typeof(TMessage).Name, effectiveSubject);

            return Left<EncinaError, Unit>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.FromException(
                    "NATS_PUBLISH_FAILED", ErrorCategory.Internal,
                    ex,
                    $"Failed to publish message of type {typeof(TMessage).Name} to subject {effectiveSubject}."));
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, TResponse>> RequestAsync<TRequest, TResponse>(
        TRequest request,
        string? subject = null,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        where TRequest : class
        where TResponse : class
    {
        ArgumentNullException.ThrowIfNull(request);

        var effectiveSubject = subject ?? $"{_options.SubjectPrefix}.{typeof(TRequest).Name}";
        var effectiveTimeout = timeout ?? TimeSpan.FromSeconds(30);

        try
        {
            Log.SendingRequest(_logger, typeof(TRequest).Name, effectiveSubject);

            var data = JsonSerializer.SerializeToUtf8Bytes(request);

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(effectiveTimeout);

            var reply = await _connection.RequestAsync<byte[], byte[]>(
                effectiveSubject,
                data,
                cancellationToken: cts.Token).ConfigureAwait(false);

            var response = JsonSerializer.Deserialize<TResponse>(reply.Data);

            if (response is null)
            {
                return Left<EncinaError, TResponse>( // NOSONAR S6966: LanguageExt Left is a pure function
                    EncinaErrors.Create(
                        "NATS_DESERIALIZE_FAILED", ErrorCategory.Internal,
                        "Failed to deserialize response."));
            }

            Log.SuccessfullyReceivedResponse(_logger, typeof(TRequest).Name);

            return Right<EncinaError, TResponse>(response); // NOSONAR S6966: LanguageExt Right is a pure function
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Left<EncinaError, TResponse>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.Create(
                    "NATS_REQUEST_TIMEOUT", ErrorCategory.Timeout,
                    $"Request timed out after {effectiveTimeout.TotalSeconds} seconds."));
        }
        catch (Exception ex)
        {
            Log.FailedToSendRequest(_logger, ex.ForLogging(), typeof(TRequest).Name);

            return Left<EncinaError, TResponse>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.FromException(
                    "NATS_REQUEST_FAILED", ErrorCategory.Internal,
                    ex,
                    $"Failed to send request of type {typeof(TRequest).Name}."));
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, NATSPublishAck>> JetStreamPublishAsync<TMessage>(
        TMessage message,
        string? subject = null,
        string? messageId = null,
        CancellationToken cancellationToken = default)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(message);

        if (_jetStream is null)
        {
            return Left<EncinaError, NATSPublishAck>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.Create(
                    "NATS_JETSTREAM_NOT_ENABLED", ErrorCategory.Internal,
                    "JetStream is not enabled. Set UseJetStream = true in options."));
        }

        var effectiveSubject = subject ?? $"{_options.SubjectPrefix}.{typeof(TMessage).Name}";

        try
        {
            Log.PublishingToJetStream(_logger, typeof(TMessage).Name, effectiveSubject);

            var data = JsonSerializer.SerializeToUtf8Bytes(message);

            var ack = await _jetStream.PublishAsync(
                effectiveSubject,
                data,
                headers: CreateHeaders(messageId),
                cancellationToken: cancellationToken).ConfigureAwait(false);

            Log.SuccessfullyPublishedToJetStream(_logger, ack.Stream ?? string.Empty, ack.Seq);

            return Right<EncinaError, NATSPublishAck>( // NOSONAR S6966: LanguageExt Right is a pure function
                new NATSPublishAck(ack.Stream ?? string.Empty, ack.Seq, ack.Duplicate));
        }
        catch (Exception ex)
        {
            Log.FailedToPublishToJetStream(_logger, ex.ForLogging(), typeof(TMessage).Name);

            return Left<EncinaError, NATSPublishAck>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.FromException(
                    "NATS_JETSTREAM_PUBLISH_FAILED", ErrorCategory.Internal,
                    ex,
                    $"Failed to publish message of type {typeof(TMessage).Name} to JetStream."));
        }
    }
}
