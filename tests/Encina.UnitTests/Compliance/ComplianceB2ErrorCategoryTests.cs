using Encina.Compliance.PrivacyByDesign;
using Encina.Compliance.ProcessorAgreements;
using Encina.Compliance.Retention;
using Shouldly;
using Xunit;

namespace Encina.UnitTests.Compliance;

/// <summary>
/// Runs every categorized <c>EncinaErrors.Create</c> producer of the PrivacyByDesign, ProcessorAgreements and
/// Retention packages and reads the declared category and the HTTP status back (#4709, part b of #3734, ADR-062).
/// Rows marked "held" keep today's category (Internal, 500) until the D25 split of dpa_missing (#4716; rows marked "#3420 owns" change to FailedPrecondition in the #3420 slice) (D28 and D30 are settled as held, the D28 split is a follow-up)
/// (and #4689 for the wide catch of <c>retention.invalid_state_transition</c>). <c>processor.tenant_required</c> was
/// categorized earlier and is not re-asserted here.
/// </summary>
[Trait("Category", "Unit")]
public sealed class ComplianceB2ErrorCategoryTests
{
    private sealed record Row(string Name, EncinaError Error, string Code, ErrorCategory Category, int Status);

    private static Row R(string name, EncinaError error, string code, ErrorCategory category, int status) =>
        new(name, error, code, category, status);

    private static IEnumerable<Row> Rows()
    {
        var ex = new InvalidOperationException("boom");
        var id = Guid.NewGuid();
        var ids = new List<Guid> { id };
        var fields = new List<string> { "f" };

        // PrivacyByDesign
        yield return R("Pbd.DataMinimizationViolation", PrivacyByDesignErrors.DataMinimizationViolation("r", 1, 0.5), PrivacyByDesignErrors.DataMinimizationViolationCode, ErrorCategory.Validation, 400);
        yield return R("Pbd.PurposeLimitationViolation", PrivacyByDesignErrors.PurposeLimitationViolation("r", "p", fields), PrivacyByDesignErrors.PurposeLimitationViolationCode, ErrorCategory.Validation, 400);
        yield return R("Pbd.DefaultPrivacyViolation", PrivacyByDesignErrors.DefaultPrivacyViolation("r", 1), PrivacyByDesignErrors.DefaultPrivacyViolationCode, ErrorCategory.Validation, 400);
        yield return R("Pbd.MinimizationScoreBelowThreshold", PrivacyByDesignErrors.MinimizationScoreBelowThreshold("r", 0.1, 0.5), PrivacyByDesignErrors.MinimizationScoreBelowThresholdCode, ErrorCategory.Internal, 500);
        yield return R("Pbd.PurposeNotFound", PrivacyByDesignErrors.PurposeNotFound("p"), PrivacyByDesignErrors.PurposeNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("Pbd.PurposeNotFound (module)", PrivacyByDesignErrors.PurposeNotFound("p", "m"), PrivacyByDesignErrors.PurposeNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("Pbd.PurposeNotRegistered", PrivacyByDesignErrors.PurposeNotRegistered("p"), PrivacyByDesignErrors.PurposeNotRegisteredCode, ErrorCategory.Internal, 500);
        yield return R("Pbd.PurposeNotRegistered (module)", PrivacyByDesignErrors.PurposeNotRegistered("p", "m"), PrivacyByDesignErrors.PurposeNotRegisteredCode, ErrorCategory.Internal, 500);
        yield return R("Pbd.DuplicatePurpose", PrivacyByDesignErrors.DuplicatePurpose("p"), PrivacyByDesignErrors.DuplicatePurposeCode, ErrorCategory.AlreadyExists, 409);
        yield return R("Pbd.DuplicatePurpose (module)", PrivacyByDesignErrors.DuplicatePurpose("p", "m"), PrivacyByDesignErrors.DuplicatePurposeCode, ErrorCategory.AlreadyExists, 409);
        yield return R("Pbd.PurposeExpired (held D30)", PrivacyByDesignErrors.PurposeExpired("p", DateTimeOffset.UnixEpoch), PrivacyByDesignErrors.PurposeExpiredCode, ErrorCategory.Internal, 500);
        yield return R("Pbd.StoreError", PrivacyByDesignErrors.StoreError("op", "m", ex), PrivacyByDesignErrors.StoreErrorCode, ErrorCategory.Internal, 500);

        // ProcessorAgreements
        yield return R("Processor.NotFound", ProcessorAgreementErrors.NotFound("p"), ProcessorAgreementErrors.NotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("Processor.AlreadyExists", ProcessorAgreementErrors.AlreadyExists("p"), ProcessorAgreementErrors.AlreadyExistsCode, ErrorCategory.AlreadyExists, 409);
        yield return R("Processor.DPANotFound", ProcessorAgreementErrors.DPANotFound("d"), ProcessorAgreementErrors.DPANotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("Processor.DPAMissing (held D25)", ProcessorAgreementErrors.DPAMissing("p"), ProcessorAgreementErrors.DPAMissingCode, ErrorCategory.Internal, 500);
        yield return R("Processor.DPAExpired (#3420 owns)", ProcessorAgreementErrors.DPAExpired("p", "d", DateTimeOffset.UnixEpoch), ProcessorAgreementErrors.DPAExpiredCode, ErrorCategory.Internal, 500);
        yield return R("Processor.DPATerminated (held D30)", ProcessorAgreementErrors.DPATerminated("p", "d"), ProcessorAgreementErrors.DPATerminatedCode, ErrorCategory.Internal, 500);
        yield return R("Processor.DPAPendingRenewal (held D30)", ProcessorAgreementErrors.DPAPendingRenewal("p", "d"), ProcessorAgreementErrors.DPAPendingRenewalCode, ErrorCategory.Internal, 500);
        yield return R("Processor.DPAIncomplete (#3420 owns)", ProcessorAgreementErrors.DPAIncomplete("p", "d", fields), ProcessorAgreementErrors.DPAIncompleteCode, ErrorCategory.Internal, 500);
        yield return R("Processor.SubProcessorUnauthorized (held D30)", ProcessorAgreementErrors.SubProcessorUnauthorized("p", "s"), ProcessorAgreementErrors.SubProcessorUnauthorizedCode, ErrorCategory.Internal, 500);
        yield return R("Processor.SubProcessorDepthExceeded (held D30)", ProcessorAgreementErrors.SubProcessorDepthExceeded("p", 3, 2), ProcessorAgreementErrors.SubProcessorDepthExceededCode, ErrorCategory.Internal, 500);
        yield return R("Processor.SCCRequired (held D30)", ProcessorAgreementErrors.SCCRequired("p", "US"), ProcessorAgreementErrors.SCCRequiredCode, ErrorCategory.Internal, 500);
        yield return R("Processor.StoreError", ProcessorAgreementErrors.StoreError("op", "m", ex), ProcessorAgreementErrors.StoreErrorCode, ErrorCategory.Internal, 500);
        yield return R("Processor.ValidationFailed (D6)", ProcessorAgreementErrors.ValidationFailed("p", "m"), ProcessorAgreementErrors.ValidationFailedCode, ErrorCategory.Forbidden, 403);
        yield return R("Processor.InvalidStateTransition (D15 pending)", ProcessorAgreementErrors.InvalidStateTransition("p", "op"), ProcessorAgreementErrors.InvalidStateTransitionCode, ErrorCategory.Internal, 500);
        yield return R("Processor.InvalidProcessorReference", ProcessorAgreementErrors.InvalidProcessorReference("p"), ProcessorAgreementErrors.InvalidProcessorReferenceCode, ErrorCategory.Internal, 500);

        // Retention
        yield return R("Retention.PolicyNotFound", RetentionErrors.PolicyNotFound("p"), RetentionErrors.PolicyNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("Retention.PolicyAlreadyExists", RetentionErrors.PolicyAlreadyExists("c"), RetentionErrors.PolicyAlreadyExistsCode, ErrorCategory.AlreadyExists, 409);
        yield return R("Retention.RecordNotFound", RetentionErrors.RecordNotFound("r"), RetentionErrors.RecordNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("Retention.RecordAlreadyExists", RetentionErrors.RecordAlreadyExists("r"), RetentionErrors.RecordAlreadyExistsCode, ErrorCategory.AlreadyExists, 409);
        yield return R("Retention.HoldNotFound", RetentionErrors.HoldNotFound("h"), RetentionErrors.HoldNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("Retention.HoldAlreadyActive", RetentionErrors.HoldAlreadyActive("e"), RetentionErrors.HoldAlreadyActiveCode, ErrorCategory.AlreadyExists, 409);
        yield return R("Retention.HoldAlreadyReleased", RetentionErrors.HoldAlreadyReleased("h"), RetentionErrors.HoldAlreadyReleasedCode, ErrorCategory.Conflict, 409);
        yield return R("Retention.HoldReleaseIncomplete", RetentionErrors.HoldReleaseIncomplete(id, "e", ids, "r"), RetentionErrors.HoldReleaseIncompleteCode, ErrorCategory.Internal, 500);
        yield return R("Retention.HoldPlacementIncomplete", RetentionErrors.HoldPlacementIncomplete(id, "e", ids, "r"), RetentionErrors.HoldPlacementIncompleteCode, ErrorCategory.Internal, 500);
        yield return R("Retention.EnforcementFailed", RetentionErrors.EnforcementFailed("r", ex), RetentionErrors.EnforcementFailedCode, ErrorCategory.Internal, 500);
        yield return R("Retention.DeletionFailed", RetentionErrors.DeletionFailed("e", "r"), RetentionErrors.DeletionFailedCode, ErrorCategory.Internal, 500);
        yield return R("Retention.StoreError", RetentionErrors.StoreError("op", "m", ex), RetentionErrors.StoreErrorCode, ErrorCategory.Internal, 500);
        yield return R("Retention.InvalidParameter", RetentionErrors.InvalidParameter("p", "m"), RetentionErrors.InvalidParameterCode, ErrorCategory.Validation, 400);
        yield return R("Retention.NoPolicyForCategory", RetentionErrors.NoPolicyForCategory("c"), RetentionErrors.NoPolicyForCategoryCode, ErrorCategory.Internal, 500);
        yield return R("Retention.PipelineRecordCreationFailed", RetentionErrors.PipelineRecordCreationFailed("c", "r", ex), RetentionErrors.PipelineRecordCreationFailedCode, ErrorCategory.Internal, 500);
        yield return R("Retention.InvalidStateTransition (held D15)", RetentionErrors.InvalidStateTransition(id, "op"), RetentionErrors.InvalidStateTransitionCode, ErrorCategory.Internal, 500);
        yield return R("Retention.ServiceError", RetentionErrors.ServiceError("op", ex), RetentionErrors.ServiceErrorCode, ErrorCategory.Internal, 500);
        yield return R("Retention.EventHistoryUnavailable", RetentionErrors.EventHistoryUnavailable(id), RetentionErrors.EventHistoryUnavailableCode, ErrorCategory.Internal, 500);
        yield return R("Retention.PipelineEntityIdNotFound", RetentionErrors.PipelineEntityIdNotFound("T"), RetentionErrors.PipelineEntityIdNotFoundCode, ErrorCategory.Internal, 500);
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
        // 42 categorized calls here (the two processor cause-split factories of #4780 included), plus the
        // two overload rows of PurposeNotFound, PurposeNotRegistered (#5407) and DuplicatePurpose;
        // processor.tenant_required was categorized earlier and is not re-asserted.
        Rows().Count().ShouldBe(46);
    }
}
