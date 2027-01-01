using Encina.Security;
using Encina.Security.ABAC;
using Encina.Security.AntiTampering;
using Encina.Security.Audit;
using Encina.Security.BreakTheGlass;
using Encina.Security.Encryption;
using Encina.Security.PII;
using Encina.Security.Sanitization;
using Encina.Security.Secrets;
using Shouldly;
using Xunit;

namespace Encina.UnitTests.Security;

/// <summary>
/// Runs every reachable <c>EncinaErrors.Create</c> producer of the security packages (Security, ABAC, Audit,
/// AntiTampering, BreakTheGlass, Encryption, PII, Sanitization, Secrets) and reads the declared category and the HTTP status
/// back (#3732, ADR-062). D30-D34 were decided on 2026-12-01 (#4695).
/// </summary>
[Trait("Category", "Unit")]
public sealed class SecurityErrorCategoryTests
{
    private static readonly Type RequestType = typeof(SecurityErrorCategoryTests);

    private sealed record Row(string Name, EncinaError Error, string Code, ErrorCategory Category, int Status);

    private static Row R(string name, EncinaError error, string code, ErrorCategory category, int status) =>
        new(name, error, code, category, status);

    private static IEnumerable<Row> Rows()
    {
        var ex = new InvalidOperationException("boom");

        // ABAC: definite denials stay 403
        yield return R("ABAC.AccessDenied", ABACErrors.AccessDenied(RequestType), ABACErrors.AccessDeniedCode, ErrorCategory.Forbidden, 403);
        yield return R("ABAC.AccessDenied(policy)", ABACErrors.AccessDenied(RequestType, "p1"), ABACErrors.AccessDeniedCode, ErrorCategory.Forbidden, 403);
        yield return R("ABAC.RequiredPolicyNotFound", ABACErrors.RequiredPolicyNotFound(RequestType, "p"), ABACErrors.RequiredPolicyNotFoundCode, ErrorCategory.Forbidden, 403);
        yield return R("ABAC.ConditionNotMet", ABACErrors.ConditionNotMet(RequestType, 0), ABACErrors.ConditionNotMetCode, ErrorCategory.Forbidden, 403);
        yield return R("ABAC.ObligationFailed", ABACErrors.ObligationFailed("o"), ABACErrors.ObligationFailedCode, ErrorCategory.Forbidden, 403);
        yield return R("ABAC.ObligationFailed(reason)", ABACErrors.ObligationFailed("o", "r"), ABACErrors.ObligationFailedCode, ErrorCategory.Forbidden, 403);
        yield return R("ABAC.DecisionAuditTenantMismatch", ABACErrors.DecisionAuditTenantMismatch(), ABACErrors.DecisionAuditTenantMismatchCode, ErrorCategory.Forbidden, 403);

        // ABAC: status changes
        yield return R("ABAC.DecisionAuditTenantRequired", ABACErrors.DecisionAuditTenantRequired(), ABACErrors.DecisionAuditTenantRequiredCode, ErrorCategory.InvalidRequest, 400);
        yield return R("ABAC.DuplicatePolicy", ABACErrors.DuplicatePolicy("p"), ABACErrors.DuplicatePolicyCode, ErrorCategory.AlreadyExists, 409);
        yield return R("ABAC.DuplicatePolicySet", ABACErrors.DuplicatePolicySet("s"), ABACErrors.DuplicatePolicySetCode, ErrorCategory.AlreadyExists, 409);
        yield return R("ABAC.PolicyChangePrincipalRequired", ABACErrors.PolicyChangePrincipalRequired(), ABACErrors.PolicyChangePrincipalRequiredCode, ErrorCategory.Unauthenticated, 401);

        // ABAC: unchanged
        yield return R("ABAC.UnauthenticatedCaller", ABACErrors.UnauthenticatedCaller(RequestType), EncinaErrorCodes.AuthorizationUnauthenticated, ErrorCategory.Unauthenticated, 401);
        yield return R("ABAC.InvalidDecisionAuditQuery", ABACErrors.InvalidDecisionAuditQuery("pageSize"), ABACErrors.InvalidDecisionAuditQueryCode, ErrorCategory.Validation, 400);
        yield return R("ABAC.Indeterminate", ABACErrors.Indeterminate(RequestType), ABACErrors.IndeterminateCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.Indeterminate(reason)", ABACErrors.Indeterminate(RequestType, "r"), ABACErrors.IndeterminateCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.EvaluationFailed", ABACErrors.EvaluationFailed(RequestType, ex), ABACErrors.EvaluationFailedCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.ObligationHandlerException", ABACErrors.ObligationHandlerException("o", typeof(InvalidOperationException)), ABACErrors.ObligationHandlerExceptionCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.AttributeResolutionFailed", ABACErrors.AttributeResolutionFailed("a", AttributeCategory.Subject), ABACErrors.AttributeResolutionFailedCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.InvalidCondition", ABACErrors.InvalidCondition("e"), ABACErrors.InvalidConditionCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.InvalidCondition(reason)", ABACErrors.InvalidCondition("e", "r"), ABACErrors.InvalidConditionCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.FunctionNotFound", ABACErrors.FunctionNotFound("f"), ABACErrors.FunctionNotFoundCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.FunctionError", ABACErrors.FunctionError("f", ex), ABACErrors.FunctionErrorCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.VariableNotFound", ABACErrors.VariableNotFound("v"), ABACErrors.VariableNotFoundCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.InvalidPolicy", ABACErrors.InvalidPolicy("p", "r"), ABACErrors.InvalidPolicyCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.InvalidPolicySet", ABACErrors.InvalidPolicySet("s", "r"), ABACErrors.InvalidPolicySetCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.CombiningFailed", ABACErrors.CombiningFailed("a"), ABACErrors.CombiningFailedCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.CombiningFailed(reason)", ABACErrors.CombiningFailed("a", "r"), ABACErrors.CombiningFailedCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.SerializationFailed", ABACErrors.SerializationFailed("t", "r"), ABACErrors.SerializationFailedCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.DeserializationFailed", ABACErrors.DeserializationFailed("t", "r"), ABACErrors.DeserializationFailedCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.StoreOperationFailed", ABACErrors.StoreOperationFailed("o", "r"), ABACErrors.StoreOperationFailedCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.PersistentStoreNotRegistered", ABACErrors.PersistentStoreNotRegistered(), ABACErrors.PersistentStoreNotRegisteredCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.CacheProviderNotRegistered", ABACErrors.CacheProviderNotRegistered(), ABACErrors.CacheProviderNotRegisteredCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.PolicyChangeAuditFailed", ABACErrors.PolicyChangeAuditFailed("c"), ABACErrors.PolicyChangeAuditFailedCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.DecisionAuditFailed", ABACErrors.DecisionAuditFailed(RequestType, "c"), ABACErrors.DecisionAuditFailedCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.DecisionAuditStoreUnavailable", ABACErrors.DecisionAuditStoreUnavailable(), ABACErrors.DecisionAuditStoreUnavailableCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.DecisionAuditRecordUnreadable", ABACErrors.DecisionAuditRecordUnreadable("c"), ABACErrors.DecisionAuditRecordUnreadableCode, ErrorCategory.Internal, 500);
        yield return R("ABAC.DecisionAuditExportIncomplete", ABACErrors.DecisionAuditExportIncomplete(1, "c"), ABACErrors.DecisionAuditExportIncompleteCode, ErrorCategory.Internal, 500);

        // ABAC policy store lookups stay NotFound (D34, decided 2026-12-01)
        yield return R("ABAC.PolicyNotFound", ABACErrors.PolicyNotFound("p"), ABACErrors.PolicyNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("ABAC.PolicySetNotFound", ABACErrors.PolicySetNotFound("s"), ABACErrors.PolicySetNotFoundCode, ErrorCategory.NotFound, 404);

        // Security
        yield return R("Security.Unauthenticated", SecurityErrors.Unauthenticated(RequestType), EncinaErrorCodes.AuthorizationUnauthenticated, ErrorCategory.Unauthenticated, 401);
        yield return R("Security.MissingContext", SecurityErrors.MissingContext(RequestType), EncinaErrorCodes.AuthorizationUnauthenticated, ErrorCategory.Unauthenticated, 401);
        yield return R("Security.InsufficientRoles", SecurityErrors.InsufficientRoles(RequestType, ["a"], "u"), EncinaErrorCodes.AuthorizationInsufficientRoles, ErrorCategory.Forbidden, 403);
        yield return R("Security.InsufficientRoles(all)", SecurityErrors.InsufficientRoles(RequestType, ["a"], null, true), EncinaErrorCodes.AuthorizationInsufficientRoles, ErrorCategory.Forbidden, 403);
        yield return R("Security.PermissionDenied", SecurityErrors.PermissionDenied(RequestType, ["a"], "u"), EncinaErrorCodes.AuthorizationPermissionDenied, ErrorCategory.Forbidden, 403);
        yield return R("Security.PermissionDenied(all)", SecurityErrors.PermissionDenied(RequestType, ["a"], null, true), EncinaErrorCodes.AuthorizationPermissionDenied, ErrorCategory.Forbidden, 403);
        yield return R("Security.ClaimMissing", SecurityErrors.ClaimMissing(RequestType, "c", null, "u"), EncinaErrorCodes.AuthorizationClaimMissing, ErrorCategory.Forbidden, 403);
        yield return R("Security.ClaimMissing(value)", SecurityErrors.ClaimMissing(RequestType, "c", "v", "u"), EncinaErrorCodes.AuthorizationClaimMissing, ErrorCategory.Forbidden, 403);
        yield return R("Security.NotOwner", SecurityErrors.NotOwner(RequestType, "Owner", "u"), EncinaErrorCodes.AuthorizationNotOwner, ErrorCategory.Forbidden, 403);

        // Audit
        yield return R("Audit.StoreError", OperationAuditErrors.StoreError("op", ex), OperationAuditErrors.StoreErrorCode, ErrorCategory.Internal, 500);
        yield return R("Audit.MaskingFailed", OperationAuditErrors.MaskingFailed("r", "c"), OperationAuditErrors.MaskingFailedCode, ErrorCategory.Internal, 500);
        yield return R("Audit.WriteFailed", OperationAuditErrors.WriteFailed("r", "c"), OperationAuditErrors.WriteFailedCode, ErrorCategory.Internal, 500);
        yield return R("ReadAudit.StoreError", ReadAuditErrors.StoreError("op", ex), ReadAuditErrors.StoreErrorCode, ErrorCategory.Internal, 500);
        yield return R("ReadAudit.PurgeFailed", ReadAuditErrors.PurgeFailed(ex), ReadAuditErrors.PurgeFailedCode, ErrorCategory.Internal, 500);
        yield return R("ReadAudit.NotFound", ReadAuditErrors.NotFound("t", "1"), ReadAuditErrors.NotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("ReadAudit.InvalidQuery", ReadAuditErrors.InvalidQuery("r"), ReadAuditErrors.InvalidQueryCode, ErrorCategory.Validation, 400);
        yield return R("ReadAudit.PurposeRequired", ReadAuditErrors.PurposeRequired("t", "u"), ReadAuditErrors.PurposeRequiredCode, ErrorCategory.InvalidRequest, 400);

        // BreakTheGlass
        yield return R("BTG.ValidationFailed", BreakTheGlassErrors.ValidationFailed("reason_required"), BreakTheGlassErrors.ValidationFailedCode, ErrorCategory.Validation, 400);
        yield return R("BTG.ScopeUnknown", BreakTheGlassErrors.ScopeUnknown(), BreakTheGlassErrors.ScopeUnknownCode, ErrorCategory.Validation, 400);
        yield return R("BTG.AlreadyActive", BreakTheGlassErrors.AlreadyActive(), BreakTheGlassErrors.AlreadyActiveCode, ErrorCategory.AlreadyExists, 409);
        yield return R("BTG.NotActive", BreakTheGlassErrors.NotActive(), BreakTheGlassErrors.NotActiveCode, ErrorCategory.Conflict, 409);
        yield return R("BTG.AlreadyReviewed", BreakTheGlassErrors.AlreadyReviewed(), BreakTheGlassErrors.AlreadyReviewedCode, ErrorCategory.Conflict, 409);
        yield return R("BTG.SelfReview", BreakTheGlassErrors.SelfReview(), BreakTheGlassErrors.SelfReviewCode, ErrorCategory.Forbidden, 403);
        yield return R("BTG.NotFound", BreakTheGlassErrors.NotFound(), BreakTheGlassErrors.NotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("BTG.AuditFailed", BreakTheGlassErrors.AuditFailed(), BreakTheGlassErrors.AuditFailedCode, ErrorCategory.Internal, 500);
        yield return R("BTG.StoreFailed", BreakTheGlassErrors.StoreFailed(), BreakTheGlassErrors.StoreFailedCode, ErrorCategory.Internal, 500);
        yield return R("BTG.StoreFailed(exception)", BreakTheGlassErrors.StoreFailed(ex), BreakTheGlassErrors.StoreFailedCode, ErrorCategory.Internal, 500);
        // tenant_required stays uncategorized until #3420: today's status is kept by the legacy inference.
        yield return R("BTG.TenantRequired (#3420)", BreakTheGlassErrors.TenantRequired(), BreakTheGlassErrors.TenantRequiredCode, ErrorCategory.Internal, 500);

        // AntiTampering (#3422). KeyNotFound also serves the signing side, so it stays a server fault.
        yield return R("AntiTampering.SignatureInvalid", AntiTamperingErrors.SignatureInvalid("k"), AntiTamperingErrors.SignatureInvalidCode, ErrorCategory.Unauthenticated, 401);
        yield return R("AntiTampering.SignatureMissing", AntiTamperingErrors.SignatureMissing("h"), AntiTamperingErrors.SignatureMissingCode, ErrorCategory.InvalidRequest, 400);
        yield return R("AntiTampering.TimestampExpired", AntiTamperingErrors.TimestampExpired(DateTimeOffset.UnixEpoch, 5), AntiTamperingErrors.TimestampExpiredCode, ErrorCategory.Unauthenticated, 401);
        yield return R("AntiTampering.NonceReused", AntiTamperingErrors.NonceReused("n"), AntiTamperingErrors.NonceReusedCode, ErrorCategory.Unauthenticated, 401);
        yield return R("AntiTampering.NonceMissing", AntiTamperingErrors.NonceMissing("h"), AntiTamperingErrors.NonceMissingCode, ErrorCategory.InvalidRequest, 400);
        yield return R("AntiTampering.KeyNotFound", AntiTamperingErrors.KeyNotFound("k"), AntiTamperingErrors.KeyNotFoundCode, ErrorCategory.Internal, 500);
        yield return R("AntiTampering.NoHttpContext", AntiTamperingErrors.NoHttpContext("T"), AntiTamperingErrors.NoHttpContextCode, ErrorCategory.Internal, 500);

        // Encryption, PII, Sanitization
        yield return R("Encryption.KeyNotFound", EncryptionErrors.KeyNotFound("k"), EncryptionErrors.KeyNotFoundCode, ErrorCategory.Internal, 500);
        yield return R("Encryption.EncryptionFailed", EncryptionErrors.EncryptionFailed("k"), EncryptionErrors.EncryptionFailedCode, ErrorCategory.Internal, 500);
        yield return R("Encryption.InvalidCiphertext", EncryptionErrors.InvalidCiphertext(), EncryptionErrors.InvalidCiphertextCode, ErrorCategory.Internal, 500);
        yield return R("Encryption.InvalidCiphertext(property)", EncryptionErrors.InvalidCiphertext("P"), EncryptionErrors.InvalidCiphertextCode, ErrorCategory.Internal, 500);
        yield return R("Encryption.AlgorithmNotSupported", EncryptionErrors.AlgorithmNotSupported(EncryptionAlgorithm.Aes256Gcm), EncryptionErrors.AlgorithmNotSupportedCode, ErrorCategory.Internal, 500);
        yield return R("Encryption.KeyRotationFailed", EncryptionErrors.KeyRotationFailed(), EncryptionErrors.KeyRotationFailedCode, ErrorCategory.Internal, 500);
        yield return R("PII.MaskingFailed", PIIErrors.MaskingFailed("T"), PIIErrors.MaskingFailedCode, ErrorCategory.Internal, 500);
        yield return R("PII.StrategyNotFound", PIIErrors.StrategyNotFound(PIIType.Email), PIIErrors.StrategyNotFoundCode, ErrorCategory.Internal, 500);
        yield return R("PII.StrategyNotFound(field)", PIIErrors.StrategyNotFound(PIIType.Email, "F"), PIIErrors.StrategyNotFoundCode, ErrorCategory.Internal, 500);
        yield return R("PII.SerializationFailed", PIIErrors.SerializationFailed("T"), PIIErrors.SerializationFailedCode, ErrorCategory.Internal, 500);
        yield return R("Sanitization.ProfileNotFound", SanitizationErrors.ProfileNotFound("p"), SanitizationErrors.ProfileNotFoundCode, ErrorCategory.Internal, 500);
        yield return R("Sanitization.PropertyError", SanitizationErrors.PropertyError("P"), SanitizationErrors.PropertyErrorCode, ErrorCategory.Internal, 500);

        // Secrets
        yield return R("Secrets.CircuitBreakerOpen", SecretsErrors.CircuitBreakerOpen("p"), SecretsErrors.CircuitBreakerOpenCode, ErrorCategory.Unavailable, 503);
        yield return R("Secrets.ResilienceTimeout", SecretsErrors.ResilienceTimeout("s", TimeSpan.FromSeconds(3)), SecretsErrors.ResilienceTimeoutCode, ErrorCategory.Timeout, 504);
        yield return R("Secrets.RotationFailed", SecretsErrors.RotationFailed("s"), SecretsErrors.RotationFailedCode, ErrorCategory.Internal, 500);
        yield return R("Secrets.RotationFailed(reason)", SecretsErrors.RotationFailed("s", "r", ex), SecretsErrors.RotationFailedCode, ErrorCategory.Internal, 500);
        yield return R("Secrets.CacheFailure", SecretsErrors.CacheFailure("s"), SecretsErrors.CacheFailureCode, ErrorCategory.Internal, 500);
        yield return R("Secrets.DeserializationFailed", SecretsErrors.DeserializationFailed("s", typeof(string)), SecretsErrors.DeserializationFailedCode, ErrorCategory.Internal, 500);
        yield return R("Secrets.InjectionFailed", SecretsErrors.InjectionFailed("s", "P"), SecretsErrors.InjectionFailedCode, ErrorCategory.Internal, 500);
        yield return R("Secrets.FailoverExhausted", SecretsErrors.FailoverExhausted("s", 2), SecretsErrors.FailoverExhaustedCode, ErrorCategory.Unavailable, 503);
        yield return R("Secrets.AuditFailed", SecretsErrors.AuditFailed("s"), SecretsErrors.AuditFailedCode, ErrorCategory.Internal, 500);
        yield return R("Secrets.NotFound", SecretsErrors.NotFound("s"), SecretsErrors.NotFoundCode, ErrorCategory.Internal, 500);
        yield return R("Secrets.AccessDenied", SecretsErrors.AccessDenied("s"), SecretsErrors.AccessDeniedCode, ErrorCategory.Internal, 500);
        yield return R("Secrets.AccessDenied(reason)", SecretsErrors.AccessDenied("s", "r"), SecretsErrors.AccessDeniedCode, ErrorCategory.Internal, 500);
        yield return R("Secrets.ProviderUnavailable", SecretsErrors.ProviderUnavailable("p"), SecretsErrors.ProviderUnavailableCode, ErrorCategory.Unavailable, 503);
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
    public void Rows_CoverEveryAbacFactory()
    {
        var factories = typeof(ABACErrors)
            .GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(m => m.ReturnType == typeof(EncinaError))
            .Select(m => m.Name)
            .Distinct()
            .ToList();

        var covered = Rows()
            .Where(r => r.Name.StartsWith("ABAC.", StringComparison.Ordinal))
            .Select(r => r.Name["ABAC.".Length..].Split('(', ' ')[0])
            .ToHashSet(StringComparer.Ordinal);

        factories.Except(covered).ShouldBeEmpty();
    }
}
