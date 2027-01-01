using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Core;

/// <summary>
/// #4928: runs <c>StreamDispatcher</c> through <c>IEncina.Stream</c> with a request pipeline gate that is present
/// without a stream counterpart, covered by one, declared neutral and opted out, and asserts the items, the error, the
/// logs and the activity of each outcome.
/// </summary>
public sealed class StreamDispatcherGateTests
{
    private const int EventStreamHandlerMissing = 10001;
    private const int EventProcessingStream = 10002;
    private const int EventStreamCompleted = 10003;

    public sealed record Numbers(int Count) : IStreamRequest<int>;

    [AllowUngatedStream("Public feed for the test.")]
    public sealed record ExemptNumbers(int Count) : IStreamRequest<int>;

    public sealed record Orphan : IStreamRequest<int>;

    private sealed class NumbersHandler : IStreamRequestHandler<Numbers, int>
    {
        public async IAsyncEnumerable<Either<EncinaError, int>> Handle(
            Numbers request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            for (var i = 1; i <= request.Count; i++)
            {
                yield return Right<EncinaError, int>(i);
            }
        }
    }

    private sealed class ExemptNumbersHandler : IStreamRequestHandler<ExemptNumbers, int>
    {
        public async IAsyncEnumerable<Either<EncinaError, int>> Handle(
            ExemptNumbers request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            for (var i = 1; i <= request.Count; i++)
            {
                yield return Right<EncinaError, int>(i);
            }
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

    [StreamNeutral("Only records timings for the test.")]
    private sealed class NeutralGate<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        public ValueTask<Either<EncinaError, TResponse>> Handle(
            TRequest request,
            IRequestContext context,
            RequestHandlerCallback<TResponse> nextStep,
            CancellationToken cancellationToken) => nextStep();
    }

    [StreamCounterpart(typeof(Gate<,>))]
    private sealed class GateStream<TRequest, TItem> : IStreamPipelineBehavior<TRequest, TItem>
        where TRequest : IStreamRequest<TItem>
    {
        public static int Runs;

        public IAsyncEnumerable<Either<EncinaError, TItem>> Handle(
            TRequest request,
            IRequestContext context,
            StreamHandlerCallback<TItem> nextStep,
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Runs);
            return nextStep();
        }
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

    private sealed class Run : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;
        private readonly ActivityListener _listener;
        private readonly ConcurrentQueue<Activity> _stopped = new();

        public Run(Action<IServiceCollection> register, Action<EncinaConfiguration>? configure = null)
        {
            Logs = new CapturingLoggerProvider();
            var services = new ServiceCollection();
            services.AddLogging(builder => builder.AddProvider(Logs).SetMinimumLevel(LogLevel.Trace));
            services.AddEncina(configure);
            services.AddScoped<IStreamRequestHandler<Numbers, int>, NumbersHandler>();
            services.AddScoped<IStreamRequestHandler<ExemptNumbers, int>, ExemptNumbersHandler>();
            register(services);
            _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

            _listener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == "Encina",
                Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = _stopped.Enqueue
            };
            ActivitySource.AddActivityListener(_listener);
        }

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

        public Activity ActivityOf(IStreamRequest<int> request)
            => _stopped
                .Where(a => a.OperationName == "Encina.Stream" && (a.GetTagItem("Encina.request_type") as string) == request.GetType().FullName)
                .ShouldHaveSingleItem();

        public async ValueTask DisposeAsync()
        {
            _listener.Dispose();
            await _provider.DisposeAsync();
        }
    }

    private static void AddGate(IServiceCollection services)
        => services.AddScoped(typeof(IPipelineBehavior<,>), typeof(Gate<,>));

    private static List<int> Items(List<Either<EncinaError, int>> results)
        => results.Select(r => r.Match(Right: v => v, Left: _ => -1)).ToList();

    private static EncinaError SingleError(List<Either<EncinaError, int>> results)
    {
        results.Count.ShouldBe(1);
        return results[0].Match(Right: _ => throw new ShouldAssertException("the stream yielded an item"), Left: e => e);
    }

    // No gate: the dispatch itself

    [Fact]
    public async Task Stream_WithoutGates_YieldsEveryItemInOrder_AndReportsTheCount()
    {
        await using var run = new Run(_ => { });
        var request = new Numbers(3);

        var results = await run.StreamAsync(request);

        Items(results).ShouldBe([1, 2, 3]);
        run.ActivityOf(request).GetTagItem("Encina.stream_item_count").ShouldBe(3);
        var completed = run.LogsWithId(EventStreamCompleted).ShouldHaveSingleItem();
        completed.Level.ShouldBe(LogLevel.Debug);
        completed.Message.ShouldBe("Stream Numbers completed by NumbersHandler: 3 items yielded.");
    }

    [Fact]
    public async Task Stream_WithoutGates_LogsTheHandlerBeforeTheFirstItem()
    {
        await using var run = new Run(_ => { });

        await run.StreamAsync(new Numbers(1));

        var processing = run.LogsWithId(EventProcessingStream).ShouldHaveSingleItem();
        processing.Level.ShouldBe(LogLevel.Debug);
        processing.Message.ShouldBe("Processing stream Numbers with NumbersHandler.");
    }

    [Fact]
    public async Task Stream_OfAnEmptyHandler_ReportsZeroItems()
    {
        await using var run = new Run(_ => { });
        var request = new Numbers(0);

        (await run.StreamAsync(request)).ShouldBeEmpty();

        run.ActivityOf(request).GetTagItem("Encina.stream_item_count").ShouldBe(0);
        run.LogsWithId(EventStreamCompleted).ShouldHaveSingleItem().Message.ShouldContain("0 items yielded");
    }

    [Fact]
    public async Task Stream_Dispatch_TagsTheActivityWithTheItemType()
    {
        await using var run = new Run(_ => { });
        var request = new Numbers(1);

        await run.StreamAsync(request);

        run.ActivityOf(request).GetTagItem("Encina.item_type").ShouldBe(typeof(int).FullName);
    }

    // Gate present, without a stream counterpart: refused

    [Fact]
    public async Task Gate_WithoutCounterpart_RefusesWithOneErrorAndNoItem()
    {
        await using var run = new Run(AddGate);

        var error = SingleError(await run.StreamAsync(new Numbers(3)));

        error.GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.StreamUngatedStep);
    }

    [Fact]
    public async Task Gate_WithoutCounterpart_RunsNeitherTheHandlerNorTheCompletionLogs()
    {
        await using var run = new Run(AddGate);
        var request = new Numbers(3);

        await run.StreamAsync(request);

        run.LogsWithId(EventProcessingStream).ShouldBeEmpty();
        run.LogsWithId(EventStreamCompleted).ShouldBeEmpty();
        run.LogsWithId(EventStreamHandlerMissing).ShouldBeEmpty();
        run.ActivityOf(request).GetTagItem("Encina.stream_item_count").ShouldBeNull();
    }

    [Fact]
    public async Task Gate_WithoutCounterpart_MarksTheActivityFailedWithTheRefusalCode()
    {
        await using var run = new Run(AddGate);
        var request = new Numbers(3);

        await run.StreamAsync(request);

        var activity = run.ActivityOf(request);
        activity.GetTagItem("Encina.failure_reason").ShouldBe(EncinaErrorCodes.StreamUngatedStep);
        activity.Status.ShouldBe(ActivityStatusCode.Error);
        activity.StatusDescription.ShouldBe(EncinaErrorCodes.StreamUngatedStep);
    }

    [Fact]
    public async Task Gate_WithoutCounterpart_NamesTheGateInTheErrorDetails()
    {
        await using var run = new Run(AddGate);

        var error = SingleError(await run.StreamAsync(new Numbers(3)));

        var steps = error.GetDetails()["ungatedSteps"].ShouldBeAssignableTo<IEnumerable<string>>()!.ToList();
        steps.ShouldHaveSingleItem().ShouldContain("Gate");
    }

    // Gate present and covered by a stream counterpart

    [Fact]
    public async Task Gate_WithACounterpart_StreamsAndRunsTheStreamBehavior()
    {
        var before = Volatile.Read(ref GateStream<Numbers, int>.Runs);
        await using var run = new Run(services =>
        {
            AddGate(services);
            services.AddScoped(typeof(IStreamPipelineBehavior<,>), typeof(GateStream<,>));
        });
        var request = new Numbers(2);

        var results = await run.StreamAsync(request);

        Items(results).ShouldBe([1, 2]);
        Volatile.Read(ref GateStream<Numbers, int>.Runs).ShouldBe(before + 1);
        run.ActivityOf(request).Status.ShouldNotBe(ActivityStatusCode.Error);
    }

    // Gate declared neutral

    [Fact]
    public async Task Gate_DeclaredNeutral_Streams()
    {
        await using var run = new Run(services => services.AddScoped(typeof(IPipelineBehavior<,>), typeof(NeutralGate<,>)));

        Items(await run.StreamAsync(new Numbers(2))).ShouldBe([1, 2]);
    }

    // Opted out

    [Fact]
    public async Task Gate_WithTheRequestOptOut_StreamsEveryItem()
    {
        await using var run = new Run(AddGate);
        var request = new ExemptNumbers(2);

        Items(await run.StreamAsync(request)).ShouldBe([1, 2]);

        run.ActivityOf(request).GetTagItem("Encina.stream_item_count").ShouldBe(2);
    }

    [Fact]
    public async Task Gate_WithTheOptOut_DoesNotExemptAnotherRequest()
    {
        await using var run = new Run(AddGate);

        (await run.StreamAsync(new ExemptNumbers(1))).Count.ShouldBe(1);
        SingleError(await run.StreamAsync(new Numbers(1))).GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.StreamUngatedStep);
    }

    [Fact]
    public async Task Gate_WithTheGlobalSwitch_StreamsEveryRequest()
    {
        await using var run = new Run(AddGate, configuration => configuration.AllowUngatedStreams = true);

        Items(await run.StreamAsync(new Numbers(2))).ShouldBe([1, 2]);
    }

    // Missing handler

    [Fact]
    public async Task MissingHandler_ReturnsAnInternalErrorNamingTheTypes_AndLogsIt()
    {
        await using var run = new Run(_ => { });
        var request = new Orphan();

        var error = SingleError(await run.StreamAsync(request));

        error.GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.HandlerMissing);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
        error.Message.ShouldBe("No handler registered for Orphan -> IAsyncEnumerable<Int32>.");
        error.GetDetails()["requestType"].ShouldBe(typeof(Orphan).FullName);
        error.GetDetails()["itemType"].ShouldBe(typeof(int).FullName);
        var logged = run.LogsWithId(EventStreamHandlerMissing).ShouldHaveSingleItem();
        logged.Level.ShouldBe(LogLevel.Error);
        logged.Message.ShouldBe("No registered IStreamRequestHandler was found for Orphan -> Int32.");
        run.LogsWithId(EventProcessingStream).ShouldBeEmpty();
        run.ActivityOf(request).GetTagItem("Encina.failure_reason").ShouldBeNull();
    }

    [Fact]
    public async Task Stream_RepeatedForTheSameRequestType_UsesTheCachedHandlerWrapper()
    {
        await using var run = new Run(_ => { });

        Items(await run.StreamAsync(new Numbers(1))).ShouldBe([1]);
        Items(await run.StreamAsync(new Numbers(2))).ShouldBe([1, 2]);

        run.LogsWithId(EventStreamCompleted).Select(e => e.Message).ShouldBe(
        [
            "Stream Numbers completed by NumbersHandler: 1 items yielded.",
            "Stream Numbers completed by NumbersHandler: 2 items yielded."
        ]);
    }
}
