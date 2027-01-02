using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

using Encina.Cdc;
using Encina.Cdc.Abstractions;
using Encina.Cdc.DeadLetter;
using Encina.Cdc.Messaging;
using Encina.Cdc.Processing;
using Encina.Testing.Fakes.Stores;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Shouldly;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.Cdc;

/// <summary>
/// Tests for the retry and dead letter handling of <see cref="CdcProcessor"/> when a dispatch fails (#2343, #1602):
/// the failed event is retried in place, dead-lettered with the real event, and the saved position never moves past
/// an event that was neither dispatched nor dead-lettered.
/// </summary>
[Trait("Category", "Unit")]
public sealed class CdcProcessorRetryTests
{
    private const string SecretMessage = "SENTINEL-DISPATCH-MESSAGE-2343";
    private const string FailureCode = "cdc.test.dispatch_failed";

    #region Retry and dead letter

    [Fact]
    public async Task ExecuteAsync_LeftThenRight_DeadLettersTheFailedEventAndSavesNoLaterPositionFirst()
    {
        // The steps of #2343: two events, Left for the first and Right for the second, MaxRetries = 2.
        // The connector does not yield an event twice, as the SQL Server connector.
        await using var harness = new Harness(reyields: false);
        harness.Dispatcher.Behavior = (changeEvent, _) => changeEvent.TableName == "A" ? Fail() : Succeed();

        await harness.RunUntilAsync(() => !harness.Positions.Saved.IsEmpty);
        await harness.RunSomeMoreCyclesAsync();

        harness.DeadLetters.GetEntries().Count.ShouldBeGreaterThan(0);
        harness.DeadLetters.GetEntries()[0].OriginalEvent.TableName.ShouldBe("A");
        harness.Positions.Saved.Take(2).ShouldBe([1L, 2L]);
        harness.Dispatcher.Calls.Take(4).ShouldBe(["A", "A", "A", "B"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExecuteAsync_EventKeepsFailing_RetriesMaxRetriesTimesThenContinues(bool reyields)
    {
        await using var harness = new Harness(reyields);
        harness.Dispatcher.Behavior = (changeEvent, _) => changeEvent.TableName == "A" ? Fail() : Succeed();

        await harness.RunUntilAsync(() => harness.Positions.Saved.Count >= 2);

        var entry = harness.DeadLetters.GetEntries().ShouldHaveSingleItem();
        entry.OriginalEvent.TableName.ShouldBe("A");
        entry.RetryCount.ShouldBe(2);
        entry.ErrorMessage.ShouldBe(FailureCode);
        entry.ErrorMessage.ShouldNotContain(SecretMessage);
        harness.Dispatcher.Calls.ToList().ShouldBe(["A", "A", "A", "B"]);
        harness.Positions.Saved.ShouldBe([1L, 2L]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExecuteAsync_EventSucceedsOnRetry_IsNotLostAndNotDispatchedAgain(bool reyields)
    {
        await using var harness = new Harness(reyields);
        harness.Dispatcher.Behavior = (changeEvent, attempt) =>
            changeEvent.TableName == "A" && attempt == 1 ? Fail() : Succeed();

        await harness.RunUntilAsync(() => harness.Positions.Saved.Count >= 2);
        await harness.RunSomeMoreCyclesAsync();

        harness.Dispatcher.Calls.ToList().ShouldBe(["A", "A", "B"]);
        harness.Positions.Saved.ShouldBe([1L, 2L]);
        harness.DeadLetters.GetEntries().ShouldBeEmpty();
    }

    [Fact]
    public async Task ExecuteAsync_DifferentEventFails_GetsItsOwnRetryCount()
    {
        await using var harness = new Harness(reyields: false);
        harness.Dispatcher.Behavior = (changeEvent, attempt) =>
            changeEvent.TableName == "B" || attempt <= 2 ? Fail() : Succeed();

        await harness.RunUntilAsync(() => harness.DeadLetters.GetEntries().Count >= 1);
        await harness.RunSomeMoreCyclesAsync();

        harness.DeadLetters.GetEntries().ShouldHaveSingleItem().OriginalEvent.TableName.ShouldBe("B");
        harness.Dispatcher.Calls.Count(c => c == "B").ShouldBe(3);
    }

    [Fact]
    public async Task ExecuteAsync_DispatchThrows_DeadLettersTheRealEvent()
    {
        await using var harness = new Harness(reyields: false);
        harness.Dispatcher.Behavior = (changeEvent, _) => changeEvent.TableName == "A"
            ? throw new InvalidOperationException(SecretMessage)
            : Succeed();

        await harness.RunUntilAsync(() => harness.Positions.Saved.Count >= 2);

        var entry = harness.DeadLetters.GetEntries().ShouldHaveSingleItem();
        entry.OriginalEvent.TableName.ShouldBe("A");
        entry.ErrorMessage.ShouldBe(nameof(InvalidOperationException));
        harness.Positions.Saved.ShouldBe([1L, 2L]);
        harness.Logger.Collector.GetSnapshot().ShouldNotContain(r => r.Message.Contains(SecretMessage));
    }

    [Fact]
    public async Task ExecuteAsync_DispatchCancelledWithoutShutdown_IsAFailureOfTheEvent()
    {
        await using var harness = new Harness(reyields: false);
        harness.Dispatcher.Behavior = (changeEvent, _) => changeEvent.TableName == "A"
            ? throw new TaskCanceledException()
            : Succeed();

        await harness.RunUntilAsync(() => harness.Positions.Saved.Count >= 2);

        harness.DeadLetters.GetEntries().ShouldHaveSingleItem().OriginalEvent.TableName.ShouldBe("A");
    }

    [Fact]
    public async Task ExecuteAsync_StreamReportsLeft_RetriesAndDeadLettersAPlaceholderWithoutSavingAPosition()
    {
        await using var harness = new Harness(reyields: false);
        harness.Connector.AlwaysYieldError = true;

        await harness.RunUntilAsync(() => harness.DeadLetters.GetEntries().Count >= 1);

        harness.DeadLetters.GetEntries()[0].OriginalEvent.TableName.ShouldBe("unknown");
        harness.DeadLetters.GetEntries()[0].ErrorMessage.ShouldBe(FailureCode);
        harness.Positions.Saved.ShouldBeEmpty();
    }

    [Fact]
    public async Task ExecuteAsync_StreamReportsLeftBetweenEvents_DoesNotDispatchPastIt()
    {
        await using var harness = new Harness(reyields: true);
        harness.Connector.ErrorBeforeSecondEvent = true;

        await harness.RunUntilAsync(() => harness.DeadLetters.GetEntries().Count >= 1);

        harness.Dispatcher.Calls.ToList().ShouldBe(["A"]);
        harness.Positions.Saved.ShouldBe([1L]);
    }

    [Fact]
    public async Task ExecuteAsync_LeftAfterCancellation_IsNotAFailure()
    {
        await using var harness = new Harness(reyields: false, maxRetries: 0);
        harness.Dispatcher.Behavior = (_, _) =>
        {
            harness.Cancel();
            return Fail();
        };

        await harness.RunUntilStoppedAsync();

        harness.DeadLetters.GetEntries().ShouldBeEmpty();
        harness.Positions.Saved.ShouldBeEmpty();
        harness.Logger.Collector.GetSnapshot().ShouldNotContain(r => r.Id.Id == 11896);
    }

    [Fact]
    public async Task ExecuteAsync_ThrowAfterCancellation_IsNotAFailure()
    {
        await using var harness = new Harness(reyields: false, maxRetries: 0);
        harness.Dispatcher.Behavior = (_, _) =>
        {
            harness.Cancel();
            throw new InvalidOperationException(SecretMessage);
        };

        await harness.RunUntilStoppedAsync();

        harness.DeadLetters.GetEntries().ShouldBeEmpty();
        harness.Processor.ExecuteTask!.IsFaulted.ShouldBeFalse();
        harness.Logger.Collector.GetSnapshot().ShouldNotContain(r => r.Id.Id == 11896);
    }

    #endregion

    #region No dead letter store or failed write

    [Fact]
    public async Task ExecuteAsync_NoDeadLetterStore_HoldsTheEventAndNeverMovesThePosition()
    {
        await using var harness = new Harness(reyields: false, withDeadLetterStore: false);
        harness.Dispatcher.Behavior = (changeEvent, _) => changeEvent.TableName == "A" ? Fail() : Succeed();

        // More than one full retry series.
        await harness.RunUntilAsync(() => harness.Dispatcher.Calls.Count >= 7);

        harness.Dispatcher.Calls.ShouldAllBe(c => c == "A");
        harness.Connector.Streams.ShouldBe(1);
        harness.Positions.Saved.ShouldBeEmpty();
        harness.Logger.Collector.GetSnapshot().ShouldContain(r => r.Id.Id == 11845);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExecuteAsync_DeadLetterWriteFails_HoldsTheEventUntilTheWriteSucceeds(bool throws)
    {
        await using var harness = new Harness(reyields: false);
        harness.DeadLetterFailures = 1;
        harness.DeadLetterThrows = throws;
        harness.Dispatcher.Behavior = (changeEvent, _) => changeEvent.TableName == "A" ? Fail() : Succeed();

        await harness.RunUntilAsync(() => harness.Positions.Saved.Count >= 2);

        harness.DeadLetters.GetEntries().ShouldHaveSingleItem().OriginalEvent.TableName.ShouldBe("A");
        harness.Dispatcher.Calls.ToList().ShouldBe(["A", "A", "A", "A", "A", "A", "B"]);
        harness.Positions.Saved.ShouldBe([1L, 2L]);
        harness.Logger.Collector.GetSnapshot().ShouldContain(r => r.Id.Id == 11844);
        harness.Processor.ExecuteTask!.IsFaulted.ShouldBeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExecuteAsync_PositionSaveFailsAfterDeadLetter_LogsAndContinues(bool throws)
    {
        await using var harness = new Harness(reyields: false);
        harness.Positions.Failures = 1;
        harness.Positions.Throws = throws;
        harness.Dispatcher.Behavior = (changeEvent, _) => changeEvent.TableName == "A" ? Fail() : Succeed();

        await harness.RunUntilAsync(() => !harness.Positions.Saved.IsEmpty);

        harness.DeadLetters.GetEntries().Count.ShouldBe(1);
        harness.Positions.Saved.ShouldBe([2L]);
        harness.Logger.Collector.GetSnapshot().ShouldContain(r => r.Id.Id == 11897);
        harness.Processor.ExecuteTask!.IsFaulted.ShouldBeFalse();
    }

    [Fact]
    public async Task ExecuteAsync_PositionSaveThrowsAfterSuccessfulRetry_DoesNotDispatchTheEventAgain()
    {
        await using var harness = new Harness(reyields: false);
        harness.Positions.Failures = 1;
        harness.Positions.Throws = true;
        harness.Dispatcher.Behavior = (changeEvent, attempt) =>
            changeEvent.TableName == "A" && attempt <= 2 ? Fail() : Succeed();

        await harness.RunUntilAsync(() => !harness.Positions.Saved.IsEmpty);

        harness.Dispatcher.Calls.ToList().ShouldBe(["A", "A", "A", "B"]);
        harness.Positions.Saved.ShouldBe([2L]);
        harness.DeadLetters.GetEntries().ShouldBeEmpty();
    }

    [Fact]
    public async Task ExecuteAsync_DispatcherCannotBeResolved_RetriesTheSameEvent()
    {
        await using var harness = new Harness(reyields: false);
        harness.DispatcherResolutionFailures = 2;

        await harness.RunUntilAsync(() => harness.Positions.Saved.Count >= 2);

        harness.DeadLetters.GetEntries().ShouldBeEmpty();
        harness.Dispatcher.Calls.ToList().ShouldBe(["A", "B"]);
        harness.Positions.Saved.ShouldBe([1L, 2L]);
    }

    [Fact]
    public async Task ExecuteAsync_StopDuringARetryDelay_EndsWithoutDeadLettering()
    {
        await using var harness = new Harness(reyields: false);
        harness.Dispatcher.Behavior = (_, _) => Fail();

        // The clock is never advanced: only the stopping token can end the wait.
        await harness.StartWithoutAdvancingAsync(() => !harness.Dispatcher.Calls.IsEmpty);
        await harness.StopAsync();

        harness.Dispatcher.Calls.ToList().ShouldBe(["A"]);
        harness.DeadLetters.GetEntries().ShouldBeEmpty();
        harness.Positions.Saved.ShouldBeEmpty();
    }

    [Fact]
    public async Task ExecuteAsync_RealDispatcherWithThrowingHandler_DeadLettersTheExceptionTypeWithoutItsMessage()
    {
        await using var harness = new Harness(reyields: false, configureServices: services =>
        {
            var configuration = new CdcConfiguration()
                .UseCdc()
                .AddHandler<Row, ThrowingHandler>()
                .WithTableMapping<Row>("A");
            services.AddScoped<IChangeEventHandler<Row>, ThrowingHandler>();
            services.AddSingleton<ICdcDispatcher>(provider => new CdcDispatcher(
                provider, NullLogger<CdcDispatcher>.Instance, configuration));
        });

        await harness.RunUntilAsync(() => harness.Positions.Saved.Count >= 2);

        var entry = harness.DeadLetters.GetEntries().ShouldHaveSingleItem();
        entry.OriginalEvent.TableName.ShouldBe("A");
        entry.ErrorMessage.ShouldBe(nameof(InvalidOperationException));
        entry.StackTrace.ShouldContain(nameof(ThrowingHandler));
        entry.StackTrace.ShouldNotContain(SecretMessage);
        var records = harness.Logger.Collector.GetSnapshot();
        records.ShouldContain(r => r.Id.Id == 11896 && r.Message.Contains(nameof(InvalidOperationException)));
        records.ShouldNotContain(r => r.Message.Contains(SecretMessage)
            || (r.Exception != null && r.Exception.Message.Contains(SecretMessage)));
    }

    [Fact]
    public async Task ExecuteAsync_ProductionRegisteredDispatcher_RetriesAFailedEventWithAFreshHandlerScope()
    {
        // #5226: the singleton CdcDispatcher registered by AddEncinaCdc must not reuse the handler or its
        // scoped dependencies on a retry.
        var attempts = new AttemptRecorder();
        await using var harness = new Harness(reyields: false, configureServices: services =>
        {
            services.AddSingleton(attempts);
            services.AddScoped<AttemptState>();
            AddProductionCdc<FailOnceHandler>(services);
        });

        await harness.RunUntilAsync(() => harness.Positions.Saved.Count >= 2);

        harness.DeadLetters.GetEntries().ShouldBeEmpty();
        attempts.Handlers.Count.ShouldBe(3);
        attempts.Handlers[0].ShouldNotBeSameAs(attempts.Handlers[1]);
        attempts.StatesDirtyOnEntry.ShouldAllBe(dirty => !dirty);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExecuteAsync_InterceptorFails_DoesNotSaveThePosition(bool throws)
    {
        // #5962: a Left or an exception from an interceptor fails the dispatch.
        var interceptor = new FailingInterceptor(throws);
        var dispatcherLogger = new FakeLogger<CdcDispatcher>();
        await using var harness = new Harness(reyields: false, withDeadLetterStore: false, configureServices: services =>
        {
            AddProductionCdc<SucceedingHandler>(services);
            services.AddSingleton<ILogger<CdcDispatcher>>(dispatcherLogger);
            services.AddSingleton<ICdcEventInterceptor>(interceptor);
        });

        await harness.RunUntilAsync(() => interceptor.Calls >= 4 || !harness.Positions.Saved.IsEmpty);

        harness.Positions.Saved.ShouldBeEmpty();
        var records = harness.Logger.Collector.GetSnapshot();
        records.ShouldContain(r => r.Id.Id == 11896);
        records.Concat(dispatcherLogger.Collector.GetSnapshot()).ShouldNotContain(r => r.Message.Contains(SecretMessage)
            || (r.Exception != null && r.Exception.Message.Contains(SecretMessage)));
    }

    /// <summary>Registers CDC as an application does: <c>AddEncinaCdc</c>, so the dispatcher is the singleton.</summary>
    private static void AddProductionCdc<THandler>(IServiceCollection services)
        where THandler : class, IChangeEventHandler<Row>
    {
        services.AddLogging();
        services.AddEncinaCdc(configuration => configuration
            .UseCdc()
            .WithOptions(options =>
            {
                options.MaxRetries = 2;
                options.BaseRetryDelay = TimeSpan.FromSeconds(1);
                options.PollingInterval = TimeSpan.FromSeconds(1);
            })
            .WithTableMapping<Row>("A")
            .WithTableMapping<Row>("B")
            .AddHandler<Row, THandler>());
    }

    [Fact]
    public async Task ExecuteAsync_PositionTrackingDisabled_DeadLettersWithoutSavingAPosition()
    {
        await using var harness = new Harness(reyields: false, trackPosition: false);
        harness.Dispatcher.Behavior = (changeEvent, _) => changeEvent.TableName == "A" ? Fail() : Succeed();

        await harness.RunUntilAsync(() => harness.Dispatcher.Calls.Contains("B"));

        harness.DeadLetters.GetEntries().Count.ShouldBe(1);
        harness.Positions.Saved.ShouldBeEmpty();
    }

    [Fact]
    public async Task ExecuteAsync_FailedDispatch_LogsTheErrorCodeAndNeverTheMessage()
    {
        await using var harness = new Harness(reyields: false);
        harness.Dispatcher.Behavior = (changeEvent, _) => changeEvent.TableName == "A" ? Fail() : Succeed();

        await harness.RunUntilAsync(() => harness.Positions.Saved.Count >= 2);

        var records = harness.Logger.Collector.GetSnapshot();
        records.ShouldContain(r => r.Id.Id == 11896 && r.Message.Contains(FailureCode));
        records.ShouldNotContain(r => r.Message.Contains(SecretMessage));
    }

    #endregion

    #region Test doubles

    private sealed record Row(long Id);

    private sealed class ThrowingHandler : IChangeEventHandler<Row>
    {
        public async ValueTask<Either<EncinaError, Unit>> HandleInsertAsync(Row entity, ChangeContext context)
        {
            await Task.Yield();
            return entity.Id == 1 ? throw new InvalidOperationException(SecretMessage) : Right(unit);
        }

        public ValueTask<Either<EncinaError, Unit>> HandleUpdateAsync(Row before, Row after, ChangeContext context)
            => ValueTask.FromResult(Succeed());

        public ValueTask<Either<EncinaError, Unit>> HandleDeleteAsync(Row entity, ChangeContext context)
            => ValueTask.FromResult(Succeed());
    }

    private sealed class AttemptState
    {
        public bool Dirty { get; set; }
    }

    private sealed class AttemptRecorder
    {
        public List<object> Handlers { get; } = [];

        public List<bool> StatesDirtyOnEntry { get; } = [];
    }

    private sealed class FailOnceHandler(AttemptState state, AttemptRecorder recorder) : IChangeEventHandler<Row>
    {
        public ValueTask<Either<EncinaError, Unit>> HandleInsertAsync(Row entity, ChangeContext context)
        {
            recorder.Handlers.Add(this);
            recorder.StatesDirtyOnEntry.Add(state.Dirty);
            state.Dirty = true;
            return ValueTask.FromResult(recorder.Handlers.Count == 1 ? Fail() : Succeed());
        }

        public ValueTask<Either<EncinaError, Unit>> HandleUpdateAsync(Row before, Row after, ChangeContext context)
            => ValueTask.FromResult(Succeed());

        public ValueTask<Either<EncinaError, Unit>> HandleDeleteAsync(Row entity, ChangeContext context)
            => ValueTask.FromResult(Succeed());
    }

    private sealed class SucceedingHandler : IChangeEventHandler<Row>
    {
        public ValueTask<Either<EncinaError, Unit>> HandleInsertAsync(Row entity, ChangeContext context)
            => ValueTask.FromResult(Succeed());

        public ValueTask<Either<EncinaError, Unit>> HandleUpdateAsync(Row before, Row after, ChangeContext context)
            => ValueTask.FromResult(Succeed());

        public ValueTask<Either<EncinaError, Unit>> HandleDeleteAsync(Row entity, ChangeContext context)
            => ValueTask.FromResult(Succeed());
    }

    private sealed class FailingInterceptor(bool throws) : ICdcEventInterceptor
    {
        private int _calls;

        public int Calls => Volatile.Read(ref _calls);

        public ValueTask<Either<EncinaError, Unit>> OnEventDispatchedAsync(
            ChangeEvent changeEvent,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _calls);
            return throws
                ? throw new InvalidOperationException(SecretMessage)
                : ValueTask.FromResult(Fail());
        }
    }

    private static Either<EncinaError, Unit> Fail() => Left(EncinaErrors.Create(FailureCode, SecretMessage));

    private static Either<EncinaError, Unit> Succeed() => Right(unit);

    private static ChangeEvent CreateEvent(string table, long position) => new(
        table,
        ChangeOperation.Insert,
        Before: null,
        After: new { Id = position },
        Metadata: new ChangeMetadata(new TestCdcPosition(position), DateTime.UnixEpoch, null, null, null));

    private sealed class Harness : IAsyncDisposable
    {
        private readonly FakeTimeProvider _time = new();
        private readonly CancellationTokenSource _cts = new();
        private readonly ServiceProvider _provider;

        public Harness(
            bool reyields,
            int maxRetries = 2,
            bool withDeadLetterStore = true,
            bool trackPosition = true,
            Action<IServiceCollection>? configureServices = null)
        {
            Positions = new RecordingPositionStore();
            Connector = new ListConnector(reyields, Positions, [CreateEvent("A", 1), CreateEvent("B", 2)]);

            var options = new CdcOptions
            {
                Enabled = true,
                MaxRetries = maxRetries,
                BaseRetryDelay = TimeSpan.FromSeconds(1),
                PollingInterval = TimeSpan.FromSeconds(1),
                BatchSize = 10,
                EnablePositionTracking = trackPosition,
            };

            var services = new ServiceCollection();
            services.AddSingleton(options);
            services.AddSingleton<ILogger<CdcProcessor>>(Logger);
            services.AddSingleton<TimeProvider>(_time);
            services.AddSingleton<ICdcConnector>(Connector);
            services.AddTransient<ICdcDispatcher>(_ => ResolveDispatcher());
            services.AddSingleton<ICdcPositionStore>(Positions);
            if (withDeadLetterStore)
            {
                services.AddSingleton<ICdcDeadLetterStore>(new FailingFirstStore(DeadLetters, this));
            }

            configureServices?.Invoke(services);

            // ActivatorUtilities so that this file also compiles against the constructor before the fix.
            _provider = services.BuildServiceProvider();
            Processor = ActivatorUtilities.CreateInstance<CdcProcessor>(_provider);
        }

        public CdcProcessor Processor { get; }

        public ListConnector Connector { get; }

        public ScriptedDispatcher Dispatcher { get; } = new();

        public RecordingPositionStore Positions { get; }

        public FakeCdcDeadLetterStore DeadLetters { get; } = new();

        public FakeLogger<CdcProcessor> Logger { get; } = new();

        public int DeadLetterFailures { get; set; }

        public bool DeadLetterThrows { get; set; }

        public int DispatcherResolutionFailures { get; set; }

        public void Cancel() => _cts.Cancel();

        public async Task RunUntilAsync(Func<bool> condition)
        {
            await Processor.StartAsync(_cts.Token);
            await AdvanceUntilAsync(condition);
        }

        public async Task StartWithoutAdvancingAsync(Func<bool> condition)
        {
            await Processor.StartAsync(_cts.Token);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            while (!condition())
            {
                await Task.Delay(1, timeout.Token);
            }
        }

        public async Task StopAsync()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            await Processor.StopAsync(timeout.Token);
            Processor.ExecuteTask!.IsCompleted.ShouldBeTrue();
        }

        public async Task RunSomeMoreCyclesAsync()
        {
            var cycles = Connector.Streams + 3;
            await AdvanceUntilAsync(() => Connector.Streams >= cycles);
        }

        public async Task RunUntilStoppedAsync()
        {
            await Processor.StartAsync(_cts.Token);
            await AdvanceUntilAsync(() => Processor.ExecuteTask!.IsCompleted);
        }

        public async ValueTask DisposeAsync()
        {
            await _cts.CancelAsync();
            await Processor.StopAsync(CancellationToken.None);
            Processor.Dispose();
            await _provider.DisposeAsync();
            _cts.Dispose();
        }

        private ScriptedDispatcher ResolveDispatcher()
        {
            if (DispatcherResolutionFailures > 0)
            {
                DispatcherResolutionFailures--;
                throw new InvalidOperationException(SecretMessage);
            }

            return Dispatcher;
        }

        private async Task AdvanceUntilAsync(Func<bool> condition)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            while (!condition())
            {
                _time.Advance(TimeSpan.FromSeconds(1));
                await Task.Delay(1, timeout.Token);
            }
        }
    }

    /// <summary>
    /// A connector over a fixed list. With <c>reyields</c> it resumes from the saved position on each call;
    /// without it, an event is gone once it has been yielded (as with the SQL Server connector).
    /// </summary>
    private sealed class ListConnector(bool reyields, RecordingPositionStore positions, ChangeEvent[] events)
        : ICdcConnector
    {
        private int _next;
        private int _streams;

        public string ConnectorId => "test-connector";

        public bool AlwaysYieldError { get; set; }

        public bool ErrorBeforeSecondEvent { get; set; }

        public int Streams => Volatile.Read(ref _streams);

        public async IAsyncEnumerable<Either<EncinaError, ChangeEvent>> StreamChangesAsync(
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _streams);
            await Task.CompletedTask;

            if (AlwaysYieldError)
            {
                yield return Left(EncinaErrors.Create(FailureCode, SecretMessage));
                yield break;
            }

            var saved = reyields ? positions.Last : 0;
            for (var index = reyields ? 0 : _next; index < events.Length; index++)
            {
                if (((TestCdcPosition)events[index].Metadata.Position).Value <= saved)
                {
                    continue;
                }

                if (ErrorBeforeSecondEvent && index == 1)
                {
                    yield return Left(EncinaErrors.Create(FailureCode, SecretMessage));
                }

                _next = index + 1;
                yield return Right(events[index]);
            }
        }

        public Task<Either<EncinaError, CdcPosition>> GetCurrentPositionAsync(
            CancellationToken cancellationToken = default)
            => Task.FromResult(Right<EncinaError, CdcPosition>(new TestCdcPosition(0)));
    }

    private sealed class ScriptedDispatcher : ICdcDispatcher
    {
        private readonly ConcurrentQueue<string> _calls = new();

        public Func<ChangeEvent, int, Either<EncinaError, Unit>> Behavior { get; set; } = (_, _) => Right(unit);

        public ConcurrentQueue<string> Calls => _calls;

        public ValueTask<Either<EncinaError, Unit>> DispatchAsync(
            ChangeEvent changeEvent,
            CancellationToken cancellationToken = default)
        {
            _calls.Enqueue(changeEvent.TableName);
            var attempt = _calls.Count(c => c == changeEvent.TableName);
            return ValueTask.FromResult(Behavior(changeEvent, attempt));
        }
    }

    private sealed class RecordingPositionStore : ICdcPositionStore
    {
        private readonly ConcurrentQueue<long> _saved = new();

        public ConcurrentQueue<long> Saved => _saved;

        public long Last => _saved.LastOrDefault();

        public int Failures { get; set; }

        public bool Throws { get; set; }

        public Task<Either<EncinaError, Unit>> SavePositionAsync(
            string connectorId,
            CdcPosition position,
            CancellationToken cancellationToken = default)
        {
            if (Failures > 0)
            {
                Failures--;
                return Throws
                    ? throw new InvalidOperationException(SecretMessage)
                    : Task.FromResult(Fail());
            }

            _saved.Enqueue(((TestCdcPosition)position).Value);
            return Task.FromResult(Succeed());
        }

        public Task<Either<EncinaError, Option<CdcPosition>>> GetPositionAsync(
            string connectorId,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Right<EncinaError, Option<CdcPosition>>(None));

        public Task<Either<EncinaError, Unit>> DeletePositionAsync(
            string connectorId,
            CancellationToken cancellationToken = default)
            => Task.FromResult(Succeed());
    }

    private sealed class FailingFirstStore(ICdcDeadLetterStore inner, Harness harness) : ICdcDeadLetterStore
    {
        public Task<Either<EncinaError, Unit>> AddAsync(
            CdcDeadLetterEntry entry,
            CancellationToken cancellationToken = default)
        {
            if (harness.DeadLetterFailures > 0)
            {
                harness.DeadLetterFailures--;
                return harness.DeadLetterThrows
                    ? throw new InvalidOperationException(SecretMessage)
                    : Task.FromResult(Fail());
            }

            return inner.AddAsync(entry, cancellationToken);
        }

        public Task<Either<EncinaError, IReadOnlyList<CdcDeadLetterEntry>>> GetPendingAsync(
            int maxCount,
            CancellationToken cancellationToken = default)
            => inner.GetPendingAsync(maxCount, cancellationToken);

        public Task<Either<EncinaError, Unit>> ResolveAsync(
            Guid id,
            CdcDeadLetterResolution resolution,
            CancellationToken cancellationToken = default)
            => inner.ResolveAsync(id, resolution, cancellationToken);
    }

    #endregion
}
