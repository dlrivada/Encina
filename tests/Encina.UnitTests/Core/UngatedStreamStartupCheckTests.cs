using System.Runtime.CompilerServices;
using Encina.AspNetCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Core;

/// <summary>
/// #4928 (D5 of #4897): the host fails at startup when a stream request handler is registered next to a request
/// pipeline step that <c>IEncina.Stream</c> would skip. Only public APIs are used, so the startup cases fail on an
/// assertion on the parent commit.
/// </summary>
public sealed class UngatedStreamStartupCheckTests
{
    public sealed record Export : IStreamRequest<int>;

    [AllowUngatedStream("Public feed for the test.")]
    public sealed record ExemptExport : IStreamRequest<int>;

    /// <summary>A request type that is both a request and a stream request, so closed request steps apply to it.</summary>
    public sealed record DualExport : IRequest<int>, IStreamRequest<int>;

    public sealed record PlainCommand : IRequest<int>;

    /// <summary>Stands for the request types an open generic stream handler serves.</summary>
    public sealed record Page<T> : IStreamRequest<T>;

    private sealed class ExportHandler : Handler<Export>;

    private sealed class ExemptExportHandler : Handler<ExemptExport>;

    // Abstract generic base with closed handlers: assembly scanning of this test project registers closed handlers only
    private abstract class Handler<TRequest> : IStreamRequestHandler<TRequest, int>
        where TRequest : IStreamRequest<int>
    {
        public async IAsyncEnumerable<Either<EncinaError, int>> Handle(
            TRequest request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            yield return Right<EncinaError, int>(7);
        }
    }

    // Stands for an open generic stream handler. The check reads registrations only, and the container accepts an
    // open generic implementation by arity without resolving it. It deliberately does not implement the handler
    // interface: assembly scanning of this test project would register it and break every container that scans it
    private sealed class OpenHandler<TRequest, TItem>;

    private sealed class Gate<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        public ValueTask<Either<EncinaError, TResponse>> Handle(
            TRequest request,
            IRequestContext context,
            RequestHandlerCallback<TResponse> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    [StreamNeutral("Only records timings for the test.")]
    private sealed class TimingStep<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        public ValueTask<Either<EncinaError, TResponse>> Handle(
            TRequest request,
            IRequestContext context,
            RequestHandlerCallback<TResponse> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    private sealed class DualGate : IPipelineBehavior<DualExport, int>
    {
        public ValueTask<Either<EncinaError, int>> Handle(
            DualExport request,
            IRequestContext context,
            RequestHandlerCallback<int> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    private sealed class PlainCommandGate : IPipelineBehavior<PlainCommand, int>
    {
        public ValueTask<Either<EncinaError, int>> Handle(
            PlainCommand request,
            IRequestContext context,
            RequestHandlerCallback<int> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    [StreamCounterpart(typeof(Gate<,>))]
    private sealed class GateStream<TRequest, TItem> : IStreamPipelineBehavior<TRequest, TItem>
        where TRequest : IStreamRequest<TItem>
    {
        public IAsyncEnumerable<Either<EncinaError, TItem>> Handle(
            TRequest request,
            IRequestContext context,
            StreamHandlerCallback<TItem> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    /// <summary>A marker that only some stream requests carry, used as an extra generic constraint.</summary>
    public interface IScopedMarker;

    // The extra constraint makes dispatch skip this counterpart for every stream request without the marker, so at
    // startup it must not count as covering the open generic stream handlers
    [StreamCounterpart(typeof(Gate<,>))]
    private sealed class ScopedGateStream<TRequest, TItem> : IStreamPipelineBehavior<TRequest, TItem>
        where TRequest : IStreamRequest<TItem>, IScopedMarker
    {
        public IAsyncEnumerable<Either<EncinaError, TItem>> Handle(
            TRequest request,
            IRequestContext context,
            StreamHandlerCallback<TItem> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    [StreamCounterpart(typeof(Gate<,>))]
    private sealed class ClassGateStream<TRequest, TItem> : IStreamPipelineBehavior<TRequest, TItem>
        where TRequest : class, IStreamRequest<TItem>
    {
        public IAsyncEnumerable<Either<EncinaError, TItem>> Handle(
            TRequest request,
            IRequestContext context,
            StreamHandlerCallback<TItem> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    [StreamCounterpart(typeof(Gate<,>))]
    private sealed class ExportOnlyGateStream : IStreamPipelineBehavior<Export, int>
    {
        public IAsyncEnumerable<Either<EncinaError, int>> Handle(
            Export request,
            IRequestContext context,
            StreamHandlerCallback<int> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    private static void AddExportHandler(IServiceCollection services)
        => services.AddScoped<IStreamRequestHandler<Export, int>, ExportHandler>();

    private static void AddOpenHandler(IServiceCollection services)
        => services.AddScoped(typeof(IStreamRequestHandler<,>), typeof(OpenHandler<,>));

    private static void AddGate(IServiceCollection services)
        => services.AddScoped(typeof(IPipelineBehavior<,>), typeof(Gate<,>));

    private static IHost BuildHost(Action<IServiceCollection> register, bool allowUngatedStreams = false)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Logging.AddFakeLogging();
        builder.ConfigureContainer(new DefaultServiceProviderFactory(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
        builder.Services.AddEncina(configuration => configuration.AllowUngatedStreams = allowUngatedStreams);
        register(builder.Services);
        return builder.Build();
    }

    private static async Task<string> StartupFailureAsync(Action<IServiceCollection> register)
    {
        using var host = BuildHost(register);
        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => host.StartAsync(TestContext.Current.CancellationToken));
        return exception.Message;
    }

    private static async Task<IReadOnlyList<FakeLogRecord>> StartAsync(
        Action<IServiceCollection> register,
        bool allowUngatedStreams = false)
    {
        using var host = BuildHost(register, allowUngatedStreams);
        await Should.NotThrowAsync(() => host.StartAsync(TestContext.Current.CancellationToken));
        await host.StopAsync(TestContext.Current.CancellationToken);
        return host.Services.GetRequiredService<FakeLogCollector>().GetSnapshot();
    }

    [Fact]
    public async Task Start_StreamHandlerNextToARequestOnlyGate_FailsNamingTheStep()
    {
        var message = await StartupFailureAsync(services =>
        {
            services.AddRouting(); // ASP.NET Core's authorization policy cache needs it under ValidateOnBuild.
            services.AddEncinaAuthorization();
            AddExportHandler(services);
        });

        message.ShouldContain("AuthorizationPipelineBehavior");
        message.ShouldContain(nameof(Export));
    }

    [Fact]
    public Task Start_PlainAppWithAStreamHandler_Starts()
        => StartAsync(AddExportHandler);

    [Fact]
    public Task Start_GateWithoutAnyStreamHandler_Starts()
        => StartAsync(AddGate);

    [Fact]
    public Task Start_ClosedStepOfAnotherRequest_Starts()
        => StartAsync(services =>
        {
            services.AddScoped<IPipelineBehavior<PlainCommand, int>, PlainCommandGate>();
            AddExportHandler(services);
        });

    [Fact]
    public Task Start_GateWithAStreamCounterpart_Starts()
        => StartAsync(services =>
        {
            AddGate(services);
            services.AddScoped(typeof(IStreamPipelineBehavior<,>), typeof(GateStream<,>));
            AddExportHandler(services);
        });

    [Fact]
    public async Task Start_NeutralStep_StartsAndLogsTheDeclaration()
    {
        var logs = await StartAsync(services =>
        {
            services.AddScoped(typeof(IPipelineBehavior<,>), typeof(TimingStep<,>));
            AddExportHandler(services);
        });

        logs.ShouldContain(record => record.Id.Id == 10080 && record.Message.Contains("TimingStep"));
    }

    [Fact]
    public Task Start_RequestExemptedByAttribute_Starts()
        => StartAsync(services =>
        {
            AddGate(services);
            services.AddScoped<IStreamRequestHandler<ExemptExport, int>, ExemptExportHandler>();
        });

    [Fact]
    public async Task Start_OpenGenericStreamHandlerNextToAGate_Fails()
    {
        var message = await StartupFailureAsync(services =>
        {
            AddGate(services);
            AddOpenHandler(services);
        });

        message.ShouldContain("Gate`2");
        message.ShouldContain("open generic");
    }

    [Fact]
    public Task Start_OpenGenericStreamHandlerWithoutRequestSteps_Starts()
        => StartAsync(AddOpenHandler);

    [Fact]
    public Task Start_OpenGenericStreamHandlerWithAnOpenCounterpart_Starts()
        => StartAsync(services =>
        {
            AddGate(services);
            services.AddScoped(typeof(IStreamPipelineBehavior<,>), typeof(GateStream<,>));
            AddOpenHandler(services);
        });

    [Fact]
    public async Task Start_OpenGenericStreamHandlerWithOnlyAClosedCounterpart_Fails()
    {
        var message = await StartupFailureAsync(services =>
        {
            AddGate(services);
            services.AddScoped<IStreamPipelineBehavior<Export, int>, ExportOnlyGateStream>();
            AddOpenHandler(services);
        });

        message.ShouldContain("Gate`2");
    }

    [Theory]
    [InlineData(typeof(ScopedGateStream<,>))]
    [InlineData(typeof(ClassGateStream<,>))]
    public async Task Start_OpenGenericStreamHandlerWithAnOpenCounterpartHavingAnExtraConstraint_Fails(Type counterpart)
    {
        var message = await StartupFailureAsync(services =>
        {
            AddGate(services);
            services.AddScoped(typeof(IStreamPipelineBehavior<,>), counterpart);
            AddOpenHandler(services);
        });

        message.ShouldContain("Gate`2");
    }

    [Theory]
    [InlineData(typeof(OpenHandler<,>))]
    [InlineData(typeof(ExportOnlyGateStream))]
    public async Task Start_OpenCounterpartThatIsNotAnOpenStreamBehavior_DoesNotCoverTheHandlers(Type counterpart)
    {
        var services = new ServiceCollection();
        AddGate(services);
        AddOpenHandler(services);
        var settings = new UngatedStreamGuardSettings(services.AddScoped(typeof(IStreamPipelineBehavior<,>), counterpart));
        var check = new UngatedStreamStartupCheck(new UngatedStreamGuard(settings), settings); // the container refuses both at build
        await Should.ThrowAsync<InvalidOperationException>(() => check.StartAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Start_OpenGenericStreamHandlerWithAStepClosedOverAStreamRequest_Fails()
    {
        var message = await StartupFailureAsync(services =>
        {
            services.AddScoped<IPipelineBehavior<DualExport, int>, DualGate>();
            AddOpenHandler(services);
        });

        message.ShouldContain(nameof(DualGate));
        message.ShouldContain(nameof(DualExport));
    }

    [Fact]
    public async Task Start_FactoryStep_FailsAndSaysItCannotBeDeclared()
    {
        var message = await StartupFailureAsync(services =>
        {
            services.AddScoped<IRequestPreProcessor<Export>>(_ => null!);
            AddExportHandler(services);
        });

        message.ShouldContain("factory delegate");
    }

    [Fact]
    public async Task Start_GlobalSwitch_StartsAndWarnsWithTheSkippedSteps()
    {
        var logs = await StartAsync(
            services =>
            {
                AddGate(services);
                AddExportHandler(services);
                AddOpenHandler(services);
            },
            allowUngatedStreams: true);

        var warning = logs.Where(record => record.Id.Id == 10091).ShouldHaveSingleItem();
        warning.Level.ShouldBe(LogLevel.Warning);
        warning.Message.ShouldContain("Gate`2");
    }

    [Fact]
    public async Task Start_GlobalSwitchWithoutStreamHandlers_StillWarns()
    {
        var logs = await StartAsync(static _ => { }, allowUngatedStreams: true);

        logs.Where(record => record.Id.Id == 10091).ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Warning);
    }

    [Fact]
    public async Task AddEncinaCalledTwice_RegistersOneStartupCheck_InAValidContainerWithoutLogging()
    {
        var services = new ServiceCollection();
        services.AddEncina();
        services.AddEncina();

        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        var check = provider.GetServices<IHostedService>()
            .Where(service => service.GetType().Name == "UngatedStreamStartupCheck")
            .ShouldHaveSingleItem();
        await Should.NotThrowAsync(() => check.StartAsync(TestContext.Current.CancellationToken));
        await check.StopAsync(TestContext.Current.CancellationToken);
    }
}
