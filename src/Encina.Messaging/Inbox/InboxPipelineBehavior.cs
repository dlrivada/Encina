using LanguageExt;

namespace Encina.Messaging.Inbox;

/// <summary>
/// Pipeline behavior that implements the Inbox Pattern for idempotent message processing.
/// </summary>
/// <typeparam name="TRequest">The type of request.</typeparam>
/// <typeparam name="TResponse">The type of response.</typeparam>
/// <remarks>
/// <para>
/// This behavior ensures that requests marked with <see cref="IIdempotentRequest"/> are
/// processed exactly once, even if received multiple times. It uses the idempotency key of
/// the request context, scoped by the orchestrator to the tenant, the request type and (for a user
/// identity) the user, to track processed messages.
/// </para>
/// <para>
/// This is a provider-agnostic implementation that delegates to <see cref="InboxOrchestrator"/>
/// for all domain logic and <see cref="IInboxStore"/> for persistence.
/// </para>
/// <para>
/// A request sent from inside another dispatch inherits no idempotency key (see
/// <see cref="RequestContextDispatchExtensions.IsNestedDispatch"/>); without a key of its own it runs
/// without an inbox entry, covered by the entry point's one. To deduplicate it separately, send it
/// with an explicit context that carries its own key.
/// </para>
/// </remarks>
public sealed class InboxPipelineBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly InboxOrchestrator _orchestrator;

    /// <summary>
    /// Initializes a new instance of the <see cref="InboxPipelineBehavior{TRequest, TResponse}"/> class.
    /// </summary>
    /// <param name="orchestrator">The inbox orchestrator.</param>
    public InboxPipelineBehavior(InboxOrchestrator orchestrator)
    {
        ArgumentNullException.ThrowIfNull(orchestrator);
        _orchestrator = orchestrator;
    }

    /// <inheritdoc/>
    public async ValueTask<Either<EncinaError, TResponse>> Handle(
        TRequest request,
        IRequestContext context,
        RequestHandlerCallback<TResponse> nextStep,
        CancellationToken cancellationToken)
    {
        // Only process if request is idempotent
        if (request is not IIdempotentRequest)
        {
            return await nextStep().ConfigureAwait(false);
        }

        // A request sent from inside another dispatch without a key of its own: the key belongs to
        // the entry point, whose inbox entry already covers this nested work.
        if (string.IsNullOrWhiteSpace(context.IdempotencyKey) && context.IsNestedDispatch())
        {
            return await nextStep().ConfigureAwait(false);
        }

        return await ProcessIdempotentAsync(request, context, nextStep, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask<Either<EncinaError, TResponse>> ProcessIdempotentAsync(
        TRequest request,
        IRequestContext context,
        RequestHandlerCallback<TResponse> nextStep,
        CancellationToken cancellationToken)
    {
        // Validate message ID — return early if validation fails
        var validationError = _orchestrator.ValidateMessageId(
            context.IdempotencyKey,
            typeof(TRequest).Name,
            context.CorrelationId);

        if (validationError.IsSome)
        {
            return (EncinaError)validationError;
        }

        // Process through orchestrator
        // Gates tolerate a context with no identity (IRequestContext.Identity); it is anonymous.
        var identity = context.Identity ?? RequestIdentity.Anonymous;
        var metadata = new InboxMetadata
        {
            CorrelationId = context.CorrelationId,
            UserId = identity.UserId,
            IdentityKind = identity.Kind,
            TenantId = context.TenantId,
            Timestamp = context.Timestamp
        };

        return await _orchestrator.ProcessAsync<TResponse>(
            request,
            context.IdempotencyKey!,
            typeof(TRequest).AssemblyQualifiedName ?? typeof(TRequest).FullName ?? typeof(TRequest).Name,
            context.CorrelationId,
            metadata,
            () => nextStep(),
            cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Marker interface to indicate that a request should be processed idempotently using the Inbox Pattern.
/// </summary>
/// <remarks>
/// <para>
/// Requests implementing this interface will be tracked in the inbox to ensure exactly-once processing.
/// The IdempotencyKey of the request context is scoped to the tenant, the request type and, for a user
/// identity, the user (see <c>InboxMessageKey</c>); the composed key (64 lower-case hexadecimal characters)
/// is the deduplication key and the stored MessageId.
/// </para>
/// </remarks>
public interface IIdempotentRequest
{
}
