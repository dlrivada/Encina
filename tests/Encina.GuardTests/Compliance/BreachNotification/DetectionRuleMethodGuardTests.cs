using Encina.Compliance.BreachNotification.Detection.Rules;

namespace Encina.GuardTests.Compliance.BreachNotification;

/// <summary>
/// Guard tests for detection rule EvaluateAsync methods to verify null parameter handling.
/// </summary>
public class DetectionRuleMethodGuardTests
{
    #region UnauthorizedAccessRule.EvaluateAsync

    [Fact]
    public async Task UnauthorizedAccessRule_EvaluateAsync_NullSecurityEvent_ThrowsArgumentNullException()
    {
        var rule = new UnauthorizedAccessRule(NullLogger<UnauthorizedAccessRule>.Instance);

        var act = async () => await rule.EvaluateAsync(null!);

        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("securityEvent");
    }

    #endregion

    #region MassDataExfiltrationRule.EvaluateAsync

    [Fact]
    public async Task MassDataExfiltrationRule_EvaluateAsync_NullSecurityEvent_ThrowsArgumentNullException()
    {
        var rule = new MassDataExfiltrationRule(NullLogger<MassDataExfiltrationRule>.Instance);

        var act = async () => await rule.EvaluateAsync(null!);

        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("securityEvent");
    }

    #endregion

    #region PrivilegeEscalationRule.EvaluateAsync

    [Fact]
    public async Task PrivilegeEscalationRule_EvaluateAsync_NullSecurityEvent_ThrowsArgumentNullException()
    {
        var rule = new PrivilegeEscalationRule(NullLogger<PrivilegeEscalationRule>.Instance);

        var act = async () => await rule.EvaluateAsync(null!);

        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("securityEvent");
    }

    #endregion

    #region AnomalousQueryPatternRule.EvaluateAsync

    [Fact]
    public async Task AnomalousQueryPatternRule_EvaluateAsync_NullSecurityEvent_ThrowsArgumentNullException()
    {
        var rule = new AnomalousQueryPatternRule(NullLogger<AnomalousQueryPatternRule>.Instance);

        var act = async () => await rule.EvaluateAsync(null!);

        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("securityEvent");
    }

    #endregion
}
