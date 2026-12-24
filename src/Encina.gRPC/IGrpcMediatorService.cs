using LanguageExt;

namespace Encina.gRPC;

/// <summary>
/// Interface for exposing Encina operations over gRPC.
/// </summary>
public interface IGrpcEncinaService
{
    /// <summary>
    /// Sends a request and returns the response.
    /// </summary>
    /// <param name="requestType">The fully qualified type name of the request.</param>
    /// <param name="requestData">The serialized request data.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Either a EncinaError or the serialized response.</returns>
    ValueTask<Either<EncinaError, byte[]>> SendAsync(
        string requestType,
        byte[] requestData,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Publishes a notification.
    /// </summary>
    /// <param name="notificationType">The fully qualified type name of the notification.</param>
    /// <param name="notificationData">The serialized notification data.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Either a EncinaError or Unit on success.</returns>
    ValueTask<Either<EncinaError, Unit>> PublishAsync(
        string notificationType,
        byte[] notificationData,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Streams responses from a request. Not implemented yet: the stream yields the
    /// <c>GRPC_STREAMING_NOT_IMPLEMENTED</c> error.
    /// </summary>
    /// <param name="requestType">The fully qualified type name of the request.</param>
    /// <param name="requestData">The serialized request data.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An async enumerable of serialized responses.</returns>
    IAsyncEnumerable<Either<EncinaError, byte[]>> StreamAsync(
        string requestType,
        byte[] requestData,
        CancellationToken cancellationToken = default);
}
