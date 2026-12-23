using Encina;
using LanguageExt;

namespace Encina.Tenancy;

/// <summary>
/// Factory for creating tenant-specific database connections.
/// </summary>
/// <typeparam name="TConnection">The type of database connection (e.g., DbConnection, IDbConnection).</typeparam>
/// <remarks>
/// <para>
/// This interface abstracts the creation of database connections based on tenant context.
/// It is primarily used for <see cref="TenantIsolationStrategy.DatabasePerTenant"/> scenarios
/// where each tenant has its own database.
/// </para>
/// <para><b>Implementation Guidelines:</b></para>
/// <list type="bullet">
/// <item>Implementations should handle connection pooling appropriately</item>
/// <item>Connection strings are resolved from <see cref="ITenantStore"/> via <see cref="TenantInfo.ConnectionString"/></item>
/// <item>For shared schema/schema-per-tenant, use <see cref="TenancyOptions.DefaultConnectionString"/></item>
/// </list>
/// <para><b>Provider Implementations:</b></para>
/// <list type="bullet">
/// <item><c>Encina.EntityFrameworkCore</c>: Creates <c>DbConnection</c> for EF Core contexts</item>
/// <item><c>Encina.Dapper.*</c>: Creates <c>IDbConnection</c> for Dapper repositories</item>
/// <item><c>Encina.ADO.*</c>: Creates <c>DbConnection</c> for ADO.NET operations</item>
/// </list>
/// </remarks>
/// <example>
/// <code>
/// // SQL Server implementation
/// public class SqlServerTenantConnectionFactory : ITenantConnectionFactory&lt;SqlConnection&gt;
/// {
///     private readonly ITenantProvider _tenantProvider;
///     private readonly ITenantStore _tenantStore;
///     private readonly TenancyOptions _options;
///
///     public SqlServerTenantConnectionFactory(
///         ITenantProvider tenantProvider,
///         ITenantStore tenantStore,
///         IOptions&lt;TenancyOptions&gt; options)
///     {
///         _tenantProvider = tenantProvider;
///         _tenantStore = tenantStore;
///         _options = options.Value;
///     }
///
///     public async ValueTask&lt;Either&lt;EncinaError, SqlConnection&gt;&gt; CreateConnectionAsync(
///         string? tenantId = null,
///         CancellationToken cancellationToken = default)
///     {
///         var connectionStringResult = await GetConnectionStringAsync(tenantId, cancellationToken);
///         return await connectionStringResult.MatchAsync&lt;Either&lt;EncinaError, SqlConnection&gt;&gt;(
///             RightAsync: async cs =&gt;
///             {
///                 var connection = new SqlConnection(cs);
///                 await connection.OpenAsync(cancellationToken);
///                 return connection;
///             },
///             Left: error =&gt; error);
///     }
///
///     public async ValueTask&lt;Either&lt;EncinaError, string&gt;&gt; GetConnectionStringAsync(
///         string? tenantId = null,
///         CancellationToken cancellationToken = default)
///     {
///         tenantId ??= _tenantProvider.GetCurrentTenantId();
///
///         if (string.IsNullOrWhiteSpace(tenantId))
///             return _options.RequireTenant ? TenancyErrors.TenantRequired() : GetDefaultConnectionString();
///
///         var tenant = await _tenantStore.GetTenantAsync(tenantId, cancellationToken);
///         if (tenant is null)
///             return TenancyErrors.TenantNotFound(); // fail closed: never the default database
///
///         return tenant.Strategy switch
///         {
///             TenantIsolationStrategy.SharedSchema or TenantIsolationStrategy.SchemaPerTenant =>
///                 GetDefaultConnectionString(),
///             TenantIsolationStrategy.DatabasePerTenant when !string.IsNullOrWhiteSpace(tenant.ConnectionString) =>
///                 tenant.ConnectionString,
///             _ => TenancyErrors.TenantDatabaseNotConfigured() // never the default database
///         };
///     }
///
///     private Either&lt;EncinaError, string&gt; GetDefaultConnectionString()
///     {
///         if (!string.IsNullOrWhiteSpace(_options.DefaultConnectionString))
///             return _options.DefaultConnectionString;
///
///         return EncinaError.New("No default connection string configured");
///     }
/// }
/// </code>
/// </example>
public interface ITenantConnectionFactory<TConnection>
    where TConnection : class, IDisposable
{
    /// <summary>
    /// Creates a database connection for the specified or current tenant.
    /// </summary>
    /// <param name="tenantId">
    /// The tenant ID to create a connection for.
    /// If <c>null</c>, uses the current tenant from <see cref="ITenantProvider"/>.
    /// </param>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    /// <returns>
    /// An <see cref="Either{EncinaError, TConnection}"/> containing an open database connection
    /// for the tenant on success, or an <see cref="EncinaError"/> if no connection string can be resolved.
    /// </returns>
    /// <remarks>
    /// <para>
    /// The returned connection is typically already opened.
    /// The caller is responsible for disposing the connection.
    /// </para>
    /// <para>
    /// Connection resolution order of <see cref="TenantConnectionFactoryBase{TConnection}"/> (fail closed). None of
    /// the included providers derives from that class today: the factories in the <c>Encina.ADO.*</c>,
    /// <c>Encina.Dapper.*</c> and <c>Encina.EntityFrameworkCore</c> packages still use the default database for a
    /// <c>DatabasePerTenant</c> tenant without a connection string, pending the later parts of issue #3686.
    /// <list type="number">
    /// <item>If <paramref name="tenantId"/> provided, use that tenant; otherwise the current tenant from
    /// <see cref="ITenantProvider.GetCurrentTenantId"/></item>
    /// <item>No tenant: <see cref="TenancyErrors.TenantRequired"/> when <see cref="TenancyOptions.RequireTenant"/> is
    /// <c>true</c>; the default connection string only when it is <c>false</c></item>
    /// <item>A tenant the <see cref="ITenantStore"/> does not know: <see cref="TenancyErrors.TenantNotFound"/>, and no
    /// connection is created</item>
    /// <item>A <see cref="TenantIsolationStrategy.DatabasePerTenant"/> tenant: its <see cref="TenantInfo.ConnectionString"/>,
    /// or <see cref="TenancyErrors.TenantDatabaseNotConfigured"/> and no connection when it has none</item>
    /// <item>A <see cref="TenantIsolationStrategy.SharedSchema"/> or
    /// <see cref="TenantIsolationStrategy.SchemaPerTenant"/> tenant: the default connection string</item>
    /// <item>A strategy that is not a defined value: <see cref="TenancyErrors.TenantDatabaseNotConfigured"/> and no
    /// connection</item>
    /// </list>
    /// </para>
    /// </remarks>
    ValueTask<Either<EncinaError, TConnection>> CreateConnectionAsync(string? tenantId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the connection string for the specified or current tenant without creating a connection.
    /// </summary>
    /// <param name="tenantId">
    /// The tenant ID to get the connection string for.
    /// If <c>null</c>, uses the current tenant from <see cref="ITenantProvider"/>.
    /// </param>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    /// <returns>
    /// An <see cref="Either{EncinaError, String}"/> containing the connection string for the tenant
    /// on success, or an <see cref="EncinaError"/> if no connection string can be resolved.
    /// </returns>
    /// <remarks>
    /// Useful for scenarios where you need the connection string but don't want to create
    /// a connection immediately (e.g., EF Core DbContext configuration).
    /// </remarks>
    ValueTask<Either<EncinaError, string>> GetConnectionStringAsync(string? tenantId = null, CancellationToken cancellationToken = default);
}
