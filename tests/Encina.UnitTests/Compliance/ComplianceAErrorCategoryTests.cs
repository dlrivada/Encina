using Encina.Compliance.AIAct;
using Encina.Compliance.AIAct.Model;
using Encina.Compliance.Anonymization;
using Encina.Compliance.Anonymization.Model;
using Encina.Compliance.Attestation;
using Encina.Compliance.BreachNotification;
using Encina.Compliance.Consent;
using Encina.Compliance.CrossBorderTransfer.Errors;
using Encina.Compliance.DataResidency;
using Encina.Compliance.DataSubjectRights;
using Encina.Compliance.DPIA;
using Shouldly;
using Xunit;
using DpiaRiskLevel = global::Encina.Compliance.DPIA.Model.RiskLevel;

namespace Encina.UnitTests.Compliance;

/// <summary>
/// Runs every categorized <c>EncinaErrors.Create</c> producer of the AIAct, Anonymization, Attestation,
/// BreachNotification, Consent, CrossBorderTransfer, DataResidency, DataSubjectRights and DPIA packages and reads
/// the declared category and the HTTP status back (#3733, ADR-062). Rows marked "held" keep today's category
/// (Internal, 500) until the maintainer decides D30-D38 of the register. The ten codes owned by #3420 are not
/// asserted here: they stay uncategorized until that slice.
/// </summary>
[Trait("Category", "Unit")]
public sealed class ComplianceAErrorCategoryTests
{
    private static readonly Type RequestType = typeof(ComplianceAErrorCategoryTests);

    private sealed record Row(string Name, EncinaError Error, string Code, ErrorCategory Category, int Status);

    private static Row R(string name, EncinaError error, string code, ErrorCategory category, int status) =>
        new(name, error, code, category, status);

    private static IEnumerable<Row> Rows()
    {
        var ex = new InvalidOperationException("boom");
        var id = Guid.NewGuid();
        var violations = new List<string> { "v" };

        // AIAct
        yield return R("AIAct.ComplianceValidationFailed", AIActErrors.ComplianceValidationFailed(RequestType, "s", AIRiskLevel.HighRisk, violations), AIActErrors.ComplianceValidationFailedCode, ErrorCategory.Forbidden, 403);
        yield return R("AIAct.PipelineBlocked", AIActErrors.PipelineBlocked("r", "why"), AIActErrors.PipelineBlockedCode, ErrorCategory.Forbidden, 403);
        yield return R("AIAct.SystemNotRegistered", AIActErrors.SystemNotRegistered(RequestType, "s"), AIActErrors.SystemNotRegisteredCode, ErrorCategory.Internal, 500);
        yield return R("AIAct.ValidatorError", AIActErrors.ValidatorError(RequestType, EncinaErrors.Create("x.y", "inner")), AIActErrors.ValidatorErrorCode, ErrorCategory.Internal, 500);
        yield return R("AIAct.HumanOversightNotConfigured", AIActErrors.HumanOversightNotConfigured(RequestType, "s"), AIActErrors.HumanOversightNotConfiguredCode, ErrorCategory.Internal, 500);
        yield return R("AIAct.HumanOversightRequired (held D30)", AIActErrors.HumanOversightRequired(RequestType, "s"), AIActErrors.HumanOversightRequiredCode, ErrorCategory.Internal, 500);
        yield return R("AIAct.TransparencyRequired (held D30)", AIActErrors.TransparencyRequired(RequestType, "s"), AIActErrors.TransparencyRequiredCode, ErrorCategory.Internal, 500);

        // Anonymization
        yield return R("Anonymization.TokenNotFound", AnonymizationErrors.TokenNotFound("t"), AnonymizationErrors.TokenNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("Anonymization.InvalidParameter", AnonymizationErrors.InvalidParameter("p", "m"), AnonymizationErrors.InvalidParameterCode, ErrorCategory.Validation, 400);
        yield return R("Anonymization.KeyNotFound", AnonymizationErrors.KeyNotFound("k"), AnonymizationErrors.KeyNotFoundCode, ErrorCategory.Internal, 500);
        yield return R("Anonymization.KeyRotationFailed", AnonymizationErrors.KeyRotationFailed("k", "r"), AnonymizationErrors.KeyRotationFailedCode, ErrorCategory.Internal, 500);
        yield return R("Anonymization.NoActiveKey", AnonymizationErrors.NoActiveKey(), AnonymizationErrors.NoActiveKeyCode, ErrorCategory.Internal, 500);
        yield return R("Anonymization.EncryptionFailed", AnonymizationErrors.EncryptionFailed("k", ex), AnonymizationErrors.EncryptionFailedCode, ErrorCategory.Internal, 500);
        yield return R("Anonymization.DecryptionFailed", AnonymizationErrors.DecryptionFailed(), AnonymizationErrors.DecryptionFailedCode, ErrorCategory.Internal, 500);
        yield return R("Anonymization.TokenizationFailed", AnonymizationErrors.TokenizationFailed("m", ex), AnonymizationErrors.TokenizationFailedCode, ErrorCategory.Internal, 500);
        yield return R("Anonymization.TechniqueNotApplicable", AnonymizationErrors.TechniqueNotApplicable(AnonymizationTechnique.Generalization, "f", typeof(string)), AnonymizationErrors.TechniqueNotApplicableCode, ErrorCategory.Internal, 500);
        yield return R("Anonymization.TechniqueNotRegistered", AnonymizationErrors.TechniqueNotRegistered(AnonymizationTechnique.Generalization), AnonymizationErrors.TechniqueNotRegisteredCode, ErrorCategory.Internal, 500);
        yield return R("Anonymization.AnonymizationFailed", AnonymizationErrors.AnonymizationFailed("f", "m", ex), AnonymizationErrors.AnonymizationFailedCode, ErrorCategory.Internal, 500);
        yield return R("Anonymization.PseudonymizationFailed", AnonymizationErrors.PseudonymizationFailed("m", ex), AnonymizationErrors.PseudonymizationFailedCode, ErrorCategory.Internal, 500);
        yield return R("Anonymization.DepseudonymizationFailed", AnonymizationErrors.DepseudonymizationFailed("m"), AnonymizationErrors.DepseudonymizationFailedCode, ErrorCategory.Internal, 500);
        yield return R("Anonymization.StoreError", AnonymizationErrors.StoreError("op", ex), AnonymizationErrors.StoreErrorCode, ErrorCategory.Internal, 500);
        yield return R("Anonymization.RiskAssessmentFailed (held D31)", AnonymizationErrors.RiskAssessmentFailed("m", ex), AnonymizationErrors.RiskAssessmentFailedCode, ErrorCategory.Internal, 500);

        // Attestation
        yield return R("Attestation.ReceiptNotFound", AttestationErrors.ReceiptNotFound(id, "p"), AttestationErrors.ReceiptNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("Attestation.VerificationFailed", AttestationErrors.VerificationFailed(id, "p", "r"), AttestationErrors.VerificationFailedCode, ErrorCategory.Internal, 500);
        yield return R("Attestation.ContentHashMismatch", AttestationErrors.ContentHashMismatch(id, "p"), AttestationErrors.ContentHashMismatchCode, ErrorCategory.Internal, 500);
        yield return R("Attestation.ChainIntegrityBroken", AttestationErrors.ChainIntegrityBroken("p", 3), AttestationErrors.ChainIntegrityBrokenCode, ErrorCategory.Internal, 500);
        yield return R("Attestation.ProviderUnavailable", AttestationErrors.ProviderUnavailable("p", "r"), AttestationErrors.ProviderUnavailableCode, ErrorCategory.Internal, 500);
        yield return R("Attestation.HttpEndpointError", AttestationErrors.HttpEndpointError(new Uri("https://example.test/a"), 502, "body"), AttestationErrors.HttpEndpointErrorCode, ErrorCategory.Internal, 500);
        yield return R("Attestation.HttpResponseTooLarge", AttestationErrors.HttpResponseTooLarge("p", 10, 5), AttestationErrors.HttpResponseTooLargeCode, ErrorCategory.Internal, 500);

        // BreachNotification
        yield return R("Breach.BreachDetected", BreachNotificationErrors.BreachDetected("r", "rules"), BreachNotificationErrors.BreachDetectedCode, ErrorCategory.Forbidden, 403);
        yield return R("Breach.NotFound", BreachNotificationErrors.NotFound("b"), BreachNotificationErrors.NotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("Breach.AlreadyExists", BreachNotificationErrors.AlreadyExists("b"), BreachNotificationErrors.AlreadyExistsCode, ErrorCategory.AlreadyExists, 409);
        yield return R("Breach.AlreadyResolved", BreachNotificationErrors.AlreadyResolved("b"), BreachNotificationErrors.AlreadyResolvedCode, ErrorCategory.Conflict, 409);
        yield return R("Breach.InvalidStateTransition", BreachNotificationErrors.InvalidStateTransition(id, "op"), BreachNotificationErrors.InvalidStateTransitionCode, ErrorCategory.Conflict, 409);
        yield return R("Breach.InvalidParameter", BreachNotificationErrors.InvalidParameter("p", "m"), BreachNotificationErrors.InvalidParameterCode, ErrorCategory.Validation, 400);
        yield return R("Breach.ExemptionInvalid", BreachNotificationErrors.ExemptionInvalid("b", "r"), BreachNotificationErrors.ExemptionInvalidCode, ErrorCategory.Validation, 400);
        yield return R("Breach.DetectionFailed", BreachNotificationErrors.DetectionFailed("r", ex), BreachNotificationErrors.DetectionFailedCode, ErrorCategory.Internal, 500);
        yield return R("Breach.RuleEvaluationFailed", BreachNotificationErrors.RuleEvaluationFailed("rule", "r", ex), BreachNotificationErrors.RuleEvaluationFailedCode, ErrorCategory.Internal, 500);
        yield return R("Breach.NotificationFailed", BreachNotificationErrors.NotificationFailed("b", "r", ex), BreachNotificationErrors.NotificationFailedCode, ErrorCategory.Internal, 500);
        yield return R("Breach.AuthorityNotificationFailed", BreachNotificationErrors.AuthorityNotificationFailed("b", "r", ex), BreachNotificationErrors.AuthorityNotificationFailedCode, ErrorCategory.Internal, 500);
        yield return R("Breach.SubjectNotificationFailed", BreachNotificationErrors.SubjectNotificationFailed("b", "r", ex), BreachNotificationErrors.SubjectNotificationFailedCode, ErrorCategory.Internal, 500);
        yield return R("Breach.PhasedReportFailed", BreachNotificationErrors.PhasedReportFailed("b", "r", ex), BreachNotificationErrors.PhasedReportFailedCode, ErrorCategory.Internal, 500);
        yield return R("Breach.StoreError", BreachNotificationErrors.StoreError("op", "m", ex), BreachNotificationErrors.StoreErrorCode, ErrorCategory.Internal, 500);
        yield return R("Breach.ServiceError", BreachNotificationErrors.ServiceError("op", ex), BreachNotificationErrors.ServiceErrorCode, ErrorCategory.Internal, 500);
        yield return R("Breach.EventHistoryUnavailable", BreachNotificationErrors.EventHistoryUnavailable(id), BreachNotificationErrors.EventHistoryUnavailableCode, ErrorCategory.Internal, 500);
        yield return R("Breach.DeadlineExpired (held D35)", BreachNotificationErrors.DeadlineExpired("b", 1.5), BreachNotificationErrors.DeadlineExpiredCode, ErrorCategory.Internal, 500);

        // Consent
        yield return R("Consent.ActInFuture (merged)", ConsentErrors.ActInFuture("p", TimeSpan.FromMinutes(1)), ConsentErrors.ActInFutureCode, ErrorCategory.InvalidRequest, 400);
        yield return R("Consent.ReconsentRequired (merged)", ConsentErrors.ReconsentRequired("p", "v2", "v1"), ConsentErrors.ReconsentRequiredCode, ErrorCategory.InvalidRequest, 400);
        yield return R("Consent.ConsentNotFound", ConsentErrors.ConsentNotFound(id), ConsentErrors.ConsentNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("Consent.VersionMismatch", ConsentErrors.VersionMismatch("s", "p", "v1", "v2"), ConsentErrors.VersionMismatchCode, ErrorCategory.Conflict, 409);
        yield return R("Consent.InvalidStateTransition", ConsentErrors.InvalidStateTransition("a", "b"), ConsentErrors.InvalidStateTransitionCode, ErrorCategory.Conflict, 409);
        yield return R("Consent.ServiceError", ConsentErrors.ServiceError("op", ex), ConsentErrors.ServiceErrorCode, ErrorCategory.Internal, 500);
        yield return R("Consent.EventHistoryUnavailable", ConsentErrors.EventHistoryUnavailable(id), ConsentErrors.EventHistoryUnavailableCode, ErrorCategory.Internal, 500);
        yield return R("Consent.TenantRequired (held D38)", ConsentErrors.TenantRequired("op"), ConsentErrors.TenantRequiredCode, ErrorCategory.Internal, 500);

        // CrossBorderTransfer
        yield return R("CrossBorder.TIANotFound", CrossBorderTransferErrors.TIANotFound(id), CrossBorderTransferErrors.TIANotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("CrossBorder.TIANotFoundByRoute", CrossBorderTransferErrors.TIANotFoundByRoute("a", "b", "c"), CrossBorderTransferErrors.TIANotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("CrossBorder.SCCAgreementNotFound", CrossBorderTransferErrors.SCCAgreementNotFound(id), CrossBorderTransferErrors.SCCAgreementNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("CrossBorder.TransferNotFound", CrossBorderTransferErrors.TransferNotFound(id), CrossBorderTransferErrors.TransferNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("CrossBorder.TransferNotFoundByRoute", CrossBorderTransferErrors.TransferNotFoundByRoute("a", "b", "c"), CrossBorderTransferErrors.TransferNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("CrossBorder.TIAAlreadyCompleted", CrossBorderTransferErrors.TIAAlreadyCompleted(id), CrossBorderTransferErrors.TIAAlreadyCompletedCode, ErrorCategory.Conflict, 409);
        yield return R("CrossBorder.SCCAgreementAlreadyRevoked (held D39)", CrossBorderTransferErrors.SCCAgreementAlreadyRevoked(id), CrossBorderTransferErrors.SCCAgreementAlreadyRevokedCode, ErrorCategory.Internal, 500);
        yield return R("CrossBorder.TransferAlreadyRevoked (held D39)", CrossBorderTransferErrors.TransferAlreadyRevoked(id), CrossBorderTransferErrors.TransferAlreadyRevokedCode, ErrorCategory.Internal, 500);
        yield return R("CrossBorder.InvalidStateTransition (held D39)", CrossBorderTransferErrors.InvalidStateTransition("a", "b"), CrossBorderTransferErrors.InvalidStateTransitionCode, ErrorCategory.Internal, 500);
        yield return R("CrossBorder.StoreError", CrossBorderTransferErrors.StoreError("op", ex), CrossBorderTransferErrors.StoreErrorCode, ErrorCategory.Internal, 500);
        yield return R("CrossBorder.TIANotAssessed (held D30)", CrossBorderTransferErrors.TIANotAssessed(id), CrossBorderTransferErrors.TIANotAssessedCode, ErrorCategory.Internal, 500);

        // DataResidency
        yield return R("Residency.CrossBorderTransferDenied", DataResidencyErrors.CrossBorderTransferDenied("a", "b", "r"), DataResidencyErrors.CrossBorderTransferDeniedCode, ErrorCategory.Forbidden, 403);
        yield return R("Residency.LocationNotFound", DataResidencyErrors.LocationNotFound("l"), DataResidencyErrors.LocationNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("Residency.PolicyAlreadyExists", DataResidencyErrors.PolicyAlreadyExists("c"), DataResidencyErrors.PolicyAlreadyExistsCode, ErrorCategory.AlreadyExists, 409);
        yield return R("Residency.InvalidStateTransition (held D39)", DataResidencyErrors.InvalidStateTransition(id, "op"), DataResidencyErrors.InvalidStateTransitionCode, ErrorCategory.Internal, 500);
        yield return R("Residency.StoreError", DataResidencyErrors.StoreError("op", "m", ex), DataResidencyErrors.StoreErrorCode, ErrorCategory.Internal, 500);
        yield return R("Residency.ServiceError", DataResidencyErrors.ServiceError("op", ex), DataResidencyErrors.ServiceErrorCode, ErrorCategory.Internal, 500);
        yield return R("Residency.EventHistoryUnavailable", DataResidencyErrors.EventHistoryUnavailable(id), DataResidencyErrors.EventHistoryUnavailableCode, ErrorCategory.Internal, 500);
        yield return R("Residency.RegionNotResolved", DataResidencyErrors.RegionNotResolved("r"), DataResidencyErrors.RegionNotResolvedCode, ErrorCategory.Internal, 500);
        yield return R("Residency.PolicyNotFound", DataResidencyErrors.PolicyNotFound("c"), DataResidencyErrors.PolicyNotFoundCode, ErrorCategory.Internal, 500);
        yield return R("Residency.TransferValidationFailed (held D35)", DataResidencyErrors.TransferValidationFailed("r"), DataResidencyErrors.TransferValidationFailedCode, ErrorCategory.Internal, 500);

        // DataSubjectRights
        yield return R("DSR.RequestNotFound", DSRErrors.RequestNotFound("r"), DSRErrors.RequestNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("DSR.SubjectNotFound", DSRErrors.SubjectNotFound("s"), DSRErrors.SubjectNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("DSR.RequestAlreadyCompleted", DSRErrors.RequestAlreadyCompleted("r"), DSRErrors.RequestAlreadyCompletedCode, ErrorCategory.Conflict, 409);
        yield return R("DSR.ErasureFailed", DSRErrors.ErasureFailed("s", "m"), DSRErrors.ErasureFailedCode, ErrorCategory.Internal, 500);
        yield return R("DSR.ExportFailed", DSRErrors.ExportFailed("s", ExportFormat.JSON, "m"), DSRErrors.ExportFailedCode, ErrorCategory.Internal, 500);
        yield return R("DSR.LocatorFailed", DSRErrors.LocatorFailed("s", "m"), DSRErrors.LocatorFailedCode, ErrorCategory.Internal, 500);
        yield return R("DSR.RectificationFailed", DSRErrors.RectificationFailed("s", "f", "m"), DSRErrors.RectificationFailedCode, ErrorCategory.Internal, 500);
        yield return R("DSR.StoreError", DSRErrors.StoreError("op", "m"), DSRErrors.StoreErrorCode, ErrorCategory.Internal, 500);
        yield return R("DSR.ServiceError", DSRErrors.ServiceError("op", ex), DSRErrors.ServiceErrorCode, ErrorCategory.Internal, 500);
        yield return R("DSR.EventHistoryUnavailable", DSRErrors.EventHistoryUnavailable(id), DSRErrors.EventHistoryUnavailableCode, ErrorCategory.Internal, 500);
        yield return R("DSR.IdentityNotVerified (held D30)", DSRErrors.IdentityNotVerified("r"), DSRErrors.IdentityNotVerifiedCode, ErrorCategory.Internal, 500);
        yield return R("DSR.InvalidRequest (held D31)", DSRErrors.InvalidRequest("m"), DSRErrors.InvalidRequestCode, ErrorCategory.Internal, 500);
        yield return R("DSR.DeadlineExpired (held D35)", DSRErrors.DeadlineExpired("r", DateTimeOffset.UnixEpoch), DSRErrors.DeadlineExpiredCode, ErrorCategory.Internal, 500);
        yield return R("DSR.ExemptionApplies (held D35)", DSRErrors.ExemptionApplies("s", ErasureExemption.FreedomOfExpression, "r"), DSRErrors.ExemptionAppliesCode, ErrorCategory.Internal, 500);
        yield return R("DSR.ObjectionRejected (held D35)", DSRErrors.ObjectionRejected("s", "p", "r"), DSRErrors.ObjectionRejectedCode, ErrorCategory.Internal, 500);
        yield return R("DSR.SubjectIdMissing", DSRErrors.SubjectIdMissing("r"), DSRErrors.SubjectIdMissingCode, ErrorCategory.InvalidRequest, 400);
        yield return R("DSR.FormatNotSupported", DSRErrors.FormatNotSupported(ExportFormat.JSON), DSRErrors.FormatNotSupportedCode, ErrorCategory.Internal, 500);
        yield return R("DSR.RejectionReasonNotEnabled", DSRErrors.RejectionReasonNotEnabled(DSRRejectionReason.ManifestlyUnfounded), DSRErrors.RejectionReasonNotEnabledCode, ErrorCategory.Validation, 400);

        // DPIA
        yield return R("DPIA.AssessmentRejected", DPIAErrors.AssessmentRejected(id, "r"), DPIAErrors.AssessmentRejectedCode, ErrorCategory.Forbidden, 403);
        yield return R("DPIA.RiskTooHigh", DPIAErrors.RiskTooHigh(id, "r", DpiaRiskLevel.High), DPIAErrors.RiskTooHighCode, ErrorCategory.Forbidden, 403);
        yield return R("DPIA.AssessmentNotFound", DPIAErrors.AssessmentNotFound(id), DPIAErrors.AssessmentNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("DPIA.AssessmentNotFoundByRequestType", DPIAErrors.AssessmentNotFoundByRequestType("r"), DPIAErrors.AssessmentNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("DPIA.StoreError", DPIAErrors.StoreError("op", "m", ex), DPIAErrors.StoreErrorCode, ErrorCategory.Internal, 500);
        yield return R("DPIA.TemplateNotFound", DPIAErrors.TemplateNotFound("t"), DPIAErrors.TemplateNotFoundCode, ErrorCategory.Internal, 500);
        yield return R("DPIA.PriorConsultationRequired (held D30)", DPIAErrors.PriorConsultationRequired(id, "r"), DPIAErrors.PriorConsultationRequiredCode, ErrorCategory.Internal, 500);
        yield return R("DPIA.DPOConsultationRequired", DPIAErrors.DPOConsultationRequired(id), DPIAErrors.DPOConsultationRequiredCode, ErrorCategory.Internal, 500);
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
        // One row per declared call: 98 categorized by #3733, the 2 already categorized consent calls and the
        // AI Act missing-gate call added by #4685 (11 calls stay uncategorized for #3420).
        Rows().Count().ShouldBe(101);
    }
}
