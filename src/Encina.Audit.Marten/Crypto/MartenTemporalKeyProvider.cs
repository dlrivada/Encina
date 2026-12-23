using System.Security.Cryptography;

using JasperFx;

using LanguageExt;

using Marten;
using Marten.Linq.SoftDeletes;
using Marten.Schema;

using Microsoft.Extensions.Logging;

using Npgsql;

using static LanguageExt.Prelude;

namespace Encina.Audit.Marten.Crypto;

/// <summary>
/// PostgreSQL-backed implementation of <see cref="ITemporalKeyProvider"/> using Marten's document store.
/// </summary>
/// <remarks>
/// <para>
/// Persists temporal encryption keys as <see cref="TemporalKeyDocument"/> entities in PostgreSQL
/// via Marten's <see cref="IDocumentSession"/>. Each key version is stored as a separate document
/// with the ID convention <c>"temporal:{period}:v{version}"</c>.
/// </para>
/// <para>
/// <b>Recommended for production use.</b> Keys survive process restarts and benefit from
/// PostgreSQL's ACID guarantees.
/// </para>
/// <para>
/// The first key of a period is inserted, never overwritten: when two callers race, both get the key that was
/// stored first.
/// </para>
/// <para>
/// When temporal keys are destroyed via crypto-shredding, all key documents for the affected
/// periods are hard-deleted from PostgreSQL (also under a soft-delete policy) and
/// <see cref="TemporalKeyDestroyedMarker"/> documents are stored to prevent accidental re-creation. A period that
/// has a marker never yields a key. Key documents left in such a period, soft-deleted ones included, are deleted by a
/// later purge only when the marker records a complete erasure and no retention field, or a complete retention whose own
/// cutoff is at or after the end of the period and no erasure field.
/// </para>
/// <para>
/// Key creation and destruction run in their own session for the injected session's tenant, so a failed save leaves
/// nothing queued in the injected session.
/// </para>
/// </remarks>
public sealed class MartenTemporalKeyProvider : ITemporalKeyProvider
{
    /// <summary>
    /// Required key size in bytes for AES-256 (256 bits).
    /// </summary>
    private const int DefaultKeySizeInBytes = 32;

    private readonly IDocumentSession _session;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MartenTemporalKeyProvider> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MartenTemporalKeyProvider"/> class.
    /// </summary>
    /// <param name="session">The Marten document session for PostgreSQL operations.</param>
    /// <param name="timeProvider">Provider for testable time-dependent logic.</param>
    /// <param name="logger">Logger for structured diagnostic logging.</param>
    public MartenTemporalKeyProvider(
        IDocumentSession session,
        TimeProvider timeProvider,
        ILogger<MartenTemporalKeyProvider> logger)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _session = session;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, TemporalKeyInfo>> GetOrCreateKeyAsync(
        string period,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(period);

        try
        {
            if (await IsMarkedDestroyedAsync(_session, period, cancellationToken).ConfigureAwait(false))
            {
                return Left(MartenAuditErrors.KeyNotFound(period));
            }

            var activeKey = await FindActiveKeyAsync(period, cancellationToken).ConfigureAwait(false);

            return activeKey is not null
                ? Right(MapToKeyInfo(activeKey))
                : await CreateFirstKeyAsync(period, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return Left(MartenAuditErrors.StoreUnavailable("GetOrCreateKey", ex));
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, TemporalKeyInfo>> GetKeyAsync(
        string period,
        int? version = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(period);

        try
        {
            if (await IsMarkedDestroyedAsync(_session, period, cancellationToken).ConfigureAwait(false))
            {
                return Left(MartenAuditErrors.KeyNotFound(period));
            }

            if (version.HasValue)
            {
                var keyId = TemporalPeriodHelper.FormatKeyId(period, version.Value);
                var doc = await _session.LoadAsync<TemporalKeyDocument>(
                    keyId, cancellationToken).ConfigureAwait(false);

                if (doc is null)
                {
                    return Left(MartenAuditErrors.KeyNotFound(period));
                }

                return Right(MapToKeyInfo(doc));
            }

            // Return active (latest) key
            var activeKey = await FindActiveKeyAsync(period, cancellationToken).ConfigureAwait(false);

            return activeKey is null
                ? Left(MartenAuditErrors.KeyNotFound(period))
                : Right(MapToKeyInfo(activeKey));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return Left(MartenAuditErrors.StoreUnavailable("GetKey", ex));
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, int>> DestroyKeysBeforeAsync(
        DateTime olderThanUtc,
        TemporalKeyGranularity granularity,
        KeyDestructionReference? reference = null,
        CancellationToken cancellationToken = default)
    {
        if (MartenAuditErrors.RejectInvalidReference(reference) is { } rejection)
        {
            return Left(rejection);
        }

        try
        {
            // A session of its own: a failed save leaves nothing queued for a later save of the injected session.
            await using var session = OpenTenantSession();
            var allKeys = await QueryAllKeys(session)
                .ToListAsync(cancellationToken).ConfigureAwait(false);

            // Group by period and keep those that have ended at or before the cutoff
            var periodsToDestroy = SelectPeriodsBefore(allKeys, olderThanUtc, granularity);

            // Every marker query runs before anything is staged, so a cancellation or a failure here leaves nothing
            // half-staged.
            var pending = await FindPendingDestructionsAsync(session, periodsToDestroy, allKeys, cancellationToken)
                .ConfigureAwait(false);

            if (pending.Count > 0)
            {
                StageDestructions(session, pending, allKeys, reference);
                await session.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                LogDestructions(pending, allKeys);
            }

            return Right(pending.Count);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return Left(MartenAuditErrors.KeyDestructionFailed(olderThanUtc, ex));
        }
    }

    /// <summary>
    /// Queries every key document. Soft-deleted documents still hold key material, so they are included when the
    /// store soft-deletes them; the filter is only valid for a soft-deleted document type.
    /// </summary>
    private static IQueryable<TemporalKeyDocument> QueryAllKeys(IDocumentSession session)
    {
        IQueryable<TemporalKeyDocument> keys = session.Query<TemporalKeyDocument>();
        var mapping = session.DocumentStore.Options.FindOrResolveDocumentType(typeof(TemporalKeyDocument));

        return mapping is DocumentMapping { DeleteStyle: DeleteStyle.SoftDelete }
            ? keys.Where(k => k.MaybeDeleted())
            : keys;
    }

    /// <summary>
    /// Returns the selected periods to destroy: those without a destroyed marker, which also get one, and those
    /// whose marker authorises deleting the key documents left in them.
    /// </summary>
    private async Task<List<(string Period, bool NeedsMarker)>> FindPendingDestructionsAsync(
        IDocumentSession session,
        List<string> periods,
        IReadOnlyList<TemporalKeyDocument> allKeys,
        CancellationToken cancellationToken)
    {
        var pending = new List<(string Period, bool NeedsMarker)>();

        foreach (var period in periods)
        {
            var existingMarker = await session.LoadAsync<TemporalKeyDestroyedMarker>(
                TemporalPeriodHelper.FormatDestroyedMarkerId(period), cancellationToken).ConfigureAwait(false);

            if (existingMarker is null)
            {
                pending.Add((period, true));
            }
            else if (AuthorisesKeyDeletion(existingMarker, period))
            {
                pending.Add((period, false));
            }
            else
            {
                _logger.LogWarning(
                    "Skipped temporal keys of period {Period}: its destroyed marker does not authorise deleting the {KeyDocumentsKept} key document(s) left in it",
                    period,
                    allKeys.Count(k => k.Period == period));
            }
        }

        return pending;
    }

    /// <summary>
    /// Stages the destroyed marker of each period that needs one and then the hard-delete of its keys. A marker found
    /// for a period is not replaced; calls running at the same time for an unmarked period can each write one.
    /// </summary>
    private void StageDestructions(
        IDocumentSession session,
        List<(string Period, bool NeedsMarker)> pending,
        IReadOnlyList<TemporalKeyDocument> allKeys,
        KeyDestructionReference? reference)
    {
        var now = _timeProvider.GetUtcNow();

        foreach (var (period, needsMarker) in pending)
        {
            if (needsMarker)
            {
                session.Store(BuildMarker(
                    TemporalPeriodHelper.FormatDestroyedMarkerId(period),
                    period,
                    now,
                    allKeys.Count(k => k.Period == period),
                    reference));
            }

            // By period, not by loaded document: also removes a key inserted since the query.
            session.HardDeleteWhere<TemporalKeyDocument>(k => k.Period == period);
        }
    }

    /// <summary>
    /// Records the destructions that were saved; never called for a staged but unsaved destruction.
    /// </summary>
    private void LogDestructions(
        List<(string Period, bool NeedsMarker)> destroyed,
        IReadOnlyList<TemporalKeyDocument> allKeys)
    {
        foreach (var (period, _) in destroyed)
        {
            _logger.LogInformation(
                "Destroyed temporal keys for period {Period}: {KeyVersionsDestroyed} key version(s) deleted",
                period,
                allKeys.Count(k => k.Period == period));
        }
    }

    /// <summary>
    /// Returns whether an existing marker authorises deleting the key documents left in its period: a complete erasure
    /// reference and no retention field, or a complete retention reference, whose own cutoff is at or after the end of
    /// the period, and no erasure field.
    /// </summary>
    internal static bool AuthorisesKeyDeletion(TemporalKeyDestroyedMarker marker, string period) =>
        marker.Classify() switch
        {
            KeyDestructionKind.Erasure => !HasAnyRetentionField(marker),
            KeyDestructionKind.Retention =>
                !HasAnyErasureField(marker)
                && TemporalPeriodHelper.TryParsePeriodEnd(period, out var periodEnd)
                && periodEnd <= marker.RetentionCutoffUtc,
            _ => false
        };

    private static bool HasAnyErasureField(TemporalKeyDestroyedMarker marker) =>
        marker.ErasureRequestId is not null || marker.ErasureRequestedAtUtc is not null || marker.ErasureActor is not null;

    private static bool HasAnyRetentionField(TemporalKeyDestroyedMarker marker) =>
        marker.RetentionPolicyId is not null || marker.RetentionCutoffUtc is not null
        || marker.RetentionExecutedAtUtc is not null || marker.RetentionActor is not null;

    /// <summary>
    /// Returns the periods that ended at or before the cutoff, whatever granularity format they were written with.
    /// An undefined <paramref name="granularity"/> selects nothing.
    /// </summary>
    internal static List<string> SelectPeriodsBefore(
        IEnumerable<TemporalKeyDocument> keys,
        DateTime olderThanUtc,
        TemporalKeyGranularity granularity)
    {
        var cutoff = new DateTimeOffset(olderThanUtc, TimeSpan.Zero);
        return keys
            .GroupBy(k => k.Period)
            .Where(g => Enum.IsDefined(granularity)
                        && TemporalPeriodHelper.TryParsePeriodEnd(g.Key, out var periodEnd)
                        && periodEnd <= cutoff)
            .Select(g => g.Key)
            .ToList();
    }

    /// <summary>
    /// Builds the destroyed marker of a period; it carries the erasure or retention reference only when one was given.
    /// </summary>
    internal static TemporalKeyDestroyedMarker BuildMarker(
        string markerId,
        string period,
        DateTimeOffset destroyedAtUtc,
        int keyVersionsDestroyed,
        KeyDestructionReference? reference)
    {
        var marker = new TemporalKeyDestroyedMarker
        {
            Id = markerId,
            Period = period,
            DestroyedAtUtc = destroyedAtUtc,
            KeyVersionsDestroyed = keyVersionsDestroyed
        };

        switch (reference)
        {
            case ErasureReference erasure:
                marker.ErasureRequestId = erasure.RequestId;
                marker.ErasureRequestedAtUtc = erasure.RequestedAtUtc.ToUniversalTime();
                marker.ErasureActor = erasure.Actor;
                break;
            case RetentionReference retention:
                marker.RetentionPolicyId = retention.PolicyId;
                marker.RetentionCutoffUtc = retention.CutoffUtc.ToUniversalTime();
                marker.RetentionExecutedAtUtc = retention.ExecutedAtUtc.ToUniversalTime();
                marker.RetentionActor = retention.Actor;
                break;
        }

        return marker;
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, bool>> IsKeyDestroyedAsync(
        string period,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(period);

        try
        {
            var destroyedDoc = await _session.LoadAsync<TemporalKeyDestroyedMarker>(
                TemporalPeriodHelper.FormatDestroyedMarkerId(period),
                cancellationToken).ConfigureAwait(false);

            return Right(destroyedDoc is not null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return Left(MartenAuditErrors.StoreUnavailable("IsKeyDestroyed", ex));
        }
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, IReadOnlyList<TemporalKeyInfo>>> GetActiveKeysAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var activeKeys = await _session.Query<TemporalKeyDocument>()
                .Where(d => d.Status == TemporalKeyStatus.Active)
                .ToListAsync(cancellationToken).ConfigureAwait(false);

            var markerIds = await LoadMarkerIdsAsync(activeKeys, cancellationToken).ConfigureAwait(false);

            var result = activeKeys
                .Where(k => !markerIds.Contains(TemporalPeriodHelper.FormatDestroyedMarkerId(k.Period)))
                .OrderBy(k => k.Period)
                .ThenByDescending(k => k.Version)
                .Select(MapToKeyInfo)
                .ToList();

            return Right<IReadOnlyList<TemporalKeyInfo>>(result);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return Left(MartenAuditErrors.StoreUnavailable("GetActiveKeys", ex));
        }
    }

    /// <summary>
    /// Opens a session of its own for the tenant of the injected session. The caller disposes it.
    /// </summary>
    private IDocumentSession OpenTenantSession() =>
        _session.DocumentStore.LightweightSession(_session.TenantId);

    private static async Task<bool> IsMarkedDestroyedAsync(
        IDocumentSession session,
        string period,
        CancellationToken cancellationToken) =>
        await session.LoadAsync<TemporalKeyDestroyedMarker>(
            TemporalPeriodHelper.FormatDestroyedMarkerId(period),
            cancellationToken).ConfigureAwait(false) is not null;

    /// <summary>
    /// Returns the ids of the destroyed markers of the periods of <paramref name="keys"/>.
    /// </summary>
    private async Task<System.Collections.Generic.HashSet<string>> LoadMarkerIdsAsync(
        IReadOnlyList<TemporalKeyDocument> keys,
        CancellationToken cancellationToken)
    {
        if (keys.Count == 0)
        {
            return [];
        }

        var markerIds = keys.Select(k => TemporalPeriodHelper.FormatDestroyedMarkerId(k.Period)).Distinct().ToArray();
        var markers = await _session.LoadManyAsync<TemporalKeyDestroyedMarker>(cancellationToken, markerIds)
            .ConfigureAwait(false);

        return markers.Select(m => m.Id).ToHashSet(StringComparer.Ordinal);
    }

    private async Task<TemporalKeyDocument?> FindActiveKeyAsync(string period, CancellationToken cancellationToken)
    {
        var activeKeys = await _session.Query<TemporalKeyDocument>()
            .Where(d => d.Period == period && d.Status == TemporalKeyStatus.Active)
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        return activeKeys.OrderByDescending(k => k.Version).FirstOrDefault();
    }

    /// <summary>
    /// Inserts version 1 of a period's key, or returns the key a concurrent caller stored first.
    /// </summary>
    private async Task<Either<EncinaError, TemporalKeyInfo>> CreateFirstKeyAsync(
        string period,
        CancellationToken cancellationToken)
    {
        var keyMaterial = new byte[DefaultKeySizeInBytes];
        RandomNumberGenerator.Fill(keyMaterial);
        var doc = new TemporalKeyDocument
        {
            Id = TemporalPeriodHelper.FormatKeyId(period, 1),
            Period = period,
            KeyMaterial = keyMaterial,
            Version = 1,
            Status = TemporalKeyStatus.Active,
            CreatedAtUtc = _timeProvider.GetUtcNow()
        };

        var conflict = await TryInsertAsync(doc, cancellationToken).ConfigureAwait(false);

        return conflict is null
            ? await HandOutNewKeyAsync(doc).ConfigureAwait(false)
            : await HandOutStoredKeyAsync(doc, conflict, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Inserts a key document in a session of its own. Returns the conflict when a document with its id already
    /// exists, or <c>null</c> when the document was inserted.
    /// </summary>
    private async Task<Exception?> TryInsertAsync(TemporalKeyDocument doc, CancellationToken cancellationToken)
    {
        await using var writer = OpenTenantSession();
        writer.Insert(doc);
        try
        {
            await writer.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return null;
        }
        catch (Exception ex) when (IsDuplicateKeyConflict(ex))
        {
            return ex;
        }
    }

    /// <summary>
    /// Returns the key this call inserted, unless its period was marked meanwhile. The check and the removal are
    /// not cancelled, so a key is not left behind in a marked period. They use a session of their own, so they see
    /// what is committed whatever isolation level the injected session runs at.
    /// </summary>
    private async Task<Either<EncinaError, TemporalKeyInfo>> HandOutNewKeyAsync(TemporalKeyDocument doc)
    {
        await using var session = OpenTenantSession();
        if (await IsMarkedDestroyedAsync(session, doc.Period, CancellationToken.None).ConfigureAwait(false))
        {
            session.HardDelete(doc);
            await session.SaveChangesAsync(CancellationToken.None).ConfigureAwait(false);
            return Left(MartenAuditErrors.KeyNotFound(doc.Period));
        }

        _logger.LogDebug(
            "Created initial temporal encryption key for period {Period}, version {Version}",
            doc.Period,
            doc.Version);
        return Right(MapToKeyInfo(doc));
    }

    /// <summary>
    /// Returns the key a concurrent caller stored first, unless the period was marked meanwhile.
    /// </summary>
    private async Task<Either<EncinaError, TemporalKeyInfo>> HandOutStoredKeyAsync(
        TemporalKeyDocument rejected,
        Exception conflict,
        CancellationToken cancellationToken)
    {
        // A session of its own, to see what is committed whatever isolation level the injected session runs at.
        await using var session = OpenTenantSession();
        if (await IsMarkedDestroyedAsync(session, rejected.Period, cancellationToken).ConfigureAwait(false))
        {
            return Left(MartenAuditErrors.KeyNotFound(rejected.Period));
        }

        // A soft-deleted document is not loaded, so it is never handed out.
        var stored = await session.LoadAsync<TemporalKeyDocument>(rejected.Id, cancellationToken).ConfigureAwait(false);
        return stored is { Status: TemporalKeyStatus.Active }
            ? Right(MapToKeyInfo(stored))
            : Left(MartenAuditErrors.StoreUnavailable("GetOrCreateKey", conflict));
    }

    /// <summary>
    /// Whether an exception (or one of its inner exceptions) reports that a document with the same id already
    /// exists: Marten's <see cref="DocumentAlreadyExistsException"/> or a PostgreSQL unique violation.
    /// </summary>
    internal static bool IsDuplicateKeyConflict(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is DocumentAlreadyExistsException
                or PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Maps a <see cref="TemporalKeyDocument"/> to a <see cref="TemporalKeyInfo"/> record.
    /// </summary>
    private static TemporalKeyInfo MapToKeyInfo(TemporalKeyDocument doc) => new()
    {
        Period = doc.Period,
        KeyMaterial = doc.KeyMaterial,
        Version = doc.Version,
        Status = doc.Status,
        CreatedAtUtc = doc.CreatedAtUtc
    };
}
