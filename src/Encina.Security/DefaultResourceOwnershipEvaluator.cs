namespace Encina.Security;

/// <summary>
/// Default implementation of <see cref="IResourceOwnershipEvaluator"/> that compares the
/// resolved owner identifier with the current user's identity.
/// </summary>
/// <remarks>
/// Returns <c>false</c> when the <see cref="ISecurityContext.UserId"/> or the owner identifier is
/// <c>null</c>, empty or whitespace, or when the two are not equal (ordinal comparison).
/// </remarks>
public sealed class DefaultResourceOwnershipEvaluator : IResourceOwnershipEvaluator
{
    /// <inheritdoc />
    public ValueTask<bool> IsOwnerAsync(
        ISecurityContext context,
        string? ownerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        var isOwner = !string.IsNullOrWhiteSpace(context.UserId)
            && !string.IsNullOrWhiteSpace(ownerId)
            && string.Equals(ownerId, context.UserId, StringComparison.Ordinal);
        return ValueTask.FromResult(isOwner);
    }
}
