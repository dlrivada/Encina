using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Encina.Tenancy.AspNetCore;

/// <summary>
/// An authoritative tenant resolver that can tell "no tenant" from "conflicting tenant claims".
/// </summary>
/// <remarks>
/// <see cref="TenantResolverChain"/> denies the request when a resolver of this kind reports a conflict.
/// </remarks>
internal interface IConflictAwareTenantResolver
{
    /// <summary>
    /// Resolves the tenant from the claims of the request.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns>
    /// The tenant, or <see langword="null"/> when there is none or the claims disagree, and whether they disagree.
    /// </returns>
    (string? TenantId, bool Conflicting) ResolveClaim(HttpContext context);
}

/// <summary>
/// Resolves the tenant identifier from the claims of the authenticated identities of the request.
/// </summary>
/// <remarks>
/// <para>
/// Only authenticated identities contribute, with the same claim map as the rest of the request
/// identity: the claim types of <see cref="RequestIdentityOptions.TenantIdClaimTypes"/>
/// (default <c>tenant_id</c>, <c>tid</c> and
/// <see cref="RequestIdentityOptions.TenantIdentifierClaimType"/>).
/// </para>
/// <para>
/// When the authenticated identities carry different tenant values, the resolver chain denies the
/// request (403 Forbidden) and no other resolver can replace the claim; calling
/// <see cref="ResolveAsync"/> directly throws <see cref="InvalidOperationException"/>.
/// </para>
/// <para>
/// This approach is useful when tenant association is part of the user identity,
/// such as when users belong to a specific organization.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // JWT token with tenant claim
/// {
///   "sub": "user123",
///   "tenant_id": "acme-corp",
///   "role": "admin"
/// }
///
/// // Configuration of a custom tenant claim type
/// services.AddEncinaRequestIdentity(options =>
/// {
///     options.TenantIdClaimTypes.Clear();
///     options.TenantIdClaimTypes.Add("org_id");
/// });
/// </code>
/// </example>
public sealed class ClaimTenantResolver : ITenantResolver, IConflictAwareTenantResolver
{
    /// <summary>
    /// The default priority for this resolver.
    /// </summary>
    public const int DefaultPriority = 110;

    private readonly TenancyAspNetCoreOptions _options;
    private readonly IRequestIdentityFactory _identityFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ClaimTenantResolver"/> class.
    /// </summary>
    /// <param name="options">The tenancy options.</param>
    /// <param name="identityFactory">The factory that maps the authenticated identities.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="options"/> or <paramref name="identityFactory"/> is null.
    /// </exception>
    internal ClaimTenantResolver(IOptions<TenancyAspNetCoreOptions> options, IRequestIdentityFactory identityFactory)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(identityFactory);

        _options = options.Value;
        _identityFactory = identityFactory;
    }

    /// <inheritdoc />
    public int Priority => _options.ClaimResolver.Priority;

    /// <inheritdoc />
    /// <remarks>The claim of an authenticated principal is verified, so it always wins.</remarks>
    public bool IsAuthoritative => true;

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    /// Thrown when the authenticated identities carry conflicting tenant claims. The resolver chain
    /// detects the conflict before it calls this method, so the exception reaches direct callers and
    /// resolvers that wrap this one.
    /// </exception>
    public ValueTask<string?> ResolveAsync(HttpContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        var (tenantId, conflicting) = ResolveClaim(context);

        return conflicting
            ? throw new InvalidOperationException("The authenticated identities carry conflicting tenant claims.")
            : ValueTask.FromResult(tenantId);
    }

    /// <inheritdoc />
    (string? TenantId, bool Conflicting) IConflictAwareTenantResolver.ResolveClaim(HttpContext context) => ResolveClaim(context);

    private (string? TenantId, bool Conflicting) ResolveClaim(HttpContext context)
    {
        if (!_options.ClaimResolver.Enabled)
        {
            return (null, false);
        }

        return _identityFactory.TryResolveTenantId(context.User, out var tenantId)
            ? (tenantId, false)
            : (null, true);
    }
}
