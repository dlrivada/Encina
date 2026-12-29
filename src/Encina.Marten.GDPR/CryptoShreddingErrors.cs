using Encina.Security.Encryption;

namespace Encina.Marten.GDPR;

/// <summary>
/// Factory methods for crypto-shredding-related <see cref="EncinaError"/> instances.
/// </summary>
/// <remarks>
/// <para>
/// Error codes follow the convention <c>crypto.{category}</c>.
/// All errors include structured metadata for observability and debugging.
/// </para>
/// <para>
/// For key-not-found scenarios, use <see cref="EncryptionErrors.KeyNotFound"/> directly
/// to avoid duplicating error codes across the encryption infrastructure.
/// </para>
/// </remarks>
public static class CryptoShreddingErrors
{
    // Note: neither error metadata nor the human-readable Message ever carries the data subject's
    // own identifier (personal data) — only the property name, operation and stage are recorded.
    // Message text uses a non-identifying description ("the specified data subject") because
    // Message reaches logs, ProblemDetails.Detail and other general-purpose sinks that must never
    // print a direct identifier of a person (see EncinaError.Message rule in CLAUDE.md, and
    // #1350/#1415).
    private const string SubjectDescription = "the specified data subject";
    private const string MetadataKeyStage = "stage";
    private const string MetadataStageCryptoShredding = "crypto-shredding";

    /// <summary>Error code when attempting to operate on a forgotten subject.</summary>
    public const string SubjectForgottenCode = "crypto.subject_forgotten";

    /// <summary>Error code when the keys of a subject that has none are to be deleted.</summary>
    public const string SubjectHasNoKeysCode = "crypto.subject_has_no_keys";

    /// <summary>Error code when PII field encryption fails during serialization.</summary>
    public const string EncryptionFailedCode = "crypto.encryption_failed";

    /// <summary>Error code when PII field decryption fails during deserialization.</summary>
    public const string DecryptionFailedCode = "crypto.decryption_failed";

    /// <summary>Error code when subject key rotation fails.</summary>
    public const string KeyRotationFailedCode = "crypto.key_rotation_failed";

    /// <summary>Error code when the key store encounters an infrastructure error.</summary>
    public const string KeyStoreErrorCode = "crypto.key_store_error";

    /// <summary>Error code when an invalid or empty subject identifier is provided.</summary>
    public const string InvalidSubjectIdCode = "crypto.invalid_subject_id";

    /// <summary>Error code when attempting to create a key for a subject that already has one.</summary>
    public const string KeyAlreadyExistsCode = "crypto.key_already_exists";

    /// <summary>Error code when crypto-shredding serialization/deserialization fails.</summary>
    public const string SerializationErrorCode = "crypto.serialization_error";

    /// <summary>Error code when <c>[CryptoShredded]</c> attribute is misconfigured.</summary>
    public const string AttributeMisconfiguredCode = "crypto.attribute_misconfigured";

    /// <summary>Error code when a stored <c>[CryptoShredded]</c> value is not a v2 token or the tombstone.</summary>
    public const string EnvelopeMalformedCode = "crypto.envelope_malformed";

    /// <summary>Error code when the authentication tag or associated data of a stored value does not match.</summary>
    public const string IntegrityCheckFailedCode = "crypto.integrity_check_failed";

    /// <summary>Error code when the Marten store serializer is not the crypto-shredding serializer.</summary>
    public const string SerializerUnsupportedCode = "crypto.serializer_unsupported";

    /// <summary>Error code when an application-store location reached the erasure router and no other strategy is registered.</summary>
    public const string ErasureStrategyMissingCode = "crypto.erasure_strategy_missing";

    /// <summary>
    /// Creates an error when a stored value is neither a v2 token nor the tombstone.
    /// </summary>
    /// <param name="propertyName">The property whose stored value is malformed.</param>
    /// <returns>An error indicating a malformed stored value.</returns>
    public static EncinaError EnvelopeMalformed(string propertyName) =>
        EncinaErrors.Create(
            code: EnvelopeMalformedCode,
            category: ErrorCategory.Internal,
            message: $"The stored value of PII property '{propertyName}' is not a crypto-shredding token.",
            details: new Dictionary<string, object?>
            {
                ["propertyName"] = propertyName,
                [MetadataKeyStage] = MetadataStageCryptoShredding
            });

    /// <summary>
    /// Creates an error when the integrity check of a stored value fails.
    /// </summary>
    /// <param name="propertyName">The property whose stored value failed the integrity check.</param>
    /// <returns>An error indicating an integrity check failure.</returns>
    public static EncinaError IntegrityCheckFailed(string propertyName) =>
        EncinaErrors.Create(
            code: IntegrityCheckFailedCode,
            category: ErrorCategory.Internal,
            message: $"The stored value of PII property '{propertyName}' failed its integrity check.",
            details: new Dictionary<string, object?>
            {
                ["propertyName"] = propertyName,
                [MetadataKeyStage] = MetadataStageCryptoShredding
            });

    /// <summary>
    /// Creates an error when the Marten store serializer is not the crypto-shredding serializer.
    /// </summary>
    /// <param name="serializerType">The type of the serializer found on the store.</param>
    /// <returns>An error indicating an unsupported serializer.</returns>
    public static EncinaError SerializerUnsupported(Type serializerType) =>
        EncinaErrors.Create(
            code: SerializerUnsupportedCode,
            category: ErrorCategory.Internal,
            message: $"The Marten store serializer '{serializerType.Name}' is not the crypto-shredding serializer.",
            details: new Dictionary<string, object?>
            {
                ["serializerType"] = serializerType.FullName,
                [MetadataKeyStage] = MetadataStageCryptoShredding
            });

    /// <summary>
    /// Creates an error when a location of an application store reached the erasure router and no other
    /// erasure strategy is registered.
    /// </summary>
    /// <param name="entityType">The entity type of the location.</param>
    /// <returns>An error indicating that no erasure strategy can handle the location.</returns>
    public static EncinaError ErasureStrategyMissing(Type entityType) =>
        EncinaErrors.Create(
            code: ErasureStrategyMissingCode,
            category: ErrorCategory.Internal,
            message: $"No erasure strategy is registered for personal data of '{entityType.Name}' outside the Marten event store.",
            details: new Dictionary<string, object?>
            {
                ["entityType"] = entityType.FullName,
                [MetadataKeyStage] = MetadataStageCryptoShredding
            });

    /// <summary>
    /// Creates an error indicating the subject has already been cryptographically forgotten.
    /// </summary>
    /// <param name="subjectId">The identifier of the forgotten subject.</param>
    /// <returns>An error indicating the subject has been forgotten (GDPR Article 17).</returns>
    public static EncinaError SubjectForgotten(string subjectId) =>
        EncinaErrors.Create(
            code: SubjectForgottenCode,
            category: ErrorCategory.Conflict,
            message: "The specified data subject has been cryptographically forgotten. "
                + "PII is permanently unreadable.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStage] = MetadataStageCryptoShredding
            });

    /// <summary>
    /// Creates an error when the keys of a subject that has none are to be deleted: nothing was erased, and the
    /// subject is not marked as forgotten (#5404).
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject.</param>
    /// <returns>An error indicating that the subject has no encryption keys.</returns>
    public static EncinaError SubjectHasNoKeys(string subjectId) =>
        EncinaErrors.Create(
            code: SubjectHasNoKeysCode,
            category: ErrorCategory.NotFound,
            message: $"No encryption key exists for {SubjectDescription}. Nothing was erased.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStage] = MetadataStageCryptoShredding
            });

    /// <summary>
    /// Creates an error when encryption of a PII field fails during event serialization.
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject.</param>
    /// <param name="propertyName">The name of the property that failed to encrypt.</param>
    /// <param name="exception">The exception that caused the failure, if any.</param>
    /// <returns>An error indicating PII encryption failed.</returns>
    public static EncinaError EncryptionFailed(
        string subjectId,
        string propertyName,
        Exception? exception = null) =>
        EncinaErrors.Create(
            code: EncryptionFailedCode,
            category: ErrorCategory.Internal,
            message: $"Failed to encrypt PII property '{propertyName}' for {SubjectDescription}.",
            exception: exception,
            details: new Dictionary<string, object?>
            {
                ["propertyName"] = propertyName,
                [MetadataKeyStage] = MetadataStageCryptoShredding
            });

    /// <summary>
    /// Creates an error when decryption of a PII field fails during event deserialization.
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject.</param>
    /// <param name="propertyName">The name of the property that failed to decrypt.</param>
    /// <param name="exception">The exception that caused the failure, if any.</param>
    /// <returns>An error indicating PII decryption failed.</returns>
    public static EncinaError DecryptionFailed(
        string subjectId,
        string propertyName,
        Exception? exception = null) =>
        EncinaErrors.Create(
            code: DecryptionFailedCode,
            category: ErrorCategory.Internal,
            message: $"Failed to decrypt PII property '{propertyName}' for {SubjectDescription}.",
            exception: exception,
            details: new Dictionary<string, object?>
            {
                ["propertyName"] = propertyName,
                [MetadataKeyStage] = MetadataStageCryptoShredding
            });

    /// <summary>
    /// Creates an error when key rotation fails for a subject.
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject.</param>
    /// <param name="exception">The exception that caused the rotation failure, if any.</param>
    /// <returns>An error indicating key rotation failed.</returns>
    public static EncinaError KeyRotationFailed(
        string subjectId,
        Exception? exception = null) =>
        EncinaErrors.Create(
            code: KeyRotationFailedCode,
            category: ErrorCategory.Internal,
            message: $"Key rotation failed for {SubjectDescription}.",
            exception: exception,
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStage] = MetadataStageCryptoShredding
            });

    /// <summary>
    /// Creates an error when the key store encounters an infrastructure failure.
    /// </summary>
    /// <param name="operation">The operation that failed (e.g., "GetKey", "DeleteKeys").</param>
    /// <param name="exception">The exception that caused the failure, if any.</param>
    /// <returns>An error indicating a key store infrastructure failure.</returns>
    public static EncinaError KeyStoreError(
        string operation,
        Exception? exception = null) =>
        EncinaErrors.Create(
            code: KeyStoreErrorCode,
            category: ErrorCategory.Internal,
            message: $"Key store error during '{operation}'.",
            exception: exception,
            details: new Dictionary<string, object?>
            {
                ["operation"] = operation,
                [MetadataKeyStage] = MetadataStageCryptoShredding
            });

    /// <summary>
    /// Creates an error when an invalid or empty subject identifier is provided.
    /// </summary>
    /// <param name="subjectId">The invalid subject identifier that was provided.</param>
    /// <returns>An error indicating the subject identifier is invalid.</returns>
    public static EncinaError InvalidSubjectId(string? subjectId) =>
        EncinaErrors.Create(
            code: InvalidSubjectIdCode,
            category: ErrorCategory.Internal, // pending decision (#3735 D21: split by cause, see #4736)
            message: $"Invalid subject identifier for {SubjectDescription}: "
                + "the identifier must be a non-empty string.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStage] = MetadataStageCryptoShredding
            });

    /// <summary>
    /// Creates an error when attempting to create a key for a subject that already has an active key.
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject.</param>
    /// <returns>An error indicating a key already exists for this subject.</returns>
    public static EncinaError KeyAlreadyExists(string subjectId) =>
        EncinaErrors.Create(
            code: KeyAlreadyExistsCode,
            category: ErrorCategory.AlreadyExists,
            message: $"An active encryption key already exists for {SubjectDescription}. Use key rotation instead.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStage] = MetadataStageCryptoShredding
            });

    /// <summary>
    /// Creates an error when the crypto-shredding serializer encounters a serialization failure.
    /// </summary>
    /// <param name="eventType">The type of event that failed to serialize/deserialize.</param>
    /// <param name="exception">The exception that caused the failure, if any.</param>
    /// <returns>An error indicating a serialization failure.</returns>
    public static EncinaError SerializationError(
        Type eventType,
        Exception? exception = null) =>
        EncinaErrors.Create(
            code: SerializationErrorCode,
            category: ErrorCategory.Internal,
            message: $"Crypto-shredding serialization error for event type '{eventType.Name}'.",
            exception: exception,
            details: new Dictionary<string, object?>
            {
                ["eventType"] = eventType.FullName,
                [MetadataKeyStage] = MetadataStageCryptoShredding
            });

    /// <summary>
    /// Creates an error when a <c>[CryptoShredded]</c> attribute is misconfigured.
    /// </summary>
    /// <param name="propertyName">The name of the misconfigured property.</param>
    /// <param name="declaringType">The type that declares the misconfigured property.</param>
    /// <param name="reason">The problem flags of the misconfiguration (never a message or a value).</param>
    /// <returns>An error indicating attribute misconfiguration.</returns>
    public static EncinaError AttributeMisconfigured(
        string propertyName,
        Type declaringType,
        string reason) =>
        EncinaErrors.Create(
            code: AttributeMisconfiguredCode,
            category: ErrorCategory.Internal,
            message: $"[CryptoShredded] attribute on '{declaringType.Name}.{propertyName}' is misconfigured: {reason}",
            details: new Dictionary<string, object?>
            {
                ["propertyName"] = propertyName,
                ["declaringType"] = declaringType.FullName,
                ["reason"] = reason,
                [MetadataKeyStage] = MetadataStageCryptoShredding
            });
}
