using System.Reflection;
using Encina.Diagnostics;
using LanguageExt;
using Marten;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using static LanguageExt.Prelude;

namespace Encina.Marten.Projections;

/// <summary>
/// Dispatches events to inline projections for immediate read model updates.
/// </summary>
/// <remarks>
/// <para>
/// Inline projections are processed synchronously during command execution.
/// This ensures read models are immediately consistent with the event stream.
/// </para>
/// <para>
/// <b>Trade-offs</b>:
/// <list type="bullet">
/// <item><description><b>Pros</b>: Immediate consistency, simpler mental model</description></item>
/// <item><description><b>Cons</b>: Increased command latency, coupled failure modes</description></item>
/// </list>
/// </para>
/// </remarks>
public interface IInlineProjectionDispatcher
{
    /// <summary>
    /// Applies an event to all registered projections that handle it.
    /// </summary>
    /// <param name="domainEvent">The event to apply.</param>
    /// <param name="context">The projection context.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Unit on success; otherwise, an error.</returns>
    Task<Either<EncinaError, Unit>> DispatchAsync(
        object domainEvent,
        ProjectionContext context,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies multiple events to all registered projections.
    /// </summary>
    /// <param name="events">The events with their contexts.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Unit on success; otherwise, an error.</returns>
    Task<Either<EncinaError, Unit>> DispatchManyAsync(
        IEnumerable<(object Event, ProjectionContext Context)> events,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Marten-based implementation of the inline projection dispatcher.
/// </summary>
public sealed class MartenInlineProjectionDispatcher : IInlineProjectionDispatcher
{
    // The read model type is only known at runtime, so the generic session calls go through
    // these private helpers. Looking the methods up on our own type is deliberate: the Marten
    // members (LoadAsync, Store, Delete) live on base interfaces of IDocumentSession, which
    // Type.GetMethod does not search on an interface type.
    private const BindingFlags HelperBinding = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly MethodInfo LoadHelper = typeof(MartenInlineProjectionDispatcher).GetMethod(nameof(LoadReadModelCoreAsync), HelperBinding)!;
    private static readonly MethodInfo StoreHelper = typeof(MartenInlineProjectionDispatcher).GetMethod(nameof(StoreReadModelCoreAsync), HelperBinding)!;
    private static readonly MethodInfo DeleteHelper = typeof(MartenInlineProjectionDispatcher).GetMethod(nameof(DeleteReadModelCoreAsync), HelperBinding)!;

    private readonly IDocumentSession _session;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<MartenInlineProjectionDispatcher> _logger;
    private readonly ProjectionRegistry _registry;

    /// <summary>
    /// Initializes a new instance of the <see cref="MartenInlineProjectionDispatcher"/> class.
    /// </summary>
    /// <param name="session">The Marten document session.</param>
    /// <param name="serviceProvider">The service provider for resolving projections.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="registry">The projection registry.</param>
    public MartenInlineProjectionDispatcher(
        IDocumentSession session,
        IServiceProvider serviceProvider,
        ILogger<MartenInlineProjectionDispatcher> logger,
        ProjectionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(registry);

        _session = session;
        _serviceProvider = serviceProvider;
        _logger = logger;
        _registry = registry;
    }

    /// <inheritdoc />
    public async Task<Either<EncinaError, Unit>> DispatchAsync(
        object domainEvent,
        ProjectionContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        ArgumentNullException.ThrowIfNull(context);

        var eventType = domainEvent.GetType();
        var registrations = _registry.GetProjectionsForEvent(eventType);

        foreach (var registration in registrations)
        {
            var result = await ApplyEventToProjectionAsync(
                domainEvent,
                eventType,
                context,
                registration,
                cancellationToken).ConfigureAwait(false);

            if (result.IsLeft)
            {
                return result;
            }
        }

        return Right<EncinaError, Unit>(Unit.Default); // NOSONAR S6966: LanguageExt Right is a pure function
    }

    /// <inheritdoc />
    public async Task<Either<EncinaError, Unit>> DispatchManyAsync(
        IEnumerable<(object Event, ProjectionContext Context)> events,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(events);

        foreach (var (eventData, context) in events)
        {
            var result = await DispatchAsync(eventData, context, cancellationToken)
                .ConfigureAwait(false);

            if (result.IsLeft)
            {
                return result;
            }
        }

        return Right<EncinaError, Unit>(Unit.Default); // NOSONAR S6966: LanguageExt Right is a pure function
    }

    private async Task<Either<EncinaError, Unit>> ApplyEventToProjectionAsync(
        object @event,
        Type eventType,
        ProjectionContext context,
        ProjectionRegistration registration,
        CancellationToken cancellationToken)
    {
        try
        {
            var projectionName = registration.ProjectionName;
            ProjectionLog.DispatchingEvent(_logger, eventType.Name, projectionName);

            // Get the projection instance
            var projection = _serviceProvider.GetRequiredService(registration.ProjectionType);

            // Load existing read model if it exists
            var existingReadModel = await LoadReadModelAsync(
                registration.ReadModelType,
                context.StreamId,
                cancellationToken).ConfigureAwait(false);

            // Determine if this is a create, update, or delete operation
            var handlerInfo = registration.GetHandlerInfo(eventType);

            if (handlerInfo == null)
            {
                ProjectionLog.NoHandlerForEvent(_logger, eventType.Name, projectionName);
                return Right<EncinaError, Unit>(Unit.Default); // NOSONAR S6966: LanguageExt Right is a pure function
            }

            var (resultReadModel, shouldDelete) = EvaluateHandler(
                handlerInfo.Value, projection, @event, existingReadModel, context, registration, eventType);

            // Persist the changes
            await PersistAsync(resultReadModel, shouldDelete, registration, context, cancellationToken)
                .ConfigureAwait(false);

            return Right<EncinaError, Unit>(Unit.Default); // NOSONAR S6966: LanguageExt Right is a pure function
        }
        catch (Exception ex)
        {
            ProjectionLog.ErrorApplyingEvent(_logger, ex.ForLogging(), eventType.Name, registration.ProjectionName);

            return Left<EncinaError, Unit>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.FromException(
                    ProjectionErrorCodes.ApplyFailed,
                    ErrorCategory.Internal,
                    ex,
                    $"Failed to apply event {eventType.Name} to projection {registration.ProjectionName}."));
        }
    }

    /// <summary>
    /// Runs the handler of the event and returns the read model to store and whether the stored one
    /// must be deleted; <c>(null, false)</c> means there is nothing to persist.
    /// </summary>
    private (object? ResultReadModel, bool ShouldDelete) EvaluateHandler(
        ProjectionHandlerInfo handlerInfo,
        object projection,
        object @event,
        object? existingReadModel,
        ProjectionContext context,
        ProjectionRegistration registration,
        Type eventType)
    {
        switch (handlerInfo.HandlerType)
        {
            case ProjectionHandlerType.Creator:
                return (CreateReadModel(handlerInfo, projection, @event, existingReadModel, context, registration, eventType), false);

            case ProjectionHandlerType.Handler:
                return (ApplyToReadModel(handlerInfo, projection, @event, existingReadModel, context, registration, eventType), false);

            case ProjectionHandlerType.Deleter:
                return (null, ShouldDeleteReadModel(handlerInfo, projection, @event, existingReadModel, context, registration, eventType));

            default:
                return (null, false);
        }
    }

    private object? CreateReadModel(
        ProjectionHandlerInfo handlerInfo,
        object projection,
        object @event,
        object? existingReadModel,
        ProjectionContext context,
        ProjectionRegistration registration,
        Type eventType)
    {
        if (existingReadModel != null)
        {
            // Already exists, skip creation
            return null;
        }

        var created = handlerInfo.InvokeCreate(projection, @event, context);
        ProjectionLog.CreatedReadModel(_logger, registration.ReadModelType.Name, context.StreamId, eventType.Name);
        return created;
    }

    private object? ApplyToReadModel(
        ProjectionHandlerInfo handlerInfo,
        object projection,
        object @event,
        object? existingReadModel,
        ProjectionContext context,
        ProjectionRegistration registration,
        Type eventType)
    {
        if (existingReadModel == null)
        {
            // No existing read model, nothing to update
            return null;
        }

        var updated = handlerInfo.InvokeApply(projection, @event, existingReadModel, context);
        ProjectionLog.AppliedEvent(_logger, eventType.Name, registration.ReadModelType.Name, context.StreamId);
        return updated;
    }

    private bool ShouldDeleteReadModel(
        ProjectionHandlerInfo handlerInfo,
        object projection,
        object @event,
        object? existingReadModel,
        ProjectionContext context,
        ProjectionRegistration registration,
        Type eventType)
    {
        if (existingReadModel == null || !handlerInfo.InvokeShouldDelete(projection, @event, existingReadModel, context))
        {
            return false;
        }

        ProjectionLog.DeletedReadModelFromEvent(_logger, registration.ReadModelType.Name, context.StreamId, eventType.Name);
        return true;
    }

    private async Task PersistAsync(
        object? resultReadModel,
        bool shouldDelete,
        ProjectionRegistration registration,
        ProjectionContext context,
        CancellationToken cancellationToken)
    {
        if (shouldDelete)
        {
            await DeleteReadModelAsync(registration.ReadModelType, context.StreamId, cancellationToken)
                .ConfigureAwait(false);
        }
        else if (resultReadModel != null)
        {
            await StoreReadModelAsync(resultReadModel, cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private Task<object?> LoadReadModelAsync(
        Type readModelType,
        Guid id,
        CancellationToken cancellationToken)
    {
        return (Task<object?>)LoadHelper.MakeGenericMethod(readModelType).Invoke(this, [id, cancellationToken])!;
    }

    private Task StoreReadModelAsync(object readModel, CancellationToken cancellationToken)
    {
        return (Task)StoreHelper.MakeGenericMethod(readModel.GetType()).Invoke(this, [readModel, cancellationToken])!;
    }

    private Task DeleteReadModelAsync(Type readModelType, Guid id, CancellationToken cancellationToken)
    {
        return (Task)DeleteHelper.MakeGenericMethod(readModelType).Invoke(this, [id, cancellationToken])!;
    }

    private async Task<object?> LoadReadModelCoreAsync<TReadModel>(Guid id, CancellationToken cancellationToken)
        where TReadModel : class
    {
        return await _session.LoadAsync<TReadModel>(id, cancellationToken).ConfigureAwait(false);
    }

    private async Task StoreReadModelCoreAsync<TReadModel>(TReadModel readModel, CancellationToken cancellationToken)
        where TReadModel : class
    {
        _session.Store(readModel);
        await _session.SaveChangesOrEjectAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task DeleteReadModelCoreAsync<TReadModel>(Guid id, CancellationToken cancellationToken)
        where TReadModel : class
    {
        _session.Delete<TReadModel>(id);
        await _session.SaveChangesOrEjectAsync(cancellationToken).ConfigureAwait(false);
    }
}
