#pragma warning disable CA2012 // NSubstitute mock setup for ValueTask-returning method

using Encina.Compliance.BreachNotification;
using Encina.Compliance.BreachNotification.Abstractions;
using Encina.Compliance.BreachNotification.Model;
using Encina.Compliance.BreachNotification.ReadModels;
using Encina.Diagnostics;
using Encina.UnitTests.Compliance;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.HostedServices.BreachNotificationHost;

/// <summary>
/// Runs <see cref="BreachDeadlineMonitorService"/> in a real generic host driven by a
/// <see cref="FakeTimeProvider"/>: cycles are triggered by advancing the clock and awaited through
/// the queries they make, never through sleeps. The waits are bounded by a safety timeout only.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Feature", "BreachNotification")]
public sealed class BreachDeadlineMonitorServiceHostTests : IDisposable
{
    private const string SentinelMessage = "SENTINEL-breach-host-message";
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);
    private static readonly TimeSpan SafetyTimeout = TimeSpan.FromSeconds(30);

    private readonly BoundSignalingTimeProvider _time = new(new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly IBreachNotificationService _breachService = Substitute.For<IBreachNotificationService>();
    private readonly IEncina _encina = Substitute.For<IEncina>();
    private readonly ComplianceLogCapture<BreachDeadlineMonitorService> _logger =
        new(entry => entry.Message.Contains("Cancelling an abandoned", StringComparison.Ordinal));
    private readonly EventLog _events = new();
    private readonly SemaphoreSlim _queries = new(0);

    private int _queryCount;

    public void Dispose()
    {
        _queries.Dispose();
        _events.Dispose();
    }

    private BreachReadModel Breach(double hoursRemaining) => new()
    {
        Id = Guid.NewGuid(),
        DeadlineUtc = _time.GetUtcNow().AddHours(hoursRemaining)
    };

    /// <summary>The first query returns the breaches, every later one returns none.</summary>
    private void SetupFirstCycle(params BreachReadModel[] breaches)
        => _breachService.GetApproachingDeadlineBreachesAsync(Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                var first = Interlocked.Increment(ref _queryCount) == 1;
                _queries.Release();
                IReadOnlyList<BreachReadModel> result = first ? breaches : [];
                return ValueTask.FromResult(Right<EncinaError, IReadOnlyList<BreachReadModel>>(result));
            });

    private IHost BuildHost(bool registerEncina = true)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<TimeProvider>(_time);
        builder.Services.AddSingleton(_events);
        builder.Services.AddSingleton<ILogger<BreachDeadlineMonitorService>>(_logger);
        builder.Services.AddSingleton(Options.Create(new BreachNotificationOptions
        {
            DeadlineCheckInterval = Interval,
            PublishNotifications = true
        }));
        builder.Services.AddScoped<ScopeProbe>();
        builder.Services.AddScoped(sp =>
        {
            sp.GetRequiredService<ScopeProbe>();
            return _breachService;
        });

        if (registerEncina)
        {
            builder.Services.AddScoped(sp =>
            {
                sp.GetRequiredService<ScopeProbe>();
                return _encina;
            });
        }

        builder.Services.AddHostedService<BreachDeadlineMonitorService>();
        return builder.Build();
    }

    private async Task WaitForQueriesAsync(int count)
    {
        for (var i = 0; i < count; i++)
        {
            (await _queries.WaitAsync(SafetyTimeout)).ShouldBeTrue("a monitoring cycle did not start in time");
        }
    }

    /// <summary>Starts the host, lets the first cycle run and then triggers a second one.</summary>
    private async Task RunTwoCyclesAsync(IHost host)
    {
        await host.StartAsync();
        await WaitForQueriesAsync(1);

        // The first cycle is over when its scope is disposed; advancing earlier would also expire the
        // time bound of a publish that is still in flight.
        await _events.WaitForAsync("scope-disposed", SafetyTimeout);
        _time.Advance(Interval);
        await WaitForQueriesAsync(1);
        await host.StopAsync();
    }

    private void SetupPublish(Func<DeadlineWarningNotification, ValueTask<Either<EncinaError, Unit>>> publish)
        => _encina.Publish(Arg.Any<DeadlineWarningNotification>(), Arg.Any<CancellationToken>())
            .Returns(call => publish(call.Arg<DeadlineWarningNotification>()));

    private static ValueTask<Either<EncinaError, Unit>> Ok() => ValueTask.FromResult(Right<EncinaError, Unit>(Unit.Default));

    [Fact]
    public async Task Cycle_QueryThrows_DoesNotStopHostAndNextCycleRuns()
    {
        var calls = 0;
        _breachService.GetApproachingDeadlineBreachesAsync(Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, IReadOnlyList<BreachReadModel>>>>(_ =>
            {
                var call = Interlocked.Increment(ref calls);
                _queries.Release();
                if (call == 1)
                {
                    throw new InvalidOperationException(SentinelMessage);
                }

                return ValueTask.FromResult(
                    Right<EncinaError, IReadOnlyList<BreachReadModel>>(System.Array.Empty<BreachReadModel>()));
            });

        using var host = BuildHost();
        await RunTwoCyclesAsync(host);

        calls.ShouldBe(2);
        _logger.Entries.Count(e => e.Level == LogLevel.Error && e.Exception is not null).ShouldBe(1);
        _logger.Entries.ShouldAllBe(e => !e.Message.Contains(SentinelMessage));
    }

    [Fact]
    public async Task StopAsync_WhileWaitingForNextTick_DoesNotThrow()
    {
        SetupFirstCycle();

        using var host = BuildHost();
        await host.StartAsync();
        await WaitForQueriesAsync(1);

        await Should.NotThrowAsync(() => host.StopAsync());
    }

    [Fact]
    public async Task Cycle_WarningIsPublishedBeforeTheScopeIsDisposed()
    {
        SetupFirstCycle(Breach(5));
        var publishStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        SetupPublish(async _ =>
        {
            publishStarted.TrySetResult();
            await release.Task;
            _events.Add("publish-completed");
            return Right<EncinaError, Unit>(Unit.Default);
        });

        using var host = BuildHost();
        await host.StartAsync();
        await publishStarted.Task.WaitAsync(SafetyTimeout);

        // Wait until the monitor either waits for the publish (it armed the bound) or has already disposed the
        // scope, so the check below does not race with the monitoring thread.
        await await Task.WhenAny(_time.BoundArmed, _events.ScopeDisposed).WaitAsync(SafetyTimeout);

        // The publish is still running: the scope it was resolved from must still be alive.
        _events.Snapshot().ShouldNotContain("scope-disposed");

        release.SetResult();
        await _events.WaitForAsync("scope-disposed", SafetyTimeout);
        await host.StopAsync();

        string.Join(",", _events.Snapshot()).ShouldBe("publish-completed,scope-disposed");
    }

    [Fact]
    public async Task Cycle_PublishReturnsLeft_LogsCodeAndBreachIdWithoutMessage()
    {
        var breach = Breach(5);
        SetupFirstCycle(breach);
        SetupPublish(_ => ValueTask.FromResult(
            Left<EncinaError, Unit>(EncinaErrors.Create("breach.publish_failed", SentinelMessage))));

        using var host = BuildHost();
        await RunTwoCyclesAsync(host);

        var failure = _logger.Entries.Single(e => e.Message.Contains("breach.publish_failed"));
        failure.Level.ShouldBe(LogLevel.Warning);
        failure.Message.ShouldContain(breach.Id.ToString());
        _logger.Entries.ShouldAllBe(e => !e.Message.Contains(SentinelMessage));
    }

    [Fact]
    public async Task Cycle_PublishThrowsForOneBreach_StillPublishesTheNextOne()
    {
        var failing = Breach(5);
        var next = Breach(10);
        SetupFirstCycle(failing, next);
        var published = new List<string>();
        SetupPublish(notification =>
        {
            if (notification.BreachId == failing.Id.ToString())
            {
                throw new InvalidOperationException(SentinelMessage);
            }

            lock (published)
            {
                published.Add(notification.BreachId);
            }

            return Ok();
        });

        using var host = BuildHost();
        await RunTwoCyclesAsync(host);

        published.ShouldBe([next.Id.ToString()]);
        var failure = _logger.Entries.Single(e => e.Exception is not null);
        failure.Message.ShouldContain(failing.Id.ToString());
        failure.Exception.ShouldBeOfType<RedactedException>();
        failure.Exception!.Message.ShouldNotContain(SentinelMessage);
    }

    [Fact]
    public async Task Cycle_NoEncinaRegistered_LogsOneWarningPerCycle()
    {
        var breaches = new[] { Breach(5), Breach(10) };
        _breachService.GetApproachingDeadlineBreachesAsync(Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                _queries.Release();
                return ValueTask.FromResult(
                    Right<EncinaError, IReadOnlyList<BreachReadModel>>(breaches));
            });

        using var host = BuildHost(registerEncina: false);
        await RunTwoCyclesAsync(host);

        // Two cycles with two breaches each: one warning per cycle, not per breach.
        _logger.Entries.Count(e => e.Level == LogLevel.Warning && e.Message.Contains("IEncina")).ShouldBe(2);
    }

    [Fact]
    public async Task StopAsync_WhilePublishing_DoesNotLogAFailure()
    {
        SetupFirstCycle(Breach(5));
        var publishStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _encina.Publish(Arg.Any<DeadlineWarningNotification>(), Arg.Any<CancellationToken>())
            .Returns(call => WaitUntilCancelledAsync(publishStarted, call.Arg<CancellationToken>()));

        using var host = BuildHost();
        await host.StartAsync();
        await publishStarted.Task.WaitAsync(SafetyTimeout);

        await Should.NotThrowAsync(() => host.StopAsync());

        _logger.Entries.ShouldNotContain(e => e.Exception != null || e.Message.Contains("Failed to publish"));
        _logger.Entries.ShouldContain(e => e.Level == LogLevel.Information && e.Message.Contains("cancelled"));
    }

    [Fact]
    public async Task Cycle_PublishNeverCompletesAndIgnoresItsToken_TimesOutAndGoesOn()
    {
        var hanging = Breach(5);
        var next = Breach(10);
        SetupFirstCycle(hanging, next);
        var hangingStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var nextPublished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var never = new TaskCompletionSource<Either<EncinaError, Unit>>(TaskCreationOptions.RunContinuationsAsynchronously);
        SetupPublish(notification =>
        {
            if (notification.BreachId == hanging.Id.ToString())
            {
                hangingStarted.TrySetResult();
                return new ValueTask<Either<EncinaError, Unit>>(never.Task);
            }

            nextPublished.TrySetResult();
            return Ok();
        });

        using var host = BuildHost();
        await host.StartAsync();
        await WaitForQueriesAsync(1);
        await hangingStarted.Task.WaitAsync(SafetyTimeout);
        await _time.BoundArmed.WaitAsync(SafetyTimeout);

        _time.Advance(TimeSpan.FromSeconds(31));
        await nextPublished.Task.WaitAsync(SafetyTimeout);

        // The next cycle still runs: the hung handler did not stop the loop. Advance only once this cycle is
        // over, or the bound of a publish still in flight would expire too.
        await _events.WaitForAsync("scope-disposed", SafetyTimeout);
        _time.Advance(Interval);
        await WaitForQueriesAsync(1);
        await host.StopAsync();

        var timeout = _logger.Entries.Single(e => e.Message.Contains("timed out"));
        timeout.Level.ShouldBe(LogLevel.Warning);
        timeout.Message.ShouldContain(hanging.Id.ToString());

        never.SetException(new InvalidOperationException(SentinelMessage));
    }

    [Fact]
    public async Task Cycle_LeftReportedBecauseOfShutdown_LogsNoFailureAndStops()
    {
        var first = Breach(5);
        var second = Breach(10);
        SetupFirstCycle(first, second);
        var firstStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var published = new List<string>();
        var stopSeen = false;
        _encina.Publish(Arg.Any<DeadlineWarningNotification>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                lock (published)
                {
                    published.Add(call.Arg<DeadlineWarningNotification>().BreachId);
                }

                firstStarted.TrySetResult();

                // Like the real dispatcher: on shutdown it returns a Left instead of throwing. It blocks until
                // its token is cancelled, so the call is already complete when the service starts to wait.
                stopSeen = call.Arg<CancellationToken>().WaitHandle.WaitOne(SafetyTimeout);
                return ValueTask.FromResult(Left<EncinaError, Unit>(
                    EncinaErrors.Create(EncinaErrorCodes.NotificationCancelled, SentinelMessage)));
            });

        using var host = BuildHost();
        await host.StartAsync();
        await firstStarted.Task.WaitAsync(SafetyTimeout);
        await host.StopAsync();

        stopSeen.ShouldBeTrue("the handler did not see the stop");
        published.ShouldBe([first.Id.ToString()]);
        _logger.Entries.ShouldNotContain(e => e.Message.Contains("Failed to publish"));
        _logger.Entries.ShouldAllBe(e => !e.Message.Contains(SentinelMessage));
    }

    [Fact]
    public async Task Cycle_UnrelatedCancellationException_IsAFailureAndTheNextBreachIsPublished()
    {
        var failing = Breach(5);
        var next = Breach(10);
        SetupFirstCycle(failing, next);
        var published = new List<string>();
        SetupPublish(notification =>
        {
            if (notification.BreachId == failing.Id.ToString())
            {
                throw new OperationCanceledException(SentinelMessage);
            }

            lock (published)
            {
                published.Add(notification.BreachId);
            }

            return Ok();
        });

        using var host = BuildHost();
        await RunTwoCyclesAsync(host);

        published.ShouldBe([next.Id.ToString()]);
        var failure = _logger.Entries.Single(e => e.Exception != null);
        failure.Level.ShouldBe(LogLevel.Warning);
        failure.Message.ShouldContain(failing.Id.ToString());
        _logger.Entries.ShouldNotContain(e => e.Message.Contains("cancelled"));
    }

    /// <summary>The first publish registers <paramref name="onCancelled"/> on its token and never completes; later ones succeed.</summary>
    private Task SetupHangingFirstPublish(Action onCancelled)
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var never = new TaskCompletionSource<Either<EncinaError, Unit>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        _encina.Publish(Arg.Any<DeadlineWarningNotification>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                if (Interlocked.Increment(ref calls) > 1)
                {
                    return Ok();
                }

                call.Arg<CancellationToken>().Register(onCancelled);
                started.TrySetResult();
                return new ValueTask<Either<EncinaError, Unit>>(never.Task);
            });
        return started.Task;
    }

    /// <summary>Passes the bound of the hanging publish and then runs one more cycle.</summary>
    private async Task TimeOutThenRunNextCycleAsync(IHost host, Task hangingStarted)
    {
        await host.StartAsync();
        await hangingStarted.WaitAsync(SafetyTimeout);
        await _time.BoundArmed.WaitAsync(SafetyTimeout);
        Should.NotThrow(() => _time.Advance(TimeSpan.FromSeconds(31)));
        await WaitForQueriesAsync(1);
        await _events.WaitForAsync("scope-disposed", SafetyTimeout);
        _time.Advance(Interval);
        await WaitForQueriesAsync(1);
    }

    [Fact]
    public async Task Cycle_CancellationCallbackThrowsAfterTheTimeout_IsLoggedAndTheHostKeepsRunning()
    {
        var breach = Breach(5);
        SetupFirstCycle(breach);
        var hangingStarted = SetupHangingFirstPublish(() => throw new InvalidOperationException(SentinelMessage));

        using var host = BuildHost();
        await TimeOutThenRunNextCycleAsync(host, hangingStarted);
        await _logger.Signaled.WaitAsync(SafetyTimeout);
        await host.StopAsync();

        var failure = _logger.Entries.Single(e => e.Exception is not null);
        failure.Message.ShouldContain(breach.Id.ToString());
        failure.Exception.ShouldBeOfType<RedactedException>();
        failure.Exception!.ToString().ShouldNotContain(SentinelMessage);
    }

    [Fact]
    public async Task Cycle_CancellationCallbackBlocksAfterTheTimeout_DoesNotHoldTheNextCycles()
    {
        SetupFirstCycle(Breach(5));
        using var release = new ManualResetEventSlim();
        var callbackReturned = false;
        var callbackEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var hangingStarted = SetupHangingFirstPublish(() =>
        {
            callbackEntered.TrySetResult();
            release.Wait(SafetyTimeout);
            Volatile.Write(ref callbackReturned, true);
        });

        using var host = BuildHost();
        await TimeOutThenRunNextCycleAsync(host, hangingStarted);
        await host.StopAsync();
        await callbackEntered.Task.WaitAsync(SafetyTimeout);

        // Both cycles and the stop ran while the callback was still blocked: nothing of the monitor waited for it
        Volatile.Read(ref callbackReturned).ShouldBeFalse();
        release.Set();
    }

    [Fact]
    public async Task StopAsync_CancellationCallbackThrowsDuringAPublish_DoesNotThrowAndLogsTheFailure()
    {
        SetupFirstCycle(Breach(5));
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _encina.Publish(Arg.Any<DeadlineWarningNotification>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var token = call.Arg<CancellationToken>();
                token.Register(() => throw new InvalidOperationException(SentinelMessage));
                started.TrySetResult();

                // Blocks before returning, so no wait of the monitor is registered when the host stops
                token.WaitHandle.WaitOne(SafetyTimeout).ShouldBeTrue("the stop did not reach the token");
                return Ok();
            });

        using var host = BuildHost();
        await host.StartAsync();
        await started.Task.WaitAsync(SafetyTimeout);

        await Should.NotThrowAsync(() => host.StopAsync());
        await _logger.Signaled.WaitAsync(SafetyTimeout);

        var failure = _logger.Entries.Single(e => e.Exception is not null);
        failure.Exception.ShouldBeOfType<RedactedException>();
        failure.Exception!.ToString().ShouldNotContain(SentinelMessage);
        _logger.Entries.ShouldNotContain(e => e.Message.Contains("Failed to publish"));
    }

    [Fact]
    public async Task WaitWithinBound_HandlerAnsweredAfterTheBound_IsTimedOutAndKeepsTheLeftCode()
    {
        var call = Task.FromResult(Left<EncinaError, Unit>(EncinaErrors.Create("breach.answered_late", SentinelMessage)));

        // A zero bound is already reached, and the call has already completed
        var publish = await BreachDeadlineMonitorService.WaitWithinBoundAsync(call, TimeSpan.Zero, _time, CancellationToken.None);

        publish.TimedOut.ShouldBeTrue();
        publish.ErrorCode.ShouldBe("breach.answered_late");
    }

    [Fact]
    public async Task WaitWithinBound_RightAnsweredAtTheBound_IsNotReportedAsAbandoned()
    {
        var call = Task.FromResult(Right<EncinaError, Unit>(Unit.Default));

        // A zero bound is already reached, and the warning was delivered
        var publish = await BreachDeadlineMonitorService.WaitWithinBoundAsync(call, TimeSpan.Zero, _time, CancellationToken.None);

        publish.TimedOut.ShouldBeFalse();
        publish.ErrorCode.ShouldBeNull();
    }

    [Fact]
    public async Task Cycle_PublishAbandonedAtTheBound_NextPublishDoesNotRunOnTheTimerThread()
    {
        SetupFirstCycle(Breach(5), Breach(10));
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var never = new TaskCompletionSource<Either<EncinaError, Unit>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var nextPublishThread = 0;
        var abandonedToken = CancellationToken.None;
        _encina.Publish(Arg.Any<DeadlineWarningNotification>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                if (Interlocked.Increment(ref calls) > 1)
                {
                    nextPublishThread = Environment.CurrentManagedThreadId;
                    return Ok();
                }

                abandonedToken = call.Arg<CancellationToken>();
                started.TrySetResult();
                return new ValueTask<Either<EncinaError, Unit>>(never.Task);
            });

        using var host = BuildHost();
        await host.StartAsync();
        await started.Task.WaitAsync(SafetyTimeout);
        await _time.BoundArmed.WaitAsync(SafetyTimeout);

        // A dedicated thread is never a pool thread: a publish running on it ran inside the timer callback
        var timerThread = new Thread(() => _time.Advance(TimeSpan.FromSeconds(31)));
        timerThread.Start();
        timerThread.Join(SafetyTimeout).ShouldBeTrue();
        await _events.WaitForAsync("scope-disposed", SafetyTimeout);
        await host.StopAsync();

        abandonedToken.IsCancellationRequested.ShouldBeTrue("the abandoned handler must be told through its token");
        nextPublishThread.ShouldNotBe(0);
        nextPublishThread.ShouldNotBe(timerThread.ManagedThreadId);
    }

    /// <summary>
    /// Signals when the monitor armed the timer of a publish bound, so a test never advances the clock before
    /// that timer exists.
    /// </summary>
    private sealed class BoundSignalingTimeProvider(DateTimeOffset start) : FakeTimeProvider(start)
    {
        private readonly TaskCompletionSource _boundArmed = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task BoundArmed => _boundArmed.Task;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = base.CreateTimer(callback, state, dueTime, period);
            if (dueTime == TimeSpan.FromSeconds(30))
            {
                _boundArmed.TrySetResult();
            }

            return timer;
        }
    }

    private static async ValueTask<Either<EncinaError, Unit>> WaitUntilCancelledAsync(
        TaskCompletionSource started,
        CancellationToken cancellationToken)
    {
        started.TrySetResult();
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        return Right<EncinaError, Unit>(Unit.Default);
    }

    /// <summary>Ordered record of what happened, shared between the test and the scope probe.</summary>
    private sealed class EventLog : IDisposable
    {
        private readonly object _gate = new();
        private readonly List<string> _items = [];
        private readonly SemaphoreSlim _added = new(0);

        private readonly TaskCompletionSource _scopeDisposed = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Completes when the first scope was disposed.</summary>
        public Task ScopeDisposed => _scopeDisposed.Task;

        public void Dispose() => _added.Dispose();

        public void Add(string item)
        {
            lock (_gate)
            {
                _items.Add(item);
            }

            if (item == "scope-disposed")
            {
                _scopeDisposed.TrySetResult();
            }

            _added.Release();
        }

        public IReadOnlyList<string> Snapshot()
        {
            lock (_gate)
            {
                return [.. _items];
            }
        }

        public async Task WaitForAsync(string item, TimeSpan timeout)
        {
            using var cts = new CancellationTokenSource(timeout);
            while (!Snapshot().Contains(item))
            {
                await _added.WaitAsync(cts.Token);
            }
        }
    }

    /// <summary>A scoped dependency that records when its scope is disposed.</summary>
    private sealed class ScopeProbe(EventLog events) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            events.Add("scope-disposed");
            return ValueTask.CompletedTask;
        }
    }
}
