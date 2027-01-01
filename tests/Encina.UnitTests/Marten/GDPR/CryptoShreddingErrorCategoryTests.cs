using Encina.Marten.GDPR;
using Shouldly;

namespace Encina.UnitTests.Marten.GDPR;

/// <summary>
/// Runs every <c>EncinaErrors.Create</c> producer of <see cref="CryptoShreddingErrors"/> and reads the code, the
/// declared category and the HTTP status back (#4735, ADR-062). The row marked "held" keeps today's category
/// (Internal, 500) until the code is split by cause (#4736).
/// </summary>
[Trait("Category", "Unit")]
[Trait("Provider", "Marten")]
public sealed class CryptoShreddingErrorCategoryTests
{
    private sealed record Row(string Name, EncinaError Error, string Code, ErrorCategory Category, int Status);

    private static Row R(string name, EncinaError error, string code, ErrorCategory category, int status) =>
        new(name, error, code, category, status);

    private static IEnumerable<Row> Rows()
    {
        var ex = new InvalidOperationException("boom");

        yield return R("EnvelopeMalformed", CryptoShreddingErrors.EnvelopeMalformed("p"), CryptoShreddingErrors.EnvelopeMalformedCode, ErrorCategory.Internal, 500);
        yield return R("IntegrityCheckFailed", CryptoShreddingErrors.IntegrityCheckFailed("p"), CryptoShreddingErrors.IntegrityCheckFailedCode, ErrorCategory.Internal, 500);
        yield return R("SerializerUnsupported", CryptoShreddingErrors.SerializerUnsupported(typeof(string)), CryptoShreddingErrors.SerializerUnsupportedCode, ErrorCategory.Internal, 500);
        yield return R("ErasureStrategyMissing", CryptoShreddingErrors.ErasureStrategyMissing(typeof(string)), CryptoShreddingErrors.ErasureStrategyMissingCode, ErrorCategory.Internal, 500);
        yield return R("SubjectForgotten", CryptoShreddingErrors.SubjectForgotten("s"), CryptoShreddingErrors.SubjectForgottenCode, ErrorCategory.Conflict, 409);
        yield return R("SubjectHasNoKeys", CryptoShreddingErrors.SubjectHasNoKeys("s"), CryptoShreddingErrors.SubjectHasNoKeysCode, ErrorCategory.NotFound, 404);
        yield return R("EncryptionFailed", CryptoShreddingErrors.EncryptionFailed("s", "p", ex), CryptoShreddingErrors.EncryptionFailedCode, ErrorCategory.Internal, 500);
        yield return R("DecryptionFailed", CryptoShreddingErrors.DecryptionFailed("s", "p", ex), CryptoShreddingErrors.DecryptionFailedCode, ErrorCategory.Internal, 500);
        yield return R("KeyRotationFailed", CryptoShreddingErrors.KeyRotationFailed("s", ex), CryptoShreddingErrors.KeyRotationFailedCode, ErrorCategory.Internal, 500);
        yield return R("KeyStoreError", CryptoShreddingErrors.KeyStoreError("op", ex), CryptoShreddingErrors.KeyStoreErrorCode, ErrorCategory.Internal, 500);
        yield return R("InvalidSubjectId (held D21, #4736)", CryptoShreddingErrors.InvalidSubjectId(null), CryptoShreddingErrors.InvalidSubjectIdCode, ErrorCategory.Internal, 500);
        yield return R("KeyAlreadyExists", CryptoShreddingErrors.KeyAlreadyExists("s"), CryptoShreddingErrors.KeyAlreadyExistsCode, ErrorCategory.AlreadyExists, 409);
        yield return R("SerializationError", CryptoShreddingErrors.SerializationError(typeof(string), ex), CryptoShreddingErrors.SerializationErrorCode, ErrorCategory.Internal, 500);
        yield return R("AttributeMisconfigured", CryptoShreddingErrors.AttributeMisconfigured("p", typeof(string), "r"), CryptoShreddingErrors.AttributeMisconfiguredCode, ErrorCategory.Internal, 500);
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
    public void SubjectHasNoKeys_NeverCarriesTheSubjectId()
    {
        var error = CryptoShreddingErrors.SubjectHasNoKeys("subject-secret-42");

        error.Message.ShouldNotContain("subject-secret-42");
        error.GetDetails().Values.ShouldNotContain("subject-secret-42");
    }

    [Fact]
    public void Rows_CoverEveryDeclaredCall()
    {
        Rows().Count().ShouldBe(14);
    }

    [Fact]
    public void Codes_AreUnchanged()
    {
        Rows().Select(r => r.Code).Order(StringComparer.Ordinal).ShouldBe(
        [
            "crypto.attribute_misconfigured",
            "crypto.decryption_failed",
            "crypto.encryption_failed",
            "crypto.envelope_malformed",
            "crypto.erasure_strategy_missing",
            "crypto.integrity_check_failed",
            "crypto.invalid_subject_id",
            "crypto.key_already_exists",
            "crypto.key_rotation_failed",
            "crypto.key_store_error",
            "crypto.serialization_error",
            "crypto.serializer_unsupported",
            "crypto.subject_forgotten",
            "crypto.subject_has_no_keys",
        ]);
    }
}
