using System.Text.Json;
using System.Threading.Channels;
using Encina.Cdc.Debezium;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.GuardTests.Cdc.Debezium;

/// <summary>
/// Guard tests for the <see cref="DebeziumHttpListener"/> constructor: null arguments are rejected with the
/// right parameter name, and valid arguments build the service.
/// </summary>
[Trait("Category", "Guard")]
public sealed class DebeziumHttpListenerGuardTests
{
    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var channel = Channel.CreateUnbounded<JsonElement>();

        var act = () => new DebeziumHttpListener(null!, channel, NullLogger<DebeziumHttpListener>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullChannel_ThrowsArgumentNullException()
    {
        var act = () => new DebeziumHttpListener(new DebeziumCdcOptions(), null!, NullLogger<DebeziumHttpListener>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("channel");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var channel = Channel.CreateUnbounded<JsonElement>();

        var act = () => new DebeziumHttpListener(new DebeziumCdcOptions(), channel, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public void Constructor_ValidArguments_CreatesListener()
    {
        var channel = Channel.CreateUnbounded<JsonElement>();

        using var sut = new DebeziumHttpListener(
            new DebeziumCdcOptions(), channel, NullLogger<DebeziumHttpListener>.Instance);

        sut.ShouldNotBeNull();
    }

    [Fact]
    public async Task StartAndStop_ValidArguments_BindsAndReleasesTheListener()
    {
        int port;
        using (var probe = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0))
        {
            probe.Start();
            port = ((System.Net.IPEndPoint)probe.LocalEndpoint).Port;
        }

        var options = new DebeziumCdcOptions { ListenUrl = "http://127.0.0.1", ListenPort = port, MaxListenerRetries = 0 };
        using var sut = new DebeziumHttpListener(
            options, Channel.CreateUnbounded<JsonElement>(), NullLogger<DebeziumHttpListener>.Instance);

        await sut.StartAsync(CancellationToken.None);
        await sut.StopAsync(CancellationToken.None);

        sut.ExecuteTask!.IsCompletedSuccessfully.ShouldBeTrue();
    }
}
