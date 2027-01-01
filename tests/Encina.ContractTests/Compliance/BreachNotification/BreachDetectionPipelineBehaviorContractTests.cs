#pragma warning disable CA2012

using Encina.Compliance.BreachNotification;
using Encina.Compliance.BreachNotification.Abstractions;
using Encina.Compliance.BreachNotification.Detection;
using Encina.Compliance.BreachNotification.Model;
using Encina.Recoverability;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using static LanguageExt.Prelude;

namespace Encina.ContractTests.Compliance.BreachNotification;

/// <summary>
/// Contract tests verifying <see cref="BreachDetectionPipelineBehavior{TRequest, TResponse}"/>
/// behavior contract: disabled mode skips detection, no attribute skips detection.
/// These tests exercise the actual pipeline behavior implementation.
/// </summary>
[Trait("Category", "Contract")]
public class BreachDetectionPipelineBehaviorContractTests
{
    private sealed record PlainCommand(string Data) : IRequest<Unit>;

    [BreachMonitored(EventType = SecurityEventType.UnauthorizedAccess)]
    private sealed record MonitoredCommand(string Data) : IRequest<Unit>;

    [Fact]
    public async Task Contract_CallerCancelsDuringDetection_PropagatesCancellation()
    {
        using var cts = new CancellationTokenSource();
        var detector = Substitute.For<IBreachDetector>();
        detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, BreachDetectionResult>>>(_ =>
            {
                cts.Cancel();
                throw new OperationCanceledException(cts.Token);
            });

        var behavior = new BreachDetectionPipelineBehavior<MonitoredCommand, Unit>(
            detector,
            Substitute.For<IBreachNotificationService>(),
            Options.Create(new BreachNotificationOptions
            {
                EnforcementMode = BreachDetectionEnforcementMode.Warn
            }),
            TimeProvider.System,
            NullLogger<BreachDetectionPipelineBehavior<MonitoredCommand, Unit>>.Instance);

        await Should.ThrowAsync<OperationCanceledException>(async () => await behavior.Handle(
            new MonitoredCommand("test"),
            Substitute.For<IRequestContext>(),
            () => ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default),
            cts.Token));
    }

    [Fact]
    public async Task Contract_BlockMode_FailedRuleWithoutBreach_ReturnsDetectionRulesFailed()
    {
        var rule = Substitute.For<IBreachDetectionRule>();
        rule.Name.Returns("FailingRule");
        rule.EvaluateAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Option<PotentialBreach>>>(
                EncinaErrors.Create(code: "rule.error", message: "Rule evaluation failed")));

        var behavior = new BreachDetectionPipelineBehavior<MonitoredCommand, Unit>(
            new DefaultBreachDetector([rule], NullLogger<DefaultBreachDetector>.Instance),
            Substitute.For<IBreachNotificationService>(),
            Options.Create(new BreachNotificationOptions
            {
                EnforcementMode = BreachDetectionEnforcementMode.Block
            }),
            TimeProvider.System,
            NullLogger<BreachDetectionPipelineBehavior<MonitoredCommand, Unit>>.Instance);

        var result = await behavior.Handle(
            new MonitoredCommand("test"),
            Substitute.For<IRequestContext>(),
            () => ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default),
            CancellationToken.None);

        ((EncinaError)result).GetCode().IfNone(string.Empty)
            .ShouldBe(BreachNotificationErrors.DetectionRulesFailedCode);
    }

    [Fact]
    public async Task Contract_BlockMode_DetectorError_ReturnsItAsPermanent()
    {
        var detector = Substitute.For<IBreachDetector>();
        detector.DetectAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, BreachDetectionResult>>(
                EncinaErrors.Create(code: "detector.unavailable", message: "Store connection lost")));
        var behavior = new BreachDetectionPipelineBehavior<MonitoredCommand, Unit>(
            detector,
            Substitute.For<IBreachNotificationService>(),
            Options.Create(new BreachNotificationOptions { EnforcementMode = BreachDetectionEnforcementMode.Block }),
            TimeProvider.System,
            NullLogger<BreachDetectionPipelineBehavior<MonitoredCommand, Unit>>.Instance);

        var result = await behavior.Handle(
            new MonitoredCommand("test"),
            Substitute.For<IRequestContext>(),
            () => ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default),
            CancellationToken.None);

        var error = (EncinaError)result;
        error.GetCode().IfNone(string.Empty).ShouldBe("detector.unavailable");
        error.GetDetails()[OutboundErrorMetadataKeys.Transient].ShouldBe(false);
    }

    [Fact]
    public async Task Contract_DisabledMode_ShouldSkipDetectionAndCallNext()
    {
        var options = Options.Create(new BreachNotificationOptions
        {
            EnforcementMode = BreachDetectionEnforcementMode.Disabled
        });

        var behavior = new BreachDetectionPipelineBehavior<PlainCommand, Unit>(
            Substitute.For<IBreachDetector>(),
            Substitute.For<IBreachNotificationService>(),
            options,
            TimeProvider.System,
            NullLogger<BreachDetectionPipelineBehavior<PlainCommand, Unit>>.Instance);

        var nextCalled = false;
        var result = await behavior.Handle(
            new PlainCommand("test"),
            Substitute.For<IRequestContext>(),
            () =>
            {
                nextCalled = true;
                return ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default);
            },
            CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        nextCalled.ShouldBeTrue();
    }

    [Fact]
    public async Task Contract_NoAttribute_ShouldSkipDetectionAndCallNext()
    {
        var options = Options.Create(new BreachNotificationOptions
        {
            EnforcementMode = BreachDetectionEnforcementMode.Block
        });

        var behavior = new BreachDetectionPipelineBehavior<PlainCommand, Unit>(
            Substitute.For<IBreachDetector>(),
            Substitute.For<IBreachNotificationService>(),
            options,
            TimeProvider.System,
            NullLogger<BreachDetectionPipelineBehavior<PlainCommand, Unit>>.Instance);

        var result = await behavior.Handle(
            new PlainCommand("test"),
            Substitute.For<IRequestContext>(),
            () => ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default),
            CancellationToken.None);

        result.IsRight.ShouldBeTrue();
    }
}
