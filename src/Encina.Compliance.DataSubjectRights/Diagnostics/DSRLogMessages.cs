using Microsoft.Extensions.Logging;

namespace Encina.Compliance.DataSubjectRights.Diagnostics;

/// <summary>
/// High-performance structured log messages for the Data Subject Rights module.
/// </summary>
/// <remarks>
/// <para>
/// Uses the <c>[LoggerMessage]</c> source generator for zero-allocation logging in hot paths.
/// Event IDs are allocated in the 8300-8349 range to avoid collisions with other
/// Encina subsystems (GDPR uses 8100-8199, Consent uses 8200-8259,
/// LawfulBasis uses 8350-8399, Anonymization uses 8400-8499, Retention uses 8500-8599,
/// CrossBorderTransfer uses 9300-9359, ProcessorAgreements uses 9400-9499).
/// </para>
/// </remarks>
internal static partial class DSRLogMessages
{
    // Note: none of these templates carry the data subject's own identifier — it is personal data
    // and must never reach a log sink in plain text (#1429, following #1314). Correlate via
    // right type, request type, request id, field name or error code instead.

    // ========================================================================
    // Auto-registration log messages (8300-8309)
    // ========================================================================

    /// <summary>DSR auto-registration completed.</summary>
    [LoggerMessage(
        EventId = 8300,
        Level = LogLevel.Information,
        Message = "DSR auto-registration completed. PersonalDataFieldsDiscovered={FieldsDiscovered}, AssembliesScanned={AssembliesScanned}")]
    internal static partial void DSRAutoRegistrationCompleted(this ILogger logger, int fieldsDiscovered, int assembliesScanned);

    /// <summary>DSR auto-registration skipped.</summary>
    [LoggerMessage(
        EventId = 8301,
        Level = LogLevel.Debug,
        Message = "DSR auto-registration skipped (no assemblies configured or auto-registration disabled)")]
    internal static partial void DSRAutoRegistrationSkipped(this ILogger logger);

    /// <summary>Personal data field discovered during auto-registration.</summary>
    [LoggerMessage(
        EventId = 8302,
        Level = LogLevel.Debug,
        Message = "Personal data field discovered. EntityType={EntityType}, FieldName={FieldName}, Category={Category}")]
    internal static partial void PersonalDataFieldDiscovered(this ILogger logger, string entityType, string fieldName, string category);

    /// <summary>Entity type with personal data discovered during auto-registration.</summary>
    [LoggerMessage(
        EventId = 8303,
        Level = LogLevel.Debug,
        Message = "Entity with personal data discovered. EntityType={EntityType}, FieldCount={FieldCount}")]
    internal static partial void PersonalDataEntityDiscovered(this ILogger logger, string entityType, int fieldCount);

    // ========================================================================
    // Health check log messages (8310-8319)
    // ========================================================================

    /// <summary>DSR health check completed.</summary>
    [LoggerMessage(
        EventId = 8310,
        Level = LogLevel.Debug,
        Message = "DSR health check completed. Status={Status}, OverdueRequestCount={OverdueRequestCount}")]
    internal static partial void DSRHealthCheckCompleted(this ILogger logger, string status, int overdueRequestCount);

    // ========================================================================
    // Refusal of a request (8311-8312)
    // Event IDs: 8311-8312 (see EventIdRanges.ComplianceDSR)
    // ========================================================================

    /// <summary>DSR request denied with a standardised reason code.</summary>
    [LoggerMessage(
        EventId = 8311,
        Level = LogLevel.Information,
        Message = "DSR request denied. RightType={RightType}, RejectionReason={RejectionReason}")]
    internal static partial void DSRRequestDenied(this ILogger logger, string rightType, string rejectionReason);

    /// <summary>A draft-law rejection reason was used while its option is off.</summary>
    [LoggerMessage(
        EventId = 8312,
        Level = LogLevel.Warning,
        Message = "DSR rejection reason is draft law and not enabled. RejectionReason={RejectionReason}")]
    internal static partial void DSRRejectionReasonNotEnabled(this ILogger logger, string rejectionReason);

    // ========================================================================
    // Tenant isolation (8313-8314)
    // Event IDs: 8313-8314 (see EventIdRanges.ComplianceDSR)
    // ========================================================================

    /// <summary>A DSR operation was refused because the tenant context is missing or contradicted.</summary>
    [LoggerMessage(
        EventId = 8313,
        Level = LogLevel.Warning,
        Message = "DSR operation rejected: the ambient request context carries no tenant or contradicts the requested tenant. Operation={Operation}")]
    internal static partial void DSRTenantContextMissing(this ILogger logger, string operation);

    /// <summary>A multi-tenant application explicitly opted out of DSR tenant-context enforcement.</summary>
    [LoggerMessage(
        EventId = 8314,
        Level = LogLevel.Warning,
        Message = "DSR tenant context enforcement explicitly disabled (RequireTenantContext=false) while Encina.Tenancy is registered. A missing ambient tenant will run an unscoped DSR operation instead of failing closed.")]
    internal static partial void DSRTenantEnforcementOptedOut(this ILogger logger);

    // ========================================================================
    // Service lifecycle (8320-8329)
    // ========================================================================

    /// <summary>DSR request started for a specific right type.</summary>
    [LoggerMessage(
        EventId = 8320,
        Level = LogLevel.Information,
        Message = "DSR request started. RightType={RightType}")]
    internal static partial void DSRRequestStarted(this ILogger logger, string rightType);

    /// <summary>DSR request completed successfully.</summary>
    [LoggerMessage(
        EventId = 8321,
        Level = LogLevel.Information,
        Message = "DSR request completed. RightType={RightType}")]
    internal static partial void DSRRequestCompleted(this ILogger logger, string rightType);

    /// <summary>DSR request failed.</summary>
    [LoggerMessage(
        EventId = 8322,
        Level = LogLevel.Warning,
        Message = "DSR request failed. RightType={RightType}, ErrorCode={ErrorCode}")]
    internal static partial void DSRRequestFailed(this ILogger logger, string rightType, string errorCode);

    // ========================================================================
    // Access (8323-8324)
    // ========================================================================

    /// <summary>Access request completed with data location and activity counts.</summary>
    [LoggerMessage(
        EventId = 8323,
        Level = LogLevel.Information,
        Message = "Access request completed. DataLocations={DataLocations}, ProcessingActivities={ProcessingActivities}")]
    internal static partial void AccessRequestCompleted(this ILogger logger, int dataLocations, int processingActivities);

    /// <summary>Failed to retrieve processing activities for access response.</summary>
    [LoggerMessage(
        EventId = 8324,
        Level = LogLevel.Warning,
        Message = "Failed to retrieve processing activities for access response. ErrorCode={ErrorCode}")]
    internal static partial void AccessProcessingActivitiesFailed(this ILogger logger, string errorCode);

    // ========================================================================
    // Erasure (8325-8329)
    // ========================================================================

    /// <summary>Erasure operation started for a subject.</summary>
    [LoggerMessage(
        EventId = 8325,
        Level = LogLevel.Information,
        Message = "Erasure started. Reason={Reason}")]
    internal static partial void ErasureStarted(this ILogger logger, string reason);

    /// <summary>Erasure operation completed.</summary>
    [LoggerMessage(
        EventId = 8326,
        Level = LogLevel.Information,
        Message = "Erasure completed. FieldsErased={FieldsErased}, FieldsRetained={FieldsRetained}, FieldsFailed={FieldsFailed}")]
    internal static partial void ErasureCompleted(this ILogger logger, int fieldsErased, int fieldsRetained, int fieldsFailed);

    /// <summary>Erasure operation failed.</summary>
    [LoggerMessage(
        EventId = 8327,
        Level = LogLevel.Warning,
        Message = "Erasure failed. ErrorCode={ErrorCode}")]
    internal static partial void ErasureFailed(this ILogger logger, string errorCode);

    /// <summary>Individual field erased successfully.</summary>
    /// <remarks>
    /// Never logs <c>EntityId</c>: for some <see cref="IPersonalDataLocator"/> implementations
    /// (e.g. the Marten event-store locator) it is the data subject's own identifier, so it must
    /// never reach a log sink (#1429, following #1314).
    /// </remarks>
    [LoggerMessage(
        EventId = 8328,
        Level = LogLevel.Debug,
        Message = "Field erased. FieldName={FieldName}, EntityType={EntityType}")]
    internal static partial void ErasureFieldErased(this ILogger logger, string fieldName, string entityType);

    /// <summary>Individual field erasure failed.</summary>
    /// <remarks>
    /// Never logs <c>EntityId</c>: for some <see cref="IPersonalDataLocator"/> implementations
    /// (e.g. the Marten event-store locator) it is the data subject's own identifier, so it must
    /// never reach a log sink (#1429, following #1314).
    /// </remarks>
    [LoggerMessage(
        EventId = 8329,
        Level = LogLevel.Warning,
        Message = "Field erasure failed. FieldName={FieldName}, EntityType={EntityType}, ErrorCode={ErrorCode}")]
    internal static partial void ErasureFieldFailed(this ILogger logger, string fieldName, string entityType, string errorCode);

    // ========================================================================
    // Portability (8330-8333)
    // ========================================================================

    /// <summary>Portability export started.</summary>
    [LoggerMessage(
        EventId = 8330,
        Level = LogLevel.Information,
        Message = "Portability export started. Format={Format}")]
    internal static partial void PortabilityExportStarted(this ILogger logger, string format);

    /// <summary>Portability export completed.</summary>
    [LoggerMessage(
        EventId = 8331,
        Level = LogLevel.Information,
        Message = "Portability export completed. Format={Format}, PortableFields={PortableFields}, TotalFields={TotalFields}")]
    internal static partial void PortabilityExportCompleted(this ILogger logger, string format, int portableFields, int totalFields);

    /// <summary>Portability export failed.</summary>
    [LoggerMessage(
        EventId = 8332,
        Level = LogLevel.Warning,
        Message = "Portability export failed. Format={Format}, ErrorCode={ErrorCode}")]
    internal static partial void PortabilityExportFailed(this ILogger logger, string format, string errorCode);

    /// <summary>Requested export format is not supported.</summary>
    [LoggerMessage(
        EventId = 8333,
        Level = LogLevel.Warning,
        Message = "Export format not supported. Format={Format}")]
    internal static partial void ExportFormatNotSupported(this ILogger logger, string format);

    // ========================================================================
    // Rectification (8334)
    // ========================================================================

    /// <summary>Rectification refused because no rectification mechanism is configured.</summary>
    [LoggerMessage(
        EventId = 8334,
        Level = LogLevel.Warning,
        Message = "Rectification refused: no mechanism that can rectify personal data is configured")]
    internal static partial void RectificationRefused(this ILogger logger);

    // ========================================================================
    // Restriction (8335-8337)
    // ========================================================================

    /// <summary>Processing restriction applied for a subject.</summary>
    [LoggerMessage(
        EventId = 8335,
        Level = LogLevel.Information,
        Message = "Processing restriction applied. Reason={Reason}")]
    internal static partial void RestrictionApplied(this ILogger logger, string reason);

    /// <summary>Processing blocked due to active restriction (Block mode).</summary>
    [LoggerMessage(
        EventId = 8336,
        Level = LogLevel.Warning,
        Message = "Processing blocked for restricted data subject. RequestType={RequestType}")]
    internal static partial void RestrictionBlocked(this ILogger logger, string requestType);

    /// <summary>Active restriction detected but processing allowed (Warn mode).</summary>
    [LoggerMessage(
        EventId = 8337,
        Level = LogLevel.Warning,
        Message = "Processing restriction active — proceeding in Warn mode. RequestType={RequestType}")]
    internal static partial void RestrictionWarned(this ILogger logger, string requestType);

    // ========================================================================
    // Objection (8338)
    // ========================================================================

    /// <summary>Objection recorded for a subject against a processing purpose.</summary>
    [LoggerMessage(
        EventId = 8338,
        Level = LogLevel.Information,
        Message = "Objection recorded. ProcessingPurpose={ProcessingPurpose}")]
    internal static partial void ObjectionRecorded(this ILogger logger, string processingPurpose);

    // ========================================================================
    // Pipeline / restriction check (8339-8341)
    // ========================================================================

    /// <summary>Restriction check skipped because enforcement mode is Disabled.</summary>
    [LoggerMessage(
        EventId = 8339,
        Level = LogLevel.Trace,
        Message = "Restriction check skipped (enforcement disabled). RequestType={RequestType}")]
    internal static partial void RestrictionCheckDisabled(this ILogger logger, string requestType);

    /// <summary>Restriction check skipped because no personal data attributes found.</summary>
    [LoggerMessage(
        EventId = 8340,
        Level = LogLevel.Trace,
        Message = "Restriction check skipped (no personal data attributes). RequestType={RequestType}")]
    internal static partial void RestrictionCheckNoAttributes(this ILogger logger, string requestType);

    /// <summary>Subject ID could not be extracted from request — restriction check skipped.</summary>
    [LoggerMessage(
        EventId = 8341,
        Level = LogLevel.Debug,
        Message = "Subject ID not extracted — skipping restriction check. RequestType={RequestType}")]
    internal static partial void SubjectIdNotExtracted(this ILogger logger, string requestType);

    // ========================================================================
    // Notification (8342-8343)
    // ========================================================================

    /// <summary>Article 19 notification published successfully.</summary>
    [LoggerMessage(
        EventId = 8342,
        Level = LogLevel.Debug,
        Message = "Notification published. NotificationType={NotificationType}")]
    internal static partial void NotificationPublished(this ILogger logger, string notificationType);

    /// <summary>Failed to publish Article 19 notification.</summary>
    [LoggerMessage(
        EventId = 8343,
        Level = LogLevel.Warning,
        Message = "Notification publish failed. NotificationType={NotificationType}, ErrorCode={ErrorCode}")]
    internal static partial void NotificationPublishFailed(this ILogger logger, string notificationType, string errorCode);

    // ========================================================================
    // Event store / audit (8344-8345)
    // ========================================================================

    /// <summary>Event store operation failed (events serve as audit trail).</summary>
    [LoggerMessage(
        EventId = 8344,
        Level = LogLevel.Warning,
        Message = "Failed to persist aggregate event. DSRRequestId={DSRRequestId}, ErrorMessage={ErrorMessage}")]
    internal static partial void AuditEntryFailed(this ILogger logger, string dsrRequestId, string errorMessage);

    /// <summary>No personal data found for subject during erasure.</summary>
    [LoggerMessage(
        EventId = 8345,
        Level = LogLevel.Information,
        Message = "No personal data found for subject during erasure.")]
    internal static partial void ErasureNoDataFound(this ILogger logger);

    // ========================================================================
    // Restriction service error (8346)
    // ========================================================================

    /// <summary>Failed to check restriction status — proceeding without check (fail-open).</summary>
    [LoggerMessage(
        EventId = 8346,
        Level = LogLevel.Warning,
        Message = "Restriction check service error — proceeding without check. RequestType={RequestType}, ErrorCode={ErrorCode}")]
    internal static partial void RestrictionCheckStoreError(this ILogger logger, string requestType, string errorCode);

    // ========================================================================
    // Service-level errors (8347-8349)
    // ========================================================================

    /// <summary>DSR service operation failed unexpectedly.</summary>
    [LoggerMessage(
        EventId = 8347,
        Level = LogLevel.Error,
        Message = "DSR service operation failed. Operation={Operation}, ExceptionType={ExceptionType}")]
    internal static partial void DSRServiceError(this ILogger logger, string operation, string exceptionType, Exception? exception = null);

    /// <summary>DSR aggregate invalid state transition.</summary>
    [LoggerMessage(
        EventId = 8348,
        Level = LogLevel.Warning,
        Message = "DSR aggregate invalid state transition. RequestId={RequestId}, Operation={Operation}, ExceptionType={ExceptionType}")]
    internal static partial void DSRInvalidStateTransition(this ILogger logger, string requestId, string operation, string exceptionType);

    /// <summary>
    /// Subject ID of a [RestrictProcessing] request could not be resolved — the restriction check
    /// fails closed (Block mode) or proceeds with a warning (Warn mode).
    /// </summary>
    [LoggerMessage(
        EventId = 8349,
        Level = LogLevel.Warning,
        Message = "Subject ID of a [RestrictProcessing] request could not be resolved — restriction status unknown. RequestType={RequestType}, EnforcementMode={EnforcementMode}")]
    internal static partial void RestrictedRequestSubjectIdMissing(this ILogger logger, string requestType, string enforcementMode);
}
