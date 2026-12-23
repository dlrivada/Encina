using Microsoft.Extensions.DependencyInjection;

namespace Encina.GuardTests.Core.Pipeline;

/// <summary>
/// Guard tests for the host startup check of #4928: the constructor arguments and the cancellation token.
/// </summary>
public class UngatedStreamStartupCheckGuardTests
{
    private static (UngatedStreamGuard Guard, UngatedStreamGuardSettings Settings) Create()
    {
        var services = new ServiceCollection();
        var settings = new UngatedStreamGuardSettings(services);
        return (new UngatedStreamGuard(settings), settings);
    }

    [Fact]
    public void Constructor_NullGuard_ThrowsArgumentNullException()
    {
        var (_, settings) = Create();

        Should.Throw<ArgumentNullException>(() => new UngatedStreamStartupCheck(null!, settings)).ParamName.ShouldBe("guard");
    }

    [Fact]
    public void Constructor_NullSettings_ThrowsArgumentNullException()
    {
        var (guard, _) = Create();

        Should.Throw<ArgumentNullException>(() => new UngatedStreamStartupCheck(guard, null!)).ParamName.ShouldBe("settings");
    }

    [Fact]
    public async Task StartAsync_WithoutALogger_StartsAnApplicationWithoutStreamHandlers()
    {
        var (guard, settings) = Create();
        var check = new UngatedStreamStartupCheck(guard, settings, logger: null);

        await check.StartAsync(TestContext.Current.CancellationToken);
        await check.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task StartAsync_CancelledToken_ThrowsOperationCanceledException()
    {
        var (guard, settings) = Create();
        var check = new UngatedStreamStartupCheck(guard, settings);
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => check.StartAsync(source.Token));
    }
}
