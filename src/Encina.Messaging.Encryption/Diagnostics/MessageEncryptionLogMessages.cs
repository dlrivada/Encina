using Encina;
using Microsoft.Extensions.Logging;

namespace Encina.Messaging.Encryption.Diagnostics;

/// <summary>
/// High-performance structured log messages for the Message Encryption module.
/// </summary>
/// <remarks>
/// <para>
/// Uses the <c>[LoggerMessage]</c> source generator for zero-allocation logging in hot paths.
/// Event IDs are allocated in the 11200-11249 range reserved for message encryption
/// (see <c>EventIdRanges.MessagingEncryption</c>). Sub-packages share this range:
/// Azure Key Vault (11225-11231), AWS KMS (11232-11238), Data Protection (11240-11243).
/// </para>
/// <para>
/// Allocation blocks:
/// <list type="table">
/// <item><term>11200-11209</term><description>Serialize / encrypt operations</description></item>
/// <item><term>11210-11215</term><description>Deserialize / decrypt operations</description></item>
/// <item><term>11216-11218</term><description>Key resolution and rotation</description></item>
/// <item><term>11219-11222</term><description>Health check</description></item>
/// <item><term>11223-11224</term><description>Configuration and lifecycle</description></item>
/// <item><term>11225-11243</term><description>KMS provider satellites</description></item>
/// </list>
/// </para>
/// </remarks>
internal static partial class MessageEncryptionLogMessages
{
    // ========================================================================
    // Serialize / encrypt operations (11200-11205)
    // ========================================================================

    /// <summary>Message payload encrypted successfully.</summary>
    [LoggerMessage(
        EventId = 11200,
        Level = LogLevel.Debug,
        Message = "Message payload encrypted. MessageType={MessageType}, KeyId={KeyId}")]
    internal static partial void MessageEncrypted(this ILogger logger, string messageType, string keyId);

    /// <summary>Message encryption failed.</summary>
    /// <remarks>
    /// The <c>errorCode</c> parameter carries <see cref="EncinaErrorExtensions.GetCode"/>, never
    /// <c>EncinaError.Message</c> (#1489, following #1454).
    /// </remarks>
    [LoggerMessage(
        EventId = 11201,
        Level = LogLevel.Error,
        Message = "Message encryption failed. MessageType={MessageType}, ErrorCode={ErrorCode}")]
    internal static partial void EncryptionFailed(this ILogger logger, string messageType, string errorCode);

    /// <summary>Encryption skipped because it is globally disabled.</summary>
    [LoggerMessage(
        EventId = 11202,
        Level = LogLevel.Trace,
        Message = "Encryption skipped (disabled). MessageType={MessageType}")]
    internal static partial void EncryptionSkippedDisabled(this ILogger logger, string messageType);

    /// <summary>Encryption skipped because the message type does not require it.</summary>
    [LoggerMessage(
        EventId = 11203,
        Level = LogLevel.Trace,
        Message = "Encryption skipped (not required). MessageType={MessageType}")]
    internal static partial void EncryptionSkippedNotRequired(this ILogger logger, string messageType);

    /// <summary>Encryption started for a message type.</summary>
    [LoggerMessage(
        EventId = 11204,
        Level = LogLevel.Debug,
        Message = "Encryption started. MessageType={MessageType}, PayloadSize={PayloadSize}")]
    internal static partial void EncryptionStarted(this ILogger logger, string messageType, int payloadSize);

    /// <summary>Encryption completed with timing information.</summary>
    [LoggerMessage(
        EventId = 11205,
        Level = LogLevel.Debug,
        Message = "Encryption completed. MessageType={MessageType}, KeyId={KeyId}, DurationMs={DurationMs}")]
    internal static partial void EncryptionCompleted(this ILogger logger, string messageType, string keyId, double durationMs);

    // ========================================================================
    // Deserialize / decrypt operations (11210-11215)
    // ========================================================================

    /// <summary>Message payload decrypted successfully.</summary>
    [LoggerMessage(
        EventId = 11210,
        Level = LogLevel.Debug,
        Message = "Message payload decrypted. KeyId={KeyId}")]
    internal static partial void MessageDecrypted(this ILogger logger, string keyId);

    /// <summary>Message decryption failed.</summary>
    /// <remarks>
    /// The <c>errorCode</c> parameter carries <see cref="EncinaErrorExtensions.GetCode"/>, never
    /// <c>EncinaError.Message</c> (#1489, following #1454).
    /// </remarks>
    [LoggerMessage(
        EventId = 11211,
        Level = LogLevel.Error,
        Message = "Message decryption failed. KeyId={KeyId}, ErrorCode={ErrorCode}")]
    internal static partial void DecryptionFailed(this ILogger logger, string keyId, string errorCode);

    /// <summary>Decryption audit event logged for compliance.</summary>
    [LoggerMessage(
        EventId = 11212,
        Level = LogLevel.Information,
        Message = "Decryption audit. KeyId={KeyId}, MessageType={MessageType}")]
    internal static partial void DecryptionAudit(this ILogger logger, string keyId, string messageType);

    /// <summary>Decryption started for an encrypted payload.</summary>
    [LoggerMessage(
        EventId = 11213,
        Level = LogLevel.Debug,
        Message = "Decryption started. KeyId={KeyId}, Algorithm={Algorithm}")]
    internal static partial void DecryptionStarted(this ILogger logger, string keyId, string algorithm);

    /// <summary>Decryption completed with timing information.</summary>
    [LoggerMessage(
        EventId = 11214,
        Level = LogLevel.Debug,
        Message = "Decryption completed. KeyId={KeyId}, DurationMs={DurationMs}")]
    internal static partial void DecryptionCompleted(this ILogger logger, string keyId, double durationMs);

    /// <summary>Content is not encrypted; passing through to inner serializer.</summary>
    [LoggerMessage(
        EventId = 11215,
        Level = LogLevel.Trace,
        Message = "Content not encrypted, passing through")]
    internal static partial void ContentPassthrough(this ILogger logger);

    // ========================================================================
    // Key resolution and rotation (11216-11218)
    // ========================================================================

    /// <summary>Current key ID resolved from key provider.</summary>
    [LoggerMessage(
        EventId = 11216,
        Level = LogLevel.Debug,
        Message = "Key resolved. KeyId={KeyId}")]
    internal static partial void KeyResolved(this ILogger logger, string keyId);

    /// <summary>Tenant-specific key resolved.</summary>
    [LoggerMessage(
        EventId = 11218,
        Level = LogLevel.Debug,
        Message = "Tenant key resolved. TenantId={TenantId}, KeyId={KeyId}")]
    internal static partial void TenantKeyResolved(this ILogger logger, string tenantId, string keyId);

    // ========================================================================
    // Health check (11219-11222)
    // ========================================================================

    /// <summary>Health check roundtrip probe started.</summary>
    [LoggerMessage(
        EventId = 11219,
        Level = LogLevel.Debug,
        Message = "Message encryption health check started")]
    internal static partial void HealthCheckStarted(this ILogger logger);

    /// <summary>Health check completed successfully.</summary>
    [LoggerMessage(
        EventId = 11220,
        Level = LogLevel.Debug,
        Message = "Message encryption health check passed. KeyId={KeyId}, Algorithm={Algorithm}")]
    internal static partial void HealthCheckPassed(this ILogger logger, string keyId, string algorithm);

    /// <summary>Health check failed.</summary>
    /// <remarks>
    /// The <c>reason</c> parameter is a fixed, non-identifying phrase or an
    /// <see cref="EncinaErrorExtensions.GetCode"/> value, never <c>EncinaError.Message</c>
    /// (#1489, following #1454).
    /// </remarks>
    [LoggerMessage(
        EventId = 11221,
        Level = LogLevel.Warning,
        Message = "Message encryption health check failed. Reason={Reason}")]
    internal static partial void HealthCheckFailed(this ILogger logger, string reason);

    /// <summary>Health check failed with an exception.</summary>
    [LoggerMessage(
        EventId = 11222,
        Level = LogLevel.Error,
        Message = "Message encryption health check exception")]
    internal static partial void HealthCheckException(this ILogger logger, Exception exception);

    // ========================================================================
    // Configuration and lifecycle (11223-11224)
    // ========================================================================

    /// <summary>Message encryption services registered.</summary>
    [LoggerMessage(
        EventId = 11223,
        Level = LogLevel.Information,
        Message = "Message encryption registered. Provider={ProviderType}, Tracing={TracingEnabled}, Metrics={MetricsEnabled}")]
    internal static partial void EncryptionRegistered(this ILogger logger, string providerType, bool tracingEnabled, bool metricsEnabled);

    /// <summary>Encryption provider type resolved during initialization.</summary>
    [LoggerMessage(
        EventId = 11224,
        Level = LogLevel.Debug,
        Message = "Encryption provider resolved. ProviderType={ProviderType}")]
    internal static partial void ProviderResolved(this ILogger logger, string providerType);
}
