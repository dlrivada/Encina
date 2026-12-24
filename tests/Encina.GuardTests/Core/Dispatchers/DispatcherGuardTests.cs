using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using static LanguageExt.Prelude;

namespace Encina.GuardTests.Core.Dispatchers;

/// <summary>
/// Guard tests for the request and notification dispatchers (#5319). The dispatchers are private and check no
/// argument themselves, so their entry points are <c>IEncina.Send</c> and <c>IEncina.Publish</c>: each case pins how
/// a refused or missing input comes back (ADR-062).
/// </summary>
public sealed class DispatcherGuardTests
{
    private sealed record Ask : IRequest<int>;

    private sealed record CancelledAsk : IRequest<int>;

    private sealed record Note : INotification;

    private sealed class AskHandler : IRequestHandler<Ask, int>
    {
        public Task<Either<EncinaError, int>> Handle(Ask request, CancellationToken cancellationToken) =>
            Task.FromResult(Right<EncinaError, int>(1));
    }

    private sealed class CancelledAskHandler : IRequestHandler<CancelledAsk, int>
    {
        public Task<Either<EncinaError, int>> Handle(CancelledAsk request, CancellationToken cancellationToken) =>
            Task.FromResult(Right<EncinaError, int>(1));
    }

    // Cancelled while the pipeline is built, which only the dispatcher's own catch sees.
    private sealed class CancellingBehavior : IPipelineBehavior<CancelledAsk, int>
    {
        public CancellingBehavior() => throw new OperationCanceledException();

        public ValueTask<Either<EncinaError, int>> Handle(
            CancelledAsk request,
            IRequestContext context,
            RequestHandlerCallback<int> nextStep,
            CancellationToken cancellationToken) =>
            nextStep();
    }

    private sealed class NoteHandler : INotificationHandler<Note>
    {
        public Task<Either<EncinaError, Unit>> Handle(Note notification, CancellationToken cancellationToken) =>
            Task.FromResult(Right<EncinaError, Unit>(Unit.Default));
    }

    private sealed class CancelledNoteHandler : INotificationHandler<Note>
    {
        public Task<Either<EncinaError, Unit>> Handle(Note notification, CancellationToken cancellationToken) =>
            throw new OperationCanceledException(cancellationToken);
    }

    private sealed class ThrowingNoteHandler : INotificationHandler<Note>
    {
        public Task<Either<EncinaError, Unit>> Handle(Note notification, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("broken");
    }

    private static ServiceProvider BuildProvider(Action<IServiceCollection> register)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncina();
        register(services);
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static void AssertLeft<T>(Either<EncinaError, T> result, string code, ErrorCategory category)
    {
        result.IsLeft.ShouldBeTrue();
        _ = result.IfLeft(error =>
        {
            error.GetCode().IfNone(string.Empty).ShouldBe(code);
            error.GetCategory().ShouldBe(category);
        });
    }

    private static async Task<Either<EncinaError, TResponse>> SendAsync<TResponse>(
        Action<IServiceCollection> register,
        IRequest<TResponse> request,
        CancellationToken cancellationToken = default)
    {
        await using var provider = BuildProvider(register);
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IEncina>().Send(request, cancellationToken);
    }

    private static async Task<Either<EncinaError, Unit>> PublishAsync(
        Action<IServiceCollection> register,
        Note notification,
        CancellationToken cancellationToken = default)
    {
        await using var provider = BuildProvider(register);
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IEncina>().Publish(notification, cancellationToken);
    }

    [Fact]
    public async Task Send_NullRequest_ReturnsRequestNull() =>
        AssertLeft(await SendAsync<int>(_ => { }, null!), EncinaErrorCodes.RequestNull, ErrorCategory.Internal);

    [Fact]
    public async Task Send_WithoutAHandler_ReturnsHandlerMissing() =>
        AssertLeft(await SendAsync(_ => { }, new Ask()), EncinaErrorCodes.RequestHandlerMissing, ErrorCategory.Internal);

    [Fact]
    public async Task Send_HandlerOfTheWrongType_ReturnsHandlerTypeMismatch()
    {
        var result = await SendAsync(
            services => services.Add(new ServiceDescriptor(typeof(IRequestHandler<Ask, int>), _ => new object(), ServiceLifetime.Transient)),
            new Ask());

        AssertLeft(result, EncinaErrorCodes.RequestHandlerTypeMismatch, ErrorCategory.Internal);
    }

    [Fact]
    public async Task Send_ValidRequest_ReturnsTheResponse()
    {
        var result = await SendAsync(services => services.AddScoped<IRequestHandler<Ask, int>, AskHandler>(), new Ask());

        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task Send_CancelledToken_ReturnsRequestCancelled()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var result = await SendAsync(
            services =>
            {
                services.AddScoped<IRequestHandler<CancelledAsk, int>, CancelledAskHandler>();
                services.AddScoped<IPipelineBehavior<CancelledAsk, int>, CancellingBehavior>();
            },
            new CancelledAsk(),
            cts.Token);

        AssertLeft(result, EncinaErrorCodes.RequestCancelled, ErrorCategory.Cancelled);
    }

    [Fact]
    public async Task Publish_NullNotification_ReturnsNotificationNull() =>
        AssertLeft(await PublishAsync(_ => { }, null!), EncinaErrorCodes.NotificationNull, ErrorCategory.Internal);

    [Fact]
    public async Task Publish_WithoutHandlers_Succeeds() =>
        (await PublishAsync(_ => { }, new Note())).IsRight.ShouldBeTrue();

    [Fact]
    public async Task Publish_ValidNotification_Succeeds() =>
        (await PublishAsync(services => services.AddScoped<INotificationHandler<Note>, NoteHandler>(), new Note()))
            .IsRight.ShouldBeTrue();

    [Fact]
    public async Task Publish_CancelledToken_ReturnsNotificationCancelled()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var result = await PublishAsync(
            services => services.AddScoped<INotificationHandler<Note>, CancelledNoteHandler>(),
            new Note(),
            cts.Token);

        AssertLeft(result, EncinaErrorCodes.NotificationCancelled, ErrorCategory.Cancelled);
    }

    [Fact]
    public async Task Publish_ThrowingHandler_ReturnsNotificationException()
    {
        var result = await PublishAsync(
            services => services.AddScoped<INotificationHandler<Note>, ThrowingNoteHandler>(),
            new Note());

        AssertLeft(result, EncinaErrorCodes.NotificationException, ErrorCategory.Internal);
    }
}
