using Microsoft.Extensions.Logging;

namespace Encina.Security.Secrets;

/// <summary>
/// High-performance logging methods using LoggerMessage source generators.
/// </summary>
internal static partial class Log
{
    // Secret operations: EventIds 50300-50303
    [LoggerMessage(EventId = 50300, Level = LogLevel.Debug, Message = "Secret '{SecretName}' retrieved from {ProviderName} provider")]
    public static partial void SecretRetrieved(ILogger logger, string secretName, string providerName);

    [LoggerMessage(EventId = 50301, Level = LogLevel.Debug, Message = "Secret '{SecretName}' not found in {ProviderName} provider")]
    public static partial void SecretNotFound(ILogger logger, string secretName, string providerName);

    [LoggerMessage(EventId = 50302, Level = LogLevel.Warning, Message = "Failed to deserialize secret '{SecretName}' to type '{TargetType}'")]
    public static partial void SecretDeserializationFailed(ILogger logger, string secretName, string targetType, Exception exception);

    [LoggerMessage(EventId = 50303, Level = LogLevel.Warning, Message = "Secret provider '{ProviderName}' is unavailable")]
    public static partial void ProviderUnavailable(ILogger logger, string providerName, Exception exception);

    // ── Distributed caching operations: EventIds 50304-50322 (see EventIdRanges.SecuritySecrets) ──

    [LoggerMessage(EventId = 50304, Level = LogLevel.Debug, Message = "Cache hit for secret '{SecretName}'")]
    public static partial void CacheHit(ILogger logger, string secretName);

    [LoggerMessage(EventId = 50305, Level = LogLevel.Debug, Message = "Cache miss for secret '{SecretName}'")]
    public static partial void CacheMiss(ILogger logger, string secretName);

    [LoggerMessage(EventId = 50306, Level = LogLevel.Debug, Message = "Cache invalidated for secret '{SecretName}'")]
    public static partial void CacheInvalidated(ILogger logger, string secretName);

    [LoggerMessage(EventId = 50307, Level = LogLevel.Warning, Message = "Cache operation failed for secret '{SecretName}' with key '{CacheKey}'")]
    public static partial void CacheError(ILogger logger, string secretName, string cacheKey, Exception exception);

    [LoggerMessage(EventId = 50308, Level = LogLevel.Debug, Message = "PubSub invalidation published for secret '{SecretName}' to channel '{Channel}'")]
    public static partial void PubSubInvalidationPublished(ILogger logger, string secretName, string channel);

    [LoggerMessage(EventId = 50309, Level = LogLevel.Debug, Message = "PubSub invalidation received for secret '{SecretName}' (operation: {Operation}) on channel '{Channel}'")]
    public static partial void PubSubInvalidationReceived(ILogger logger, string secretName, string operation, string channel);

    [LoggerMessage(EventId = 50310, Level = LogLevel.Information, Message = "PubSub subscription started on channel '{Channel}'")]
    public static partial void PubSubSubscriptionStarted(ILogger logger, string channel);

    [LoggerMessage(EventId = 50311, Level = LogLevel.Warning, Message = "PubSub subscription failed on channel '{Channel}'")]
    public static partial void PubSubSubscriptionFailed(ILogger logger, string channel, Exception exception);

    [LoggerMessage(EventId = 50312, Level = LogLevel.Warning, Message = "Serving stale (last-known-good) value for secret '{SecretName}'")]
    public static partial void CacheStaleFallbackServed(ILogger logger, string secretName);

    [LoggerMessage(EventId = 50313, Level = LogLevel.Debug, Message = "Bulk cache invalidation for pattern '{Pattern}'")]
    public static partial void CacheBulkInvalidated(ILogger logger, string pattern);

    [LoggerMessage(EventId = 50314, Level = LogLevel.Debug, Message = "Writer invalidated cache for secret '{SecretName}'")]
    public static partial void WriterCacheInvalidation(ILogger logger, string secretName);

    [LoggerMessage(EventId = 50315, Level = LogLevel.Warning, Message = "Cache write error for key '{CacheKey}'")]
    public static partial void CacheWriteError(ILogger logger, string cacheKey, Exception exception);

    [LoggerMessage(EventId = 50316, Level = LogLevel.Warning, Message = "Cache invalidation error for secret '{SecretName}'")]
    public static partial void CacheInvalidationError(ILogger logger, string secretName, Exception exception);

    [LoggerMessage(EventId = 50317, Level = LogLevel.Warning, Message = "PubSub publish error for secret '{SecretName}' on channel '{Channel}'")]
    public static partial void PubSubPublishError(ILogger logger, string secretName, string channel, Exception exception);

    [LoggerMessage(EventId = 50318, Level = LogLevel.Information, Message = "PubSub subscription stopped on channel '{Channel}'")]
    public static partial void PubSubSubscriptionStopped(ILogger logger, string channel);

    [LoggerMessage(EventId = 50319, Level = LogLevel.Warning, Message = "PubSub subscription stop error on channel '{Channel}'")]
    public static partial void PubSubSubscriptionStopError(ILogger logger, string channel, Exception exception);

    [LoggerMessage(EventId = 50320, Level = LogLevel.Warning, Message = "Cache eviction error for secret '{SecretName}' (operation: {Operation})")]
    public static partial void CacheEvictionError(ILogger logger, string secretName, string operation, Exception exception);

    [LoggerMessage(EventId = 50321, Level = LogLevel.Warning, Message = "Cache key/pattern removal error for '{KeyOrPattern}'")]
    public static partial void CacheKeyRemovalError(ILogger logger, string keyOrPattern, Exception exception);

    [LoggerMessage(EventId = 50322, Level = LogLevel.Information, Message = "PubSub provider not registered — cross-instance cache invalidation disabled for channel '{Channel}'")]
    public static partial void PubSubNotConfigured(ILogger logger, string channel);

    // Configuration provider: EventIds 50323-50327
    [LoggerMessage(EventId = 50323, Level = LogLevel.Information, Message = "Loading secrets into configuration from ISecretReader")]
    public static partial void ConfigurationLoadStarted(ILogger logger);

    [LoggerMessage(EventId = 50324, Level = LogLevel.Information, Message = "Loaded {Count} secrets into configuration")]
    public static partial void ConfigurationLoadCompleted(ILogger logger, int count);

    [LoggerMessage(EventId = 50325, Level = LogLevel.Warning, Message = "ISecretReader is not registered. No secrets will be loaded into configuration")]
    public static partial void ConfigurationNoReader(ILogger logger);

    [LoggerMessage(EventId = 50327, Level = LogLevel.Debug, Message = "Configuration reload triggered for secrets")]
    public static partial void ConfigurationReloadTriggered(ILogger logger);

    // Health check: EventIds 50328-50329
    [LoggerMessage(EventId = 50328, Level = LogLevel.Debug, Message = "Secrets health check started")]
    public static partial void HealthCheckStarted(ILogger logger);

    [LoggerMessage(EventId = 50329, Level = LogLevel.Debug, Message = "Secrets health check completed: {Status}")]
    public static partial void HealthCheckCompleted(ILogger logger, string status);

    // Registration: EventIds 50330
    [LoggerMessage(EventId = 50330, Level = LogLevel.Information, Message = "Encina secrets services registered with caching={CachingEnabled}, healthCheck={HealthCheckEnabled}")]
    public static partial void ServicesRegistered(ILogger logger, bool cachingEnabled, bool healthCheckEnabled);

    // Failover operations: EventIds 50331-50333
    [LoggerMessage(EventId = 50331, Level = LogLevel.Warning, Message = "Provider '{ProviderType}' failed for secret '{SecretName}', trying next provider")]
    public static partial void FailoverTriggered(ILogger logger, string providerType, string secretName);

    [LoggerMessage(EventId = 50332, Level = LogLevel.Error, Message = "All {ProviderCount} providers failed to retrieve secret '{SecretName}'")]
    public static partial void FailoverExhausted(ILogger logger, int providerCount, string secretName);

    [LoggerMessage(EventId = 50333, Level = LogLevel.Debug, Message = "Secret '{SecretName}' retrieved from provider '{ProviderType}' after {FailedCount} failover(s)")]
    public static partial void FailoverSuccess(ILogger logger, string secretName, string providerType, int failedCount);

    // Auditing operations: EventIds 50334-50336
    [LoggerMessage(EventId = 50334, Level = LogLevel.Debug, Message = "Audit entry recorded for secret access: '{SecretName}'")]
    public static partial void OperationAuditEntryRecorded(ILogger logger, string secretName);

    [LoggerMessage(EventId = 50335, Level = LogLevel.Warning, Message = "Failed to record audit entry for secret '{SecretName}'")]
    public static partial void OperationAuditEntryFailed(ILogger logger, string secretName, Exception exception);

    [LoggerMessage(EventId = 50326, Level = LogLevel.Warning, Message = "Audit store rejected the audit entry for secret '{SecretName}': {ErrorCode}")]
    public static partial void OperationAuditEntryStoreFailed(ILogger logger, string secretName, string errorCode);

    [LoggerMessage(EventId = 50336, Level = LogLevel.Debug, Message = "Access audited for secret '{SecretName}' by user '{UserId}'")]
    public static partial void AccessAudited(ILogger logger, string secretName, string userId);

    // Rotation operations: EventIds 50337-50340
    [LoggerMessage(EventId = 50337, Level = LogLevel.Information, Message = "Secret rotation started for '{SecretName}'")]
    public static partial void RotationStarted(ILogger logger, string secretName);

    [LoggerMessage(EventId = 50338, Level = LogLevel.Information, Message = "Secret rotation completed for '{SecretName}'")]
    public static partial void RotationCompleted(ILogger logger, string secretName);

    [LoggerMessage(EventId = 50339, Level = LogLevel.Information, Message = "Secret rotation completed for '{SecretName}' in {ElapsedMs:F2}ms")]
    public static partial void RotationCompletedWithDuration(ILogger logger, string secretName, double elapsedMs);

    [LoggerMessage(EventId = 50340, Level = LogLevel.Error, Message = "Secret rotation failed for '{SecretName}': {Reason}")]
    public static partial void RotationFailed(ILogger logger, string secretName, string reason);

    // Secret injection operations: EventIds 50341-50345
    [LoggerMessage(EventId = 50341, Level = LogLevel.Debug, Message = "Secret injection started for {RequestType} with {PropertyCount} injectable properties")]
    public static partial void SecretInjectionStarted(ILogger logger, string requestType, int propertyCount);

    [LoggerMessage(EventId = 50342, Level = LogLevel.Debug, Message = "Secret injection completed for {RequestType}, {InjectedCount} secrets injected in {ElapsedMs:F2}ms")]
    public static partial void SecretInjectionCompleted(ILogger logger, string requestType, int injectedCount, double elapsedMs);

    [LoggerMessage(EventId = 50343, Level = LogLevel.Debug, Message = "Secret injection skipped for {RequestType} (no injectable properties)")]
    public static partial void SecretInjectionSkipped(ILogger logger, string requestType);

    [LoggerMessage(EventId = 50344, Level = LogLevel.Warning, Message = "Secret '{SecretName}' injection into property '{PropertyName}' failed but FailOnError is false, continuing")]
    public static partial void SecretInjectionSkippedOnError(ILogger logger, string secretName, string propertyName);

    [LoggerMessage(EventId = 50345, Level = LogLevel.Error, Message = "Secret injection failed for {RequestType}: secret '{SecretName}' for property '{PropertyName}' could not be resolved")]
    public static partial void SecretInjectionFailed(ILogger logger, string requestType, string secretName, string propertyName);

    // Resilience operations: EventIds 50346-50350
    [LoggerMessage(EventId = 50346, Level = LogLevel.Warning, Message = "Resilience retry attempt {AttemptNumber}/{MaxAttempts} after {DelayMs:F0}ms delay. Reason: {Reason}")]
    public static partial void ResilienceRetryAttempt(ILogger logger, int attemptNumber, int maxAttempts, double delayMs, string reason);

    [LoggerMessage(EventId = 50347, Level = LogLevel.Warning, Message = "Secrets circuit breaker opened — subsequent requests will be rejected")]
    public static partial void ResilienceCircuitBreakerOpened(ILogger logger);

    [LoggerMessage(EventId = 50348, Level = LogLevel.Information, Message = "Secrets circuit breaker closed — requests flowing normally")]
    public static partial void ResilienceCircuitBreakerClosed(ILogger logger);

    [LoggerMessage(EventId = 50349, Level = LogLevel.Information, Message = "Secrets circuit breaker half-open — testing recovery with a single request")]
    public static partial void ResilienceCircuitBreakerHalfOpen(ILogger logger);

    [LoggerMessage(EventId = 50350, Level = LogLevel.Warning, Message = "Secret operation timed out after {TimeoutSeconds:F0}s")]
    public static partial void ResilienceTimeoutExceeded(ILogger logger, double timeoutSeconds);

    // Configuration reload: EventId 50351
    [LoggerMessage(EventId = 50351, Level = LogLevel.Error, Message = "Secrets configuration reload failed with an exception; the reload timer keeps running and the next interval retries")]
    public static partial void ConfigurationReloadFailed(ILogger logger, Exception exception);

    // Stale fallback: superseded by CacheStaleFallbackServed (EventId 50312)
}
