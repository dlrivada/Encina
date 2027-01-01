#pragma warning disable CA2012 // Use ValueTasks correctly

using Encina.Compliance.BreachNotification;
using Encina.Compliance.BreachNotification.Abstractions;
using Encina.Compliance.BreachNotification.Detection;
using Encina.Compliance.BreachNotification.Model;
using Encina.Messaging.Recoverability;
using Encina.Recoverability;
using Encina.Testing.Identity;
using LanguageExt;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.BreachNotification;

/// <summary>
/// Every error that <see cref="BreachDetectionPipelineBehavior{TRequest, TResponse}"/> returns after the
/// request handler has completed is permanent for recoverability, whatever the rule names say (#5832).
/// </summary>
public class BreachPostHandlerErrorClassificationTests
{
    private readonly DefaultErrorClassifier _classifier = new();

    [Theory]
    [InlineData("ConnectionAnomalyRule")]
    [InlineData("RateLimitAbuseRule")]
    [InlineData("MassDataExfiltrationRule")]
    public void BreachDetected_AnyRuleName_IsPermanent(string ruleName)
    {
        var error = BreachNotificationErrors.BreachDetected("Cmd", ruleName);

        _classifier.Classify(error, null).ShouldBe(ErrorClassification.Permanent);
    }

    [Theory]
    [InlineData("RateLimitAbuseRule")]
    [InlineData("ConnectionAnomalyRule")]
    [InlineData("MassDataExfiltrationRule")]
    public void DetectionRulesFailed_AnyRuleName_IsPermanent(string ruleName)
    {
        var error = BreachNotificationErrors.DetectionRulesFailed("Cmd", [ruleName]);

        _classifier.Classify(error, null).ShouldBe(ErrorClassification.Permanent);
    }

    [Fact]
    public async Task Handle_DetectorThrowsTimeout_ReturnsPermanentError()
    {
        var detector = Substitute.For<IBreachDetector>();
        detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Throws(new TimeoutException("connection timeout"));

        var error = await HandleAndGetErrorAsync(detector);

        error.GetCode().IfNone(string.Empty).ShouldBe(BreachNotificationErrors.DetectionFailedCode);
        _classifier.Classify(error, null).ShouldBe(ErrorClassification.Permanent);
    }

    [Fact]
    public async Task Handle_DetectorReturnsTransientError_ReturnsItAsPermanentKeepingEverythingElse()
    {
        var cause = new TimeoutException("store timeout");
        var original = EncinaErrors.Create(
            "custom.detector_unavailable",
            ErrorCategory.Unavailable,
            "The detection store connection timed out.",
            cause,
            new Dictionary<string, object?> { ["transient"] = true, ["store"] = "events" });

        var error = await HandleAndGetErrorAsync(DetectorReturning(original));

        error.GetCode().IfNone(string.Empty).ShouldBe("custom.detector_unavailable");
        error.GetCategory().ShouldBe(ErrorCategory.Unavailable);
        error.Message.ShouldBe(original.Message);
        error.GetCause().IfNoneUnsafe((Exception?)null).ShouldBeSameAs(cause);
        error.GetDetails()["store"].ShouldBe("events");
        error.GetDetails()["transient"].ShouldBe(false);
        _classifier.Classify(error, null).ShouldBe(ErrorClassification.Permanent);
    }

    [Fact]
    public async Task Handle_DetectorReturnsCodelessError_ReturnsPermanentDetectionFailedCode()
    {
        var error = await HandleAndGetErrorAsync(DetectorReturning(EncinaError.New("network unavailable")));

        error.GetCode().IfNone(string.Empty).ShouldBe(BreachNotificationErrors.DetectionFailedCode);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
        error.Message.ShouldBe("network unavailable");
        _classifier.Classify(error, null).ShouldBe(ErrorClassification.Permanent);
    }

    [Fact]
    public async Task Handle_UnderRecoverability_TransientSoundingRuleName_RunsHandlerAndRecordsBreachOnce()
    {
        var breachService = BreachServiceSubstitute();
        var behavior = BehaviorWithRule("ConnectionAnomalyRule", breachService);
        var recoverability = new RecoverabilityPipelineBehavior<ClassificationMonitoredRequest, Unit>(
            Options.Create(new RecoverabilityOptions
            {
                ImmediateRetries = 3,
                ImmediateRetryDelay = TimeSpan.Zero,
                UseJitter = false
            }),
            NullLogger<RecoverabilityPipelineBehavior<ClassificationMonitoredRequest, Unit>>.Instance);
        var request = new ClassificationMonitoredRequest();
        var context = RequestContext.CreateForTest();
        var handlerRuns = 0;

        var result = await recoverability.Handle(
            request,
            context,
            () => behavior.Handle(
                request,
                context,
                () =>
                {
                    handlerRuns++;
                    return ValueTask.FromResult<Either<EncinaError, Unit>>(unit);
                },
                CancellationToken.None),
            CancellationToken.None);

        GetError(result).GetCode().IfNone(string.Empty).ShouldBe(BreachNotificationErrors.BreachDetectedCode);
        handlerRuns.ShouldBe(1);
        await breachService.ReceivedWithAnyArgs(1).RecordBreachAsync(default!, default, default!, default, default!);
    }

    [Fact]
    public async Task Handle_BlockModeHandlerReturnedTransientLeft_ReplacesItWithPermanentBreachDetected()
    {
        var breachService = BreachServiceSubstitute();
        var behavior = BehaviorWithRule("MassDataExfiltration", breachService);
        var handlerError = EncinaErrors.Create(
            "custom.store_unavailable",
            ErrorCategory.Unavailable,
            "The store connection timed out.",
            details: new Dictionary<string, object?> { [OutboundErrorMetadataKeys.Transient] = true });

        var result = await behavior.Handle(
            new ClassificationMonitoredRequest(),
            RequestContext.CreateForTest(),
            () => ValueTask.FromResult<Either<EncinaError, Unit>>(Left<EncinaError, Unit>(handlerError)),
            CancellationToken.None);

        var error = GetError(result);
        error.GetCode().IfNone(string.Empty).ShouldBe(BreachNotificationErrors.BreachDetectedCode);
        error.GetDetails()[OutboundErrorMetadataKeys.Transient].ShouldBe(false);
        await breachService.ReceivedWithAnyArgs(1).RecordBreachAsync(default!, default, default!, default, default!);
    }

    [Fact]
    public async Task Handle_BlockModeHandlerReturnedTransientLeft_DetectionFails_ReplacesItWithPermanentError()
    {
        var detector = DetectorReturning(BreachNotificationErrors.DetectionFailed("rules unavailable"));
        var handlerError = EncinaErrors.Create(
            "custom.store_unavailable",
            ErrorCategory.Unavailable,
            "The store connection timed out.",
            details: new Dictionary<string, object?> { [OutboundErrorMetadataKeys.Transient] = true });

        var error = await HandleAndGetErrorAsync(detector, Left<EncinaError, Unit>(handlerError));

        error.GetCode().IfNone(string.Empty).ShouldBe(BreachNotificationErrors.DetectionFailedCode);
        error.GetDetails()[OutboundErrorMetadataKeys.Transient].ShouldBe(false);
    }

    private static IBreachNotificationService BreachServiceSubstitute()
    {
        var breachService = Substitute.For<IBreachNotificationService>();
        breachService.RecordBreachAsync(default!, default, default!, default, default!)
            .ReturnsForAnyArgs(ValueTask.FromResult<Either<EncinaError, Guid>>(Guid.NewGuid()));
        return breachService;
    }

    private static BreachDetectionPipelineBehavior<ClassificationMonitoredRequest, Unit> BehaviorWithRule(
        string ruleName,
        IBreachNotificationService breachService) =>
        new(
            new DefaultBreachDetector([new NamedRule(ruleName)], NullLogger<DefaultBreachDetector>.Instance),
            breachService,
            Options.Create(new BreachNotificationOptions
            {
                EnforcementMode = BreachDetectionEnforcementMode.Block
            }),
            new FakeTimeProvider(),
            NullLogger<BreachDetectionPipelineBehavior<ClassificationMonitoredRequest, Unit>>.Instance);

    private static EncinaError GetError(Either<EncinaError, Unit> result) =>
        result.Match(
            Right: _ => throw new ShouldAssertException("Expected an error."),
            Left: e => e);

    private static IBreachDetector DetectorReturning(EncinaError error)
    {
        var detector = Substitute.For<IBreachDetector>();
        detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, BreachDetectionResult>>(
                Left<EncinaError, BreachDetectionResult>(error)));
        return detector;
    }

    private static async Task<EncinaError> HandleAndGetErrorAsync(
        IBreachDetector detector,
        Either<EncinaError, Unit>? handlerResult = null)
    {
        var behavior = new BreachDetectionPipelineBehavior<ClassificationMonitoredRequest, Unit>(
            detector,
            Substitute.For<IBreachNotificationService>(),
            Options.Create(new BreachNotificationOptions
            {
                EnforcementMode = BreachDetectionEnforcementMode.Block
            }),
            new FakeTimeProvider(),
            NullLogger<BreachDetectionPipelineBehavior<ClassificationMonitoredRequest, Unit>>.Instance);

        var result = await behavior.Handle(
            new ClassificationMonitoredRequest(),
            RequestContext.CreateForTest(),
            () => ValueTask.FromResult(handlerResult ?? Right<EncinaError, Unit>(unit)),
            CancellationToken.None);

        return GetError(result);
    }

    private sealed class NamedRule(string name) : IBreachDetectionRule
    {
        public string Name => name;

        public ValueTask<Either<EncinaError, Option<PotentialBreach>>> EvaluateAsync(
            SecurityEvent securityEvent,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(Right<EncinaError, Option<PotentialBreach>>(Some(new PotentialBreach
            {
                DetectionRuleName = name,
                Severity = BreachSeverity.High,
                Description = "Test breach",
                SecurityEvent = securityEvent,
                DetectedAtUtc = securityEvent.OccurredAtUtc
            })));
    }

    [BreachMonitored]
    private sealed record ClassificationMonitoredRequest : IRequest<Unit>;
}
