using System.Text.Json;

using Encina.Audit.Marten.Crypto;
using Encina.Audit.Marten.Projections;
using Encina.Diagnostics;
using Encina.Security.Audit;

using LanguageExt;

using Marten;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using static LanguageExt.Prelude;

namespace Encina.Audit.Marten;

/// <summary>
/// Event-sourced <see cref="IOperationAuditStore"/> implementation using Marten (PostgreSQL) with temporal
/// crypto-shredding for compliance-grade audit trails.
/// </summary>
/// <remarks>
/// <para>
/// This store appends encrypted audit events to Marten event streams and queries against
/// async-projected read model documents. PII-sensitive fields are encrypted with temporal
/// keys before event persistence. Non-PII structural fields remain in plaintext for querying.
/// </para>
/// <para>
/// <b>Key behavioral differences from database-backed stores:</b>
/// <list type="bullet">
/// <item><b>Immutability</b>: Events are append-only. No UPDATE or DELETE operations.</item>
/// <item><b>Crypto-shredding</b>: <see cref="PurgeEntriesAsync"/> destroys temporal encryption
/// keys instead of deleting entries, rendering PII permanently unreadable while preserving
/// the event stream integrity.</item>
/// <item><b>Eventual consistency</b>: Query results come from async-projected read models,
/// which may lag slightly behind the latest appended events.</item>
/// </list>
/// </para>
/// <para>
/// Stream ID format: <c>"audit:{EntityType}:{EntityId}"</c> when an entity ID is present,
/// or <c>"audit:{EntityType}"</c> for operations without a specific entity target.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // Registration
/// services.AddEncinaAuditMarten(options =>
/// {
///     options.TemporalGranularity = TemporalKeyGranularity.Monthly;
///     options.RetentionPeriod = TimeSpan.FromDays(2555); // 7 years (SOX)
/// });
///
/// // Usage (via IOperationAuditStore)
/// var result = await auditStore.RecordAsync(entry, cancellationToken);
///
/// // Crypto-shredding old entries
/// var purged = await auditStore.PurgeEntriesAsync(timeProvider.GetUtcNow().UtcDateTime.AddYears(-7), cancellationToken);
/// </code>
/// </example>
public sealed class MartenOperationAuditStore : IOperationAuditStore
{
    private static readonly JsonSerializerOptions MetadataJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly IDocumentSession _session;
    private readonly AuditEventEncryptor _encryptor;
    private readonly ITemporalKeyProvider _keyProvider;
    private readonly MartenOperationAuditOptions _options;
    private readonly ILogger<MartenOperationAuditStore> _logger;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="MartenOperationAuditStore"/> class.
    /// </summary>
    /// <param name="session">The Marten document session for event and document persistence.</param>
    /// <param name="encryptor">The encryptor that maps audit entries to encrypted events.</param>
    /// <param name="keyProvider">The temporal key provider for crypto-shredding operations.</param>
    /// <param name="options">The Marten audit configuration options.</param>
    /// <param name="logger">Logger for structured diagnostic logging.</param>
    /// <param name="timeProvider">Provider of the execution time recorded in the retention reference of a purge; defaults to <see cref="TimeProvider.System"/>.</param>
    public MartenOperationAuditStore(
        IDocumentSession session,
        AuditEventEncryptor encryptor,
        ITemporalKeyProvider keyProvider,
        IOptions<MartenOperationAuditOptions> options,
        ILogger<MartenOperationAuditStore> logger,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(encryptor);
        ArgumentNullException.ThrowIfNull(keyProvider);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _session = session;
        _encryptor = encryptor;
        _keyProvider = keyProvider;
        _options = options.Value;
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc/>
    /// <remarks>
    /// <para>
    /// Encrypts PII fields using a temporal encryption key for the entry's timestamp period,
    /// then appends the encrypted event to a Marten event stream.
    /// </para>
    /// <para>
    /// Stream ID: <c>"audit:{EntityType}:{EntityId}"</c> or <c>"audit:{EntityType}"</c>.
    /// </para>
    /// </remarks>
    public async ValueTask<Either<EncinaError, Unit>> RecordAsync(
        OperationAuditEntry entry,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        try
        {
            var encryptResult = await _encryptor.EncryptAuditEntryAsync(entry, cancellationToken)
                .ConfigureAwait(false);

            return await encryptResult.MatchAsync<Either<EncinaError, Unit>>(
                RightAsync: async encryptedEvent =>
                {
                    var streamId = BuildStreamId("audit", entry.EntityType, entry.EntityId);

                    _session.Events.Append(streamId, encryptedEvent);
                    await _session.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

                    _logger.LogDebug(
                        "Recorded encrypted audit entry {EntryId} to stream {StreamId}",
                        entry.Id,
                        streamId);

                    return Right(unit);
                },
                Left: error => error).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.ForLogging(), "Failed to record audit entry {EntryId}", entry.Id);
            return Left(MartenAuditErrors.StoreUnavailable("RecordAsync", ex));
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Queries the async-projected <see cref="OperationAuditEntryReadModel"/> documents filtered by entity type
    /// and optional entity ID, ordered by <c>TimestampUtc</c> descending.
    /// </remarks>
    public async ValueTask<Either<EncinaError, IReadOnlyList<OperationAuditEntry>>> GetByEntityAsync(
        string entityType,
        string? entityId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType);

        try
        {
            var query = _session.Query<OperationAuditEntryReadModel>()
                .Where(m => m.EntityType == entityType);

            if (entityId is not null)
            {
                query = query.Where(m => m.EntityId == entityId);
            }

            var readModels = await query
                .OrderByDescending(m => m.TimestampUtc).ThenByDescending(m => m.Id)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var entries = readModels.Select(MapToAuditEntry).ToList();

            return Right<EncinaError, IReadOnlyList<OperationAuditEntry>>(entries);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.ForLogging(), "Failed to query audit entries by entity {EntityType}/{EntityId}", entityType, entityId);
            return Left(MartenAuditErrors.QueryFailed("ByEntity", ex));
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Queries the async-projected <see cref="OperationAuditEntryReadModel"/> documents filtered by user ID
    /// and optional date range, ordered by <c>TimestampUtc</c> descending.
    /// <para>
    /// <b>Note</b>: After crypto-shredding, entries whose <c>UserId</c> contains <c>[SHREDDED]</c>
    /// will NOT match this filter, as the original user ID is permanently lost.
    /// </para>
    /// </remarks>
    public async ValueTask<Either<EncinaError, IReadOnlyList<OperationAuditEntry>>> GetByUserAsync(
        string userId,
        DateTime? fromUtc,
        DateTime? toUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        try
        {
            var query = ApplyUserFilter(_session.Query<OperationAuditEntryReadModel>(), userId, fromUtc, toUtc);

            var readModels = await query
                .OrderByDescending(m => m.TimestampUtc).ThenByDescending(m => m.Id)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var entries = readModels.Select(MapToAuditEntry).ToList();

            return Right<EncinaError, IReadOnlyList<OperationAuditEntry>>(entries);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.ForLogging(), "Failed to query audit entries by user {UserId}", userId);
            return Left(MartenAuditErrors.QueryFailed("ByUser", ex));
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Queries the async-projected <see cref="OperationAuditEntryReadModel"/> documents filtered by
    /// correlation ID, ordered by <c>TimestampUtc</c> ascending (chronological order).
    /// </remarks>
    public async ValueTask<Either<EncinaError, IReadOnlyList<OperationAuditEntry>>> GetByCorrelationIdAsync(
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(correlationId);

        try
        {
            var readModels = await _session.Query<OperationAuditEntryReadModel>()
                .Where(m => m.CorrelationId == correlationId)
                .OrderBy(m => m.TimestampUtc).ThenBy(m => m.Id)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var entries = readModels.Select(MapToAuditEntry).ToList();

            return Right<EncinaError, IReadOnlyList<OperationAuditEntry>>(entries);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.ForLogging(), "Failed to query audit entries by correlation {CorrelationId}", correlationId);
            return Left(MartenAuditErrors.QueryFailed("ByCorrelationId", ex));
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Queries the async-projected <see cref="OperationAuditEntryReadModel"/> documents with flexible
    /// filtering and pagination. All <see cref="OperationAuditQuery"/> filter properties are applied
    /// as Marten LINQ predicates. Results are ordered by <c>TimestampUtc</c> descending.
    /// <para>
    /// <b>Note on IpAddress / Duration filters</b>: <c>IpAddress</c> is a PII field —
    /// after crypto-shredding it contains <c>[SHREDDED]</c>, so filtering by original IP
    /// will not match shredded entries. <c>Duration</c> is computed from structural timestamps
    /// and remains functional after shredding.
    /// </para>
    /// </remarks>
    public async ValueTask<Either<EncinaError, PagedResult<OperationAuditEntry>>> QueryAsync(
        OperationAuditQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        try
        {
            var pageNumber = Math.Max(1, query.PageNumber);
            var pageSize = Math.Clamp(query.PageSize, 1, OperationAuditQuery.MaxPageSize);

            var q = ApplyQueryFilters(_session.Query<OperationAuditEntryReadModel>(), query);

            // Duration filters: computed from structural timestamps (survive shredding)
            // Marten LINQ doesn't support computed TimeSpan subtraction, so we filter in-memory
            // after materialization for MinDuration/MaxDuration
            // Get total count before pagination (without duration filter for accurate count)
            // We apply duration filter post-materialization
            int totalCount;
            IReadOnlyList<OperationAuditEntryReadModel> readModels;

            if (HasDurationFilter(query))
            {
                // Must materialize all then filter in-memory for duration
                var allMatches = await q
                    .OrderByDescending(m => m.TimestampUtc).ThenByDescending(m => m.Id)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

                (totalCount, readModels) = FilterByDurationAndPage(allMatches, query, pageNumber, pageSize);
            }
            else
            {
                // Use Marten's server-side count and pagination
                totalCount = await q.CountAsync(cancellationToken).ConfigureAwait(false);
                readModels = await q
                    .OrderByDescending(m => m.TimestampUtc).ThenByDescending(m => m.Id)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);
            }

            var items = readModels.Select(MapToAuditEntry).ToList();
            var result = PagedResult<OperationAuditEntry>.Create(items, totalCount, pageNumber, pageSize);

            return Right(result);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.ForLogging(), "Failed to execute flexible audit query");
            return Left(MartenAuditErrors.QueryFailed("Flexible", ex));
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// <para>
    /// <b>Crypto-shredding semantics</b>: This method destroys temporal encryption keys for
    /// all time periods older than <paramref name="olderThanUtc"/>, rather than deleting events.
    /// The encrypted events remain in the immutable event store, but without key material,
    /// PII fields cannot be decrypted.
    /// </para>
    /// <para>
    /// The destruction records a <see cref="RetentionReference"/> (policy, cutoff, execution time, actor
    /// <c>system</c>), so async projections and rebuilds show the <c>[EXPIRED]</c> placeholder for the affected
    /// entries' PII fields and keep running; <c>[SHREDDED]</c> is reserved for a recorded erasure request.
    /// </para>
    /// <para>
    /// Returns the number of temporal key periods whose keys were destroyed.
    /// </para>
    /// </remarks>
    public async ValueTask<Either<EncinaError, int>> PurgeEntriesAsync(
        DateTime olderThanUtc,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Starting crypto-shredding of audit entries older than {CutoffUtc} with granularity {Granularity}",
                olderThanUtc,
                _options.TemporalGranularity);

            var result = await _keyProvider.DestroyKeysBeforeAsync(
                olderThanUtc,
                _options.TemporalGranularity,
                RetentionReference.ForPurge(_options, new DateTimeOffset(olderThanUtc, TimeSpan.Zero), _timeProvider.GetUtcNow()),
                cancellationToken).ConfigureAwait(false);

            return result.Match<Either<EncinaError, int>>(
                Right: destroyedCount =>
                {
                    _logger.LogInformation(
                        "Crypto-shredded {DestroyedCount} temporal key periods older than {CutoffUtc}",
                        destroyedCount,
                        olderThanUtc);
                    return Right(destroyedCount);
                },
                Left: error =>
                {
                    _logger.LogError(
                        "Crypto-shredding failed for entries older than {CutoffUtc}: {ErrorCode}",
                        olderThanUtc,
                        error.GetCode().IfNone("encina.unknown"));
                    return Left(error);
                });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.ForLogging(), "Failed to crypto-shred audit entries older than {CutoffUtc}", olderThanUtc);
            return Left(MartenAuditErrors.KeyDestructionFailed(olderThanUtc, ex));
        }
    }

    /// <summary>
    /// Restricts a read-model query to one user and an optional timestamp range.
    /// </summary>
    internal static IQueryable<OperationAuditEntryReadModel> ApplyUserFilter(
        IQueryable<OperationAuditEntryReadModel> source,
        string userId,
        DateTime? fromUtc,
        DateTime? toUtc)
    {
        var query = source.Where(m => m.UserId == userId);

        if (fromUtc.HasValue)
        {
            var from = fromUtc.Value.ToUtcOffset();
            query = query.Where(m => m.TimestampUtc >= from);
        }

        if (toUtc.HasValue)
        {
            var to = toUtc.Value.ToUtcOffset();
            query = query.Where(m => m.TimestampUtc <= to);
        }

        return query;
    }

    /// <summary>
    /// Applies every server-side filter of an <see cref="OperationAuditQuery"/> as Marten LINQ predicates.
    /// </summary>
    internal static IQueryable<OperationAuditEntryReadModel> ApplyQueryFilters(
        IQueryable<OperationAuditEntryReadModel> source,
        OperationAuditQuery query)
    {
        var userTenantType = ApplyUserTenantAndTypeFilters(source, query);
        return ApplyCorrelationRangeAndAddressFilters(ApplyEntityActionAndOutcomeFilters(userTenantType, query), query);
    }

    private static IQueryable<OperationAuditEntryReadModel> ApplyUserTenantAndTypeFilters(
        IQueryable<OperationAuditEntryReadModel> q,
        OperationAuditQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.UserId))
        {
            q = q.Where(m => m.UserId == query.UserId);
        }

        if (!string.IsNullOrWhiteSpace(query.TenantId))
        {
            q = q.Where(m => m.TenantId == query.TenantId);
        }

        if (!string.IsNullOrWhiteSpace(query.EntityType))
        {
            q = q.Where(m => m.EntityType == query.EntityType);
        }

        return q;
    }

    private static IQueryable<OperationAuditEntryReadModel> ApplyEntityActionAndOutcomeFilters(
        IQueryable<OperationAuditEntryReadModel> q,
        OperationAuditQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.EntityId))
        {
            q = q.Where(m => m.EntityId == query.EntityId);
        }

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            q = q.Where(m => m.Action == query.Action);
        }

        if (query.Outcome.HasValue)
        {
            q = q.Where(m => m.Outcome == query.Outcome.Value);
        }

        return q;
    }

    private static IQueryable<OperationAuditEntryReadModel> ApplyCorrelationRangeAndAddressFilters(
        IQueryable<OperationAuditEntryReadModel> q,
        OperationAuditQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.CorrelationId))
        {
            q = q.Where(m => m.CorrelationId == query.CorrelationId);
        }

        if (query.FromUtc.HasValue)
        {
            var from = query.FromUtc.Value.ToUtcOffset();
            q = q.Where(m => m.TimestampUtc >= from);
        }

        if (query.ToUtc.HasValue)
        {
            var to = query.ToUtc.Value.ToUtcOffset();
            q = q.Where(m => m.TimestampUtc <= to);
        }

        if (!string.IsNullOrWhiteSpace(query.IpAddress))
        {
            q = q.Where(m => m.IpAddress == query.IpAddress);
        }

        return q;
    }

    /// <summary>
    /// Whether the query carries a duration bound, which Marten LINQ cannot translate and is
    /// therefore applied in memory.
    /// </summary>
    internal static bool HasDurationFilter(OperationAuditQuery query)
        => query.MinDuration.HasValue || query.MaxDuration.HasValue;

    /// <summary>
    /// Applies the in-memory duration bounds and then the requested page, returning the
    /// duration-filtered total and the page items.
    /// </summary>
    internal static (int TotalCount, IReadOnlyList<OperationAuditEntryReadModel> Page) FilterByDurationAndPage(
        IEnumerable<OperationAuditEntryReadModel> allMatches,
        OperationAuditQuery query,
        int pageNumber,
        int pageSize)
    {
        var filtered = allMatches;

        if (query.MinDuration.HasValue)
        {
            filtered = filtered.Where(m => (m.CompletedAtUtc - m.StartedAtUtc) >= query.MinDuration.Value);
        }

        if (query.MaxDuration.HasValue)
        {
            filtered = filtered.Where(m => (m.CompletedAtUtc - m.StartedAtUtc) <= query.MaxDuration.Value);
        }

        var filteredList = filtered.ToList();
        var page = filteredList
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return (filteredList.Count, page);
    }

    /// <summary>
    /// Builds a Marten event stream ID from the entity type and optional entity ID.
    /// </summary>
    private static string BuildStreamId(string prefix, string entityType, string? entityId)
    {
        return entityId is not null
            ? $"{prefix}:{entityType}:{entityId}"
            : $"{prefix}:{entityType}";
    }

    /// <summary>
    /// Maps an <see cref="OperationAuditEntryReadModel"/> projected document to an <see cref="OperationAuditEntry"/>
    /// domain record.
    /// </summary>
    internal static OperationAuditEntry MapToAuditEntry(OperationAuditEntryReadModel model)
    {
        // Masking comes only from the persisted flag, never from the text (D16). A row projected before the flag
        // existed reads as unmasked, so an old masked row reaches the parser and throws a JsonException until the
        // projection is rebuilt (pre-1.0, no migration).
        IReadOnlyDictionary<string, object?> metadata = model.MetadataJson is not null && !model.MetadataJsonMasked
            ? JsonSerializer.Deserialize<Dictionary<string, object?>>(model.MetadataJson, MetadataJsonOptions)
                ?? new Dictionary<string, object?>()
            : new Dictionary<string, object?>();

        return new OperationAuditEntry
        {
            Id = model.Id,
            CorrelationId = model.CorrelationId,
            UserId = model.UserId,
            TenantId = model.TenantId,
            Action = model.Action,
            EntityType = model.EntityType,
            EntityId = model.EntityId,
            Outcome = model.Outcome,
            ErrorMessage = model.ErrorMessage,
            TimestampUtc = model.TimestampUtc.UtcDateTime,
            StartedAtUtc = model.StartedAtUtc,
            CompletedAtUtc = model.CompletedAtUtc,
            RequestPayloadHash = model.RequestPayloadHash,
            IpAddress = model.IpAddress,
            UserAgent = model.UserAgent,
            RequestPayload = model.RequestPayload,
            ResponsePayload = model.ResponsePayload,
            Metadata = metadata
        };
    }
}
