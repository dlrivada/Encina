namespace Encina.Tenancy;

/// <summary>
/// Factory methods and error codes for tenant resolution errors.
/// </summary>
/// <remarks>
/// <para>
/// Error codes follow the convention <c>tenancy.{category}</c>. Every message is a fixed string that never
/// carries the tenant identifier: callers record the code, never <see cref="EncinaError.Message"/>
/// (AGENTS.md section 3).
/// </para>
/// <para>
/// Categories follow ADR-062: <see cref="TenantNotFoundCode"/> is <see cref="ErrorCategory.NotFound"/> (rule R1,
/// the request names the tenant), <see cref="TenantRequiredCode"/> is <see cref="ErrorCategory.InvalidRequest"/>
/// (rule R3, a missing tenant answers 400 as <c>TenantResolutionMiddleware</c> does), and
/// <see cref="TenantDatabaseNotConfiguredCode"/> is <see cref="ErrorCategory.Internal"/> (rule R1, a missing
/// per-tenant database setting is a configuration entry, not a runtime entity the caller addresses; rule R4).
/// </para>
/// </remarks>
public static class TenancyErrors
{
    /// <summary>Error code when a tenant identifier is present but the tenant store does not know it.</summary>
    public const string TenantNotFoundCode = "tenancy.tenant_not_found";

    /// <summary>
    /// Error code when no tenant identifier is available and <see cref="TenancyOptions.RequireTenant"/> is <c>true</c>.
    /// </summary>
    public const string TenantRequiredCode = "tenancy.tenant_required";

    /// <summary>
    /// Error code when the isolated database of a known tenant cannot be determined: a
    /// <see cref="TenantIsolationStrategy.DatabasePerTenant"/> tenant with no connection string of its own, or a
    /// strategy that is not a defined value.
    /// </summary>
    public const string TenantDatabaseNotConfiguredCode = "tenancy.tenant_database_not_configured";

    /// <summary>
    /// Creates the error returned when a tenant identifier is present but the tenant store does not know it.
    /// </summary>
    /// <returns>An error with code <see cref="TenantNotFoundCode"/>; its message carries no tenant identifier.</returns>
    /// <example>
    /// <code>
    /// var tenant = await tenantStore.GetTenantAsync(tenantId, cancellationToken);
    /// if (tenant is null)
    /// {
    ///     return TenancyErrors.TenantNotFound();
    /// }
    /// </code>
    /// </example>
    public static EncinaError TenantNotFound() =>
        EncinaErrors.Create(
            TenantNotFoundCode,
            ErrorCategory.NotFound,
            "The specified tenant was not found. Access denied.");

    /// <summary>
    /// Creates the error returned when no tenant identifier is available and a tenant is required.
    /// </summary>
    /// <returns>An error with code <see cref="TenantRequiredCode"/>.</returns>
    public static EncinaError TenantRequired() =>
        EncinaErrors.Create(
            TenantRequiredCode,
            ErrorCategory.InvalidRequest,
            "A tenant is required and none is available. Access denied.");

    /// <summary>
    /// Creates the error <see cref="TenantConnectionFactoryBase{TConnection}"/> returns, instead of using the
    /// default database, for a <see cref="TenantIsolationStrategy.DatabasePerTenant"/> tenant with no connection
    /// string or a tenant whose strategy is not a defined value.
    /// </summary>
    /// <remarks>
    /// This describes the base class only. None of the included providers derives from it today: the factories in
    /// the <c>Encina.ADO.*</c>, <c>Encina.Dapper.*</c> and <c>Encina.EntityFrameworkCore</c> packages still use the
    /// default database in that case, and are the pending later parts of issue #3686.
    /// </remarks>
    /// <returns>
    /// An error with code <see cref="TenantDatabaseNotConfiguredCode"/> and category
    /// <see cref="ErrorCategory.Internal"/> (ADR-062 rules R1 and R4); its message carries no tenant identifier.
    /// </returns>
    public static EncinaError TenantDatabaseNotConfigured() =>
        EncinaErrors.Create(
            TenantDatabaseNotConfiguredCode,
            ErrorCategory.Internal,
            "The tenant's isolated database is not configured. Access denied.");
}
