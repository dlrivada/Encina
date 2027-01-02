using System.Diagnostics;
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
    public async Task Start_ChosenPortAlreadyTaken_StartsOnAnotherPortAndServes()
    {
        using var occupier = new TcpListener(IPAddress.Loopback, 0);
        occupier.Start();
        var taken = ((IPEndPoint)occupier.LocalEndpoint).Port;
        var picks = 0;

        await using var sut = await StartAsync(capacity: 10, pickPort: () => picks++ == 0 ? taken : GetFreePort());

        picks.ShouldBeGreaterThan(1);
        sut.Url.ShouldNotContain($":{taken}/");
        (await sut.PostAsync("{}")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Start_EveryChosenPortTaken_FailsWithThePortAndTheCause()
    {
        using var occupier = new TcpListener(IPAddress.Loopback, 0);
        occupier.Start();
        var taken = ((IPEndPoint)occupier.LocalEndpoint).Port;

        var failure = await Should.ThrowAsync<InvalidOperationException>(
            () => StartAsync(capacity: 10, pickPort: () => taken));

        for (var attempt = 1; attempt <= MaxStartAttempts; attempt++)
        {
            failure.Message.ShouldContain($"attempt {attempt}, port {taken}");
        }

        failure.Message.ShouldContain($"log {ListenerStartFailedEventId}:");
        failure.Message.ShouldContain("bind probe: System.Net.");
    }

    private const int MaxStartAttempts = 5;

    /// <summary>EventId of <c>DebeziumCdcLog.ListenerStarted</c>.</summary>
    private const int ListenerStartedEventId = 11950;

    /// <summary>EventId of <c>DebeziumCdcLog.ListenerStartFailed</c>.</summary>
    private const int ListenerStartFailedEventId = 11957;

    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Starts a listener. <see cref="HttpListener"/> rejects port 0, so the port cannot be chosen by the
    /// bind itself and another process can take it between <see cref="GetFreePort"/> and the bind. A failed
    /// start is therefore retried on a new port, a bounded number of times, and the last failure lists
    /// every attempt with its port, the listener's log and the cause.
    /// </summary>
    private static async Task<ListenerHarness> StartAsync(
        int capacity,
        string? bearerToken = null,
        Func<int>? pickPort = null)
    {
        pickPort ??= GetFreePort;
        var failures = new List<string>();

        for (var attempt = 1; attempt <= MaxStartAttempts; attempt++)
        {
            var port = pickPort();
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

            var url = $"http://127.0.0.1:{port}{Path}/";
            if (await HasStartedAsync(listener, logger))
            {
                return new ListenerHarness(listener, channel, url);
            }

            failures.Add($"attempt {attempt}, port {port}: {DescribeFailure(listener, logger, url)}");
            // Bounded: a listener stuck inside its own start must not hide the collected failures.
            using var stopTimeout = new CancellationTokenSource(StopTimeout);
            await listener.StopAsync(stopTimeout.Token);
            listener.Dispose();
        }

        throw new InvalidOperationException(
            $"The Debezium listener did not start.{Environment.NewLine}{string.Join(Environment.NewLine, failures)}");
    }

    /// <summary>
    /// Waits for the listener's own "started" log. Probing over HTTP instead could be answered by whatever
    /// else holds the port.
    /// </summary>
    private static async Task<bool> HasStartedAsync(
        DebeziumHttpListener listener,
        FakeLogger<DebeziumHttpListener> logger)
    {
        var waited = Stopwatch.StartNew();
        while (!logger.Collector.GetSnapshot().Any(record => record.Id.Id == ListenerStartedEventId))
        {
            if (listener.ExecuteTask!.IsCompleted || waited.Elapsed > StartTimeout)
            {
                return false;
            }

            await Task.Delay(10);
        }

        return true;
    }

    private static string DescribeFailure(
        DebeziumHttpListener listener,
        FakeLogger<DebeziumHttpListener> logger,
        string prefix)
    {
        var task = listener.ExecuteTask!;
        var fault = task.IsCompleted
            ? task.Exception?.GetBaseException().ToString() ?? "the service ended without starting"
            : $"no start within {StartTimeout}";
        var log = logger.Collector.GetSnapshot().Select(record => $"  log {record.Id.Id}: {record.Message} {record.Exception}");

        return string.Join(Environment.NewLine, [fault, .. log, $"  bind probe: {ProbeBind(prefix)}"]);
    }

    /// <summary>
    /// The listener logs the start exception without its message, so bind the same prefix again to show the
    /// operating system's reason.
    /// </summary>
    private static string ProbeBind(string prefix)
    {
        using var probe = new HttpListener();
        probe.Prefixes.Add(prefix);
        try
        {
            probe.Start();
            return "the prefix binds now";
        }
        catch (Exception ex) when (ex is HttpListenerException or SocketException)
        {
            return $"{ex.GetType().FullName}: {ex.Message}";
        }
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

        public Task<HttpResponseMessage> PostAsync(string body, string? authorization = null)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, Url)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };

            if (authorization is not null)
            {
                request.Headers.TryAddWithoutValidation("Authorization", authorization);
            }

            return Client.SendAsync(request);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await listener.StopAsync(CancellationToken.None);
            listener.Dispose();
        }
    }
}
