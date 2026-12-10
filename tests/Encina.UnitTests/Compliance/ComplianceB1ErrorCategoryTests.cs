using Encina.Compliance.GDPR;
using Encina.Compliance.GDPR.Export;
using Encina.Compliance.LawfulBasis.Errors;
using Encina.Compliance.NIS2;
using Encina.Compliance.NIS2.Model;
using Shouldly;
using Xunit;

namespace Encina.UnitTests.Compliance;

/// <summary>
/// Runs every categorized <c>EncinaErrors.Create</c> producer of the GDPR, LawfulBasis and NIS2 packages and reads
/// the declared category and the HTTP status back (#4708, part (a) of #3734, ADR-062). Rows marked "held" keep
/// today's category (Internal, 500) until the maintainer decides D28 and D30 of the register (rows marked "#3420 owns" change to FailedPrecondition in the #3420 slice, D25), or until
/// #4689 narrows the wide catch behind D15. <c>nis2.mfa_required</c> is not asserted here: it stays uncategorized
/// until #3420.
/// </summary>
[Trait("Category", "Unit")]
public sealed class ComplianceB1ErrorCategoryTests
{
    private static readonly Type RequestType = typeof(ComplianceB1ErrorCategoryTests);

    private sealed record Row(string Name, EncinaError Error, string Code, ErrorCategory Category, int Status);

    private static Row R(string name, EncinaError error, string code, ErrorCategory category, int status) =>
        new(name, error, code, category, status);

    private static IEnumerable<Row> Rows()
    {
        var ex = new InvalidOperationException("boom");
        var id = Guid.NewGuid();
        var inner = EncinaErrors.Create("x.y", "inner");

        // GDPR
        yield return R("GDPR.UnregisteredActivity", GDPRErrors.UnregisteredActivity(RequestType), GDPRErrors.UnregisteredActivityCode, ErrorCategory.Internal, 500);
        yield return R("GDPR.ComplianceValidationFailed", GDPRErrors.ComplianceValidationFailed(RequestType, ["e"]), GDPRErrors.ComplianceValidationFailedCode, ErrorCategory.Forbidden, 403);
        yield return R("GDPR.RegistryLookupFailed", GDPRErrors.RegistryLookupFailed(RequestType, inner), GDPRErrors.RegistryLookupFailedCode, ErrorCategory.Internal, 500);
        yield return R("GDPR.LawfulBasisNotDeclared", GDPRErrors.LawfulBasisNotDeclared(RequestType), GDPRErrors.LawfulBasisNotDeclaredCode, ErrorCategory.Internal, 500);
        yield return R("GDPR.ConsentNotFound (#3420 owns)", GDPRErrors.ConsentNotFound(RequestType), GDPRErrors.ConsentNotFoundCode, ErrorCategory.Internal, 500);
        yield return R("GDPR.SubjectIdMissing", GDPRErrors.SubjectIdMissing(RequestType), GDPRErrors.SubjectIdMissingCode, ErrorCategory.InvalidRequest, 400);
        yield return R("GDPR.LIANotFound(Type)", GDPRErrors.LIANotFound(RequestType), GDPRErrors.LIANotFoundCode, ErrorCategory.Internal, 500);
        yield return R("GDPR.LIANotApproved(Type) (#3420 owns)", GDPRErrors.LIANotApproved(RequestType, "lia"), GDPRErrors.LIANotApprovedCode, ErrorCategory.Internal, 500);
        yield return R("GDPR.LIANotFound(string)", GDPRErrors.LIANotFound("lia"), GDPRErrors.LIANotFoundCode, ErrorCategory.Internal, 500);
        yield return R("GDPR.LIANotApproved(string) (#3420 owns)", GDPRErrors.LIANotApproved("lia", LIAOutcome.Rejected), GDPRErrors.LIANotApprovedCode, ErrorCategory.Internal, 500);
        yield return R("GDPR.LawfulBasisStoreError", GDPRErrors.LawfulBasisStoreError("op", "m"), GDPRErrors.LawfulBasisStoreErrorCode, ErrorCategory.Internal, 500);
        yield return R("GDPR.LIAStoreError", GDPRErrors.LIAStoreError("op", "m"), GDPRErrors.LIAStoreErrorCode, ErrorCategory.Internal, 500);
        yield return R("GDPR.ConsentProviderNotRegistered", GDPRErrors.ConsentProviderNotRegistered(RequestType), GDPRErrors.ConsentProviderNotRegisteredCode, ErrorCategory.Internal, 500);
        yield return R("GDPR.ProcessingActivityStoreError", GDPRErrors.ProcessingActivityStoreError("op", ex), GDPRErrors.ProcessingActivityStoreErrorCode, ErrorCategory.Internal, 500);
        yield return R("GDPR.ProcessingActivityDuplicate (held D39)", GDPRErrors.ProcessingActivityDuplicate("r"), GDPRErrors.ProcessingActivityDuplicateCode, ErrorCategory.Internal, 500);
        yield return R("GDPR.ProcessingActivityNotFound", GDPRErrors.ProcessingActivityNotFound("r"), GDPRErrors.ProcessingActivityNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("RoPAExport.SerializationFailed", RoPAExportErrors.SerializationFailed("json", "r"), RoPAExportErrors.SerializationFailedCode, ErrorCategory.Internal, 500);

        // LawfulBasis
        yield return R("LawfulBasis.RegistrationNotFound", LawfulBasisErrors.RegistrationNotFound(id), LawfulBasisErrors.RegistrationNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("LawfulBasis.RegistrationAlreadyRevoked (held D15)", LawfulBasisErrors.RegistrationAlreadyRevoked(id), LawfulBasisErrors.RegistrationAlreadyRevokedCode, ErrorCategory.Internal, 500);
        yield return R("LawfulBasis.LIANotFound", LawfulBasisErrors.LIANotFound(id), LawfulBasisErrors.LIANotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("LawfulBasis.LIANotFoundByReference", LawfulBasisErrors.LIANotFoundByReference("ref"), LawfulBasisErrors.LIANotFoundByReferenceCode, ErrorCategory.NotFound, 404);
        yield return R("LawfulBasis.LIAAlreadyDecided (held D15)", LawfulBasisErrors.LIAAlreadyDecided(id), LawfulBasisErrors.LIAAlreadyDecidedCode, ErrorCategory.Internal, 500);
        yield return R("LawfulBasis.InvalidStateTransition (held D15, #4689)", LawfulBasisErrors.InvalidStateTransition("op", "r"), LawfulBasisErrors.InvalidStateTransitionCode, ErrorCategory.Internal, 500);
        yield return R("LawfulBasis.InvalidParameter", LawfulBasisErrors.InvalidParameter("p", "op"), LawfulBasisErrors.InvalidParameterCode, ErrorCategory.Validation, 400);
        yield return R("LawfulBasis.StoreError", LawfulBasisErrors.StoreError("op", ex), LawfulBasisErrors.StoreErrorCode, ErrorCategory.Internal, 500);

        // NIS2 (MFARequired is owned by #3420 and not asserted)
        yield return R("NIS2.ComplianceCheckFailed", NIS2Errors.ComplianceCheckFailed(2, ex), NIS2Errors.ComplianceCheckFailedCode, ErrorCategory.Internal, 500);
        yield return R("NIS2.MeasureNotSatisfied (held D30)", NIS2Errors.MeasureNotSatisfied(NIS2Measure.Cryptography, "d"), NIS2Errors.MeasureNotSatisfiedCode, ErrorCategory.Internal, 500);
        yield return R("NIS2.MeasureEvaluationFailed", NIS2Errors.MeasureEvaluationFailed(NIS2Measure.Cryptography, "r", ex), NIS2Errors.MeasureEvaluationFailedCode, ErrorCategory.Internal, 500);
        yield return R("NIS2.EncryptionRequired (held D30)", NIS2Errors.EncryptionRequired("c", "AES"), NIS2Errors.EncryptionRequiredCode, ErrorCategory.Internal, 500);
        yield return R("NIS2.SupplierRiskHigh (held D30)", NIS2Errors.SupplierRiskHigh("s", SupplierRiskLevel.High), NIS2Errors.SupplierRiskHighCode, ErrorCategory.Internal, 500);
        yield return R("NIS2.SupplyChainCheckFailed", NIS2Errors.SupplyChainCheckFailed("s", "r", ex), NIS2Errors.SupplyChainCheckFailedCode, ErrorCategory.Internal, 500);
        yield return R("NIS2.SupplierNotFound", NIS2Errors.SupplierNotFound("s"), NIS2Errors.SupplierNotFoundCode, ErrorCategory.Internal, 500);
        yield return R("NIS2.DeadlineExceeded (held D30)", NIS2Errors.DeadlineExceeded(NIS2NotificationPhase.EarlyWarning, 1.5), NIS2Errors.DeadlineExceededCode, ErrorCategory.Internal, 500);
        yield return R("NIS2.IncidentReportFailed", NIS2Errors.IncidentReportFailed(id, "r", ex), NIS2Errors.IncidentReportFailedCode, ErrorCategory.Internal, 500);
        yield return R("NIS2.AllPhasesComplete (held D30)", NIS2Errors.AllPhasesComplete(id), NIS2Errors.AllPhasesCompleteCode, ErrorCategory.Internal, 500);
        yield return R("NIS2.ManagementAccountabilityMissing", NIS2Errors.ManagementAccountabilityMissing(), NIS2Errors.ManagementAccountabilityMissingCode, ErrorCategory.Internal, 500);
        yield return R("NIS2.SupplyChainBlocked", NIS2Errors.SupplyChainBlocked("r", "s"), NIS2Errors.SupplyChainBlockedCode, ErrorCategory.Forbidden, 403);
        yield return R("NIS2.CheckFailed", NIS2Errors.CheckFailed("r", ex), NIS2Errors.CheckFailedCode, ErrorCategory.Internal, 500);
    }

    [Fact]
    public void EveryProducer_DeclaresTheDecidedCodeCategoryAndStatus()
    {
        var mismatches = new List<string>();

        foreach (var row in Rows())
        {
            var code = row.Error.GetCode().IfNone("<none>");
            var category = row.Error.GetCategory();
            var status = ErrorCategoryHttp.GetStatusCode(row.Error);

            if (code != row.Code || category != row.Category || status != row.Status)
            {
                mismatches.Add($"{row.Name}: code {code} category {category} status {status}, expected {row.Code} {row.Category} {row.Status}");
            }
        }

        mismatches.ShouldBeEmpty(string.Join(Environment.NewLine, mismatches));
    }

    [Fact]
    public void Rows_CoverEveryCategorizedCall()
    {
        // One row per declared call: 35 categorized by #4708 (the 36th call, nis2.mfa_required, stays
        // uncategorized for #3420) plus gdpr.subject_id_missing (#4777), plus one for the split of
        // nis2.pipeline_blocked into two codes (#4781) and lawfulbasis.invalid_parameter (#4779).
        Rows().Count().ShouldBe(38);
    }
}
