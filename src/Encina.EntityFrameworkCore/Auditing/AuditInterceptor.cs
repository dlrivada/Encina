using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Encina.Diagnostics;
using Encina.DomainModeling;
using Encina.DomainModeling.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Encina.EntityFrameworkCore.Auditing;

/// <summary>
/// EF Core interceptor that automatically populates audit fields on entities implementing
/// <see cref="IAuditableEntity"/> or its granular interfaces.
/// </summary>
/// <remarks>
/// <para>
/// This interceptor is invoked during <c>SavingChanges</c>/<c>SavingChangesAsync</c> (before save)
/// to set audit properties on tracked entities based on their state:
/// <list type="bullet">
/// <item><description><see cref="EntityState.Added"/>: Sets <c>CreatedAtUtc</c> and <c>CreatedBy</c></description></item>
/// <item><description><see cref="EntityState.Modified"/>: Sets <c>ModifiedAtUtc</c> and <c>ModifiedBy</c></description></item>
/// </list>
/// </para>
/// <para>
/// <b>Supported Interfaces</b>: The interceptor supports granular interface composition:
/// <list type="bullet">
/// <item><description><see cref="ICreatedAtUtc"/>: Track creation timestamp only</description></item>
/// <item><description><see cref="ICreatedBy"/>: Track creation user only</description></item>
/// <item><description><see cref="IModifiedAtUtc"/>: Track modification timestamp only</description></item>
/// <item><description><see cref="IModifiedBy"/>: Track modification user only</description></item>
/// <item><description><see cref="IAuditableEntity"/>: Combined interface for all four</description></item>
/// </list>
/// </para>
/// <para>
/// <b>User Resolution</b>: The current user is resolved from <see cref="RequestIdentity.UserId"/>
/// via <see cref="IRequestContextAccessor"/>. If no user context is available, the user properties
/// are left as <c>null</c>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // Registration
/// services.AddEncinaEntityFrameworkCore&lt;AppDbContext&gt;(config =>
/// {
///     config.UseAuditing = true;
/// });
///
/// // Nothing else to wire: the registration attaches the interceptor to the context registered with
/// // AddDbContext, AddDbContextPool or AddDbContextFactory, in any registration order.
///
/// // Entities implementing IAuditableEntity get automatic population
/// public class Order : AuditedAggregateRoot&lt;OrderId&gt;
/// {
///     // CreatedAtUtc, CreatedBy, ModifiedAtUtc, ModifiedBy are auto-populated
/// }
/// </code>
/// </example>
public sealed class AuditInterceptor : SaveChangesInterceptor
{
    private readonly IServiceProvider _serviceProvider;
    private readonly AuditInterceptorOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AuditInterceptor> _logger;
    private readonly IAuditLogStore? _auditLogStore;

    // The pending entries of a save are held per context instance: captured before the save and persisted after it.
    // An AsyncLocal would be lost inside EF Core's CompositeSaveChangesInterceptor (it is async and discards a value
    // first set inside it), and would be shared by every context saving in the same flow. A failed, cancelled or
    // completed save of one context never touches another context's entries (#2477).
    private static readonly ConditionalWeakTable<DbContext, List<PendingAuditEntry>> PendingEntries = new();
    private readonly ConcurrentDictionary<Type, byte> _warnedContextTypes = new();
    private readonly ConcurrentDictionary<Type, byte> _warnedUnacceptedContextTypes = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="AuditInterceptor"/> class.
    /// </summary>
    /// <param name="serviceProvider">The service provider for resolving IRequestContext.</param>
    /// <param name="options">The audit interceptor options.</param>
    /// <param name="timeProvider">The time provider for consistent timestamps.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="auditLogStore">Optional audit log store for persisting detailed audit entries.</param>
    /// <exception cref="ArgumentNullException">Thrown when any required parameter is null.</exception>
    public AuditInterceptor(
        IServiceProvider serviceProvider,
        AuditInterceptorOptions options,
        TimeProvider timeProvider,
        ILogger<AuditInterceptor> logger,
        IAuditLogStore? auditLogStore = null)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _serviceProvider = serviceProvider;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
        _auditLogStore = auditLogStore;
    }

    /// <inheritdoc/>
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        if (_options.Enabled && eventData.Context is not null)
        {
            PopulateAuditFields(eventData.Context);
        }

        if (ShouldCaptureForStore(eventData.Context))
        {
            CaptureChangesForAuditLog(eventData.Context!);
        }

        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc/>
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (_options.Enabled && eventData.Context is not null)
        {
            PopulateAuditFields(eventData.Context);
        }

        if (ShouldCaptureForStore(eventData.Context))
        {
            CaptureChangesForAuditLog(eventData.Context!);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    /// <inheritdoc/>
    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        if (_options.LogChangesToStore)
        {
            PersistAuditEntriesSync(eventData.Context);
        }

        return base.SavedChanges(eventData, result);
    }

    /// <inheritdoc/>
    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        if (_options.LogChangesToStore)
        {
            await PersistAuditEntriesAsync(eventData.Context).ConfigureAwait(false);
        }

        return await base.SavedChangesAsync(eventData, result, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        DiscardPending(eventData.Context);
        base.SaveChangesFailed(eventData);
    }

    /// <inheritdoc/>
    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        DiscardPending(eventData.Context);
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    /// <inheritdoc/>
    public override void SaveChangesCanceled(DbContextEventData eventData)
    {
        DiscardPending(eventData.Context);
        base.SaveChangesCanceled(eventData);
    }

    /// <inheritdoc/>
    public override Task SaveChangesCanceledAsync(
        DbContextEventData eventData,
        CancellationToken cancellationToken = default)
    {
        DiscardPending(eventData.Context);
        return base.SaveChangesCanceledAsync(eventData, cancellationToken);
    }

    // A failed or cancelled save changed nothing in the database, so its entries must not be logged by a later save.
    private static void DiscardPending(DbContext? context)
    {
        if (context is not null)
        {
            PendingEntries.Remove(context);
        }
    }

    /// <summary>
    /// Populates audit fields on all tracked entities based on their state.
    /// </summary>
    /// <param name="context">The DbContext to process.</param>
    private void PopulateAuditFields(DbContext context)
    {
        var identity = GetCurrentRequestContext()?.Identity ?? RequestIdentity.Anonymous;
        var (addedCount, modifiedCount) = PopulateEntries(context, _timeProvider.GetUtcNow().UtcDateTime, identity.UserId);

        if (_options.LogAuditChanges && (addedCount > 0 || modifiedCount > 0))
        {
            Log.AuditFieldsPopulated(_logger, addedCount, modifiedCount, identity.Kind);
        }
    }

    // Populates the creation or modification fields of every added or modified entity.
    private (int Added, int Modified) PopulateEntries(DbContext context, DateTime nowUtc, string? userId)
    {
        var addedCount = 0;
        var modifiedCount = 0;
        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State == EntityState.Added)
            {
                PopulateCreationFields(entry.Entity, nowUtc, userId);
                addedCount++;
            }
            else if (entry.State == EntityState.Modified)
            {
                PopulateModificationFields(entry.Entity, nowUtc, userId);
                modifiedCount++;
            }
        }

        return (addedCount, modifiedCount);
    }

    /// <summary>
    /// Populates creation audit fields on an entity.
    /// </summary>
    /// <param name="entity">The entity to populate.</param>
    /// <param name="nowUtc">The current UTC timestamp.</param>
    /// <param name="userId">The current user ID.</param>
    private void PopulateCreationFields(object entity, DateTime nowUtc, string? userId)
    {
        if (_options.TrackCreatedAt && entity is ICreatedAtUtc createdAtEntity)
        {
            createdAtEntity.CreatedAtUtc = nowUtc;
        }

        if (_options.TrackCreatedBy && entity is ICreatedBy createdByEntity && userId is not null)
        {
            createdByEntity.CreatedBy = userId;
        }
    }

    /// <summary>
    /// Populates modification audit fields on an entity.
    /// </summary>
    /// <param name="entity">The entity to populate.</param>
    /// <param name="nowUtc">The current UTC timestamp.</param>
    /// <param name="userId">The current user ID.</param>
    private void PopulateModificationFields(object entity, DateTime nowUtc, string? userId)
    {
        if (_options.TrackModifiedAt && entity is IModifiedAtUtc modifiedAtEntity)
        {
            modifiedAtEntity.ModifiedAtUtc = nowUtc;
        }

        if (_options.TrackModifiedBy && entity is IModifiedBy modifiedByEntity && userId is not null)
        {
            modifiedByEntity.ModifiedBy = userId;
        }
    }

    /// <summary>
    /// Resolves the ambient request context: the one <c>IEncina.Send/Publish/Stream</c> or
    /// <c>UseEncinaContext()</c> put on the accessor. There is no other source.
    /// </summary>
    /// <returns>The ambient request context, or <c>null</c> if none is available.</returns>
    private IRequestContext? GetCurrentRequestContext()
    {
        try
        {
            return _serviceProvider.GetService<IRequestContextAccessor>()?.RequestContext;
        }
        catch (Exception ex)
        {
            Log.FailedToResolveUserId(_logger, ex.ForLogging());
            return null;
        }
    }

    /// <summary>
    /// Captures entity changes to pending audit entries before save.
    /// </summary>
    /// <param name="context">The DbContext to process.</param>
    private void CaptureChangesForAuditLog(DbContext context)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var requestContext = GetCurrentRequestContext();

        var entries = context.ChangeTracker.Entries()
            .Where(static e => ActionOf(e.State) is not null && e.Entity is not AuditLogEntryEntity)
            .ToList();

        // The entries of this save replace whatever an earlier save of the context left behind (for example a save
        // that a later interceptor aborted before it began): they never accumulate across saves.
        PendingEntries.Remove(context);
        if (entries.Count == 0)
        {
            return;
        }

        var pendingList = PendingEntries.GetOrCreateValue(context);
        foreach (var entry in entries)
        {
            pendingList.Add(ToPendingEntry(entry, ActionOf(entry.State)!.Value, requestContext, nowUtc));
        }
    }

    // crap-exempt: single-question switch — the audit action of each entity state (null: not audited).
    private static AuditAction? ActionOf(EntityState state) => state switch
    {
        EntityState.Added => AuditAction.Created,
        EntityState.Modified => AuditAction.Updated,
        EntityState.Deleted => AuditAction.Deleted,
        _ => null
    };

    // The actor and correlation id come from the ambient request context only.
    private static PendingAuditEntry ToPendingEntry(EntityEntry entry, AuditAction action, IRequestContext? requestContext, DateTime nowUtc) =>
        new(
            entry.Entity.GetType().Name,
            GetEntityId(entry),
            action,
            requestContext?.Identity?.UserId,
            nowUtc,
            action != AuditAction.Created ? SerializeValues(entry.OriginalValues) : null,
            action != AuditAction.Deleted ? SerializeValues(entry.CurrentValues) : null,
            requestContext?.CorrelationId);

    /// <summary>
    /// Gets the entity ID as a string from the entity entry.
    /// </summary>
    /// <param name="entry">The entity entry.</param>
    /// <returns>The entity ID as string.</returns>
    private static string GetEntityId(EntityEntry entry)
    {
        var keyProperties = entry.Metadata.FindPrimaryKey()?.Properties;
        if (keyProperties is null || keyProperties.Count == 0)
        {
            return "(no-key)";
        }

        if (keyProperties.Count == 1)
        {
            var keyValue = entry.Property(keyProperties[0].Name).CurrentValue;
            return keyValue?.ToString() ?? "(null)";
        }

        // Composite key: join values with separator
        var keyValues = keyProperties
            .Select(p => entry.Property(p.Name).CurrentValue?.ToString() ?? "(null)");
        return string.Join("+", keyValues);
    }

    /// <summary>
    /// Serializes property values to JSON.
    /// </summary>
    /// <param name="values">The property values.</param>
    /// <returns>JSON string representation.</returns>
    private static string SerializeValues(PropertyValues values)
    {
        var dict = new Dictionary<string, object?>();
        foreach (var property in values.Properties)
        {
            dict[property.Name] = values[property];
        }
        return JsonSerializer.Serialize(dict);
    }

    /// <summary>
    /// Persists pending audit entries synchronously.
    /// </summary>
    private void PersistAuditEntriesSync(DbContext? context)
    {
        var (store, pendingList) = PrepareToPersist(context);
        if (store is null)
        {
            return;
        }

        var failures = 0;
        foreach (var pending in pendingList)
        {
            try
            {
                // The write happens after the business save is committed, so it is not tied to the caller's token.
                store.LogAsync(ToLogEntry(pending), CancellationToken.None).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                failures++;
                Log.FailedToPersistAuditEntries(_logger, ex.ForLogging());
                DetachFailedAuditEntities(context);
            }
        }

        LogPersisted(pendingList.Count - failures);
    }

    // Takes the pending entries of the context and empties its list before they are stored: the store saves through
    // the same context, which re-enters this interceptor, and an entry still in the list would be stored again.
    private (IAuditLogStore? Store, List<PendingAuditEntry> Pending) PrepareToPersist(DbContext? context)
    {
        if (context is null || !PendingEntries.TryGetValue(context, out var pendingList) || pendingList.Count == 0)
        {
            return (null, []);
        }

        var taken = pendingList.ToList();
        PendingEntries.Remove(context);
        try
        {
            if (HasUnacceptedChanges(context))
            {
                WarnUnacceptedOnce(context);
                return (null, taken);
            }

            return (ResolveStore(context), taken);
        }
        catch (Exception ex)
        {
            Log.FailedToPersistAuditEntries(_logger, ex.ForLogging());
            return (null, taken);
        }
    }

    private static AuditLogEntry ToLogEntry(PendingAuditEntry pending) =>
        new(
            Id: Guid.NewGuid().ToString(),
            EntityType: pending.EntityType,
            EntityId: pending.EntityId,
            Action: pending.Action,
            UserId: pending.UserId,
            TimestampUtc: pending.TimestampUtc,
            OldValues: pending.OldValues,
            NewValues: pending.NewValues,
            CorrelationId: pending.CorrelationId);

    private void WarnUnacceptedOnce(DbContext context)
    {
        if (_warnedUnacceptedContextTypes.TryAdd(context.GetType(), 0))
        {
            Log.AuditLogSkippedForUnacceptedChanges(_logger, context.GetType());
        }
    }

    // A failed audit write leaves its row tracked as Added in the business context, where every later save would
    // retry it; it is detached so the failure stays that one entry's.
    private static void DetachFailedAuditEntities(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        foreach (var failed in context.ChangeTracker.Entries<AuditLogEntryEntity>()
                     .Where(static e => e.State == EntityState.Added)
                     .ToList())
        {
            failed.State = EntityState.Detached;
        }
    }

    private void LogPersisted(int persisted)
    {
        if (_options.LogAuditChanges && persisted > 0)
        {
            Log.AuditEntriesPersisted(_logger, persisted);
        }
    }

    // The changes are captured only when a store can be resolved: serializing every entity of every save for a
    // store that does not exist would be wasted work.
    // A store that cannot be built (a custom store whose constructor throws) never aborts the business save.
    private bool ShouldCaptureForStore(DbContext? context)
    {
        if (!_options.LogChangesToStore || context is null)
        {
            return false;
        }

        try
        {
            return ResolveStore(context) is not null;
        }
        catch (Exception ex)
        {
            Log.FailedToPersistAuditEntries(_logger, ex.ForLogging());
            return false;
        }
    }

    // SaveChanges(acceptAllChangesOnSuccess: false) leaves the saved entities tracked as Added/Modified/Deleted; the
    // store saves through the same context, so it would send them again. Nothing is persisted for such a save
    // (the issue that tracks a proper write is linked in the changelog and the audit page).
    private static bool HasUnacceptedChanges(DbContext context) =>
        context.ChangeTracker.Entries().Any(static e =>
            e.Entity is not AuditLogEntryEntity && e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);

    // The store that receives the rows of a save (#2477, F2):
    //  - a store passed to the constructor wins;
    //  - a custom IAuditLogStore the application registered is used as resolved from the scope the context was
    //    created in, never from the root provider (a scoped store from the root is one long-lived store over a
    //    shared context);
    //  - the built-in store is built over the context BEING SAVED, never over the scope's DbContext, so the rows go
    //    to the database of that context, and nothing else tracked elsewhere is flushed with them. That also covers
    //    pooled and factory contexts, whose options come from the root provider (#5716).
    // When none applies, a warning is logged once per context type and nothing is captured.
    private IAuditLogStore? ResolveStore(DbContext context)
    {
        var store = _auditLogStore ?? ResolveRegisteredOrBuiltIn(context);
        if (store is null && _warnedContextTypes.TryAdd(context.GetType(), 0))
        {
            Log.AuditLogStoreUnavailable(_logger, context.GetType());
        }

        return store;
    }

    private IAuditLogStore? ResolveRegisteredOrBuiltIn(DbContext context)
    {
        var provider = ApplicationProviderOf(context);
        var isRoot = ReferenceEquals(provider, _serviceProvider);
        var registered = isRoot ? null : provider.GetService<IAuditLogStore>();
        if (registered is not null and not AuditLogStoreEF)
        {
            return registered;
        }

        return IsBuiltInRegistered(registered, isRoot) && MapsAuditLog(context) ? new AuditLogStoreEF(context) : null;
    }

    private IServiceProvider ApplicationProviderOf(DbContext context) =>
        context.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>()?.ApplicationServiceProvider
        ?? _serviceProvider;

    private bool IsBuiltInRegistered(IAuditLogStore? registered, bool isRoot) =>
        registered is AuditLogStoreEF
        || (isRoot && _serviceProvider.GetService<AuditLogStoreEFRegistration>() is not null);

    private static bool MapsAuditLog(DbContext context) =>
        context.Model.FindEntityType(typeof(AuditLogEntryEntity)) is not null;

    /// <summary>
    /// Persists pending audit entries asynchronously.
    /// </summary>
    /// <param name="context">The context that was saved.</param>
    private async Task PersistAuditEntriesAsync(DbContext? context)
    {
        var (store, pendingList) = PrepareToPersist(context);
        if (store is null)
        {
            return;
        }

        var failures = 0;
        foreach (var pending in pendingList)
        {
            try
            {
                // The write happens after the business save is committed, so it is not tied to the caller's token.
                await store.LogAsync(ToLogEntry(pending), CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                failures++;
                Log.FailedToPersistAuditEntries(_logger, ex.ForLogging());
                DetachFailedAuditEntities(context);
            }
        }

        LogPersisted(pendingList.Count - failures);
    }

    /// <summary>
    /// Represents a pending audit entry captured before save.
    /// </summary>
    private sealed record PendingAuditEntry(
        string EntityType,
        string EntityId,
        AuditAction Action,
        string? UserId,
        DateTime TimestampUtc,
        string? OldValues,
        string? NewValues,
        string? CorrelationId);
}

/// <summary>
/// High-performance logging for the audit interceptor using LoggerMessage.
/// </summary>
internal static partial class Log
{
    [LoggerMessage(
        EventId = 20150,
        Level = LogLevel.Debug,
        Message = "Audit fields populated: {AddedCount} added, {ModifiedCount} modified by a {IdentityKind} identity")]
    public static partial void AuditFieldsPopulated(
        ILogger logger,
        int addedCount,
        int modifiedCount,
        IdentityKind identityKind);

    [LoggerMessage(
        EventId = 20151,
        Level = LogLevel.Warning,
        Message = "Failed to resolve user ID for audit tracking")]
    public static partial void FailedToResolveUserId(ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 20152,
        Level = LogLevel.Debug,
        Message = "Audit entries persisted: {Count} entries logged to store")]
    public static partial void AuditEntriesPersisted(ILogger logger, int count);

    [LoggerMessage(
        EventId = 20153,
        Level = LogLevel.Error,
        Message = "Failed to persist audit entries to store")]
    public static partial void FailedToPersistAuditEntries(ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 20176,
        Level = LogLevel.Warning,
        Message = "No audit log store can be used for {ContextType}: LogChangesToStore is enabled but no IAuditLogStore is registered, or the context does not map AuditLogEntryEntity, so no audit log rows are written for it")]
    public static partial void AuditLogStoreUnavailable(ILogger logger, Type contextType);

    [LoggerMessage(
        EventId = 20177,
        Level = LogLevel.Warning,
        Message = "Audit log rows skipped for {ContextType}: the save did not accept its changes (acceptAllChangesOnSuccess: false), so writing the rows through the same context would send them again")]
    public static partial void AuditLogSkippedForUnacceptedChanges(ILogger logger, Type contextType);
}
