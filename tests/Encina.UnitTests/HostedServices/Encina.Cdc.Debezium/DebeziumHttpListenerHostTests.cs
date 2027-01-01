using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Encina.Cdc.Debezium;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using Shouldly;

namespace Encina.UnitTests.HostedServices.Encina.Cdc.Debezium;

/// <summary>
/// Host tests for <see cref="DebeziumHttpListener"/>: a failing request must not stop the host,
/// cancellation ends the loop cleanly and exhausted start retries still surface (#4298, ADR-052).
/// </summary>
public sealed class DebeziumHttpListenerHostTests
{
    private const string Path = "/debezium";
    private const int MaxStartAttempts = 5;

    /// <summary>EventId of <c>DebeziumCdcLog.ListenerStarted</c>.</summary>
    private const int ListenerStartedEventId = 11950;

    /// <summary>EventId of <c>DebeziumCdcLog.RequestFailed</c>.</summary>
    private const int RequestFailedEventId = 11953;

    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(30);
    private static readonly byte[] BodyChunk = CreateBodyChunk();

    [Fact]
    public async Task FaultingRequest_DoesNotStopHost_AndNextValidPostReachesChannel()
    {
        var accept = new PrefetchingAccept();
        await using var sut = await HostHarness.StartAsync(accept.AcceptAsync);
        var receivedBeforeFault = accept.Received;

        // The connection is dropped only once the listener holds the request, so the fault is always delivered.
        await sut.SendTruncatedRequestAsync(() => accept.WaitForReceivedAsync(receivedBeforeFault + 1));

        // A valid POST is answered only when the loop survived the faulting request.
        using var response = await sut.PostWithRetryAsync("""{"id":"after-fault"}""");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        // The loop serves one request at a time, so the faulting one has been logged by now (RequestFailed).
        sut.Logger.Collector.GetSnapshot().ShouldContain(r => r.Id.Id == RequestFailedEventId);
        sut.Lifetime.ApplicationStopping.IsCancellationRequested.ShouldBeFalse();
        sut.Channel.Reader.TryRead(out var element).ShouldBeTrue();
        element.GetProperty("id").GetString().ShouldBe("after-fault");
    }

    [Fact]
    public async Task FaultingRequest_ServiceTaskKeepsRunning()
    {
        await using var sut = await HostHarness.StartAsync();

        await sut.SendTruncatedRequestAsync();
        using var response = await sut.PostWithRetryAsync("{}");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        sut.Service.ExecuteTask!.IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public async Task StopAsync_EndsPromptlyWithoutThrowing()
    {
        await using var sut = await HostHarness.StartAsync();
        using var holder = HoldPort(sut.Port);

        using var cts = new CancellationTokenSource(Bound);
        await sut.Host.StopAsync(cts.Token);

        sut.Service.ExecuteTask!.IsCompletedSuccessfully.ShouldBeTrue();

        // The prefix is released: another listener can bind it. The holder keeps the port taken meanwhile,
        // so no other process can grab it between the stop and this bind.
        using var rebind = new HttpListener();
        rebind.Prefixes.Add($"http://127.0.0.1:{sut.Port}{Path}/");
        Should.NotThrow(rebind.Start);
    }

    [Fact]
    public async Task StopAsync_WhileReadingABody_AbortsTheRequestWithoutReportingAFailure()
    {
        await using var sut = await HostHarness.StartAsync();
        using var tcp = new TcpClient { SendBufferSize = BodyChunk.Length };
        var stream = await StartSlowBodyAsync(tcp, sut.Port);

        await StopWhileReadingBodyAsync(sut);

        sut.Service.ExecuteTask!.IsCompletedSuccessfully.ShouldBeTrue();

        // The event was not stored, so Debezium must never read a 2xx (it would count the event as delivered).
        // An empty answer or a reset (http.sys) and a 503 (the managed listener writes the status on abort) all pass.
        var answer = await ReadAnswerAsync(stream);
        IsSuccessStatusLine(answer).ShouldBeFalse($"the aborted request was answered with: {answer}");
        sut.Channel.Reader.TryRead(out _).ShouldBeFalse();
        sut.Logger.Collector.GetSnapshot().ShouldNotContain(r => r.Level >= LogLevel.Warning);
    }

    [Fact]
    public async Task StopAsync_WithAQueuedRequest_NeverAnswersIt2xx()
    {
        var accept = new PrefetchingAccept();
        // No wait of the listener elapses until the test advances this clock, so the drain never races the machine.
        var clock = new FakeTimeProvider();
        await using var sut = await HostHarness.StartAsync(accept.AcceptAsync, clock);
        using var slow = new TcpClient { SendBufferSize = BodyChunk.Length };
        await StartSlowBodyAsync(slow, sut.Port);

        // The loop is reading the slow body, so every earlier request has been received and counted.
        var receivedBeforeQueued = accept.Received;

        // The loop is busy with the slow body, so this complete request stays held, unserved, until the stop.
        using var queued = new TcpClient();
        await queued.ConnectAsync(IPAddress.Loopback, sut.Port).WaitAsync(Bound);
        var queuedStream = queued.GetStream();
        const string body = """{"id":"queued"}""";
        var request = $"POST {Path}/ HTTP/1.1\r\nHost: 127.0.0.1:{sut.Port}\r\nContent-Type: application/json\r\nContent-Length: {body.Length}\r\n\r\n{body}";
        await queuedStream.WriteAsync(Encoding.ASCII.GetBytes(request)).AsTask().WaitAsync(Bound);

        // This request's context is held before the stop begins.
        await accept.WaitForReceivedAsync(receivedBeforeQueued + 1);

        var requestedBeforeStop = accept.Requested;
        var stop = StopWhileReadingBodyAsync(sut);

        // The stop drains the request the listener holds; the queued event was not accepted.
        var answer = await ReadAnswerAsync(queuedStream);

        // The drain asks for one accept to take the queued request and, once it has aborted it, for another that
        // never comes: only then may the clock end the drain. Advancing earlier would skip the queued request, as
        // on Windows the answer arrives (http.sys resets the connection) before the drain has taken it.
        while (!stop.IsCompleted)
        {
            if (accept.Requested >= requestedBeforeStop + 2)
            {
                clock.Advance(TimeSpan.FromSeconds(1));
            }

            await Task.Delay(10);
        }

        await stop;
        IsSuccessStatusLine(answer).ShouldBeFalse($"the queued request was answered with: {answer}");
        if (!OperatingSystem.IsWindows())
        {
            // The managed listener writes the status on abort, so the drained request reads 503.
            // (http.sys on Windows resets an aborted request, so there the answer is empty.)
            answer.ShouldStartWith("HTTP/1.1 503", customMessage: $"the drained request was answered with: '{answer}'");
        }

        sut.Channel.Reader.TryRead(out _).ShouldBeFalse();
    }

    private static byte[] CreateBodyChunk()
    {
        var chunk = new byte[64 * 1024];
        Array.Fill(chunk, (byte)' ');
        return chunk;
    }

    /// <summary>
    /// Sends the head of a POST whose declared length is never reached and 16 MB of its body, so the
    /// listener is inside the body read when this returns.
    /// </summary>
    private static async Task<NetworkStream> StartSlowBodyAsync(TcpClient tcp, int port)
    {
        const int sentChunks = 256;
        await tcp.ConnectAsync(IPAddress.Loopback, port).WaitAsync(Bound);
        var stream = tcp.GetStream();
        var head = $"POST {Path}/ HTTP/1.1\r\nHost: 127.0.0.1:{port}\r\nContent-Type: application/json\r\nContent-Length: {BodyChunk.Length * (sentChunks + 2)}\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(head)).AsTask().WaitAsync(Bound);

        // 16 MB is more than the socket buffers hold: these writes complete only if the listener is reading the body.
        for (var i = 0; i < sentChunks; i++)
        {
            await stream.WriteAsync(BodyChunk).AsTask().WaitAsync(Bound);
        }

        return stream;
    }

    /// <summary>
    /// Stops the service while the slow client stays silent in the middle of its body, so the pending body read
    /// must end on the stopping token alone. When it does not, <c>StopAsync</c> gives up after <see cref="Bound"/>
    /// and the service task is still running.
    /// </summary>
    private static async Task StopWhileReadingBodyAsync(HostHarness sut)
    {
        using var cts = new CancellationTokenSource(Bound);
        await sut.Service.StopAsync(cts.Token);
        sut.Service.ExecuteTask!.IsCompleted.ShouldBeTrue("the stop waited for a client that went silent mid-body");
    }

    [Fact]
    public async Task ExhaustedStartRetries_StillFailTheService()
    {
        var (held, port) = OccupyFreePort();
        using var occupier = held;

        var options = HostHarness.CreateOptions(port);
        options.MaxListenerRetries = 0;
        using var service = new DebeziumHttpListener(
            options, System.Threading.Channels.Channel.CreateBounded<JsonElement>(1), new FakeLogger<DebeziumHttpListener>());

        await service.StartAsync(CancellationToken.None);

        await Should.ThrowAsync<HttpListenerException>(async () => await service.ExecuteTask!.WaitAsync(Bound));
    }

    [Fact]
    public async Task StartRetry_PrefixFreedAfterFirstFailure_LaterAttemptStartsAndServes()
    {
        var (held, port) = OccupyFreePort();
        using var occupier = held;
        var prefix = $"http://127.0.0.1:{port}{Path}/";

        var options = HostHarness.CreateOptions(port);
        options.MaxListenerRetries = 20;
        var channel = System.Threading.Channels.Channel.CreateBounded<JsonElement>(10);
        var logger = new FakeLogger<DebeziumHttpListener>();
        using var service = new DebeziumHttpListener(options, channel, logger);
        await service.StartAsync(CancellationToken.None);

        try
        {
            // The first attempt fails while the prefix is held (ListenerRetrying, EventId 11956).
            await WaitForLogAsync(logger, 11956);

            // Only the listener's prefix is released: the occupier's other prefix keeps the port taken,
            // so no other process can grab it before the next attempt.
            occupier.Prefixes.Remove(prefix).ShouldBeTrue();
            (await WaitForStartAsync(service, logger)).ShouldBeNull();

            using var client = new HttpClient();
            using var cts = new CancellationTokenSource(Bound);
            using var content = new StringContent("""{"id":"retried"}""", Encoding.UTF8, "application/json");
            using var response = await client.PostAsync(prefix, content, cts.Token);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            channel.Reader.TryRead(out var element).ShouldBeTrue();
            element.GetProperty("id").GetString().ShouldBe("retried");
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task FailingAccept_IsLoggedPausedAndRetried_AndAFailedDrainDoesNotFailTheStop()
    {
        var logger = new FakeLogger<DebeziumHttpListener>();
        using var service = await StartServiceAsync(port => CreateFailingAcceptService(port, TimeSpan.FromMilliseconds(10), logger), logger);

        // A second AcceptFailed (EventId 11969) proves the pause ended and the loop tried again.
        await WaitForLogAsync(logger, 11969, count: 2);
        service.ExecuteTask!.IsCompleted.ShouldBeFalse("a failed accept must not end the service");

        using var cts = new CancellationTokenSource(Bound);
        await service.StopAsync(cts.Token);

        service.ExecuteTask.IsCompletedSuccessfully.ShouldBeTrue();
        var ids = logger.Collector.GetSnapshot().Select(r => r.Id.Id).ToList();
        ids.ShouldContain(11953, "the drain's own accept failed and must be logged (RequestFailed)");
        ids.ShouldContain(11951, "the listener must still report that it stopped");
    }

    [Fact]
    public async Task FailingAccept_StopDuringThePause_EndsTheServiceWithoutWaitingForThePause()
    {
        var logger = new FakeLogger<DebeziumHttpListener>();
        using var service = await StartServiceAsync(port => CreateFailingAcceptService(port, TimeSpan.FromMinutes(10), logger), logger);
        await WaitForLogAsync(logger, 11969);

        using var cts = new CancellationTokenSource(Bound);
        await service.StopAsync(cts.Token);

        service.ExecuteTask!.IsCompletedSuccessfully.ShouldBeTrue("the stop must end the 10-minute pause, not wait for it");
        logger.Collector.GetSnapshot().Count(r => r.Id.Id == 11969).ShouldBe(1);
    }

    /// <summary>
    /// Runs the real accepts ahead of the service loop and holds each context until the loop (or the stop's
    /// drain) asks for it, so a test knows a request is held by the listener without guessing a delay.
    /// </summary>
    private sealed class PrefetchingAccept
    {
        private readonly Channel<HttpListenerContext> _held = System.Threading.Channels.Channel.CreateUnbounded<HttpListenerContext>();
        private Task? _pump;
        private int _received;
        private int _requested;

        /// <summary>How many requests the listener has handed over so far.</summary>
        public int Received => Volatile.Read(ref _received);

        /// <summary>How many accepts the service (its loop and its stop's drain) has asked for so far.</summary>
        public int Requested => Volatile.Read(ref _requested);

        public Task<HttpListenerContext> AcceptAsync(HttpListener listener)
        {
            Interlocked.Increment(ref _requested);

            // The service calls this from one loop at a time (then from the drain), so the pump starts once.
            _pump ??= PumpAsync(listener);
            return HandOverAsync();
        }

        /// <summary>
        /// Hands over a held context asynchronously even when it is already there, as the managed listener does
        /// with a queued request: a drain that does not wait for the accept must not find a completed task.
        /// </summary>
        private async Task<HttpListenerContext> HandOverAsync()
        {
            var context = await _held.Reader.ReadAsync();
            await Task.Delay(1);
            return context;
        }

        public async Task WaitForReceivedAsync(int count)
        {
            using var cts = new CancellationTokenSource(Bound);
            while (Received < count)
            {
                await Task.Delay(10, cts.Token);
            }
        }

        private async Task PumpAsync(HttpListener listener)
        {
            try
            {
                while (true)
                {
                    var context = await listener.GetContextAsync();
                    // Counted before it is handed over: a request being served is always already counted.
                    Interlocked.Increment(ref _received);
                    _held.Writer.TryWrite(context);
                }
            }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                // Normally the service closed the listener. The service gets the failure from the next accept,
                // so an earlier one is logged by it instead of leaving it waiting.
                _held.Writer.TryComplete(ex);
            }
        }
    }

    /// <summary>A service whose every accept fails, pausing <paramref name="retryDelay"/> after each failure.</summary>
    private static DebeziumHttpListener CreateFailingAcceptService(
        int port, TimeSpan retryDelay, FakeLogger<DebeziumHttpListener> logger)
    {
        var options = HostHarness.CreateOptions(port);
        options.ListenerRetryDelay = retryDelay;
        return new DebeziumHttpListener(options, System.Threading.Channels.Channel.CreateBounded<JsonElement>(1), logger)
        {
            AcceptContextAsync = static _ => throw new InvalidOperationException("accept failed")
        };
    }

    /// <summary>Reads until the server closes or resets the connection.</summary>
    private static async Task<string> ReadAnswerAsync(NetworkStream stream)
    {
        using var answer = new MemoryStream();
        try
        {
            await stream.CopyToAsync(answer).WaitAsync(Bound);
        }
        catch (IOException)
        {
            // A reset is how an aborted connection can end.
        }

        return Encoding.ASCII.GetString(answer.ToArray());
    }

    /// <summary>True when the raw answer starts with an HTTP status line of the 2xx class.</summary>
    private static bool IsSuccessStatusLine(string answer) =>
        answer.StartsWith("HTTP/", StringComparison.Ordinal) &&
        answer.Split(' ', 3) is [_, { Length: 3 } code, ..] &&
        code[0] == '2';

    /// <summary>
    /// Waits for the listener's own "started" log (EventId 11950); returns <c>null</c> once it is written, or the
    /// failure of the start. Probing over HTTP instead could be answered by whatever else holds the port.
    /// </summary>
    private static async Task<Exception?> WaitForStartAsync(DebeziumHttpListener service, FakeLogger<DebeziumHttpListener> logger)
    {
        var waited = Stopwatch.StartNew();
        while (!logger.Collector.GetSnapshot().Any(r => r.Id.Id == ListenerStartedEventId))
        {
            var task = service.ExecuteTask!;
            if (task.IsCompleted)
            {
                return task.Exception?.GetBaseException() ?? new InvalidOperationException("the service ended without starting");
            }

            if (waited.Elapsed > Bound)
            {
                return new TimeoutException($"no start within {Bound}");
            }

            await Task.Delay(10);
        }

        return null;
    }

    /// <summary>
    /// Starts a service built by <paramref name="create"/> for a free port, retrying on a new port when the
    /// bind fails (see <see cref="HostHarness.StartAsync"/>). The options it builds must not retry the start.
    /// Any other failure of the start is thrown at once.
    /// </summary>
    private static async Task<DebeziumHttpListener> StartServiceAsync(
        Func<int, DebeziumHttpListener> create,
        FakeLogger<DebeziumHttpListener> logger)
    {
        var failures = new List<string>();
        for (var attempt = 1; attempt <= MaxStartAttempts; attempt++)
        {
            var port = HostHarness.GetFreePort();
            var service = create(port);
            await service.StartAsync(CancellationToken.None);
            var failure = await WaitForStartAsync(service, logger);
            if (failure is null)
            {
                return service;
            }

            if (failure is not HttpListenerException)
            {
                service.Dispose();
                throw new InvalidOperationException("The Debezium listener failed to start.", failure);
            }

            failures.Add($"attempt {attempt}, port {port}: {failure}");
            await service.StopAsync(CancellationToken.None);
            service.Dispose();
            logger.Collector.Clear();
        }

        throw new InvalidOperationException(
            $"The Debezium listener did not start.{Environment.NewLine}{string.Join(Environment.NewLine, failures)}");
    }

    /// <summary>
    /// Starts a listener on a second prefix of <paramref name="port"/>, which keeps the port taken while the
    /// listener's own prefix is free.
    /// </summary>
    private static HttpListener HoldPort(int port)
    {
        var holder = new HttpListener();
        holder.Prefixes.Add($"http://127.0.0.1:{port}{Path}-holder/");
        holder.Start();
        return holder;
    }

    /// <summary>
    /// Binds an <see cref="HttpListener"/> on a free port to hold the listener's prefix and a second one (see
    /// <see cref="HoldPort"/>), retrying on a new port when another process took the chosen one first.
    /// </summary>
    private static (HttpListener Occupier, int Port) OccupyFreePort()
    {
        var failures = new List<string>();
        for (var attempt = 1; attempt <= MaxStartAttempts; attempt++)
        {
            var port = HostHarness.GetFreePort();
            var occupier = new HttpListener();
            occupier.Prefixes.Add($"http://127.0.0.1:{port}{Path}/");
            occupier.Prefixes.Add($"http://127.0.0.1:{port}{Path}-holder/");
            try
            {
                occupier.Start();
                return (occupier, port);
            }
            catch (HttpListenerException ex)
            {
                failures.Add($"attempt {attempt}, port {port}: {ex.GetType().FullName}: {ex.Message}");
                occupier.Close();
            }
        }

        throw new InvalidOperationException(
            $"No free port could be held.{Environment.NewLine}{string.Join(Environment.NewLine, failures)}");
    }

    private static async Task WaitForLogAsync(FakeLogger<DebeziumHttpListener> logger, int eventId, int count = 1)
    {
        using var cts = new CancellationTokenSource(Bound);
        while (logger.Collector.GetSnapshot().Count(r => r.Id.Id == eventId) < count)
        {
            await Task.Delay(10, cts.Token);
        }
    }

    private sealed class HostHarness : IAsyncDisposable
    {
        private readonly HttpClient _client = new();
        private readonly int _port;

        private HostHarness(IHost host, int port, Channel<JsonElement> channel, FakeLogger<DebeziumHttpListener> logger)
        {
            Host = host;
            _port = port;
            Channel = channel;
            Logger = logger;
        }

        public IHost Host { get; }

        public Channel<JsonElement> Channel { get; }

        public FakeLogger<DebeziumHttpListener> Logger { get; }

        public IHostApplicationLifetime Lifetime => Host.Services.GetRequiredService<IHostApplicationLifetime>();

        public DebeziumHttpListener Service => Host.Services.GetServices<IHostedService>().OfType<DebeziumHttpListener>().Single();

        public int Port => _port;

        private string Url => $"http://127.0.0.1:{_port}{Path}/";

        public static DebeziumCdcOptions CreateOptions(int port) => new()
        {
            ListenUrl = "http://127.0.0.1",
            ListenPort = port,
            ListenPath = Path,
            ChannelCapacity = 10,
            MaxListenerRetries = 0,
            ListenerRetryDelay = TimeSpan.FromMilliseconds(50)
        };

        public static int GetFreePort()
        {
            using var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            return ((IPEndPoint)probe.LocalEndpoint).Port;
        }

        /// <summary>
        /// Starts the host on a free port. <see cref="HttpListener"/> rejects port 0, so another process can take
        /// the port between <see cref="GetFreePort"/> and the bind: a failed start is retried on a new port, a
        /// bounded number of times, and the last failure lists every attempt with its port and cause. Only a bind
        /// failure (<see cref="HttpListenerException"/>) is retried.
        /// </summary>
        public static async Task<HostHarness> StartAsync(
            Func<HttpListener, Task<HttpListenerContext>>? accept = null,
            TimeProvider? clock = null)
        {
            var failures = new List<string>();
            for (var attempt = 1; attempt <= MaxStartAttempts; attempt++)
            {
                var port = GetFreePort();
                var channel = System.Threading.Channels.Channel.CreateBounded<JsonElement>(10);
                var logger = new FakeLogger<DebeziumHttpListener>();
                var host = new HostBuilder()
                    .ConfigureServices(services =>
                    {
                        services.AddSingleton<IHostedService>(_ => new DebeziumHttpListener(CreateOptions(port), channel, logger)
                        {
                            AcceptContextAsync = accept ?? (static listener => listener.GetContextAsync()),
                            TimeProvider = clock ?? TimeProvider.System
                        });
                    })
                    .Build();

                var harness = new HostHarness(host, port, channel, logger);
                // The service runs in the background: a failed bind shows on its task, not as a throw of the start.
                await host.StartAsync();
                var failure = await WaitForStartAsync(harness.Service, logger);

                if (failure is null)
                {
                    try
                    {
                        using var probe = await harness.PostWithRetryAsync("""{"probe":true}""", drain: true);
                        return harness;
                    }
                    catch
                    {
                        await harness.DisposeAsync();
                        throw;
                    }
                }

                var report = $"attempt {attempt}, port {port}: {failure}";
                try
                {
                    await harness.DisposeAsync();
                }
                catch (Exception ex)
                {
                    // Since .NET 11 the host's stop rethrows a failed background service: the failure reported above.
                    report = $"{report}{Environment.NewLine}stop of the failed host: {ex.Message}";
                }

                if (failure is not HttpListenerException)
                {
                    throw new InvalidOperationException($"The Debezium listener failed to start.{Environment.NewLine}{report}", failure);
                }

                failures.Add(report);
            }

            throw new InvalidOperationException(
                $"The Debezium listener did not start.{Environment.NewLine}{string.Join(Environment.NewLine, failures)}");
        }

        /// <summary>
        /// Declares a longer Content-Length than it sends, then drops the connection: the
        /// server fails while reading the body and while answering the gone client.
        /// </summary>
        public async Task SendTruncatedRequestAsync(Func<Task>? beforeDrop = null)
        {
            using var tcp = new TcpClient();
            await tcp.ConnectAsync(IPAddress.Loopback, _port).WaitAsync(Bound);
            var request = $"POST {Path}/ HTTP/1.1\r\nHost: 127.0.0.1:{_port}\r\nContent-Type: application/json\r\nContent-Length: 1000\r\n\r\n{{\"partial\":";
            var bytes = Encoding.ASCII.GetBytes(request);
            var stream = tcp.GetStream();
            await stream.WriteAsync(bytes).AsTask().WaitAsync(Bound);
            await stream.FlushAsync();
            if (beforeDrop is not null)
            {
                await beforeDrop();
            }

            tcp.Client.LingerState = new LingerOption(true, 0); // abortive close (RST)
            tcp.Close();
        }

        /// <summary>Posts until the listener answers (it binds asynchronously and may be mid-recovery).</summary>
        public async Task<HttpResponseMessage> PostWithRetryAsync(string body, bool drain = false)
        {
            using var cts = new CancellationTokenSource(Bound);
            while (true)
            {
                try
                {
                    using var content = new StringContent(body, Encoding.UTF8, new MediaTypeHeaderValue("application/json"));
                    var response = await _client.PostAsync(Url, content, cts.Token);
                    if (drain)
                    {
                        Channel.Reader.TryRead(out _);
                    }

                    return response;
                }
                catch (HttpRequestException)
                {
                    await Task.Delay(25, cts.Token);
                }
            }
        }

        public async ValueTask DisposeAsync()
        {
            _client.Dispose();
            try
            {
                await Host.StopAsync();
            }
            finally
            {
                Host.Dispose();
            }
        }
    }
}
