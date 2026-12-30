using Encina.Messaging.RoutingSlip;

using LanguageExt;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.Messaging.RoutingSlip;

/// <summary>
/// How <see cref="RoutingSlipRunner"/> tells apart a caller cancellation, a step's own cancellation (#3307) and the
/// expiry of the routing slip timeout (#3305).
/// </summary>
public sealed class RoutingSlipRunnerCancellationAndTimeoutTests
{
    private static readonly TimeSpan Bound = TimeSpan.FromMinutes(5);

    private sealed record TestData
    {
        public int Value { get; init; }
    }

    private readonly FakeTimeProvider _time = new();
    private readonly List<string> _compensated = [];

    #region Cancellation (#3307)

    [Fact]
    public async Task RunAsync_StepThrowsTaskCanceledWithALiveToken_ReturnsHandlerFailedAndCompensates()
    {
        var definition = Slip((_, _) => throw new TaskCanceledException("an HTTP call of the step timed out"));
        using var cts = new CancellationTokenSource();

        var result = await NewRunner().RunAsync(definition, new TestData(), cts.Token);

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.HandlerFailed);
        _compensated.ShouldBe(["Step1"]);
    }

    [Fact]
    public async Task RunAsync_CallerCancelsAndTheTimeoutExpires_ReportsTheCallerCancellation()
    {
        using var cts = new CancellationTokenSource();
        var definition = Slip((_, ct) =>
        {
            cts.Cancel();
            _time.Advance(Bound);
            ct.ThrowIfCancellationRequested();
            return Succeed();
        });

        var result = await NewRunner().RunAsync(definition, new TestData(), cts.Token);

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.HandlerCancelled);
    }

    [Fact]
    public async Task RunAsync_CallerCancelsAndTheBoundElapsesWhileTheLastStepIgnoresItsToken_ReturnsHandlerCancelled()
    {
        using var cts = new CancellationTokenSource();
        var definition = Slip((_, _) =>
        {
            cts.Cancel();
            _time.Advance(Bound);
            return Succeed();
        });

        var result = await NewRunner().RunAsync(definition, new TestData(), cts.Token);

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.HandlerCancelled);
        _compensated.ShouldBe(["Step1"]);
    }

    [Fact]
    public async Task RunAsync_CallerCancelsAndTheBoundElapsesBeforeTheCompletionHandler_DoesNotStartIt()
    {
        using var cts = new CancellationTokenSource();
        var handlerRan = false;
        var definition = RoutingSlipBuilder.Create<TestData>("Slip")
            .Step("Step1")
                .Execute((_, _, _) =>
                {
                    cts.Cancel();
                    _time.Advance(Bound);
                    return Succeed();
                })
                .Compensate((_, _, ct) => Undo("Step1", ct))
            .OnCompletion((_, _, _) =>
            {
                handlerRan = true;
                return Task.CompletedTask;
            })
            .WithTimeout(Bound)
            .Build();

        var result = await NewRunner().RunAsync(definition, new TestData(), cts.Token);

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.HandlerCancelled);
        handlerRan.ShouldBeFalse();
        _compensated.ShouldBe(["Step1"]);
    }

    /// <summary>Pins the current behaviour: the error a step answers with wins over a caller cancellation.</summary>
    [Fact]
    public async Task RunAsync_CallerCancelsAndTheStepReturnsALeft_ReturnsTheStepError()
    {
        using var cts = new CancellationTokenSource();
        var definition = Slip((_, _) =>
        {
            cts.Cancel();
            return Fail();
        });

        var result = await NewRunner().RunAsync(definition, new TestData(), cts.Token);

        CodeOf(result).ShouldBe("STEP_FAILED");
        _compensated.ShouldBe(["Step1"]);
    }

    #endregion

    #region Timeout (#3305)

    [Fact]
    public async Task RunAsync_ACallbackOnTheTokenThrowsAtTheBound_DoesNotEscapeTheTimerAndIsLogged()
    {
        var release = new TaskCompletionSource<Either<EncinaError, TestData>>();
        var definition = Slip((_, ct) =>
        {
            ct.Register(() => throw new InvalidOperationException("secret callback message"));
            return new ValueTask<Either<EncinaError, TestData>>(release.Task);
        });
        var logger = new FakeLogger<RoutingSlipRunner>();

        var run = NewRunner(logger: logger).RunAsync(definition, new TestData()).AsTask();
        Should.NotThrow(() => _time.Advance(Bound));
        release.SetResult(Right<EncinaError, TestData>(new TestData()));

        CodeOf(await run).ShouldBe(RoutingSlipErrorCodes.Timeout);
        var records = logger.Collector.GetSnapshot();
        records.ShouldContain(r => r.Id.Id == 11732 && r.Exception != null);
        records.ShouldAllBe(r => !r.Message.Contains("secret")
            && (r.Exception == null || !r.Exception.ToString().Contains("secret")));
    }

    [Fact]
    public async Task RunAsync_TimerFiringAfterTheRunEnded_DoesNotThrow()
    {
        var time = new CapturingTimeProvider();
        var accessor = Substitute.For<IRequestContextAccessor>();
        var runner = new RoutingSlipRunner(accessor, new RoutingSlipOptions(), NullLogger<RoutingSlipRunner>.Instance, time);

        var result = await runner.RunAsync(Slip((_, _) => Succeed()), new TestData());

        result.IsRight.ShouldBeTrue();
        Should.NotThrow(() => time.Fire());
    }

    [Fact]
    public async Task RunAsync_StepOutlivesTheSlipTimeout_CancelsItCompensatesAndReturnsTimeout()
    {
        var stepToken = CancellationToken.None;
        var definition = Slip(async (_, ct) =>
        {
            stepToken = ct;
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            return await Succeed();
        });
        var logger = new FakeLogger<RoutingSlipRunner>();

        var run = NewRunner(logger: logger).RunAsync(definition, new TestData()).AsTask();
        _time.Advance(Bound);
        stepToken.IsCancellationRequested.ShouldBeTrue();
        var result = await run;

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.Timeout);
        result.LeftAsEnumerable().First().GetCategory().ShouldBe(ErrorCategory.Timeout);
        _compensated.ShouldBe(["Step1"]);
        logger.Collector.GetSnapshot().Select(r => r.Id.Id).ShouldContain(11731);
    }

    [Fact]
    public async Task RunAsync_WithoutASlipTimeout_AppliesTheDefaultTimeout()
    {
        var stepToken = CancellationToken.None;
        var definition = Slip(
            async (_, ct) =>
            {
                stepToken = ct;
                await Task.Delay(Timeout.InfiniteTimeSpan, ct);
                return await Succeed();
            },
            slipTimeout: null);

        var run = NewRunner(new RoutingSlipOptions { DefaultTimeout = Bound }).RunAsync(definition, new TestData()).AsTask();
        _time.Advance(Bound);
        stepToken.IsCancellationRequested.ShouldBeTrue();

        CodeOf(await run).ShouldBe(RoutingSlipErrorCodes.Timeout);
    }

    [Fact]
    public async Task RunAsync_SlipTimeoutLongerThanTheDefault_TakesPrecedence()
    {
        var definition = Slip((_, ct) =>
        {
            _time.Advance(Bound - TimeSpan.FromSeconds(1));
            ct.ThrowIfCancellationRequested();
            return Succeed();
        });

        var result = await NewRunner(new RoutingSlipOptions { DefaultTimeout = TimeSpan.FromSeconds(1) })
            .RunAsync(definition, new TestData());

        result.IsRight.ShouldBeTrue();
        _compensated.ShouldBeEmpty();
    }

    [Fact]
    public async Task RunAsync_StepFailsWithAnErrorAfterTheTimeout_ReturnsTimeout()
    {
        var definition = Slip((_, _) =>
        {
            _time.Advance(Bound);
            return ValueTask.FromResult(Left<EncinaError, TestData>(EncinaErrors.Create("STEP_FAILED", "Step 2 failed")));
        });

        var result = await NewRunner().RunAsync(definition, new TestData());

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.Timeout);
        _compensated.ShouldBe(["Step1"]);
    }

    [Fact]
    public async Task RunAsync_StepThrowsAnotherExceptionAfterTheTimeout_ReturnsTimeoutAndLogsTheException()
    {
        var definition = Slip((_, _) =>
        {
            _time.Advance(Bound);
            throw new InvalidOperationException("secret");
        });
        var logger = new FakeLogger<RoutingSlipRunner>();

        var result = await NewRunner(logger: logger).RunAsync(definition, new TestData());

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.Timeout);
        var records = logger.Collector.GetSnapshot();
        records.Select(r => r.Id.Id).ShouldContain(11628);
        records.ShouldAllBe(r => r.Exception == null || !r.Exception.ToString().Contains("secret"));
    }

    [Fact]
    public async Task RunAsync_StepIgnoresItsTokenPastTheTimeout_DoesNotStartTheNextStep()
    {
        var thirdStepRan = false;
        var definition = RoutingSlipBuilder.Create<TestData>("Slip")
            .Step("Step1")
                .Execute((_, _, _) =>
                {
                    _time.Advance(Bound);
                    return Succeed();
                })
                .Compensate((_, _, ct) => Undo("Step1", ct))
            .Step("Step2")
                .Execute((_, _, _) =>
                {
                    thirdStepRan = true;
                    return Succeed();
                })
            .WithTimeout(Bound)
            .Build();

        var result = await NewRunner().RunAsync(definition, new TestData());

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.Timeout);
        thirdStepRan.ShouldBeFalse();
        _compensated.ShouldBe(["Step1"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RunAsync_TimeoutAroundTheCompletionHandler_ReturnsTimeoutAndCompensates(bool expiresInTheHandler)
    {
        var handlerRan = false;
        var definition = RoutingSlipBuilder.Create<TestData>("Slip")
            .Step("Step1")
                .Execute((_, _, _) =>
                {
                    if (!expiresInTheHandler)
                    {
                        _time.Advance(Bound);
                    }

                    return Succeed();
                })
                .Compensate((_, _, ct) => Undo("Step1", ct))
            .OnCompletion((_, _, ct) =>
            {
                handlerRan = true;
                _time.Advance(Bound);
                ct.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            })
            .WithTimeout(Bound)
            .Build();

        var result = await NewRunner().RunAsync(definition, new TestData());

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.Timeout);
        handlerRan.ShouldBe(expiresInTheHandler);
        _compensated.ShouldBe(["Step1"]);
    }

    [Fact]
    public async Task RunAsync_LastStepIgnoresItsTokenAndFinishesLate_ReturnsTimeoutAndCompensates()
    {
        var definition = Slip((_, _) =>
        {
            _time.Advance(Bound);
            return Succeed();
        });

        var result = await NewRunner().RunAsync(definition, new TestData());

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.Timeout);
        _compensated.ShouldBe(["Step1"]);
    }

    [Fact]
    public async Task RunAsync_CompletionHandlerIgnoresItsTokenAndFinishesLate_ReturnsTimeout()
    {
        var definition = RoutingSlipBuilder.Create<TestData>("Slip")
            .Step("Step1")
                .Execute((_, _, _) => Succeed())
                .Compensate((_, _, ct) => Undo("Step1", ct))
            .OnCompletion((_, _, _) =>
            {
                _time.Advance(Bound);
                return Task.CompletedTask;
            })
            .WithTimeout(Bound)
            .Build();

        var result = await NewRunner().RunAsync(definition, new TestData());

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.Timeout);
        _compensated.ShouldBe(["Step1"]);
    }

    [Fact]
    public async Task RunAsync_CompensationFailsAfterTheTimeout_ReportsTimeoutAsTheTrigger()
    {
        var definition = RoutingSlipBuilder.Create<TestData>("Slip")
            .Step("Step1")
                .Execute((_, _, _) => Succeed())
                .Compensate((_, _, _) => throw new InvalidOperationException("undo failed"))
            .Step("Step2")
                .Execute((_, _, ct) =>
                {
                    _time.Advance(Bound);
                    ct.ThrowIfCancellationRequested();
                    return Succeed();
                })
            .WithTimeout(Bound)
            .Build();

        var result = await NewRunner().RunAsync(definition, new TestData());

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.CompensationFailed);
        result.LeftAsEnumerable().First().GetDetails()[RoutingSlipErrorDetails.TriggerCode]
            .ShouldBe(RoutingSlipErrorCodes.Timeout);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(4_294_967_295)]
    public void DefaultTimeout_OutOfRange_Throws(long milliseconds)
    {
        var options = new RoutingSlipOptions();

        Should.Throw<ArgumentOutOfRangeException>(() => options.DefaultTimeout = TimeSpan.FromMilliseconds(milliseconds));

        options.DefaultTimeout.ShouldBe(TimeSpan.FromMinutes(30));
    }

    [Fact]
    public void Timeouts_AtTheLargestTimerDelay_AreAccepted()
    {
        var largest = TimeSpan.FromMilliseconds(uint.MaxValue - 1);

        new RoutingSlipOptions { DefaultTimeout = largest }.DefaultTimeout.ShouldBe(largest);
        RoutingSlipBuilder.Create<TestData>("Slip").WithTimeout(largest).ShouldNotBeNull();
        Should.Throw<ArgumentOutOfRangeException>(
            () => RoutingSlipBuilder.Create<TestData>("Slip").WithTimeout(largest + TimeSpan.FromMilliseconds(1)));
    }

    #endregion

    #region The bound has passed but the expiry callback has not run yet (#5870)

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task RunAsync_LastStepFinishesAtOrPastTheBoundBeforeTheExpiryCallback_ReturnsTimeout(int secondsPast)
    {
        var time = new PendingTimerTimeProvider();
        var definition = Slip((_, _) =>
        {
            time.Advance(Bound + TimeSpan.FromSeconds(secondsPast));
            return Succeed();
        });

        var result = await NewRunner(timeProvider: time).RunAsync(definition, new TestData());

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.Timeout);
        _compensated.ShouldBe(["Step1"]);
    }

    /// <summary>Control: the same clock and step, with the expiry callback run before the step completes.</summary>
    [Fact]
    public async Task RunAsync_LastStepFinishesPastTheBoundAfterTheExpiryCallback_ReturnsTimeout()
    {
        var time = new PendingTimerTimeProvider();
        var definition = Slip((_, _) =>
        {
            time.Advance(Bound + TimeSpan.FromSeconds(1));
            time.FireTimer();
            return Succeed();
        });

        var result = await NewRunner(timeProvider: time).RunAsync(definition, new TestData());

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.Timeout);
        _compensated.ShouldBe(["Step1"]);
    }

    /// <summary>A timer may fire slightly before the timestamp reaches the timeout: the cancelled token alone ends the run.</summary>
    [Fact]
    public async Task RunAsync_TheExpiryCallbackRunsBeforeTheElapsedTimeReachesTheBound_ReturnsTimeout()
    {
        var time = new PendingTimerTimeProvider();
        var definition = Slip((_, _) =>
        {
            time.FireTimer();
            return Succeed();
        });

        var result = await NewRunner(timeProvider: time).RunAsync(definition, new TestData());

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.Timeout);
        _compensated.ShouldBe(["Step1"]);
    }

    [Fact]
    public async Task RunAsync_StepFinishesPastTheBoundBeforeTheExpiryCallback_DoesNotStartTheNextStep()
    {
        var time = new PendingTimerTimeProvider();
        var nextStepRan = false;
        var definition = RoutingSlipBuilder.Create<TestData>("Slip")
            .Step("Step1")
                .Execute((_, _, _) =>
                {
                    time.Advance(Bound);
                    return Succeed();
                })
                .Compensate((_, _, ct) => Undo("Step1", ct))
            .Step("Step2")
                .Execute((_, _, _) =>
                {
                    nextStepRan = true;
                    return Succeed();
                })
            .WithTimeout(Bound)
            .Build();

        var result = await NewRunner(timeProvider: time).RunAsync(definition, new TestData());

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.Timeout);
        nextStepRan.ShouldBeFalse();
        _compensated.ShouldBe(["Step1"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RunAsync_BoundElapsesAroundTheCompletionHandlerBeforeTheExpiryCallback_ReturnsTimeout(bool expiresInTheHandler)
    {
        var time = new PendingTimerTimeProvider();
        var handlerRan = false;
        var definition = RoutingSlipBuilder.Create<TestData>("Slip")
            .Step("Step1")
                .Execute((_, _, _) =>
                {
                    if (!expiresInTheHandler)
                    {
                        time.Advance(Bound);
                    }

                    return Succeed();
                })
                .Compensate((_, _, ct) => Undo("Step1", ct))
            .OnCompletion((_, _, _) =>
            {
                handlerRan = true;
                time.Advance(Bound);
                return Task.CompletedTask;
            })
            .WithTimeout(Bound)
            .Build();

        var result = await NewRunner(timeProvider: time).RunAsync(definition, new TestData());

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.Timeout);
        handlerRan.ShouldBe(expiresInTheHandler);
        _compensated.ShouldBe(["Step1"]);
    }

    [Fact]
    public async Task RunAsync_StepReturnsALateLeftBeforeTheExpiryCallback_ReturnsTimeout()
    {
        var time = new PendingTimerTimeProvider();
        var definition = Slip((_, _) =>
        {
            time.Advance(Bound);
            return Fail();
        });

        var result = await NewRunner(timeProvider: time).RunAsync(definition, new TestData());

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.Timeout);
        _compensated.ShouldBe(["Step1"]);
    }

    [Fact]
    public async Task RunAsync_StepThrowsLateBeforeTheExpiryCallback_ReturnsTimeout()
    {
        var time = new PendingTimerTimeProvider();
        var definition = Slip((_, _) =>
        {
            time.Advance(Bound);
            throw new InvalidOperationException("late failure");
        });

        var result = await NewRunner(timeProvider: time).RunAsync(definition, new TestData());

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.Timeout);
        _compensated.ShouldBe(["Step1"]);
    }

    [Fact]
    public async Task RunAsync_CallerCancelsAndTheBoundElapsesBeforeTheExpiryCallback_ReportsTheCallerCancellation()
    {
        var time = new PendingTimerTimeProvider();
        using var cts = new CancellationTokenSource();
        var definition = Slip((_, _) =>
        {
            cts.Cancel();
            time.Advance(Bound);
            return Succeed();
        });

        var result = await NewRunner(timeProvider: time).RunAsync(definition, new TestData(), cts.Token);

        CodeOf(result).ShouldBe(RoutingSlipErrorCodes.HandlerCancelled);
        _compensated.ShouldBe(["Step1"]);
    }

    #endregion

    /// <summary>
    /// The clock of a <see cref="FakeTimeProvider"/> whose timer callback runs only when the test says so,
    /// as a system timer whose callback still waits for a thread-pool thread.
    /// </summary>
    private sealed class PendingTimerTimeProvider : TimeProvider
    {
        private readonly FakeTimeProvider _clock = new();
        private TimerCallback? _callback;

        public override long TimestampFrequency => _clock.TimestampFrequency;

        public override DateTimeOffset GetUtcNow() => _clock.GetUtcNow();

        public override long GetTimestamp() => _clock.GetTimestamp();

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            _callback = callback;
            return Substitute.For<ITimer>();
        }

        public void Advance(TimeSpan delta) => _clock.Advance(delta);

        public void FireTimer() => _callback!(null);
    }

    /// <summary>A clock whose timer can fire after its owner disposed it, as a system timer already queued can.</summary>
    private sealed class CapturingTimeProvider : TimeProvider
    {
        private TimerCallback? _callback;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            _callback = callback;
            return Substitute.For<ITimer>();
        }

        public void Fire() => _callback!(null);
    }

    private static string CodeOf(Either<EncinaError, RoutingSlipResult<TestData>> result) =>
        result.LeftAsEnumerable().First().GetCode().IfNone(string.Empty);

    private static ValueTask<Either<EncinaError, TestData>> Succeed() =>
        ValueTask.FromResult(Right<EncinaError, TestData>(new TestData()));

    private static ValueTask<Either<EncinaError, TestData>> Fail() =>
        ValueTask.FromResult(Left<EncinaError, TestData>(EncinaErrors.Create("STEP_FAILED", "Step 2 failed")));

    private Task Undo(string step, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _compensated.Add(step);
        return Task.CompletedTask;
    }

    /// <summary>Step 1 succeeds and can be undone; step 2 runs <paramref name="second"/>.</summary>
    private BuiltRoutingSlipDefinition<TestData> Slip(
        Func<TestData, CancellationToken, ValueTask<Either<EncinaError, TestData>>> second) =>
        Slip(second, Bound);

    private BuiltRoutingSlipDefinition<TestData> Slip(
        Func<TestData, CancellationToken, ValueTask<Either<EncinaError, TestData>>> second,
        TimeSpan? slipTimeout)
    {
        var builder = RoutingSlipBuilder.Create<TestData>("Slip")
            .Step("Step1")
                .Execute((_, _, _) => Succeed())
                .Compensate((_, _, ct) => Undo("Step1", ct))
            .Step("Step2")
                .Execute((data, _, ct) => second(data, ct));

        return slipTimeout is { } timeout ? builder.WithTimeout(timeout).Build() : builder.Build();
    }

    private RoutingSlipRunner NewRunner(
        RoutingSlipOptions? options = null,
        ILogger<RoutingSlipRunner>? logger = null,
        TimeProvider? timeProvider = null)
    {
        var accessor = Substitute.For<IRequestContextAccessor>();
        accessor.RequestContext.Returns(Substitute.For<IRequestContext>());
        return new RoutingSlipRunner(
            accessor,
            options ?? new RoutingSlipOptions(),
            logger ?? NullLogger<RoutingSlipRunner>.Instance,
            timeProvider ?? _time);
    }
}
