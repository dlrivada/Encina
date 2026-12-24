using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.GuardTests.Core.Pipeline;

/// <summary>
/// Guard tests for the startup refusal of ungated stream handlers (#4928), <see cref="UngatedStreamStartupCheck"/>.
/// </summary>
public class UngatedStreamStartupCheckTests
{
    private sealed record Export : IStreamRequest<int>;

    private sealed class ExportHandler : IStreamRequestHandler<Export, int>
    {
        public async IAsyncEnumerable<Either<EncinaError, int>> Handle(
            Export request,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            yield return LanguageExt.Prelude.Right<EncinaError, int>(1);
        }
    }

    private static UngatedStreamStartupCheck CreateCheck(IServiceCollection services, bool allowUngatedStreams = false)
    {
        var settings = new UngatedStreamGuardSettings(services) { AllowUngatedStreams = allowUngatedStreams };
        return new UngatedStreamStartupCheck(new UngatedStreamGuard(settings), settings);
    }

    [Fact]
    public void Constructor_NullGuard_ThrowsArgumentNullException()
        => Should.Throw<ArgumentNullException>(
                () => new UngatedStreamStartupCheck(null!, new UngatedStreamGuardSettings(new ServiceCollection())))
            .ParamName.ShouldBe("guard");

    [Fact]
    public void Constructor_NullSettings_ThrowsArgumentNullException()
    {
        var guard = new UngatedStreamGuard(new UngatedStreamGuardSettings(new ServiceCollection()));

        Should.Throw<ArgumentNullException>(() => new UngatedStreamStartupCheck(guard, null!)).ParamName.ShouldBe("settings");
    }

    [Fact]
    public async Task Constructor_WithALogger_Starts()
    {
        var settings = new UngatedStreamGuardSettings(new ServiceCollection());
        var check = new UngatedStreamStartupCheck(
            new UngatedStreamGuard(settings),
            settings,
            NullLogger<UngatedStreamStartupCheck>.Instance);

        await Should.NotThrowAsync(() => check.StartAsync(TestContext.Current.CancellationToken));
        await check.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task StartAsync_CancelledToken_Throws()
    {
        var check = CreateCheck(new ServiceCollection());
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(async () => await check.StartAsync(cancellation.Token));
    }

    [Fact]
    public async Task StartAsync_HandlerNextToAnUngatedStep_ThrowsInvalidOperation()
    {
        var services = new ServiceCollection();
        services.AddScoped(typeof(IRequestPreProcessor<>), typeof(List<>));
        services.AddScoped<IStreamRequestHandler<Export, int>, ExportHandler>();
        var check = CreateCheck(services);

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            async () => await check.StartAsync(TestContext.Current.CancellationToken));
        exception.Message.ShouldContain(nameof(Export));
    }

    [Fact]
    public async Task StartAsync_GlobalSwitch_Starts()
    {
        var services = new ServiceCollection();
        services.AddScoped(typeof(IRequestPreProcessor<>), typeof(List<>));
        services.AddScoped<IStreamRequestHandler<Export, int>, ExportHandler>();
        var check = CreateCheck(services, allowUngatedStreams: true);

        await Should.NotThrowAsync(() => check.StartAsync(TestContext.Current.CancellationToken));
    }
}
