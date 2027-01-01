namespace Encina.Security.Encryption;

/// <summary>
/// Factory methods for encryption-related <see cref="EncinaError"/> instances.
/// </summary>
/// <remarks>
/// Error codes follow the convention <c>encryption.{category}</c>.
/// All errors include structured metadata for observability and debugging.
/// </remarks>
public static class EncryptionErrors
{
    private const string MetadataKeyStage = "stage";
    private const string MetadataStageEncryption = "encryption";

    /// <summary>Error code when the requested encryption key is not found.</summary>
    public const string KeyNotFoundCode = "encryption.key_not_found";

    /// <summary>Error code when the encryption primitive fails while encrypting a value.</summary>
    public const string EncryptionFailedCode = "encryption.encryption_failed";

    /// <summary>Error code when the ciphertext is invalid or corrupted.</summary>
    public const string InvalidCiphertextCode = "encryption.invalid_ciphertext";

    /// <summary>Error code when the requested encryption algorithm is not supported.</summary>
    public const string AlgorithmNotSupportedCode = "encryption.algorithm_not_supported";

    /// <summary>Error code when key rotation fails.</summary>
    public const string KeyRotationFailedCode = "encryption.key_rotation_failed";

    /// <summary>Error code when a tenant is required and the context carries none.</summary>
    public const string TenantRequiredCode = "encryption.tenant_required";

    /// <summary>Error code when a context uses the purpose reserved for message payloads.</summary>
    public const string ReservedPurposeCode = "encryption.reserved_purpose";

    /// <summary>
    /// Creates an error when a context uses the purpose reserved for message payloads
    /// (<c>"Encina.Messaging.Payload.v1"</c>), which would derive the key of an encrypted message.
    /// </summary>
    /// <returns>An error indicating the purpose is reserved.</returns>
    public static EncinaError ReservedPurpose() =>
        EncinaErrors.Create(
            code: ReservedPurposeCode,
            category: ErrorCategory.InvalidRequest,
            message: "The purpose is reserved for message payloads and cannot be used for a field.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStage] = MetadataStageEncryption
            });

    /// <summary>
    /// Creates an error when a tenant is required (<see cref="EncryptionOptions.RequireTenant"/>)
    /// and the encryption context carries none; it applies to encryption and to decryption.
    /// </summary>
    /// <returns>An error indicating the tenant is required.</returns>
    public static EncinaError TenantRequired() =>
        EncinaErrors.Create(
            code: TenantRequiredCode,
            category: ErrorCategory.InvalidRequest,
            message: "A tenant is required for encryption and decryption but the context carries none.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStage] = MetadataStageEncryption
            });

    /// <summary>
    /// Creates an error when an encryption key cannot be found.
    /// </summary>
    /// <param name="keyId">The key identifier that was not found.</param>
    /// <returns>An error indicating the key was not found.</returns>
    public static EncinaError KeyNotFound(string keyId) =>
        EncinaErrors.Create(
            code: KeyNotFoundCode,
            category: ErrorCategory.Internal,
            message: $"Encryption key '{keyId}' was not found.",
            details: new Dictionary<string, object?>
            {
                ["keyId"] = keyId,
                [MetadataKeyStage] = MetadataStageEncryption
            });

    /// <summary>
    /// Creates an error when the encryption primitive fails while encrypting a value.
    /// </summary>
    /// <param name="keyId">The key identifier used for the encryption attempt.</param>
    /// <param name="exception">
    /// The exception that caused the failure, if any. It is kept on the error's exception
    /// property only; its message is never copied into the error message.
    /// </param>
    /// <returns>An error indicating encryption failed.</returns>
    public static EncinaError EncryptionFailed(
        string keyId,
        Exception? exception = null) =>
        EncinaErrors.Create(
            code: EncryptionFailedCode,
            category: ErrorCategory.Internal,
            message: $"Encryption failed with key '{keyId}'.",
            exception: exception,
            details: new Dictionary<string, object?>
            {
                ["keyId"] = keyId,
                [MetadataKeyStage] = MetadataStageEncryption
            });

    /// <summary>
    /// Creates an error when the ciphertext is invalid or corrupted.
    /// </summary>
    /// <param name="propertyName">The name of the property with invalid ciphertext, if applicable.</param>
    /// <returns>An error indicating the ciphertext is invalid.</returns>
    public static EncinaError InvalidCiphertext(string? propertyName = null) =>
        EncinaErrors.Create(
            code: InvalidCiphertextCode,
            category: ErrorCategory.Internal,
            message: propertyName is not null
                ? $"Invalid or corrupted ciphertext for property '{propertyName}'."
                : "Invalid or corrupted ciphertext.",
            details: new Dictionary<string, object?>
            {
                ["propertyName"] = propertyName,
                [MetadataKeyStage] = MetadataStageEncryption
            });

    /// <summary>
    /// Creates an error when the requested encryption algorithm is not supported.
    /// </summary>
    /// <param name="algorithm">The algorithm that is not supported.</param>
    /// <returns>An error indicating the algorithm is not supported.</returns>
    public static EncinaError AlgorithmNotSupported(EncryptionAlgorithm algorithm) =>
        EncinaErrors.Create(
            code: AlgorithmNotSupportedCode,
            category: ErrorCategory.Internal,
            message: $"Encryption algorithm '{algorithm}' is not supported.",
            details: new Dictionary<string, object?>
            {
                ["algorithm"] = algorithm.ToString(),
                [MetadataKeyStage] = MetadataStageEncryption
            });

    /// <summary>
    /// Creates an error when key rotation fails.
    /// </summary>
    /// <param name="exception">The exception that caused the rotation failure, if any.</param>
    /// <returns>An error indicating key rotation failed.</returns>
    public static EncinaError KeyRotationFailed(Exception? exception = null) =>
        EncinaErrors.Create(
            code: KeyRotationFailedCode,
            category: ErrorCategory.Internal,
            message: "Encryption key rotation failed.",
            exception: exception,
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStage] = MetadataStageEncryption
            });
}
