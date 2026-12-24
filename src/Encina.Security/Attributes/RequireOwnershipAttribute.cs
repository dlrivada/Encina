namespace Encina.Security;

/// <summary>
/// Requires the current user to be the owner of the resource being accessed.
/// </summary>
/// <remarks>
/// <para>
/// The attribute names the request member that holds the identifier of the resource
/// (<see cref="ResourceIdProperty"/>). The owner is resolved on the server from that identifier by
/// the registered <see cref="IResourceOwnerResolver"/>, then compared with
/// <see cref="ISecurityContext.UserId"/> by the registered <see cref="IResourceOwnershipEvaluator"/>.
/// </para>
/// <para>
/// The check is denied, with the same response, when no resolver is registered, the resource
/// identifier is missing or empty, the lookup fails or throws, the resource has no owner, the
/// context has no user, the request type is not recognised by the resolver, or the owner is
/// another user. A property that holds an owner identifier is not a resource identifier: it is
/// looked up as a resource identifier and is denied unless the resolver finds a resource owned
/// by the current user under that value.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // The request carries only the resource id; the owner is resolved on the server.
/// [RequireOwnership("OrderId")]
/// public sealed record UpdateOrderCommand(Guid OrderId, OrderData Data) : ICommand;
///
/// // Combine with another requirement
/// [RequireOwnership("DocumentId")]
/// [RequireRole("Admin")]
/// public sealed record DeleteDocumentCommand(Guid DocumentId) : ICommand;
/// </code>
/// </example>
public sealed class RequireOwnershipAttribute : SecurityAttribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RequireOwnershipAttribute"/> class.
    /// </summary>
    /// <param name="resourceIdProperty">
    /// The name of the public instance property on the request that contains the resource identifier.
    /// </param>
    public RequireOwnershipAttribute(string resourceIdProperty)
    {
        ResourceIdProperty = resourceIdProperty;
    }

    /// <summary>
    /// Gets the name of the request property that contains the resource identifier.
    /// </summary>
    /// <remarks>
    /// The identifier is passed to <see cref="IResourceOwnerResolver"/>, which returns the stored owner.
    /// </remarks>
    public string ResourceIdProperty { get; }
}
