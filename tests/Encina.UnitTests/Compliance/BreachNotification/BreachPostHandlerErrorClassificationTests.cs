#pragma warning disable CA2012 // Use ValueTasks correctly

using Encina.Compliance.BreachNotification;
using Encina.Compliance.BreachNotification.Abstractions;
using Encina.Compliance.BreachNotification.Model;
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

    private static IBreachDetector DetectorReturning(EncinaError error)
    {
        var detector = Substitute.For<IBreachDetector>();
        detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, BreachDetectionResult>>(
                Left<EncinaError, BreachDetectionResult>(error)));
        return detector;
    }

    private static async Task<EncinaError> HandleAndGetErrorAsync(IBreachDetector detector)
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
            () => ValueTask.FromResult<Either<EncinaError, Unit>>(unit),
            CancellationToken.None);

        return result.Match(
            Right: _ => throw new ShouldAssertException("Expected an error."),
            Left: e => e);
    }

    [BreachMonitored]
    private sealed record ClassificationMonitoredRequest : IRequest<Unit>;
}
