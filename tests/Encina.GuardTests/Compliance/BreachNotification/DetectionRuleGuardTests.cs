using Encina.Compliance.BreachNotification.Detection.Rules;

namespace Encina.GuardTests.Compliance.BreachNotification;

/// <summary>
/// Guard tests for breach detection rule constructors to verify null parameter handling.
/// </summary>
public class DetectionRuleGuardTests
{
    #region UnauthorizedAccessRule

    [Fact]
    public void UnauthorizedAccessRule_NullLogger_Throws()
    {
        var act = () => new UnauthorizedAccessRule(null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    #endregion

    #region MassDataExfiltrationRule

    [Fact]
    public void MassDataExfiltrationRule_NullLogger_Throws()
    {
        var act = () => new MassDataExfiltrationRule(null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    #endregion

    #region PrivilegeEscalationRule

    [Fact]
    public void PrivilegeEscalationRule_NullLogger_Throws()
    {
        var act = () => new PrivilegeEscalationRule(null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    #endregion

    #region AnomalousQueryPatternRule

    [Fact]
    public void AnomalousQueryPatternRule_NullLogger_Throws()
    {
        var act = () => new AnomalousQueryPatternRule(null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    #endregion
}
