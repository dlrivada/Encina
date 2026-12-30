using System.Reflection;
using Marten;
using Microsoft.Extensions.Logging;

namespace Encina.Marten.Projections;

/// <summary>
/// Applies one event to its read-model row: loads the row, runs the create, update or delete handler
/// of the projection and queues the resulting operation on the session. It never saves; the caller
/// decides when to commit.
/// </summary>
/// <remarks>
/// A caller that applies several events before saving creates the applier with
/// <c>trackQueuedRows</c>, so that a later event of the same row sees the queued state: a
/// lightweight session loads from the database and does not return queued operations. Such an
/// instance lives as long as the unit of work it feeds, and serves one read-model type because the
/// queued rows are keyed by <see cref="Guid"/> alone.
/// </remarks>
internal sealed class ReadModelEventApplier
{
    // The read model type is only known at runtime, so the generic session calls go through
    // these private helpers. Looking the methods up on our own type is deliberate: the Marten
    // members (LoadAsync, Store, Delete) live on base interfaces of IDocumentSession, which
    // Type.GetMethod does not search on an interface type.
    private const BindingFlags HelperBinding = BindingFlags.Static | BindingFlags.NonPublic;
    private static readonly MethodInfo LoadHelper = typeof(ReadModelEventApplier).GetMethod(nameof(LoadCoreAsync), HelperBinding)!;
    private static readonly MethodInfo StoreHelper = typeof(ReadModelEventApplier).GetMethod(nameof(StoreCore), HelperBinding)!;
    private static readonly MethodInfo DeleteHelper = typeof(ReadModelEventApplier).GetMethod(nameof(DeleteCore), HelperBinding)!;

    private readonly ILogger _logger;

    // Rows queued and not yet saved, by read model id; a null value is a queued delete.
    private readonly Dictionary<Guid, object?>? _queuedRows;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReadModelEventApplier"/> class.
    /// </summary>
    /// <param name="logger">The logger of the caller.</param>
    /// <param name="trackQueuedRows">
    /// Whether to remember the queued rows, for a caller that does not save after every event.
    /// </param>
    public ReadModelEventApplier(ILogger logger, bool trackQueuedRows = false)
    {
        ArgumentNullException.ThrowIfNull(logger);

        _logger = logger;
        _queuedRows = trackQueuedRows ? [] : null;
    }

    /// <summary>
    /// Applies the event to the read-model row of its stream.
    /// </summary>
    /// <param name="session">The session that loads the row and receives the queued operation.</param>
    /// <param name="projection">The projection instance.</param>
    /// <param name="domainEvent">The event to apply.</param>
    /// <param name="context">The projection context.</param>
    /// <param name="registration">The registration of the projection.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> when a store or delete was queued; otherwise, <c>false</c>.</returns>
    public async Task<bool> ApplyAsync(
        IDocumentSession session,
        object projection,
        object domainEvent,
        ProjectionContext context,
        ProjectionRegistration registration,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(projection);
        ArgumentNullException.ThrowIfNull(domainEvent);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(registration);

        var eventType = domainEvent.GetType();

        var existing = await LoadAsync(session, registration.ReadModelType, context.StreamId, cancellationToken)
            .ConfigureAwait(false);

        var handlerInfo = registration.GetHandlerInfo(eventType);

        if (handlerInfo == null)
        {
            ProjectionLog.NoHandlerForEvent(_logger, eventType.Name, registration.ProjectionName);
            return false;
        }

        switch (handlerInfo.Value.HandlerType)
        {
            case ProjectionHandlerType.Creator:
                return QueueStore(session, Create(handlerInfo.Value, projection, domainEvent, existing, context, registration));

            case ProjectionHandlerType.Handler:
                return QueueStore(session, Update(handlerInfo.Value, projection, domainEvent, existing, context, registration));

            case ProjectionHandlerType.Deleter:
                return ShouldDelete(handlerInfo.Value, projection, domainEvent, existing, context, registration)
                    && QueueDelete(session, registration.ReadModelType, context.StreamId);

            default:
                return false;
        }
    }

    private object? Create(
        ProjectionHandlerInfo handlerInfo,
        object projection,
        object domainEvent,
        object? existing,
        ProjectionContext context,
        ProjectionRegistration registration)
    {
        if (existing != null)
        {
            // Already exists, skip creation
            return null;
        }

        var created = handlerInfo.InvokeCreate(projection, domainEvent, context);
        ProjectionLog.CreatedReadModel(_logger, registration.ReadModelType.Name, context.StreamId, domainEvent.GetType().Name);
        return created;
    }

    private object? Update(
        ProjectionHandlerInfo handlerInfo,
        object projection,
        object domainEvent,
        object? existing,
        ProjectionContext context,
        ProjectionRegistration registration)
    {
        if (existing == null)
        {
            // No existing read model, nothing to update
            return null;
        }

        var updated = handlerInfo.InvokeApply(projection, domainEvent, existing, context);
        ProjectionLog.AppliedEvent(_logger, domainEvent.GetType().Name, registration.ReadModelType.Name, context.StreamId);
        return updated;
    }

    private bool ShouldDelete(
        ProjectionHandlerInfo handlerInfo,
        object projection,
        object domainEvent,
        object? existing,
        ProjectionContext context,
        ProjectionRegistration registration)
    {
        if (existing == null || !handlerInfo.InvokeShouldDelete(projection, domainEvent, existing, context))
        {
            return false;
        }

        ProjectionLog.DeletedReadModelFromEvent(_logger, registration.ReadModelType.Name, context.StreamId, domainEvent.GetType().Name);
        return true;
    }

    private async Task<object?> LoadAsync(
        IQuerySession session,
        Type readModelType,
        Guid id,
        CancellationToken cancellationToken)
    {
        if (_queuedRows != null && _queuedRows.TryGetValue(id, out var queued))
        {
            return queued;
        }

        var load = (Task<object?>)LoadHelper.MakeGenericMethod(readModelType).Invoke(null, [session, id, cancellationToken])!;
        return await load.ConfigureAwait(false);
    }

    private bool QueueStore(IDocumentOperations operations, object? readModel)
    {
        if (readModel == null)
        {
            return false;
        }

        StoreHelper.MakeGenericMethod(readModel.GetType())
            .Invoke(null, BindingFlags.DoNotWrapExceptions, null, [operations, readModel], null);

        if (_queuedRows != null)
        {
            _queuedRows[((IReadModel)readModel).Id] = readModel;
        }

        return true;
    }

    private bool QueueDelete(IDocumentOperations operations, Type readModelType, Guid id)
    {
        DeleteHelper.MakeGenericMethod(readModelType)
            .Invoke(null, BindingFlags.DoNotWrapExceptions, null, [operations, id], null);

        if (_queuedRows != null)
        {
            _queuedRows[id] = null;
        }

        return true;
    }

    private static async Task<object?> LoadCoreAsync<TReadModel>(IQuerySession session, Guid id, CancellationToken cancellationToken)
        where TReadModel : class
    {
        return await session.LoadAsync<TReadModel>(id, cancellationToken).ConfigureAwait(false);
    }

    private static void StoreCore<TReadModel>(IDocumentOperations operations, TReadModel readModel)
        where TReadModel : class
    {
        operations.Store(readModel);
    }

    private static void DeleteCore<TReadModel>(IDocumentOperations operations, Guid id)
        where TReadModel : class
    {
        operations.Delete<TReadModel>(id);
    }
}
