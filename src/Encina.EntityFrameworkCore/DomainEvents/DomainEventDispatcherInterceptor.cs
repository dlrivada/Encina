using System.Diagnostics.CodeAnalysis;
using Encina.Diagnostics;
using Encina.DomainModeling;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Encina.EntityFrameworkCore.DomainEvents;

/// <summary>
/// EF Core interceptor that automatically dispatches domain events after SaveChanges completes.
/// </summary>
/// <remarks>
/// <para>
/// This interceptor collects domain events from the tracked entries that implement
/// <see cref="IAggregateRoot"/> (in practice, subclasses of <see cref="AggregateRoot{TId}"/>) and dispatches them
/// through <see cref="IEncina"/> after <c>SaveChanges</c> has persisted the changes.
/// </para>
/// <para>
/// An entity that derives from <see cref="Entity{TId}"/> but is not an aggregate root is not read, so events it
/// raises are never dispatched. Raise them on the aggregate root that owns the entity.
/// </para>
/// <para>
/// <b>Limit</b>: the dispatch happens in <c>SavedChangesAsync</c>, which runs before an explicit transaction
/// (the one <c>TransactionPipelineBehavior</c> or <c>UnitOfWorkEF</c> opened) commits. When that transaction
/// later rolls back, the events were already published. Handlers must not assume the state is committed;
/// for events that must follow the commit, use the transactional outbox.
/// </para>
/// <para>
/// <b>Event Dispatch Order</b>:
/// <list type="number">
/// <item><description>SaveChanges is called on the DbContext</description></item>
/// <item><description>Database changes are persisted</description></item>
/// <item><description>This interceptor is invoked in <c>SavedChangesAsync</c></description></item>
/// <item><description>Domain events are collected from all tracked aggregate roots</description></item>
/// <item><description>Each event is published via <see cref="IEncina.Publish{TNotification}(TNotification, CancellationToken)"/></description></item>
/// <item><description>Events are cleared from the aggregate roots (if <see cref="DomainEventDispatcherOptions.ClearEventsAfterDispatch"/> is true)</description></item>
/// </list>
/// </para>
/// <para>
/// <b>Why After SaveChanges?</b>: Events should only be dispatched after the aggregate state
/// has been successfully persisted. If dispatched before, and the save fails, subscribers
/// would act on changes that never actually happened.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // Register the interceptor
/// services.AddEncinaEntityFrameworkCore&lt;AppDbContext&gt;(config =>
/// {
///     config.UseDomainEvents = true;
/// });
///
/// // In your DbContext
/// public class AppDbContext : DbContext
/// {
///     protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
///     {
///         // Interceptor is added automatically via AddInterceptors
///     }
/// }
///
/// // In your aggregate
/// public class Order : AggregateRoot&lt;OrderId&gt;
/// {
///     public void Place()
///     {
///         Status = OrderStatus.Placed;
///         RaiseDomainEvent(new OrderPlacedEvent(Id));
///     }
/// }
///
/// // The event is published automatically after SaveChangesAsync
/// await dbContext.SaveChangesAsync();
/// </code>
/// </example>
public sealed class DomainEventDispatcherInterceptor : SaveChangesInterceptor
{
    private readonly IServiceProvider _serviceProvider;
    private readonly DomainEventDispatcherOptions _options;
    private readonly ILogger<DomainEventDispatcherInterceptor> _logger;

    /// <summary>
    /// Thread-safe storage for domain events collected before save operations.
    /// Uses AsyncLocal to ensure events are isolated per async context/thread.
    /// </summary>
    private static readonly AsyncLocal<List<IDomainEvent>?> _pendingEvents = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="DomainEventDispatcherInterceptor"/> class.
    /// </summary>
    /// <param name="serviceProvider">The service provider for resolving IEncina.</param>
    /// <param name="options">The dispatcher options.</param>
    /// <param name="logger">The logger.</param>
    /// <exception cref="ArgumentNullException">Thrown when any parameter is null.</exception>
    public DomainEventDispatcherInterceptor(
        IServiceProvider serviceProvider,
        DomainEventDispatcherOptions options,
        ILogger<DomainEventDispatcherInterceptor> logger)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _serviceProvider = serviceProvider;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc/>
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        if (_options.Enabled && _options.CollectEventsBeforeSave && eventData.Context is not null)
        {
            CollectEventsFromChangeTracker(eventData.Context);
        }

        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc/>
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (_options.Enabled && _options.CollectEventsBeforeSave && eventData.Context is not null)
        {
            CollectEventsFromChangeTracker(eventData.Context);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    /// <inheritdoc/>
    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        if (_options.Enabled && eventData.Context is not null)
        {
            try
            {
                // Block on async to maintain sync signature
                DispatchDomainEventsAsync(eventData.Context, CancellationToken.None)
                    .ConfigureAwait(false)
                    .GetAwaiter()
                    .GetResult();
            }
            finally
            {
                // Always clear pending events to prevent leakage
                ClearPendingEvents();
            }
        }

        return base.SavedChanges(eventData, result);
    }

    /// <inheritdoc/>
    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        if (_options.Enabled && eventData.Context is not null)
        {
            try
            {
                await DispatchDomainEventsAsync(eventData.Context, cancellationToken)
                    .ConfigureAwait(false);
            }
            finally
            {
                // Always clear pending events to prevent leakage
                ClearPendingEvents();
            }
        }

        return await base.SavedChangesAsync(eventData, result, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Collects domain events from all tracked aggregate roots and stores them for later dispatch.
    /// </summary>
    /// <param name="context">The DbContext to collect events from.</param>
    private void CollectEventsFromChangeTracker(Microsoft.EntityFrameworkCore.DbContext context)
    {
        var events = context.ChangeTracker
            .Entries<IAggregateRoot>()
            .Where(e => e.Entity.DomainEvents.Count > 0)
            .SelectMany(e => e.Entity.DomainEvents)
            .ToList();

        if (events.Count > 0)
        {
            _pendingEvents.Value = events;
            Log.PreSaveEventCollected(_logger, events.Count);
        }
    }

    /// <summary>
    /// Gets the pending events, either from pre-collection or from the change tracker.
    /// </summary>
    /// <param name="context">The DbContext to get events from.</param>
    /// <returns>A tuple containing the events to dispatch and the entities to clear (if any).</returns>
    private (List<IDomainEvent> Events, List<IAggregateRoot>? EntitiesToClear) GetEventsToDispatch(
        Microsoft.EntityFrameworkCore.DbContext context)
    {
        // Check if we have pre-collected events
        var pendingEvents = _pendingEvents.Value;
        if (pendingEvents is { Count: > 0 })
        {
            // Use pre-collected events, but we still need entities for clearing
            var entitiesToClear = _options.ClearEventsAfterDispatch
                ? context.ChangeTracker
                    .Entries<IAggregateRoot>()
                    .Where(e => e.Entity.DomainEvents.Count > 0)
                    .Select(e => e.Entity)
                    .ToList()
                : null;

            return (pendingEvents, entitiesToClear);
        }

        // Fall back to collecting from change tracker (legacy behavior)
        var entitiesWithEvents = context.ChangeTracker
            .Entries<IAggregateRoot>()
            .Where(e => e.Entity.DomainEvents.Count > 0)
            .Select(e => e.Entity)
            .ToList();

        var events = entitiesWithEvents
            .SelectMany(e => e.DomainEvents)
            .ToList();

        return (events, _options.ClearEventsAfterDispatch ? entitiesWithEvents : null);
    }

    /// <summary>
    /// Clears the pending events from AsyncLocal storage.
    /// </summary>
    private static void ClearPendingEvents()
    {
        _pendingEvents.Value = null;
    }

    /// <summary>
    /// Dispatches all domain events from tracked entities.
    /// </summary>
    private async Task DispatchDomainEventsAsync(
        Microsoft.EntityFrameworkCore.DbContext context,
        CancellationToken cancellationToken)
    {
        var (events, entitiesToClear) = GetEventsToDispatch(context);

        if (events.Count == 0)
        {
            return;
        }

        // Resolve IEncina from the service provider
        var encina = _serviceProvider.GetRequiredService<IEncina>();

        Log.DispatchingDomainEvents(_logger, events.Count);

        foreach (var domainEvent in events)
        {
            if (!TryResolveNotification(domainEvent, out var notification))
            {
                continue;
            }

            await DispatchSingleEventAsync(encina, notification, domainEvent, cancellationToken)
                .ConfigureAwait(false);
        }

        ClearEntities(entitiesToClear);

        Log.DomainEventsDispatchCompleted(_logger, events.Count);
    }

    /// <summary>
    /// Resolves <paramref name="domainEvent"/> to an <see cref="INotification"/> that can be
    /// published, logging and skipping it when it cannot (per <see cref="DomainEventDispatcherOptions.RequireINotification"/>).
    /// </summary>
    private bool TryResolveNotification(IDomainEvent domainEvent, out INotification notification)
    {
        if (domainEvent is INotification resolved)
        {
            notification = resolved;
            return true;
        }

        var eventTypeName = domainEvent.GetType().FullName ?? domainEvent.GetType().Name;
        if (_options.RequireINotification)
        {
            Log.DomainEventNotNotification(_logger, eventTypeName);
        }
        else
        {
            Log.SkippingNonNotificationEvent(_logger, eventTypeName);
        }

        notification = null!;
        return false;
    }

    /// <summary>
    /// Publishes a single domain event, logging only the error code (never
    /// <see cref="EncinaError.Message"/>) on failure, and turns a failed publish or an exception
    /// into a <see cref="DomainEventDispatchException"/> when
    /// <see cref="DomainEventDispatcherOptions.StopOnFirstError"/> is set.
    /// </summary>
    private async Task DispatchSingleEventAsync(
        IEncina encina,
        INotification notification,
        IDomainEvent domainEvent,
        CancellationToken cancellationToken)
    {
        try
        {
            var publishResult = await encina.Publish(notification, cancellationToken)
                .ConfigureAwait(false);

            publishResult.Match(
                Right: _ => Log.DomainEventPublished(
                    _logger,
                    domainEvent.GetType().Name,
                    domainEvent.EventId),
                Left: error => HandlePublishFailure(domainEvent, error));
        }
        catch (DomainEventDispatchException)
        {
            // Re-throw our own exception
            throw;
        }
        catch (Exception ex)
        {
            Log.DomainEventPublishException(
                _logger,
                ex.ForLogging(),
                domainEvent.GetType().Name,
                domainEvent.EventId);

            if (_options.StopOnFirstError)
            {
                // ROP boundary: ISaveChangesInterceptor requires exception-based error propagation.
                throw new DomainEventDispatchException(domainEvent, ex);
            }
        }
    }

    /// <summary>
    /// Logs the failed publish and, when configured to stop on the first error, throws to
    /// propagate the failure through the <see cref="ISaveChangesInterceptor"/> boundary.
    /// </summary>
    private void HandlePublishFailure(IDomainEvent domainEvent, EncinaError error)
    {
        Log.DomainEventPublishFailed(
            _logger,
            domainEvent.GetType().Name,
            domainEvent.EventId,
            error.GetEncinaCode());

        if (_options.StopOnFirstError)
        {
            // ROP boundary: ISaveChangesInterceptor requires exception-based error propagation.
            throw new DomainEventDispatchException(domainEvent, error);
        }
    }

    /// <summary>
    /// Clears dispatched events from the given entities, if any.
    /// </summary>
    private static void ClearEntities(List<IAggregateRoot>? entitiesToClear)
    {
        if (entitiesToClear is null)
        {
            return;
        }

        foreach (var entity in entitiesToClear)
        {
            entity.ClearDomainEvents();
        }
    }
}

/// <summary>
/// Exception thrown when a domain event fails to dispatch.
/// </summary>
/// <remarks>
/// <para>
/// This exception is only thrown when <see cref="DomainEventDispatcherOptions.StopOnFirstError"/>
/// is set to <see langword="true"/> and an error occurs during event dispatch.
/// </para>
/// <para>
/// <see cref="Exception.Message"/> and <see cref="Exception.Data"/> carry only the event type name
/// and the error code (<see cref="ErrorCodeDataKey"/>), never <see cref="EncinaError.Message"/>, which
/// may contain personal data. When the failing <see cref="EncinaError"/> has a cause,
/// <see cref="Exception.InnerException"/> is a sanitized exception whose message is only the cause's
/// type name. When the failure comes from an exception thrown while publishing, that exception is kept
/// as the <see cref="Exception.InnerException"/> as is.
/// </para>
/// </remarks>
[SuppressMessage("Design", "CA1032:Implement standard exception constructors", Justification = "The exception is only created by the interceptor from a domain event and an error; a message-only constructor would allow a caller to put EncinaError.Message back into the text.")]
public sealed class DomainEventDispatchException : Exception
{
    /// <summary>
    /// The <see cref="Exception.Data"/> key under which the Encina error code is stored.
    /// </summary>
    public const string ErrorCodeDataKey = "Encina.ErrorCode";

    private const string UnknownCode = "Encina.unknown";

    /// <summary>
    /// Gets the domain event that failed to dispatch.
    /// </summary>
    public IDomainEvent DomainEvent { get; }

    /// <summary>
    /// Gets the Encina error code of the failed publish, or <c>Encina.unknown</c> when the error
    /// carries no code or the failure was an exception.
    /// </summary>
    public string ErrorCode { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="DomainEventDispatchException"/> class from the
    /// <see cref="EncinaError"/> returned by the failed publish.
    /// </summary>
    /// <param name="domainEvent">The domain event that failed.</param>
    /// <param name="error">The Encina error; only its code and its cause's type name are used.</param>
    public DomainEventDispatchException(IDomainEvent domainEvent, EncinaError error)
        : base(BuildMessage(RequireEvent(domainEvent), RequireError(error).GetEncinaCode()), ResolveInnerException(error))
    {
        DomainEvent = domainEvent;
        ErrorCode = error.GetEncinaCode();
        Data[ErrorCodeDataKey] = ErrorCode;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DomainEventDispatchException"/> class for an
    /// exception thrown while publishing the event.
    /// </summary>
    /// <param name="domainEvent">The domain event that failed.</param>
    /// <param name="innerException">The exception thrown while publishing, kept as the inner exception.</param>
    public DomainEventDispatchException(IDomainEvent domainEvent, Exception innerException)
        : base(
            $"Exception while dispatching domain event {RequireEvent(domainEvent).GetType().Name}.",
            RequireInner(innerException))
    {
        DomainEvent = domainEvent;
        ErrorCode = UnknownCode;
        Data[ErrorCodeDataKey] = ErrorCode;
    }

    private static IDomainEvent RequireEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        return domainEvent;
    }

    private static EncinaError RequireError(EncinaError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return error;
    }

    private static Exception RequireInner(Exception innerException)
    {
        ArgumentNullException.ThrowIfNull(innerException);
        return innerException;
    }

    private static string BuildMessage(IDomainEvent domainEvent, string code) =>
        $"Failed to dispatch domain event {domainEvent.GetType().Name}: error code '{code}'.";

    // Only the cause's type travels, never its Message, which may carry personal data.
    private static InvalidOperationException? ResolveInnerException(EncinaError error) =>
        error.GetCause().MatchUnsafe(
            cause => new InvalidOperationException($"Cause type: {cause.GetType().FullName ?? cause.GetType().Name}"),
            () => (InvalidOperationException?)null);
}
