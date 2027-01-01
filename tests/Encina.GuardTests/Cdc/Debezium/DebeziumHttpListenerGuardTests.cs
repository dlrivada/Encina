using System.Text.Json;
using System.Threading.Channels;
using Encina.Cdc.Debezium;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.GuardTests.Cdc.Debezium;

/// <summary>
/// Guard tests for the <see cref="DebeziumHttpListener"/> constructor: null arguments are rejected with the
/// right parameter name, valid arguments build the service, and a listen URL that is not http or https is
/// rejected when the service starts, and an out-of-range retry count gives the base retry delay.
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
    public async Task ExecuteAsync_ListenUrlNotHttp_FailsWithArgumentException()
    {
        var options = new DebeziumCdcOptions { ListenUrl = "ftp://127.0.0.1", MaxListenerRetries = 0 };
        using var sut = new DebeziumHttpListener(
            options, Channel.CreateUnbounded<JsonElement>(), NullLogger<DebeziumHttpListener>.Instance);

        await sut.StartAsync(CancellationToken.None);

        // HttpListener accepts only http:// and https:// prefixes; the exhausted start surfaces the rejection.
        await Should.ThrowAsync<ArgumentException>(() => sut.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(30)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void GetRetryDelay_RetryCountBelowOne_ReturnsTheBaseDelay(int retryCount)
    {
        var baseDelay = TimeSpan.FromSeconds(2);

        DebeziumHttpListener.GetRetryDelay(baseDelay, retryCount).ShouldBe(baseDelay);
    }
}
