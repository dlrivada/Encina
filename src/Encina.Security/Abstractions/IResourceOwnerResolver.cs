using LanguageExt;

namespace Encina.Security;

/// <summary>
/// Resolves, on the server, the stored owner of a resource from the resource identifier.
/// </summary>
/// <remarks>
/// <para>
/// Used by <see cref="RequireOwnershipAttribute"/>. The pipeline reads the resource identifier
/// from the request member named by <see cref="RequireOwnershipAttribute.ResourceIdProperty"/>
/// and asks this resolver for the owner stored with that resource. The owner is never taken
/// from the request.
/// </para>
/// <para>
/// <b>Registration:</b> <c>AddEncinaSecurity</c> registers no default resolver. The application
/// registers its own (for example <c>services.AddScoped&lt;IResourceOwnerResolver, MyResolver&gt;()</c>).
/// Without a registered resolver every <see cref="RequireOwnershipAttribute"/> check is denied.
/// </para>
/// <para>
/// <b>Request types:</b> one resolver serves every request type, so the implementation switches on
/// <c>requestType</c> to decide which store to ask. A request type the implementation does not
/// recognise must produce a <c>Left</c> or <c>None</c>; both end denied.
/// </para>
/// <para>
/// <b>Tenant:</b> the lookup must respect the tenant of the current context, so a resource of
/// another tenant is reported as not found (<c>None</c>).
/// </para>
/// <para>
/// <b>Results:</b> <c>Right(Some(owner))</c> is the stored owner identifier. <c>Right(None)</c> means
/// the resource does not exist or has no owner, following the <c>Either&lt;EncinaError, Option&lt;T&gt;&gt;</c>
/// convention Encina uses for an absent value. <c>Left</c> means the lookup failed. A blank owner is
/// treated as <c>None</c>. Every result other than an owner equal to the current user ends denied,
/// with the same response.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // Tenant-filtered lookup: only the resource id comes from the request.
/// public sealed class OrderOwnerResolver(AppDbContext db, ITenantProvider tenants) : IResourceOwnerResolver
/// {
///     public async ValueTask&lt;Either&lt;EncinaError, Option&lt;string&gt;&gt;&gt; ResolveOwnerIdAsync(
///         Type requestType, object resourceId, CancellationToken cancellationToken = default)
///     {
///         if (requestType != typeof(GetOrderQuery) || resourceId is not Guid orderId)
///         {
///             return Right&lt;EncinaError, Option&lt;string&gt;&gt;(None); // unrecognised request type: denied
///         }
///
///         var tenantId = tenants.GetCurrentTenantId();
///         if (tenantId is null)
///         {
///             return Right&lt;EncinaError, Option&lt;string&gt;&gt;(None); // no current tenant: do not query
///         }
///
///         var owner = await db.Orders
///             .Where(o => o.Id == orderId &amp;&amp; o.TenantId == tenantId)
///             .Select(o => o.OwnerId)
///             .FirstOrDefaultAsync(cancellationToken);
///
///         return Right&lt;EncinaError, Option&lt;string&gt;&gt;(Optional(owner));
///     }
/// }
/// </code>
/// </example>
public interface IResourceOwnerResolver
{
    /// <summary>
    /// Resolves the stored owner identifier of the resource with the given identifier.
    /// </summary>
    /// <param name="requestType">The type of the request that names the resource.</param>
    /// <param name="resourceId">The resource identifier read from the request.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <returns>
    /// <c>Right(Some(owner))</c> with the stored owner identifier, or <c>Right(None)</c> when the
    /// resource is not found or has no owner; <c>Left</c> when the lookup failed.
    /// </returns>
    ValueTask<Either<EncinaError, Option<string>>> ResolveOwnerIdAsync(
        Type requestType,
        object resourceId,
        CancellationToken cancellationToken = default);
}
