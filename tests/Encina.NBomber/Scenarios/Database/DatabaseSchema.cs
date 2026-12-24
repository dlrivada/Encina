using System.Data.Common;

namespace Encina.NBomber.Scenarios.Database;

/// <summary>
/// Creates the load test tables the relational scenarios write to. Nothing else creates them, so without it
/// every <c>db-tenancy</c> insert fails and the run measures errors.
/// </summary>
internal static class DatabaseSchema
{
    /// <summary>
    /// Gets the idempotent statement that creates <c>load_test_tenants</c>, with the column names the insert of
    /// <c>TenancyScenarioFactory</c> uses for the database type.
    /// </summary>
    /// <param name="databaseType">The database type.</param>
    /// <returns>The statement, or <see langword="null"/> for a database without tables (MongoDB creates collections on write).</returns>
    internal static string? GetCreateTenantTableSql(DatabaseType databaseType) => databaseType switch
    {
        DatabaseType.SqlServer => """
            IF OBJECT_ID(N'load_test_tenants', N'U') IS NULL
            CREATE TABLE load_test_tenants (TenantId NVARCHAR(128) NOT NULL, EntityId BIGINT NOT NULL, CreatedAt DATETIME2 NOT NULL);
            """,
        DatabaseType.PostgreSQL => """
            CREATE TABLE IF NOT EXISTS load_test_tenants (tenant_id VARCHAR(128) NOT NULL, entity_id BIGINT NOT NULL, created_at TIMESTAMPTZ NOT NULL);
            """,
        DatabaseType.MySQL => """
            CREATE TABLE IF NOT EXISTS load_test_tenants (TenantId VARCHAR(128) NOT NULL, EntityId BIGINT NOT NULL, CreatedAt DATETIME(6) NOT NULL);
            """,
        _ => null
    };

    /// <summary>
    /// Gets the statement that indexes <c>load_test_tenants</c> by tenant (the scenarios filter and count by it).
    /// Idempotent for SQL Server and PostgreSQL; for MySQL run it only when <see cref="GetTenantIndexExistsSql"/> finds nothing.
    /// </summary>
    /// <param name="databaseType">The database type.</param>
    /// <returns>The statement, or <see langword="null"/> for a database without tables.</returns>
    internal static string? GetCreateTenantIndexSql(DatabaseType databaseType) => databaseType switch
    {
        DatabaseType.SqlServer => """
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'ix_load_test_tenants_tenant_id' AND object_id = OBJECT_ID(N'load_test_tenants'))
            CREATE INDEX ix_load_test_tenants_tenant_id ON load_test_tenants (TenantId);
            """,
        DatabaseType.PostgreSQL => "CREATE INDEX IF NOT EXISTS ix_load_test_tenants_tenant_id ON load_test_tenants (tenant_id);",
        DatabaseType.MySQL => "CREATE INDEX ix_load_test_tenants_tenant_id ON load_test_tenants (TenantId);",
        _ => null
    };

    /// <summary>
    /// Gets the query that counts the tenant index of MySQL, which cannot create an index conditionally.
    /// </summary>
    /// <param name="databaseType">The database type.</param>
    /// <returns>The query for MySQL, otherwise <see langword="null"/> (the index statement is already idempotent).</returns>
    internal static string? GetTenantIndexExistsSql(DatabaseType databaseType) => databaseType == DatabaseType.MySQL
        ? "SELECT COUNT(*) FROM information_schema.statistics WHERE table_schema = DATABASE() AND table_name = 'load_test_tenants' AND index_name = 'ix_load_test_tenants_tenant_id';"
        : null;

    private static async Task ExecuteAsync(DbConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Creates the load test tables of a relational provider through its own connection.
    /// </summary>
    /// <param name="factory">An initialised provider factory.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    internal static async Task EnsureAsync(IDatabaseProviderFactory factory, CancellationToken cancellationToken)
    {
        var sql = GetCreateTenantTableSql(factory.DatabaseType);
        if (sql is null)
        {
            return;
        }

        var connection = factory.CreateConnection();
        try
        {
            if (connection is not DbConnection dbConnection)
            {
                throw new InvalidOperationException($"Provider '{factory.ProviderName}' returned a connection that is not a DbConnection.");
            }

            if (dbConnection.State != System.Data.ConnectionState.Open)
            {
                await dbConnection.OpenAsync(cancellationToken).ConfigureAwait(false);
            }

            await ExecuteAsync(dbConnection, sql, cancellationToken).ConfigureAwait(false);

            // MySQL has no CREATE INDEX IF NOT EXISTS: ask information_schema first.
            var existsSql = GetTenantIndexExistsSql(factory.DatabaseType);
            if (existsSql is not null)
            {
                await using var probe = dbConnection.CreateCommand();
                probe.CommandText = existsSql;
                var found = Convert.ToInt64(await probe.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), System.Globalization.CultureInfo.InvariantCulture);
                if (found > 0)
                {
                    return;
                }
            }

            await ExecuteAsync(dbConnection, GetCreateTenantIndexSql(factory.DatabaseType)!, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (connection is IAsyncDisposable asyncDisposable)
            {
                await asyncDisposable.DisposeAsync().ConfigureAwait(false);
            }
            else
            {
                connection.Dispose();
            }
        }
    }
}
