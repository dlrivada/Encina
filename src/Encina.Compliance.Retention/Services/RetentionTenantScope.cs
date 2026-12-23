using System.Diagnostics.CodeAnalysis;

using Encina.Compliance.Retention.Diagnostics;
using Encina.Tenancy;

using Microsoft.Extensions.Logging;

namespace Encina.Compliance.Retention.Services;

/// <summary>
/// Resolves the tenant a retention policy operation runs under.
/// </summary>
/// <remarks>
/// <para>
/// The tenant comes from the ambient <see cref="IRequestContextAccessor.RequestContext"/>.
/// <c>null</c>, empty and whitespace are the same "no tenant" value, normalized to <c>null</c>.
/// Callers filter every query with an explicit predicate on the read model's <c>TenantId</c>
/// against the resolved value, so with no tenant the query reads the null-tenant scope.
/// </para>
/// <para>
/// <see cref="RetentionOptions.RequireTenantContext"/> decides whether a missing tenant is refused:
/// its default (<c>null</c>) refuses when multi-tenancy is in use; an explicit <c>false</c> in a
/// multi-tenant application is an opt-out logged at construction.
/// </para>
/// </remarks>
internal sealed class RetentionTenantScope
{
    private readonly IRequestContextAccessor _requestContextAccessor;
    private readonly ILogger _logger;
    private readonly bool _isTenantContextRequired;
    private readonly bool _isOptedOut;

    /// <summary>
    /// Initializes a new instance of <see cref="RetentionTenantScope"/> and logs the explicit
    /// opt-out when a multi-tenant application disabled enforcement.
    /// </summary>
    /// <param name="requestContextAccessor">The accessor of the ambient request context.</param>
    /// <param name="options">The module options.</param>
    /// <param name="isMultiTenantApplication">Whether multi-tenancy is registered.</param>
    /// <param name="logger">The logger of the owning service.</param>
    public RetentionTenantScope(
        IRequestContextAccessor requestContextAccessor,
        RetentionOptions options,
        bool isMultiTenantApplication,
        ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(requestContextAccessor);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _requestContextAccessor = requestContextAccessor;
        _logger = logger;
        _isTenantContextRequired = options.RequireTenantContext ?? isMultiTenantApplication;
        _isOptedOut = options.RequireTenantContext == false;

        if (_isOptedOut && isMultiTenantApplication)
        {
            logger.RetentionTenantEnforcementOptedOut();
        }
    }

    /// <summary>
    /// Whether the default retention period may stand in for a missing policy of the resolved tenant.
    /// A tenant without a policy of its own never receives the default, unless the application
    /// explicitly opted out of tenant enforcement.
    /// </summary>
    /// <param name="tenantId">The resolved tenant, or <c>null</c> for the null-tenant scope.</param>
    /// <returns><c>true</c> when the default period applies.</returns>
    public bool AllowsDefaultPeriod(string? tenantId) => tenantId is null || _isOptedOut;

    /// <summary>
    /// Resolves the ambient tenant of a query or a by-id mutation.
    /// </summary>
    /// <param name="operation">The operation name, used in the log.</param>
    /// <param name="tenantId">The resolved tenant, or <c>null</c> for the null-tenant scope.</param>
    /// <param name="error">The <c>tenancy.tenant_required</c> error when refused.</param>
    /// <returns><c>true</c> when the operation may proceed.</returns>
    public bool TryResolve(string operation, out string? tenantId, [NotNullWhen(false)] out EncinaError? error) =>
        Accept(operation, AmbientTenantId, out tenantId, out error);

    /// <summary>
    /// Resolves the tenant a new policy is written under: the explicit tenant when it agrees with
    /// the ambient one, otherwise the ambient one. An explicit tenant that contradicts the ambient
    /// tenant is refused; with no ambient tenant an explicit tenant is accepted.
    /// </summary>
    /// <param name="operation">The operation name, used in the log.</param>
    /// <param name="explicitTenantId">The tenant passed by the caller, or <c>null</c>.</param>
    /// <param name="tenantId">The resolved tenant, or <c>null</c> for the null-tenant scope.</param>
    /// <param name="error">The refusal error: <c>retention.tenant_mismatch</c> or <c>tenancy.tenant_required</c>.</param>
    /// <returns><c>true</c> when the operation may proceed.</returns>
    public bool TryResolveWrite(
        string operation,
        string? explicitTenantId,
        out string? tenantId,
        [NotNullWhen(false)] out EncinaError? error)
    {
        var ambientTenantId = AmbientTenantId;
        var requestedTenantId = Normalize(explicitTenantId);

        if (Contradicts(requestedTenantId, ambientTenantId))
        {
            _logger.RetentionTenantMismatch(operation);
            tenantId = null;
            error = RetentionErrors.TenantMismatch();
            return false;
        }

        return Accept(operation, requestedTenantId ?? ambientTenantId, out tenantId, out error);
    }

    /// <summary>
    /// Compares two tenant ids ordinally, treating <c>null</c>, empty and whitespace as the same value.
    /// </summary>
    /// <param name="left">The first tenant id.</param>
    /// <param name="right">The second tenant id.</param>
    /// <returns><c>true</c> when both name the same tenant.</returns>
    public static bool Matches(string? left, string? right) =>
        string.Equals(Normalize(left), Normalize(right), StringComparison.Ordinal);

    private string? AmbientTenantId => Normalize(_requestContextAccessor.RequestContext?.TenantId);

    private static string? Normalize(string? tenantId) =>
        string.IsNullOrWhiteSpace(tenantId) ? null : tenantId;

    private static bool Contradicts(string? requestedTenantId, string? ambientTenantId) =>
        requestedTenantId is not null && ambientTenantId is not null
        && !string.Equals(requestedTenantId, ambientTenantId, StringComparison.Ordinal);

    private bool Accept(
        string operation,
        string? candidate,
        out string? tenantId,
        [NotNullWhen(false)] out EncinaError? error)
    {
        if (candidate is null && _isTenantContextRequired)
        {
            _logger.RetentionTenantContextMissing(operation);
            tenantId = null;
            error = TenancyErrors.TenantRequired();
            return false;
        }

        tenantId = candidate;
        error = null;
        return true;
    }
}
