using LanguageExt;
using MongoDB.Driver;

namespace Encina.MongoDB.Tenancy;

/// <summary>
/// Factory for creating tenant-aware MongoDB collections.
/// </summary>
/// <remarks>
/// <para>
/// Implement this interface to provide database-per-tenant or collection-per-tenant
/// routing. The factory determines the correct database based on the current tenant
/// context and returns the appropriate collection.
/// </para>
/// <para>
/// For shared database scenarios, use the default database from configuration.
/// For database-per-tenant scenarios, each tenant has their own database determined
/// by <see cref="MongoDbTenancyOptions.DatabaseNamePattern"/>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public class OrderService(IMongoCollectionFactory collectionFactory)
/// {
///     public async Task&lt;Either&lt;EncinaError, Order&gt;&gt; GetOrderAsync(string id, CancellationToken ct)
///     {
///         var collection = await collectionFactory.GetCollectionAsync&lt;Order&gt;("orders", ct);
///         return await collection.MapAsync(c => c.Find(o => o.Id == id).FirstOrDefaultAsync(ct));
///     }
/// }
/// </code>
/// </example>
public interface IMongoCollectionFactory
{
    /// <summary>
    /// Gets a MongoDB collection for the current tenant.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="collectionName">The collection name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// A MongoDB collection configured for the current tenant, or a <c>Left</c> with
    /// <c>TenancyErrors.TenantNotFoundCode</c> when the store does not know the tenant, or
    /// <c>TenancyErrors.TenantRequiredCode</c> when there is no tenant and
    /// <see cref="MongoDbTenancyOptions.RequireTenantContext"/> is <c>true</c>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// The returned collection is determined by the tenant isolation strategy:
    /// </para>
    /// <list type="bullet">
    /// <item><b>SharedDatabase:</b> Returns the collection from the default database</item>
    /// <item><b>DatabasePerTenant:</b> Returns the collection from the tenant's database</item>
    /// </list>
    /// <para>
    /// A blank tenant identifier (<c>null</c>, empty or whitespace) means there is no tenant: the default
    /// database is used only when <see cref="MongoDbTenancyOptions.RequireTenantContext"/> is <c>false</c>.
    /// When <see cref="MongoDbTenancyOptions.EnableDatabasePerTenant"/> is <c>false</c> the tenant store is not
    /// consulted and every tenant uses the default database. An exception of the tenant store propagates.
    /// </para>
    /// </remarks>
    ValueTask<Either<EncinaError, IMongoCollection<TEntity>>> GetCollectionAsync<TEntity>(
        string collectionName,
        CancellationToken cancellationToken = default)
        where TEntity : class;

    /// <summary>
    /// Gets a MongoDB collection for a specific tenant.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="collectionName">The collection name.</param>
    /// <param name="tenantId">The tenant identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// A MongoDB collection configured for the specified tenant, or a <c>Left</c> with
    /// <c>TenancyErrors.TenantNotFoundCode</c> when the store does not know the tenant, or
    /// <c>TenancyErrors.TenantRequiredCode</c> when the identifier is whitespace and
    /// <see cref="MongoDbTenancyOptions.RequireTenantContext"/> is <c>true</c>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="collectionName"/> or <paramref name="tenantId"/> is null or empty.
    /// </exception>
    /// <remarks>
    /// Use this method when you need to explicitly specify the tenant,
    /// such as in background jobs or cross-tenant operations.
    /// </remarks>
    ValueTask<Either<EncinaError, IMongoCollection<TEntity>>> GetCollectionForTenantAsync<TEntity>(
        string collectionName,
        string tenantId,
        CancellationToken cancellationToken = default)
        where TEntity : class;

    /// <summary>
    /// Gets the database name for the current tenant without getting a collection.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// The database name for the current tenant, or a <c>Left</c> under the same conditions as
    /// <see cref="GetCollectionAsync{TEntity}"/>.
    /// </returns>
    ValueTask<Either<EncinaError, string>> GetDatabaseNameAsync(CancellationToken cancellationToken = default);
}
