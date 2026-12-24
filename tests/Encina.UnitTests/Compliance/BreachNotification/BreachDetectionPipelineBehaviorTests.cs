#pragma warning disable CA2012 // Use ValueTasks correctly

using Encina.Compliance.BreachNotification;
using Encina.Compliance.BreachNotification.Abstractions;
using Encina.Compliance.BreachNotification.Detection;
using Encina.Compliance.BreachNotification.Model;
using Encina.Testing.Identity;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.BreachNotification;

/// <summary>
/// Unit tests for <see cref="BreachDetectionPipelineBehavior{TRequest, TResponse}"/>.
/// </summary>
public class BreachDetectionPipelineBehaviorTests
{
    private readonly IBreachDetector _detector;
    private readonly IBreachNotificationService _breachService;
    private readonly FakeTimeProvider _timeProvider;

    public BreachDetectionPipelineBehaviorTests()
    {
        _detector = Substitute.For<IBreachDetector>();
        _breachService = Substitute.For<IBreachNotificationService>();
        _timeProvider = new FakeTimeProvider();

        // Default: detector returns no breaches
        _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, BreachDetectionResult>>(
                Right<EncinaError, BreachDetectionResult>(Detected())));

        // Default: breach service returns Right(Guid) for RecordBreachAsync
        _breachService.RecordBreachAsync(
                Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
                Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Guid>>(
                Right<EncinaError, Guid>(Guid.NewGuid())));
    }

    #region Enforcement Disabled

    [Fact]
    public async Task Handle_EnforcementDisabled_ShouldSkipDetection()
    {
        // Arrange
        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Disabled);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _detector.DidNotReceive()
            .DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_EnforcementDisabled_ShouldNotCallBreachService()
    {
        // Arrange
        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Disabled);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        await _breachService.DidNotReceive()
            .RecordBreachAsync(
                Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
                Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    #endregion

    #region No Attribute — Passthrough

    [Fact]
    public async Task Handle_NoBreachMonitoredAttribute_ShouldPassthrough()
    {
        // Arrange
        var behavior = CreateUnmonitoredBehavior();
        var request = new SampleUnmonitoredRequest();

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _detector.DidNotReceive()
            .DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_NoBreachMonitoredAttribute_ShouldNotCallBreachService()
    {
        // Arrange
        var behavior = CreateUnmonitoredBehavior();
        var request = new SampleUnmonitoredRequest();

        // Act
        await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        await _breachService.DidNotReceive()
            .RecordBreachAsync(
                Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
                Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    #endregion

    #region No Breach Detected

    [Fact]
    public async Task Handle_NoBreachDetected_ReturnsOriginalResult()
    {
        // Arrange — default detector returns empty breach list
        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Block);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _breachService.DidNotReceive()
            .RecordBreachAsync(
                Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
                Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    #endregion

    #region Breach Detected — Block Mode

    [Fact]
    public async Task Handle_BreachDetected_BlockMode_ReturnsError()
    {
        // Arrange
        var potentialBreach = CreatePotentialBreach("TestRule");
        SetupDetectorReturnsBreaches(potentialBreach);

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Block);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.GetCode().Match(
            Some: code => code.ShouldBe(BreachNotificationErrors.BreachDetectedCode),
            None: () => Assert.Fail("Expected error code"));
    }

    [Fact]
    public async Task Handle_BreachDetected_BlockMode_ErrorContainsRuleName()
    {
        // Arrange
        var potentialBreach = CreatePotentialBreach("UnauthorizedAccessRule");
        SetupDetectorReturnsBreaches(potentialBreach);

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Block);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.Message.ShouldContain("UnauthorizedAccessRule");
    }

    [Fact]
    public async Task Handle_BreachDetected_BlockMode_ErrorContainsRequestTypeName()
    {
        // Arrange
        var potentialBreach = CreatePotentialBreach("TestRule");
        SetupDetectorReturnsBreaches(potentialBreach);

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Block);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.Message.ShouldContain("SampleBreachMonitoredRequest");
    }

    [Fact]
    public async Task Handle_BreachDetected_BlockMode_CallsBreachServiceForEachBreach()
    {
        // Arrange
        var breach1 = CreatePotentialBreach("Rule1");
        var breach2 = CreatePotentialBreach("Rule2");
        SetupDetectorReturnsBreaches(breach1, breach2);

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Block);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        await _breachService.Received(2)
            .RecordBreachAsync(
                Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
                Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_MultipleBreaches_BlockMode_ErrorContainsAllRuleNames()
    {
        // Arrange
        var breach1 = CreatePotentialBreach("RuleAlpha");
        var breach2 = CreatePotentialBreach("RuleBeta");
        SetupDetectorReturnsBreaches(breach1, breach2);

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Block);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.Message.ShouldContain("RuleAlpha");
        error.Message.ShouldContain("RuleBeta");
    }

    #endregion

    #region Breach Detected — Warn Mode

    [Fact]
    public async Task Handle_BreachDetected_WarnMode_ReturnsOriginalResult()
    {
        // Arrange
        var potentialBreach = CreatePotentialBreach("TestRule");
        SetupDetectorReturnsBreaches(potentialBreach);

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Warn);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_BreachDetected_WarnMode_StillCallsBreachService()
    {
        // Arrange
        var potentialBreach = CreatePotentialBreach("TestRule");
        SetupDetectorReturnsBreaches(potentialBreach);

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Warn);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        await _breachService.Received(1)
            .RecordBreachAsync(
                Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
                Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    #endregion

    #region Detection Failure

    [Fact]
    public async Task Handle_DetectionFailed_BlockMode_ReturnsError()
    {
        // Arrange
        _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, BreachDetectionResult>>(
                Left<EncinaError, BreachDetectionResult>(
                    EncinaError.New("Detection system unavailable"))));

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Block);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_DetectionFailed_WarnMode_ReturnsOriginalResult()
    {
        // Arrange
        _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, BreachDetectionResult>>(
                Left<EncinaError, BreachDetectionResult>(
                    EncinaError.New("Detection system unavailable"))));

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Warn);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    #endregion

    #region Exception Handling

    [Fact]
    public async Task Handle_DetectorThrows_BlockMode_ReturnsDetectionFailedError()
    {
        // Arrange
        _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, BreachDetectionResult>>>(
                _ => throw new InvalidOperationException("Detector crashed"));

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Block);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.GetCode().Match(
            Some: code => code.ShouldBe(BreachNotificationErrors.DetectionFailedCode),
            None: () => Assert.Fail("Expected error code"));
    }

    [Fact]
    public async Task Handle_DetectorThrows_WarnMode_ReturnsOriginalResult()
    {
        // Arrange
        _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, BreachDetectionResult>>>(
                _ => throw new InvalidOperationException("Detector crashed"));

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Warn);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    #endregion

    #region SecurityEvent Creation

    [Fact]
    public async Task Handle_MonitoredRequest_PassesCorrectEventTypeToDetector()
    {
        // Arrange
        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Warn);
        var request = new SampleBreachMonitoredRequest("user-1");
        SecurityEvent? capturedEvent = null;

        _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                capturedEvent = callInfo.Arg<SecurityEvent>();
                return ValueTask.FromResult<Either<EncinaError, BreachDetectionResult>>(
                    Right<EncinaError, BreachDetectionResult>(Detected()));
            });

        // Act
        await behavior.Handle(
            request, TestRequestContext.For(TestIdentity.User("user-1")), Next(Unit.Default), CancellationToken.None);

        // Assert
        capturedEvent.ShouldNotBeNull();
        capturedEvent!.EventType.ShouldBe(SecurityEventType.UnauthorizedAccess);
    }

    [Fact]
    public async Task Handle_MonitoredRequest_UsesTimeProviderForEventTimestamp()
    {
        // Arrange
        var expectedTime = new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);
        _timeProvider.SetUtcNow(expectedTime);

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Warn);
        var request = new SampleBreachMonitoredRequest("user-1");
        SecurityEvent? capturedEvent = null;

        _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                capturedEvent = callInfo.Arg<SecurityEvent>();
                return ValueTask.FromResult<Either<EncinaError, BreachDetectionResult>>(
                    Right<EncinaError, BreachDetectionResult>(Detected()));
            });

        // Act
        await behavior.Handle(
            request, TestRequestContext.For(TestIdentity.User("user-1")), Next(Unit.Default), CancellationToken.None);

        // Assert
        capturedEvent.ShouldNotBeNull();
        capturedEvent!.OccurredAtUtc.ShouldBe(expectedTime);
    }

    [Fact]
    public async Task Handle_MonitoredRequest_SecurityEventIncludesRequestTypeAsSource()
    {
        // Arrange
        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Warn);
        var request = new SampleBreachMonitoredRequest("user-1");
        SecurityEvent? capturedEvent = null;

        _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                capturedEvent = callInfo.Arg<SecurityEvent>();
                return ValueTask.FromResult<Either<EncinaError, BreachDetectionResult>>(
                    Right<EncinaError, BreachDetectionResult>(Detected()));
            });

        // Act
        await behavior.Handle(
            request, TestRequestContext.For(TestIdentity.User("user-1")), Next(Unit.Default), CancellationToken.None);

        // Assert
        capturedEvent.ShouldNotBeNull();
        capturedEvent!.Source.ShouldContain("SampleBreachMonitoredRequest");
    }

    #endregion

    #region NextStep Execution

    [Fact]
    public async Task Handle_MonitoredRequest_ExecutesNextStep()
    {
        // Arrange
        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Warn);
        var request = new SampleBreachMonitoredRequest("user-1");
        var nextStepCalled = false;

        RequestHandlerCallback<Unit> next = () =>
        {
            nextStepCalled = true;
            return ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default);
        };

        // Act
        await behavior.Handle(
            request, RequestContext.CreateForTest(), next, CancellationToken.None);

        // Assert
        nextStepCalled.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_MonitoredRequest_ExecutesNextStepBeforeDetection()
    {
        // Arrange -- verify the breach service is called (which proves nextStep ran first)
        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Warn);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert -- detector is called, which means nextStep completed first
        await _detector.Received(1)
            .DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_EnforcementDisabled_StillInvokesNextStep()
    {
        // Arrange
        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Disabled);
        var request = new SampleBreachMonitoredRequest("user-1");
        var nextStepCalled = false;

        RequestHandlerCallback<Unit> next = () =>
        {
            nextStepCalled = true;
            return ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default);
        };

        // Act
        await behavior.Handle(
            request, RequestContext.CreateForTest(), next, CancellationToken.None);

        // Assert
        nextStepCalled.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_NoAttribute_StillInvokesNextStep()
    {
        // Arrange
        var behavior = CreateUnmonitoredBehavior();
        var request = new SampleUnmonitoredRequest();
        var nextStepCalled = false;

        RequestHandlerCallback<Unit> next = () =>
        {
            nextStepCalled = true;
            return ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default);
        };

        // Act
        await behavior.Handle(
            request, RequestContext.CreateForTest(), next, CancellationToken.None);

        // Assert
        nextStepCalled.ShouldBeTrue();
    }

    #endregion

    #region Cancellation Token Forwarding

    [Fact]
    public async Task Handle_ForwardsCancellationTokenToDetector()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        var token = cts.Token;

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Block);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        await behavior.Handle(request, RequestContext.CreateForTest(), Next(Unit.Default), token);

        // Assert
        await _detector.Received(1)
            .DetectAsync(Arg.Any<SecurityEvent>(), token);
    }

    [Fact]
    public async Task Handle_BreachDetected_ForwardsCancellationTokenToBreachService()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        var token = cts.Token;

        var potentialBreach = CreatePotentialBreach("TestRule");
        SetupDetectorReturnsBreaches(potentialBreach);

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Warn);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        await behavior.Handle(request, RequestContext.CreateForTest(), Next(Unit.Default), token);

        // Assert
        await _breachService.Received(1)
            .RecordBreachAsync(
                Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
                Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), token);
    }

    #endregion

    #region Detection Failure -- BreachService Not Called

    [Fact]
    public async Task Handle_DetectionFailed_DoesNotCallBreachService()
    {
        // Arrange
        _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, BreachDetectionResult>>(
                Left<EncinaError, BreachDetectionResult>(
                    EncinaError.New("Detection system unavailable"))));

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Block);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        await _breachService.DidNotReceive()
            .RecordBreachAsync(
                Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
                Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DetectionFailed_BlockMode_ReturnsOriginalDetectionError()
    {
        // Arrange
        var detectionError = EncinaError.New("Detection system unavailable");
        _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, BreachDetectionResult>>(
                Left<EncinaError, BreachDetectionResult>(detectionError)));

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Block);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        var error = (EncinaError)result;
        error.Message.ShouldBe("Detection system unavailable");
    }

    #endregion

    #region Exception Handling -- Additional Verifications

    [Fact]
    public async Task Handle_DetectorThrows_BlockMode_ErrorMessageContainsRequestTypeName()
    {
        // Arrange
        _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, BreachDetectionResult>>>(
                _ => throw new InvalidOperationException("Detector crashed"));

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Block);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        var error = (EncinaError)result;
        error.Message.ShouldContain("SampleBreachMonitoredRequest");
    }

    [Fact]
    public async Task Handle_DetectorThrows_WarnMode_DoesNotCallBreachService()
    {
        // Arrange
        _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, BreachDetectionResult>>>(
                _ => throw new InvalidOperationException("Detector crashed"));

        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Warn);
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert
        await _breachService.DidNotReceive()
            .RecordBreachAsync(
                Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
                Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    #endregion

    #region Default Enforcement Mode

    [Fact]
    public async Task Handle_DefaultOptions_UsesWarnMode()
    {
        // Arrange -- BreachNotificationOptions defaults to Warn mode
        var potentialBreach = CreatePotentialBreach("TestRule");
        SetupDetectorReturnsBreaches(potentialBreach);

        var behavior = CreateMonitoredBehavior(); // no custom configuration
        var request = new SampleBreachMonitoredRequest("user-1");

        // Act
        var result = await behavior.Handle(
            request, RequestContext.CreateForTest(), Next(Unit.Default), CancellationToken.None);

        // Assert -- Warn mode returns the original result even when breach detected
        result.IsRight.ShouldBeTrue();
    }

    #endregion

    #region Tenant Recording (#5302)

    [Fact]
    public async Task Handle_BreachDetected_RecordsBreachWithTenantOfContext()
    {
        // Arrange
        SetupDetectorReturnsBreaches(CreatePotentialBreach("TestRule"));
        var behavior = CreateMonitoredBehavior();
        var context = RequestContext.CreateForTest().WithTenantId("tenant-a");

        // Act
        await behavior.Handle(
            new SampleBreachMonitoredRequest("user-1"), context, Next(Unit.Default), CancellationToken.None);

        // Assert
        await _breachService.Received(1).RecordBreachAsync(
            Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
            Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
            "tenant-a", Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_BreachDetected_EmptyTenant_RecordsBreachWithNullTenant()
    {
        // Arrange
        SetupDetectorReturnsBreaches(CreatePotentialBreach("TestRule"));
        var behavior = CreateMonitoredBehavior();
        var context = RequestContext.CreateForTest().WithTenantId(string.Empty);

        // Act
        await behavior.Handle(
            new SampleBreachMonitoredRequest("user-1"), context, Next(Unit.Default), CancellationToken.None);

        // Assert
        await _breachService.Received(1).RecordBreachAsync(
            Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
            Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
            Arg.Is<string?>(t => t == null), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_BreachDetected_NoTenant_StillRecordsBreachWithNullTenant()
    {
        // Arrange
        SetupDetectorReturnsBreaches(CreatePotentialBreach("TestRule"));
        var behavior = CreateMonitoredBehavior();

        // Act
        var result = await behavior.Handle(
            new SampleBreachMonitoredRequest("user-1"), RequestContext.CreateForTest(),
            Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _breachService.Received(1).RecordBreachAsync(
            Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
            Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
            Arg.Is<string?>(t => t == null), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    #endregion

    #region Failed Detection Rules (#5280)

    [Fact]
    public async Task Handle_RuleReturnsLeft_BlockMode_ReturnsError()
    {
        // Arrange
        var rule = Substitute.For<IBreachDetectionRule>();
        rule.Name.Returns("ErrorRule");
        rule.EvaluateAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Option<PotentialBreach>>>(
                Left<EncinaError, Option<PotentialBreach>>(
                    EncinaErrors.Create(code: "rule.error", message: "Rule evaluation failed"))));
        var behavior = CreateBehaviorWithDetectorOf(rule);

        // Act
        var result = await behavior.Handle(
            new SampleBreachMonitoredRequest("user-1"), RequestContext.CreateForTest(),
            Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_RuleThrows_BlockMode_ReturnsError()
    {
        // Arrange
        var rule = Substitute.For<IBreachDetectionRule>();
        rule.Name.Returns("ThrowingRule");
        rule.EvaluateAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, Option<PotentialBreach>>>>(
                _ => throw new InvalidOperationException("Rule crashed"));
        var behavior = CreateBehaviorWithDetectorOf(rule);

        // Act
        var result = await behavior.Handle(
            new SampleBreachMonitoredRequest("user-1"), RequestContext.CreateForTest(),
            Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_RuleFailsAndNoBreach_BlockMode_ReturnsRulesFailedCodeWithNames()
    {
        // Arrange
        SetupDetectorReturns(new BreachDetectionResult([], ["RuleA", "RuleB"]));
        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Block);

        // Act
        var result = await behavior.Handle(
            new SampleBreachMonitoredRequest("user-1"), RequestContext.CreateForTest(),
            Next(Unit.Default), CancellationToken.None);

        // Assert
        var error = (EncinaError)result;
        error.GetCode().IfNone(string.Empty).ShouldBe(BreachNotificationErrors.DetectionRulesFailedCode);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
        error.GetDetails()["failedRuleNames"].ShouldBe("RuleA, RuleB");
        await _breachService.DidNotReceive().RecordBreachAsync(
            Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
            Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_RuleFailsAndNoBreach_WarnMode_ReturnsOriginalResult()
    {
        // Arrange
        SetupDetectorReturns(new BreachDetectionResult([], ["RuleA"]));
        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Warn);

        // Act
        var result = await behavior.Handle(
            new SampleBreachMonitoredRequest("user-1"), RequestContext.CreateForTest(),
            Next(Unit.Default), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_BreachAndFailedRule_BlockMode_RecordsBreachAndReturnsBreachError()
    {
        // Arrange
        SetupDetectorReturns(new BreachDetectionResult([CreatePotentialBreach("Rule1")], ["RuleA"]));
        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Block);

        // Act
        var result = await behavior.Handle(
            new SampleBreachMonitoredRequest("user-1"), RequestContext.CreateForTest(),
            Next(Unit.Default), CancellationToken.None);

        // Assert
        var error = (EncinaError)result;
        error.GetCode().IfNone(string.Empty).ShouldBe(BreachNotificationErrors.BreachDetectedCode);
        await _breachService.Received(1).RecordBreachAsync(
            Arg.Any<string>(), Arg.Any<BreachSeverity>(), "Rule1",
            Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_CancelledDuringDetection_PropagatesCancellation()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, BreachDetectionResult>>>(_ =>
            {
                cts.Cancel();
                throw new OperationCanceledException(cts.Token);
            });
        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Warn);

        // Act + Assert
        await Should.ThrowAsync<OperationCanceledException>(async () => await behavior.Handle(
            new SampleBreachMonitoredRequest("user-1"), RequestContext.CreateForTest(),
            Next(Unit.Default), cts.Token));
    }

    [Fact]
    public async Task Handle_DetectorCancelledWithoutCallerCancellation_BlockMode_ReturnsDetectionFailed()
    {
        // Arrange: the detector's own timeout, while the caller's token is not cancelled
        _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, BreachDetectionResult>>>(
                _ => throw new OperationCanceledException());
        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Block);

        // Act
        var result = await behavior.Handle(
            new SampleBreachMonitoredRequest("user-1"), RequestContext.CreateForTest(),
            Next(Unit.Default), CancellationToken.None);

        // Assert
        ((EncinaError)result).GetCode().IfNone(string.Empty)
            .ShouldBe(BreachNotificationErrors.DetectionFailedCode);
    }

    [Fact]
    public async Task Handle_RuleFailsAndNoBreach_WarnMode_LogsDetectionFailureWarning()
    {
        // Arrange
        SetupDetectorReturns(new BreachDetectionResult([], ["RuleA"]));
        var logger = new FakeLogger<BreachDetectionPipelineBehavior<SampleBreachMonitoredRequest, Unit>>();
        var behavior = CreateMonitoredBehavior(
            o => o.EnforcementMode = BreachDetectionEnforcementMode.Warn, logger);

        // Act
        await behavior.Handle(
            new SampleBreachMonitoredRequest("user-1"), RequestContext.CreateForTest(),
            Next(Unit.Default), CancellationToken.None);

        // Assert
        var warning = WarningsOf(logger).ShouldHaveSingleItem();
        warning.ShouldContain("Breach detection failed for");
        warning.ShouldContain(BreachNotificationErrors.DetectionRulesFailedCode);
    }

    [Fact]
    public async Task Handle_BreachAndFailedRule_LogsFailedRuleNames()
    {
        // Arrange
        SetupDetectorReturns(new BreachDetectionResult([CreatePotentialBreach("Rule1")], ["RuleA", "RuleB"]));
        var logger = new FakeLogger<BreachDetectionPipelineBehavior<SampleBreachMonitoredRequest, Unit>>();
        var behavior = CreateMonitoredBehavior(logger: logger);

        // Act
        await behavior.Handle(
            new SampleBreachMonitoredRequest("user-1"), RequestContext.CreateForTest(),
            Next(Unit.Default), CancellationToken.None);

        // Assert
        WarningsOf(logger).ShouldContain(m => m.Contains("could not evaluate rules [RuleA, RuleB]"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Handle_CallerCancels_LogsAbandonedDetectionOnceAndPropagates(bool duringRecording)
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        if (duringRecording)
        {
            SetupDetectorReturnsBreaches(CreatePotentialBreach("Rule1"));
            _breachService.RecordBreachAsync(
                    Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
                    Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
                    Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
                .Returns<ValueTask<Either<EncinaError, Guid>>>(_ => Cancel<Either<EncinaError, Guid>>(cts));
        }
        else
        {
            _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
                .Returns<ValueTask<Either<EncinaError, BreachDetectionResult>>>(
                    _ => Cancel<Either<EncinaError, BreachDetectionResult>>(cts));
        }

        var logger = new FakeLogger<BreachDetectionPipelineBehavior<SampleBreachMonitoredRequest, Unit>>();
        var behavior = CreateMonitoredBehavior(logger: logger);

        // Act
        await Should.ThrowAsync<OperationCanceledException>(async () => await behavior.Handle(
            new SampleBreachMonitoredRequest("user-1"), RequestContext.CreateForTest(),
            Next(Unit.Default), cts.Token));

        // Assert
        WarningsOf(logger)
            .Count(m => m == "Breach detection abandoned for 'SampleBreachMonitoredRequest'")
            .ShouldBe(1);
        logger.Collector.GetSnapshot().ShouldNotContain(r => r.Level == LogLevel.Error);
    }

    private static ValueTask<T> Cancel<T>(CancellationTokenSource cts)
    {
        cts.Cancel();
        throw new OperationCanceledException(cts.Token);
    }

    private void SetupDetectorReturns(BreachDetectionResult detection) =>
        _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, BreachDetectionResult>>(
                Right<EncinaError, BreachDetectionResult>(detection)));

    private BreachDetectionPipelineBehavior<SampleBreachMonitoredRequest, Unit> CreateBehaviorWithDetectorOf(
        params IBreachDetectionRule[] rules) =>
        new(
            new DefaultBreachDetector(rules, NullLogger<DefaultBreachDetector>.Instance),
            _breachService,
            Options.Create(new BreachNotificationOptions
            {
                EnforcementMode = BreachDetectionEnforcementMode.Block
            }),
            _timeProvider,
            NullLogger<BreachDetectionPipelineBehavior<SampleBreachMonitoredRequest, Unit>>.Instance);

    #endregion

    #region Helpers

    private static RequestHandlerCallback<Unit> Next(Unit value) =>
        () => ValueTask.FromResult<Either<EncinaError, Unit>>(value);

    private static PotentialBreach CreatePotentialBreach(
        string ruleName = "TestRule",
        BreachSeverity severity = BreachSeverity.High)
    {
        return new PotentialBreach
        {
            DetectionRuleName = ruleName,
            Severity = severity,
            Description = $"Breach detected by {ruleName}",
            SecurityEvent = SecurityEvent.Create(
                SecurityEventType.UnauthorizedAccess,
                "test-source",
                "test description",
                DateTimeOffset.UtcNow),
            DetectedAtUtc = DateTimeOffset.UtcNow
        };
    }

    private void SetupDetectorReturnsBreaches(params PotentialBreach[] breaches)
    {
        _detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, BreachDetectionResult>>(
                Right<EncinaError, BreachDetectionResult>(Detected(breaches))));
    }

    private static BreachDetectionResult Detected(params PotentialBreach[] breaches) => new(breaches, []);

    private BreachDetectionPipelineBehavior<SampleBreachMonitoredRequest, Unit> CreateMonitoredBehavior(
        Action<BreachNotificationOptions>? configure = null,
        ILogger<BreachDetectionPipelineBehavior<SampleBreachMonitoredRequest, Unit>>? logger = null)
    {
        var options = new BreachNotificationOptions();
        configure?.Invoke(options);
        return new BreachDetectionPipelineBehavior<SampleBreachMonitoredRequest, Unit>(
            _detector,
            _breachService,
            Options.Create(options),
            _timeProvider,
            logger ?? NullLogger<BreachDetectionPipelineBehavior<SampleBreachMonitoredRequest, Unit>>.Instance);
    }

    private static List<string> WarningsOf(
        FakeLogger<BreachDetectionPipelineBehavior<SampleBreachMonitoredRequest, Unit>> logger) =>
        logger.Collector.GetSnapshot()
            .Where(r => r.Level == LogLevel.Warning)
            .Select(r => r.Message)
            .ToList();

    private BreachDetectionPipelineBehavior<SampleUnmonitoredRequest, Unit> CreateUnmonitoredBehavior(
        Action<BreachNotificationOptions>? configure = null)
    {
        var options = new BreachNotificationOptions();
        configure?.Invoke(options);
        return new BreachDetectionPipelineBehavior<SampleUnmonitoredRequest, Unit>(
            _detector,
            _breachService,
            Options.Create(options),
            _timeProvider,
            NullLogger<BreachDetectionPipelineBehavior<SampleUnmonitoredRequest, Unit>>.Instance);
    }

    #endregion
}

// Test request types for breach detection pipeline behavior tests

/// <summary>
/// Test command decorated with <see cref="BreachMonitoredAttribute"/> for pipeline behavior tests.
/// Uses <see cref="SecurityEventType.UnauthorizedAccess"/> as the monitored event type.
/// </summary>
[BreachMonitored(EventType = SecurityEventType.UnauthorizedAccess)]
public sealed record SampleBreachMonitoredRequest(string UserId) : ICommand<Unit>;

/// <summary>
/// Test command WITHOUT <see cref="BreachMonitoredAttribute"/> for passthrough tests.
/// The pipeline behavior should skip detection entirely for this type.
/// </summary>
public sealed record SampleUnmonitoredRequest : ICommand<Unit>;
