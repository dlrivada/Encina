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

    private sealed record Feed : IStreamRequest<int>;

    private sealed class FeedHandler : IStreamRequestHandler<Feed, int>
    {
        public async IAsyncEnumerable<Either<EncinaError, int>> Handle(
            Feed request,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            yield return LanguageExt.Prelude.Right<EncinaError, int>(1);
        }
    }

    // Stands for an open generic stream handler: the check reads registrations only
    private sealed class OpenHandler<TRequest, TItem>;

    private sealed class Step<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        public ValueTask<Either<EncinaError, TResponse>> Handle(
            TRequest request,
            IRequestContext context,
            RequestHandlerCallback<TResponse> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    [StreamNeutral("Only observes for the test.")]
    private sealed class NeutralStep<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        public ValueTask<Either<EncinaError, TResponse>> Handle(
            TRequest request,
            IRequestContext context,
            RequestHandlerCallback<TResponse> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    private static UngatedStreamStartupCheck CreateCheck(bool open, Type? step, bool allowAll = false)
    {
        var services = new ServiceCollection();
        if (open)
        {
            services.AddScoped(typeof(IStreamRequestHandler<,>), typeof(OpenHandler<,>));
        }
        else
        {
            services.AddScoped<IStreamRequestHandler<Feed, int>, FeedHandler>();
        }

        if (step is not null)
        {
            services.AddScoped(typeof(IPipelineBehavior<,>), step);
        }

        var settings = new UngatedStreamGuardSettings(services) { AllowUngatedStreams = allowAll };
        return new UngatedStreamStartupCheck(new UngatedStreamGuard(settings), settings);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StartAsync_UngatedStep_ThrowsNamingTheStep(bool open)
    {
        var check = CreateCheck(open, typeof(Step<,>));

        var failure = await Should.ThrowAsync<InvalidOperationException>(() => check.StartAsync(TestContext.Current.CancellationToken));

        failure.Message.ShouldContain("Step");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StartAsync_NeutralStep_Starts(bool open)
        => await CreateCheck(open, typeof(NeutralStep<,>)).StartAsync(TestContext.Current.CancellationToken);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StartAsync_GlobalSwitch_StartsDespiteAnUngatedStep(bool open)
        => await CreateCheck(open, typeof(Step<,>), allowAll: true).StartAsync(TestContext.Current.CancellationToken);

    [StreamCounterpart(typeof(Step<,>))]
    private sealed class StepStream<TRequest, TItem> : IStreamPipelineBehavior<TRequest, TItem>
        where TRequest : IStreamRequest<TItem>
    {
        public IAsyncEnumerable<Either<EncinaError, TItem>> Handle(
            TRequest request,
            IRequestContext context,
            StreamHandlerCallback<TItem> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StartAsync_StepWithAStreamCounterpart_Starts(bool open)
    {
        var services = new ServiceCollection();
        if (open)
        {
            services.AddScoped(typeof(IStreamRequestHandler<,>), typeof(OpenHandler<,>));
        }
        else
        {
            services.AddScoped<IStreamRequestHandler<Feed, int>, FeedHandler>();
        }

        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(Step<,>));
        services.AddScoped(typeof(IStreamPipelineBehavior<,>), typeof(StepStream<,>));
        var settings = new UngatedStreamGuardSettings(services);

        await new UngatedStreamStartupCheck(new UngatedStreamGuard(settings), settings).StartAsync(TestContext.Current.CancellationToken);
    }

    public sealed record Dual : IRequest<int>, IStreamRequest<int>;

    private sealed class DualStep : IPipelineBehavior<Dual, int>
    {
        public ValueTask<Either<EncinaError, int>> Handle(
            Dual request,
            IRequestContext context,
            RequestHandlerCallback<int> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    [Fact]
    public async Task StartAsync_OpenHandlerWithAStepClosedOverAStreamRequest_ThrowsNamingTheStep()
    {
        var services = new ServiceCollection();
        services.AddScoped(typeof(IStreamRequestHandler<,>), typeof(OpenHandler<,>));
        services.AddScoped<IPipelineBehavior<Dual, int>, DualStep>();
        var settings = new UngatedStreamGuardSettings(services);
        var check = new UngatedStreamStartupCheck(new UngatedStreamGuard(settings), settings);

        var failure = await Should.ThrowAsync<InvalidOperationException>(() => check.StartAsync(TestContext.Current.CancellationToken));

        failure.Message.ShouldContain(nameof(DualStep));
    }

    [AllowUngatedStream("Public feed for the guard test.")]
    public sealed record ExemptFeed : IStreamRequest<int>;

    [Fact]
    public void TryRefuse_RequestExemptedByAttribute_DoesNotRefuse()
    {
        var services = new ServiceCollection();
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(Step<,>));
        var guard = new UngatedStreamGuard(new UngatedStreamGuardSettings(services));

        var refused = guard.TryRefuse(
            typeof(ExemptFeed),
            typeof(int),
            Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance,
            out var error);

        refused.ShouldBeFalse();
        error.ShouldBeNull();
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
