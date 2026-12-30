#pragma warning disable CA2012 // Use ValueTasks correctly (NSubstitute Returns with ValueTask)

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Encina.Compliance.BreachNotification.Abstractions;
using Encina.Compliance.BreachNotification.Model;
using Encina.Compliance.NIS2;
using Encina.Compliance.NIS2.Model;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Polly;
using Polly.Registry;
using Polly.Retry;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.NIS2;

/// <summary>
/// Unit tests for <see cref="DefaultNIS2IncidentHandler"/>.
/// </summary>
public class DefaultNIS2IncidentHandlerTests
{
    private readonly FakeTimeProvider _timeProvider;
    private readonly DateTimeOffset _baseTime = new(2026, 3, 1, 10, 0, 0, TimeSpan.Zero);

    public DefaultNIS2IncidentHandlerTests()
    {
        _timeProvider = new FakeTimeProvider(_baseTime);
    }

    private DefaultNIS2IncidentHandler CreateSut(
        NIS2Options? options = null,
        IServiceProvider? serviceProvider = null,
        ILogger<DefaultNIS2IncidentHandler>? logger = null) =>
        new(
            Options.Create(options ?? new NIS2Options()),
            _timeProvider,
            serviceProvider ?? new ServiceCollection().BuildServiceProvider(),
            logger ?? NullLogger<DefaultNIS2IncidentHandler>.Instance);

    private static IBreachNotificationService BreachServiceReturning(
        Func<CancellationToken, ValueTask<Either<EncinaError, Guid>>> record)
    {
        var breachService = Substitute.For<IBreachNotificationService>();
        breachService.RecordBreachAsync(
                Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
                Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(call => record(call.Arg<CancellationToken>()));
        return breachService;
    }

    private static IServiceProvider ProviderWith(IBreachNotificationService breachService)
    {
        var sp = Substitute.For<IServiceProvider>();
        sp.GetService(typeof(IBreachNotificationService)).Returns(breachService);
        return sp;
    }

    private static void AssertIncidentReportFailed(Either<EncinaError, Unit> result)
    {
        result.IsLeft.ShouldBeTrue();
        result.Match(_ => string.Empty, error => error.GetCode().IfNone(string.Empty))
            .ShouldBe(NIS2Errors.IncidentReportFailedCode);
    }

    private NIS2Incident CreateIncident(
        DateTimeOffset? detectedAt = null,
        DateTimeOffset? earlyWarningAt = null,
        DateTimeOffset? incidentNotificationAt = null,
        DateTimeOffset? finalReportAt = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            Description = "Test incident",
            Severity = NIS2IncidentSeverity.High,
            DetectedAtUtc = detectedAt ?? _baseTime,
            IsSignificant = true,
            AffectedServices = ["ServiceA", "ServiceB"],
            InitialAssessment = "Initial assessment of the incident.",
            EarlyWarningAtUtc = earlyWarningAt,
            IncidentNotificationAtUtc = incidentNotificationAt,
            FinalReportAtUtc = finalReportAt
        };

    #region ReportIncidentAsync

    [Fact]
    public async Task ReportIncidentAsync_ValidIncident_ShouldReturnSuccess()
    {
        // Arrange
        var breachService = BreachServiceReturning(_ => new ValueTask<Either<EncinaError, Guid>>(
            Right<EncinaError, Guid>(Guid.NewGuid())));
        var sut = CreateSut(serviceProvider: ProviderWith(breachService));
        var incident = CreateIncident();

        // Act
        var result = await sut.ReportIncidentAsync(incident);

        // Assert
        result.IsRight.ShouldBeTrue();
        var unit = result.Match(r => r, _ => default);
        unit.ShouldBe(Unit.Default);
    }

    #endregion

    #region IsWithinNotificationDeadlineAsync

    [Fact]
    public async Task IsWithinNotificationDeadlineAsync_EarlyWarning_Within24Hours_ShouldReturnTrue()
    {
        // Arrange
        var sut = CreateSut();
        var incident = CreateIncident(detectedAt: _baseTime);

        // Advance time 12 hours (within the 24h early warning window)
        _timeProvider.Advance(TimeSpan.FromHours(12));

        // Act
        var result = await sut.IsWithinNotificationDeadlineAsync(
            incident, NIS2NotificationPhase.EarlyWarning);

        // Assert
        result.IsRight.ShouldBeTrue();
        var isWithin = result.Match(r => r, _ => false);
        isWithin.ShouldBeTrue();
    }

    [Fact]
    public async Task IsWithinNotificationDeadlineAsync_EarlyWarning_After24Hours_ShouldReturnFalse()
    {
        // Arrange
        var sut = CreateSut();
        var incident = CreateIncident(detectedAt: _baseTime);

        // Advance time 25 hours (past the 24h early warning window)
        _timeProvider.Advance(TimeSpan.FromHours(25));

        // Act
        var result = await sut.IsWithinNotificationDeadlineAsync(
            incident, NIS2NotificationPhase.EarlyWarning);

        // Assert
        result.IsRight.ShouldBeTrue();
        var isWithin = result.Match(r => r, _ => true);
        isWithin.ShouldBeFalse();
    }

    [Fact]
    public async Task IsWithinNotificationDeadlineAsync_IncidentNotification_Within72Hours_ShouldReturnTrue()
    {
        // Arrange
        var sut = CreateSut();
        var incident = CreateIncident(detectedAt: _baseTime);

        // Advance time 48 hours (within the 72h notification window)
        _timeProvider.Advance(TimeSpan.FromHours(48));

        // Act
        var result = await sut.IsWithinNotificationDeadlineAsync(
            incident, NIS2NotificationPhase.IncidentNotification);

        // Assert
        result.IsRight.ShouldBeTrue();
        var isWithin = result.Match(r => r, _ => false);
        isWithin.ShouldBeTrue();
    }

    #endregion

    #region GetNextDeadlineAsync

    [Fact]
    public async Task GetNextDeadlineAsync_NoPhasesDone_ShouldReturnEarlyWarning()
    {
        // Arrange
        var sut = CreateSut();
        var incident = CreateIncident();

        // Act
        var result = await sut.GetNextDeadlineAsync(incident);

        // Assert
        result.IsRight.ShouldBeTrue();
        var (phase, deadline) = result.Match(r => r, _ => default);
        phase.ShouldBe(NIS2NotificationPhase.EarlyWarning);
        deadline.ShouldBe(incident.EarlyWarningDeadlineUtc);
    }

    [Fact]
    public async Task GetNextDeadlineAsync_EarlyWarningDone_ShouldReturnIncidentNotification()
    {
        // Arrange
        var sut = CreateSut();
        var incident = CreateIncident(
            earlyWarningAt: _baseTime.AddHours(12));

        // Act
        var result = await sut.GetNextDeadlineAsync(incident);

        // Assert
        result.IsRight.ShouldBeTrue();
        var (phase, deadline) = result.Match(r => r, _ => default);
        phase.ShouldBe(NIS2NotificationPhase.IncidentNotification);
        deadline.ShouldBe(incident.IncidentNotificationDeadlineUtc);
    }

    [Fact]
    public async Task GetNextDeadlineAsync_AllPhasesDone_ShouldReturnError()
    {
        // Arrange
        var sut = CreateSut();
        var notificationTime = _baseTime.AddHours(48);
        var incident = CreateIncident(
            earlyWarningAt: _baseTime.AddHours(12),
            incidentNotificationAt: notificationTime,
            finalReportAt: notificationTime.AddDays(15));

        // Act
        var result = await sut.GetNextDeadlineAsync(incident);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = result.Match(_ => default, e => e);
        error.Message.ShouldContain("completed");
    }

    #endregion

    #region ReportIncidentAsync — Breach Notification Forwarding

    [Fact]
    public async Task ReportIncidentAsync_BreachServiceRegistered_ShouldForwardIncident()
    {
        // Arrange — register IBreachNotificationService mock
        var breachService = Substitute.For<IBreachNotificationService>();
        breachService.RecordBreachAsync(
                Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
                Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Guid>>(
                Right<EncinaError, Guid>(Guid.NewGuid())));

        var sp = Substitute.For<IServiceProvider>();
        sp.GetService(typeof(IBreachNotificationService)).Returns(breachService);

        var sut = CreateSut(serviceProvider: sp);
        var incident = CreateIncident();

        // Act
        var result = await sut.ReportIncidentAsync(incident);

        // Assert
        result.IsRight.ShouldBeTrue();
        await breachService.Received(1).RecordBreachAsync(
            Arg.Is<string>(s => s.Contains("NIS2 Incident")),
            Arg.Any<BreachSeverity>(),
            Arg.Is("NIS2IncidentHandler"),
            Arg.Is(0),
            Arg.Any<string>(),
            Arg.Any<string?>(),
            Arg.Any<string?>(),
            Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("tenant-a")]
    [InlineData("")]
    [InlineData(null)]
    public async Task ReportIncidentAsync_PassesTheIncidentTenantToTheBreachUnchanged(string? tenantId)
    {
        // Arrange — the breach service resolves an omitted tenant, so the handler passes it as it is
        var breachService = BreachServiceReturning(_ => new ValueTask<Either<EncinaError, Guid>>(
            Right<EncinaError, Guid>(Guid.NewGuid())));
        var sut = CreateSut(serviceProvider: ProviderWith(breachService));

        // Act
        await sut.ReportIncidentAsync(CreateIncident() with { TenantId = tenantId });

        // Assert
        await breachService.Received(1).RecordBreachAsync(
            Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
            Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
            Arg.Is<string?>(t => t == tenantId), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReportIncidentAsync_RecordBreachReturnsLeft_ShouldReturnThatLeft()
    {
        // Arrange — the breach store refuses the record (#2392)
        var storeError = EncinaErrors.Create("breach.store_error", "store unavailable");
        var breachService = Substitute.For<IBreachNotificationService>();
        breachService.RecordBreachAsync(
                Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
                Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Guid>>(
                Left<EncinaError, Guid>(storeError)));

        var sut = CreateSut(serviceProvider: ProviderWith(breachService));

        // Act
        var result = await sut.ReportIncidentAsync(CreateIncident());

        // Assert — an unrecorded incident is never reported as success
        result.IsLeft.ShouldBeTrue();
        result.Match(_ => default, error => error).ShouldBe(storeError);
    }

    [Fact]
    public async Task ReportIncidentAsync_RecordBreachReturnsLeft_LogsErrorWithCodeOnly()
    {
        // Arrange
        var breachService = BreachServiceReturning(_ => new ValueTask<Either<EncinaError, Guid>>(
            Left<EncinaError, Guid>(EncinaErrors.Create("breach.store_error", "SENTINEL-MESSAGE"))));
        var logger = new FakeLogger<DefaultNIS2IncidentHandler>();
        var sut = CreateSut(serviceProvider: ProviderWith(breachService), logger: logger);

        // Act
        await sut.ReportIncidentAsync(CreateIncident());

        // Assert — 9281 at Error with the code, never the message, and no "incident reported" log
        var records = logger.Collector.GetSnapshot();
        var failure = records.Single(r => r.Id.Id == 9281);
        failure.Level.ShouldBe(LogLevel.Error);
        failure.Message.ShouldContain("breach.store_error");
        records.ShouldAllBe(r => !r.Message.Contains("SENTINEL-MESSAGE"));
        records.ShouldNotContain(r => r.Id.Id == 9250);
    }

    [Fact]
    public async Task ReportIncidentAsync_RecordBreachReturnsLeft_FailsTheActivityWithTheCode()
    {
        // Arrange
        var breachService = BreachServiceReturning(_ => new ValueTask<Either<EncinaError, Guid>>(
            Left<EncinaError, Guid>(EncinaErrors.Create("breach.store_error", "store unavailable"))));
        var sut = CreateSut(serviceProvider: ProviderWith(breachService));
        var incident = CreateIncident();
        var stopped = new ConcurrentQueue<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Encina.Compliance.NIS2",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = stopped.Enqueue
        };
        ActivitySource.AddActivityListener(listener);

        // Act
        await sut.ReportIncidentAsync(incident);

        // Assert
        var activity = stopped.Single(a =>
            Equals(a.GetTagItem("nis2.incident_id"), incident.Id.ToString()));
        activity.Status.ShouldBe(ActivityStatusCode.Error);
        activity.GetTagItem("nis2.failure_reason").ShouldBe("breach.store_error");
    }

    [Fact]
    public async Task ReportIncidentAsync_NoBreachService_ShouldReturnIncidentReportFailed()
    {
        // Arrange — no IBreachNotificationService registered
        var sut = CreateSut();

        // Act
        var result = await sut.ReportIncidentAsync(CreateIncident());

        // Assert
        AssertIncidentReportFailed(result);
    }

    [Fact]
    public async Task ReportIncidentAsync_BreachServiceThrows_ShouldReturnIncidentReportFailed()
    {
        // Arrange
        var breachService = BreachServiceReturning(_ => throw new InvalidOperationException("Breach service down"));
        var sut = CreateSut(serviceProvider: ProviderWith(breachService));

        // Act
        var result = await sut.ReportIncidentAsync(CreateIncident());

        // Assert
        AssertIncidentReportFailed(result);
    }

    [Fact]
    public async Task ReportIncidentAsync_WithRetryingNis2Pipeline_WritesTheBreachOnce()
    {
        // Arrange — the application's nis2-external pipeline retries every exception; a retried
        // breach write would record duplicates
        var registry = new ResiliencePipelineRegistry<string>();
        registry.TryAddBuilder(NIS2ResilienceHelper.PipelineKey,
            (builder, _) => builder.AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 2,
                Delay = TimeSpan.Zero
            }));
        var breachService = BreachServiceReturning(_ => throw new InvalidOperationException("Breach service down"));
        var sp = ProviderWith(breachService);
        sp.GetService(typeof(ResiliencePipelineProvider<string>)).Returns(registry);
        var sut = CreateSut(serviceProvider: sp);

        // Act
        var result = await sut.ReportIncidentAsync(CreateIncident());

        // Assert
        AssertIncidentReportFailed(result);
        await breachService.Received(1).RecordBreachAsync(
            Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
            Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReportIncidentAsync_ForwardingTimesOut_ShouldReturnIncidentReportFailed()
    {
        // Arrange — a breach service that only ends when its token is cancelled
        var entered = new TaskCompletionSource();
        var breachService = BreachServiceReturning(async token =>
        {
            entered.SetResult();
            await Task.Delay(Timeout.Infinite, token);
            return Right<EncinaError, Guid>(Guid.NewGuid());
        });
        var sut = CreateSut(serviceProvider: ProviderWith(breachService));

        // Act
        var report = sut.ReportIncidentAsync(CreateIncident()).AsTask();
        await entered.Task;
        _timeProvider.Advance(new NIS2Options().ExternalCallTimeout);

        // Assert — the internal timeout is a failure, not a caller cancellation
        AssertIncidentReportFailed(await report);
    }

    [Fact]
    public async Task ReportIncidentAsync_CallerCancels_ServiceThrows_ShouldPropagateCancellation()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        var breachService = BreachServiceReturning(token =>
        {
            cts.Cancel();
            throw new OperationCanceledException(token);
        });
        var logger = new FakeLogger<DefaultNIS2IncidentHandler>();
        var sut = CreateSut(serviceProvider: ProviderWith(breachService), logger: logger);

        // Act & Assert
        await Should.ThrowAsync<OperationCanceledException>(
            async () => await sut.ReportIncidentAsync(CreateIncident(), cts.Token));
        AssertCancellationLogged(logger);
    }

    [Fact]
    public async Task ReportIncidentAsync_CallerCancels_ServiceReturnsLeft_ShouldPropagateCancellation()
    {
        // Arrange — the Marten repository turns cancellation into a Left
        using var cts = new CancellationTokenSource();
        var breachService = BreachServiceReturning(_ =>
        {
            cts.Cancel();
            return new ValueTask<Either<EncinaError, Guid>>(
                Left<EncinaError, Guid>(EncinaErrors.Create("marten.create_failed", "cancelled")));
        });
        var logger = new FakeLogger<DefaultNIS2IncidentHandler>();
        var sut = CreateSut(serviceProvider: ProviderWith(breachService), logger: logger);

        // Act & Assert
        await Should.ThrowAsync<OperationCanceledException>(
            async () => await sut.ReportIncidentAsync(CreateIncident(), cts.Token));
        AssertCancellationLogged(logger);
        logger.Collector.GetSnapshot().Single(r => r.Id.Id == 9281)
            .Message.ShouldContain("marten.create_failed");
    }

    [Fact]
    public async Task ReportIncidentAsync_PutsTheDetectionTimeInTheBreachDescription()
    {
        // Arrange — the breach clock starts at recording, so the detection time has to be in the text
        var breachService = BreachServiceReturning(_ => new ValueTask<Either<EncinaError, Guid>>(
            Right<EncinaError, Guid>(Guid.NewGuid())));
        var sut = CreateSut(serviceProvider: ProviderWith(breachService));
        var detectedAt = new DateTimeOffset(2026, 2, 27, 14, 30, 0, TimeSpan.FromHours(2));

        // Act
        await sut.ReportIncidentAsync(CreateIncident(detectedAt: detectedAt));

        // Assert
        await breachService.Received(1).RecordBreachAsync(
            Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
            Arg.Any<int>(), Arg.Is<string>(d => d.Contains("detected at 2026-02-27T12:30:00.0000000+00:00")),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReportIncidentAsync_FailedForward_CountsTheErrorOutcome()
    {
        // Arrange — the counter is shared by parallel tests, so only measurements of this flow count
        var breachService = BreachServiceReturning(_ => new ValueTask<Either<EncinaError, Guid>>(
            Left<EncinaError, Guid>(EncinaErrors.Create("breach.store_error", "store unavailable"))));
        var sut = CreateSut(serviceProvider: ProviderWith(breachService));
        var marker = new AsyncLocal<bool>();
        var outcomes = new ConcurrentQueue<string?>();
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, meterListener) =>
            {
                if (instrument.Meter.Name == "Encina.Compliance.NIS2"
                    && instrument.Name == "nis2.incident.reports.total")
                {
                    meterListener.EnableMeasurementEvents(instrument);
                }
            }
        };
        listener.SetMeasurementEventCallback<long>((_, _, tags, _) =>
        {
            if (marker.Value)
            {
                outcomes.Enqueue(tags.ToArray().Single(t => t.Key == "nis2.outcome").Value as string);
            }
        });
        listener.Start();
        marker.Value = true;

        // Act
        await sut.ReportIncidentAsync(CreateIncident());

        // Assert
        outcomes.ShouldBe(["error"]);
    }

    [Fact]
    public async Task ReportIncidentAsync_CallerCancels_RecordsCancelledOnTheMetricAndTheSpan()
    {
        // Arrange — the meter and the activity source are shared by parallel tests, so only this
        // flow's measurements and this incident's activity count
        using var cts = new CancellationTokenSource();
        var breachService = BreachServiceReturning(token =>
        {
            cts.Cancel();
            throw new OperationCanceledException(token);
        });
        var sut = CreateSut(serviceProvider: ProviderWith(breachService));
        var incident = CreateIncident();
        var marker = new AsyncLocal<bool>();
        var outcomes = new ConcurrentQueue<string?>();
        var activities = new ConcurrentQueue<Activity>();
        using var meterListener = new MeterListener
        {
            InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Meter.Name == "Encina.Compliance.NIS2"
                    && instrument.Name == "nis2.incident.reports.total")
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            }
        };
        meterListener.SetMeasurementEventCallback<long>((_, _, tags, _) =>
        {
            if (marker.Value)
            {
                outcomes.Enqueue(tags.ToArray().Single(t => t.Key == "nis2.outcome").Value as string);
            }
        });
        meterListener.Start();
        using var activityListener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Encina.Compliance.NIS2",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = activities.Enqueue
        };
        ActivitySource.AddActivityListener(activityListener);
        marker.Value = true;

        // Act
        await Should.ThrowAsync<OperationCanceledException>(
            async () => await sut.ReportIncidentAsync(incident, cts.Token));

        // Assert
        outcomes.ShouldBe(["cancelled"]);
        var activity = activities.Single(
            a => (string?)a.GetTagItem("nis2.incident_id") == incident.Id.ToString());
        activity.GetTagItem("nis2.outcome").ShouldBe("cancelled");
        activity.Status.ShouldBe(ActivityStatusCode.Error);
    }

    private static void AssertCancellationLogged(FakeLogger<DefaultNIS2IncidentHandler> logger)
    {
        var record = logger.Collector.GetSnapshot().Single(r => r.Id.Id == 9289);
        record.Level.ShouldBe(LogLevel.Warning);
    }

    [Theory]
    [InlineData(NIS2IncidentSeverity.Critical, BreachSeverity.Critical)]
    [InlineData(NIS2IncidentSeverity.High, BreachSeverity.High)]
    [InlineData(NIS2IncidentSeverity.Medium, BreachSeverity.Medium)]
    [InlineData(NIS2IncidentSeverity.Low, BreachSeverity.Low)]
    public async Task ReportIncidentAsync_ShouldMapSeverityCorrectly(
        NIS2IncidentSeverity nis2Severity,
        BreachSeverity expectedBreachSeverity)
    {
        // Arrange
        var breachService = Substitute.For<IBreachNotificationService>();
        breachService.RecordBreachAsync(
                Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
                Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Guid>>(
                Right<EncinaError, Guid>(Guid.NewGuid())));

        var sp = Substitute.For<IServiceProvider>();
        sp.GetService(typeof(IBreachNotificationService)).Returns(breachService);

        var sut = CreateSut(serviceProvider: sp);
        var incident = new NIS2Incident
        {
            Id = Guid.NewGuid(),
            Description = "Severity mapping test",
            Severity = nis2Severity,
            DetectedAtUtc = _baseTime,
            IsSignificant = true,
            AffectedServices = ["ServiceA"],
            InitialAssessment = "Test assessment"
        };

        // Act
        await sut.ReportIncidentAsync(incident);

        // Assert
        await breachService.Received(1).RecordBreachAsync(
            Arg.Any<string>(),
            Arg.Is(expectedBreachSeverity),
            Arg.Any<string>(),
            Arg.Any<int>(),
            Arg.Any<string>(),
            Arg.Any<string?>(),
            Arg.Any<string?>(),
            Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
    }

    #endregion
}
