using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Encina.Cdc.Debezium;
using Microsoft.Extensions.Logging.Testing;
using Shouldly;

namespace Encina.UnitTests.Cdc.Debezium;

/// <summary>
/// Unit tests for <see cref="DebeziumHttpListener"/>, driven through a real loopback listener.
/// </summary>
public sealed class DebeziumHttpListenerTests
{
    private const string Path = "/debezium";

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 4)]
    [InlineData(3, 8)]
    public void GetRetryDelay_DoublesPerFailedAttempt(int retryCount, int expectedSeconds)
    {
        DebeziumHttpListener.GetRetryDelay(TimeSpan.FromSeconds(2), retryCount)
            .ShouldBe(TimeSpan.FromSeconds(expectedSeconds));
    }

    [Theory]
    [InlineData(20)]
    [InlineData(1_000)]
    [InlineData(int.MaxValue)]
    public void GetRetryDelay_LargeAttemptCount_IsCappedWithoutOverflow(int retryCount)
    {
        var delay = DebeziumHttpListener.GetRetryDelay(TimeSpan.FromSeconds(2), retryCount);

        delay.ShouldBe(DebeziumHttpListener.MaxRetryBackoff);
    }

    [Fact]
    public void GetRetryDelay_BaseDelayLongerThanTheCap_KeepsTheBaseDelay()
    {
        var baseDelay = DebeziumHttpListener.MaxRetryBackoff * 3;

        DebeziumHttpListener.GetRetryDelay(baseDelay, 50).ShouldBe(baseDelay);
    }

    [Fact]
    public async Task Post_ValidJson_Returns200AndWritesEventToChannel()
    {
        await using var sut = await StartAsync(capacity: 10);

        var response = await sut.PostAsync("""{"id":"abc","value":42}""");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        sut.Channel.Reader.TryRead(out var element).ShouldBeTrue();
        element.GetProperty("id").GetString().ShouldBe("abc");
        element.GetProperty("value").GetInt32().ShouldBe(42);
    }

    [Fact]
    public async Task Post_MalformedJson_Returns400AndWritesNothing()
    {
        await using var sut = await StartAsync(capacity: 10);

        var response = await sut.PostAsync("{not json");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        sut.Channel.Reader.TryRead(out _).ShouldBeFalse();
    }

    [Fact]
    public async Task Post_WhitespaceBody_Returns400()
    {
        await using var sut = await StartAsync(capacity: 10);

        var response = await sut.PostAsync("   ");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Post_ChannelFull_Returns503()
    {
        await using var sut = await StartAsync(capacity: 1);

        (await sut.PostAsync("{}")).StatusCode.ShouldBe(HttpStatusCode.OK);
        var second = await sut.PostAsync("{}");

        second.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Get_Returns405()
    {
        await using var sut = await StartAsync(capacity: 10);

        var response = await sut.Client.GetAsync(sut.Url);

        response.StatusCode.ShouldBe(HttpStatusCode.MethodNotAllowed);
    }

    [Fact]
    public async Task Post_BearerTokenConfigured_RejectsMissingOrWrongTokenAndAcceptsMatch()
    {
        await using var sut = await StartAsync(capacity: 10, bearerToken: "secret");

        (await sut.PostAsync("{}")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await sut.PostAsync("{}", "Bearer wrong")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await sut.PostAsync("{}", "Bearer secret")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task StartAsync_PickedPortTaken_StartsOnTheNextPort()
    {
        using var holder = new TcpListener(IPAddress.Loopback, 0);
        holder.Start();
        var answering = AnswerEveryRequestAsync(holder);
        var takenPort = ((IPEndPoint)holder.LocalEndpoint).Port;
        var picked = new List<int>();

        await using (var sut = await StartAsync(capacity: 10, nextPort: () =>
        {
            picked.Add(picked.Count == 0 ? takenPort : GetFreePort());
            return picked[^1];
        }))
        {
            (await sut.PostAsync("{}")).StatusCode.ShouldBe(HttpStatusCode.OK);
            sut.Channel.Reader.TryRead(out _).ShouldBeTrue();
            picked.Count.ShouldBe(2);
            sut.Url.ShouldContain($":{picked[1]}/");
        }

        holder.Stop();
        await answering;
    }

    /// <summary>A foreign server on the port: it answers 200 to whatever reaches it, until it is stopped.</summary>
    private static async Task AnswerEveryRequestAsync(TcpListener holder)
    {
        var response = "HTTP/1.1 200 OK\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"u8.ToArray();
        var buffer = new byte[4096];

        while (true)
        {
            TcpClient client;
            try
            {
                client = await holder.AcceptTcpClientAsync();
            }
            catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
            {
                return;
            }

            using (client)
            {
                try
                {
                    var stream = client.GetStream();
                    _ = await stream.ReadAsync(buffer);
                    await stream.WriteAsync(response);
                }
                catch (IOException)
                {
                    // The client gave up on this request.
                }
            }
        }
    }

    /// <summary>
    /// Starts a listener on a picked port. The port is free only until it is picked, so a failed start is
    /// repeated with a new listener on a new port.
    /// </summary>
    private static async Task<ListenerHarness> StartAsync(
        int capacity,
        string? bearerToken = null,
        Func<int>? nextPort = null)
    {
        const int maxAttempts = 5;
        nextPort ??= GetFreePort;
        var failures = new StringBuilder();

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            var port = nextPort();
            var options = new DebeziumCdcOptions
            {
                ListenUrl = "http://127.0.0.1",
                ListenPort = port,
                ListenPath = Path,
                BearerToken = bearerToken,
                ChannelCapacity = capacity,
                MaxListenerRetries = 0
            };
            var channel = Channel.CreateBounded<JsonElement>(capacity);
            var logger = new FakeLogger<DebeziumHttpListener>();
            var listener = new DebeziumHttpListener(options, channel, logger);
            await listener.StartAsync(CancellationToken.None);

            var harness = new ListenerHarness(listener, channel, $"http://127.0.0.1:{port}{Path}/");
            if (await harness.TryWaitUntilListeningAsync(bearerToken))
            {
                return harness;
            }

            await harness.DisposeAsync();

            failures.AppendLine().Append(CultureInfo.InvariantCulture, $"Attempt {attempt}, port {port}:");
            foreach (var entry in logger.Collector.GetSnapshot())
            {
                // The logged exception is redacted: its message is the original exception type.
                failures.Append(CultureInfo.InvariantCulture, $" [{entry.Level} {entry.Id.Id} {entry.Exception?.Message}]");
            }
        }

        throw new InvalidOperationException($"The Debezium listener did not start.{failures}");
    }

    private static int GetFreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }

    private sealed class ListenerHarness(DebeziumHttpListener listener, Channel<JsonElement> channel, string url)
        : IAsyncDisposable
    {
        public Channel<JsonElement> Channel { get; } = channel;

        public string Url { get; } = url;

        public HttpClient Client { get; } = new();

        /// <summary>
        /// Posts an event until it arrives in this listener's channel, so an answer from another holder of the
        /// port does not count. Gives up when the background service has ended or after five seconds.
        /// </summary>
        public async Task<bool> TryWaitUntilListeningAsync(string? bearerToken)
        {
            var authorization = bearerToken is null ? null : $"Bearer {bearerToken}";
            var elapsed = Stopwatch.StartNew();

            while (listener.ExecuteTask is { IsCompleted: false } && elapsed.Elapsed < TimeSpan.FromSeconds(5))
            {
                try
                {
                    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(1));
                    using var probe = await PostAsync("{}", authorization, timeout.Token);
                    if (Channel.Reader.TryRead(out _))
                    {
                        // A probe that timed out may have been stored as well.
                        while (Channel.Reader.TryRead(out _))
                        {
                        }

                        return true;
                    }
                }
                catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
                {
                    // Not listening yet, or no answer in time.
                }

                await Task.Delay(50);
            }

            return false;
        }

        public Task<HttpResponseMessage> PostAsync(
            string body,
            string? authorization = null,
            CancellationToken cancellationToken = default)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, Url)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };

            if (authorization is not null)
            {
                request.Headers.TryAddWithoutValidation("Authorization", authorization);
            }

            return Client.SendAsync(request, cancellationToken);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await listener.StopAsync(CancellationToken.None);
            listener.Dispose();
        }
    }
}
