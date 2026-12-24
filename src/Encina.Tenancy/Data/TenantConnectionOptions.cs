using System.Text.Json.Serialization;

namespace Encina.Tenancy;

/// <summary>
/// Configuration options for tenant connection management.
/// </summary>
/// <remarks>
/// <para>
/// These options control how database connections are created and managed
/// for multi-tenant scenarios.
/// </para>
/// </remarks>
public sealed class TenantConnectionOptions
{
    /// <summary>
    /// Gets or sets the default connection string used when no tenant-specific
    /// connection string is available.
    /// </summary>
    /// <value>The default is <c>null</c>.</value>
    /// <remarks>
    /// <para>
    /// WARNING: Contains sensitive credential data. Never log or serialize.
    /// </para>
    /// <para>
    /// This connection string is used for:
    /// <list type="bullet">
    /// <item><see cref="TenantIsolationStrategy.SharedSchema"/> tenants</item>
    /// <item><see cref="TenantIsolationStrategy.SchemaPerTenant"/> tenants</item>
    /// <item>Operations without tenant context (when allowed)</item>
    /// </list>
    /// <see cref="TenantConnectionFactoryBase{TConnection}"/> never uses it for a
    /// <see cref="TenantIsolationStrategy.DatabasePerTenant"/> tenant: without its own
    /// <see cref="TenantInfo.ConnectionString"/> resolution fails with
    /// <see cref="TenancyErrors.TenantDatabaseNotConfigured"/>.
    /// </para>
    /// </remarks>
    [JsonIgnore]
    public string? DefaultConnectionString { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to open connections automatically
    /// when created by the factory.
    /// </summary>
    /// <value>The default is <c>true</c>.</value>
    /// <remarks>
    /// When <c>true</c>, <see cref="ITenantConnectionFactory{TConnection}.CreateConnectionAsync"/>
    /// returns an already-opened connection. Set to <c>false</c> if you need to configure
    /// the connection before opening.
    /// </remarks>
    public bool AutoOpenConnections { get; set; } = true;

    /// <summary>
    /// Gets or sets the connection timeout in seconds.
    /// </summary>
    /// <value>The default is 30 seconds.</value>
    /// <remarks>
    /// Applied when opening new connections. This timeout is separate from
    /// any timeout specified in the connection string.
    /// </remarks>
    public int ConnectionTimeoutSeconds { get; set; } = 30;

    /// <inheritdoc/>
    public override string ToString() =>
        $"TenantConnectionOptions {{ AutoOpen={AutoOpenConnections}, Timeout={ConnectionTimeoutSeconds}s }}";
}
