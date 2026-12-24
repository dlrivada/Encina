namespace Encina.Security;

/// <summary>
/// Evaluates whether the current user is the owner that the server resolved for a resource.
/// </summary>
/// <remarks>
/// <para>
/// The owner passed to the evaluator is the one stored with the resource, resolved by an
/// <see cref="IResourceOwnerResolver"/> from the resource identifier. It is never a value
/// supplied by the request.
/// </para>
/// <para>
/// Custom implementations can integrate with external ownership models or
/// support complex ownership hierarchies (e.g., team ownership, delegated access).
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // Used with [RequireOwnership("OrderId")]: the request names only the resource id.
/// [RequireOwnership("OrderId")]
/// public record GetOrderQuery(Guid OrderId) : IQuery&lt;OrderDto&gt;;
/// </code>
/// </example>
public interface IResourceOwnershipEvaluator
{
    /// <summary>
    /// Determines whether the current user is the resolved owner of a resource.
    /// </summary>
    /// <param name="context">The security context containing user identity.</param>
    /// <param name="ownerId">
    /// The owner identifier stored with the resource, or <c>null</c> when the resource has no owner.
    /// </param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns><c>true</c> if the current user is the owner; otherwise, <c>false</c>.</returns>
    ValueTask<bool> IsOwnerAsync(
        ISecurityContext context,
        string? ownerId,
        CancellationToken cancellationToken = default);
}
