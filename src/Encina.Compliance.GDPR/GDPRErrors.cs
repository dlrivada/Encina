using Encina.Diagnostics;

namespace Encina.Compliance.GDPR;

/// <summary>
/// Factory methods for GDPR compliance-related <see cref="EncinaError"/> instances.
/// </summary>
/// <remarks>
/// Error codes follow the convention <c>gdpr.{category}</c>.
/// All errors include structured metadata for observability.
/// </remarks>
public static class GDPRErrors
{
    private const string MetadataKeyRequestType = "requestType";
    private const string MetadataKeyBasis = "lawfulBasis";
    private const string MetadataKeyStage = "stage";
    private const string MetadataStageGDPR = "gdpr_compliance";
    private const string MetadataStageLawfulBasis = "lawful_basis";

    /// <summary>Error code when a processing activity is not registered in the RoPA.</summary>
    public const string UnregisteredActivityCode = "gdpr.unregistered_activity";

    /// <summary>Error code when a request fails GDPR compliance validation.</summary>
    public const string ComplianceValidationFailedCode = "gdpr.compliance_validation_failed";

    /// <summary>Error code when the registry lookup fails.</summary>
    public const string RegistryLookupFailedCode = "gdpr.registry_lookup_failed";

    /// <summary>Error code when no lawful basis is declared for a request type.</summary>
    public const string LawfulBasisNotDeclaredCode = "gdpr.lawful_basis_not_declared";

    /// <summary>Error code when consent is required but no consent record was found.</summary>
    public const string ConsentNotFoundCode = "gdpr.consent_not_found";

    /// <summary>Error code when the data subject identifier cannot be determined from the request.</summary>
    public const string SubjectIdMissingCode = "gdpr.subject_id_missing";

    /// <summary>Error code when a Legitimate Interest Assessment (LIA) reference is missing.</summary>
    public const string LIANotFoundCode = "gdpr.lia_not_found";

    /// <summary>Error code when a LIA exists but has not been approved.</summary>
    public const string LIANotApprovedCode = "gdpr.lia_not_approved";

    /// <summary>Error code when the consent status provider is not registered but consent basis is declared.</summary>
    public const string ConsentProviderNotRegisteredCode = "gdpr.consent_provider_not_registered";

    /// <summary>Error code when a lawful basis store operation fails.</summary>
    public const string LawfulBasisStoreErrorCode = "gdpr.lawful_basis_store_error";

    /// <summary>Error code when a LIA store operation fails.</summary>
    public const string LIAStoreErrorCode = "gdpr.lia_store_error";

    /// <summary>Error code when a processing activity store operation fails.</summary>
    public const string ProcessingActivityStoreErrorCode = "gdpr.processing_activity_store_error";

    /// <summary>Error code when a duplicate processing activity is detected.</summary>
    public const string ProcessingActivityDuplicateCode = "gdpr.processing_activity_duplicate";

    /// <summary>Error code when a processing activity is not found for update.</summary>
    public const string ProcessingActivityNotFoundCode = "gdpr.processing_activity_not_found";

    /// <summary>
    /// Creates an error for unregistered processing activity.
    /// </summary>
    /// <param name="requestType">The request type that has no registered processing activity.</param>
    /// <returns>An error indicating the processing activity is not registered.</returns>
    public static EncinaError UnregisteredActivity(Type requestType) =>
        EncinaErrors.Create(
            code: UnregisteredActivityCode,
            category: ErrorCategory.Internal,
            message: $"No processing activity is registered for '{requestType.Name}'. "
                + "All personal data processing must be documented in the Record of Processing Activities (Article 30).",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRequestType] = requestType.FullName,
                [MetadataKeyStage] = MetadataStageGDPR,
                ["requirement"] = "article_30_ropa"
            });

    /// <summary>
    /// Creates an error when GDPR compliance validation fails.
    /// </summary>
    /// <param name="requestType">The request type that failed compliance validation.</param>
    /// <param name="errors">The compliance validation errors.</param>
    /// <returns>An error indicating compliance validation failure.</returns>
    public static EncinaError ComplianceValidationFailed(Type requestType, IReadOnlyList<string> errors) =>
        EncinaErrors.Create(
            code: ComplianceValidationFailedCode,
            category: ErrorCategory.Forbidden,
            message: $"GDPR compliance validation failed for '{requestType.Name}': {string.Join("; ", errors)}",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRequestType] = requestType.FullName,
                [MetadataKeyStage] = MetadataStageGDPR,
                ["requirement"] = "compliance_validation",
                ["errors"] = errors
            });

    /// <summary>
    /// Creates an error when the registry lookup fails.
    /// </summary>
    /// <param name="requestType">The request type whose registry lookup failed.</param>
    /// <param name="innerError">The underlying error from the registry.</param>
    /// <returns>
    /// An error indicating registry lookup failure. Its details hold the code of <paramref name="innerError"/> under
    /// <c>innerErrorCode</c> (<c>encina.unknown</c> when it has none); the inner message is never copied, because
    /// it can carry personal data.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="requestType"/> or <paramref name="innerError"/> is <c>null</c>.</exception>
    public static EncinaError RegistryLookupFailed(Type requestType, EncinaError innerError)
    {
        ArgumentNullException.ThrowIfNull(requestType);
        ArgumentNullException.ThrowIfNull(innerError);

        return EncinaErrors.Create(
            code: RegistryLookupFailedCode,
            category: ErrorCategory.Internal,
            message: $"Failed to look up processing activity for '{requestType.Name}'.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRequestType] = requestType.FullName,
                [MetadataKeyStage] = MetadataStageGDPR,
                ["requirement"] = "registry_access",
                ["innerErrorCode"] = innerError.GetCode().IfNone("encina.unknown")
            });
    }

    // --- Lawful Basis errors (Article 6) ---

    /// <summary>
    /// Creates an error when no lawful basis is declared for a request type.
    /// </summary>
    /// <param name="requestType">The request type missing a lawful basis declaration.</param>
    /// <returns>An error indicating no lawful basis is declared.</returns>
    public static EncinaError LawfulBasisNotDeclared(Type requestType) =>
        EncinaErrors.Create(
            code: LawfulBasisNotDeclaredCode,
            category: ErrorCategory.Internal,
            message: $"No lawful basis is declared for '{requestType.Name}'. "
                + "All personal data processing must have a lawful basis under Article 6(1).",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRequestType] = requestType.FullName,
                [MetadataKeyStage] = MetadataStageLawfulBasis,
                ["requirement"] = "article_6_lawful_basis"
            });

    /// <summary>
    /// Creates an error when consent-based processing has no active consent record.
    /// </summary>
    /// <param name="requestType">The request type requiring consent.</param>
    /// <param name="subjectId">
    /// The data subject identifier, if available. Never included in <see cref="EncinaError.Message"/>
    /// or in the returned error's details: the identifier is accepted for call-site symmetry with
    /// other lawful-basis checks, but nothing here surfaces it (#1426).
    /// </param>
    /// <returns>An error indicating consent was not found.</returns>
    public static EncinaError ConsentNotFound(Type requestType, string? subjectId = null) =>
        EncinaErrors.Create(
            code: ConsentNotFoundCode,
            category: ErrorCategory.Internal, // #3420 owns (#3734 D25): FailedPrecondition when the #3420 slice lands
            message: $"No active consent found for '{requestType.Name}'. "
                + "Consent-based processing (Article 6(1)(a)) requires the data subject's active consent.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRequestType] = requestType.FullName,
                [MetadataKeyBasis] = nameof(LawfulBasis.Consent),
                [MetadataKeyStage] = MetadataStageLawfulBasis,
                ["requirement"] = "article_6_1_a_consent"
            });

    /// <summary>
    /// Creates an error when consent-based processing cannot determine the data subject of a request.
    /// </summary>
    /// <param name="requestType">The request type whose data subject identifier could not be determined.</param>
    /// <returns>An <see cref="ErrorCategory.InvalidRequest"/> error with code <see cref="SubjectIdMissingCode"/>.</returns>
    /// <remarks>
    /// This differs from <see cref="ConsentNotFound"/>: no consent lookup took place because there is no
    /// subject to look up. The message carries no data subject identifier.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="requestType"/> is <c>null</c>.</exception>
    public static EncinaError SubjectIdMissing(Type requestType)
    {
        ArgumentNullException.ThrowIfNull(requestType);

        return EncinaErrors.Create(
            code: SubjectIdMissingCode,
            category: ErrorCategory.InvalidRequest,
            message: $"The data subject of '{requestType.Name}' could not be determined, so consent "
                + "(Article 6(1)(a)) cannot be verified.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRequestType] = requestType.FullName,
                [MetadataKeyBasis] = nameof(LawfulBasis.Consent),
                [MetadataKeyStage] = MetadataStageLawfulBasis,
                ["requirement"] = "article_6_1_a_consent"
            });
    }

    /// <summary>
    /// Creates an error when a Legitimate Interest Assessment reference is missing.
    /// </summary>
    /// <param name="requestType">The request type claiming legitimate interests basis.</param>
    /// <returns>An error indicating the LIA reference is missing.</returns>
    public static EncinaError LIANotFound(Type requestType) =>
        EncinaErrors.Create(
            code: LIANotFoundCode,
            category: ErrorCategory.Internal,
            message: $"No Legitimate Interest Assessment (LIA) reference found for '{requestType.Name}'. "
                + "Legitimate interests basis (Article 6(1)(f)) requires a documented balancing test.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRequestType] = requestType.FullName,
                [MetadataKeyBasis] = nameof(LawfulBasis.LegitimateInterests),
                [MetadataKeyStage] = MetadataStageLawfulBasis,
                ["requirement"] = "article_6_1_f_lia"
            });

    /// <summary>
    /// Creates an error when a LIA exists but has not been approved.
    /// </summary>
    /// <param name="requestType">The request type whose LIA is not approved.</param>
    /// <param name="liaReference">The LIA reference identifier.</param>
    /// <returns>An error indicating the LIA is not approved.</returns>
    public static EncinaError LIANotApproved(Type requestType, string liaReference) =>
        EncinaErrors.Create(
            code: LIANotApprovedCode,
            category: ErrorCategory.Internal, // #3420 owns (#3734 D25): FailedPrecondition when the #3420 slice lands
            message: $"Legitimate Interest Assessment '{liaReference}' for '{requestType.Name}' has not been approved. "
                + "Processing cannot proceed until the LIA is reviewed and approved.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRequestType] = requestType.FullName,
                [MetadataKeyBasis] = nameof(LawfulBasis.LegitimateInterests),
                [MetadataKeyStage] = MetadataStageLawfulBasis,
                ["requirement"] = "article_6_1_f_lia_approval",
                ["liaReference"] = liaReference
            });

    // --- LIA reference-based overloads (used by lawful basis service) ---

    /// <summary>
    /// Creates an error when no LIA record exists for the given reference identifier.
    /// </summary>
    /// <param name="liaReference">The LIA reference identifier that was not found.</param>
    /// <returns>An error indicating the LIA was not found.</returns>
    /// <remarks>
    /// This overload is used by lawful basis service implementations
    /// that validate LIAs by reference without a request type context.
    /// </remarks>
    public static EncinaError LIANotFound(string liaReference) =>
        EncinaErrors.Create(
            code: LIANotFoundCode,
            category: ErrorCategory.Internal,
            message: $"No Legitimate Interest Assessment (LIA) found for reference '{liaReference}'. "
                + "Legitimate interests basis (Article 6(1)(f)) requires a documented balancing test.",
            details: new Dictionary<string, object?>
            {
                ["liaReference"] = liaReference,
                [MetadataKeyBasis] = nameof(LawfulBasis.LegitimateInterests),
                [MetadataKeyStage] = MetadataStageLawfulBasis,
                ["requirement"] = "article_6_1_f_lia"
            });

    /// <summary>
    /// Creates an error when a LIA exists but has not been approved (reference-based).
    /// </summary>
    /// <param name="liaReference">The LIA reference identifier.</param>
    /// <param name="outcome">The current outcome of the LIA.</param>
    /// <returns>An error indicating the LIA is not approved.</returns>
    /// <remarks>
    /// This overload is used by lawful basis service implementations
    /// that validate LIAs by reference without a request type context.
    /// </remarks>
    public static EncinaError LIANotApproved(string liaReference, LIAOutcome outcome) =>
        EncinaErrors.Create(
            code: LIANotApprovedCode,
            category: ErrorCategory.Internal, // #3420 owns (#3734 D25): FailedPrecondition when the #3420 slice lands
            message: $"Legitimate Interest Assessment '{liaReference}' has not been approved (current outcome: {outcome}). "
                + "Processing cannot proceed until the LIA is reviewed and approved.",
            details: new Dictionary<string, object?>
            {
                ["liaReference"] = liaReference,
                ["outcome"] = outcome.ToString(),
                [MetadataKeyBasis] = nameof(LawfulBasis.LegitimateInterests),
                [MetadataKeyStage] = MetadataStageLawfulBasis,
                ["requirement"] = "article_6_1_f_lia_approval"
            });

    // --- Store errors (persistence layer) ---

    /// <summary>
    /// Creates an error when a lawful basis store operation fails.
    /// </summary>
    /// <param name="operation">The store operation that failed (e.g., "Register", "GetAll").</param>
    /// <param name="message">The error message describing the failure.</param>
    /// <returns>An error indicating a lawful basis store failure.</returns>
    public static EncinaError LawfulBasisStoreError(string operation, string message) =>
        EncinaErrors.Create(
            code: LawfulBasisStoreErrorCode,
            category: ErrorCategory.Internal,
            message: $"Lawful basis store operation '{operation}' failed: {message}",
            details: new Dictionary<string, object?>
            {
                ["operation"] = operation,
                [MetadataKeyStage] = MetadataStageLawfulBasis
            });

    /// <summary>
    /// Creates an error when a LIA store operation fails.
    /// </summary>
    /// <param name="operation">The store operation that failed (e.g., "Store", "GetByReference").</param>
    /// <param name="message">The error message describing the failure.</param>
    /// <returns>An error indicating a LIA store failure.</returns>
    public static EncinaError LIAStoreError(string operation, string message) =>
        EncinaErrors.Create(
            code: LIAStoreErrorCode,
            category: ErrorCategory.Internal,
            message: $"LIA store operation '{operation}' failed: {message}",
            details: new Dictionary<string, object?>
            {
                ["operation"] = operation,
                [MetadataKeyStage] = MetadataStageLawfulBasis
            });

    /// <summary>
    /// Creates an error when the consent status provider is not registered but consent basis is declared.
    /// </summary>
    /// <param name="requestType">The request type declaring consent-based processing.</param>
    /// <returns>An error indicating the consent provider is missing.</returns>
    public static EncinaError ConsentProviderNotRegistered(Type requestType) =>
        EncinaErrors.Create(
            code: ConsentProviderNotRegisteredCode,
            category: ErrorCategory.Internal,
            message: $"Consent-based processing is declared for '{requestType.Name}' but no IConsentStatusProvider is registered. "
                + "Register the Encina.Compliance.Consent package or implement IConsentStatusProvider to validate consent status.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRequestType] = requestType.FullName,
                [MetadataKeyBasis] = nameof(LawfulBasis.Consent),
                [MetadataKeyStage] = MetadataStageLawfulBasis,
                ["requirement"] = "consent_provider_registration"
            });

    // --- Processing Activity store errors (Article 30 persistence) ---

    /// <summary>
    /// Creates an error when a processing activity store operation fails.
    /// </summary>
    /// <param name="operation">The store operation that failed (e.g., "Register", "GetAll").</param>
    /// <param name="exception">
    /// The exception that caused the failure. It is attached to the error and its type name appears in the
    /// message; its message text never does, because it can carry personal data.
    /// </param>
    /// <returns>An error indicating a processing activity store failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> or <paramref name="exception"/> is <c>null</c>.</exception>
    public static EncinaError ProcessingActivityStoreError(string operation, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(exception);

        return EncinaErrors.Create(
            code: ProcessingActivityStoreErrorCode,
            category: ErrorCategory.Internal,
            message: $"Processing activity store operation '{operation}' failed ({ActivityStatusDescriptions.ForException(exception)}).",
            exception: exception,
            details: new Dictionary<string, object?>
            {
                ["operation"] = operation,
                [MetadataKeyStage] = MetadataStageGDPR
            });
    }

    /// <summary>
    /// Creates an error when a duplicate processing activity is detected during registration.
    /// </summary>
    /// <param name="requestTypeName">The request type name that already has a registered activity.</param>
    /// <returns>An error indicating a duplicate processing activity.</returns>
    public static EncinaError ProcessingActivityDuplicate(string requestTypeName) =>
        EncinaErrors.Create(
            code: ProcessingActivityDuplicateCode,
            category: ErrorCategory.Internal, // pending decision (#3734 D39: narrow the EF catch to the unique-constraint case, then AlreadyExists; see #4723)
            message: $"A processing activity is already registered for request type '{requestTypeName}'.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRequestType] = requestTypeName,
                [MetadataKeyStage] = MetadataStageGDPR,
                ["requirement"] = "article_30_ropa"
            });

    /// <summary>
    /// Creates an error when a processing activity is not found for update.
    /// </summary>
    /// <param name="requestTypeName">The request type name that was not found.</param>
    /// <returns>An error indicating the processing activity was not found.</returns>
    public static EncinaError ProcessingActivityNotFound(string requestTypeName) =>
        EncinaErrors.Create(
            code: ProcessingActivityNotFoundCode,
            category: ErrorCategory.NotFound,
            message: $"No processing activity found for request type '{requestTypeName}'. Cannot update a non-existent record.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyRequestType] = requestTypeName,
                [MetadataKeyStage] = MetadataStageGDPR,
                ["requirement"] = "article_30_ropa"
            });
}
