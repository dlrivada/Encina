using Encina.Audit.Marten.Crypto;

namespace Encina.Audit.Marten;

/// <summary>
/// Factory methods for Marten audit store-related <see cref="EncinaError"/> instances.
/// </summary>
/// <remarks>
/// <para>
/// Error codes follow the convention <c>audit.marten.{category}</c>.
/// All errors include structured metadata for observability and debugging.
/// </para>
/// <para>
/// For encryption-related errors that originate from the underlying crypto infrastructure,
/// see <c>CryptoShreddingErrors</c> in <c>Encina.Marten.GDPR</c>.
/// </para>
/// </remarks>
public static class MartenAuditErrors
{
    private const string MetadataKeyStage = "stage";
    private const string MetadataStageAuditMarten = "audit-marten";

    /// <summary>Error code when encryption of audit entry PII fields fails.</summary>
    public const string EncryptionFailedCode = "audit.marten.encryption_failed";

    /// <summary>Error code when decryption of audit entry PII fields fails.</summary>
    public const string DecryptionFailedCode = "audit.marten.decryption_failed";

    /// <summary>Error code when a temporal encryption key is not found.</summary>
    public const string KeyNotFoundCode = "audit.marten.key_not_found";

    /// <summary>Error code when temporal key destruction fails.</summary>
    public const string KeyDestructionFailedCode = "audit.marten.key_destruction_failed";

    /// <summary>Error code when projection processing fails.</summary>
    public const string ProjectionFailedCode = "audit.marten.projection_failed";

    /// <summary>Error code when an audit query fails.</summary>
    public const string QueryFailedCode = "audit.marten.query_failed";

    /// <summary>Error code when the Marten store is unavailable.</summary>
    public const string StoreUnavailableCode = "audit.marten.store_unavailable";

    /// <summary>Error code when a temporal key period identifier is invalid.</summary>
    public const string InvalidPeriodCode = "audit.marten.invalid_period";

    /// <summary>Error code when the erasure reference given to a key destruction is not valid.</summary>
    public const string InvalidErasureReferenceCode = "audit.marten.invalid_erasure_reference";

    /// <summary>Error code indicating the retention reference given to a key destruction is not valid.</summary>
    public const string InvalidRetentionReferenceCode = "audit.marten.invalid_retention_reference";

    /// <summary>Error code indicating the entry has been crypto-shredded.</summary>
    public const string ShreddedEntryCode = "audit.marten.shredded_entry";

    /// <summary>Error code when the principal is authenticated but lacks the permission to resolve audit events.</summary>
    public const string ResolutionForbiddenCode = "audit.marten.resolution_forbidden";

    /// <summary>Error code when a resolution is requested without an authenticated principal.</summary>
    public const string ResolutionPrincipalRequiredCode = "audit.marten.resolution_principal_required";

    /// <summary>Error code when the reason given to a resolution is blank or too long.</summary>
    public const string InvalidResolutionReasonCode = "audit.marten.invalid_resolution_reason";

    /// <summary>Error code when the event to resolve does not exist on the given trail.</summary>
    public const string ResolutionEventNotFoundCode = "audit.marten.resolution_event_not_found";

    /// <summary>Error code when the field does not belong to the trail, or the kind does not allow the field.</summary>
    public const string InvalidResolutionFieldCode = "audit.marten.invalid_resolution_field";

    /// <summary>
    /// Creates an error when the principal lacks the permission to resolve audit events.
    /// </summary>
    /// <returns>An error indicating the principal is not allowed to resolve audit events. It carries no identity.</returns>
    public static EncinaError ResolutionForbidden() =>
        EncinaErrors.Create(
            code: ResolutionForbiddenCode,
            category: ErrorCategory.Forbidden,
            message: "The principal is not allowed to resolve audit events. Nothing was resolved.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStage] = MetadataStageAuditMarten
            });

    /// <summary>
    /// Creates an error when a resolution is requested without an authenticated principal.
    /// </summary>
    /// <returns>An error indicating a principal is required to resolve an audit event.</returns>
    public static EncinaError ResolutionPrincipalRequired() =>
        EncinaErrors.Create(
            code: ResolutionPrincipalRequiredCode,
            category: ErrorCategory.Unauthenticated,
            message: "Resolving an audit event requires an authenticated principal. Nothing was resolved.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStage] = MetadataStageAuditMarten
            });

    /// <summary>
    /// Creates an error when the reason given to a resolution is blank or longer than the allowed length.
    /// </summary>
    /// <returns>An error indicating the reason is not valid. It carries no part of the reason.</returns>
    public static EncinaError InvalidResolutionReason() =>
        EncinaErrors.Create(
            code: InvalidResolutionReasonCode,
            category: ErrorCategory.Internal, // pending decision (#3735 D21)
            message: "The resolution reason is not valid: it must be non-blank and at most 500 characters. Nothing was resolved.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStage] = MetadataStageAuditMarten
            });

    /// <summary>
    /// Creates an error when the event to resolve does not exist on the given trail.
    /// </summary>
    /// <returns>An error indicating the event was not found. It carries no event identity.</returns>
    public static EncinaError ResolutionEventNotFound() =>
        EncinaErrors.Create(
            code: ResolutionEventNotFoundCode,
            category: ErrorCategory.NotFound,
            message: "The audit event to resolve was not found on the given trail. Nothing was resolved.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStage] = MetadataStageAuditMarten
            });

    /// <summary>
    /// Creates an error when the field does not belong to the trail, or the resolution kind does not allow the field.
    /// </summary>
    /// <returns>An error indicating the field is not valid for the trail and kind.</returns>
    public static EncinaError InvalidResolutionField() =>
        EncinaErrors.Create(
            code: InvalidResolutionFieldCode,
            category: ErrorCategory.Internal, // pending decision (#3735 D21)
            message: "The field is not valid for the given audit trail and resolution kind. Nothing was resolved.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStage] = MetadataStageAuditMarten
            });

    /// <summary>
    /// Creates an error when encryption of audit entry PII fields fails.
    /// </summary>
    /// <param name="entryId">The audit entry identifier.</param>
    /// <param name="period">The temporal key period that was used.</param>
    /// <param name="exception">The exception that caused the failure, if any.</param>
    /// <returns>An error indicating PII encryption failed for the audit entry.</returns>
    public static EncinaError EncryptionFailed(
        Guid entryId,
        string period,
        Exception? exception = null) =>
        EncinaErrors.Create(
            code: EncryptionFailedCode,
            category: ErrorCategory.Internal,
            message: $"Failed to encrypt PII fields for audit entry '{entryId}' using temporal key period '{period}'.",
            exception: exception,
            details: new Dictionary<string, object?>
            {
                ["entryId"] = entryId,
                ["period"] = period,
                [MetadataKeyStage] = MetadataStageAuditMarten
            });

    /// <summary>
    /// Creates an error when decryption of audit entry PII fields fails.
    /// </summary>
    /// <param name="entryId">The audit entry identifier.</param>
    /// <param name="period">The temporal key period that was used.</param>
    /// <param name="exception">The exception that caused the failure, if any.</param>
    /// <returns>An error indicating PII decryption failed for the audit entry.</returns>
    public static EncinaError DecryptionFailed(
        Guid entryId,
        string period,
        Exception? exception = null) =>
        EncinaErrors.Create(
            code: DecryptionFailedCode,
            category: ErrorCategory.Internal,
            message: $"Failed to decrypt PII fields for audit entry '{entryId}' from temporal key period '{period}'.",
            exception: exception,
            details: new Dictionary<string, object?>
            {
                ["entryId"] = entryId,
                ["period"] = period,
                [MetadataKeyStage] = MetadataStageAuditMarten
            });

    /// <summary>
    /// Creates an error when a temporal encryption key cannot be found.
    /// </summary>
    /// <param name="period">The temporal key period that was requested.</param>
    /// <returns>An error indicating the temporal key was not found.</returns>
    public static EncinaError KeyNotFound(string period) =>
        EncinaErrors.Create(
            code: KeyNotFoundCode,
            category: ErrorCategory.Internal,
            message: $"Temporal encryption key for period '{period}' was not found. It may have been destroyed via crypto-shredding.",
            details: new Dictionary<string, object?>
            {
                ["period"] = period,
                [MetadataKeyStage] = MetadataStageAuditMarten
            });

    /// <summary>
    /// Creates an error when temporal key destruction fails.
    /// </summary>
    /// <param name="olderThanUtc">The cutoff date for key destruction.</param>
    /// <param name="exception">The exception that caused the failure, if any.</param>
    /// <returns>An error indicating key destruction failed.</returns>
    public static EncinaError KeyDestructionFailed(
        DateTime olderThanUtc,
        Exception? exception = null) =>
        EncinaErrors.Create(
            code: KeyDestructionFailedCode,
            category: ErrorCategory.Internal,
            message: $"Failed to destroy temporal keys older than '{olderThanUtc:O}'.",
            exception: exception,
            details: new Dictionary<string, object?>
            {
                ["olderThanUtc"] = olderThanUtc,
                [MetadataKeyStage] = MetadataStageAuditMarten
            });

    /// <summary>
    /// Creates an error when the audit projection processing fails.
    /// </summary>
    /// <param name="projectionName">The name of the projection that failed.</param>
    /// <param name="exception">The exception that caused the failure, if any.</param>
    /// <returns>An error indicating projection processing failed.</returns>
    public static EncinaError ProjectionFailed(
        string projectionName,
        Exception? exception = null) =>
        EncinaErrors.Create(
            code: ProjectionFailedCode,
            category: ErrorCategory.Internal,
            message: $"Audit projection '{projectionName}' failed to process events.",
            exception: exception,
            details: new Dictionary<string, object?>
            {
                ["projectionName"] = projectionName,
                [MetadataKeyStage] = MetadataStageAuditMarten
            });

    /// <summary>
    /// Creates an error when an audit query fails.
    /// </summary>
    /// <param name="queryType">The type of query that failed (e.g., "ByEntity", "ByUser", "Flexible").</param>
    /// <param name="exception">The exception that caused the failure, if any.</param>
    /// <returns>An error indicating the audit query failed.</returns>
    public static EncinaError QueryFailed(
        string queryType,
        Exception? exception = null) =>
        EncinaErrors.Create(
            code: QueryFailedCode,
            category: ErrorCategory.Internal,
            message: $"Audit query '{queryType}' failed.",
            exception: exception,
            details: new Dictionary<string, object?>
            {
                ["queryType"] = queryType,
                [MetadataKeyStage] = MetadataStageAuditMarten
            });

    /// <summary>
    /// Creates an error when the Marten store is unavailable.
    /// </summary>
    /// <param name="operation">The operation that failed (e.g., "RecordAsync", "QueryAsync").</param>
    /// <param name="exception">The exception that caused the failure, if any.</param>
    /// <returns>An error indicating the Marten store is unavailable.</returns>
    public static EncinaError StoreUnavailable(
        string operation,
        Exception? exception = null) =>
        EncinaErrors.Create(
            code: StoreUnavailableCode,
            category: ErrorCategory.Internal, // pending decision (#3735 D24)
            message: $"Marten audit store is unavailable for operation '{operation}'.",
            exception: exception,
            details: new Dictionary<string, object?>
            {
                ["operation"] = operation,
                [MetadataKeyStage] = MetadataStageAuditMarten
            });

    /// <summary>
    /// Creates an error when a temporal key period identifier is invalid.
    /// </summary>
    /// <param name="period">The invalid period identifier.</param>
    /// <returns>An error indicating the period identifier is invalid.</returns>
    public static EncinaError InvalidPeriod(string? period) =>
        EncinaErrors.Create(
            code: InvalidPeriodCode,
            category: ErrorCategory.Internal, // pending decision (#3735 D21)
            message: $"Invalid temporal key period: '{period ?? "(null)"}'. Period must be a non-empty string in the expected format (e.g., '2026-03', '2026-Q1', '2026').",
            details: new Dictionary<string, object?>
            {
                ["period"] = period,
                [MetadataKeyStage] = MetadataStageAuditMarten
            });

    /// <summary>
    /// Creates an error when the erasure reference given to a key destruction has a blank request id or actor,
    /// or no request date.
    /// </summary>
    /// <returns>An error indicating the erasure reference is not valid. It carries no part of the reference.</returns>
    public static EncinaError InvalidErasureReference() =>
        EncinaErrors.Create(
            code: InvalidErasureReferenceCode,
            category: ErrorCategory.Internal, // pending decision (#3735 D21)
            message: "The erasure reference is not valid: it needs a non-blank request id, a non-blank actor and a request date. No keys were destroyed.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStage] = MetadataStageAuditMarten
            });

    /// <summary>
    /// Creates an error when the retention reference given to a key destruction has a blank policy id or actor,
    /// or no cutoff or execution date.
    /// </summary>
    /// <returns>An error indicating the retention reference is not valid. It carries no part of the reference.</returns>
    public static EncinaError InvalidRetentionReference() =>
        EncinaErrors.Create(
            code: InvalidRetentionReferenceCode,
            category: ErrorCategory.Internal, // pending decision (#3735 D21)
            message: "The retention reference is not valid: it needs a non-blank policy id, a non-blank actor, a cutoff date and an execution date. No keys were destroyed.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStage] = MetadataStageAuditMarten
            });

    /// <summary>
    /// Returns the error for an invalid destruction reference, or <c>null</c> when the reference is absent or valid.
    /// </summary>
    internal static EncinaError? RejectInvalidReference(KeyDestructionReference? reference) => reference switch
    {
        { IsValid: true } or null => (EncinaError?)null,
        RetentionReference => InvalidRetentionReference(),
        _ => InvalidErasureReference()
    };

    /// <summary>
    /// Creates an error indicating the audit entry has been crypto-shredded.
    /// </summary>
    /// <param name="entryId">The audit entry identifier.</param>
    /// <param name="period">The temporal key period that was destroyed.</param>
    /// <returns>An informational error indicating the entry's PII has been shredded.</returns>
    public static EncinaError ShreddedEntry(
        Guid entryId,
        string period) =>
        EncinaErrors.Create(
            code: ShreddedEntryCode,
            category: ErrorCategory.Internal, // pending decision (#3735 D27): no caller yet
            message: $"Audit entry '{entryId}' has been crypto-shredded. PII fields for temporal period '{period}' are permanently unreadable.",
            details: new Dictionary<string, object?>
            {
                ["entryId"] = entryId,
                ["period"] = period,
                [MetadataKeyStage] = MetadataStageAuditMarten
            });
}
