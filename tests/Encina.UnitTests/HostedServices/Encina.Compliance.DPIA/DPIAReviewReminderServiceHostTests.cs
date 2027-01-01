#pragma warning disable CA2012 // Use ValueTasks correctly (NSubstitute Returns with ValueTask)

using System.Diagnostics.Metrics;
using System.Threading.Channels;

using Encina.Compliance.DPIA;
using Encina.Compliance.DPIA.Abstractions;
using Encina.Compliance.DPIA.Model;
using Encina.Compliance.DPIA.ReadModels;
using Encina.Diagnostics;
using Encina.UnitTests.Compliance;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.HostedServices.DPIAHost;

/// <summary>
/// Runs <see cref="DPIAReviewReminderService"/> in a real host: the publish of each expired
/// assessment is awaited and bounded, a failure fails the cycle without stopping the host, and
/// a stop is not a failure (#4309, #3502).
/// </summary>
[Trait("Category", "Unit")]
[Trait("Feature", "DPIA")]
public sealed class DPIAReviewReminderServiceHostTests
{
    private const int PublishFailedEvent = 8897;
    private const int PublishTimedOutEvent = 8898;
    private const int NoEncinaEvent = 8899;

    private static readonly TimeSpan SignalTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan PublishBound = TimeSpan.FromSeconds(30);

    private readonly SignalingTimeProvider _time = new(new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly IDPIAService _service = Substitute.For<IDPIAService>();
    private readonly ComplianceLogCapture<DPIAReviewReminderService> _logger = new();

    [Fact]
    public async Task Cycle_HandlerReturnsLeft_CycleOutcomeIsFailedAndTheErrorCodeIsLogged()
    {
        const string sentinel = "SENTINEL-handler-left-message";
        var assessment = Expired("Orders.CreditScoring");
        SetupExpired(assessment);
        using var outcomes = new CycleOutcomes();
        using var host = BuildHost(services =>
        {
            services.AddEncina();
            services.AddSingleton<INotificationHandler<DPIAAssessmentExpired>>(
                new LeftHandler(EncinaErrors.Create("dpia.test.handler_left", sentinel)));
        });

        await host.StartAsync();
        var outcome = await outcomes.NextAsync();
        await host.StopAsync();

        outcome.ShouldBe("failed");
        var failure = _logger.Entries.Single(e => e.EventId.Id == PublishFailedEvent);
        failure.Message.ShouldContain("dpia.test.handler_left");
        failure.Message.ShouldContain(assessment.Id.ToString());
        _logger.Entries.ShouldAllBe(e => !e.Message.Contains(sentinel));
    }

    [Fact]
    public async Task Cycle_StoreThrows_TheHostKeepsRunningAndTheNextCycleRuns()
    {
        var calls = 0;
        _service.GetExpiredAssessmentsAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Interlocked.Increment(ref calls) == 1
                ? throw new InvalidOperationException("Connection failed")
                : ValueTask.FromResult(Right<EncinaError, IReadOnlyList<DPIAReadModel>>([])));
        using var outcomes = new CycleOutcomes();
        using var host = BuildHost();

        await host.StartAsync();
        (await outcomes.NextAsync()).ShouldBe("failed");
        _time.Advance(TimeSpan.FromHours(1));
        (await outcomes.NextAsync()).ShouldBe("completed");

        host.Services.GetRequiredService<IHostApplicationLifetime>()
            .ApplicationStopping.IsCancellationRequested.ShouldBeFalse();
        await host.StopAsync();
    }

    [Fact]
    public async Task Cycle_ScopeDisposalThrows_CountsTheCycleOnceAsFailed()
    {
        SetupExpired();
        using var outcomes = new CycleOutcomes();
        using var host = BuildHost(services => services.AddScoped<ThrowingDisposable>(), registerService: false);

        await host.StartAsync();
        (await outcomes.NextAsync()).ShouldBe("failed");
        await host.StopAsync();

        outcomes.Drain().ShouldBeEmpty();
    }

    [Fact]
    public async Task Stop_DuringACycle_StopAsyncReturnsAndTheCycleIsCancelled()
    {
        var started = NewSignal();
        _service.GetExpiredAssessmentsAsync(Arg.Any<CancellationToken>())
            .Returns(call => WaitForCancellationAsync(started, call.Arg<CancellationToken>()));
        using var outcomes = new CycleOutcomes();
        using var host = BuildHost();

        await host.StartAsync();
        await started.Task.WaitAsync(SignalTimeout);

        await Should.NotThrowAsync(() => host.StopAsync());

        (await outcomes.NextAsync()).ShouldBe("cancelled");
    }

    [Fact]
    public async Task Stop_WhileTheStoreAnswersTheCancellationWithALeft_TheCycleIsCancelledNotFailed()
    {
        var started = NewSignal();
        _service.GetExpiredAssessmentsAsync(Arg.Any<CancellationToken>())
            .Returns(call => LeftOnCancellationAsync(started, call.Arg<CancellationToken>()));
        using var outcomes = new CycleOutcomes();
        using var host = BuildHost();

        await host.StartAsync();
        await started.Task.WaitAsync(SignalTimeout);
        await host.StopAsync();

        (await outcomes.NextAsync()).ShouldBe("cancelled");
        _logger.Entries.ShouldNotContain(e => e.Level == LogLevel.Error);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Stop_DuringAPublishThatIgnoresItsToken_StopAsyncReturnsAndTheTokenIsCancelled(bool callbackThrows)
    {
        SetupExpired(Expired("Orders.CreditScoring"), Expired("Orders.HealthProfiling"));
        var encina = new ScriptedEncina(
            _ => new TaskCompletionSource<Either<EncinaError, Unit>>().Task,
            (_, token) =>
            {
                if (callbackThrows)
                {
                    token.Register(() => throw new InvalidOperationException("callback failed"));
                }
            });
        var callbackFailureLogged = NewSignal();
        var logger = new ComplianceLogCapture<DPIAReviewReminderService>(e =>
        {
            if (e.EventId.Id == PublishFailedEvent)
            {
                callbackFailureLogged.TrySetResult();
            }

            return false;
        });
        using var outcomes = new CycleOutcomes();
        using var host = BuildHost(services => services.AddSingleton<IEncina>(encina.Instance), logger: logger);

        await host.StartAsync();
        await _time.PublishBoundArmed.WaitAsync(SignalTimeout);

        await Should.NotThrowAsync(() => host.StopAsync());

        await encina.TokenCancelled(0).WaitAsync(SignalTimeout);
        (await outcomes.NextAsync()).ShouldBe("cancelled");
        logger.Entries.ShouldNotContain(e => e.EventId.Id == PublishTimedOutEvent);
        encina.Published.Count.ShouldBe(1);

        // The 8897 entry proves the callback ran: it is the only failure a stop can log
        if (callbackThrows)
        {
            await callbackFailureLogged.Task.WaitAsync(SignalTimeout);
        }
        else
        {
            logger.Entries.ShouldNotContain(e => e.EventId.Id == PublishFailedEvent);
        }
    }

    [Fact]
    public async Task Publish_NeverCompletesAndIgnoresItsToken_TimesOutAndTheNextAssessmentIsPublished()
    {
        var first = Expired("Orders.CreditScoring");
        var second = Expired("Orders.HealthProfiling");
        SetupExpired(first, second);
        var encina = new ScriptedEncina(index => index == 0
            ? new TaskCompletionSource<Either<EncinaError, Unit>>().Task
            : Success());
        using var outcomes = new CycleOutcomes();
        using var host = BuildHost(services => services.AddSingleton<IEncina>(encina.Instance));

        await host.StartAsync();
        await _time.PublishBoundArmed.WaitAsync(SignalTimeout);
        _time.Advance(PublishBound);
        (await outcomes.NextAsync()).ShouldBe("failed");
        await encina.TokenCancelled(0).WaitAsync(SignalTimeout);
        await host.StopAsync();

        var timedOut = _logger.Entries.Single(e => e.EventId.Id == PublishTimedOutEvent);
        timedOut.Message.ShouldContain(first.Id.ToString());
        encina.Published.Select(n => n.AssessmentId).ShouldBe([first.Id, second.Id]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Publish_TokenCallbackThrowsOrBlocks_DoesNotEscapeTheTimerNorStopTheNextPublish(bool blocks)
    {
        var second = Expired("Orders.HealthProfiling");
        SetupExpired(Expired("Orders.CreditScoring"), second);
        using var release = new ManualResetEventSlim();
        var callbackEntered = NewSignal();
        var callbackReleased = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var encina = new ScriptedEncina(
            index => index == 0 ? new TaskCompletionSource<Either<EncinaError, Unit>>().Task : Success(),
            (index, token) =>
            {
                if (index != 0)
                {
                    return;
                }

                token.Register(() =>
                {
                    callbackEntered.TrySetResult();
                    if (!blocks)
                    {
                        throw new InvalidOperationException("callback failed");
                    }

                    // False when nobody released it: the test itself was blocked behind this callback
                    callbackReleased.TrySetResult(release.Wait(SignalTimeout));
                });
            });
        var callbackFailureLogged = NewSignal();
        var logger = new ComplianceLogCapture<DPIAReviewReminderService>(e =>
        {
            if (e.EventId.Id == PublishFailedEvent)
            {
                callbackFailureLogged.TrySetResult();
            }

            return false;
        });
        using var outcomes = new CycleOutcomes();
        using var host = BuildHost(services => services.AddSingleton<IEncina>(encina.Instance), logger: logger);

        await host.StartAsync();
        await _time.PublishBoundArmed.WaitAsync(SignalTimeout);

        Should.NotThrow(() => _time.Advance(PublishBound));

        (await outcomes.NextAsync()).ShouldBe("failed");
        await callbackEntered.Task.WaitAsync(SignalTimeout);
        encina.Published.Count.ShouldBe(2);
        encina.Published[1].AssessmentId.ShouldBe(second.Id);
        // The bound ended the publish: a callback run inline would have replaced it with a failure
        logger.Entries.ShouldContain(e => e.EventId.Id == PublishTimedOutEvent);

        release.Set();
        if (blocks)
        {
            (await callbackReleased.Task.WaitAsync(SignalTimeout)).ShouldBeTrue();
        }
        else
        {
            await callbackFailureLogged.Task.WaitAsync(SignalTimeout);
            logger.Entries.Single(e => e.EventId.Id == PublishFailedEvent).Exception.ShouldBeOfType<RedactedException>();
        }

        await host.StopAsync();
    }

    [Fact]
    public async Task Publish_IEncinaThrowsTimeoutException_IsAnOrdinaryFailureNotTheBound()
    {
        SetupExpired(Expired("Orders.CreditScoring"));
        var encina = new ScriptedEncina(_ => Task.FromException<Either<EncinaError, Unit>>(
            new TimeoutException("SENTINEL-timeout-message")));
        using var outcomes = new CycleOutcomes();
        using var host = BuildHost(services => services.AddSingleton<IEncina>(encina.Instance));

        await host.StartAsync();
        (await outcomes.NextAsync()).ShouldBe("failed");
        await host.StopAsync();

        var failure = _logger.Entries.Single(e => e.EventId.Id == PublishFailedEvent);
        failure.Exception.ShouldBeOfType<RedactedException>();
        failure.Message.ShouldContain(nameof(TimeoutException));
        failure.Message.ShouldNotContain("SENTINEL");
        _logger.Entries.ShouldNotContain(e => e.EventId.Id == PublishTimedOutEvent);
    }

    [Fact]
    public async Task Cycle_NoEncinaRegistered_ReportsItAndTheCycleFails()
    {
        SetupExpired(Expired("Orders.CreditScoring"), Expired("Orders.HealthProfiling"));
        using var outcomes = new CycleOutcomes();
        using var host = BuildHost();

        await host.StartAsync();
        (await outcomes.NextAsync()).ShouldBe("failed");
        await host.StopAsync();

        var warning = _logger.Entries.Single(e => e.EventId.Id == NoEncinaEvent);
        warning.Level.ShouldBe(LogLevel.Warning);
        warning.Message.ShouldContain("2");
    }

    [Fact]
    public async Task Stop_WhileAPublishReturnsNotificationCancelled_IsNotCountedAsAFailure()
    {
        SetupExpired(Expired("Orders.CreditScoring"), Expired("Orders.HealthProfiling"));
        var entered = NewSignal();
        var encina = new ScriptedEncina(
            _ => Task.FromResult(Left<EncinaError, Unit>(
                EncinaErrors.Create(EncinaErrorCodes.NotificationCancelled, "cancelled"))),
            (_, token) =>
            {
                // Blocks on the cycle's thread until the host stops, so the call returns a completed Left
                entered.TrySetResult();
                token.WaitHandle.WaitOne(SignalTimeout);
            });
        using var outcomes = new CycleOutcomes();
        using var host = BuildHost(services => services.AddSingleton<IEncina>(encina.Instance));

        await host.StartAsync();
        await entered.Task.WaitAsync(SignalTimeout);
        await host.StopAsync();

        (await outcomes.NextAsync()).ShouldBe("cancelled");
        _logger.Entries.ShouldNotContain(e => e.EventId.Id == PublishFailedEvent);
        encina.Published.Count.ShouldBe(1);
    }

    #region Helpers

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static Task<Either<EncinaError, Unit>> Success()
        => Task.FromResult(Right<EncinaError, Unit>(Unit.Default));

    private static DPIAReadModel Expired(string requestTypeName) => new()
    {
        Id = Guid.NewGuid(),
        RequestTypeName = requestTypeName,
        Status = DPIAAssessmentStatus.Approved,
        NextReviewAtUtc = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
    };

    private void SetupExpired(params DPIAReadModel[] expired)
        => _service.GetExpiredAssessmentsAsync(Arg.Any<CancellationToken>())
            .Returns(_ => ValueTask.FromResult(Right<EncinaError, IReadOnlyList<DPIAReadModel>>(expired)));

    private static async ValueTask<Either<EncinaError, IReadOnlyList<DPIAReadModel>>> WaitForCancellationAsync(
        TaskCompletionSource started,
        CancellationToken cancellationToken)
    {
        started.TrySetResult();

        // Completes only when the stopping token is cancelled; no real time elapses
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return Right<EncinaError, IReadOnlyList<DPIAReadModel>>([]);
    }

    // What the Marten read model repository does: cancellation comes back as a Left
    private static async ValueTask<Either<EncinaError, IReadOnlyList<DPIAReadModel>>> LeftOnCancellationAsync(
        TaskCompletionSource started,
        CancellationToken cancellationToken)
    {
        started.TrySetResult();
        await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        return Left<EncinaError, IReadOnlyList<DPIAReadModel>>(
            EncinaErrors.Create("dpia.store_error", "cancelled"));
    }

    private IHost BuildHost(
        Action<IServiceCollection>? configure = null,
        ComplianceLogCapture<DPIAReviewReminderService>? logger = null,
        bool registerService = true)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<TimeProvider>(_time);
        builder.Services.AddSingleton<ILogger<DPIAReviewReminderService>>(logger ?? _logger);
        builder.Services.Configure<DPIAOptions>(o => o.ExpirationCheckInterval = TimeSpan.FromHours(1));

        if (registerService)
        {
            builder.Services.AddSingleton(_service);
        }
        else
        {
            // Resolving the service also creates a scoped dependency whose disposal throws
            builder.Services.AddScoped(provider =>
            {
                provider.GetRequiredService<ThrowingDisposable>();
                return _service;
            });
        }

        configure?.Invoke(builder.Services);
        builder.Services.AddHostedService<DPIAReviewReminderService>();
        return builder.Build();
    }

    private sealed class ThrowingDisposable : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => throw new InvalidOperationException("dispose failed");
    }

    private sealed class LeftHandler(EncinaError error) : INotificationHandler<DPIAAssessmentExpired>
    {
        public Task<Either<EncinaError, Unit>> Handle(DPIAAssessmentExpired notification, CancellationToken cancellationToken)
            => Task.FromResult(Left<EncinaError, Unit>(error));
    }

    /// <summary>An <see cref="IEncina"/> whose n-th publish is scripted by the test.</summary>
    private sealed class ScriptedEncina
    {
        private readonly object _gate = new();
        private readonly List<DPIAAssessmentExpired> _published = [];
        private readonly Dictionary<int, TaskCompletionSource> _cancelled = [];

        public ScriptedEncina(
            Func<int, Task<Either<EncinaError, Unit>>> respond,
            Action<int, CancellationToken>? onPublish = null)
        {
            Instance = Substitute.For<IEncina>();
            Instance.Publish(Arg.Any<DPIAAssessmentExpired>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var token = call.Arg<CancellationToken>();
                    int index;
                    lock (_gate)
                    {
                        index = _published.Count;
                        _published.Add(call.Arg<DPIAAssessmentExpired>());
                    }

                    var signal = Cancelled(index);
                    token.Register(() => signal.TrySetResult());
                    onPublish?.Invoke(index, token);
                    return new ValueTask<Either<EncinaError, Unit>>(respond(index));
                });
        }

        public IEncina Instance { get; }

        public IReadOnlyList<DPIAAssessmentExpired> Published
        {
            get
            {
                lock (_gate)
                {
                    return [.. _published];
                }
            }
        }

        public Task TokenCancelled(int index) => Cancelled(index).Task;

        private TaskCompletionSource Cancelled(int index)
        {
            lock (_gate)
            {
                if (!_cancelled.TryGetValue(index, out var signal))
                {
                    _cancelled[index] = signal = NewSignal();
                }

                return signal;
            }
        }
    }

    /// <summary>A fake clock that signals when the publish bound's timer has been created.</summary>
    private sealed class SignalingTimeProvider(DateTimeOffset start) : FakeTimeProvider(start)
    {
        public SemaphoreSlim PublishBoundArmed { get; } = new(0);

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = base.CreateTimer(callback, state, dueTime, period);
            if (dueTime == PublishBound)
            {
                PublishBoundArmed.Release();
            }

            return timer;
        }
    }

    /// <summary>
    /// Records the outcome tag of the review cycles of this test only: the meter is process-wide,
    /// so measurements are filtered by an <see cref="AsyncLocal{T}"/> that flows into the host.
    /// </summary>
    private sealed class CycleOutcomes : IDisposable
    {
        private static readonly AsyncLocal<CycleOutcomes?> Current = new();
        private readonly Channel<string> _outcomes = Channel.CreateUnbounded<string>();
        private readonly MeterListener _listener = new();

        public CycleOutcomes()
        {
            Current.Value = this;
            _listener.InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Meter.Name == "Encina.Compliance.DPIA"
                    && instrument.Name == "dpia.review_reminder.cycles.total")
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            };
            _listener.SetMeasurementEventCallback<long>((_, _, tags, _) =>
            {
                if (!ReferenceEquals(Current.Value, this))
                {
                    return;
                }

                foreach (var tag in tags)
                {
                    if (tag.Key == "dpia.outcome")
                    {
                        _outcomes.Writer.TryWrite((string)tag.Value!);
                    }
                }
            });
            _listener.Start();
        }

        public Task<string> NextAsync() => _outcomes.Reader.ReadAsync().AsTask().WaitAsync(SignalTimeout);

        public List<string> Drain()
        {
            var drained = new List<string>();
            while (_outcomes.Reader.TryRead(out var outcome))
            {
                drained.Add(outcome);
            }

            return drained;
        }

        public void Dispose() => _listener.Dispose();
    }

    #endregion
}
