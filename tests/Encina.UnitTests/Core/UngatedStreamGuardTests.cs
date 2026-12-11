using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Encina.Modules;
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

    /// <summary>A second dual request type, for counterparts that name a step closed over another request.</summary>
    public sealed record OtherDualExport : IRequest<int>, IStreamRequest<int>;

    [AllowUngatedStream(OptOutReason)]
    public sealed record ExemptDualExport : IRequest<int>, IStreamRequest<int>;

    /// <summary>A stream request no other test dispatches, so its activity can be told apart.</summary>
    public sealed record TracedExport : IStreamRequest<int>;

    /// <summary>A plain command a stream request is not assignable to.</summary>
    public sealed record PlainCommand : IRequest<int>;

    public interface ISpecialRequest;

    private sealed class ExportHandler : Handler<Export>;

    private sealed class ExemptExportHandler : Handler<ExemptExport>;

    private sealed class DualExportHandler : Handler<DualExport>;

    private sealed class ExemptDualExportHandler : Handler<ExemptDualExport>;

    private sealed class TracedExportHandler : Handler<TracedExport>;

    /// <summary>A stream request whose handler constructor throws, to prove a refused stream never builds it.</summary>
    public sealed record FragileExport : IStreamRequest<int>;

    /// <summary>A stream request with no handler registered.</summary>
    public sealed record UnhandledExport : IStreamRequest<int>;

    private sealed class FragileExportHandler : Handler<FragileExport>
    {
        public static int ConstructorRuns;

        public FragileExportHandler()
        {
            Interlocked.Increment(ref ConstructorRuns);
            throw new InvalidOperationException("The handler must not be constructed for a refused stream.");
        }
    }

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

    [StreamCounterpart(typeof(Gate<OtherDualExport, int>))]
    private sealed class OtherClosedGateStream<TRequest, TItem> : IStreamPipelineBehavior<TRequest, TItem>
        where TRequest : IStreamRequest<TItem>
    {
        public IAsyncEnumerable<Either<EncinaError, TItem>> Handle(
            TRequest request,
            IRequestContext context,
            StreamHandlerCallback<TItem> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    [StreamCounterpart(typeof(Gate<DualExport, int>))]
    private sealed class DualClosedGateStream<TRequest, TItem> : IStreamPipelineBehavior<TRequest, TItem>
        where TRequest : IStreamRequest<TItem>
    {
        public IAsyncEnumerable<Either<EncinaError, TItem>> Handle(
            TRequest request,
            IRequestContext context,
            StreamHandlerCallback<TItem> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    /// <summary>A post-, error- and post-commit processor that may be a gate (nothing declared for it).</summary>
    private sealed class ProcessorGate<TRequest, TResponse>
        : IRequestPostProcessor<TRequest, TResponse>, IRequestErrorProcessor<TRequest, TResponse>, IRequestPostCommitProcessor<TRequest, TResponse>
    {
        public ValueTask<Either<EncinaError, Unit>> Process(TRequest request, IRequestContext context, TResponse response, CancellationToken cancellationToken)
            => ValueTask.FromResult(Right<EncinaError, Unit>(unit));

        public ValueTask Process(TRequest request, IRequestContext context, EncinaError failure, CancellationToken cancellationToken)
            => ValueTask.CompletedTask;
    }

    [StreamNeutral(NeutralReason)]
    private sealed class NeutralProcessor<TRequest, TResponse>
        : IRequestPostProcessor<TRequest, TResponse>, IRequestErrorProcessor<TRequest, TResponse>, IRequestPostCommitProcessor<TRequest, TResponse>
    {
        public ValueTask<Either<EncinaError, Unit>> Process(TRequest request, IRequestContext context, TResponse response, CancellationToken cancellationToken)
            => ValueTask.FromResult(Right<EncinaError, Unit>(unit));

        public ValueTask Process(TRequest request, IRequestContext context, EncinaError failure, CancellationToken cancellationToken)
            => ValueTask.CompletedTask;
    }

    [StreamCounterpart(typeof(ProcessorGate<,>))]
    private sealed class ProcessorGateStream<TRequest, TItem> : IStreamPipelineBehavior<TRequest, TItem>
        where TRequest : IStreamRequest<TItem>
    {
        public IAsyncEnumerable<Either<EncinaError, TItem>> Handle(
            TRequest request,
            IRequestContext context,
            StreamHandlerCallback<TItem> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    private sealed class TestModule : IModule
    {
        public string Name => "Exports";

        public void ConfigureServices(IServiceCollection services)
        {
        }
    }

    private sealed class ModuleGate<TRequest> : IModulePipelineBehavior<TestModule, TRequest, int>
        where TRequest : IRequest<int>
    {
        public ValueTask<Either<EncinaError, int>> Handle(
            TRequest request,
            IRequestContext context,
            RequestHandlerCallback<int> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    // Public bases the steps emitted into a scanned assembly derive from (the scanner skips nested pipeline behaviors)
    public abstract class ScannedBehaviorBase : IPipelineBehavior<DualExport, int>
    {
        public ValueTask<Either<EncinaError, int>> Handle(
            DualExport request,
            IRequestContext context,
            RequestHandlerCallback<int> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    public abstract class ScannedPostProcessorBase : IRequestPostProcessor<DualExport, int>
    {
        public ValueTask<Either<EncinaError, Unit>> Process(DualExport request, IRequestContext context, int response, CancellationToken cancellationToken)
            => ValueTask.FromResult(Right<EncinaError, Unit>(unit));
    }

    public abstract class ScannedStreamBehaviorBase : IStreamPipelineBehavior<DualExport, int>
    {
        public IAsyncEnumerable<Either<EncinaError, int>> Handle(
            DualExport request,
            IRequestContext context,
            StreamHandlerCallback<int> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    public enum ScannedDeclaration
    {
        None,
        Neutral,
        Counterpart
    }

    private static int _scannedAssemblyCount;

    /// <summary>
    /// Emits an assembly with one closed request step for <see cref="DualExport"/> and, for a counterpart, a closed stream
    /// behavior that names it, so <c>AddEncina</c> registers both by assembly scanning.
    /// </summary>
    private static AssemblyBuilder BuildScannedAssembly(Type stepBase, ScannedDeclaration declaration)
    {
        var name = $"UngatedStreamScan{Interlocked.Increment(ref _scannedAssemblyCount)}";
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName(name), AssemblyBuilderAccess.Run);
        var module = assembly.DefineDynamicModule(name);

        var step = module.DefineType("ScannedStep", TypeAttributes.Public | TypeAttributes.Class | TypeAttributes.Sealed, stepBase);
        step.DefineDefaultConstructor(MethodAttributes.Public);
        if (declaration == ScannedDeclaration.Neutral)
        {
            step.SetCustomAttribute(new CustomAttributeBuilder(typeof(StreamNeutralAttribute).GetConstructor([typeof(string)])!, [NeutralReason]));
        }

        var stepType = step.CreateType();
        if (declaration == ScannedDeclaration.Counterpart)
        {
            var stream = module.DefineType(
                "ScannedStepStream",
                TypeAttributes.Public | TypeAttributes.Class | TypeAttributes.Sealed,
                typeof(ScannedStreamBehaviorBase));
            stream.DefineDefaultConstructor(MethodAttributes.Public);
            stream.SetCustomAttribute(new CustomAttributeBuilder(typeof(StreamCounterpartAttribute).GetConstructor([typeof(Type)])!, [stepType]));
            stream.CreateType();
        }

        return assembly;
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
        services.AddScoped<IStreamRequestHandler<ExemptDualExport, int>, ExemptDualExportHandler>();
        services.AddScoped<IStreamRequestHandler<TracedExport, int>, TracedExportHandler>();
        register(services);
        return new Host(services, logs);
    }

    private static void ShouldBeRefused(List<Either<EncinaError, int>> results)
        => SingleError(results).GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.StreamUngatedStep);

    public static TheoryData<Type> ProcessorServiceTypes => new()
    {
        typeof(IRequestPostProcessor<,>),
        typeof(IRequestErrorProcessor<,>),
        typeof(IRequestPostCommitProcessor<,>)
    };

    public static TheoryData<Type> ScannedStepBases => new()
    {
        typeof(ScannedBehaviorBase),
        typeof(ScannedPostProcessorBase)
    };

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
        error.Message.ShouldContain("registered through a factory delegate cannot be declared");
    }

    [Fact]
    public async Task Refusal_OfTypedStepsOnly_DoesNotMentionFactories()
    {
        await using var host = BuildHost(AddGate);

        SingleError(await host.StreamAsync(new Export())).Message.ShouldNotContain("factory");
    }

    // M1 (#4927 self-review): a counterpart named for one closing of a generic step must not cover another closing

    [Fact]
    public async Task ClosedCounterpart_NamingAnotherClosing_DoesNotGateTheClosedStep()
    {
        await using var host = BuildHost(services =>
        {
            services.AddScoped<IPipelineBehavior<DualExport, int>, Gate<DualExport, int>>();
            services.AddScoped(typeof(IStreamPipelineBehavior<,>), typeof(OtherClosedGateStream<,>));
        });

        ShouldBeRefused(await host.StreamAsync(new DualExport()));
    }

    [Fact]
    public async Task ClosedCounterpart_NamingTheExactClosedStep_GatesIt()
    {
        await using var host = BuildHost(services =>
        {
            services.AddScoped<IPipelineBehavior<DualExport, int>, Gate<DualExport, int>>();
            services.AddScoped(typeof(IStreamPipelineBehavior<,>), typeof(DualClosedGateStream<,>));
        });

        ShouldStream(await host.StreamAsync(new DualExport()));
    }

    [Fact]
    public async Task ClosedCounterpart_DoesNotGateTheOpenGenericStep()
    {
        await using var host = BuildHost(services =>
        {
            AddGate(services);
            services.AddScoped(typeof(IStreamPipelineBehavior<,>), typeof(DualClosedGateStream<,>));
        });

        ShouldBeRefused(await host.StreamAsync(new DualExport()));
    }

    [Fact]
    public async Task OpenCounterpart_GatesAClosedStepOfTheSameDefinition()
    {
        await using var host = BuildHost(services =>
        {
            services.AddScoped<IPipelineBehavior<DualExport, int>, Gate<DualExport, int>>();
            services.AddScoped(typeof(IStreamPipelineBehavior<,>), typeof(GateStream<,>));
        });

        ShouldStream(await host.StreamAsync(new DualExport()));
    }

    // M2: every kind of request step, however it was registered

    [Theory]
    [MemberData(nameof(ProcessorServiceTypes))]
    public async Task Processor_WithoutCounterpart_IsRefused(Type serviceType)
    {
        await using var host = BuildHost(services => services.AddScoped(serviceType, typeof(ProcessorGate<,>)));

        var error = SingleError(await host.StreamAsync(new Export()));

        error.GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.StreamUngatedStep);
        ((IReadOnlyList<string>)error.GetDetails()["ungatedSteps"]!).ShouldHaveSingleItem().ShouldContain(nameof(ProcessorGate<,>));
    }

    [Theory]
    [MemberData(nameof(ProcessorServiceTypes))]
    public async Task Processor_WithCounterpart_Streams(Type serviceType)
    {
        await using var host = BuildHost(services =>
        {
            services.AddScoped(serviceType, typeof(ProcessorGate<,>));
            services.AddScoped(typeof(IStreamPipelineBehavior<,>), typeof(ProcessorGateStream<,>));
        });

        ShouldStream(await host.StreamAsync(new Export()));
    }

    [Theory]
    [MemberData(nameof(ProcessorServiceTypes))]
    public async Task Processor_DeclaredNeutral_Streams(Type serviceType)
    {
        await using var host = BuildHost(services => services.AddScoped(serviceType, typeof(NeutralProcessor<,>)));

        ShouldStream(await host.StreamAsync(new Export()));
    }

    [Fact]
    public async Task ModuleBehavior_ForTheStreamRequest_IsRefusedAsAFactoryStep()
    {
        await using var host = BuildHost(services => services.AddEncinaModuleBehavior<TestModule, DualExport, int, ModuleGate<DualExport>>());

        var error = SingleError(await host.StreamAsync(new DualExport()));

        error.GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.StreamUngatedStep);
        error.Message.ShouldContain("registered through a factory delegate cannot be declared");
    }

    [Fact]
    public async Task ModuleBehavior_ForAnExemptStreamRequest_Streams()
    {
        await using var host = BuildHost(services => services.AddEncinaModuleBehavior<TestModule, ExemptDualExport, int, ModuleGate<ExemptDualExport>>());

        ShouldStream(await host.StreamAsync(new ExemptDualExport()));
    }

    [Fact]
    public async Task ModuleBehavior_ForAnotherRequestType_DoesNotRefuse()
    {
        await using var host = BuildHost(services => services.AddEncinaModuleBehavior<TestModule, PlainCommand, int, ModuleGate<PlainCommand>>());

        ShouldStream(await host.StreamAsync(new DualExport()));
    }

    [Theory]
    [MemberData(nameof(ScannedStepBases))]
    public async Task ScannedStep_WithoutDeclaration_IsRefused(Type stepBase)
    {
        var assembly = BuildScannedAssembly(stepBase, ScannedDeclaration.None);
        await using var host = BuildHost(_ => { }, config => config.RegisterServicesFromAssembly(assembly));

        var error = SingleError(await host.StreamAsync(new DualExport()));

        ((IReadOnlyList<string>)error.GetDetails()["ungatedSteps"]!).ShouldHaveSingleItem().ShouldContain("ScannedStep");
    }

    [Theory]
    [MemberData(nameof(ScannedStepBases))]
    public async Task ScannedStep_DeclaredNeutral_Streams(Type stepBase)
    {
        var assembly = BuildScannedAssembly(stepBase, ScannedDeclaration.Neutral);
        await using var host = BuildHost(_ => { }, config => config.RegisterServicesFromAssembly(assembly));

        ShouldStream(await host.StreamAsync(new DualExport()));
    }

    [Theory]
    [MemberData(nameof(ScannedStepBases))]
    public async Task ScannedStep_WithScannedCounterpart_Streams(Type stepBase)
    {
        var assembly = BuildScannedAssembly(stepBase, ScannedDeclaration.Counterpart);

        // The counterpart's Type argument names a type of the emitted assembly, which the runtime can only load by name
        // through this event
        ResolveEventHandler resolve = (_, args) => new AssemblyName(args.Name).Name == assembly.GetName().Name ? assembly : null;
        AppDomain.CurrentDomain.AssemblyResolve += resolve;
        try
        {
            await using var host = BuildHost(_ => { }, config => config.RegisterServicesFromAssembly(assembly));

            ShouldStream(await host.StreamAsync(new DualExport()));
        }
        finally
        {
            AppDomain.CurrentDomain.AssemblyResolve -= resolve;
        }
    }

    // Order of the checks: the guard reads only types, so it runs before the handler is resolved

    [Fact]
    public async Task Refusal_DoesNotConstructTheHandler()
    {
        await using var host = BuildHost(services =>
        {
            AddGate(services);
            services.AddScoped<IStreamRequestHandler<FragileExport, int>, FragileExportHandler>();
        });

        ShouldBeRefused(await host.StreamAsync(new FragileExport()));
        Volatile.Read(ref FragileExportHandler.ConstructorRuns).ShouldBe(0);
    }

    [Fact]
    public async Task Refusal_TakesPrecedenceOverAMissingHandler()
    {
        await using var host = BuildHost(AddGate);

        ShouldBeRefused(await host.StreamAsync(new UnhandledExport()));
    }

    [Fact]
    public async Task MissingHandler_WithoutUngatedSteps_StillReportsTheMissingHandler()
    {
        await using var host = BuildHost(_ => { });

        SingleError(await host.StreamAsync(new UnhandledExport())).GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.HandlerMissing);
    }

    // Minors of the #4927 self-review

    [Fact]
    public async Task Verdict_IsCachedPerContainer_NotPerServiceCollection()
    {
        await using var first = BuildHost(_ => { });
        ShouldStream(await first.StreamAsync(new Export()));

        AddGate(first.Services);
        await using var second = new Host(first.Services, first.Logs);

        ShouldBeRefused(await second.StreamAsync(new Export()));
        ShouldStream(await first.StreamAsync(new Export()));
    }

    [Fact]
    public async Task Verdict_UngatedSteps_AreReadOnly()
    {
        await using var host = BuildHost(AddGate);

        var error = SingleError(await host.StreamAsync(new Export()));

        error.GetDetails()["ungatedSteps"].ShouldBeAssignableTo<ICollection<string>>()!.IsReadOnly.ShouldBeTrue();
    }

    [Fact]
    public async Task Refusal_SetsAnErrorStatusOnTheStreamActivity()
    {
        var stopped = new ConcurrentQueue<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Encina",
            Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = stopped.Enqueue
        };
        ActivitySource.AddActivityListener(listener);
        await using var host = BuildHost(AddGate);

        ShouldBeRefused(await host.StreamAsync(new TracedExport()));

        var activity = stopped
            .Where(a => a.OperationName == "Encina.Stream" && (a.GetTagItem("Encina.request_type") as string) == typeof(TracedExport).FullName)
            .ShouldHaveSingleItem();
        activity.Status.ShouldBe(ActivityStatusCode.Error);
        activity.StatusDescription.ShouldBe(EncinaErrorCodes.StreamUngatedStep);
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
