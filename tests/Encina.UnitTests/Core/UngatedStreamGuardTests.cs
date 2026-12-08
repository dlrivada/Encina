using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Core;

/// <summary>
/// #4927: how a request pipeline step is gated for streams (stream counterpart, neutral declaration), the two
/// opt-outs and their logs, and the per type verdict cache of <see cref="UngatedStreamGuard"/>.
/// </summary>
public sealed class UngatedStreamGuardTests
{
    private const string NeutralReason = "Only records timings for the test.";
    private const string OptOutReason = "Public feed for the test.";

    public sealed record Export : IStreamRequest<int>;

    [AllowUngatedStream(OptOutReason)]
    public sealed record ExemptExport : IStreamRequest<int>;

    /// <summary>A request type that is both a request and a stream request, so closed request steps apply to it.</summary>
    public sealed record DualExport : IRequest<int>, IStreamRequest<int>;

    public interface ISpecialRequest;

    private sealed class ExportHandler : Handler<Export>;

    private sealed class ExemptExportHandler : Handler<ExemptExport>;

    private sealed class DualExportHandler : Handler<DualExport>;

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

    private sealed class Gate<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        public ValueTask<Either<EncinaError, TResponse>> Handle(
            TRequest request,
            IRequestContext context,
            RequestHandlerCallback<TResponse> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    [StreamNeutral(NeutralReason)]
    private sealed class TimingStep<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        public ValueTask<Either<EncinaError, TResponse>> Handle(
            TRequest request,
            IRequestContext context,
            RequestHandlerCallback<TResponse> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    [StreamNeutral(NeutralReason)]
    private sealed class DualTimingStep : IPipelineBehavior<DualExport, int>
    {
        public ValueTask<Either<EncinaError, int>> Handle(
            DualExport request,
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

    [StreamCounterpart(typeof(Gate<,>))]
    private sealed class SpecialGateStream<TRequest, TItem> : IStreamPipelineBehavior<TRequest, TItem>
        where TRequest : IStreamRequest<TItem>, ISpecialRequest
    {
        public IAsyncEnumerable<Either<EncinaError, TItem>> Handle(
            TRequest request,
            IRequestContext context,
            StreamHandlerCallback<TItem> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    private sealed record LogEntry(int EventId, LogLevel Level, string Message);

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        public ConcurrentQueue<LogEntry> Entries { get; } = new();

        public ILogger CreateLogger(string categoryName) => new CapturingLogger(Entries);

        public void Dispose()
        {
        }

        private sealed class CapturingLogger(ConcurrentQueue<LogEntry> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                => entries.Enqueue(new LogEntry(eventId.Id, logLevel, formatter(state, exception)));
        }
    }

    private sealed class Host : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;

        public Host(IServiceCollection services, CapturingLoggerProvider logs)
        {
            Services = services;
            Logs = logs;
            _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        }

        public IServiceCollection Services { get; }

        public CapturingLoggerProvider Logs { get; }

        public IEnumerable<LogEntry> LogsWithId(int eventId) => Logs.Entries.Where(e => e.EventId == eventId);

        public async Task<List<Either<EncinaError, int>>> StreamAsync(IStreamRequest<int> request)
        {
            await using var scope = _provider.CreateAsyncScope();
            var encina = scope.ServiceProvider.GetRequiredService<IEncina>();
            var results = new List<Either<EncinaError, int>>();
            await foreach (var result in encina.Stream(request, RequestContext.Create(), TestContext.Current.CancellationToken))
            {
                results.Add(result);
            }

            return results;
        }

        public ValueTask DisposeAsync() => _provider.DisposeAsync();
    }

    private static Host BuildHost(Action<IServiceCollection> register, Action<EncinaConfiguration>? configure = null)
    {
        var logs = new CapturingLoggerProvider();
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddProvider(logs).SetMinimumLevel(LogLevel.Trace));
        services.AddEncina(configure);
        services.AddScoped<IStreamRequestHandler<Export, int>, ExportHandler>();
        services.AddScoped<IStreamRequestHandler<ExemptExport, int>, ExemptExportHandler>();
        services.AddScoped<IStreamRequestHandler<DualExport, int>, DualExportHandler>();
        register(services);
        return new Host(services, logs);
    }

    private static void AddGate(IServiceCollection services)
        => services.AddScoped(typeof(IPipelineBehavior<,>), typeof(Gate<,>));

    private static EncinaError SingleError(List<Either<EncinaError, int>> results)
    {
        results.Count.ShouldBe(1);
        return results[0].Match(Right: _ => throw new ShouldAssertException("the stream yielded an item"), Left: e => e);
    }

    private static void ShouldStream(List<Either<EncinaError, int>> results)
        => results.Select(r => r.Match(Right: v => v, Left: _ => -1)).ShouldBe([7]);

    [Fact]
    public async Task Refusal_UsesTheUngatedStepCode_AndNamesTheStepInItsDetails()
    {
        await using var host = BuildHost(AddGate);

        var error = SingleError(await host.StreamAsync(new Export()));

        error.GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.StreamUngatedStep);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
        var steps = error.GetDetails()["ungatedSteps"].ShouldBeAssignableTo<IReadOnlyList<string>>()!;
        steps.ShouldHaveSingleItem().ShouldContain(nameof(Gate<,>));
    }

    [Fact]
    public async Task Refusal_LogsTheStepsAtErrorLevel_WithoutTheErrorMessage()
    {
        await using var host = BuildHost(AddGate);

        var error = SingleError(await host.StreamAsync(new Export()));

        var entry = host.LogsWithId(10077).ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Error);
        entry.Message.ShouldContain(nameof(Gate<,>));
        host.Logs.Entries.ShouldAllBe(e => !e.Message.Contains(error.Message));
    }

    [Fact]
    public async Task StreamCounterpart_RegisteredForTheRequest_GatesTheStep()
    {
        await using var host = BuildHost(services =>
        {
            AddGate(services);
            services.AddScoped(typeof(IStreamPipelineBehavior<,>), typeof(GateStream<,>));
        });

        ShouldStream(await host.StreamAsync(new Export()));
    }

    [Fact]
    public async Task StreamCounterpart_WhoseConstraintsExcludeTheRequest_DoesNotGateTheStep()
    {
        await using var host = BuildHost(services =>
        {
            AddGate(services);
            services.AddScoped(typeof(IStreamPipelineBehavior<,>), typeof(SpecialGateStream<,>));
        });

        SingleError(await host.StreamAsync(new Export())).GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.StreamUngatedStep);
    }

    [Fact]
    public async Task StreamCounterpart_RegisteredThroughAFactory_DoesNotGateTheStep()
    {
        await using var host = BuildHost(services =>
        {
            AddGate(services);
            services.AddScoped<IStreamPipelineBehavior<Export, int>>(_ => new GateStream<Export, int>());
        });

        SingleError(await host.StreamAsync(new Export())).GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.StreamUngatedStep);
    }

    [Fact]
    public async Task NeutralStep_DoesNotRefuse_AndIsLoggedOnceWithItsReason()
    {
        await using var host = BuildHost(services => services.AddScoped(typeof(IPipelineBehavior<,>), typeof(TimingStep<,>)));

        ShouldStream(await host.StreamAsync(new Export()));
        ShouldStream(await host.StreamAsync(new DualExport()));

        var entries = host.LogsWithId(10080).Where(e => e.Message.Contains(nameof(TimingStep<,>))).ToList();
        entries.ShouldHaveSingleItem().Message.ShouldContain(NeutralReason);
        entries[0].Level.ShouldBe(LogLevel.Information);
    }

    [Fact]
    public async Task EncinaObservabilitySteps_AreDeclaredNeutral_AndLogged()
    {
        await using var host = BuildHost(_ => { });

        ShouldStream(await host.StreamAsync(new Export()));

        var neutral = host.LogsWithId(10080).Select(e => e.Message).ToList();
        neutral.ShouldContain(m => m.Contains(nameof(CommandActivityPipelineBehavior<,>)));
        neutral.ShouldContain(m => m.Contains(nameof(QueryMetricsPipelineBehavior<,>)));
    }

    [Fact]
    public async Task NeutralInstanceRegistration_ClosedOverTheStreamRequest_DoesNotRefuse()
    {
        await using var host = BuildHost(services => services.AddSingleton<IPipelineBehavior<DualExport, int>>(new DualTimingStep()));

        ShouldStream(await host.StreamAsync(new DualExport()));
    }

    [Fact]
    public async Task ClosedFactoryRegistration_ForTheStreamRequest_IsRefusedAndNamedAsAFactory()
    {
        await using var host = BuildHost(services => services.AddScoped<IPipelineBehavior<DualExport, int>>(_ => new DualTimingStep()));

        var error = SingleError(await host.StreamAsync(new DualExport()));

        var steps = (IReadOnlyList<string>)error.GetDetails()["ungatedSteps"]!;
        steps.ShouldHaveSingleItem().ShouldContain("(factory registration)");
    }

    [Fact]
    public async Task KeyedRegistration_IsNotAPipelineStep_AndDoesNotRefuse()
    {
        await using var host = BuildHost(services => services.AddKeyedScoped(typeof(IPipelineBehavior<,>), "audit", typeof(Gate<,>)));

        ShouldStream(await host.StreamAsync(new Export()));
    }

    [Fact]
    public async Task AttributeOptOut_RunsTheStream_AndWarnsOnceNamingTheAttributeAndReason()
    {
        await using var host = BuildHost(AddGate);

        ShouldStream(await host.StreamAsync(new ExemptExport()));
        ShouldStream(await host.StreamAsync(new ExemptExport()));

        var entry = host.LogsWithId(10079).ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Warning);
        entry.Message.ShouldContain("[AllowUngatedStream]");
        entry.Message.ShouldContain(OptOutReason);
        entry.Message.ShouldContain(nameof(Gate<,>));
    }

    [Fact]
    public async Task AttributeOptOut_DoesNotExemptAnotherRequestType()
    {
        await using var host = BuildHost(AddGate);

        ShouldStream(await host.StreamAsync(new ExemptExport()));
        SingleError(await host.StreamAsync(new Export())).GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.StreamUngatedStep);
    }

    [Fact]
    public async Task GlobalSwitch_RunsTheStream_AndIsEvaluatedBeforeTheAttribute()
    {
        await using var host = BuildHost(AddGate, config => config.AllowUngatedStreams = true);

        ShouldStream(await host.StreamAsync(new Export()));
        ShouldStream(await host.StreamAsync(new ExemptExport()));

        host.LogsWithId(10078).Count().ShouldBe(2);
        host.LogsWithId(10078).ShouldAllBe(e => e.Level == LogLevel.Warning && e.Message.Contains("EncinaConfiguration.AllowUngatedStreams"));
        host.LogsWithId(10079).ShouldBeEmpty();
    }

    [Fact]
    public async Task GlobalSwitch_SetByALaterAddEncinaCall_StillApplies()
    {
        await using var host = BuildHost(services =>
        {
            AddGate(services);
            services.AddEncina(config => config.AllowUngatedStreams = true);
        });

        ShouldStream(await host.StreamAsync(new Export()));
    }

    [Fact]
    public void OptOuts_AreOffByDefault()
        => new EncinaConfiguration().AllowUngatedStreams.ShouldBeFalse();

    [Fact]
    public async Task Verdict_IsCachedPerClosedRequestType()
    {
        await using var host = BuildHost(_ => { });
        ShouldStream(await host.StreamAsync(new Export()));

        // A step added to the collection after the first dispatch is not seen: the verdict is cached
        AddGate(host.Services);

        ShouldStream(await host.StreamAsync(new Export()));
        SingleError(await host.StreamAsync(new DualExport())).GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.StreamUngatedStep);
    }

    [Fact]
    public void AppliesToStream_IgnoresNonStepAndNonGenericServices()
    {
        UngatedStreamGuard.AppliesToStream(ServiceDescriptor.Singleton(new object()), typeof(Export)).ShouldBeFalse();
        UngatedStreamGuard.AppliesToStream(ServiceDescriptor.Scoped(typeof(IStreamPipelineBehavior<,>), typeof(GateStream<,>)), typeof(Export)).ShouldBeFalse();
        UngatedStreamGuard.AppliesToStream(ServiceDescriptor.Scoped(typeof(IRequestPostCommitProcessor<,>), typeof(object)), typeof(Export)).ShouldBeTrue();
    }
}
