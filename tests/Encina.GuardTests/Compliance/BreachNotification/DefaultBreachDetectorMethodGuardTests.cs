using Encina.Compliance.BreachNotification;
using Encina.Compliance.BreachNotification.Detection;
using Encina.Compliance.BreachNotification.Model;

namespace Encina.GuardTests.Compliance.BreachNotification;

/// <summary>
/// Guard tests for <see cref="DefaultBreachDetector"/> method-level null parameter handling.
/// Constructor guards are covered in <see cref="DefaultBreachDetectorGuardTests"/>.
/// </summary>
public class DefaultBreachDetectorMethodGuardTests
{
    private readonly DefaultBreachDetector _sut;

    public DefaultBreachDetectorMethodGuardTests()
    {
        _sut = new DefaultBreachDetector([], NullLogger<DefaultBreachDetector>.Instance);
    }

    #region DetectAsync

    [Fact]
    public async Task DetectAsync_NullSecurityEvent_ThrowsArgumentNullException()
    {
        var act = async () => await _sut.DetectAsync(null!);

        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("securityEvent");
    }

    #endregion

    #region BreachDetectionResult

    [Fact]
    public void BreachDetectionResult_NullBreaches_ThrowsArgumentNullException()
    {
        var act = () => new BreachDetectionResult(null!, []);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("breaches");
    }

    [Fact]
    public void BreachDetectionResult_NullFailedRuleNames_ThrowsArgumentNullException()
    {
        var act = () => new BreachDetectionResult([], null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("failedRuleNames");
    }

    #endregion

    #region DetectionRulesFailed

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void DetectionRulesFailed_MissingRequestType_Throws(string? requestType)
    {
        var act = () => BreachNotificationErrors.DetectionRulesFailed(requestType!, ["RuleA"]);

        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("requestType");
    }

    [Fact]
    public void DetectionRulesFailed_NullRuleNames_ThrowsArgumentNullException()
    {
        var act = () => BreachNotificationErrors.DetectionRulesFailed("Request", null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("failedRuleNames");
    }

    #endregion

    #region RegisterDetectionRule

    [Fact]
    public void RegisterDetectionRule_NullRule_ThrowsArgumentNullException()
    {
        var act = () => _sut.RegisterDetectionRule(null!);

        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("rule");
    }

    #endregion
}
