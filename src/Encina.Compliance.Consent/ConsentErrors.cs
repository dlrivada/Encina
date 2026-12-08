namespace Encina.Compliance.Consent;

/// <summary>
/// Factory methods for consent compliance-related <see cref="EncinaError"/> instances.
/// </summary>
/// <remarks>
/// Error codes follow the convention <c>consent.{category}</c>.
/// All errors include structured metadata for observability.
/// </remarks>
public static class ConsentErrors
{
    // Note: neither error metadata nor the human-readable Message ever carries the data subject's
    // own identifier (personal data) — only the purpose, consent id, version and requirement/code
    // are recorded (#1314, #1350). Message text uses a non-identifying description ("the specified
    // data subject") because Message reaches logs, ProblemDetails.Detail and other general-purpose
    // sinks that must never print a direct identifier of a person (see EncinaError.Message rule in
    // CLAUDE.md).
    private const string SubjectDescription = "the specified data subject";
    private const string MetadataKeyPurpose = "purpose";
    private const string MetadataKeyStage = "stage";
    private const string MetadataStageConsent = "consent_compliance";

    /// <summary>Error code when consent is missing for a required processing purpose.</summary>
    public const string MissingConsentCode = "consent.missing";

    /// <summary>Error code when consent has expired.</summary>
    public const string ConsentExpiredCode = "consent.expired";

    /// <summary>Error code when consent has been withdrawn.</summary>
    public const string ConsentWithdrawnCode = "consent.withdrawn";

    /// <summary>Error code when consent requires reconsent due to version changes.</summary>
    public const string RequiresReconsentCode = "consent.requires_reconsent";

    /// <summary>Error code when the consent version does not match the current version.</summary>
    public const string VersionMismatchCode = "consent.version_mismatch";

    /// <summary>Error code when a consent aggregate is not found.</summary>
    public const string ConsentNotFoundCode = "consent.not_found";

    /// <summary>Error code for invalid consent aggregate state transitions.</summary>
    public const string InvalidStateTransitionCode = "consent.invalid_state_transition";

    /// <summary>Error code when a consent service operation fails.</summary>
    public const string ServiceErrorCode = "consent.service_error";

    /// <summary>Error code when consent event history is not available.</summary>
    public const string EventHistoryUnavailableCode = "consent.event_history_unavailable";

    /// <summary>Error code when a consent query is refused for lack of an ambient tenant.</summary>
    public const string TenantRequiredCode = "consent.tenant_required";

    /// <summary>
    /// Error code when a grant on a consent that requires reconsent carries a consent version other
    /// than the current one (#3771). Category <see cref="ErrorCategory.InvalidRequest"/> (ADR-062).
    /// </summary>
    public const string ReconsentRequiredCode = "consent.reconsent_required";

    /// <summary>
    /// Error code when a grant's act timestamp is further in the future than the allowed clock
    /// drift (#3771). Category <see cref="ErrorCategory.InvalidRequest"/> (ADR-062).
    /// </summary>
    public const string ActInFutureCode = "consent.act_in_future";

    /// <summary>
    /// Error code when a consent change was saved but a cached read model of that consent could not
    /// be invalidated (#4953). Category <see cref="ErrorCategory.Internal"/>.
    /// </summary>
    public const string CacheInvalidationFailedCode = "consent.cache_invalidation_failed";

    /// <summary>
    /// Creates the error returned when a consent change was saved but at least one cached read
    /// model of that consent could not be removed from the cache (#4953).
    /// </summary>
    /// <param name="operation">The operation that changed the consent (e.g., "WithdrawConsent").</param>
    /// <param name="consentId">The consent whose cached read models may be stale.</param>
    /// <returns>
    /// An error stating that the change is recorded and that cached reads of the consent may be
    /// stale until the cache entry expires.
    /// </returns>
    public static EncinaError CacheInvalidationFailed(string operation, Guid consentId) =>
        EncinaErrors.Create(
            code: CacheInvalidationFailedCode,
            category: ErrorCategory.Internal,
            message: $"Consent '{consentId}' was changed by '{operation}', but its cached read models "
                + "could not be invalidated; cached reads of this consent may be stale until they expire.",
            details: new Dictionary<string, object?>
            {
                ["operation"] = operation,
                ["consentId"] = consentId,
                [MetadataKeyStage] = MetadataStageConsent
            });

    /// <summary>
    /// Creates the error returned when the <c>occurredAtUtc</c> of
    /// <c>IConsentService.GrantConsentAsync</c> is later than the current time plus the allowed
    /// clock drift (#3771).
    /// </summary>
    /// <remarks>
    /// The act timestamp orders the acts on a consent; an act dated in the future would make every
    /// later act look older and lock the consent in its current state, so it is refused before any
    /// stream is touched. Neither the message nor the details carry the data subject's identifier.
    /// </remarks>
    /// <param name="purpose">The processing purpose of the consent.</param>
    /// <param name="allowedClockAhead">How far in the future an act timestamp may be.</param>
    /// <returns>An <see cref="ErrorCategory.InvalidRequest"/> error with code <see cref="ActInFutureCode"/>.</returns>
    public static EncinaError ActInFuture(string purpose, TimeSpan allowedClockAhead) =>
        EncinaErrors.Create(
            code: ActInFutureCode,
            category: ErrorCategory.InvalidRequest,
            message: $"The grant act for {SubjectDescription} and purpose '{purpose}' is dated more than "
                + $"{allowedClockAhead.TotalMinutes:0} minutes in the future. Check the client clock.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyPurpose] = purpose,
                [MetadataKeyStage] = MetadataStageConsent,
                ["allowedClockAheadSeconds"] = allowedClockAhead.TotalSeconds,
                ["requirement"] = "consent_act_ordering"
            });

    /// <summary>
    /// Creates the error returned when <c>IConsentService.GrantConsentAsync</c> targets a consent in
    /// <see cref="ConsentStatus.RequiresReconsent"/> with a consent version other than the current
    /// one (#3771).
    /// </summary>
    /// <remarks>
    /// A grant counts as the reconsent only when it carries the current version; a grant of an
    /// older version would bypass the reconsent flow that a material change of the terms requires.
    /// The caller should collect consent to the current terms and call
    /// <c>IConsentService.ProvideReconsentAsync</c> (or grant again with the current version).
    /// Neither the message nor the details carry the data subject's identifier.
    /// </remarks>
    /// <param name="purpose">The processing purpose of the consent.</param>
    /// <param name="currentVersionId">The consent version the data subject must agree to.</param>
    /// <param name="grantedVersionId">The consent version the rejected grant carried.</param>
    /// <returns>An <see cref="ErrorCategory.InvalidRequest"/> error with code <see cref="ReconsentRequiredCode"/>.</returns>
    public static EncinaError ReconsentRequired(string purpose, string currentVersionId, string grantedVersionId) =>
        EncinaErrors.Create(
            code: ReconsentRequiredCode,
            category: ErrorCategory.InvalidRequest,
            message: $"Consent for {SubjectDescription} and purpose '{purpose}' requires reconsent to version "
                + $"'{currentVersionId}'; a grant of version '{grantedVersionId}' cannot satisfy it. "
                + "Collect consent to the current version and use ProvideReconsentAsync.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyPurpose] = purpose,
                [MetadataKeyStage] = MetadataStageConsent,
                ["currentVersionId"] = currentVersionId,
                ["grantedVersionId"] = grantedVersionId,
                ["resolution"] = "ProvideReconsentAsync",
                ["requirement"] = "consent_version_reconsent"
            });

    /// <summary>
    /// Creates an error when consent is missing for a required processing purpose.
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject.</param>
    /// <param name="purpose">The processing purpose that requires consent.</param>
    /// <returns>An error indicating that consent is missing.</returns>
    public static EncinaError MissingConsent(string subjectId, string purpose) =>
        EncinaErrors.Create(
            code: MissingConsentCode,
            message: $"No consent found for {SubjectDescription} and purpose '{purpose}'. "
                + "Processing cannot proceed without valid consent (Article 6(1)(a)).",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyPurpose] = purpose,
                [MetadataKeyStage] = MetadataStageConsent,
                ["requirement"] = "article_6_1_a"
            });

    /// <summary>
    /// Creates an error when consent has expired for a processing purpose.
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject.</param>
    /// <param name="purpose">The processing purpose whose consent has expired.</param>
    /// <param name="expiredAtUtc">The timestamp when the consent expired.</param>
    /// <returns>An error indicating that consent has expired.</returns>
    public static EncinaError ConsentExpired(string subjectId, string purpose, DateTimeOffset expiredAtUtc) =>
        EncinaErrors.Create(
            code: ConsentExpiredCode,
            message: $"Consent for {SubjectDescription} and purpose '{purpose}' expired at {expiredAtUtc:O}. "
                + "Fresh consent is required before processing can resume.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyPurpose] = purpose,
                [MetadataKeyStage] = MetadataStageConsent,
                ["expiredAtUtc"] = expiredAtUtc,
                ["requirement"] = "consent_expiration"
            });

    /// <summary>
    /// Creates an error when consent has been withdrawn by the data subject.
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject.</param>
    /// <param name="purpose">The processing purpose whose consent was withdrawn.</param>
    /// <param name="withdrawnAtUtc">The timestamp when consent was withdrawn.</param>
    /// <returns>An error indicating that consent has been withdrawn.</returns>
    public static EncinaError ConsentWithdrawn(string subjectId, string purpose, DateTimeOffset withdrawnAtUtc) =>
        EncinaErrors.Create(
            code: ConsentWithdrawnCode,
            message: $"Consent for {SubjectDescription} and purpose '{purpose}' was withdrawn at {withdrawnAtUtc:O}. "
                + "Processing must cease (Article 7(3)).",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyPurpose] = purpose,
                [MetadataKeyStage] = MetadataStageConsent,
                ["withdrawnAtUtc"] = withdrawnAtUtc,
                ["requirement"] = "article_7_3"
            });

    /// <summary>
    /// Creates an error when consent needs to be renewed due to changed consent terms.
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject.</param>
    /// <param name="purpose">The processing purpose that requires reconsent.</param>
    /// <param name="currentVersionId">The current consent version identifier.</param>
    /// <param name="consentedVersionId">The version the data subject originally consented to.</param>
    /// <returns>An error indicating that reconsent is required.</returns>
    public static EncinaError RequiresReconsent(
        string subjectId,
        string purpose,
        string currentVersionId,
        string consentedVersionId) =>
        EncinaErrors.Create(
            code: RequiresReconsentCode,
            message: $"Consent for {SubjectDescription} and purpose '{purpose}' was given under version "
                + $"'{consentedVersionId}' but current version is '{currentVersionId}'. Reconsent is required.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyPurpose] = purpose,
                [MetadataKeyStage] = MetadataStageConsent,
                ["currentVersionId"] = currentVersionId,
                ["consentedVersionId"] = consentedVersionId,
                ["requirement"] = "consent_version_reconsent"
            });

    /// <summary>
    /// Creates an error when the consent version does not match the expected version.
    /// </summary>
    /// <param name="subjectId">The identifier of the data subject.</param>
    /// <param name="purpose">The processing purpose with the version mismatch.</param>
    /// <param name="expectedVersionId">The expected consent version identifier.</param>
    /// <param name="actualVersionId">The actual consent version the data subject agreed to.</param>
    /// <returns>An error indicating a consent version mismatch.</returns>
    public static EncinaError VersionMismatch(
        string subjectId,
        string purpose,
        string expectedVersionId,
        string actualVersionId) =>
        EncinaErrors.Create(
            code: VersionMismatchCode,
            category: ErrorCategory.Conflict,
            message: $"Consent version mismatch for {SubjectDescription} and purpose '{purpose}': "
                + $"expected '{expectedVersionId}', found '{actualVersionId}'.",
            details: new Dictionary<string, object?>
            {
                [MetadataKeyPurpose] = purpose,
                [MetadataKeyStage] = MetadataStageConsent,
                ["expectedVersionId"] = expectedVersionId,
                ["actualVersionId"] = actualVersionId,
                ["requirement"] = "consent_version_integrity"
            });

    // --- Service-level errors ---

    /// <summary>
    /// Creates an error when a consent aggregate is not found.
    /// </summary>
    /// <param name="consentId">The consent identifier that was not found.</param>
    /// <returns>An error indicating the consent was not found.</returns>
    public static EncinaError ConsentNotFound(Guid consentId) =>
        EncinaErrors.Create(
            code: ConsentNotFoundCode,
            category: ErrorCategory.NotFound,
            message: $"Consent '{consentId}' was not found.",
            details: new Dictionary<string, object?>
            {
                ["consentId"] = consentId.ToString(),
                [MetadataKeyStage] = MetadataStageConsent
            });

    /// <summary>
    /// Creates an error for an invalid consent aggregate state transition.
    /// </summary>
    /// <param name="from">The current state.</param>
    /// <param name="to">The attempted target state.</param>
    /// <returns>An error indicating the state transition is not valid.</returns>
    public static EncinaError InvalidStateTransition(string from, string to) =>
        EncinaErrors.Create(
            code: InvalidStateTransitionCode,
            category: ErrorCategory.Conflict,
            message: $"Invalid consent state transition from '{from}' to '{to}'.",
            details: new Dictionary<string, object?>
            {
                ["fromState"] = from,
                ["toState"] = to,
                [MetadataKeyStage] = MetadataStageConsent
            });

    /// <summary>
    /// Creates an error when a consent service operation fails.
    /// </summary>
    /// <param name="operation">The operation that failed (e.g., "GrantConsent", "WithdrawConsent").</param>
    /// <param name="exception">The exception that caused the failure.</param>
    /// <returns>An error wrapping the infrastructure failure.</returns>
    public static EncinaError ServiceError(string operation, Exception exception) =>
        EncinaErrors.Create(
            code: ServiceErrorCode,
            category: ErrorCategory.Internal,
            message: $"Consent service operation '{operation}' failed: {exception.Message}",
            exception: exception,
            details: new Dictionary<string, object?>
            {
                ["operation"] = operation,
                [MetadataKeyStage] = MetadataStageConsent
            });

    /// <summary>
    /// Creates an error when consent event history cannot be retrieved.
    /// </summary>
    /// <param name="consentId">The consent identifier.</param>
    /// <returns>An error indicating event history is not available through the current repository.</returns>
    public static EncinaError EventHistoryUnavailable(Guid consentId) =>
        EncinaErrors.Create(
            code: EventHistoryUnavailableCode,
            category: ErrorCategory.Internal,
            message: $"Event history for consent '{consentId}' is not available. "
                + "Event stream access requires Marten-specific APIs.",
            details: new Dictionary<string, object?>
            {
                ["consentId"] = consentId.ToString(),
                [MetadataKeyStage] = MetadataStageConsent
            });

    /// <summary>
    /// Creates an error when a consent query is refused because no tenant is present in the
    /// ambient request context while <c>ConsentOptions.RequireTenantContext</c> is enabled.
    /// </summary>
    /// <param name="operation">The consent query operation that was refused.</param>
    /// <returns>
    /// An error indicating the query was not run, so it can never return another tenant's
    /// consent record (SPEC-002 DEC-006). Contains no tenant or subject identifier.
    /// </returns>
    public static EncinaError TenantRequired(string operation) =>
        EncinaErrors.Create(
            code: TenantRequiredCode,
            category: ErrorCategory.Internal, // pending decision (#3733 D38): one code, two causes; split in a follow-up
            message: $"Consent query '{operation}' was refused: no tenant is present in the "
                + "ambient request context and tenant isolation is required.",
            details: new Dictionary<string, object?>
            {
                ["operation"] = operation,
                [MetadataKeyStage] = MetadataStageConsent
            });
}
