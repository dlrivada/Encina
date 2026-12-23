using Encina.Tenancy;
using LanguageExt;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace Encina.MongoDB.Tenancy;

/// <summary>
/// MongoDB implementation of <see cref="IMongoCollectionFactory"/> for tenant-aware collection routing.
/// </summary>
/// <remarks>
/// <para>
/// This factory creates MongoDB collections based on the current tenant context
/// and tenant isolation strategy:
/// </para>
/// <list type="bullet">
/// <item>
/// <term>SharedDatabase</term>
/// <description>Uses the default database (tenant filtering is done at query level)</description>
/// </item>
/// <item>
/// <term>DatabasePerTenant</term>
/// <description>Uses a tenant-specific database based on the configured pattern</description>
/// </item>
/// </list>
/// </remarks>
/// <example>
/// <code>
/// // Registration
/// services.AddEncinaMongoDBWithTenancy(config =&gt; { }, tenancy =&gt;
/// {
///     tenancy.EnableDatabasePerTenant = true;
///     tenancy.DatabaseNamePattern = "{baseName}_{tenantId}";
/// });
///
/// // Usage
/// public class OrderService(IMongoCollectionFactory collectionFactory)
/// {
///     public async ValueTask&lt;Either&lt;EncinaError, IMongoCollection&lt;Order&gt;&gt;&gt; GetOrdersAsync(CancellationToken ct)
///     {
///         // Left(tenancy.tenant_not_found) or Left(tenancy.tenant_required) when the tenant does not resolve
///         return await collectionFactory.GetCollectionAsync&lt;Order&gt;("orders", ct);
///     }
/// }
/// </code>
/// </example>
public sealed class TenantAwareMongoCollectionFactory : IMongoCollectionFactory
{
    private readonly IMongoClient _mongoClient;
    private readonly ITenantProvider _tenantProvider;
    private readonly ITenantStore _tenantStore;
    private readonly EncinaMongoDbOptions _mongoOptions;
    private readonly MongoDbTenancyOptions _tenancyOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantAwareMongoCollectionFactory"/> class.
    /// </summary>
    /// <param name="mongoClient">The MongoDB client.</param>
    /// <param name="tenantProvider">The tenant provider for current tenant context.</param>
    /// <param name="tenantStore">The tenant store for retrieving tenant information.</param>
    /// <param name="mongoOptions">The MongoDB configuration options.</param>
    /// <param name="tenancyOptions">The tenancy configuration options.</param>
    public TenantAwareMongoCollectionFactory(
        IMongoClient mongoClient,
        ITenantProvider tenantProvider,
        ITenantStore tenantStore,
        IOptions<EncinaMongoDbOptions> mongoOptions,
        IOptions<MongoDbTenancyOptions> tenancyOptions)
    {
        ArgumentNullException.ThrowIfNull(mongoClient);
        ArgumentNullException.ThrowIfNull(tenantProvider);
        ArgumentNullException.ThrowIfNull(tenantStore);
        ArgumentNullException.ThrowIfNull(mongoOptions);
        ArgumentNullException.ThrowIfNull(tenancyOptions);

        _mongoClient = mongoClient;
        _tenantProvider = tenantProvider;
        _tenantStore = tenantStore;
        _mongoOptions = mongoOptions.Value;
        _tenancyOptions = tenancyOptions.Value;
    }

    /// <inheritdoc/>
    public async ValueTask<Either<EncinaError, IMongoCollection<TEntity>>> GetCollectionAsync<TEntity>(
        string collectionName,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        ArgumentException.ThrowIfNullOrEmpty(collectionName);

        var databaseName = await GetDatabaseNameAsync(cancellationToken).ConfigureAwait(false);
        return databaseName.Map(name => GetCollection<TEntity>(name, collectionName));
    }

    /// <inheritdoc/>
    public async ValueTask<Either<EncinaError, IMongoCollection<TEntity>>> GetCollectionForTenantAsync<TEntity>(
        string collectionName,
        string tenantId,
        CancellationToken cancellationToken = default)
        where TEntity : class
    {
        ArgumentException.ThrowIfNullOrEmpty(collectionName);
        ArgumentException.ThrowIfNullOrEmpty(tenantId);

        var databaseName = await ResolveDatabaseNameAsync(tenantId, cancellationToken).ConfigureAwait(false);
        return databaseName.Map(name => GetCollection<TEntity>(name, collectionName));
    }

    /// <inheritdoc/>
    public ValueTask<Either<EncinaError, string>> GetDatabaseNameAsync(CancellationToken cancellationToken = default)
        => ResolveDatabaseNameAsync(_tenantProvider.GetCurrentTenantId(), cancellationToken);

    private IMongoCollection<TEntity> GetCollection<TEntity>(string databaseName, string collectionName)
        where TEntity : class
        => _mongoClient.GetDatabase(databaseName).GetCollection<TEntity>(collectionName);

    private async ValueTask<Either<EncinaError, string>> ResolveDatabaseNameAsync(
        string? tenantId,
        CancellationToken cancellationToken)
    {
        // A blank identifier means there is no tenant.
        // No ternaries here: EncinaError converts implicitly from string, so "error : name" would type as an error.
        if (string.IsNullOrWhiteSpace(tenantId))
        {
            if (_tenancyOptions.RequireTenantContext)
            {
                return TenancyErrors.TenantRequired();
            }

            return GetDefaultDatabaseName();
        }

        // Without database-per-tenant every tenant shares the default database; the store is not consulted
        if (!_tenancyOptions.EnableDatabasePerTenant)
        {
            return GetDefaultDatabaseName();
        }

        var tenant = await _tenantStore.GetTenantAsync(tenantId, cancellationToken).ConfigureAwait(false);

        if (tenant is null)
        {
            return TenancyErrors.TenantNotFound();
        }

        return GetTenantDatabaseName(tenant, tenantId);
    }

    private string GetTenantDatabaseName(TenantInfo tenant, string tenantId)
    {
        // SharedSchema and SchemaPerTenant use the default database
        if (tenant.Strategy != TenantIsolationStrategy.DatabasePerTenant)
        {
            return GetDefaultDatabaseName();
        }

        // Use the database of the tenant's connection string if available, otherwise the configured pattern
        var fromConnectionString = string.IsNullOrEmpty(tenant.ConnectionString)
            ? null
            : ExtractDatabaseNameFromConnectionString(tenant.ConnectionString);

        return fromConnectionString
            ?? _tenancyOptions.GetDatabaseName(_mongoOptions.DatabaseName, tenantId);
    }

    private string GetDefaultDatabaseName()
    {
        if (string.IsNullOrEmpty(_mongoOptions.DatabaseName))
        {
            throw new InvalidOperationException(
                "No default database name configured. " +
                "Set EncinaMongoDbOptions.DatabaseName in your configuration.");
        }

        return _mongoOptions.DatabaseName;
    }

    private static string? ExtractDatabaseNameFromConnectionString(string connectionString)
    {
        // MongoDB connection strings can have database name after the host:
        // mongodb://localhost:27017/myDatabase
        // mongodb+srv://user:pass@cluster.mongodb.net/myDatabase?options

        try
        {
            var uri = new Uri(connectionString.Replace("mongodb+srv://", "mongodb://", StringComparison.OrdinalIgnoreCase));
            var path = uri.AbsolutePath?.TrimStart('/');

            if (!string.IsNullOrEmpty(path))
            {
                // Remove any query parameters that might be in the path
                var questionMarkIndex = path.IndexOf('?', StringComparison.Ordinal);
                if (questionMarkIndex >= 0)
                {
                    path = path[..questionMarkIndex];
                }

                if (!string.IsNullOrEmpty(path))
                {
                    return path;
                }
            }
        }
        catch (UriFormatException)
        {
            // If we can't parse the connection string, return null
        }

        return null;
    }
}
