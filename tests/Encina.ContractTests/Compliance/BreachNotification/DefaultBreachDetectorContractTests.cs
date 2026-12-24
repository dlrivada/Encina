#pragma warning disable CA2012

using Encina.Compliance.BreachNotification;
using Encina.Compliance.BreachNotification.Detection;
using Encina.Compliance.BreachNotification.Model;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

namespace Encina.ContractTests.Compliance.BreachNotification;

/// <summary>
/// Contract tests verifying <see cref="DefaultBreachDetector"/> behavioral contract:
/// detection with no rules returns empty, registered rules are queryable.
/// </summary>
[Trait("Category", "Contract")]
public class DefaultBreachDetectorContractTests
{
    [Fact]
    public async Task Contract_DetectAsync_NoRules_ReturnsEmptyList()
    {
        var detector = new DefaultBreachDetector(
            [],
            NullLogger<DefaultBreachDetector>.Instance);

        var securityEvent = SecurityEvent.Create(
            SecurityEventType.UnauthorizedAccess, "TestSource", "Test event", DateTimeOffset.UtcNow);

        var result = await detector.DetectAsync(securityEvent);

        result.IsRight.ShouldBeTrue();
        result.Match(
            Right: detection =>
            {
                detection.Breaches.ShouldBeEmpty();
                detection.HasFailedRules.ShouldBeFalse();
            },
            Left: _ => throw new InvalidOperationException("Expected Right"));
    }

    [Fact]
    public async Task Contract_DetectAsync_FailingRule_IsNamedAndDetectionStillReturnsRight()
    {
        var rule = Substitute.For<IBreachDetectionRule>();
        rule.Name.Returns("FailingRule");
        rule.EvaluateAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Option<PotentialBreach>>>(
                EncinaErrors.Create(code: "rule.error", message: "Rule evaluation failed")));
        var detector = new DefaultBreachDetector(
            [rule],
            NullLogger<DefaultBreachDetector>.Instance);

        var result = await detector.DetectAsync(SecurityEvent.Create(
            SecurityEventType.UnauthorizedAccess, "TestSource", "Test event", DateTimeOffset.UtcNow));

        ((BreachDetectionResult)result).FailedRuleNames.ShouldBe(["FailingRule"]);
    }

    [Fact]
    public async Task Contract_GetRegisteredRulesAsync_ReturnsRuleNames()
    {
        var detector = new DefaultBreachDetector(
            [],
            NullLogger<DefaultBreachDetector>.Instance);

        var result = await detector.GetRegisteredRulesAsync();

        result.IsRight.ShouldBeTrue();
    }
}
