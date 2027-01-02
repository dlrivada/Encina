using Encina.SignalR;

using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.GuardTests.SignalR;

/// <summary>
/// Guard tests for the SignalR integration (#4607): the hub, the registration extensions, the allow-list options
/// and the startup check reject null arguments.
/// </summary>
public sealed class SignalRGuardTests
{
    public sealed record Ping(string Value) : IQuery<string>;

    private sealed class TestHub(IEncina encina, IOptions<SignalROptions> options, ILogger logger)
        : EncinaHub(encina, options, logger);

    private static readonly IOptions<SignalROptions> Opts = Options.Create(new SignalROptions());

    [Fact]
    public void Hub_NullEncina_Throws()
        => Should.Throw<ArgumentNullException>(() => new TestHub(null!, Opts, NullLogger.Instance))
            .ParamName.ShouldBe("encina");

    [Fact]
    public void Hub_NullOptions_Throws()
        => Should.Throw<ArgumentNullException>(() => new TestHub(Substitute.For<IEncina>(), null!, NullLogger.Instance))
            .ParamName.ShouldBe("options");

    [Fact]
    public void Hub_NullLogger_Throws()
        => Should.Throw<ArgumentNullException>(() => new TestHub(Substitute.For<IEncina>(), Opts, null!))
            .ParamName.ShouldBe("logger");

    [Fact]
    public void Hub_ValidArguments_Constructs()
    {
        using var hub = new TestHub(Substitute.For<IEncina>(), Opts, NullLogger.Instance);

        hub.ShouldNotBeNull();
    }

    [Fact]
    public void AddEncinaSignalR_NullServices_Throws()
    {
        IServiceCollection services = null!;

        Should.Throw<ArgumentNullException>(() => services.AddEncinaSignalR())
            .ParamName.ShouldBe("services");
        Should.Throw<ArgumentNullException>(() => services.AddEncinaSignalR(_ => { }))
            .ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaSignalR_NullConfigure_Throws()
        => Should.Throw<ArgumentNullException>(() => new ServiceCollection().AddEncinaSignalR(null!))
            .ParamName.ShouldBe("configureOptions");

    [Fact]
    public void AddEncinaSignalR_ValidArguments_RegistersTheStartupCheck()
    {
        var services = new ServiceCollection();

        services.AddEncinaSignalR(options => options.AllowRequest<Ping>());

        services.ShouldContain(d => d.ServiceType == typeof(IHostedService));
    }

    [Fact]
    public void AllowRequest_NullType_Throws()
        => Should.Throw<ArgumentNullException>(() => new SignalROptions().AllowRequest(null!))
            .ParamName.ShouldBe("requestType");

    [Fact]
    public void AllowNotification_NullType_Throws()
        => Should.Throw<ArgumentNullException>(() => new SignalROptions().AllowNotification(null!))
            .ParamName.ShouldBe("notificationType");

    [Fact]
    public void AllowBroadcastToAll_NullType_Throws()
        => Should.Throw<ArgumentNullException>(() => new SignalROptions().AllowBroadcastToAll(null!))
            .ParamName.ShouldBe("notificationType");

    [Fact]
    public void AllowRequest_QueryType_RegistersIt()
    {
        var options = new SignalROptions().AllowRequest<Ping>(allowAnonymous: true);

        options.GetAllowList().ContainsKey(typeof(Ping).FullName!).ShouldBeTrue();
    }

    [Fact]
    public void StartupCheck_NullArguments_Throw()
    {
        var logger = NullLogger<SignalRAllowListStartupCheck>.Instance;

        Should.Throw<ArgumentNullException>(() => new SignalRAllowListStartupCheck(null!, logger, []))
            .ParamName.ShouldBe("options");
        Should.Throw<ArgumentNullException>(() => new SignalRAllowListStartupCheck(Opts, null!, []))
            .ParamName.ShouldBe("logger");
        Should.Throw<ArgumentNullException>(() => new SignalRAllowListStartupCheck(Opts, logger, null!))
            .ParamName.ShouldBe("endpointDataSources");
    }

    [Fact]
    public async Task StartupCheck_ValidArguments_RunsEveryLifecycleStep()
    {
        var sut = new SignalRAllowListStartupCheck(
            Options.Create(new SignalROptions().AllowRequest<Ping>()),
            NullLogger<SignalRAllowListStartupCheck>.Instance,
            Array.Empty<EndpointDataSource>());

        await sut.StartingAsync(CancellationToken.None);
        await sut.StartAsync(CancellationToken.None);
        await sut.StartedAsync(CancellationToken.None);
        await sut.StoppingAsync(CancellationToken.None);
        await sut.StopAsync(CancellationToken.None);
        await sut.StoppedAsync(CancellationToken.None);
    }
}
