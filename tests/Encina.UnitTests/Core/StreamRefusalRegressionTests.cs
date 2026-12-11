using System.Runtime.CompilerServices;
using Encina.Validation;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Core;

/// <summary>
/// #4927 (part of #4897): a stream request whose request pipeline steps would be skipped by <c>IEncina.Stream</c>
/// is refused with exactly one error and no item. These tests use only APIs that exist before the fix, so on the
/// parent commit they fail on an assertion (the handler streams its items through the skipped gate).
/// </summary>
public sealed class StreamRefusalRegressionTests
{
    private const string UngatedStepCode = "encina.stream.ungated_step";

    public sealed record Export : IStreamRequest<int>;

    public sealed record OtherCommand : ICommand<int>;

    /// <summary>Counts handler runs, so a refusal is proven to happen before the handler.</summary>
    public sealed class HandlerRuns
    {
        public int Count { get; set; }
    }

    private sealed class ExportHandler(HandlerRuns runs) : IStreamRequestHandler<Export, int>
    {
        public async IAsyncEnumerable<Either<EncinaError, int>> Handle(
            Export request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            runs.Count++;
            await Task.Yield();
            yield return Right<EncinaError, int>(1);
            yield return Right<EncinaError, int>(2);
        }
    }

    /// <summary>An application-owned gate that denies every request it sees.</summary>
    private sealed class DenyAllGate<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        public ValueTask<Either<EncinaError, TResponse>> Handle(
            TRequest request,
            IRequestContext context,
            RequestHandlerCallback<TResponse> nextStep,
            CancellationToken cancellationToken)
            => ValueTask.FromResult(Left<EncinaError, TResponse>(EncinaErrors.Create("app.denied", ErrorCategory.Forbidden, "denied")));
    }

    private sealed class ExportPreProcessor : IRequestPreProcessor<Export>
    {
        public ValueTask<Either<EncinaError, Unit>> Process(Export request, IRequestContext context, CancellationToken cancellationToken)
            => ValueTask.FromResult(Left<EncinaError, Unit>(EncinaErrors.Create("app.denied", ErrorCategory.Forbidden, "denied")));
    }

    private sealed class OtherCommandGate : IPipelineBehavior<OtherCommand, int>
    {
        public ValueTask<Either<EncinaError, int>> Handle(
            OtherCommand request,
            IRequestContext context,
            RequestHandlerCallback<int> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    private sealed class PassThroughStreamBehavior<TRequest, TItem> : IStreamPipelineBehavior<TRequest, TItem>
        where TRequest : IStreamRequest<TItem>
    {
        public IAsyncEnumerable<Either<EncinaError, TItem>> Handle(
            TRequest request,
            IRequestContext context,
            StreamHandlerCallback<TItem> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    private static async Task<(List<Either<EncinaError, int>> Results, int HandlerRuns)> StreamAsync(Action<IServiceCollection> register)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncina();
        services.AddSingleton<HandlerRuns>();
        services.AddScoped<IStreamRequestHandler<Export, int>, ExportHandler>();
        register(services);

        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();
        var encina = scope.ServiceProvider.GetRequiredService<IEncina>();
        var results = new List<Either<EncinaError, int>>();
        await foreach (var result in encina.Stream(new Export(), RequestContext.Create(), TestContext.Current.CancellationToken))
        {
            results.Add(result);
        }

        return (results, provider.GetRequiredService<HandlerRuns>().Count);
    }

    private static void ShouldBeRefused((List<Either<EncinaError, int>> Results, int HandlerRuns) outcome)
    {
        outcome.Results.Count.ShouldBe(1, "a refused stream yields exactly one result");
        var error = outcome.Results[0].Match(Right: _ => throw new ShouldAssertException("the stream yielded an item"), Left: e => e);
        error.GetCode().IfNone(string.Empty).ShouldBe(UngatedStepCode);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
        outcome.HandlerRuns.ShouldBe(0, "the handler must not run");
    }

    [Fact]
    public async Task Stream_WithAnOpenGenericApplicationGate_IsRefusedWithoutItems()
        => ShouldBeRefused(await StreamAsync(s => s.AddScoped(typeof(IPipelineBehavior<,>), typeof(DenyAllGate<,>))));

    [Fact]
    public async Task Stream_WithAGateAddedThroughEncinaConfiguration_IsRefusedWithoutItems()
        => ShouldBeRefused(await StreamAsync(s => s.AddEncina(config => config.AddPipelineBehavior(typeof(DenyAllGate<,>)))));

    [Fact]
    public async Task Stream_WithValidationPipelineBehavior_IsRefusedWithoutItems()
        => ShouldBeRefused(await StreamAsync(s => s.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationPipelineBehavior<,>))));

    [Fact]
    public async Task Stream_WithAClosedPreProcessorForTheStreamRequest_IsRefusedWithoutItems()
        => ShouldBeRefused(await StreamAsync(s => s.AddScoped<IRequestPreProcessor<Export>, ExportPreProcessor>()));

    [Fact]
    public async Task Stream_WithAGateAndAStreamBehaviorThatIsNotItsCounterpart_IsRefusedWithoutItems()
        => ShouldBeRefused(await StreamAsync(s =>
        {
            s.AddScoped(typeof(IPipelineBehavior<,>), typeof(DenyAllGate<,>));
            s.AddScoped(typeof(IStreamPipelineBehavior<,>), typeof(PassThroughStreamBehavior<,>));
        }));

    [Fact]
    public async Task Stream_WithEncinaDefaultsOnly_StreamsEveryItem()
    {
        // AddEncina's own command/query activity and metrics behaviors are neutral for streams
        var (results, runs) = await StreamAsync(_ => { });

        results.Select(r => r.Match(Right: v => v, Left: _ => -1)).ShouldBe([1, 2]);
        runs.ShouldBe(1);
    }

    [Fact]
    public async Task Stream_WithOnlyAClosedStepOfAnotherRequestType_StreamsEveryItem()
    {
        var (results, runs) = await StreamAsync(s => s.AddScoped<IPipelineBehavior<OtherCommand, int>, OtherCommandGate>());

        results.Count.ShouldBe(2);
        results.ShouldAllBe(r => r.IsRight);
        runs.ShouldBe(1);
    }
}
