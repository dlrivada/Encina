#pragma warning disable CA2012 // NSubstitute mock setup for ValueTask-returning method

using System.Diagnostics.Metrics;

using Encina.Compliance.CrossBorderTransfer;
using Encina.Compliance.CrossBorderTransfer.Abstractions;
using Encina.Compliance.CrossBorderTransfer.Diagnostics;
using Encina.Compliance.CrossBorderTransfer.Notifications;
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

namespace Encina.UnitTests.HostedServices.CrossBorderTransferHost;

/// <summary>
/// Runs <see cref="TransferExpirationMonitor"/> in a real generic host driven by a
/// <see cref="FakeTimeProvider"/>: cycles are triggered by advancing the clock and awaited through
/// the disposal of their scope, never through sleeps. The waits are bounded by a safety timeout only.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Feature", "CrossBorderTransfer")]
public sealed class TransferExpirationMonitorHostTests : IDisposable
{
    private const string SentinelMessage = "SENTINEL-crossborder-host-message";
    private const string CycleCounterName = "crossborder.expiration_monitor.cycles";
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);
    private static readonly TimeSpan SafetyTimeout = TimeSpan.FromSeconds(30);
    private static readonly AsyncLocal<object?> CurrentTest = new();

    private readonly BoundSignalingTimeProvider _time = new(new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly ITransferExpirationQueryService _query = Substitute.For<ITransferExpirationQueryService>();
    private readonly IEncina _encina = Substitute.For<IEncina>();
    private readonly ComplianceLogCapture<TransferExpirationMonitor> _logger =
        new(entry => entry.Message.Contains("Cancelling an abandoned", StringComparison.Ordinal));
    private readonly EventLog _events = new();
    private readonly SemaphoreSlim _cycleEnds = new(0);
    private readonly object _testToken = new();
    private readonly List<string> _outcomes = [];
    private readonly MeterListener _listener = new();

    private int _expiringQueries;
    private int _expiredQueries;

    public TransferExpirationMonitorHostTests()
    {
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Name == CycleCounterName)
            {
                listener.EnableMeasurementEvents(instrument);
            }
        };

        // The counter is process-wide: only measurements emitted from this test's execution context count.
        _listener.SetMeasurementEventCallback<long>((_, _, tags, _) =>
        {
            if (!ReferenceEquals(CurrentTest.Value, _testToken))
            {
                return;
            }

            foreach (var tag in tags)
            {
                if (tag.Key == CrossBorderTransferDiagnostics.TagOutcome)
                {
                    lock (_outcomes)
                    {
                        _outcomes.Add((string)tag.Value!);
                    }
                }
            }
        });
        _listener.Start();
    }

    public void Dispose()
    {
        _listener.Dispose();
        _cycleEnds.Dispose();
        _events.Dispose();
    }

    private IReadOnlyList<string> Outcomes
    {
        get
        {
            lock (_outcomes)
            {
                return [.. _outcomes];
            }
        }
    }

    private ExpiringTransferInfo Transfer(int days = 5) =>
        new(Guid.NewGuid(), "ES", "US", "personal-data", _time.GetUtcNow().AddDays(days));

    private static Either<EncinaError, IReadOnlyList<ExpiringTransferInfo>> Right(params ExpiringTransferInfo[] transfers)
        => Right<EncinaError, IReadOnlyList<ExpiringTransferInfo>>(transfers);

    private static Either<EncinaError, IReadOnlyList<ExpiringTransferInfo>> QueryLeft()
        => Left<EncinaError, IReadOnlyList<ExpiringTransferInfo>>(EncinaErrors.Create("cbt.query_failed", SentinelMessage));

    /// <summary>Every cycle answers the expiring query with <paramref name="expiring"/> and the expired one with <paramref name="expired"/>.</summary>
    private void SetupQueries(
        Func<Either<EncinaError, IReadOnlyList<ExpiringTransferInfo>>>? expiring = null,
        Func<Either<EncinaError, IReadOnlyList<ExpiringTransferInfo>>>? expired = null)
    {
        _query.GetExpiringTransfersAsync(Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                Interlocked.Increment(ref _expiringQueries);
                return ValueTask.FromResult((expiring ?? (() => Right()))());
            });
        _query.GetExpiredTransfersAsync(Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                Interlocked.Increment(ref _expiredQueries);
                return ValueTask.FromResult((expired ?? (() => Right()))());
            });
    }

    private IHost BuildHost(bool registerQuery = true, bool registerEncina = true, bool publish = true)
    {
        CurrentTest.Value = _testToken;

        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton(Options.Create(new CrossBorderTransferOptions
        {
            EnableExpirationMonitoring = true,
            ExpirationCheckInterval = Interval,
            PublishExpirationNotifications = publish
        }));

        if (registerQuery)
        {
            builder.Services.AddScoped(_ => _query);
        }

        if (registerEncina)
        {
            builder.Services.AddScoped(_ => _encina);
        }

        builder.Services.AddHostedService(sp => new TransferExpirationMonitor(
            new ProbeScopeFactory(sp.GetRequiredService<IServiceScopeFactory>(), _events, _cycleEnds),
            sp.GetRequiredService<IOptions<CrossBorderTransferOptions>>(),
            _time,
            _logger));
        return builder.Build();
    }

    private async Task WaitForCyclesAsync(int count)
    {
        for (var i = 0; i < count; i++)
        {
            (await _cycleEnds.WaitAsync(SafetyTimeout)).ShouldBeTrue("a monitoring cycle did not end in time");
        }
    }

    /// <summary>Starts the host, lets the first cycle run and then triggers further ones.</summary>
    private async Task RunCyclesAsync(IHost host, int cycles)
    {
        await host.StartAsync();
        await WaitForCyclesAsync(1);

        for (var i = 1; i < cycles; i++)
        {
            _time.Advance(Interval);
            await WaitForCyclesAsync(1);
        }

        await host.StopAsync();
    }

    private void SetupExpiringPublish(Func<TransferExpiringNotification, ValueTask<Either<EncinaError, Unit>>> publish)
        => _encina.Publish(Arg.Any<TransferExpiringNotification>(), Arg.Any<CancellationToken>())
            .Returns(call => publish(call.Arg<TransferExpiringNotification>()));

    private void SetupExpiredPublish(Func<TransferExpiredNotification, ValueTask<Either<EncinaError, Unit>>> publish)
        => _encina.Publish(Arg.Any<TransferExpiredNotification>(), Arg.Any<CancellationToken>())
            .Returns(call => publish(call.Arg<TransferExpiredNotification>()));

    private static ValueTask<Either<EncinaError, Unit>> Ok() => ValueTask.FromResult(Right<EncinaError, Unit>(Unit.Default));

    private bool Logged(string text) => _logger.Entries.Any(e => e.Message.Contains(text, StringComparison.Ordinal));

    [Fact]
    public async Task Cycle_QueryThrows_DoesNotStopHostAndNextCycleRuns()
    {
        var calls = 0;
        _query.GetExpiringTransfersAsync(Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, IReadOnlyList<ExpiringTransferInfo>>>>(_ =>
            {
                if (Interlocked.Increment(ref calls) == 1)
                {
                    throw new InvalidOperationException(SentinelMessage);
                }

                return ValueTask.FromResult(Right());
            });
        _query.GetExpiredTransfersAsync(Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(_ => ValueTask.FromResult(Right()));

        using var host = BuildHost();
        await RunCyclesAsync(host, 2);

        calls.ShouldBe(2);
        var failure = _logger.Entries.Single(e => e.Level == LogLevel.Error && e.Exception is not null);
        failure.Exception.ShouldBeOfType<RedactedException>();
        failure.Exception!.Message.ShouldNotContain(SentinelMessage);
        _logger.Entries.ShouldAllBe(e => !e.Message.Contains(SentinelMessage));
        Outcomes.ShouldBe(["failed", "completed"]);
    }

    [Fact]
    public async Task Cycle_ExpiringQueryThrows_StillRunsTheExpiredQueryAndFailsTheCycle()
    {
        var expired = Transfer(-1);
        _query.GetExpiringTransfersAsync(Arg.Any<DateTimeOffset>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, IReadOnlyList<ExpiringTransferInfo>>>>(
                _ => throw new InvalidOperationException(SentinelMessage));
        _query.GetExpiredTransfersAsync(Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(_ => ValueTask.FromResult(Right(expired)));
        var published = new List<Guid>();
        SetupExpiredPublish(notification =>
        {
            lock (published)
            {
                published.Add(notification.TransferId);
            }

            return Ok();
        });

        using var host = BuildHost();
        await RunCyclesAsync(host, 1);

        published.ShouldBe([expired.Id]);
        _logger.Entries.ShouldAllBe(e => !e.Message.Contains(SentinelMessage));
        var failure = _logger.Entries.Single(e => e.Exception is not null);
        failure.Exception.ShouldBeOfType<RedactedException>();
        failure.Exception!.Message.ShouldNotContain(SentinelMessage);
        Logged("cycle completed").ShouldBeFalse();
        Outcomes.ShouldBe(["failed"]);
    }

    [Fact]
    public async Task StopAsync_WhileWaitingForNextTick_DoesNotThrow()
    {
        SetupQueries();

        using var host = BuildHost();
        await host.StartAsync();
        await WaitForCyclesAsync(1);

        await Should.NotThrowAsync(() => host.StopAsync());
    }

    [Fact]
    public async Task Cycle_NotificationIsPublishedBeforeTheScopeIsDisposed()
    {
        SetupQueries(expiring: () => Right(Transfer()));
        var publishStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        SetupExpiringPublish(async _ =>
        {
            publishStarted.TrySetResult();
            await release.Task;
            _events.Add("publish-completed");
            return Right<EncinaError, Unit>(Unit.Default);
        });

        using var host = BuildHost();
        await host.StartAsync();
        await publishStarted.Task.WaitAsync(SafetyTimeout);

        // The publish is still running: the scope it was resolved from must still be alive.
        _events.Snapshot().ShouldNotContain("scope-disposed");

        release.SetResult();
        await _events.WaitForAsync("scope-disposed", SafetyTimeout);
        await host.StopAsync();

        string.Join(",", _events.Snapshot()).ShouldBe("publish-completed,scope-disposed");
    }

    [Fact]
    public async Task Cycle_PublishReturnsLeft_LogsCodeAndTransferIdWithoutMessageAndFailsTheCycle()
    {
        var failing = Transfer();
        var next = Transfer(10);
        SetupQueries(expiring: () => Right(failing, next));
        var published = new List<Guid>();
        SetupExpiringPublish(notification =>
        {
            if (notification.TransferId == failing.Id)
            {
                return ValueTask.FromResult(
                    Left<EncinaError, Unit>(EncinaErrors.Create("cbt.publish_failed", SentinelMessage)));
            }

            lock (published)
            {
                published.Add(notification.TransferId);
            }

            return Ok();
        });

        using var host = BuildHost();
        await RunCyclesAsync(host, 1);

        published.ShouldBe([next.Id]);
        var failure = _logger.Entries.Single(e => e.Message.Contains("cbt.publish_failed"));
        failure.Level.ShouldBe(LogLevel.Warning);
        failure.Message.ShouldContain(failing.Id.ToString());
        _logger.Entries.ShouldAllBe(e => !e.Message.Contains(SentinelMessage));
        Logged("cycle completed").ShouldBeFalse();
        Logged("cycle failed").ShouldBeTrue();
        Outcomes.ShouldBe(["failed"]);
    }

    [Fact]
    public async Task Cycle_PublishThrowsForOneTransfer_StillPublishesTheNextOneAndFailsTheCycle()
    {
        var failing = Transfer();
        var next = Transfer(10);
        SetupQueries(expiring: () => Right(failing, next));
        var published = new List<Guid>();
        SetupExpiringPublish(notification =>
        {
            if (notification.TransferId == failing.Id)
            {
                throw new InvalidOperationException(SentinelMessage);
            }

            lock (published)
            {
                published.Add(notification.TransferId);
            }

            return Ok();
        });

        using var host = BuildHost();
        await RunCyclesAsync(host, 1);

        published.ShouldBe([next.Id]);
        var failure = _logger.Entries.Single(e => e.Exception is not null);
        failure.Message.ShouldContain(failing.Id.ToString());
        failure.Exception.ShouldBeOfType<RedactedException>();
        failure.Exception!.Message.ShouldNotContain(SentinelMessage);
        Logged("cycle completed").ShouldBeFalse();
        Outcomes.ShouldBe(["failed"]);
    }

    /// <summary>The first publish registers <paramref name="onCancelled"/> on its token and never completes; later ones succeed.</summary>
    private Task SetupHangingFirstPublish(Action onCancelled)
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var never = new TaskCompletionSource<Either<EncinaError, Unit>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        _encina.Publish(Arg.Any<TransferExpiringNotification>(), Arg.Any<CancellationToken>())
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
        await WaitForCyclesAsync(1);
        _time.Advance(Interval);
        await WaitForCyclesAsync(1);
    }

    [Fact]
    public async Task Cycle_CancellationCallbackThrowsAfterTheTimeout_IsLoggedAndTheHostKeepsRunning()
    {
        SetupQueries(expiring: () => Right(Transfer()));
        var hangingStarted = SetupHangingFirstPublish(() => throw new InvalidOperationException(SentinelMessage));

        using var host = BuildHost();
        await TimeOutThenRunNextCycleAsync(host, hangingStarted);
        await _logger.Signaled.WaitAsync(SafetyTimeout);
        await host.StopAsync();

        var failure = _logger.Entries.Single(e => e.Exception is not null);
        failure.Exception.ShouldBeOfType<RedactedException>();
        failure.Exception!.ToString().ShouldNotContain(SentinelMessage);
        Outcomes.ShouldBe(["failed", "completed"]);
    }

    [Fact]
    public async Task Cycle_CancellationCallbackBlocksAfterTheTimeout_DoesNotHoldTheNextCycles()
    {
        SetupQueries(expiring: () => Right(Transfer()));
        using var release = new ManualResetEventSlim();
        var callbackReturned = false;
        var hangingStarted = SetupHangingFirstPublish(() =>
        {
            release.Wait(SafetyTimeout);
            Volatile.Write(ref callbackReturned, true);
        });

        using var host = BuildHost();
        await TimeOutThenRunNextCycleAsync(host, hangingStarted);

        await host.StopAsync();

        // Both cycles and the stop ran while the callback was still blocked: nothing of the monitor waited for it
        Volatile.Read(ref callbackReturned).ShouldBeFalse();
        release.Set();

        Outcomes.ShouldBe(["failed", "completed"]);
    }

    [Fact]
    public async Task StopAsync_CancellationCallbackThrowsDuringAPublish_DoesNotThrowAndLogsTheFailure()
    {
        SetupQueries(expiring: () => Right(Transfer()));
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _encina.Publish(Arg.Any<TransferExpiringNotification>(), Arg.Any<CancellationToken>())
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
        Logged("cancelled").ShouldBeTrue();
        Logged("cycle failed").ShouldBeFalse();
        Outcomes.ShouldBeEmpty();
    }

    [Fact]
    public async Task WaitWithinBound_HandlerAnsweredAfterTheBound_IsTimedOutAndKeepsTheLeftCode()
    {
        var call = Task.FromResult(Left<EncinaError, Unit>(EncinaErrors.Create("cbt.answered_late", SentinelMessage)));

        // A zero bound is already reached, and the call has already completed
        var publish = await TransferExpirationMonitor.WaitWithinBoundAsync(call, TimeSpan.Zero, _time, CancellationToken.None);

        publish.TimedOut.ShouldBeTrue();
        publish.ErrorCode.ShouldBe("cbt.answered_late");
    }

    [Fact]
    public async Task Cycle_PublishAbandonedAtTheBound_NextPublishDoesNotRunOnTheTimerThread()
    {
        SetupQueries(expiring: () => Right(Transfer(), Transfer(10)));
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var never = new TaskCompletionSource<Either<EncinaError, Unit>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var nextPublishThread = 0;
        SetupExpiringPublish(_ =>
        {
            if (Interlocked.Increment(ref calls) > 1)
            {
                nextPublishThread = Environment.CurrentManagedThreadId;
                return Ok();
            }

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
        await WaitForCyclesAsync(1);
        await host.StopAsync();

        nextPublishThread.ShouldNotBe(0);
        nextPublishThread.ShouldNotBe(timerThread.ManagedThreadId);
    }

    [Fact]
    public async Task Cycle_PublishThrowsItsOwnTimeoutException_IsLoggedAsAFailureNotAsTheBound()
    {
        SetupQueries(expiring: () => Right(Transfer()));
        SetupExpiringPublish(_ => throw new TimeoutException(SentinelMessage));

        using var host = BuildHost();
        await RunCyclesAsync(host, 1);

        var failure = _logger.Entries.Single(e => e.Exception is not null);
        failure.Exception.ShouldBeOfType<RedactedException>();
        failure.Exception!.Message.ShouldNotContain(SentinelMessage);
        Logged("did not complete within its time bound").ShouldBeFalse();
        Outcomes.ShouldBe(["failed"]);
    }

    [Fact]
    public async Task Cycle_ExpiredPublishReturnsLeft_FailsTheCycle()
    {
        SetupQueries(expired: () => Right(Transfer(-1)));
        SetupExpiredPublish(_ => ValueTask.FromResult(
            Left<EncinaError, Unit>(EncinaErrors.Create("cbt.expired_publish_failed", SentinelMessage))));

        using var host = BuildHost();
        await RunCyclesAsync(host, 1);

        Logged("cbt.expired_publish_failed").ShouldBeTrue();
        _logger.Entries.ShouldAllBe(e => !e.Message.Contains(SentinelMessage));
        Logged("cycle completed").ShouldBeFalse();
        Outcomes.ShouldBe(["failed"]);
    }

    [Fact]
    public async Task Cycle_ExpiringQueryReturnsLeft_FailsTheCycleAndStillRunsTheExpiredQuery()
    {
        var expired = Transfer(-1);
        SetupQueries(expiring: QueryLeft, expired: () => Right(expired));
        var published = new List<Guid>();
        SetupExpiredPublish(notification =>
        {
            lock (published)
            {
                published.Add(notification.TransferId);
            }

            return Ok();
        });

        using var host = BuildHost();
        await RunCyclesAsync(host, 1);

        _expiredQueries.ShouldBe(1);
        published.ShouldBe([expired.Id]);
        Logged("cbt.query_failed").ShouldBeTrue();
        _logger.Entries.ShouldAllBe(e => !e.Message.Contains(SentinelMessage));
        Logged("cycle completed").ShouldBeFalse();
        var summary = _logger.Entries.Single(e => e.Message.Contains("cycle failed"));
        summary.Level.ShouldBe(LogLevel.Error);
        summary.Message.ShouldContain("ExpiringCount=0");
        summary.Message.ShouldContain("ExpiredCount=1");
        summary.Message.ShouldContain("Failures=1");
        Outcomes.ShouldBe(["failed"]);
    }

    [Fact]
    public async Task Cycle_ExpiredQueryReturnsLeft_FailsTheCycle()
    {
        SetupQueries(expiring: () => Right(Transfer()), expired: QueryLeft);
        SetupExpiringPublish(_ => Ok());

        using var host = BuildHost();
        await RunCyclesAsync(host, 1);

        _expiringQueries.ShouldBe(1);
        Logged("cycle completed").ShouldBeFalse();
        Logged("cycle failed").ShouldBeTrue();
        Outcomes.ShouldBe(["failed"]);
    }

    [Fact]
    public async Task Cycle_EveryNotificationIsPublished_LogsCompletedWithCounts()
    {
        SetupQueries(expiring: () => Right(Transfer(), Transfer(2)), expired: () => Right(Transfer(-1)));
        SetupExpiringPublish(_ => Ok());
        SetupExpiredPublish(_ => Ok());

        using var host = BuildHost();
        await RunCyclesAsync(host, 1);

        var completed = _logger.Entries.Single(e => e.Message.Contains("cycle completed"));
        completed.Message.ShouldContain("ExpiringCount=2");
        completed.Message.ShouldContain("ExpiredCount=1");
        Logged("cycle failed").ShouldBeFalse();
        await _encina.Received(2).Publish(Arg.Any<TransferExpiringNotification>(), Arg.Any<CancellationToken>());
        await _encina.Received(1).Publish(Arg.Any<TransferExpiredNotification>(), Arg.Any<CancellationToken>());
        Outcomes.ShouldBe(["completed"]);
    }

    [Fact]
    public async Task Cycle_NoEncinaRegistered_LogsOneWarningAndFailsTheCycle()
    {
        SetupQueries(expiring: () => Right(Transfer(), Transfer(2)), expired: () => Right(Transfer(-1)));

        using var host = BuildHost(registerEncina: false);
        await RunCyclesAsync(host, 1);

        // Three transfers to notify: one warning for the cycle, not one per transfer.
        _logger.Entries.Count(e => e.Level == LogLevel.Warning && e.Message.Contains("IEncina")).ShouldBe(1);
        Logged("cycle completed").ShouldBeFalse();
        Outcomes.ShouldBe(["failed"]);
    }

    [Fact]
    public async Task Cycle_NoEncinaRegisteredAndNothingToNotify_Completes()
    {
        SetupQueries();

        using var host = BuildHost(registerEncina: false);
        await RunCyclesAsync(host, 1);

        Logged("IEncina").ShouldBeFalse();
        Logged("cycle completed").ShouldBeTrue();
        Outcomes.ShouldBe(["completed"]);
    }

    [Fact]
    public async Task Cycle_PublishingDisabledAndNoEncina_Completes()
    {
        SetupQueries(expiring: () => Right(Transfer()));

        using var host = BuildHost(registerEncina: false, publish: false);
        await RunCyclesAsync(host, 1);

        Logged("IEncina").ShouldBeFalse();
        Logged("cycle completed").ShouldBeTrue();
        Outcomes.ShouldBe(["completed"]);
    }

    [Fact]
    public async Task Cycle_QueryServiceNotRegistered_WarnsEveryCycleAndFailsTheCycle()
    {
        using var host = BuildHost(registerQuery: false);
        await RunCyclesAsync(host, 2);

        _logger.Entries.Count(e => e.Level == LogLevel.Warning && e.Message.Contains("ITransferExpirationQueryService"))
            .ShouldBe(2);
        Logged("cycle completed").ShouldBeFalse();
        Outcomes.ShouldBe(["failed", "failed"]);
    }

    [Fact]
    public async Task StopAsync_WhilePublishing_DoesNotLogAFailureNorCountTheCycle()
    {
        SetupQueries(expiring: () => Right(Transfer()));
        var publishStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _encina.Publish(Arg.Any<TransferExpiringNotification>(), Arg.Any<CancellationToken>())
            .Returns(call => WaitUntilCancelledAsync(publishStarted, call.Arg<CancellationToken>()));

        using var host = BuildHost();
        await host.StartAsync();
        await publishStarted.Task.WaitAsync(SafetyTimeout);

        await Should.NotThrowAsync(() => host.StopAsync());

        // The "expiring soon" entry is a warning by design; no failure entry may exist.
        _logger.Entries.ShouldNotContain(e => e.Exception != null || e.Level >= LogLevel.Error
            || e.Message.Contains("Failed to publish") || e.Message.Contains("threw"));
        _logger.Entries.ShouldContain(e => e.Level == LogLevel.Information && e.Message.Contains("cancelled"));
        Outcomes.ShouldBeEmpty();
    }

    [Fact]
    public async Task Cycle_PublishNeverCompletesAndIgnoresItsToken_IsAbandonedAtTheBoundAndTheNextCyclesRun()
    {
        var hanging = Transfer();
        var next = Transfer(10);
        SetupQueries(expiring: () => Right(hanging, next));
        var hangingStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var never = new TaskCompletionSource<Either<EncinaError, Unit>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var published = new List<Guid>();
        var hangingCalls = 0;
        var hangingToken = CancellationToken.None;
        _encina.Publish(Arg.Any<TransferExpiringNotification>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var notification = call.Arg<TransferExpiringNotification>();
                if (notification.TransferId == hanging.Id && Interlocked.Increment(ref hangingCalls) == 1)
                {
                    hangingToken = call.Arg<CancellationToken>();
                    hangingStarted.TrySetResult();
                    return new ValueTask<Either<EncinaError, Unit>>(never.Task);
                }

                lock (published)
                {
                    published.Add(notification.TransferId);
                }

                return Ok();
            });

        using var host = BuildHost();
        await host.StartAsync();
        await hangingStarted.Task.WaitAsync(SafetyTimeout);
        await _time.BoundArmed.WaitAsync(SafetyTimeout);

        // Past the 30-second bound of the publish, well before the next interval
        _time.Advance(TimeSpan.FromSeconds(31));
        await WaitForCyclesAsync(1);

        published.ShouldBe([next.Id]);
        hangingToken.IsCancellationRequested.ShouldBeTrue("the abandoned handler must be told through its token");
        _time.Advance(Interval);
        await WaitForCyclesAsync(1);
        await host.StopAsync();

        published.ShouldBe([next.Id, hanging.Id, next.Id]);
        Logged("did not complete within its time bound").ShouldBeTrue();
        Logged(hanging.Id.ToString()).ShouldBeTrue();
        Outcomes.ShouldBe(["failed", "completed"]);
    }

    [Fact]
    public async Task StopAsync_PublishReturnsCancelledLeftAfterStop_LogsNoFailureAndSkipsTheNextTransfer()
    {
        var first = Transfer();
        var second = Transfer(10);
        SetupQueries(expiring: () => Right(first, second));
        var published = new List<Guid>();
        using var host = BuildHost();
        var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
        _encina.Publish(Arg.Any<TransferExpiringNotification>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                lock (published)
                {
                    published.Add(call.Arg<TransferExpiringNotification>().TransferId);
                }

                // Like the real dispatcher on shutdown: after the stop it answers a Left with the cancelled
                // code instead of throwing. The call is already complete when the monitor starts waiting, so
                // only the check after the publish keeps the Left from being logged and counted.
                lifetime.StopApplication();
                call.Arg<CancellationToken>().WaitHandle.WaitOne(SafetyTimeout)
                    .ShouldBeTrue("the stop did not reach the token of the publish");
                return ValueTask.FromResult(
                    Left<EncinaError, Unit>(EncinaErrors.Create("encina.notification.cancelled", SentinelMessage)));
            });

        await host.StartAsync();
        await Should.NotThrowAsync(() => host.WaitForShutdownAsync().WaitAsync(SafetyTimeout));

        published.ShouldBe([first.Id]);
        _logger.Entries.ShouldNotContain(e => e.Exception != null || e.Level >= LogLevel.Error
            || e.Message.Contains("Failed to publish") || e.Message.Contains("encina.notification.cancelled"));
        _logger.Entries.ShouldAllBe(e => !e.Message.Contains(SentinelMessage));
        Outcomes.ShouldBeEmpty();
    }

    private static async ValueTask<Either<EncinaError, Unit>> WaitUntilCancelledAsync(
        TaskCompletionSource started,
        CancellationToken cancellationToken)
    {
        started.TrySetResult();
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        return Right<EncinaError, Unit>(Unit.Default);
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

    /// <summary>Ordered record of what happened, shared between the test and the scope probe.</summary>
    private sealed class EventLog : IDisposable
    {
        private readonly object _gate = new();
        private readonly List<string> _items = [];
        private readonly SemaphoreSlim _added = new(0);

        public void Dispose() => _added.Dispose();

        public void Add(string item)
        {
            lock (_gate)
            {
                _items.Add(item);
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

    /// <summary>Wraps the host's scope factory so the test sees when each cycle's scope is disposed.</summary>
    private sealed class ProbeScopeFactory(IServiceScopeFactory inner, EventLog events, SemaphoreSlim cycleEnds)
        : IServiceScopeFactory
    {
        public IServiceScope CreateScope() => new ProbeScope(inner.CreateScope(), events, cycleEnds);
    }

    private sealed class ProbeScope(IServiceScope inner, EventLog events, SemaphoreSlim cycleEnds)
        : IServiceScope, IAsyncDisposable
    {
        public IServiceProvider ServiceProvider => inner.ServiceProvider;

        public void Dispose() => DisposeAsync().AsTask().GetAwaiter().GetResult();

        public async ValueTask DisposeAsync()
        {
            if (inner is IAsyncDisposable asyncInner)
            {
                await asyncInner.DisposeAsync();
            }
            else
            {
                inner.Dispose();
            }

            events.Add("scope-disposed");
            cycleEnds.Release();
        }
    }
}
