using Microsoft.Extensions.Logging;

namespace Encina.Security.BreakTheGlass.Diagnostics;

/// <summary>
/// Structured log messages of the break-the-glass gate, expiry sweeper, purge and start-up checks.
/// </summary>
/// <remarks>
/// <para>Event IDs: 52300-52315 (see <c>EventIdRanges.SecurityBreakTheGlass</c>).</para>
/// <para>
/// Arguments are counts, error codes, the scope name and an environment name only: never a user id,
/// a subject id, a justification, an elevation payload or an <see cref="EncinaError"/> message. An
/// exception reaches a logger through <c>ForLogging()</c>.
/// </para>
/// </remarks>
internal static partial class BreakTheGlassLogMessages
{
    // ── Gate (52300) ─────────────────────────────────────────────────

    [LoggerMessage(EventId = 52300, Level = LogLevel.Warning,
        Message = "Break-the-glass elevation lookup failed ({ErrorCode}); the original denial is kept")]
    internal static partial void AccessLookupFailed(ILogger logger, string errorCode);

    // ── Expiry sweeper (52301-52305) ─────────────────────────────────

    [LoggerMessage(EventId = 52301, Level = LogLevel.Debug,
        Message = "Break-the-glass expiry sweep completed: {Recorded} expiries recorded")]
    internal static partial void ExpirySweepCompleted(ILogger logger, int recorded);

    [LoggerMessage(EventId = 52302, Level = LogLevel.Error,
        Message = "Break-the-glass expiry sweep failed ({ErrorCode}); the cycle is not marked completed and is retried")]
    internal static partial void ExpirySweepFailed(ILogger logger, string errorCode);

    [LoggerMessage(EventId = 52303, Level = LogLevel.Error,
        Message = "Break-the-glass expiry audit entry could not be written ({ErrorCode}); the expiry is retried next cycle")]
    internal static partial void ExpiryAuditFailed(ILogger logger, string errorCode);

    [LoggerMessage(EventId = 52304, Level = LogLevel.Error,
        Message = "Break-the-glass expiry sweep threw an exception; the cycle is not marked completed and is retried")]
    internal static partial void ExpirySweepThrew(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 52305, Level = LogLevel.Information,
        Message = "Break-the-glass expiry recorded for an elevation of scope {Scope}")]
    internal static partial void ExpiryRecorded(ILogger logger, string scope);

    // ── Purge (52306-52308) ──────────────────────────────────────────

    [LoggerMessage(EventId = 52306, Level = LogLevel.Information,
        Message = "Break-the-glass purge deleted {Count} reviewed elevations older than {RetentionDays} days")]
    internal static partial void PurgeCompleted(ILogger logger, int count, int retentionDays);

    [LoggerMessage(EventId = 52307, Level = LogLevel.Error,
        Message = "Break-the-glass purge failed ({ErrorCode}); it is retried at the next interval")]
    internal static partial void PurgeFailed(ILogger logger, string errorCode);

    [LoggerMessage(EventId = 52308, Level = LogLevel.Error,
        Message = "Break-the-glass purge threw an exception; it is retried at the next interval")]
    internal static partial void PurgeThrew(ILogger logger, Exception exception);

    // ── Start-up checks (52309-52313) ────────────────────────────────

    [LoggerMessage(EventId = 52309, Level = LogLevel.Warning,
        Message = "The in-memory break-the-glass store is in use in environment {Environment}: elevations are lost on restart and are not shared between hosts")]
    internal static partial void InMemoryStoreInUse(ILogger logger, string environment);

    [LoggerMessage(EventId = 52310, Level = LogLevel.Warning,
        Message = "The in-memory operation audit store is in use: break-the-glass evidence is lost on restart")]
    internal static partial void InMemoryAuditStoreInUse(ILogger logger);

    [LoggerMessage(EventId = 52311, Level = LogLevel.Critical,
        Message = "Break-the-glass is enabled but no IOperationAuditStore is registered: the evidence of every emergency access needs one")]
    internal static partial void AuditStoreMissing(ILogger logger);

    [LoggerMessage(EventId = 52312, Level = LogLevel.Warning,
        Message = "BreakTheGlassOptions.RequireTenant is false although tenancy is registered; AllowMissingTenantRequirement is set, so elevations may be opened without a tenant")]
    internal static partial void TenantRequirementOptedOut(ILogger logger);

    [LoggerMessage(EventId = 52313, Level = LogLevel.Critical,
        Message = "Break-the-glass start-up validation failed with {FailureCount} problems")]
    internal static partial void StartupValidationFailed(ILogger logger, int failureCount);

    // ── Purge disabled (52314) ───────────────────────────────────────

    [LoggerMessage(EventId = 52314, Level = LogLevel.Information,
        Message = "Break-the-glass purge is disabled (EnableAutoPurge = false); reviewed elevations are kept until it is enabled")]
    internal static partial void PurgeDisabled(ILogger logger);

    // ── Access without a tenant (52315) ──────────────────────────────

    [LoggerMessage(EventId = 52315, Level = LogLevel.Warning,
        Message = "Break-the-glass access denied: a tenant is required and the request carries none")]
    internal static partial void AccessTenantMissing(ILogger logger);
}
