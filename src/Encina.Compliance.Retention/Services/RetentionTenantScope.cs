using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

using Encina.Compliance.Retention.Diagnostics;
using Encina.Tenancy;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Encina.Compliance.Retention.Services;

/// <summary>
/// The tenant rules of retention, shared by the policy service, the pipeline behavior and the startup
/// seeding services.
/// </summary>
/// <remarks>
/// <para>
/// Tenant scoping applies when multi-tenancy is in use (registered, or
/// <see cref="RetentionOptions.RequireTenantContext"/> set to <c>true</c>). Otherwise the ambient tenant
/// is not read: there is no tenant predicate, no refusal, and a new policy keeps the tenant the caller passed.
/// A blank tenant is always written as <c>null</c>.
/// </para>
/// <para>
/// When scoping applies, the tenant comes from the ambient <see cref="IRequestContextAccessor.RequestContext"/>.
/// <c>null</c>, empty and whitespace are the same "no tenant" value, normalized to <c>null</c>, and queries
/// filter on the resolved value, so with no tenant they read the null-tenant scope.
/// </para>
/// <para>
/// <see cref="RetentionOptions.RequireTenantContext"/> decides whether a missing tenant is refused:
/// its default (<c>null</c>) refuses when multi-tenancy is registered; an explicit <c>false</c> in a
/// multi-tenant application is an opt-out logged once per options instance, by whichever component
/// first evaluates the scope.
/// </para>
/// </remarks>
internal sealed class RetentionTenantScope
{
    private static readonly ConditionalWeakTable<RetentionOptions, RetentionOptions> LoggedOptOuts = new();

    private readonly IRequestContextAccessor _requestContextAccessor;
    private readonly ILogger _logger;
    private readonly bool _isActive;
    private readonly bool _isTenantContextRequired;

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
        _isActive = isMultiTenantApplication || options.RequireTenantContext == true;
        _isTenantContextRequired = IsTenantContextRequired(options, isMultiTenantApplication);

        LogOptOutOnce(options, isMultiTenantApplication, logger);
    }

    /// <summary>
    /// Logs the explicit opt-out of a multi-tenant application, once per options instance: that is one per
    /// application container, not once per scope. Every component that honors the opt-out calls it, so the
    /// warning is written even when one of them is replaced by the application.
    /// </summary>
    /// <param name="options">The module options.</param>
    /// <param name="isMultiTenantApplication">Whether multi-tenancy is registered.</param>
    /// <param name="logger">The logger of the calling component.</param>
    public static void LogOptOutOnce(RetentionOptions options, bool isMultiTenantApplication, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        if (options.RequireTenantContext == false && isMultiTenantApplication
            && LoggedOptOuts.TryAdd(options, options))
        {
            logger.RetentionTenantEnforcementOptedOut();
        }
    }

    /// <summary>
    /// Whether startup seeding must create nothing: a tenant is required (see the type remarks) and there
    /// is no tenant at startup. Logs the explicit opt-out (see <see cref="LogOptOutOnce"/>).
    /// </summary>
    /// <param name="options">The module options.</param>
    /// <param name="services">The services of the seeding scope, used to detect multi-tenancy.</param>
    /// <param name="logger">The logger of the seeding service.</param>
    /// <returns><c>true</c> when seeding must be skipped.</returns>
    public static bool SkipsSeeding(RetentionOptions options, IServiceProvider services, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(logger);

        var isMultiTenantApplication =
            services.GetService<MultiTenancyMarker>() is not null || services.GetService<ITenantProvider>() is not null;

        LogOptOutOnce(options, isMultiTenantApplication, logger);

        return IsTenantContextRequired(options, isMultiTenantApplication);
    }

    /// <summary>
    /// Whether an operation resolved to <paramref name="tenantId"/> must be refused for lack of a tenant:
    /// a tenant is required (see the type remarks) and there is none. A required tenant implies that
    /// tenant scoping applies.
    /// </summary>
    /// <param name="options">The module options.</param>
    /// <param name="isMultiTenantApplication">Whether multi-tenancy is registered.</param>
    /// <param name="tenantId">The tenant of the request; <c>null</c>, empty and whitespace are "no tenant".</param>
    /// <returns><c>true</c> when the operation must be refused.</returns>
    public static bool RefusesMissingTenant(RetentionOptions options, bool isMultiTenantApplication, string? tenantId)
    {
        ArgumentNullException.ThrowIfNull(options);

        return IsTenantContextRequired(options, isMultiTenantApplication) && Normalize(tenantId) is null;
    }

    /// <summary>Gets whether tenant scoping applies to this application.</summary>
    public bool IsActive => _isActive;

    /// <summary>
    /// Gets whether the default retention period may stand in for a missing policy: only without tenant
    /// scoping, so it never replaces the policy of a tenant.
    /// </summary>
    public bool AllowsDefaultPeriod => !_isActive;

    /// <summary>Whether a stored policy may be reached: no scoping, or both name the same tenant.</summary>
    public bool Owns(string? storedTenantId, string? tenantId) =>
        !_isActive || string.Equals(Normalize(storedTenantId), Normalize(tenantId), StringComparison.Ordinal);

    /// <summary>Resolves the ambient tenant of a query or a by-id mutation; <c>false</c> when refused.</summary>
    public bool TryResolve(string operation, out string? tenantId, [NotNullWhen(false)] out EncinaError? error)
    {
        if (!_isActive)
        {
            tenantId = null;
            error = null;
            return true;
        }

        return Accept(operation, AmbientTenantId, out tenantId, out error);
    }

    /// <summary>
    /// Resolves the tenant a new policy is written under. With scoping, the explicit tenant when it agrees
    /// with the ambient one, otherwise the ambient one; a contradiction is refused, and with no ambient
    /// tenant an explicit tenant is accepted. Without scoping, the explicit tenant as passed.
    /// </summary>
    public bool TryResolveWrite(
        string operation,
        string? explicitTenantId,
        out string? tenantId,
        [NotNullWhen(false)] out EncinaError? error)
    {
        if (!_isActive)
        {
            tenantId = Normalize(explicitTenantId);
            error = null;
            return true;
        }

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

    private string? AmbientTenantId => Normalize(_requestContextAccessor.RequestContext?.TenantId);

    /// <summary>The tenant id to store or compare: <c>null</c>, empty and whitespace are <c>null</c>.</summary>
    internal static string? Normalize(string? tenantId) =>
        string.IsNullOrWhiteSpace(tenantId) ? null : tenantId;

    private static bool IsTenantContextRequired(RetentionOptions options, bool isMultiTenantApplication) =>
        options.RequireTenantContext ?? isMultiTenantApplication;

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
