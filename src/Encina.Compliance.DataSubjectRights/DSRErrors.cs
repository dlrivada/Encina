namespace Encina.Compliance.DataSubjectRights;

/// <summary>
/// Factory methods for Data Subject Rights-related <see cref="EncinaError"/> instances.
/// </summary>
/// <remarks>
/// Error codes follow the convention <c>dsr.{category}</c>.
/// All errors include structured metadata for observability.
/// </remarks>
public static class DSRErrors
{
    // Note: neither error metadata nor the human-readable Message ever carries the data subject's
    // own identifier (personal data) — only the request id, right type and requirement/code are
    // recorded. Message text uses a non-identifying description ("the specified data subject")
    // because Message reaches logs, ProblemDetails.Detail and other general-purpose sinks that
    // must never print a direct identifier of a person (see EncinaError.Message rule in CLAUDE.md,
    // and #1350/#1415).
    private const string SubjectDescription = "the specified data subject";
    private const string MetadataKeyRequestId = "dsrRequestId";
    private const string MetadataKeyRight = "rightType";
    private const string MetadataKeyStageDSR = "dsr_processing";

    /// <summary>Error code when a DSR request is not found.</summary>
    public const string RequestNotFoundCode = "dsr.request_not_found";

    /// <summary>Error code when a DSR request has already been completed.</summary>
    public const string RequestAlreadyCompletedCode = "dsr.request_already_completed";

    /// <summary>Error code when the data subject's identity has not been verified.</summary>
    public const string IdentityNotVerifiedCode = "dsr.identity_not_verified";

    /// <summary>Error code when a processing restriction is active for the data subject.</summary>
    public const string RestrictionActiveCode = "dsr.restriction_active";

    /// <summary>
    /// Error code when the data subject of a <see cref="RestrictProcessingAttribute"/> request cannot
    /// be resolved and the restriction check fails closed.
    /// </summary>
    public const string SubjectIdMissingCode = "dsr.subject_id_missing";

    /// <summary>Error code when a data erasure operation fails.</summary>
    public const string ErasureFailedCode = "dsr.erasure_failed";

    /// <summary>Error code when an erasure ran and at least one field could not be erased.</summary>
    public const string ErasureIncompleteCode = "dsr.erasure_incomplete";

    /// <summary>Error code when no erasure strategy that can erase data is configured.</summary>
    public const string ErasureStrategyNotConfiguredCode = "dsr.erasure_strategy_not_configured";

    /// <summary>
    /// Error code when a location belongs to another subject than the one the erasure was requested for, or
    /// names none, so it was not erased.
    /// </summary>
    public const string LocationSubjectMismatchCode = "dsr.location_subject_mismatch";

    /// <summary>
    /// Error code when a location's <see cref="PersonalDataLocation.Origin"/> is not a defined value, so it was
    /// not erased.
    /// </summary>
    public const string LocationOriginUnknownCode = "dsr.location_origin_unknown";

    /// <summary>
    /// Error code when crypto-shredding was asked to erase a location whose
    /// <see cref="PersonalDataLocation.Origin"/> is not the event store, so no key was destroyed.
    /// </summary>
    public const string LocationOriginNotEventStoreCode = "dsr.location_origin_not_event_store";

    /// <summary>
    /// Error code when crypto-shredding was asked to erase an event-store location whose entity type neither
    /// declares nor reaches a <c>[CryptoShredded]</c> property, so no key was destroyed.
    /// </summary>
    public const string LocationNotCryptoShreddedCode = "dsr.location_not_crypto_shredded";

    /// <summary>Error code when a data export operation fails.</summary>
    public const string ExportFailedCode = "dsr.export_failed";

    /// <summary>Error code when the requested export format is not supported.</summary>
    public const string FormatNotSupportedCode = "dsr.format_not_supported";

    /// <summary>Error code when the DSR request deadline has expired.</summary>
    public const string DeadlineExpiredCode = "dsr.deadline_expired";

    /// <summary>Error code when an exemption applies to the requested operation.</summary>
    public const string ExemptionAppliesCode = "dsr.exemption_applies";

    /// <summary>Error code when the data subject is not found in the system.</summary>
    public const string SubjectNotFoundCode = "dsr.subject_not_found";

    /// <summary>Error code when the personal data locator fails.</summary>
    public const string LocatorFailedCode = "dsr.locator_failed";

    /// <summary>Error code when a DSR store operation fails.</summary>
    public const string StoreErrorCode = "dsr.store_error";

    /// <summary>Error code when a data rectification operation fails.</summary>
    public const string RectificationFailedCode = "dsr.rectification_failed";

    /// <summary>Error code when no mechanism that can rectify personal data is configured.</summary>
    public const string RectificationNotConfiguredCode = "dsr.rectification_not_configured";

    /// <summary>Error code when an objection to processing is rejected.</summary>
    public const string ObjectionRejectedCode = "dsr.objection_rejected";

    /// <summary>Error code when a DSR request is invalid.</summary>
    public const string InvalidRequestCode = "dsr.invalid_request";

    /// <summary>Error code when a draft-law rejection reason is used while its option is off.</summary>
    public const string RejectionReasonNotEnabledCode = "dsr.rejection_reason_not_enabled";

    /// <summary>
    /// Error code when a DSR operation is refused because no tenant is present in the ambient
    /// request context (or a requested tenant contradicts it) and tenant isolation is required.
    /// </summary>
    public const string TenantRequiredCode = "dsr.tenant_required";

    /// <summary>Error code when a DSR service operation fails unexpectedly.</summary>
    public const string ServiceErrorCode = "dsr.service_error";

    /// <summary>Error code when event history retrieval is not yet available.</summary>
    public const string EventHistoryUnavailableCode = "dsr.event_history_unavailable";

    // --- Request lifecycle errors ---

    /// <summary>
    /// Creates an error when a DSR request is not found.
    /// </summary>
    /// <param name="requestId">The identifier of the request that was not found.</param>
    /// <returns>An error indicating the DSR request was not found.</returns>
    public static EncinaError RequestNotFound(string requestId) =>
        EncinaErrors.Create(
            code: RequestNotFoundCode,
            category: ErrorCategory.NotFound,
            message: $"DSR request '{requestId}' was not found.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRequestId] = requestId,
                [MetadataKeyStageDSR] = MetadataKeyStageDSR
            });

    /// <summary>
    /// Creates an error when a DSR request has already been completed and cannot be modified.
    /// </summary>
    /// <param name="requestId">The identifier of the completed request.</param>
    /// <returns>An error indicating the request is already completed.</returns>
    public static EncinaError RequestAlreadyCompleted(string requestId) =>
        EncinaErrors.Create(
            code: RequestAlreadyCompletedCode,
            category: ErrorCategory.Conflict,
            message: $"DSR request '{requestId}' has already been completed and cannot be modified.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRequestId] = requestId,
                [MetadataKeyStageDSR] = MetadataKeyStageDSR
            });

    /// <summary>
    /// Creates an error when the data subject's identity has not been verified.
    /// </summary>
    /// <param name="requestId">The identifier of the request requiring identity verification.</param>
    /// <returns>An error indicating identity verification is required.</returns>
    /// <remarks>
    /// Per Article 12(6), the controller may request additional information necessary to confirm
    /// the identity of the data subject before processing the request.
    /// </remarks>
    public static EncinaError IdentityNotVerified(string requestId) =>
        EncinaErrors.Create(
            code: IdentityNotVerifiedCode,
            category: ErrorCategory.Internal, // pending decision (#3733 D30): no caller yet
            message: $"Identity verification is required before processing DSR request '{requestId}'. "
                + "Per Article 12(6), the controller must confirm the identity of the data subject.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRequestId] = requestId,
                [MetadataKeyStageDSR] = MetadataKeyStageDSR,
                ["requirement"] = "article_12_6_identity_verification"
            });

    /// <summary>
    /// Creates an error when a processing restriction is active for the data subject.
    /// </summary>
    /// <param name="subjectId">The identifier of the restricted data subject.</param>
    /// <returns>An error indicating processing is restricted.</returns>
    /// <remarks>
    /// Per Article 18(2), while restriction is active, data may only be stored — not processed —
    /// except with consent, for legal claims, for protecting rights, or for important public interest.
    /// </remarks>
    public static EncinaError RestrictionActive(string subjectId) =>
        EncinaErrors.Create(
            code: RestrictionActiveCode,
            message: $"Processing is restricted for {SubjectDescription}. "
                + "Per Article 18(2), restricted data may only be stored, not processed.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStageDSR] = MetadataKeyStageDSR,
                ["requirement"] = "article_18_2_restriction"
            });

    /// <summary>
    /// Creates an error when the data subject of a request decorated with
    /// <see cref="RestrictProcessingAttribute"/> cannot be resolved, so its restriction status
    /// cannot be checked.
    /// </summary>
    /// <param name="requestType">The name of the request type whose subject is missing.</param>
    /// <returns>An error indicating the restriction check failed closed.</returns>
    /// <remarks>
    /// Returned by <c>ProcessingRestrictionPipelineBehavior</c> in <see cref="DSREnforcementMode.Block"/>
    /// mode when <see cref="DataSubjectRightsOptions.FailClosedOnMissingSubjectId"/> is <c>true</c>
    /// (the default). Proceeding without a subject would process personal data whose restriction
    /// status is unknown.
    /// </remarks>
    public static EncinaError SubjectIdMissing(string requestType) =>
        EncinaErrors.Create(
            code: SubjectIdMissingCode,
            category: ErrorCategory.InvalidRequest,
            message: $"The data subject of request '{requestType}' could not be resolved, so its processing "
                + "restriction status cannot be checked (Article 18). The request was blocked.",
            details: new Dictionary<string, object?>
            {
                ["requestType"] = requestType,
                [MetadataKeyStageDSR] = MetadataKeyStageDSR,
                ["requirement"] = "article_18_2_restriction"
            });

    // --- Operation failure errors ---

    /// <summary>
    /// Creates an error when a data erasure operation fails.
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject.</param>
    /// <param name="message">The error message describing the failure.</param>
    /// <returns>An error indicating the erasure operation failed.</returns>
    public static EncinaError ErasureFailed(string subjectId, string message) =>
        EncinaErrors.Create(
            code: ErasureFailedCode,
            category: ErrorCategory.Internal,
            message: $"Erasure failed for {SubjectDescription}: {message}",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRight] = nameof(DataSubjectRight.Erasure),
                [MetadataKeyStageDSR] = MetadataKeyStageDSR,
                ["requirement"] = "article_17_erasure"
            });

    /// <summary>
    /// Creates an error when an erasure ran and at least one field could not be erased.
    /// </summary>
    /// <param name="result">The outcome of the erasure.</param>
    /// <returns>
    /// An error whose details carry the counts <c>fieldsErased</c>, <c>fieldsRetained</c> and
    /// <c>fieldsFailed</c>, and <c>retentionReasons</c>: one <c>Type.Field: reason</c> text per retained
    /// field. No field value and no identifier is included.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="result"/> is <c>null</c>.</exception>
    public static EncinaError ErasureIncomplete(ErasureResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return EncinaErrors.Create(
            code: ErasureIncompleteCode,
            category: ErrorCategory.Internal,
            message: $"Erasure is incomplete for {SubjectDescription}: {result.FieldsFailed} field(s) could not be erased "
                + $"({result.FieldsErased} erased, {result.FieldsRetained} retained).",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRight] = nameof(DataSubjectRight.Erasure),
                [MetadataKeyStageDSR] = MetadataKeyStageDSR,
                ["requirement"] = "article_17_erasure",
                ["fieldsErased"] = result.FieldsErased,
                ["fieldsRetained"] = result.FieldsRetained,
                ["fieldsFailed"] = result.FieldsFailed,
                ["retentionReasons"] = result.RetentionReasons
                    .Select(r => $"{r.EntityType.Name}.{r.FieldName}: {r.Reason}")
                    .ToArray()
            });
    }

    /// <summary>
    /// Creates an error when no erasure strategy that can erase data is configured, so the field
    /// was not erased.
    /// </summary>
    /// <returns>An error telling the application to register its own erasure strategy.</returns>
    public static EncinaError ErasureStrategyNotConfigured() =>
        EncinaErrors.Create(
            code: ErasureStrategyNotConfiguredCode,
            category: ErrorCategory.Internal,
            message: "No erasure strategy that can erase personal data is configured, so the field was not erased. "
                + "Register an IDataErasureStrategy that persists the erasure (with Encina.Marten.GDPR, "
                + "register it before AddEncinaMartenGdpr).",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRight] = nameof(DataSubjectRight.Erasure),
                [MetadataKeyStageDSR] = MetadataKeyStageDSR,
                ["requirement"] = "article_17_erasure"
            });

    /// <summary>
    /// Creates an error when a location's <see cref="PersonalDataLocation.Origin"/> is not a defined value, so
    /// the field was not erased.
    /// </summary>
    /// <returns>An error telling the locator to set a defined origin.</returns>
    public static EncinaError LocationOriginUnknown() =>
        EncinaErrors.Create(
            code: LocationOriginUnknownCode,
            category: ErrorCategory.Internal,
            message: "The personal data location has no defined store of origin, so the field was not erased. "
                + "The locator that produced it must set PersonalDataLocation.Origin to a PersonalDataOrigin value.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRight] = nameof(DataSubjectRight.Erasure),
                [MetadataKeyStageDSR] = MetadataKeyStageDSR,
                ["requirement"] = "article_17_erasure"
            });

    /// <summary>
    /// Creates an error when crypto-shredding was asked to erase an event-store location whose entity type neither
    /// declares nor reaches a <c>[CryptoShredded]</c> property, so no key was destroyed.
    /// </summary>
    /// <returns>An error telling the locator which fields it may report as event-store fields.</returns>
    public static EncinaError LocationNotCryptoShredded() =>
        EncinaErrors.Create(
            code: LocationNotCryptoShreddedCode,
            category: ErrorCategory.Internal,
            message: "Crypto-shredding erases only [CryptoShredded] fields, and the entity type of this location has "
                + "none, so no key was destroyed. A locator must report such a field with the store that holds it.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRight] = nameof(DataSubjectRight.Erasure),
                [MetadataKeyStageDSR] = MetadataKeyStageDSR,
                ["requirement"] = "article_17_erasure"
            });

    /// <summary>
    /// Creates an error when crypto-shredding was asked to erase a location that does not come from the event
    /// store, so no key was destroyed.
    /// </summary>
    /// <returns>An error telling the caller to use the strategy of the store that holds the field.</returns>
    public static EncinaError LocationOriginNotEventStore() =>
        EncinaErrors.Create(
            code: LocationOriginNotEventStoreCode,
            category: ErrorCategory.Internal,
            message: "Crypto-shredding erases only fields of the event store, so no key was destroyed. "
                + "Erase this location with the strategy of the store that holds it.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRight] = nameof(DataSubjectRight.Erasure),
                [MetadataKeyStageDSR] = MetadataKeyStageDSR,
                ["requirement"] = "article_17_erasure"
            });

    /// <summary>
    /// Creates an error when a data export operation fails.
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject.</param>
    /// <param name="format">The requested export format.</param>
    /// <param name="message">The error message describing the failure.</param>
    /// <returns>An error indicating the export operation failed.</returns>
    public static EncinaError ExportFailed(string subjectId, ExportFormat format, string message) =>
        EncinaErrors.Create(
            code: ExportFailedCode,
            category: ErrorCategory.Internal,
            message: $"Data export failed for {SubjectDescription} in format '{format}': {message}",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRight] = nameof(DataSubjectRight.Portability),
                ["format"] = format.ToString(),
                [MetadataKeyStageDSR] = MetadataKeyStageDSR,
                ["requirement"] = "article_20_portability"
            });

    /// <summary>
    /// Creates an error when the requested export format is not supported.
    /// </summary>
    /// <param name="format">The unsupported export format.</param>
    /// <returns>An error indicating the format is not supported.</returns>
    public static EncinaError FormatNotSupported(ExportFormat format) =>
        EncinaErrors.Create(
            code: FormatNotSupportedCode,
            category: ErrorCategory.Internal,
            message: $"Export format '{format}' is not supported. No IExportFormatWriter is registered for this format.",
            details: new Dictionary<string, object?>
            {
                ["format"] = format.ToString(),
                [MetadataKeyRight] = nameof(DataSubjectRight.Portability),
                [MetadataKeyStageDSR] = MetadataKeyStageDSR
            });

    /// <summary>
    /// Creates an error when the DSR request deadline has expired.
    /// </summary>
    /// <param name="requestId">The identifier of the expired request.</param>
    /// <param name="deadlineUtc">The deadline that was exceeded.</param>
    /// <returns>An error indicating the deadline has expired.</returns>
    /// <remarks>
    /// Per Article 12(3), the controller must respond within one month of receipt, extendable
    /// by two further months for complex or numerous requests.
    /// </remarks>
    public static EncinaError DeadlineExpired(string requestId, DateTimeOffset deadlineUtc) =>
        EncinaErrors.Create(
            code: DeadlineExpiredCode,
            category: ErrorCategory.Internal, // pending decision (#3733 D35): no caller yet
            message: $"DSR request '{requestId}' deadline expired at {deadlineUtc:O}. "
                + "Per Article 12(3), requests must be fulfilled within the statutory timeframe.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRequestId] = requestId,
                ["deadlineUtc"] = deadlineUtc,
                [MetadataKeyStageDSR] = MetadataKeyStageDSR,
                ["requirement"] = "article_12_3_deadline"
            });

    /// <summary>
    /// Creates an error when an exemption applies to the requested operation.
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject.</param>
    /// <param name="exemption">The applicable exemption.</param>
    /// <param name="reason">Description of why the exemption applies.</param>
    /// <returns>An error indicating an exemption prevents the operation.</returns>
    /// <remarks>
    /// Per Article 17(3), erasure may be refused when processing is necessary for the
    /// applicable exemption reason.
    /// </remarks>
    public static EncinaError ExemptionApplies(string subjectId, ErasureExemption exemption, string reason) =>
        EncinaErrors.Create(
            code: ExemptionAppliesCode,
            category: ErrorCategory.Internal, // pending decision (#3733 D35): no caller yet
            message: $"Exemption '{exemption}' applies for {SubjectDescription}: {reason}",
            details: new Dictionary<string, object?>
            {
                ["exemption"] = exemption.ToString(),
                [MetadataKeyStageDSR] = MetadataKeyStageDSR,
                ["requirement"] = "article_17_3_exemptions"
            });

    /// <summary>
    /// Creates an error when the data subject is not found in the system.
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject that was not found.</param>
    /// <returns>An error indicating the subject was not found.</returns>
    public static EncinaError SubjectNotFound(string subjectId) =>
        EncinaErrors.Create(
            code: SubjectNotFoundCode,
            category: ErrorCategory.NotFound,
            message: "The specified data subject was not found in the system.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStageDSR] = MetadataKeyStageDSR
            });

    /// <summary>
    /// Creates an error when the personal data locator fails.
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject.</param>
    /// <param name="message">The error message describing the failure.</param>
    /// <returns>An error indicating the locator failed.</returns>
    public static EncinaError LocatorFailed(string subjectId, string message) =>
        EncinaErrors.Create(
            code: LocatorFailedCode,
            category: ErrorCategory.Internal,
            message: $"Failed to locate personal data for {SubjectDescription}: {message}",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStageDSR] = MetadataKeyStageDSR
            });

    // --- Store errors (persistence layer) ---

    /// <summary>
    /// Creates an error when a DSR store operation fails.
    /// </summary>
    /// <param name="operation">The store operation that failed (e.g., "Create", "GetById", "UpdateStatus").</param>
    /// <param name="message">The error message describing the failure.</param>
    /// <returns>An error indicating a store operation failure.</returns>
    public static EncinaError StoreError(string operation, string message) =>
        EncinaErrors.Create(
            code: StoreErrorCode,
            category: ErrorCategory.Internal,
            message: $"DSR store operation '{operation}' failed: {message}",
            details: new Dictionary<string, object?>
            {
                ["operation"] = operation,
                [MetadataKeyStageDSR] = MetadataKeyStageDSR
            });

    /// <summary>
    /// Creates an error when a data rectification operation fails.
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject.</param>
    /// <param name="fieldName">The name of the field that could not be rectified.</param>
    /// <param name="message">The error message describing the failure.</param>
    /// <returns>An error indicating the rectification failed.</returns>
    public static EncinaError RectificationFailed(string subjectId, string fieldName, string message) =>
        EncinaErrors.Create(
            code: RectificationFailedCode,
            category: ErrorCategory.Internal,
            message: $"Rectification of field '{fieldName}' failed for {SubjectDescription}: {message}",
            details: new Dictionary<string, object?>
            {
                ["fieldName"] = fieldName,
                [MetadataKeyRight] = nameof(DataSubjectRight.Rectification),
                [MetadataKeyStageDSR] = MetadataKeyStageDSR,
                ["requirement"] = "article_16_rectification"
            });

    /// <summary>
    /// Creates an error when no mechanism that can rectify personal data is configured, so nothing
    /// was rectified and no Article 19 notification was published.
    /// </summary>
    /// <returns>
    /// An error telling the application that rectification is not performed by this package. It
    /// carries no field name, no value and no identifier.
    /// </returns>
    /// <remarks>
    /// Per Article 16 the controller rectifies inaccurate data without undue delay. The package does
    /// not know where the application stores the data, so it never reports a rectification it did
    /// not perform (#5258).
    /// </remarks>
    public static EncinaError RectificationNotConfigured() =>
        EncinaErrors.Create(
            code: RectificationNotConfiguredCode,
            category: ErrorCategory.Internal,
            message: "No mechanism that can rectify personal data is configured, so nothing was rectified "
                + "and no notification was published. Rectify the data in the application's own store.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRight] = nameof(DataSubjectRight.Rectification),
                [MetadataKeyStageDSR] = MetadataKeyStageDSR,
                ["requirement"] = "article_16_rectification"
            });

    /// <summary>
    /// Creates an error when an objection to processing is rejected.
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject.</param>
    /// <param name="processingPurpose">The processing purpose that was objected to.</param>
    /// <param name="reason">The reason for rejecting the objection.</param>
    /// <returns>An error indicating the objection was rejected.</returns>
    /// <remarks>
    /// Per Article 21(1), the controller may continue processing if it demonstrates compelling
    /// legitimate grounds that override the interests, rights, and freedoms of the data subject.
    /// </remarks>
    public static EncinaError ObjectionRejected(string subjectId, string processingPurpose, string reason) =>
        EncinaErrors.Create(
            code: ObjectionRejectedCode,
            category: ErrorCategory.Internal, // pending decision (#3733 D35): no caller yet
            message: $"Objection to processing purpose '{processingPurpose}' rejected for {SubjectDescription}: {reason}",
            details: new Dictionary<string, object?>
            {
                ["processingPurpose"] = processingPurpose,
                [MetadataKeyRight] = nameof(DataSubjectRight.Objection),
                [MetadataKeyStageDSR] = MetadataKeyStageDSR,
                ["requirement"] = "article_21_objection"
            });

    /// <summary>
    /// Creates an error when a DSR request is invalid.
    /// </summary>
    /// <param name="message">Description of why the request is invalid.</param>
    /// <returns>An error indicating the request is invalid.</returns>
    public static EncinaError InvalidRequest(string message) =>
        EncinaErrors.Create(
            code: InvalidRequestCode,
            category: ErrorCategory.Internal, // pending decision (#3733 D31): transitions (Conflict) and field rules (Validation) share this code
            message: $"Invalid DSR request: {message}",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStageDSR] = MetadataKeyStageDSR
            });

    /// <summary>
    /// Creates an error when a draft-law rejection reason is used while
    /// <see cref="DataSubjectRightsOptions.EnableOmnibusArticle12RefusalGrounds"/> is off.
    /// </summary>
    /// <param name="reason">The rejection reason that is not enabled.</param>
    /// <returns>An error naming the reason and the option, never the data subject.</returns>
    public static EncinaError RejectionReasonNotEnabled(DSRRejectionReason reason) =>
        EncinaErrors.Create(
            code: RejectionReasonNotEnabledCode,
            category: ErrorCategory.Validation,
            message: $"Rejection reason '{reason}' is draft law ({reason.LegalBasis}) and is not enabled. " +
                $"Set {nameof(DataSubjectRightsOptions)}.{nameof(DataSubjectRightsOptions.EnableOmnibusArticle12RefusalGrounds)} to accept it.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyStageDSR] = MetadataKeyStageDSR,
                ["rejectionReason"] = reason.ToString()
            });

    /// <summary>
    /// Creates an error when a DSR operation is refused because tenant isolation is required and
    /// the ambient request context carries no tenant, or a requested tenant contradicts the
    /// ambient one.
    /// </summary>
    /// <param name="operation">The DSR operation that was refused.</param>
    /// <returns>
    /// An error indicating the operation was not run, so it can never read or change another
    /// tenant's requests (SPEC-002 DEC-006). Contains no tenant or subject identifier.
    /// </returns>
    public static EncinaError TenantRequired(string operation) =>
        EncinaErrors.Create(
            code: TenantRequiredCode,
            message: $"DSR operation '{operation}' was refused: tenant isolation is required and the "
                + "ambient request context carries no tenant or contradicts the requested tenant.",
            details: new Dictionary<string, object?>
            {
                ["operation"] = operation,
                [MetadataKeyStageDSR] = MetadataKeyStageDSR
            });

    /// <summary>
    /// Creates an error when a DSR service operation fails unexpectedly.
    /// </summary>
    /// <param name="operation">The service operation that failed (e.g., "SubmitRequest", "HandleErasure").</param>
    /// <param name="exception">The exception that caused the failure.</param>
    /// <returns>An error wrapping the unexpected exception.</returns>
    public static EncinaError ServiceError(string operation, Exception exception) =>
        EncinaErrors.Create(
            code: ServiceErrorCode,
            category: ErrorCategory.Internal,
            message: $"DSR service operation '{operation}' failed unexpectedly: {exception.Message}",
            details: new Dictionary<string, object?>
            {
                ["operation"] = operation,
                ["exceptionType"] = exception.GetType().Name,
                [MetadataKeyStageDSR] = MetadataKeyStageDSR
            });

    /// <summary>
    /// Creates an error when event history retrieval is not yet available.
    /// </summary>
    /// <param name="requestId">The DSR request aggregate identifier.</param>
    /// <returns>An error indicating event history is not available.</returns>
    /// <remarks>
    /// Event history retrieval requires direct Marten event stream access, which may
    /// not be available through the generic <c>IAggregateRepository</c>.
    /// </remarks>
    public static EncinaError EventHistoryUnavailable(Guid requestId) =>
        EncinaErrors.Create(
            code: EventHistoryUnavailableCode,
            category: ErrorCategory.Internal,
            message: $"Event history for DSR request '{requestId}' is not yet available. "
                + "This feature requires direct Marten event stream access (Phase 4+).",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRequestId] = requestId.ToString(),
                [MetadataKeyStageDSR] = MetadataKeyStageDSR
            });
}
