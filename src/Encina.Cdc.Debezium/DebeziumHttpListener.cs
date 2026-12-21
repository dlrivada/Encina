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
    private readonly DebeziumCdcOptions _options;
    private readonly ChannelWriter<JsonElement> _channelWriter;
    private readonly ILogger<DebeziumHttpListener> _logger;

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

    /// <inheritdoc />
    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "BackgroundService loop must catch all exceptions to continue processing")]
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
            CloseListener(listener);
            DebeziumCdcLog.ListenerStopped(_logger);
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
            return await listener.GetContextAsync().WaitAsync(stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception ex)
        {
            DebeziumCdcLog.AcceptFailed(_logger, ex.ForLogging());
        }

        try
        {
            await Task.Delay(_options.ListenerRetryDelay, stoppingToken).ConfigureAwait(false);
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

    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "Aborting a response whose client is gone is best effort")]
    private static void TryAbort(HttpListenerContext context)
    {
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

                var delay = _options.ListenerRetryDelay * Math.Pow(2, retryCount - 1);
                DebeziumCdcLog.ListenerRetrying(_logger, retryCount, _options.MaxListenerRetries, delay);
                await Task.Delay(delay, stoppingToken).ConfigureAwait(false);
            }
        }
    }

    private async Task HandleRequestAsync(HttpListenerContext context, CancellationToken cancellationToken)
    {
        var request = context.Request;
        var response = context.Response;

        // Only accept POST requests
        if (!string.Equals(request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
        {
            response.StatusCode = 405;
            response.Close();
            return;
        }

        // Validate bearer token if configured
        if (!IsAuthorized(request))
        {
            response.StatusCode = 401;
            response.Close();
            return;
        }

        // Read and parse the event
        using var reader = new StreamReader(request.InputStream, request.ContentEncoding);
        var body = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(body))
        {
            response.StatusCode = 400;
            response.Close();
            return;
        }

        response.StatusCode = EnqueueEvent(body);
        response.Close();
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
