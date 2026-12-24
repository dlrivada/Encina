namespace Encina.Security.Encryption;

/// <summary>
/// Configuration options for the Encina field-level encryption pipeline.
/// </summary>
/// <remarks>
/// <para>
/// These options control the behavior of <see cref="EncryptionPipelineBehavior{TRequest, TResponse}"/>
/// and the <c>EncryptionOrchestrator</c>.
/// Register via <c>AddEncinaEncryption(options => { ... })</c>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// services.AddEncinaEncryption(options =>
/// {
///     options.DefaultAlgorithm = EncryptionAlgorithm.Aes256Gcm;
///     options.FailOnDecryptionError = true;
///     options.AddHealthCheck = true;
/// });
/// </code>
/// </example>
public sealed class EncryptionOptions
{
    /// <summary>
    /// Gets or sets the default encryption algorithm to use.
    /// </summary>
    /// <remarks>
    /// Override only when a specific algorithm is required by compliance policies.
    /// Default is <see cref="EncryptionAlgorithm.Aes256Gcm"/>.
    /// </remarks>
    public EncryptionAlgorithm DefaultAlgorithm { get; set; } = EncryptionAlgorithm.Aes256Gcm;

    /// <summary>
    /// Gets or sets whether decryption failures should cause the pipeline to fail.
    /// </summary>
    /// <remarks>
    /// <para>
    /// When <c>true</c> (default), decryption failures propagate as <see cref="EncinaError"/>
    /// through the pipeline, preventing the operation from completing.
    /// </para>
    /// <para>
    /// When <c>false</c>, failures are logged but the property value is left unchanged,
    /// allowing the operation to continue. Use with caution — this may result in encrypted
    /// values being passed to handlers that expect plaintext.
    /// </para>
    /// </remarks>
    public bool FailOnDecryptionError { get; set; } = true;

    /// <summary>
    /// Gets or sets whether encryption and decryption require a tenant, so a multi-tenant
    /// application can never encrypt or decrypt without tenant isolation.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The default is <c>null</c> (auto-detect, fail closed in a multi-tenant application, SPEC-002
    /// DEC-006): when multi-tenancy is enabled (the <see cref="MultiTenancyMarker"/> is registered, for example
    /// by <c>AddEncinaTenancy</c>), a missing, empty or blank <see cref="EncryptionContext.TenantId"/> fails closed with
    /// <see cref="EncryptionErrors.TenantRequiredCode"/>, on encryption and on decryption, before any key is read;
    /// when tenancy is not registered, a value without a tenant is allowed (the behavior a single-tenant
    /// application expects).
    /// </para>
    /// <para>
    /// Set explicitly to override: <c>true</c> always requires a tenant; <c>false</c> is an explicit
    /// opt-out that allows a value without a tenant even in a multi-tenant application, and the encryptor
    /// logs it once, when the encryptor is first created, so it is never silent. Whatever the flag, the key of every value is
    /// derived per tenant and purpose; the flag only decides whether a value without a tenant is allowed.
    /// </para>
    /// <para>
    /// A property marked <c>[Encrypt(FailOnError = false)]</c> is an explicit opt-out too: when its
    /// encryption fails (including <see cref="EncryptionErrors.TenantRequiredCode"/>), the value stays in
    /// plaintext and only a warning is logged. Keep <c>FailOnError</c> at its default <c>true</c> for sensitive fields.
    /// </para>
    /// <para>
    /// Message payloads of <c>Encina.Messaging.Encryption</c> carry no tenant until the message pipeline supplies
    /// one (#1164): they are encrypted without a tenant even when a tenant is required, through their own
    /// exception, which the encryptor logs as a warning (once). The health checks probe with a fixed probe tenant.
    /// </para>
    /// </remarks>
    public bool? RequireTenant { get; set; }

    /// <summary>
    /// Gets or sets whether to register the encryption health check.
    /// </summary>
    /// <remarks>
    /// When <c>true</c>, a health check is registered that verifies encryption services
    /// are resolvable and operational (e.g., key provider returns a valid current key).
    /// Default is <c>false</c>.
    /// </remarks>
    public bool AddHealthCheck { get; set; }

    /// <summary>
    /// Gets or sets whether to enable OpenTelemetry tracing for encryption operations.
    /// </summary>
    /// <remarks>
    /// When <c>true</c>, encryption and decryption operations emit OpenTelemetry activities
    /// via the <c>Encina.Security.Encryption</c> ActivitySource.
    /// Default is <c>false</c>.
    /// </remarks>
    public bool EnableTracing { get; set; }

    /// <summary>
    /// Gets or sets whether to enable OpenTelemetry metrics for encryption operations.
    /// </summary>
    /// <remarks>
    /// When <c>true</c>, encryption and decryption operations emit counters and histograms
    /// via the <c>Encina.Security.Encryption</c> Meter.
    /// Default is <c>false</c>.
    /// </remarks>
    public bool EnableMetrics { get; set; }
}
