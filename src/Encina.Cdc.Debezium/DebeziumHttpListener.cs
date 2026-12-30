using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;
using System.Threading.Channels;
using Encina.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Encina.Cdc.Debezium;

/// <summary>
/// Background service that listens for HTTP POST requests from Debezium Server
/// and writes the received events to a <see cref="Channel{T}"/> for consumption
/// by <see cref="DebeziumCdcConnector"/>.
/// </summary>
/// <remarks>
/// <para>
/// This listener runs an <see cref="HttpListener"/> on the configured URL/port/path
/// and accepts incoming Debezium events. It validates the bearer token if configured
/// and writes valid events to the internal channel.
/// </para>
/// <para>
/// Resilience features:
/// <list type="bullet">
///   <item><description>Retry with exponential backoff on listener start failure</description></item>
///   <item><description>Backpressure via HTTP 503 when the bounded channel is full</description></item>
/// </list>
/// </para>
/// </remarks>
internal sealed class DebeziumHttpListener : BackgroundService
{
    /// <summary>How long a stop waits for each request the listener still holds before it closes.</summary>
    private static readonly TimeSpan UnservedRequestWait = TimeSpan.FromMilliseconds(100);

    /// <summary>The longest pause between two start attempts, unless the configured retry delay is longer.</summary>
    internal static readonly TimeSpan MaxRetryBackoff = TimeSpan.FromMinutes(5);

    private readonly DebeziumCdcOptions _options;
    private readonly ChannelWriter<JsonElement> _channelWriter;
    private readonly ILogger<DebeziumHttpListener> _logger;
    private Task<HttpListenerContext>? _pendingAccept;

    /// <summary>
    /// Initializes a new instance of the <see cref="DebeziumHttpListener"/> class.
    /// </summary>
    /// <param name="options">Debezium CDC options.</param>
    /// <param name="channel">The channel to write received events to.</param>
    /// <param name="logger">Logger for diagnostics.</param>
    public DebeziumHttpListener(
        DebeziumCdcOptions options,
        Channel<JsonElement> channel,
        ILogger<DebeziumHttpListener> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(channel);
        ArgumentNullException.ThrowIfNull(logger);

        _options = options;
        _channelWriter = channel.Writer;
        _logger = logger;
    }

    /// <summary>
    /// Waits for the next request of the listener; <see cref="HttpListener.GetContextAsync"/> unless a test
    /// replaces it to drive the failure paths a real listener cannot provoke on demand.
    /// </summary>
    internal Func<HttpListener, Task<HttpListenerContext>> AcceptContextAsync { get; init; } =
        static listener => listener.GetContextAsync();

    /// <summary>
    /// The clock of the listener's waits (retry pauses and the drain on stop); the system clock unless a test
    /// replaces it so that no wait elapses on its own.
    /// </summary>
    internal TimeProvider TimeProvider { get; init; } = TimeProvider.System;

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var prefix = $"{_options.ListenUrl}:{_options.ListenPort}{_options.ListenPath}/";
        var listener = await StartListenerWithRetryAsync(prefix, stoppingToken).ConfigureAwait(false);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var context = await AcceptAsync(listener, stoppingToken).ConfigureAwait(false);
                if (context is not null)
                {
                    await ProcessAsync(context, stoppingToken).ConfigureAwait(false);
                }
            }
        }
        finally
        {
            await RejectUnservedRequestsAsync(listener).ConfigureAwait(false);
            CloseListener(listener);
            DebeziumCdcLog.ListenerStopped(_logger);
        }
    }

    /// <summary>
    /// Answers 503 to the requests the listener accepted but the loop never handled, before the listener
    /// closes. The managed <see cref="HttpListener"/> (Linux, macOS) writes the response of every request it
    /// still holds when it closes, with the default status 200, so Debezium would count those events as
    /// delivered although they were never stored. The prefixes are removed first, so no new request joins the
    /// queue (a new connection is refused, a further request on a kept-alive one gets 404). Idle kept-alive and
    /// half-parsed connections are still closed by the listener itself. The managed listener hands even an already queued
    /// request to <see cref="HttpListener.GetContextAsync"/> through the thread pool, never synchronously,
    /// so each accept is awaited for up to <see cref="UnservedRequestWait"/>.
    /// </summary>
    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "Rejecting queued requests while stopping is best effort and must not fail the stop")]
    private async Task RejectUnservedRequestsAsync(HttpListener listener)
    {
        try
        {
            listener.Prefixes.Clear();
            var next = _pendingAccept ?? AcceptContextAsync(listener);
            while (true)
            {
                TryAbort(await next.WaitAsync(UnservedRequestWait, TimeProvider).ConfigureAwait(false));
                next = AcceptContextAsync(listener);
            }
        }
        catch (TimeoutException)
        {
            // No request is left in the listener.
        }
        catch (Exception ex)
        {
            // The requests still queued are answered by the listener's close; make that visible.
            DebeziumCdcLog.RequestFailed(_logger, ex.ForLogging());
        }
    }

    /// <summary>
    /// Accepts the next request. A failed accept is logged and followed by a pause of
    /// <see cref="DebeziumCdcOptions.ListenerRetryDelay"/> (returns <c>null</c>), so a permanent
    /// failure is not a hot loop. Only a cancellation of <paramref name="stoppingToken"/> ends the wait quietly.
    /// </summary>
    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "A failing accept must not end the background service (ADR-052)")]
    private async Task<HttpListenerContext?> AcceptAsync(HttpListener listener, CancellationToken stoppingToken)
    {
        try
        {
            _pendingAccept = AcceptContextAsync(listener);
            var context = await _pendingAccept.WaitAsync(stoppingToken).ConfigureAwait(false);
            _pendingAccept = null;
            return context;
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The accept stays pending: RejectUnservedRequestsAsync answers the request it may still receive.
            return null;
        }
        catch (Exception ex)
        {
            _pendingAccept = null;
            DebeziumCdcLog.AcceptFailed(_logger, ex.ForLogging());
        }

        try
        {
            await Task.Delay(_options.ListenerRetryDelay, TimeProvider, stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Stopping: the loop condition ends the service.
        }

        return null;
    }

    /// <summary>
    /// Handles one request; a failure is logged and answered with 500 on a best-effort basis
    /// and never escapes, so the next request is still served.
    /// </summary>
    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "A failing request must not end the background service (ADR-052)")]
    private async Task ProcessAsync(HttpListenerContext context, CancellationToken stoppingToken)
    {
        try
        {
            await HandleRequestAsync(context, stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            TryAbort(context);
        }
        catch (Exception ex)
        {
            DebeziumCdcLog.RequestFailed(_logger, ex.ForLogging());
            TryAnswerServerError(context);
        }
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "Answering 500 is best effort: the client may be gone or the response already closed")]
    private static void TryAnswerServerError(HttpListenerContext context)
    {
        try
        {
            context.Response.StatusCode = 500;
            context.Response.Close();
        }
        catch (Exception)
        {
            TryAbort(context);
        }
    }

    /// <summary>
    /// Aborts a request whose event was not stored. The managed <see cref="HttpListener"/> (Linux, macOS)
    /// still writes the response headers on <see cref="HttpListenerResponse.Abort"/>, so the status is set
    /// to 503 first: the client must never read the default 200 and count the event as delivered.
    /// </summary>
    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "Aborting a response whose client is gone is best effort")]
    private static void TryAbort(HttpListenerContext context)
    {
        try
        {
            context.Response.StatusCode = 503;
        }
        catch (Exception)
        {
            // The response is already sent or closed: Abort below has nothing to write.
        }

        try
        {
            context.Response.Abort();
        }
        catch (Exception)
        {
            // Nothing left to release.
        }
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "Releasing the listener must not fail the service")]
    private static void CloseListener(HttpListener listener)
    {
        try
        {
            listener.Close();
        }
        catch (Exception)
        {
            // Already disposed or closed.
        }
    }

    /// <summary>
    /// Starts an HTTP listener with retry and exponential backoff. A failed
    /// <see cref="HttpListener.Start"/> disposes the instance, so every attempt uses a new
    /// listener. Throws after <see cref="DebeziumCdcOptions.MaxListenerRetries"/> failed attempts.
    /// </summary>
    private async Task<HttpListener> StartListenerWithRetryAsync(string prefix, CancellationToken stoppingToken)
    {
        var retryCount = 0;

        while (true)
        {
            var listener = new HttpListener();
            try
            {
                listener.Prefixes.Add(prefix);
                listener.Start();
                DebeziumCdcLog.ListenerStarted(_logger, prefix);
                return listener;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                CloseListener(listener);
                retryCount++;

                if (retryCount > _options.MaxListenerRetries)
                {
                    DebeziumCdcLog.ListenerStartFailed(_logger, ex.ForLogging(), retryCount);
                    throw;
                }

                var delay = GetRetryDelay(_options.ListenerRetryDelay, retryCount);
                DebeziumCdcLog.ListenerRetrying(_logger, retryCount, _options.MaxListenerRetries, delay);
                await Task.Delay(delay, TimeProvider, stoppingToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// The pause before start attempt <paramref name="retryCount"/> + 1: <paramref name="baseDelay"/> doubled per
    /// failed attempt, capped at <see cref="MaxRetryBackoff"/> (or at <paramref name="baseDelay"/> when that is
    /// longer), so a large attempt count can neither overflow <see cref="TimeSpan"/> nor exceed what
    /// <see cref="Task.Delay(TimeSpan, CancellationToken)"/> accepts.
    /// </summary>
    internal static TimeSpan GetRetryDelay(TimeSpan baseDelay, int retryCount)
    {
        var cap = Math.Max(baseDelay.TotalMilliseconds, MaxRetryBackoff.TotalMilliseconds);
        var grown = baseDelay.TotalMilliseconds * Math.Pow(2, Math.Max(retryCount, 1) - 1);
        return TimeSpan.FromMilliseconds(Math.Min(grown, cap));
    }

    private async Task HandleRequestAsync(HttpListenerContext context, CancellationToken cancellationToken)
    {
        var statusCode = await ReadStatusCodeAsync(context.Request, cancellationToken).ConfigureAwait(false);
        context.Response.StatusCode = statusCode;
        context.Response.Close();
    }

    /// <summary>Checks the request in order and returns the HTTP status code to answer with.</summary>
    private async Task<int> ReadStatusCodeAsync(HttpListenerRequest request, CancellationToken cancellationToken)
    {
        // Only accept POST requests
        if (!string.Equals(request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
        {
            return 405;
        }

        // Validate bearer token if configured
        if (!IsAuthorized(request))
        {
            return 401;
        }

        // Read and parse the event
        using var reader = new StreamReader(request.InputStream, request.ContentEncoding);
        // The request stream checks the token only between reads: a client that goes silent mid-body would
        // otherwise hold the stop until the host's shutdown limit, and the unserved requests would never be drained.
        var body = await reader.ReadToEndAsync(cancellationToken).WaitAsync(cancellationToken).ConfigureAwait(false);

        return string.IsNullOrWhiteSpace(body) ? 400 : EnqueueEvent(body);
    }

    private bool IsAuthorized(HttpListenerRequest request)
    {
        if (string.IsNullOrEmpty(_options.BearerToken))
        {
            return true;
        }

        var authHeader = request.Headers["Authorization"];
        return !string.IsNullOrEmpty(authHeader) &&
            authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) &&
            authHeader["Bearer ".Length..] == _options.BearerToken;
    }

    /// <summary>
    /// Parses the body and writes it to the channel; returns the HTTP status code to answer with.
    /// </summary>
    private int EnqueueEvent(string body)
    {
        try
        {
            var eventJson = JsonElement.Parse(body);

            // Apply backpressure: return 503 when the bounded channel is full
            if (!_channelWriter.TryWrite(eventJson))
            {
                DebeziumCdcLog.ChannelFull(_logger, _options.ChannelCapacity);
                return 503;
            }

            DebeziumCdcLog.EventReceived(_logger);
            return 200;
        }
        catch (JsonException)
        {
            return 400;
        }
    }
}
