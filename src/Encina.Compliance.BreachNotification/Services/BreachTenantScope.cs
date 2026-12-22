using Encina.Compliance.BreachNotification.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Encina.Compliance.BreachNotification.Services;

/// <summary>
/// Resolves the tenant a breach notification operation runs under.
/// </summary>
/// <remarks>
/// <para>
/// The tenant comes from the ambient <see cref="IRequestContextAccessor.RequestContext"/>.
/// <c>null</c> and the empty string are the same "no tenant" value, normalized to <c>null</c>,
/// and tenant ids are compared ordinally.
/// </para>
/// <para>
/// <see cref="BreachNotificationOptions.RequireTenantContext"/> decides whether the application
/// requires a tenant: its default (<c>null</c>) requires one when <c>Encina.Tenancy</c> is
/// registered; an explicit <c>false</c> in a multi-tenant application is an opt-out logged at
/// construction. A breach with no tenant is still recorded (GDPR Art. 33(5): a breach is never
/// lost); it only produces a warning when a tenant is required.
/// </para>
/// </remarks>
internal sealed class BreachTenantScope
{
    private readonly IRequestContextAccessor _requestContextAccessor;
    private readonly ILogger _logger;
    private readonly bool _isTenantContextRequired;

    /// <summary>
    /// Initializes a new instance of <see cref="BreachTenantScope"/> and logs the explicit
    /// opt-out when a multi-tenant application disabled enforcement.
    /// </summary>
    /// <param name="requestContextAccessor">The accessor of the ambient request context.</param>
    /// <param name="options">The module options.</param>
    /// <param name="isMultiTenantApplication">Whether <c>Encina.Tenancy</c> is registered.</param>
    /// <param name="logger">The logger of the owning service.</param>
    public BreachTenantScope(
        IRequestContextAccessor requestContextAccessor,
        BreachNotificationOptions options,
        bool isMultiTenantApplication,
        ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(requestContextAccessor);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _requestContextAccessor = requestContextAccessor;
        _logger = logger;
        _isTenantContextRequired = options.RequireTenantContext ?? isMultiTenantApplication;

        if (options.RequireTenantContext == false && isMultiTenantApplication)
        {
            logger.BreachTenantEnforcementOptedOut();
        }
    }

    /// <summary>
    /// Resolves the tenant a new record is written under: the explicit tenant when it agrees with
    /// the ambient one, otherwise the ambient one. An explicit tenant that contradicts the ambient
    /// tenant is refused; with no ambient tenant an explicit tenant is accepted as given.
    /// </summary>
    /// <param name="operation">The operation name, used in the error and the log.</param>
    /// <param name="explicitTenantId">The tenant passed by the caller, or <c>null</c>.</param>
    /// <param name="tenantId">The resolved tenant, or <c>null</c> when there is none.</param>
    /// <param name="error">The <see cref="BreachNotificationErrors.TenantMismatchCode"/> error when refused.</param>
    /// <returns><c>true</c> when the operation may proceed.</returns>
    public bool TryResolveWrite(
        string operation, string? explicitTenantId, out string? tenantId, out EncinaError? error)
    {
        var ambientTenantId = Normalize(_requestContextAccessor.RequestContext?.TenantId);
        var requestedTenantId = Normalize(explicitTenantId);

        if (Contradicts(requestedTenantId, ambientTenantId))
        {
            _logger.BreachTenantMismatch(operation);
            tenantId = null;
            error = BreachNotificationErrors.TenantMismatch(operation);
            return false;
        }

        tenantId = requestedTenantId ?? ambientTenantId;
        error = null;
        return true;
    }

    /// <summary>
    /// Tells whether <paramref name="tenantId"/> is missing while the application requires one.
    /// </summary>
    /// <param name="tenantId">The resolved tenant.</param>
    /// <returns><c>true</c> when a tenant is required and there is none.</returns>
    public bool IsRequiredTenantMissing(string? tenantId) =>
        tenantId is null && _isTenantContextRequired;

    private static string? Normalize(string? tenantId) =>
        string.IsNullOrEmpty(tenantId) ? null : tenantId;

    private static bool Contradicts(string? requestedTenantId, string? ambientTenantId) =>
        requestedTenantId is not null && ambientTenantId is not null
        && !string.Equals(requestedTenantId, ambientTenantId, StringComparison.Ordinal);
}
