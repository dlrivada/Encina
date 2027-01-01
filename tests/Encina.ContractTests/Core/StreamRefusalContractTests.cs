using System.Runtime.CompilerServices;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using static LanguageExt.Prelude;

namespace Encina.ContractTests.Core;

/// <summary>
/// Contract of <see cref="IEncina.Stream{TItem}(IStreamRequest{TItem}, CancellationToken)"/> for the ungated-stream refusal
/// of #4927: a request pipeline step registered for the stream request with no stream counterpart and no neutral
/// declaration makes the stream yield exactly one <see cref="EncinaErrorCodes.StreamUngatedStep"/> error and no item;
/// a declared step does not.
/// </summary>
public sealed class StreamRefusalContractTests
{
    private sealed record ContractExport : IStreamRequest<int>;

    private sealed class ContractExportHandler : IStreamRequestHandler<ContractExport, int>
    {
        public async IAsyncEnumerable<Either<EncinaError, int>> Handle(
            ContractExport request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            yield return Right<EncinaError, int>(1);
            yield return Right<EncinaError, int>(2);
        }
    }

    private sealed class ContractGate<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        public ValueTask<Either<EncinaError, TResponse>> Handle(
            TRequest request,
            IRequestContext context,
            RequestHandlerCallback<TResponse> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    [StreamNeutral("Contract test step that only observes.")]
    private sealed class ContractObserver<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        public ValueTask<Either<EncinaError, TResponse>> Handle(
            TRequest request,
            IRequestContext context,
            RequestHandlerCallback<TResponse> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    private static async Task<List<Either<EncinaError, int>>> StreamAsync(Type stepType)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncina();
        services.AddScoped<IStreamRequestHandler<ContractExport, int>, ContractExportHandler>();
        services.AddScoped(typeof(IPipelineBehavior<,>), stepType);
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();
        var encina = scope.ServiceProvider.GetRequiredService<IEncina>();

        var results = new List<Either<EncinaError, int>>();
        await foreach (var result in encina.Stream(new ContractExport(), TestContext.Current.CancellationToken))
        {
            results.Add(result);
        }

        return results;
    }

    [Fact]
    public async Task Stream_WithAnUngatedStep_YieldsOneRefusalAndNoItem()
    {
        var results = await StreamAsync(typeof(ContractGate<,>));

        var error = results.ShouldHaveSingleItem().Match(Right: _ => throw new ShouldAssertException("the stream yielded an item"), Left: e => e);
        error.GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.StreamUngatedStep);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }

    [Fact]
    public async Task Stream_WithANeutralStep_YieldsTheHandlerItems()
    {
        var results = await StreamAsync(typeof(ContractObserver<,>));

        results.Select(r => r.Match(Right: v => v, Left: _ => -1)).ShouldBe([1, 2]);
    }

    private static async Task StartAsync(Type stepType)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncina();
        services.AddScoped<IStreamRequestHandler<ContractExport, int>, ContractExportHandler>();
        services.AddScoped(typeof(IPipelineBehavior<,>), stepType);
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        foreach (var hosted in provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>())
        {
            await hosted.StartAsync(TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task Startup_WithAnUngatedStep_FailsNamingTheStep()
    {
        var failure = await Should.ThrowAsync<InvalidOperationException>(() => StartAsync(typeof(ContractGate<,>)));

        failure.Message.ShouldContain("ContractGate");
    }

    // Stands for an open generic stream handler; the check reads registrations only
    private sealed class ContractOpenHandler<TRequest, TItem>;

    private static async Task StartOpenAsync(Type stepType, bool allowAll, Type? counterpart = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncina(configuration => configuration.AllowUngatedStreams = allowAll);
        services.AddScoped(typeof(IStreamRequestHandler<,>), typeof(ContractOpenHandler<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), stepType);
        if (counterpart is not null) services.AddScoped(typeof(IStreamPipelineBehavior<,>), counterpart);

        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        foreach (var hosted in provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>())
        {
            await hosted.StartAsync(TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task Startup_WithAnOpenGenericHandlerAndAnUngatedStep_Fails()
    {
        var failure = await Should.ThrowAsync<InvalidOperationException>(() => StartOpenAsync(typeof(ContractGate<,>), allowAll: false));

        failure.Message.ShouldContain("open generic stream handlers");
    }

    [Fact]
    public async Task Startup_WithAnOpenGenericHandlerAndTheGlobalSwitch_Succeeds()
        => await StartOpenAsync(typeof(ContractGate<,>), allowAll: true);

    [Fact]
    public async Task Startup_WithAnOpenGenericHandlerAndAnOpenCounterpart_Succeeds()
        => await StartOpenAsync(typeof(ContractGate<,>), allowAll: false, typeof(ContractGateStream<,>));
    [Fact]
    public async Task Startup_WithANeutralStep_Succeeds()
        => await StartAsync(typeof(ContractObserver<,>));

    [StreamCounterpart(typeof(ContractGate<,>))]
    private sealed class ContractGateStream<TRequest, TItem> : IStreamPipelineBehavior<TRequest, TItem>
        where TRequest : IStreamRequest<TItem>
    {
        public IAsyncEnumerable<Either<EncinaError, TItem>> Handle(
            TRequest request,
            IRequestContext context,
            StreamHandlerCallback<TItem> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    [Fact]
    public async Task Stream_WithAStepThatHasAStreamCounterpart_YieldsTheHandlerItems()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncina();
        services.AddScoped<IStreamRequestHandler<ContractExport, int>, ContractExportHandler>();
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ContractGate<,>));
        services.AddScoped(typeof(IStreamPipelineBehavior<,>), typeof(ContractGateStream<,>));
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();
        var encina = scope.ServiceProvider.GetRequiredService<IEncina>();

        var items = new List<int>();
        await foreach (var result in encina.Stream(new ContractExport(), TestContext.Current.CancellationToken))
        {
            items.Add(result.Match(Right: v => v, Left: _ => -1));
        }

        items.ShouldBe([1, 2]);
    }
}
