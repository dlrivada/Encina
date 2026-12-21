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

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly IBreachNotificationService _breachService = Substitute.For<IBreachNotificationService>();
    private readonly IEncina _encina = Substitute.For<IEncina>();
    private readonly ComplianceLogCapture<BreachDeadlineMonitorService> _logger = new();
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
