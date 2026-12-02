using Encina.Audit.Marten;
using Shouldly;

namespace Encina.UnitTests.AuditMarten;

/// <summary>
/// Runs every <c>EncinaErrors.Create</c> producer of <see cref="MartenAuditErrors"/> and reads the code, the
/// declared category and the HTTP status back (#4735, ADR-062). The row marked "held" keeps today's category
/// (Internal, 500): <c>audit.marten.shredded_entry</c> has no caller yet (D27).
/// </summary>
[Trait("Category", "Unit")]
[Trait("Provider", "Marten")]
public sealed class MartenAuditErrorCategoryTests
{
    private sealed record Row(string Name, EncinaError Error, string Code, ErrorCategory Category, int Status);

    private static Row R(string name, EncinaError error, string code, ErrorCategory category, int status) =>
        new(name, error, code, category, status);

    private static IEnumerable<Row> Rows()
    {
        var ex = new InvalidOperationException("boom");
        var id = Guid.NewGuid();

        yield return R("ResolutionForbidden", MartenAuditErrors.ResolutionForbidden(), MartenAuditErrors.ResolutionForbiddenCode, ErrorCategory.Forbidden, 403);
        yield return R("ResolutionPrincipalRequired", MartenAuditErrors.ResolutionPrincipalRequired(), MartenAuditErrors.ResolutionPrincipalRequiredCode, ErrorCategory.Unauthenticated, 401);
        yield return R("InvalidResolutionReason", MartenAuditErrors.InvalidResolutionReason(), MartenAuditErrors.InvalidResolutionReasonCode, ErrorCategory.Validation, 400);
        yield return R("ResolutionEventNotFound", MartenAuditErrors.ResolutionEventNotFound(), MartenAuditErrors.ResolutionEventNotFoundCode, ErrorCategory.NotFound, 404);
        yield return R("InvalidResolutionField", MartenAuditErrors.InvalidResolutionField(), MartenAuditErrors.InvalidResolutionFieldCode, ErrorCategory.Validation, 400);
        yield return R("EncryptionFailed", MartenAuditErrors.EncryptionFailed(id, "2026-03", ex), MartenAuditErrors.EncryptionFailedCode, ErrorCategory.Internal, 500);
        yield return R("DecryptionFailed", MartenAuditErrors.DecryptionFailed(id, "2026-03", ex), MartenAuditErrors.DecryptionFailedCode, ErrorCategory.Internal, 500);
        yield return R("KeyNotFound", MartenAuditErrors.KeyNotFound("2026-03"), MartenAuditErrors.KeyNotFoundCode, ErrorCategory.Internal, 500);
        yield return R("KeyDestructionFailed", MartenAuditErrors.KeyDestructionFailed(DateTime.UtcNow, ex), MartenAuditErrors.KeyDestructionFailedCode, ErrorCategory.Internal, 500);
        yield return R("ProjectionFailed", MartenAuditErrors.ProjectionFailed("p", ex), MartenAuditErrors.ProjectionFailedCode, ErrorCategory.Internal, 500);
        yield return R("QueryFailed", MartenAuditErrors.QueryFailed("q", ex), MartenAuditErrors.QueryFailedCode, ErrorCategory.Internal, 500);
        yield return R("StoreUnavailable", MartenAuditErrors.StoreUnavailable("op", ex), MartenAuditErrors.StoreUnavailableCode, ErrorCategory.Internal, 500);
        yield return R("InvalidPeriod", MartenAuditErrors.InvalidPeriod(null), MartenAuditErrors.InvalidPeriodCode, ErrorCategory.Validation, 400);
        yield return R("InvalidErasureReference", MartenAuditErrors.InvalidErasureReference(), MartenAuditErrors.InvalidErasureReferenceCode, ErrorCategory.Validation, 400);
        yield return R("InvalidRetentionReference", MartenAuditErrors.InvalidRetentionReference(), MartenAuditErrors.InvalidRetentionReferenceCode, ErrorCategory.Validation, 400);
        yield return R("ShreddedEntry (held D27)", MartenAuditErrors.ShreddedEntry(id, "2026-03"), MartenAuditErrors.ShreddedEntryCode, ErrorCategory.Internal, 500);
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
    public void Rows_CoverEveryDeclaredCall()
    {
        Rows().Count().ShouldBe(16);
    }

    [Fact]
    public void Codes_AreUnchanged()
    {
        Rows().Select(r => r.Code).Order(StringComparer.Ordinal).ShouldBe(
        [
            "audit.marten.decryption_failed",
            "audit.marten.encryption_failed",
            "audit.marten.invalid_erasure_reference",
            "audit.marten.invalid_period",
            "audit.marten.invalid_resolution_field",
            "audit.marten.invalid_resolution_reason",
            "audit.marten.invalid_retention_reference",
            "audit.marten.key_destruction_failed",
            "audit.marten.key_not_found",
            "audit.marten.projection_failed",
            "audit.marten.query_failed",
            "audit.marten.resolution_event_not_found",
            "audit.marten.resolution_forbidden",
            "audit.marten.resolution_principal_required",
            "audit.marten.shredded_entry",
            "audit.marten.store_unavailable",
        ]);
    }
}
