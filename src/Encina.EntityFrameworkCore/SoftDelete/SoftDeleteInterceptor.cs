using Encina.Diagnostics;
using Encina.DomainModeling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Encina.EntityFrameworkCore.SoftDelete;

/// <summary>
/// EF Core interceptor that converts delete operations to soft deletes for entities implementing
/// <see cref="ISoftDeletableEntity"/>.
/// </summary>
/// <remarks>
/// <para>
/// This interceptor is invoked during <c>SavingChanges</c>/<c>SavingChangesAsync</c> (before save)
/// to convert delete operations on soft-deletable entities:
/// <list type="bullet">
/// <item><description><see cref="EntityState.Deleted"/>: Converted to <see cref="EntityState.Modified"/> with <c>IsDeleted = true</c></description></item>
/// </list>
/// </para>
/// <para>
/// <b>Supported Interfaces</b>: The interceptor only processes entities implementing
/// <see cref="ISoftDeletableEntity"/> (with public setters). Entities implementing only
/// <see cref="ISoftDeletable"/> (getter-only) should handle soft delete via domain methods.
/// </para>
/// <para>
/// <b>User Resolution</b>: The current user is resolved from <see cref="RequestIdentity.UserId"/>
/// via the service provider. If no user context is available, the <c>DeletedBy</c> property
/// is left as <c>null</c>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // Registration
/// services.AddEncinaEntityFrameworkCore&lt;AppDbContext&gt;(config =>
/// {
///     config.UseSoftDelete = true;
/// });
///
/// // Entities implementing ISoftDeletableEntity get automatic soft delete
/// public class Order : FullyAuditedAggregateRoot&lt;OrderId&gt;
/// {
///     // ISoftDeletableEntity properties are inherited and auto-populated on delete
/// }
///
/// // Usage - delete is converted to soft delete
/// context.Orders.Remove(order);
/// await context.SaveChangesAsync(); // IsDeleted = true, DeletedAtUtc = now, DeletedBy = userId
/// </code>
/// </example>
public sealed class SoftDeleteInterceptor : SaveChangesInterceptor
{
    private readonly IServiceProvider _serviceProvider;
    private readonly SoftDeleteInterceptorOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<SoftDeleteInterceptor> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SoftDeleteInterceptor"/> class.
    /// </summary>
    /// <param name="serviceProvider">The service provider for resolving IRequestContext.</param>
    /// <param name="options">The soft delete interceptor options.</param>
    /// <param name="timeProvider">The time provider for consistent timestamps.</param>
    /// <param name="logger">The logger.</param>
    /// <exception cref="ArgumentNullException">Thrown when any required parameter is null.</exception>
    public SoftDeleteInterceptor(
        IServiceProvider serviceProvider,
        SoftDeleteInterceptorOptions options,
        TimeProvider timeProvider,
        ILogger<SoftDeleteInterceptor> logger)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _serviceProvider = serviceProvider;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc/>
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        if (_options.Enabled && eventData.Context is not null)
        {
            ConvertToSoftDelete(eventData.Context);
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
            ConvertToSoftDelete(eventData.Context);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    /// <summary>
    /// Converts delete operations to soft deletes for entities implementing <see cref="ISoftDeletableEntity"/>.
    /// </summary>
    /// <param name="context">The DbContext to process.</param>
    private void ConvertToSoftDelete(DbContext context)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var identity = GetCurrentIdentity();

        var deletedEntries = context.ChangeTracker.Entries()
            .Where(static e => e.State == EntityState.Deleted && e.Entity is ISoftDeletableEntity)
            .ToList();

        foreach (var entry in deletedEntries)
        {
            MarkSoftDeleted(entry, nowUtc, identity.UserId);
        }

        RestoreOwnedDependents(context, deletedEntries);

        if (_options.LogSoftDeletes && deletedEntries.Count > 0)
        {
            Log.SoftDeleteConverted(_logger, deletedEntries.Count, identity.Kind);
        }
    }

    // The owned types of a soft-deleted aggregate are deleted with it by EF Core, which would erase their columns
    // (or fail on a required one) while the owner row stays: they return to their previous state, so their columns are
    // kept and only the owner carries the deleted flag. Nested owned types follow their owner in turn. Entities of
    // OTHER types that EF Core cascades to are not touched (documented in docs/features/soft-delete.md).
    // The tracker is scanned once; the owned entries are then reached by walking down from each soft-deleted owner,
    // matching dependents by reference (value objects are equal by value, so two owners can hold equal ones).
    private static void RestoreOwnedDependents(DbContext context, List<EntityEntry> softDeletedOwners)
    {
        if (softDeletedOwners.Count == 0)
        {
            return;
        }

        var ownedDeleted = context.ChangeTracker.Entries()
            .Where(static e => e.State == EntityState.Deleted && e.Metadata.IsOwned())
            .ToDictionary(static e => e.Entity, ReferenceEqualityComparer.Instance);

        var pending = new Queue<EntityEntry>(softDeletedOwners);
        while (ownedDeleted.Count > 0 && pending.TryDequeue(out var owner))
        {
            RestoreDependentsOf(owner, ownedDeleted, pending);
        }
    }

    private static void RestoreDependentsOf(
        EntityEntry owner,
        Dictionary<object, EntityEntry> ownedDeleted,
        Queue<EntityEntry> pending)
    {
        foreach (var dependent in OwnedValuesOf(owner))
        {
            if (ownedDeleted.Remove(dependent, out var entry))
            {
                entry.State = EntityState.Unchanged;
                pending.Enqueue(entry);
            }
        }
    }

    private static IEnumerable<object> OwnedValuesOf(EntityEntry owner) =>
        owner.Navigations
            .Where(static n => n.Metadata.TargetEntityType.IsOwned())
            .SelectMany(static n => ValuesOf(n.CurrentValue));

    private static IEnumerable<object> ValuesOf(object? value) =>
        value switch
        {
            null => [],
            IEnumerable<object> items => items,
            _ => [value]
        };

    // Sets the soft-delete fields and turns the physical delete into an update.
    private void MarkSoftDeleted(EntityEntry entry, DateTime nowUtc, string? userId)
    {
        var trackDeletedBy = _options.TrackDeletedBy && userId is not null;
        var entity = (ISoftDeletableEntity)entry.Entity;
        entity.IsDeleted = true;
        if (_options.TrackDeletedAt)
        {
            entity.DeletedAtUtc = nowUtc;
        }

        if (trackDeletedBy)
        {
            entity.DeletedBy = userId;
        }

        // Only the soft-delete properties are written: marking the whole entry Modified would overwrite every column
        // of a stub entity (Remove(new Order { Id = id })) with its defaults.
        entry.State = EntityState.Unchanged;
        MarkModified(entry, nameof(ISoftDeletableEntity.IsDeleted), true);
        MarkModified(entry, nameof(ISoftDeletableEntity.DeletedAtUtc), _options.TrackDeletedAt);
        MarkModified(entry, nameof(ISoftDeletableEntity.DeletedBy), trackDeletedBy);
    }

    private static void MarkModified(EntityEntry entry, string propertyName, bool tracked)
    {
        var property = tracked ? entry.Properties.FirstOrDefault(p => p.Metadata.Name == propertyName) : null;
        if (property is not null)
        {
            property.IsModified = true;
        }
    }

    /// <summary>
    /// Resolves the caller identity from the ambient request context (the one
    /// <c>IEncina.Send/Publish/Stream</c> or <c>UseEncinaContext()</c> put on the accessor).
    /// </summary>
    /// <returns>The caller identity; the anonymous identity when none is available.</returns>
    private RequestIdentity GetCurrentIdentity()
    {
        try
        {
            var context = _serviceProvider.GetService<IRequestContextAccessor>()?.RequestContext;
            return context?.Identity ?? RequestIdentity.Anonymous;
        }
        catch (Exception ex)
        {
            Log.FailedToResolveUserId(_logger, ex.ForLogging());
            return RequestIdentity.Anonymous;
        }
    }
}

/// <summary>
/// High-performance logging for the soft delete interceptor using LoggerMessage.
/// </summary>
internal static partial class Log
{
    [LoggerMessage(
        EventId = 20200,
        Level = LogLevel.Debug,
        Message = "Soft delete converted: {SoftDeletedCount} entities soft-deleted by a {IdentityKind} identity")]
    public static partial void SoftDeleteConverted(
        ILogger logger,
        int softDeletedCount,
        IdentityKind identityKind);

    [LoggerMessage(
        EventId = 20201,
        Level = LogLevel.Warning,
        Message = "Failed to resolve user ID for soft delete tracking")]
    public static partial void FailedToResolveUserId(ILogger logger, Exception exception);
}
