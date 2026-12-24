using LanguageExt;

namespace Encina.RabbitMQ;

/// <summary>
/// Interface for publishing messages through RabbitMQ.
/// </summary>
public interface IRabbitMQMessagePublisher
{
    /// <summary>
    /// Publishes a message to an exchange.
    /// </summary>
    /// <typeparam name="TMessage">The type of the message.</typeparam>
    /// <param name="message">The message to publish.</param>
    /// <param name="routingKey">The routing key for the message.</param>
    /// <param name="messageId">
    /// The broker message id (for example the outbox message id) so consumers can deduplicate;
    /// a new id is generated only when <c>null</c> or empty.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Either a EncinaError or Unit on success.</returns>
    ValueTask<Either<EncinaError, Unit>> PublishAsync<TMessage>(
        TMessage message,
        string? routingKey = null,
        string? messageId = null,
        CancellationToken cancellationToken = default)
        where TMessage : class;

    /// <summary>
    /// Sends a message directly to a queue.
    /// </summary>
    /// <typeparam name="TMessage">The type of the message.</typeparam>
    /// <param name="queueName">The name of the queue.</param>
    /// <param name="message">The message to send.</param>
    /// <param name="messageId">
    /// The broker message id (for example the outbox message id) so consumers can deduplicate;
    /// a new id is generated only when <c>null</c> or empty.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Either a EncinaError or Unit on success.</returns>
    ValueTask<Either<EncinaError, Unit>> SendToQueueAsync<TMessage>(
        string queueName,
        TMessage message,
        string? messageId = null,
        CancellationToken cancellationToken = default)
        where TMessage : class;

    /// <summary>
    /// Performs a request/reply pattern. Not implemented yet: the call always returns
    /// the <c>RABBITMQ_RPC_NOT_IMPLEMENTED</c> error.
    /// </summary>
    /// <typeparam name="TRequest">The type of the request.</typeparam>
    /// <typeparam name="TResponse">The type of the response.</typeparam>
    /// <param name="request">The request message.</param>
    /// <param name="timeout">The timeout for the reply.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Either a EncinaError or the response.</returns>
    ValueTask<Either<EncinaError, TResponse>> RequestAsync<TRequest, TResponse>(
        TRequest request,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        where TRequest : class
        where TResponse : class;
}
