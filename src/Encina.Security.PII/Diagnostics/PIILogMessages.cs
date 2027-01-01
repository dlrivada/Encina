using Microsoft.Extensions.Logging;

namespace Encina.Security.PII.Diagnostics;

/// <summary>
/// High-performance structured log messages for PII masking using
/// <see cref="LoggerMessageAttribute"/>-generated methods.
/// </summary>
/// <remarks>
/// Uses compile-time source generation for zero-allocation logging when the
/// log level is not enabled. Each method corresponds to a specific masking event.
/// EventIds are in the 50650–50699 range reserved for PII diagnostics (moved from 8010–8029 in #4007 SC-1)
/// (see <c>EventIdRanges.SecurityPII</c>).
/// </remarks>
internal static partial class PIILogMessages
{
    [LoggerMessage(
        EventId = 50650,
        Level = LogLevel.Debug,
        Message = "Starting PII masking for {EntityType} ({PropertyCount} properties)")]
    internal static partial void PIIMaskingStarted(
        ILogger logger, string entityType, int propertyCount);

    [LoggerMessage(
        EventId = 50651,
        Level = LogLevel.Debug,
        Message = "PII masking completed for {EntityType} ({MaskedCount} masked) in {ElapsedMs:F2}ms")]
    internal static partial void PIIMaskingCompleted(
        ILogger logger, string entityType, int maskedCount, double elapsedMs);

    [LoggerMessage(
        EventId = 50652,
        Level = LogLevel.Warning,
        Message = "PII masking failed for {EntityType}")]
    internal static partial void PIIMaskingFailed(
        ILogger logger, string entityType, Exception exception);

    [LoggerMessage(
        EventId = 50653,
        Level = LogLevel.Trace,
        Message = "Strategy applied for property '{PropertyName}' (PIIType={PIIType}, Strategy={Strategy})")]
    internal static partial void StrategyApplied(
        ILogger logger, string propertyName, string piiType, string strategy);

    [LoggerMessage(
        EventId = 50654,
        Level = LogLevel.Warning,
        Message = "No masking strategy found for PIIType={PIIType}")]
    internal static partial void StrategyNotFound(
        ILogger logger, string piiType);

    [LoggerMessage(
        EventId = 50655,
        Level = LogLevel.Error,
        Message = "Serialization failed during PII masking for {EntityType}")]
    internal static partial void SerializationFailed(
        ILogger logger, Exception exception, string entityType);

    [LoggerMessage(
        EventId = 50656,
        Level = LogLevel.Debug,
        Message = "PII pipeline masking applied to response type {ResponseType}")]
    internal static partial void PipelineMaskingApplied(
        ILogger logger, string responseType);

    [LoggerMessage(
        EventId = 50657,
        Level = LogLevel.Debug,
        Message = "PII pipeline masking skipped for {ResponseType}: {Reason}")]
    internal static partial void PipelineMaskingSkipped(
        ILogger logger, string responseType, string reason);

    [LoggerMessage(
        EventId = 50658,
        Level = LogLevel.Warning,
        Message = "PII pipeline masking failed for response type {ResponseType}")]
    internal static partial void PipelineMaskingFailed(
        ILogger logger, Exception exception, string responseType);

    [LoggerMessage(
        EventId = 50659,
        Level = LogLevel.Warning,
        Message = "PII Hash mode is allowed without a key (AllowUnkeyedHash): hashes are unkeyed SHA-256 and low-entropy values such as SSNs or phone numbers can be reversed by a dictionary attack")]
    internal static partial void UnkeyedHashAllowed(ILogger logger);

    [LoggerMessage(
        EventId = 50660,
        Level = LogLevel.Error,
        Message = "PII Hash mode requested for PIIType={PIIType} but there is no usable HashKey (missing or blank) and AllowUnkeyedHash does not apply; the value was redacted instead")]
    internal static partial void HashWithoutKeyRedacted(ILogger logger, string piiType);

    [LoggerMessage(
        EventId = 50661,
        Level = LogLevel.Warning,
        Message = "PII regex masking failed (invalid pattern, invalid timeout or match timeout; pattern length {PatternLength}); the whole value was masked instead")]
    internal static partial void PatternMaskingFailed(ILogger logger, Exception exception, int patternLength);

    [LoggerMessage(
        EventId = 50662,
        Level = LogLevel.Warning,
        Message = "PII masking for audit failed for {TypeName}; no unmasked payload is returned")]
    internal static partial void AuditMaskingFailed(ILogger logger, Exception exception, string typeName);

    [LoggerMessage(
        EventId = 50663,
        Level = LogLevel.Warning,
        Message = "PII masking for logs failed for {TypeName}; no unmasked object is returned")]
    internal static partial void LogMaskingFailed(ILogger logger, Exception exception, string typeName);

    [LoggerMessage(
        EventId = 50664,
        Level = LogLevel.Warning,
        Message = "PIIOptions.MaskInLogs is disabled: PII-decorated values are written to logs unmasked")]
    internal static partial void MaskInLogsDisabled(ILogger logger);
}
