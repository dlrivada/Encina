using Encina.Compliance.DataSubjectRights;

namespace Encina.GuardTests.Compliance.DataSubjectRights;

/// <summary>
/// Guard tests for <see cref="DSRErrors.ErasureIncomplete"/>.
/// </summary>
public class DSRErrorsErasureGuardTests
{
    [Fact]
    public void ErasureIncomplete_NullResult_ThrowsArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(() => DSRErrors.ErasureIncomplete(null!))
            .ParamName.ShouldBe("result");
    }

    [Fact]
    public void ErasureIncomplete_ValidResult_ReturnsTheIncompleteCode()
    {
        var error = DSRErrors.ErasureIncomplete(new ErasureResult
        {
            FieldsErased = 0,
            FieldsRetained = 1,
            FieldsFailed = 1,
            RetentionReasons = [new RetentionDetail { FieldName = "TaxId", EntityType = typeof(string), Reason = "reason" }],
            Exemptions = []
        });

        error.GetCode().IfNone(string.Empty).ShouldBe(DSRErrors.ErasureIncompleteCode);
    }
}
