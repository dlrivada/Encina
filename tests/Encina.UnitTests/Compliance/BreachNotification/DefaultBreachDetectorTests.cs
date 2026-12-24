#pragma warning disable CA2012 // Use ValueTasks correctly

using Encina.Compliance.BreachNotification;
using Encina.Compliance.BreachNotification.Detection;
using Encina.Compliance.BreachNotification.Model;
using LanguageExt;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.BreachNotification;

/// <summary>
/// Unit tests for <see cref="DefaultBreachDetector"/>.
/// </summary>
public class DefaultBreachDetectorTests
{
    private static SecurityEvent CreateTestEvent(
        SecurityEventType eventType = SecurityEventType.UnauthorizedAccess,
        string source = "test-source",
        string description = "test description")
    {
        return SecurityEvent.Create(eventType, source, description, DateTimeOffset.UtcNow);
    }

    private static DefaultBreachDetector CreateSut(
        IEnumerable<IBreachDetectionRule>? rules = null)
    {
        return new DefaultBreachDetector(
            rules ?? [],
            NullLogger<DefaultBreachDetector>.Instance);
    }

    private static IBreachDetectionRule CreateMatchingRule(
        string name = "TestRule",
        BreachSeverity severity = BreachSeverity.High,
        SecurityEventType matchType = SecurityEventType.UnauthorizedAccess)
    {
        var rule = Substitute.For<IBreachDetectionRule>();
        rule.Name.Returns(name);
        rule.EvaluateAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var evt = callInfo.Arg<SecurityEvent>();
                if (evt.EventType == matchType)
                {
                    var potentialBreach = new PotentialBreach
                    {
                        DetectionRuleName = name,
                        Severity = severity,
                        Description = $"Breach detected by {name}",
                        SecurityEvent = evt,
                        DetectedAtUtc = DateTimeOffset.UtcNow
                    };
                    return ValueTask.FromResult(
                        Right<EncinaError, Option<PotentialBreach>>(Some(potentialBreach)));
                }

                return ValueTask.FromResult(
                    Right<EncinaError, Option<PotentialBreach>>(None));
            });
        return rule;
    }

    private static IBreachDetectionRule CreateNonMatchingRule(string name = "NonMatchingRule")
    {
        var rule = Substitute.For<IBreachDetectionRule>();
        rule.Name.Returns(name);
        rule.EvaluateAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(
                Right<EncinaError, Option<PotentialBreach>>(None)));
        return rule;
    }

    #region DetectAsync Tests

    [Fact]
    public async Task DetectAsync_NoRules_ReturnsEmptyList()
    {
        // Arrange
        var sut = CreateSut(rules: []);
        var securityEvent = CreateTestEvent();

        // Act
        var result = await sut.DetectAsync(securityEvent);

        // Assert
        result.IsRight.ShouldBeTrue();
        var breaches = result.Match(r => r.Breaches, _ => []);
        breaches.ShouldBeEmpty();
    }

    [Fact]
    public async Task DetectAsync_MatchingRule_ReturnsPotentialBreach()
    {
        // Arrange
        var rule = CreateMatchingRule(
            name: "UnauthorizedAccessRule",
            matchType: SecurityEventType.UnauthorizedAccess);
        var sut = CreateSut(rules: [rule]);
        var securityEvent = CreateTestEvent(SecurityEventType.UnauthorizedAccess);

        // Act
        var result = await sut.DetectAsync(securityEvent);

        // Assert
        result.IsRight.ShouldBeTrue();
        var breaches = result.Match(r => r.Breaches, _ => []);
        breaches.Count.ShouldBe(1);
        breaches[0].DetectionRuleName.ShouldBe("UnauthorizedAccessRule");
    }

    [Fact]
    public async Task DetectAsync_NonMatchingRule_ReturnsEmptyList()
    {
        // Arrange
        var rule = CreateNonMatchingRule();
        var sut = CreateSut(rules: [rule]);
        var securityEvent = CreateTestEvent();

        // Act
        var result = await sut.DetectAsync(securityEvent);

        // Assert
        result.IsRight.ShouldBeTrue();
        var breaches = result.Match(r => r.Breaches, _ => []);
        breaches.ShouldBeEmpty();
    }

    [Fact]
    public async Task DetectAsync_RuleThrowsException_ContinuesWithOtherRules()
    {
        // Arrange
        var throwingRule = Substitute.For<IBreachDetectionRule>();
        throwingRule.Name.Returns("ThrowingRule");
        throwingRule.EvaluateAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Throws(new InvalidOperationException("Rule crashed"));

        var workingRule = CreateMatchingRule(
            name: "WorkingRule",
            matchType: SecurityEventType.UnauthorizedAccess);

        var sut = CreateSut(rules: [throwingRule, workingRule]);
        var securityEvent = CreateTestEvent(SecurityEventType.UnauthorizedAccess);

        // Act
        var result = await sut.DetectAsync(securityEvent);

        // Assert
        result.IsRight.ShouldBeTrue();
        var detection = (BreachDetectionResult)result;
        detection.Breaches.Count.ShouldBe(1);
        detection.Breaches[0].DetectionRuleName.ShouldBe("WorkingRule");
        detection.FailedRuleNames.ShouldBe(["ThrowingRule"]);
    }

    [Fact]
    public async Task DetectAsync_MultipleMatchingRules_ReturnsAllBreaches()
    {
        // Arrange
        var rule1 = CreateMatchingRule(
            name: "Rule1",
            matchType: SecurityEventType.UnauthorizedAccess);
        var rule2 = CreateMatchingRule(
            name: "Rule2",
            matchType: SecurityEventType.UnauthorizedAccess);
        var sut = CreateSut(rules: [rule1, rule2]);
        var securityEvent = CreateTestEvent(SecurityEventType.UnauthorizedAccess);

        // Act
        var result = await sut.DetectAsync(securityEvent);

        // Assert
        result.IsRight.ShouldBeTrue();
        var breaches = result.Match(r => r.Breaches, _ => []);
        breaches.Count.ShouldBe(2);
        var ruleNames = breaches.Select(b => b.DetectionRuleName).ToList();
        ruleNames.ShouldContain("Rule1");
        ruleNames.ShouldContain("Rule2");
    }

    [Fact]
    public async Task DetectAsync_RuleReturnsLeft_HandlesGracefully()
    {
        // Arrange
        var errorRule = Substitute.For<IBreachDetectionRule>();
        errorRule.Name.Returns("ErrorRule");
        errorRule.EvaluateAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Option<PotentialBreach>>>(
                Left<EncinaError, Option<PotentialBreach>>(
                    EncinaErrors.Create(code: "rule.error", message: "Rule evaluation failed"))));

        var workingRule = CreateMatchingRule(
            name: "WorkingRule",
            matchType: SecurityEventType.UnauthorizedAccess);

        var sut = CreateSut(rules: [errorRule, workingRule]);
        var securityEvent = CreateTestEvent(SecurityEventType.UnauthorizedAccess);

        // Act
        var result = await sut.DetectAsync(securityEvent);

        // Assert
        result.IsRight.ShouldBeTrue();
        var detection = (BreachDetectionResult)result;
        detection.Breaches.Count.ShouldBe(1);
        detection.Breaches[0].DetectionRuleName.ShouldBe("WorkingRule");
        detection.FailedRuleNames.ShouldBe(["ErrorRule"]);
        detection.HasFailedRules.ShouldBeTrue();
    }

    [Fact]
    public async Task DetectAsync_RuleCancelledWithoutCallerCancellation_ListsRuleAsFailed()
    {
        // Arrange: the rule's own timeout, while the caller's token is not cancelled
        var timingOutRule = Substitute.For<IBreachDetectionRule>();
        timingOutRule.Name.Returns("TimingOutRule");
        timingOutRule.EvaluateAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, Option<PotentialBreach>>>>(
                _ => throw new OperationCanceledException());
        var sut = CreateSut(rules: [timingOutRule]);

        // Act
        var result = await sut.DetectAsync(CreateTestEvent(), CancellationToken.None);

        // Assert
        var detection = (BreachDetectionResult)result;
        detection.HasFailedRules.ShouldBeTrue();
        detection.FailedRuleNames.ShouldBe(["TimingOutRule"]);
    }

    [Fact]
    public async Task DetectAsync_CancelledWhileRuleRuns_PropagatesCancellation()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        var cancellingRule = Substitute.For<IBreachDetectionRule>();
        cancellingRule.Name.Returns("CancellingRule");
        cancellingRule.EvaluateAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, Option<PotentialBreach>>>>(_ =>
            {
                cts.Cancel();
                throw new OperationCanceledException(cts.Token);
            });
        var sut = CreateSut(rules: [cancellingRule]);

        // Act + Assert
        await Should.ThrowAsync<OperationCanceledException>(
            async () => await sut.DetectAsync(CreateTestEvent(), cts.Token));
    }

    [Fact]
    public async Task DetectAsync_BreachFoundThenCallerCancels_PropagatesCancellation()
    {
        // Arrange: whichever rule is evaluated first finds a breach, the next one is cancelled
        using var cts = new CancellationTokenSource();
        var evaluations = 0;
        IBreachDetectionRule CreateRule(string name)
        {
            var rule = Substitute.For<IBreachDetectionRule>();
            rule.Name.Returns(name);
            rule.EvaluateAsync(Arg.Any<SecurityEvent>(), Arg.Any<CancellationToken>())
                .Returns(callInfo =>
                {
                    if (++evaluations == 1)
                    {
                        return CreateMatchingRule(name).EvaluateAsync(
                            callInfo.Arg<SecurityEvent>(), CancellationToken.None);
                    }

                    cts.Cancel();
                    throw new OperationCanceledException(cts.Token);
                });
            return rule;
        }

        var sut = CreateSut(rules: [CreateRule("FirstRule"), CreateRule("SecondRule")]);

        // Act + Assert
        await Should.ThrowAsync<OperationCanceledException>(
            async () => await sut.DetectAsync(CreateTestEvent(), cts.Token));
        evaluations.ShouldBe(2);
    }

    #endregion

    #region RegisterDetectionRule Tests

    [Fact]
    public async Task RegisterDetectionRule_NewRule_AddsSuccessfully()
    {
        // Arrange
        var sut = CreateSut(rules: []);
        var rule = CreateMatchingRule(
            name: "DynamicRule",
            matchType: SecurityEventType.DataExfiltration);

        // Act
        sut.RegisterDetectionRule(rule);

        // Assert — verify by detecting with it
        var securityEvent = CreateTestEvent(SecurityEventType.DataExfiltration);
        var result = await sut.DetectAsync(securityEvent);
        result.IsRight.ShouldBeTrue();
        var breaches = result.Match(r => r.Breaches, _ => []);
        breaches.Count.ShouldBe(1);
        breaches[0].DetectionRuleName.ShouldBe("DynamicRule");
    }

    [Fact]
    public async Task RegisterDetectionRule_DuplicateName_ReplacesExisting()
    {
        // Arrange
        var originalRule = CreateMatchingRule(
            name: "SameNameRule",
            severity: BreachSeverity.Low,
            matchType: SecurityEventType.UnauthorizedAccess);
        var sut = CreateSut(rules: [originalRule]);

        var replacementRule = CreateMatchingRule(
            name: "SameNameRule",
            severity: BreachSeverity.Critical,
            matchType: SecurityEventType.UnauthorizedAccess);

        // Act
        sut.RegisterDetectionRule(replacementRule);

        // Assert
        var securityEvent = CreateTestEvent(SecurityEventType.UnauthorizedAccess);
        var result = await sut.DetectAsync(securityEvent);
        result.IsRight.ShouldBeTrue();
        var breaches = result.Match(r => r.Breaches, _ => []);
        breaches.Count.ShouldBe(1);

        // Only one rule with that name should exist (replacement, not duplicate)
        var rulesResult = await sut.GetRegisteredRulesAsync();
        var ruleNames = rulesResult.Match(r => r, _ => []);
        ruleNames.Count(n => n == "SameNameRule").ShouldBe(1);
    }

    #endregion

    #region GetRegisteredRulesAsync Tests

    [Fact]
    public async Task GetRegisteredRulesAsync_ReturnsAllRuleNames()
    {
        // Arrange
        var rule1 = CreateMatchingRule(name: "RuleAlpha");
        var rule2 = CreateMatchingRule(name: "RuleBeta");
        var rule3 = CreateMatchingRule(name: "RuleGamma");
        var sut = CreateSut(rules: [rule1, rule2, rule3]);

        // Act
        var result = await sut.GetRegisteredRulesAsync();

        // Assert
        result.IsRight.ShouldBeTrue();
        var ruleNames = result.Match(r => r, _ => []);
        ruleNames.Count.ShouldBe(3);
        ruleNames.ShouldContain("RuleAlpha");
        ruleNames.ShouldContain("RuleBeta");
        ruleNames.ShouldContain("RuleGamma");
    }

    #endregion
}
