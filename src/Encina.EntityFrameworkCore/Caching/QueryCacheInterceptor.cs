using System.Data.Common;
using System.Text.RegularExpressions;
using Encina.Caching;
using Encina.Diagnostics;
using Encina.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.EntityFrameworkCore.Caching;

/// <summary>
/// EF Core interceptor that provides second-level query caching by intercepting
/// <see cref="DbCommand"/> execution and <c>SaveChanges</c> operations.
/// </summary>
/// <remarks>
/// <para>
/// <b>Read Caching</b>: Only LINQ queries (<see cref="CommandSource.LinqQuery"/>) are cached. The
/// commands of <c>SaveChanges</c>, <c>ExecuteUpdate</c>, <c>ExecuteDelete</c>, <c>ExecuteSqlRaw</c>,
/// migrations and raw SQL queries run as written always reach the database. Raw SQL with LINQ composed
/// over it (a filter, an ordering, <c>First</c>, a global query filter) is a LINQ query for EF Core, so
/// it is cached.
/// During query execution (<see cref="ReaderExecutingAsync"/>), the interceptor generates a cache key from the SQL command, checks the cache for
/// existing results, and short-circuits database execution on cache hits by returning a
/// <see cref="CachedDataReader"/>. On cache misses, the executed result is captured in
/// <see cref="ReaderExecutedAsync"/>, serialized as a <see cref="CachedQueryResult"/>,
/// and stored in the cache for subsequent requests.
/// </para>
/// <para>
/// <b>Write Invalidation</b>: When <c>SaveChanges</c> is called, the interceptor
/// identifies modified entity types from the <see cref="ChangeTracker"/> and invalidates
/// all cached queries involving those entity types using pattern-based cache removal.
/// </para>
/// <para>
/// <b>Error Handling</b>: Cache errors are handled according to the
/// <see cref="QueryCacheOptions.ThrowOnCacheErrors"/> setting. By default, cache failures
/// are logged and the query falls through to normal database execution, ensuring the
/// application remains functional even when the cache backend is unavailable.
/// </para>
/// <para>
/// <b>Multi-Tenancy</b>: When an <see cref="IRequestContext"/> is available with a
/// <c>TenantId</c>, cache keys include tenant isolation to prevent cross-tenant data leaks.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // Registration via service collection
/// services.AddEncinaEntityFrameworkCore&lt;AppDbContext&gt;(config =>
/// {
///     config.UseQueryCache = true;
///     config.QueryCacheOptions.DefaultExpiration = TimeSpan.FromMinutes(10);
///     config.QueryCacheOptions.ExcludeType&lt;AuditLog&gt;();
/// });
///
/// // The interceptor is added automatically to DbContext interceptors
/// </code>
/// </example>
public sealed class QueryCacheInterceptor : DbCommandInterceptor, ISaveChangesInterceptor
{
    private readonly ICacheProvider _cacheProvider;
    private readonly IQueryCacheKeyGenerator _keyGenerator;
    private readonly QueryCacheOptions _options;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<QueryCacheInterceptor> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly Lazy<bool> _multiTenant;

    // Thread-safe storage for the pending cache key generated during ReaderExecuting,
    // consumed by ReaderExecuted to store the result in cache.
    private static readonly AsyncLocal<QueryCacheKey?> PendingCacheKey = new();

    // Thread-safe storage for entity types modified during SaveChanges,
    // used in SavedChanges to invalidate affected cache entries.
    private static readonly AsyncLocal<HashSet<string>?> PendingInvalidations = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="QueryCacheInterceptor"/> class.
    /// </summary>
    /// <param name="cacheProvider">The cache provider for storing and retrieving cached query results.</param>
    /// <param name="keyGenerator">The cache key generator for creating deterministic cache keys from SQL commands.</param>
    /// <param name="options">The query cache configuration options.</param>
    /// <param name="serviceProvider">The service provider for resolving optional dependencies like <c>IRequestContextAccessor</c>.</param>
    /// <param name="logger">The logger for diagnostic messages.</param>
    /// <param name="timeProvider">The time provider for obtaining current UTC time. Defaults to <see cref="TimeProvider.System"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when any required parameter is <c>null</c>.</exception>
    public QueryCacheInterceptor(
        ICacheProvider cacheProvider,
        IQueryCacheKeyGenerator keyGenerator,
        IOptions<QueryCacheOptions> options,
        IServiceProvider serviceProvider,
        ILogger<QueryCacheInterceptor> logger,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(cacheProvider);
        ArgumentNullException.ThrowIfNull(keyGenerator);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _cacheProvider = cacheProvider;
        _keyGenerator = keyGenerator;
        _options = options.Value;
        _serviceProvider = serviceProvider;
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;

        // Read once, thread-safely: registrations do not change after the provider is built.
        _multiTenant = new Lazy<bool>(DetectMultiTenancy, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    // ──────────────────────────────────────────────
    //  Read Caching: ReaderExecuting (cache lookup)
    // ──────────────────────────────────────────────

    /// <inheritdoc/>
    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        // A key left by an earlier command that failed (CommandFailed runs instead of ReaderExecuted)
        // must never be used to store this command's rows, above all when this one is bypassed.
        PendingCacheKey.Value = null;
        if (!ShouldCache(eventData))
        {
            return base.ReaderExecuting(command, eventData, result);
        }

        if (CacheableKey(command, eventData.Context!) is not { } cacheKey)
        {
            return base.ReaderExecuting(command, eventData, result);
        }

        try
        {
            // Synchronous cache lookup — GetAsync().GetAwaiter().GetResult() is not ideal
            // but DbCommandInterceptor requires a sync path. Most cache providers support
            // sync access internally. The async path (ReaderExecutingAsync) is preferred.
            var cached = _cacheProvider.GetAsync<CachedQueryResult>(cacheKey.Key, CancellationToken.None)
                .GetAwaiter().GetResult();

            if (cached is not null)
            {
                QueryCacheLog.CacheHit(_logger, cacheKey.Key);
                return InterceptionResult<DbDataReader>.SuppressWithResult(
                    new CachedDataReader(cached));
            }
        }
        catch (Exception ex)
        {
            HandleCacheError("cache lookup", cacheKey.Key, ex);
        }

        // Cache miss — store the key for ReaderExecuted to populate
        PendingCacheKey.Value = cacheKey;
        QueryCacheLog.CacheMiss(_logger, cacheKey.Key);

        return base.ReaderExecuting(command, eventData, result);
    }

    /// <inheritdoc/>
    public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        if (!ShouldCache(eventData))
        {
            return await base.ReaderExecutingAsync(command, eventData, result, cancellationToken)
                .ConfigureAwait(false);
        }

        if (CacheableKey(command, eventData.Context!) is not { } cacheKey)
        {
            return await base.ReaderExecutingAsync(command, eventData, result, cancellationToken)
                .ConfigureAwait(false);
        }

        try
        {
            var cached = await _cacheProvider.GetAsync<CachedQueryResult>(
                cacheKey.Key, cancellationToken).ConfigureAwait(false);

            if (cached is not null)
            {
                QueryCacheLog.CacheHit(_logger, cacheKey.Key);
                return InterceptionResult<DbDataReader>.SuppressWithResult(
                    new CachedDataReader(cached));
            }
        }
        catch (Exception ex)
        {
            HandleCacheError("cache lookup", cacheKey.Key, ex);
        }

        // Cache miss — store the key for ReaderExecuted to populate
        PendingCacheKey.Value = cacheKey;
        QueryCacheLog.CacheMiss(_logger, cacheKey.Key);

        return await base.ReaderExecutingAsync(command, eventData, result, cancellationToken)
            .ConfigureAwait(false);
    }

    // ──────────────────────────────────────────────
    //  Read Caching: ReaderExecuted (cache population)
    // ──────────────────────────────────────────────

    /// <inheritdoc/>
    /// <remarks>A failed command populates nothing: the key of its cache miss is discarded.</remarks>
    public override void CommandFailed(DbCommand command, CommandErrorEventData eventData)
    {
        PendingCacheKey.Value = null;
        base.CommandFailed(command, eventData);
    }

    /// <inheritdoc/>
    public override DbDataReader ReaderExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result)
    {
        var cacheKey = PendingCacheKey.Value;
        PendingCacheKey.Value = null;

        if (cacheKey is null)
        {
            return base.ReaderExecuted(command, eventData, result);
        }

        try
        {
            var cachedResult = MaterializeReader(result);
            _cacheProvider.SetAsync(cacheKey.Key, cachedResult, _options.DefaultExpiration, CancellationToken.None)
                .GetAwaiter().GetResult();

            QueryCacheLog.CachePopulated(_logger, cacheKey.Key, cachedResult.Rows.Count);

            return new CachedDataReader(cachedResult);
        }
        catch (Exception ex)
        {
            HandleCacheError("cache population", cacheKey.Key, ex);
            return base.ReaderExecuted(command, eventData, result);
        }
    }

    /// <inheritdoc/>
    public override async ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = PendingCacheKey.Value;
        PendingCacheKey.Value = null;

        if (cacheKey is null)
        {
            return await base.ReaderExecutedAsync(command, eventData, result, cancellationToken)
                .ConfigureAwait(false);
        }

        try
        {
            var cachedResult = await MaterializeReaderAsync(result, cancellationToken)
                .ConfigureAwait(false);

            await _cacheProvider.SetAsync(
                cacheKey.Key, cachedResult, _options.DefaultExpiration, cancellationToken)
                .ConfigureAwait(false);

            QueryCacheLog.CachePopulated(_logger, cacheKey.Key, cachedResult.Rows.Count);

            return new CachedDataReader(cachedResult);
        }
        catch (Exception ex)
        {
            HandleCacheError("cache population", cacheKey.Key, ex);
            return await base.ReaderExecutedAsync(command, eventData, result, cancellationToken)
                .ConfigureAwait(false);
        }
    }

    // ──────────────────────────────────────────────
    //  Write Invalidation: SaveChanges
    // ──────────────────────────────────────────────

    /// <inheritdoc/>
    public InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        CaptureAffectedEntityTypes(eventData.Context);
        return result;
    }

    /// <inheritdoc/>
    public ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        CaptureAffectedEntityTypes(eventData.Context);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc/>
    public int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        InvalidateAffectedCacheEntriesSync();
        return result;
    }

    /// <inheritdoc/>
    public async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        await InvalidateAffectedCacheEntriesAsync(cancellationToken).ConfigureAwait(false);
        return result;
    }

    /// <inheritdoc/>
    public void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        // Clear pending invalidations on failure — the save didn't succeed,
        // so the cache should not be invalidated.
        PendingInvalidations.Value = null;
    }

    /// <inheritdoc/>
    public Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        PendingInvalidations.Value = null;
        return Task.CompletedTask;
    }

    // ──────────────────────────────────────────────
    //  Private helpers: Cache key & filtering
    // ──────────────────────────────────────────────

    /// <summary>
    /// Determines whether the current command should be cached: only a LINQ query is. Every other
    /// <see cref="CommandSource"/> (<c>SaveChanges</c>, raw SQL run as written, <c>ExecuteSqlRaw</c>, bulk
    /// operations, migrations) can change data, so it is never looked up and never stored. EF Core reports
    /// raw SQL with LINQ composed over it as a LINQ query.
    /// </summary>
    private bool ShouldCache(CommandEventData eventData)
    {
        return _options.Enabled
            && eventData.Context is not null
            && eventData.CommandSource == CommandSource.LinqQuery;
    }

    /// <summary>
    /// Generates a cache key from the command and context, optionally including
    /// tenant information when <see cref="IRequestContext"/> is available.
    /// </summary>
    private QueryCacheKey? GenerateCacheKey(DbCommand command, DbContext context)
    {
        var requestContext = ResolveRequestContext();

        // Fail closed for the cache, not the query: with multi-tenancy on, a context without a
        // tenant (a connection flow, a background job) would share the tenant-less key with every
        // other tenant, so the query runs uncached.
        if (IsMultiTenant() && string.IsNullOrWhiteSpace(requestContext?.TenantId))
        {
            QueryCacheLog.TenantMissingCacheBypassed(_logger);
            return null;
        }

        // Same rule for a statement whose tables cannot be extracted in time: the key and the excluded-type
        // check depend on the complete table list, so the query runs uncached.
        try
        {
            return requestContext is not null
                ? _keyGenerator.Generate(command, context, requestContext)
                : _keyGenerator.Generate(command, context);
        }
        catch (RegexMatchTimeoutException)
        {
            QueryCacheLog.KeyGenerationTimedOutCacheBypassed(_logger);
            return null;
        }
    }

    /// <summary>
    /// The cache key of the query, or <see langword="null"/> when the query must run uncached: the
    /// tenant is missing under multi-tenancy, key generation hit a regex timeout, or an entity type is
    /// excluded.
    /// </summary>
    private QueryCacheKey? CacheableKey(DbCommand command, DbContext context) =>
        GenerateCacheKey(command, context) is { } cacheKey && !IsExcluded(cacheKey) ? cacheKey : null;

    // Multi-tenancy is on when the core marker is registered (AddEncinaTenancy does it): the same signal
    // the dead letter manager and the ABAC decision audit reader check, so one registration answers for all.
    // Read once: registrations do not change after the provider is built.
    private bool IsMultiTenant() => _multiTenant.Value;

    private bool DetectMultiTenancy() =>
        (_serviceProvider.GetService(typeof(IServiceProviderIsService)) as IServiceProviderIsService)
            ?.IsService(typeof(MultiTenancyMarker)) == true;

    /// <summary>
    /// Checks whether any of the entity types in the cache key are excluded from caching.
    /// </summary>
    private bool IsExcluded(QueryCacheKey cacheKey)
    {
        if (_options.ExcludedEntityTypes.Count == 0)
        {
            return false;
        }

        var excludedType = cacheKey.EntityTypes
            .FirstOrDefault(et => _options.ExcludedEntityTypes.Contains(et));

        if (excludedType is not null)
        {
            QueryCacheLog.EntityTypeExcluded(_logger, excludedType);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Resolves the current <see cref="IRequestContext"/>: the ambient context held by
    /// <see cref="IRequestContextAccessor"/>. There is no other source.
    /// </summary>
    private IRequestContext? ResolveRequestContext()
    {
        try
        {
            return (_serviceProvider.GetService(typeof(IRequestContextAccessor)) as IRequestContextAccessor)?.RequestContext;
        }
        catch (Exception ex)
        {
            QueryCacheLog.FailedToResolveRequestContext(_logger, ex.ForLogging());
            return null;
        }
    }

    // ──────────────────────────────────────────────
    //  Private helpers: Reader materialization
    // ──────────────────────────────────────────────

    /// <summary>
    /// Materializes a <see cref="DbDataReader"/> into a <see cref="CachedQueryResult"/>
    /// by reading all rows synchronously and capturing column schema.
    /// </summary>
    private CachedQueryResult MaterializeReader(DbDataReader reader)
    {
        var columns = CaptureColumnSchema(reader);
        var rows = new List<object?[]>();

        while (reader.Read())
        {
            var values = new object?[reader.FieldCount];
            for (var i = 0; i < reader.FieldCount; i++)
            {
                values[i] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            }

            rows.Add(values);
        }

        return new CachedQueryResult
        {
            Columns = columns,
            Rows = rows,
            CachedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
        };
    }

    /// <summary>
    /// Materializes a <see cref="DbDataReader"/> into a <see cref="CachedQueryResult"/>
    /// by reading all rows asynchronously and capturing column schema.
    /// </summary>
    private async Task<CachedQueryResult> MaterializeReaderAsync(
        DbDataReader reader,
        CancellationToken cancellationToken)
    {
        var columns = CaptureColumnSchema(reader);
        var rows = new List<object?[]>();

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var values = new object?[reader.FieldCount];
            for (var i = 0; i < reader.FieldCount; i++)
            {
                values[i] = await reader.IsDBNullAsync(i, cancellationToken).ConfigureAwait(false)
                    ? null
                    : reader.GetValue(i);
            }

            rows.Add(values);
        }

        return new CachedQueryResult
        {
            Columns = columns,
            Rows = rows,
            CachedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
        };
    }

    /// <summary>
    /// Captures column schema metadata from the reader for serialization.
    /// </summary>
    private static List<CachedColumnSchema> CaptureColumnSchema(DbDataReader reader)
    {
        var columns = new List<CachedColumnSchema>(reader.FieldCount);

        for (var i = 0; i < reader.FieldCount; i++)
        {
            columns.Add(new CachedColumnSchema(
                Name: reader.GetName(i),
                Ordinal: i,
                DataTypeName: reader.GetDataTypeName(i),
                FieldType: reader.GetFieldType(i).AssemblyQualifiedName ?? reader.GetFieldType(i).FullName ?? "System.Object",
                AllowDBNull: true)); // Default to nullable; exact nullability requires GetSchemaTable()
        }

        return columns;
    }

    // ──────────────────────────────────────────────
    //  Private helpers: Cache invalidation
    // ──────────────────────────────────────────────

    /// <summary>
    /// Captures entity types that have been modified in the current <c>SaveChanges</c> operation.
    /// </summary>
    private void CaptureAffectedEntityTypes(DbContext? context)
    {
        if (!_options.Enabled || context is null)
        {
            return;
        }

        var affectedTypes = new HashSet<string>(
            context.ChangeTracker.Entries()
                .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                .Select(e => e.Metadata.ClrType.Name),
            StringComparer.OrdinalIgnoreCase);

        if (affectedTypes.Count > 0)
        {
            PendingInvalidations.Value = affectedTypes;
            QueryCacheLog.CapturedEntityTypesForInvalidation(_logger, affectedTypes.Count);
        }
    }

    /// <summary>
    /// Invalidates cached queries for all affected entity types (synchronous path).
    /// </summary>
    private void InvalidateAffectedCacheEntriesSync()
    {
        var affectedTypes = PendingInvalidations.Value;
        PendingInvalidations.Value = null;

        if (affectedTypes is null or { Count: 0 })
        {
            return;
        }

        foreach (var entityType in affectedTypes)
        {
            try
            {
                var pattern = $"{_options.KeyPrefix}:*:{entityType}:*";
                _cacheProvider.RemoveByPatternAsync(pattern, CancellationToken.None)
                    .GetAwaiter().GetResult();
                QueryCacheLog.CacheInvalidated(_logger, entityType, pattern);
            }
            catch (Exception ex)
            {
                HandleCacheError("cache invalidation", entityType, ex);
            }
        }
    }

    /// <summary>
    /// Invalidates cached queries for all affected entity types (asynchronous path).
    /// </summary>
    private async Task InvalidateAffectedCacheEntriesAsync(CancellationToken cancellationToken)
    {
        var affectedTypes = PendingInvalidations.Value;
        PendingInvalidations.Value = null;

        if (affectedTypes is null or { Count: 0 })
        {
            return;
        }

        foreach (var entityType in affectedTypes)
        {
            try
            {
                var pattern = $"{_options.KeyPrefix}:*:{entityType}:*";
                await _cacheProvider.RemoveByPatternAsync(pattern, cancellationToken)
                    .ConfigureAwait(false);
                QueryCacheLog.CacheInvalidated(_logger, entityType, pattern);
            }
            catch (Exception ex)
            {
                HandleCacheError("cache invalidation", entityType, ex);
            }
        }
    }

    // ──────────────────────────────────────────────
    //  Private helpers: Error handling
    // ──────────────────────────────────────────────

    /// <summary>
    /// Handles cache operation errors based on the configured error policy.
    /// </summary>
    /// <param name="operation">The cache operation that failed (for logging context).</param>
    /// <param name="key">The cache key or entity type involved.</param>
    /// <param name="exception">The exception that occurred.</param>
    /// <exception cref="InvalidOperationException">
    /// Re-thrown when <see cref="QueryCacheOptions.ThrowOnCacheErrors"/> is <c>true</c>.
    /// </exception>
    private void HandleCacheError(string operation, string key, Exception exception)
    {
        if (_options.ThrowOnCacheErrors)
        {
            throw new InvalidOperationException(
                $"Query cache {operation} failed for key '{key}'. " +
                "Set QueryCacheOptions.ThrowOnCacheErrors = false to swallow cache errors.",
                exception);
        }

        QueryCacheLog.CacheOperationFailed(_logger, operation, key, exception.ForLogging());
    }
}

// ──────────────────────────────────────────────
//  LoggerMessage source-generated log methods
// ──────────────────────────────────────────────

internal static partial class QueryCacheLog
{
    [LoggerMessage(
        EventId = 20154,
        Level = LogLevel.Debug,
        Message = "Query cache hit for key '{CacheKey}'")]
    public static partial void CacheHit(ILogger logger, string cacheKey);

    [LoggerMessage(
        EventId = 20155,
        Level = LogLevel.Debug,
        Message = "Query cache miss for key '{CacheKey}'")]
    public static partial void CacheMiss(ILogger logger, string cacheKey);

    [LoggerMessage(
        EventId = 20156,
        Level = LogLevel.Debug,
        Message = "Query cache populated for key '{CacheKey}' with {RowCount} rows")]
    public static partial void CachePopulated(ILogger logger, string cacheKey, int rowCount);

    [LoggerMessage(
        EventId = 20157,
        Level = LogLevel.Debug,
        Message = "Query cache invalidated for entity type '{EntityType}' using pattern '{Pattern}'")]
    public static partial void CacheInvalidated(ILogger logger, string entityType, string pattern);

    [LoggerMessage(
        EventId = 20158,
        Level = LogLevel.Debug,
        Message = "Captured {Count} entity types for cache invalidation")]
    public static partial void CapturedEntityTypesForInvalidation(ILogger logger, int count);

    [LoggerMessage(
        EventId = 20159,
        Level = LogLevel.Debug,
        Message = "Entity type '{EntityType}' is excluded from query caching")]
    public static partial void EntityTypeExcluded(ILogger logger, string entityType);

    [LoggerMessage(
        EventId = 20160,
        Level = LogLevel.Warning,
        Message = "Query cache {Operation} failed for key '{Key}'")]
    public static partial void CacheOperationFailed(
        ILogger logger, string operation, string key, Exception exception);

    [LoggerMessage(
        EventId = 20161,
        Level = LogLevel.Warning,
        Message = "Failed to resolve IRequestContext for query cache key generation")]
    public static partial void FailedToResolveRequestContext(ILogger logger, Exception exception);

    // Debug: a long-lived connection (hub, WebSocket, SSE) carries no tenant on every query it runs.
    [LoggerMessage(
        EventId = 20210,
        Level = LogLevel.Debug,
        Message = "Query cache bypassed: multi-tenancy is enabled and the request context has no tenant")]
    public static partial void TenantMissingCacheBypassed(ILogger logger);

    // Records no SQL text and no table name.
    [LoggerMessage(
        EventId = 20106,
        Level = LogLevel.Warning,
        Message = "Query cache bypassed: cache key generation hit a regex timeout, so the query runs uncached")]
    public static partial void KeyGenerationTimedOutCacheBypassed(ILogger logger);
}
