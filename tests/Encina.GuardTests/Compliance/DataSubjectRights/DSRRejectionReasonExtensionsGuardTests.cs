using Encina.Compliance.DataSubjectRights;

namespace Encina.GuardTests.Compliance.DataSubjectRights;

/// <summary>
/// Guard tests for <see cref="DSRRejectionReasonExtensions"/>. The extension block takes an enum value, so there
/// is no null argument; the undefined-value branch is run instead.
/// </summary>
[Trait("Category", "Guard")]
public sealed class DSRRejectionReasonExtensionsGuardTests
{
    [Fact]
    public void LegalBasis_UndefinedValue_ReturnsEmptyString()
    {
        var undefined = (DSRRejectionReason)int.MaxValue;

        undefined.LegalBasis.ShouldBe(string.Empty);
    }

    [Fact]
    public void IsDraftLawGround_UndefinedValue_IsFalse()
    {
        var undefined = (DSRRejectionReason)int.MaxValue;

        undefined.IsDraftLawGround.ShouldBeFalse();
    }

    [Fact]
    public void IsDraftLawGround_AbusiveIntent_IsTrue()
    {
        DSRRejectionReason.AbusiveIntent.IsDraftLawGround.ShouldBeTrue();
    }
}
