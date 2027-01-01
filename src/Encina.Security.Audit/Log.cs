using Microsoft.Extensions.Logging;

namespace Encina.Security.Audit;

/// <summary>
/// High-performance logging methods using LoggerMessage source generators.
/// </summary>
internal static partial class Log
{
    // OperationAuditRetentionService: EventIds 50202-50210 (the audit pipeline behavior uses 50200-50201)
    [LoggerMessage(EventId = 50202, Level = LogLevel.Information, Message = "Audit retention service started. Purge interval: {IntervalHours} hours, Retention: {RetentionDays} days")]
    public static partial void OperationAuditRetentionServiceStarted(ILogger logger, int intervalHours, int retentionDays);

    [LoggerMessage(EventId = 50203, Level = LogLevel.Information, Message = "Audit retention service stopped")]
    public static partial void OperationAuditRetentionServiceStopped(ILogger logger);

    [LoggerMessage(EventId = 50204, Level = LogLevel.Debug, Message = "Audit retention service is disabled (EnableAutoPurge = false)")]
    public static partial void OperationAuditRetentionServiceDisabled(ILogger logger);

    [LoggerMessage(EventId = 50205, Level = LogLevel.Debug, Message = "Starting audit purge for entries older than {CutoffDate:u}")]
    public static partial void AuditRetentionPurgeStarted(ILogger logger, DateTime cutoffDate);

    [LoggerMessage(EventId = 50206, Level = LogLevel.Information, Message = "Purged {Count} audit entries older than {CutoffDate:u}")]
    public static partial void AuditRetentionPurgeCompleted(ILogger logger, int count, DateTime cutoffDate);

    [LoggerMessage(EventId = 50207, Level = LogLevel.Debug, Message = "No audit entries to purge")]
    public static partial void AuditRetentionNothingToPurge(ILogger logger);

    [LoggerMessage(EventId = 50208, Level = LogLevel.Warning, Message = "Audit purge failed: {ErrorCode}")]
    public static partial void AuditRetentionPurgeFailed(ILogger logger, string errorCode);

    [LoggerMessage(EventId = 50209, Level = LogLevel.Warning, Message = "Audit purge was cancelled")]
    public static partial void AuditRetentionPurgeCancelled(ILogger logger);

    [LoggerMessage(EventId = 50210, Level = LogLevel.Error, Message = "Unexpected error during audit purge")]
    public static partial void AuditRetentionPurgeError(ILogger logger, Exception exception);

    // OperationAuditMaskingStartupValidator: EventId 50211
    [LoggerMessage(EventId = 50211, Level = LogLevel.Warning, Message = "The audit module runs without a PII masker (OperationAuditOptions.AllowUnmaskedPayloads = true): request payloads and payload hashes are built from unmasked data")]
    public static partial void AuditRunsWithoutPiiMasker(ILogger logger);

    // Read audit log messages have been migrated to Encina.Security.Audit.Diagnostics.ReadAuditLog
    // with proper EventId range 50100-50199 (consistent with Encina EventId allocation).
}
