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
using Shouldly;

namespace Encina.UnitTests.HostedServices.Encina.Cdc.Debezium;

/// <summary>
/// Host tests for <see cref="DebeziumHttpListener"/>: a failing request must not stop the host,
/// cancellation ends the loop cleanly and exhausted start retries still surface (#4298, ADR-052).
/// </summary>
public sealed class DebeziumHttpListenerHostTests
{
    private const string Path = "/debezium";
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(30);
    private static readonly byte[] BodyChunk = CreateBodyChunk();

    [Fact]
    public async Task FaultingRequest_DoesNotStopHost_AndNextValidPostReachesChannel()
    {
        await using var sut = await HostHarness.StartAsync();

        await sut.SendTruncatedRequestAsync();

        // A valid POST is answered only when the loop survived the faulting request.
        using var response = await sut.PostWithRetryAsync("""{"id":"after-fault"}""");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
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

        using var cts = new CancellationTokenSource(Bound);
        await sut.Host.StopAsync(cts.Token);

        sut.Service.ExecuteTask!.IsCompletedSuccessfully.ShouldBeTrue();

        // The port is released: another listener can bind the same prefix.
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
        await using var sut = await HostHarness.StartAsync();
        using var slow = new TcpClient { SendBufferSize = BodyChunk.Length };
        await StartSlowBodyAsync(slow, sut.Port);

        // The loop is busy with the slow body, so this complete request waits in the listener's queue.
        using var queued = new TcpClient();
        await queued.ConnectAsync(IPAddress.Loopback, sut.Port).WaitAsync(Bound);
        var queuedStream = queued.GetStream();
        const string body = """{"id":"queued"}""";
        var request = $"POST {Path}/ HTTP/1.1\r\nHost: 127.0.0.1:{sut.Port}\r\nContent-Type: application/json\r\nContent-Length: {body.Length}\r\n\r\n{body}";
        await queuedStream.WriteAsync(Encoding.ASCII.GetBytes(request)).AsTask().WaitAsync(Bound);

        // HttpListener exposes no signal for "request queued"; parsing a few bytes on loopback takes far less than this.
        // The managed listener's own answer below tells whether the request was queued in time.
        await Task.Delay(TimeSpan.FromMilliseconds(500));

        await StopWhileReadingBodyAsync(sut);

        // Closing the managed listener answers the requests it still holds; the queued event was not accepted.
        var answer = await ReadAnswerAsync(queuedStream);
        IsSuccessStatusLine(answer).ShouldBeFalse($"the queued request was answered with: {answer}");
        if (!OperatingSystem.IsWindows())
        {
            // Only a request the stop drained gets 503; an empty answer means it never reached the queue, which
            // would prove nothing. (http.sys on Windows resets an aborted request, so there the answer is empty.)
            answer.ShouldStartWith(
                "HTTP/1.1 503",
                customMessage: $"the queued request did not reach the listener's queue within 500 ms, so this run proves nothing; answer: '{answer}'");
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
        var port = HostHarness.GetFreePort();
        var prefix = $"http://127.0.0.1:{port}{Path}/";
        using var occupier = new HttpListener();
        occupier.Prefixes.Add(prefix);
        occupier.Start();

        var options = HostHarness.CreateOptions(port);
        options.MaxListenerRetries = 0;
        using var service = new DebeziumHttpListener(
            options, System.Threading.Channels.Channel.CreateBounded<JsonElement>(1), new FakeLogger<DebeziumHttpListener>());

        await service.StartAsync(CancellationToken.None);

        await Should.ThrowAsync<HttpListenerException>(async () => await service.ExecuteTask!.WaitAsync(Bound));
    }

    [Fact]
    public async Task StartRetry_PortFreedAfterFirstFailure_LaterAttemptStartsAndServes()
    {
        var port = HostHarness.GetFreePort();
        var prefix = $"http://127.0.0.1:{port}{Path}/";
        using var occupier = new HttpListener();
        occupier.Prefixes.Add(prefix);
        occupier.Start();

        var options = HostHarness.CreateOptions(port);
        options.MaxListenerRetries = 20;
        var channel = System.Threading.Channels.Channel.CreateBounded<JsonElement>(10);
        var logger = new FakeLogger<DebeziumHttpListener>();
        using var service = new DebeziumHttpListener(options, channel, logger);
        await service.StartAsync(CancellationToken.None);

        try
        {
            // The first attempt fails while the port is held (ListenerRetrying, EventId 11956).
            await WaitForLogAsync(logger, 11956);
            occupier.Close();

            using var client = new HttpClient();
            using var cts = new CancellationTokenSource(Bound);
            HttpStatusCode? status = null;
            while (status is null)
            {
                try
                {
                    using var content = new StringContent("""{"id":"retried"}""", Encoding.UTF8, "application/json");
                    using var response = await client.PostAsync(prefix, content, cts.Token);
                    status = response.StatusCode;
                }
                catch (HttpRequestException)
                {
                    await Task.Delay(25, cts.Token);
                }
            }

            status.ShouldBe(HttpStatusCode.OK);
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
        var options = HostHarness.CreateOptions(HostHarness.GetFreePort());
        options.ListenerRetryDelay = TimeSpan.FromMilliseconds(10);
        var logger = new FakeLogger<DebeziumHttpListener>();
        using var service = new DebeziumHttpListener(
            options, System.Threading.Channels.Channel.CreateBounded<JsonElement>(1), logger)
        {
            AcceptContextAsync = static _ => throw new InvalidOperationException("accept failed")
        };
        await service.StartAsync(CancellationToken.None);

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
        var options = HostHarness.CreateOptions(HostHarness.GetFreePort());
        options.ListenerRetryDelay = TimeSpan.FromMinutes(10);
        var logger = new FakeLogger<DebeziumHttpListener>();
        using var service = new DebeziumHttpListener(
            options, System.Threading.Channels.Channel.CreateBounded<JsonElement>(1), logger)
        {
            AcceptContextAsync = static _ => throw new InvalidOperationException("accept failed")
        };
        await service.StartAsync(CancellationToken.None);
        await WaitForLogAsync(logger, 11969);

        using var cts = new CancellationTokenSource(Bound);
        await service.StopAsync(cts.Token);

        service.ExecuteTask!.IsCompletedSuccessfully.ShouldBeTrue("the stop must end the 10-minute pause, not wait for it");
        logger.Collector.GetSnapshot().Count(r => r.Id.Id == 11969).ShouldBe(1);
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

        public static async Task<HostHarness> StartAsync()
        {
            var port = GetFreePort();
            var channel = System.Threading.Channels.Channel.CreateBounded<JsonElement>(10);
            var logger = new FakeLogger<DebeziumHttpListener>();
            var host = new HostBuilder()
                .ConfigureServices(services =>
                {
                    services.AddSingleton(CreateOptions(port));
                    services.AddSingleton(channel);
                    services.AddSingleton<ILogger<DebeziumHttpListener>>(logger);
                    services.AddHostedService<DebeziumHttpListener>();
                })
                .Build();

            var harness = new HostHarness(host, port, channel, logger);
            try
            {
                await host.StartAsync();
                using var probe = await harness.PostWithRetryAsync("""{"probe":true}""", drain: true);
                return harness;
            }
            catch
            {
                await harness.DisposeAsync();
                throw;
            }
        }

        /// <summary>
        /// Declares a longer Content-Length than it sends, then drops the connection: the
        /// server fails while reading the body and while answering the gone client.
        /// </summary>
        public async Task SendTruncatedRequestAsync()
        {
            using var tcp = new TcpClient();
            await tcp.ConnectAsync(IPAddress.Loopback, _port).WaitAsync(Bound);
            var request = $"POST {Path}/ HTTP/1.1\r\nHost: 127.0.0.1:{_port}\r\nContent-Type: application/json\r\nContent-Length: 1000\r\n\r\n{{\"partial\":";
            var bytes = Encoding.ASCII.GetBytes(request);
            var stream = tcp.GetStream();
            await stream.WriteAsync(bytes).AsTask().WaitAsync(Bound);
            await stream.FlushAsync();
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
            await Host.StopAsync();
            Host.Dispose();
        }
    }
}
