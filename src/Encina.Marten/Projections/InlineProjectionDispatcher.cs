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
    private readonly IDocumentSession _session;
    private readonly ReadModelEventApplier _applier;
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
        _applier = new ReadModelEventApplier(logger);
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

            var queued = await _applier
                .ApplyAsync(_session, projection, @event, context, registration, cancellationToken)
                .ConfigureAwait(false);

            // Each event is saved on its own, so the next projection and event read the committed row
            if (queued)
            {
                await _session.SaveChangesOrEjectAsync(cancellationToken).ConfigureAwait(false);
            }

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
}
