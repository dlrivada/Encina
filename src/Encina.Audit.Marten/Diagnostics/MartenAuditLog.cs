using System.Diagnostics.CodeAnalysis;

using Microsoft.Extensions.Logging;

namespace Encina.Audit.Marten.Diagnostics;

/// <summary>
/// High-performance structured log messages for Marten event-sourced audit operations
/// using LoggerMessage source generators.
/// </summary>
/// <remarks>
/// <para>
/// Event IDs are allocated in the 11300-11349 range reserved for Marten audit
/// (see <c>EventIdRanges.AuditMarten</c>).
/// </para>
/// <para>
/// Allocation blocks:
/// <list type="table">
/// <item><term>11300-11309</term><description>Record operations (append encrypted events)</description></item>
/// <item><term>11310-11319</term><description>Query operations (read from projections)</description></item>
/// <item><term>11320-11329</term><description>Crypto-shredding / purge operations</description></item>
/// <item><term>11330-11339</term><description>Key management and retention service</description></item>
/// <item><term>11340-11349</term><description>Startup validation</description></item>
/// </list>
/// </para>
/// </remarks>
[ExcludeFromCodeCoverage]
internal static partial class MartenAuditLog
{
    // ========================================================================
    // Record operations (11300-11304)
    // ========================================================================

    /// <summary>Audit entry encrypted and appended to event stream.</summary>
    [LoggerMessage(
        EventId = 11300,
        Level = LogLevel.Debug,
        Message = "Audit entry {EntryId} encrypted and appended to stream {StreamId} using temporal period {Period}")]
    internal static partial void EntryRecorded(
        ILogger logger,
        Guid entryId,
        string streamId,
        string period);

    /// <summary>Read audit entry encrypted and appended to event stream.</summary>
    [LoggerMessage(
        EventId = 11301,
        Level = LogLevel.Debug,
        Message = "Read audit entry {EntryId} encrypted and appended to stream {StreamId} using temporal period {Period}")]
    internal static partial void ReadEntryRecorded(
        ILogger logger,
        Guid entryId,
        string streamId,
        string period);

    /// <summary>Failed to record audit entry.</summary>
    [LoggerMessage(
        EventId = 11302,
        Level = LogLevel.Error,
        Message = "Failed to record audit entry {EntryId}: {ErrorCode}")]
    internal static partial void RecordFailed(
        ILogger logger,
        Guid entryId,
        string errorCode,
        Exception? exception);

    /// <summary>Encryption of PII fields succeeded.</summary>
    [LoggerMessage(
        EventId = 11303,
        Level = LogLevel.Debug,
        Message = "Encrypted PII fields for audit entry {EntryId} with temporal key {KeyId}")]
    internal static partial void EncryptionSucceeded(
        ILogger logger,
        Guid entryId,
        string keyId);

    /// <summary>Encryption of PII fields failed.</summary>
    [LoggerMessage(
        EventId = 11304,
        Level = LogLevel.Error,
        Message = "Failed to encrypt PII fields for audit entry {EntryId} in period {Period}")]
    internal static partial void EncryptionFailed(
        ILogger logger,
        Guid entryId,
        string period,
        Exception exception);

    // ========================================================================
    // Query operations (11310-11313)
    // ========================================================================

    /// <summary>Audit query started.</summary>
    [LoggerMessage(
        EventId = 11310,
        Level = LogLevel.Debug,
        Message = "Marten audit query started. QueryType={QueryType}")]
    internal static partial void QueryStarted(
        ILogger logger,
        string queryType);

    /// <summary>Audit query completed successfully.</summary>
    [LoggerMessage(
        EventId = 11311,
        Level = LogLevel.Debug,
        Message = "Marten audit query completed. QueryType={QueryType}, ResultCount={ResultCount}")]
    internal static partial void QueryCompleted(
        ILogger logger,
        string queryType,
        int resultCount);

    /// <summary>Shredded entries detected in query results.</summary>
    [LoggerMessage(
        EventId = 11313,
        Level = LogLevel.Debug,
        Message = "Query returned {ShreddedCount} shredded entries out of {TotalCount} total")]
    internal static partial void ShreddedEntriesInResults(
        ILogger logger,
        int shreddedCount,
        int totalCount);

    // ========================================================================
    // Crypto-shredding / purge operations (11320-11324)
    // ========================================================================

    /// <summary>Crypto-shredding operation started.</summary>
    [LoggerMessage(
        EventId = 11320,
        Level = LogLevel.Information,
        Message = "Crypto-shredding started. Destroying temporal keys older than {CutoffUtc} with granularity {Granularity}")]
    internal static partial void CryptoShreddingStarted(
        ILogger logger,
        DateTime cutoffUtc,
        string granularity);

    /// <summary>Crypto-shredding operation completed successfully.</summary>
    [LoggerMessage(
        EventId = 11321,
        Level = LogLevel.Information,
        Message = "Crypto-shredding completed. Destroyed {DestroyedCount} temporal key periods older than {CutoffUtc}")]
    internal static partial void CryptoShreddingCompleted(
        ILogger logger,
        int destroyedCount,
        DateTime cutoffUtc);

    /// <summary>Crypto-shredding operation failed.</summary>
    [LoggerMessage(
        EventId = 11322,
        Level = LogLevel.Error,
        Message = "Crypto-shredding failed for entries older than {CutoffUtc}")]
    internal static partial void CryptoShreddingFailed(
        ILogger logger,
        DateTime cutoffUtc,
        Exception exception);

    /// <summary>No temporal key periods to shred.</summary>
    [LoggerMessage(
        EventId = 11323,
        Level = LogLevel.Debug,
        Message = "No temporal key periods to destroy older than {CutoffUtc}")]
    internal static partial void NothingToShred(
        ILogger logger,
        DateTime cutoffUtc);

    /// <summary>Temporal key period destroyed.</summary>
    [LoggerMessage(
        EventId = 11324,
        Level = LogLevel.Information,
        Message = "Destroyed temporal key for period {Period}")]
    internal static partial void PeriodKeyDestroyed(
        ILogger logger,
        string period);

    // ========================================================================
    // Key management and retention service (11330-11338)
    // ========================================================================

    /// <summary>Retention service started.</summary>
    [LoggerMessage(
        EventId = 11330,
        Level = LogLevel.Information,
        Message = "Marten audit retention service started. IntervalHours={IntervalHours}, RetentionDays={RetentionDays}")]
    internal static partial void RetentionServiceStarted(
        ILogger logger,
        int intervalHours,
        int retentionDays);

    /// <summary>Retention service stopped.</summary>
    [LoggerMessage(
        EventId = 11331,
        Level = LogLevel.Information,
        Message = "Marten audit retention service stopped")]
    internal static partial void RetentionServiceStopped(
        ILogger logger);

    /// <summary>Retention service purge cycle completed.</summary>
    [LoggerMessage(
        EventId = 11332,
        Level = LogLevel.Debug,
        Message = "Retention purge cycle completed. DestroyedPeriods={DestroyedPeriods}")]
    internal static partial void RetentionCycleCompleted(
        ILogger logger,
        int destroyedPeriods);

    /// <summary>Retention service purge cycle failed.</summary>
    [LoggerMessage(
        EventId = 11333,
        Level = LogLevel.Error,
        Message = "Retention purge cycle failed")]
    internal static partial void RetentionCycleFailed(
        ILogger logger,
        Exception exception);

    /// <summary>Temporal key created for a new period.</summary>
    [LoggerMessage(
        EventId = 11334,
        Level = LogLevel.Debug,
        Message = "Temporal key created for period {Period} (KeyId={KeyId})")]
    internal static partial void TemporalKeyCreated(
        ILogger logger,
        string period,
        string keyId);

    /// <summary>Temporal key retrieved for decryption.</summary>
    [LoggerMessage(
        EventId = 11335,
        Level = LogLevel.Trace,
        Message = "Temporal key retrieved for period {Period} (Version={Version})")]
    internal static partial void TemporalKeyRetrieved(
        ILogger logger,
        string period,
        int version);

    /// <summary>Temporal key not found (period may have been shredded).</summary>
    [LoggerMessage(
        EventId = 11336,
        Level = LogLevel.Debug,
        Message = "Temporal key not found for period {Period} — may have been crypto-shredded")]
    internal static partial void TemporalKeyNotFound(
        ILogger logger,
        string period);

    /// <summary>Retention service purge cycle failed because the purge returned an error.</summary>
    [LoggerMessage(
        EventId = 11337,
        Level = LogLevel.Error,
        Message = "Retention purge cycle failed: the purge returned {ErrorCode}")]
    internal static partial void RetentionPurgeReturnedError(
        ILogger logger,
        string errorCode);

    /// <summary>
    /// A purge skipped a period that still has key documents, because its destroyed marker does not authorise
    /// deleting them.
    /// </summary>
    /// <remarks>Event ID 11338, in <c>EventIdRanges.AuditMarten</c> (11300-11349).</remarks>
    [LoggerMessage(
        EventId = 11338,
        Level = LogLevel.Warning,
        Message = "Skipped temporal keys of period {Period}: its destroyed marker does not authorise deleting the {KeyDocumentsKept} key document(s) left in it")]
    internal static partial void TemporalKeyDeletionSkipped(
        ILogger logger,
        string period,
        int keyDocumentsKept);

    // ========================================================================
    // Startup validation (11340-11342)
    // ========================================================================

    /// <summary>The fail-closed projection error-policy check was skipped through the explicit opt-out.</summary>
    [LoggerMessage(
        EventId = 11340,
        Level = LogLevel.Warning,
        Message = "Marten audit projection error-policy check bypassed: {OptionName} is enabled and {SkippingFlagCount} projection error flag(s) skip failing events; an audit event that fails to project can be lost from the read model without a stop")]
    internal static partial void ProjectionErrorPolicyCheckSkipped(
        ILogger logger,
        string optionName,
        int skippingFlagCount);

    /// <summary>The audit projections cannot start because Marten's projection error flags skip failing events.</summary>
    [LoggerMessage(
        EventId = 11341,
        Level = LogLevel.Error,
        Message = "Marten audit projections cannot start: {SkippingFlagCount} projection error flag(s) skip failing events and AllowSkippedProjectionErrors is not enabled")]
    internal static partial void ProjectionErrorPolicyViolated(
        ILogger logger,
        int skippingFlagCount);

    /// <summary>The audit projections cannot start because the store's projection error flags cannot be read.</summary>
    [LoggerMessage(
        EventId = 11342,
        Level = LogLevel.Error,
        Message = "Marten audit projections cannot start: the store's projection error flags cannot be read, so the fail-closed check cannot run")]
    internal static partial void ProjectionErrorPolicyUnverifiable(
        ILogger logger);
}
