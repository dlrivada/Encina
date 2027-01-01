using Encina.Compliance.GDPR;

namespace Encina.GuardTests.Compliance.GDPR;

/// <summary>
/// Guard tests for the <see cref="EncinaError"/> parameters of <see cref="GDPRErrors"/>.
/// </summary>
[Trait("Category", "Guard")]
public sealed class GDPRErrorsGuardTests
{
    [Fact]
    public void RegistryLookupFailed_NullInnerError_ThrowsArgumentNullException()
    {
        var act = () => GDPRErrors.RegistryLookupFailed(typeof(string), null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("innerError");
    }

    [Fact]
    public void RegistryLookupFailed_NullRequestType_ThrowsArgumentNullException()
    {
        var act = () => GDPRErrors.RegistryLookupFailed(null!, EncinaErrors.Create("inner.code", "inner failure"));

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("requestType");
    }

    [Fact]
    public void RegistryLookupFailed_ValidInnerError_ReturnsErrorWithRegistryLookupFailedCode()
    {
        var error = GDPRErrors.RegistryLookupFailed(typeof(string), EncinaErrors.Create("inner.code", "inner failure"));

        error.GetCode().IfSome(code => code.ShouldBe(GDPRErrors.RegistryLookupFailedCode));
    }
}
