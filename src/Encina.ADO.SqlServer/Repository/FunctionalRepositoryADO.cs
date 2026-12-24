using System.Data;
using System.Globalization;
using System.Reflection;
using Encina;
using Encina.DomainModeling;
using Encina.DomainModeling.Auditing;
using Encina.DomainModeling.Concurrency;
using LanguageExt;
using Microsoft.Data.SqlClient;
using static LanguageExt.Prelude;

namespace Encina.ADO.SqlServer.Repository;

/// <summary>
/// ADO.NET implementation of <see cref="IFunctionalRepository{TEntity, TId}"/>
/// with Railway Oriented Programming error handling for SQL Server.
/// </summary>
/// <typeparam name="TEntity">The entity type.</typeparam>
/// <typeparam name="TId">The entity identifier type.</typeparam>
/// <remarks>
/// <para>
/// This repository uses raw ADO.NET commands for maximum performance and zero overhead.
/// All SQL is parameterized to prevent injection attacks.
/// </para>
/// <para>
/// For true async operations, the command is checked for <see cref="SqlCommand"/>
/// and native async methods are used when available.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // Configure mapping
/// services.AddEncinaRepository&lt;Order, Guid&gt;(mapping =&gt;
/// {
///     mapping.ToTable("Orders")
///         .HasId(o =&gt; o.Id)
///         .MapProperty(o =&gt; o.CustomerId, "CustomerId")
///         .MapProperty(o =&gt; o.Total, "Total");
/// });
///
/// // Use repository
/// public class OrderService(IFunctionalRepository&lt;Order, Guid&gt; repository)
/// {
///     public Task&lt;Either&lt;EncinaError, Order&gt;&gt; GetOrderAsync(Guid id, CancellationToken ct)
///         =&gt; repository.GetByIdAsync(id, ct);
/// }
/// </code>
/// </example>
public sealed class FunctionalRepositoryADO<TEntity, TId> : IFunctionalRepository<TEntity, TId>
    where TEntity : class, new()
    where TId : notnull
{
    private readonly IDbConnection _connection;
    private readonly IEntityMapping<TEntity, TId> _mapping;
    private readonly SpecificationSqlBuilder<TEntity> _sqlBuilder;
    private readonly IRequestContext? _requestContext;
    private readonly TimeProvider _timeProvider;

    // Cached SQL statements
    private readonly string _selectByIdSql;
    private readonly string _selectAllSql;
    private readonly string _insertSql;
    private readonly string _updateSql;
    private readonly string _deleteByIdSql;
    private readonly string _countSql;
    private readonly string _existsSql;

    // Cached property info for entity materialization
    private readonly Dictionary<string, PropertyInfo> _propertyCache;

    /// <summary>
    /// Initializes a new instance of the <see cref="FunctionalRepositoryADO{TEntity, TId}"/> class.
    /// </summary>
    /// <param name="connection">The database connection.</param>
    /// <param name="mapping">The entity mapping configuration.</param>
    /// <param name="requestContext">Optional request context for audit fields.</param>
    /// <param name="timeProvider">Optional time provider for audit timestamps.</param>
    public FunctionalRepositoryADO(
        IDbConnection connection,
        IEntityMapping<TEntity, TId> mapping,
        IRequestContext? requestContext = null,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(mapping);

        _connection = connection;
        _mapping = mapping;
        _sqlBuilder = new SpecificationSqlBuilder<TEntity>(mapping.ColumnMappings);
        _requestContext = requestContext;
        _timeProvider = timeProvider ?? TimeProvider.System;

        // Build property cache for entity materialization
        _propertyCache = typeof(TEntity).GetProperties()
            .Where(p => mapping.ColumnMappings.ContainsKey(p.Name))
            .ToDictionary(p => p.Name);

        // Pre-build SQL statements
        _selectByIdSql = BuildSelectByIdSql();
        _selectAllSql = BuildSelectAllSql();
        _insertSql = BuildInsertSql();
        _updateSql = BuildUpdateSql();
        _deleteByIdSql = BuildDeleteByIdSql();
        _countSql = BuildCountSql();
        _existsSql = BuildExistsSql();
    }

    #region Read Operations

    /// <inheritdoc/>
    public async Task<Either<EncinaError, TEntity>> GetByIdAsync(
        TId id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await EnsureConnectionOpenAsync(cancellationToken).ConfigureAwait(false);

            using var command = _connection.CreateCommand();
            command.CommandText = _selectByIdSql;
            AddParameter(command, "@Id", id);

            using var reader = await ExecuteReaderAsync(command, cancellationToken).ConfigureAwait(false);

            if (await ReadAsync(reader, cancellationToken).ConfigureAwait(false))
            {
                var entity = MapReaderToEntity(reader);
                return Right<EncinaError, TEntity>(entity);
            }

            return Left<EncinaError, TEntity>(RepositoryErrors.NotFound<TEntity, TId>(id));
        }
        catch (Exception ex)
        {
            return Left<EncinaError, TEntity>(
                RepositoryErrors.PersistenceError<TEntity, TId>(id, "GetById", ex));
        }
    }

    /// <inheritdoc/>
    public async Task<Either<EncinaError, IReadOnlyList<TEntity>>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await EnsureConnectionOpenAsync(cancellationToken).ConfigureAwait(false);

            using var command = _connection.CreateCommand();
            command.CommandText = _selectAllSql;

            var entities = await ReadEntitiesAsync(command, cancellationToken).ConfigureAwait(false);
            return Right<EncinaError, IReadOnlyList<TEntity>>(entities);
        }
        catch (Exception ex)
        {
            return Left<EncinaError, IReadOnlyList<TEntity>>(
                RepositoryErrors.PersistenceError<TEntity>("List", ex));
        }
    }

    /// <inheritdoc/>
    public async Task<Either<EncinaError, IReadOnlyList<TEntity>>> ListAsync(
        Specification<TEntity> specification,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(specification);

        try
        {
            await EnsureConnectionOpenAsync(cancellationToken).ConfigureAwait(false);

            var (sql, addParameters) = _sqlBuilder.BuildSelectStatement(_mapping.TableName, specification);

            using var command = _connection.CreateCommand();
            command.CommandText = sql;
            addParameters(command);

            var entities = await ReadEntitiesAsync(command, cancellationToken).ConfigureAwait(false);
            return Right<EncinaError, IReadOnlyList<TEntity>>(entities);
        }
        catch (NotSupportedException ex)
        {
            return Left<EncinaError, IReadOnlyList<TEntity>>(
                RepositoryErrors.InvalidOperation<TEntity>("List", $"Specification not supported: {ex.Message}"));
        }
        catch (Exception ex)
        {
            return Left<EncinaError, IReadOnlyList<TEntity>>(
                RepositoryErrors.PersistenceError<TEntity>("List", ex));
        }
    }

    /// <inheritdoc/>
    public async Task<Either<EncinaError, TEntity>> FirstOrDefaultAsync(
        Specification<TEntity> specification,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(specification);

        try
        {
            await EnsureConnectionOpenAsync(cancellationToken).ConfigureAwait(false);

            var (whereClause, addParameters) = _sqlBuilder.BuildWhereClause(specification);
            var columns = string.Join(", ", _mapping.ColumnMappings.Values.Select(c => $"[{c}]"));
            var sql = $"SELECT TOP 1 {columns} FROM {_mapping.TableName} {whereClause}";

            using var command = _connection.CreateCommand();
            command.CommandText = sql;
            addParameters(command);

            using var reader = await ExecuteReaderAsync(command, cancellationToken).ConfigureAwait(false);

            if (await ReadAsync(reader, cancellationToken).ConfigureAwait(false))
            {
                var entity = MapReaderToEntity(reader);
                return Right<EncinaError, TEntity>(entity);
            }

            return Left<EncinaError, TEntity>(
                RepositoryErrors.NotFound<TEntity>($"specification: {specification.GetType().Name}"));
        }
        catch (NotSupportedException ex)
        {
            return Left<EncinaError, TEntity>(
                RepositoryErrors.InvalidOperation<TEntity>("FirstOrDefault", $"Specification not supported: {ex.Message}"));
        }
        catch (Exception ex)
        {
            return Left<EncinaError, TEntity>(
                RepositoryErrors.PersistenceError<TEntity>("FirstOrDefault", ex));
        }
    }

    /// <inheritdoc/>
    public async Task<Either<EncinaError, int>> CountAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await EnsureConnectionOpenAsync(cancellationToken).ConfigureAwait(false);

            using var command = _connection.CreateCommand();
            command.CommandText = _countSql;

            var result = await ExecuteScalarAsync(command, cancellationToken).ConfigureAwait(false);
            return Right<EncinaError, int>(Convert.ToInt32(result, CultureInfo.InvariantCulture));
        }
        catch (Exception ex)
        {
            return Left<EncinaError, int>(
                RepositoryErrors.PersistenceError<TEntity>("Count", ex));
        }
    }

    /// <inheritdoc/>
    public async Task<Either<EncinaError, int>> CountAsync(
        Specification<TEntity> specification,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(specification);

        try
        {
            await EnsureConnectionOpenAsync(cancellationToken).ConfigureAwait(false);

            var (whereClause, addParameters) = _sqlBuilder.BuildWhereClause(specification);
            var sql = $"SELECT COUNT(*) FROM {_mapping.TableName} {whereClause}";

            using var command = _connection.CreateCommand();
            command.CommandText = sql;
            addParameters(command);

            var result = await ExecuteScalarAsync(command, cancellationToken).ConfigureAwait(false);
            return Right<EncinaError, int>(Convert.ToInt32(result, CultureInfo.InvariantCulture));
        }
        catch (NotSupportedException ex)
        {
            return Left<EncinaError, int>(
                RepositoryErrors.InvalidOperation<TEntity>("Count", $"Specification not supported: {ex.Message}"));
        }
        catch (Exception ex)
        {
            return Left<EncinaError, int>(
                RepositoryErrors.PersistenceError<TEntity>("Count", ex));
        }
    }

    /// <inheritdoc/>
    public async Task<Either<EncinaError, bool>> AnyAsync(
        Specification<TEntity> specification,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(specification);

        try
        {
            await EnsureConnectionOpenAsync(cancellationToken).ConfigureAwait(false);

            var (whereClause, addParameters) = _sqlBuilder.BuildWhereClause(specification);
            var sql = $"SELECT CASE WHEN EXISTS (SELECT 1 FROM {_mapping.TableName} {whereClause}) THEN 1 ELSE 0 END";

            using var command = _connection.CreateCommand();
            command.CommandText = sql;
            addParameters(command);

            var result = await ExecuteScalarAsync(command, cancellationToken).ConfigureAwait(false);
            return Right<EncinaError, bool>(Convert.ToInt32(result, CultureInfo.InvariantCulture) == 1);
        }
        catch (NotSupportedException ex)
        {
            return Left<EncinaError, bool>(
                RepositoryErrors.InvalidOperation<TEntity>("Any", $"Specification not supported: {ex.Message}"));
        }
        catch (Exception ex)
        {
            return Left<EncinaError, bool>(
                RepositoryErrors.PersistenceError<TEntity>("Any", ex));
        }
    }

    /// <inheritdoc/>
    public async Task<Either<EncinaError, bool>> AnyAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await EnsureConnectionOpenAsync(cancellationToken).ConfigureAwait(false);

            using var command = _connection.CreateCommand();
            command.CommandText = _existsSql;

            var result = await ExecuteScalarAsync(command, cancellationToken).ConfigureAwait(false);
            return Right<EncinaError, bool>(Convert.ToInt32(result, CultureInfo.InvariantCulture) == 1);
        }
        catch (Exception ex)
        {
            return Left<EncinaError, bool>(
                RepositoryErrors.PersistenceError<TEntity>("Any", ex));
        }
    }

    /// <inheritdoc/>
    public async Task<Either<EncinaError, PagedResult<TEntity>>> GetPagedAsync(
        PaginationOptions pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pagination);

        try
        {
            await EnsureConnectionOpenAsync(cancellationToken).ConfigureAwait(false);

            // Get total count
            using var countCommand = _connection.CreateCommand();
            countCommand.CommandText = _countSql;

            var countResult = await ExecuteScalarAsync(countCommand, cancellationToken).ConfigureAwait(false);
            var totalCount = Convert.ToInt32(countResult, CultureInfo.InvariantCulture);

            if (totalCount == 0)
            {
                return Right<EncinaError, PagedResult<TEntity>>(
                    PagedResult<TEntity>.Empty(pagination.PageNumber, pagination.PageSize));
            }

            // Get paginated items - SQL Server uses OFFSET...FETCH NEXT (requires ORDER BY)
            var columns = string.Join(", ", _mapping.ColumnMappings.Values.Select(c => $"[{c}]"));
            var sql = $"SELECT {columns} FROM {_mapping.TableName} ORDER BY [{_mapping.IdColumnName}] OFFSET @Skip ROWS FETCH NEXT @PageSize ROWS ONLY";

            using var command = _connection.CreateCommand();
            command.CommandText = sql;
            AddParameter(command, "@Skip", pagination.Skip);
            AddParameter(command, "@PageSize", pagination.PageSize);

            var entities = await ReadEntitiesAsync(command, cancellationToken).ConfigureAwait(false);

            return Right<EncinaError, PagedResult<TEntity>>(
                new PagedResult<TEntity>(entities, pagination.PageNumber, pagination.PageSize, totalCount));
        }
        catch (Exception ex)
        {
            return Left<EncinaError, PagedResult<TEntity>>(
                RepositoryErrors.PersistenceError<TEntity>("GetPaged", ex));
        }
    }

    /// <inheritdoc/>
    public async Task<Either<EncinaError, PagedResult<TEntity>>> GetPagedAsync(
        Specification<TEntity> specification,
        PaginationOptions pagination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(specification);
        ArgumentNullException.ThrowIfNull(pagination);

        try
        {
            await EnsureConnectionOpenAsync(cancellationToken).ConfigureAwait(false);

            var (whereClause, addParameters) = _sqlBuilder.BuildWhereClause(specification);

            // Get filtered count
            var countSql = $"SELECT COUNT(*) FROM {_mapping.TableName} {whereClause}";

            using var countCommand = _connection.CreateCommand();
            countCommand.CommandText = countSql;
            addParameters(countCommand);

            var countResult = await ExecuteScalarAsync(countCommand, cancellationToken).ConfigureAwait(false);
            var totalCount = Convert.ToInt32(countResult, CultureInfo.InvariantCulture);

            if (totalCount == 0)
            {
                return Right<EncinaError, PagedResult<TEntity>>(
                    PagedResult<TEntity>.Empty(pagination.PageNumber, pagination.PageSize));
            }

            // Get paginated items - SQL Server uses OFFSET...FETCH NEXT (requires ORDER BY)
            var columns = string.Join(", ", _mapping.ColumnMappings.Values.Select(c => $"[{c}]"));
            var sql = $"SELECT {columns} FROM {_mapping.TableName} {whereClause} ORDER BY [{_mapping.IdColumnName}] OFFSET @Skip ROWS FETCH NEXT @PageSize ROWS ONLY";

            using var command = _connection.CreateCommand();
            command.CommandText = sql;
            addParameters(command);
            AddParameter(command, "@Skip", pagination.Skip);
            AddParameter(command, "@PageSize", pagination.PageSize);

            var entities = await ReadEntitiesAsync(command, cancellationToken).ConfigureAwait(false);

            return Right<EncinaError, PagedResult<TEntity>>(
                new PagedResult<TEntity>(entities, pagination.PageNumber, pagination.PageSize, totalCount));
        }
        catch (NotSupportedException ex)
        {
            return Left<EncinaError, PagedResult<TEntity>>(
                RepositoryErrors.InvalidOperation<TEntity>("GetPaged", $"Specification not supported: {ex.Message}"));
        }
        catch (Exception ex)
        {
            return Left<EncinaError, PagedResult<TEntity>>(
                RepositoryErrors.PersistenceError<TEntity>("GetPaged", ex));
        }
    }

    /// <inheritdoc/>
    public Task<Either<EncinaError, PagedResult<TEntity>>> GetPagedAsync(
        IPagedSpecification<TEntity> specification,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(specification);

        // IPagedSpecification must be a Specification<TEntity> to be used with SQL builders
        if (specification is not Specification<TEntity> baseSpecification)
        {
            return Task.FromResult<Either<EncinaError, PagedResult<TEntity>>>(
                RepositoryErrors.InvalidOperation<TEntity>(
                    "GetPaged",
                    $"IPagedSpecification must inherit from Specification<{typeof(TEntity).Name}> for ADO.NET providers"));
        }

        var pagination = new PaginationOptions(
            specification.Pagination.PageNumber,
            specification.Pagination.PageSize);

        return GetPagedAsync(baseSpecification, pagination, cancellationToken);
    }

    #endregion

    #region Write Operations

    /// <inheritdoc/>
    public async Task<Either<EncinaError, TEntity>> AddAsync(
        TEntity entity,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        try
        {
            // Populate audit fields before persistence
            AuditFieldPopulator.PopulateForCreate(entity, _requestContext?.UserId, _timeProvider);

            await EnsureConnectionOpenAsync(cancellationToken).ConfigureAwait(false);

            using var command = _connection.CreateCommand();
            command.CommandText = _insertSql;
            AddEntityParameters(command, entity, forInsert: true);

            await ExecuteNonQueryAsync(command, cancellationToken).ConfigureAwait(false);
            return Right<EncinaError, TEntity>(entity);
        }
        catch (Exception ex) when (IsDuplicateKeyException(ex))
        {
            var id = _mapping.GetId(entity);
            return Left<EncinaError, TEntity>(RepositoryErrors.AlreadyExists<TEntity, TId>(id));
        }
        catch (Exception ex)
        {
            return Left<EncinaError, TEntity>(
                RepositoryErrors.PersistenceError<TEntity>("Add", ex));
        }
    }

    /// <inheritdoc/>
    public async Task<Either<EncinaError, TEntity>> UpdateAsync(
        TEntity entity,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        try
        {
            // Populate audit fields before persistence
            AuditFieldPopulator.PopulateForUpdate(entity, _requestContext?.UserId, _timeProvider);

            await EnsureConnectionOpenAsync(cancellationToken).ConfigureAwait(false);

            var id = _mapping.GetId(entity);
            int rowsAffected;

            // Handle versioned entities for optimistic concurrency
            if (entity is IVersionedEntity versionedEntity)
            {
                return await UpdateVersionedAsync(entity, versionedEntity, id, cancellationToken).ConfigureAwait(false);
            }

            // Non-versioned entity - use standard update
            using (var command = _connection.CreateCommand())
            {
                command.CommandText = _updateSql;
                AddEntityParameters(command, entity, forInsert: false);
                AddParameter(command, "@Id", id);

                rowsAffected = await ExecuteNonQueryAsync(command, cancellationToken).ConfigureAwait(false);
            }

            if (rowsAffected == 0)
            {
                return Left<EncinaError, TEntity>(RepositoryErrors.NotFound<TEntity, TId>(id));
            }

            return Right<EncinaError, TEntity>(entity);
        }
        catch (Exception ex)
        {
            return Left<EncinaError, TEntity>(
                RepositoryErrors.PersistenceError<TEntity>("Update", ex));
        }
    }

    /// <inheritdoc/>
    public async Task<Either<EncinaError, Unit>> DeleteAsync(
        TId id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await EnsureConnectionOpenAsync(cancellationToken).ConfigureAwait(false);

            using var command = _connection.CreateCommand();
            command.CommandText = _deleteByIdSql;
            AddParameter(command, "@Id", id);

            var rowsAffected = await ExecuteNonQueryAsync(command, cancellationToken).ConfigureAwait(false);

            if (rowsAffected == 0)
            {
                return Left<EncinaError, Unit>(RepositoryErrors.NotFound<TEntity, TId>(id));
            }

            return Right<EncinaError, Unit>(Unit.Default);
        }
        catch (Exception ex)
        {
            return Left<EncinaError, Unit>(
                RepositoryErrors.PersistenceError<TEntity, TId>(id, "Delete", ex));
        }
    }

    /// <inheritdoc/>
    public async Task<Either<EncinaError, Unit>> DeleteAsync(
        TEntity entity,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        var id = _mapping.GetId(entity);
        return await DeleteAsync(id, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<Either<EncinaError, IReadOnlyList<TEntity>>> AddRangeAsync(
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entities);

        var entityList = entities.ToList();

        try
        {
            // Populate audit fields before persistence
            foreach (var entity in entityList)
            {
                AuditFieldPopulator.PopulateForCreate(entity, _requestContext?.UserId, _timeProvider);
            }

            await EnsureConnectionOpenAsync(cancellationToken).ConfigureAwait(false);

            foreach (var entity in entityList)
            {
                using var command = _connection.CreateCommand();
                command.CommandText = _insertSql;
                AddEntityParameters(command, entity, forInsert: true);

                await ExecuteNonQueryAsync(command, cancellationToken).ConfigureAwait(false);
            }

            return Right<EncinaError, IReadOnlyList<TEntity>>(entityList);
        }
        catch (Exception ex) when (IsDuplicateKeyException(ex))
        {
            return Left<EncinaError, IReadOnlyList<TEntity>>(
                RepositoryErrors.AlreadyExists<TEntity>("One or more entities already exist"));
        }
        catch (Exception ex)
        {
            return Left<EncinaError, IReadOnlyList<TEntity>>(
                RepositoryErrors.PersistenceError<TEntity>("AddRange", ex));
        }
    }

    /// <inheritdoc/>
    public async Task<Either<EncinaError, Unit>> UpdateRangeAsync(
        IEnumerable<TEntity> entities,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entities);

        var entityList = entities.ToList();
        if (entityList.Count == 0)
            return Right<EncinaError, Unit>(Unit.Default);

        // Check if we're dealing with versioned entities
        var hasVersionedEntities = entityList[0] is IVersioned;

        try
        {
            // Populate audit fields before persistence
            foreach (var entity in entityList)
            {
                AuditFieldPopulator.PopulateForUpdate(entity, _requestContext?.UserId, _timeProvider);
            }

            await EnsureConnectionOpenAsync(cancellationToken).ConfigureAwait(false);

            return hasVersionedEntities
                ? await UpdateVersionedRangeAsync(entityList, cancellationToken).ConfigureAwait(false)
                : await UpdateNonVersionedRangeAsync(entityList, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            return Left<EncinaError, Unit>(
                RepositoryErrors.PersistenceError<TEntity>("UpdateRange", ex));
        }
    }

    /// <inheritdoc/>
    public async Task<Either<EncinaError, int>> DeleteRangeAsync(
        Specification<TEntity> specification,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(specification);

        try
        {
            await EnsureConnectionOpenAsync(cancellationToken).ConfigureAwait(false);

            var (whereClause, addParameters) = _sqlBuilder.BuildWhereClause(specification);

            if (string.IsNullOrWhiteSpace(whereClause))
            {
                return Left<EncinaError, int>(
                    RepositoryErrors.InvalidOperation<TEntity>("DeleteRange", "DELETE requires a WHERE clause to prevent accidental data loss."));
            }

            var sql = $"DELETE FROM {_mapping.TableName} {whereClause}";

            using var command = _connection.CreateCommand();
            command.CommandText = sql;
            addParameters(command);

            var deletedCount = await ExecuteNonQueryAsync(command, cancellationToken).ConfigureAwait(false);
            return Right<EncinaError, int>(deletedCount);
        }
        catch (NotSupportedException ex)
        {
            return Left<EncinaError, int>(
                RepositoryErrors.InvalidOperation<TEntity>("DeleteRange", $"Specification not supported: {ex.Message}"));
        }
        catch (Exception ex)
        {
            return Left<EncinaError, int>(
                RepositoryErrors.PersistenceError<TEntity>("DeleteRange", ex));
        }
    }

    #endregion

    #region SQL Generation

    private string BuildSelectByIdSql()
    {
        var columns = string.Join(", ", _mapping.ColumnMappings.Values.Select(c => $"[{c}]"));
        return $"SELECT {columns} FROM {_mapping.TableName} WHERE [{_mapping.IdColumnName}] = @Id";
    }

    private string BuildSelectAllSql()
    {
        var columns = string.Join(", ", _mapping.ColumnMappings.Values.Select(c => $"[{c}]"));
        return $"SELECT {columns} FROM {_mapping.TableName}";
    }

    private string BuildInsertSql()
    {
        var insertableProperties = _mapping.ColumnMappings
            .Where(kvp => !_mapping.InsertExcludedProperties.Contains(kvp.Key))
            .ToList();

        var columns = string.Join(", ", insertableProperties.Select(kvp => $"[{kvp.Value}]"));
        var parameters = string.Join(", ", insertableProperties.Select(kvp => $"@{kvp.Key}"));

        return $"INSERT INTO {_mapping.TableName} ({columns}) VALUES ({parameters})";
    }

    private string BuildUpdateSql()
    {
        var updatableProperties = _mapping.ColumnMappings
            .Where(kvp => !_mapping.UpdateExcludedProperties.Contains(kvp.Key))
            .ToList();

        var setClauses = string.Join(", ", updatableProperties.Select(kvp => $"[{kvp.Value}] = @{kvp.Key}"));

        return $"UPDATE {_mapping.TableName} SET {setClauses} WHERE [{_mapping.IdColumnName}] = @Id";
    }

    // Runs the versioned update of one entity. Its Version advances only when the row was updated; on every other
    // path (conflict, not found, exception, cancellation) the caller's object keeps the version it had (#5659).
    private async Task<Either<EncinaError, TEntity>> UpdateVersionedAsync(
        TEntity entity,
        IVersionedEntity versionedEntity,
        TId id,
        CancellationToken cancellationToken)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = BuildVersionedUpdateSql();
        AddVersionedEntityParameters(command, entity, versionedEntity);
        AddParameter(command, "@Id", id);

        if (await ExecuteNonQueryAsync(command, cancellationToken).ConfigureAwait(false) != 0)
        {
            versionedEntity.Version++;
            return Right<EncinaError, TEntity>(entity);
        }

        // Check if entity exists to distinguish NotFound from ConcurrencyConflict
        using var existsCommand = _connection.CreateCommand();
        existsCommand.CommandText = $"SELECT CASE WHEN EXISTS (SELECT 1 FROM {_mapping.TableName} WHERE [{_mapping.IdColumnName}] = @Id) THEN 1 ELSE 0 END";
        AddParameter(existsCommand, "@Id", id);

        var exists = Convert.ToInt32(await ExecuteScalarAsync(existsCommand, cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);

        // Entity exists but version mismatch - concurrency conflict
        return Left<EncinaError, TEntity>(exists == 1
            ? RepositoryErrors.ConcurrencyConflict<TEntity>(new ConcurrencyConflictInfo<TEntity>(entity, entity, default))
            : RepositoryErrors.NotFound<TEntity, TId>(id));
    }

    // One statement per entity: each entity advances only if its own statement affected a row (#5659).
    private async Task<Either<EncinaError, Unit>> UpdateVersionedRangeAsync(
        List<TEntity> entityList,
        CancellationToken cancellationToken)
    {
        var versionedSql = BuildVersionedUpdateSql();
        var applied = 0;

        foreach (var entity in entityList)
        {
            if (entity is IVersionedEntity versionedEntity)
            {
                using var command = _connection.CreateCommand();
                command.CommandText = versionedSql;
                AddVersionedEntityParameters(command, entity, versionedEntity);
                AddParameter(command, "@Id", _mapping.GetId(entity));

                if (await ExecuteNonQueryAsync(command, cancellationToken).ConfigureAwait(false) > 0)
                {
                    versionedEntity.Version++;
                    applied++;
                }
            }
        }

        // Check for concurrency conflicts: count the entities applied, so one statement that reports several rows
        // cannot hide another that was rejected.
        if (applied < entityList.Count)
        {
            var conflictCount = entityList.Count - applied;
            return Left<EncinaError, Unit>(
                RepositoryErrors.ConcurrencyConflict<TEntity>(
                    new InvalidOperationException($"{conflictCount} entities had version conflicts")));
        }

        return Right<EncinaError, Unit>(Unit.Default);
    }

    private async Task<Either<EncinaError, Unit>> UpdateNonVersionedRangeAsync(
        List<TEntity> entityList,
        CancellationToken cancellationToken)
    {
        foreach (var entity in entityList)
        {
            using var command = _connection.CreateCommand();
            command.CommandText = _updateSql;
            AddEntityParameters(command, entity, forInsert: false);
            AddParameter(command, "@Id", _mapping.GetId(entity));

            await ExecuteNonQueryAsync(command, cancellationToken).ConfigureAwait(false);
        }

        return Right<EncinaError, Unit>(Unit.Default);
    }

    // The new version travels only in the parameters: the object is back to its own version before the command runs.
    private void AddVersionedEntityParameters(IDbCommand command, TEntity entity, IVersionedEntity versionedEntity)
    {
        var originalVersion = versionedEntity.Version;
        try
        {
            versionedEntity.Version = originalVersion + 1;
            AddEntityParameters(command, entity, forInsert: false);
        }
        finally
        {
            versionedEntity.Version = originalVersion;
        }

        AddParameter(command, "@OriginalVersion", originalVersion);
    }

    private string BuildVersionedUpdateSql()
    {
        var updatableProperties = _mapping.ColumnMappings
            .Where(kvp => !_mapping.UpdateExcludedProperties.Contains(kvp.Key))
            .ToList();

        var setClauses = string.Join(", ", updatableProperties.Select(kvp => $"[{kvp.Value}] = @{kvp.Key}"));

        // Add version check to WHERE clause for optimistic concurrency
        return $"UPDATE {_mapping.TableName} SET {setClauses} WHERE [{_mapping.IdColumnName}] = @Id AND [Version] = @OriginalVersion";
    }

    private string BuildDeleteByIdSql()
    {
        return $"DELETE FROM {_mapping.TableName} WHERE [{_mapping.IdColumnName}] = @Id";
    }

    private string BuildCountSql()
    {
        return $"SELECT COUNT(*) FROM {_mapping.TableName}";
    }

    private string BuildExistsSql()
    {
        return $"SELECT CASE WHEN EXISTS (SELECT 1 FROM {_mapping.TableName}) THEN 1 ELSE 0 END";
    }

    #endregion

    #region Entity Materialization

    private TEntity MapReaderToEntity(IDataReader reader)
    {
        var entity = new TEntity();

        foreach (var (propertyName, columnName) in _mapping.ColumnMappings)
        {
            if (!_propertyCache.TryGetValue(propertyName, out var property))
                continue;

            var ordinal = reader.GetOrdinal(columnName);
            if (reader.IsDBNull(ordinal))
                continue;

            var value = reader.GetValue(ordinal);
            var convertedValue = ConvertValue(value, property.PropertyType);
            property.SetValue(entity, convertedValue);
        }

        return entity;
    }

    private static object? ConvertValue(object value, Type targetType)
    {
        if (value is DBNull)
            return null;

        var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

        if (underlyingType == value.GetType())
            return value;

        if (underlyingType.IsEnum)
            return Enum.ToObject(underlyingType, value);

        return Convert.ChangeType(value, underlyingType, CultureInfo.InvariantCulture);
    }

    private async Task<List<TEntity>> ReadEntitiesAsync(IDbCommand command, CancellationToken cancellationToken)
    {
        var entities = new List<TEntity>();

        using var reader = await ExecuteReaderAsync(command, cancellationToken).ConfigureAwait(false);
        while (await ReadAsync(reader, cancellationToken).ConfigureAwait(false))
        {
            entities.Add(MapReaderToEntity(reader));
        }

        return entities;
    }

    #endregion

    #region Parameter Helpers

    private static void AddParameter(IDbCommand command, string name, object? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value ?? DBNull.Value;
        command.Parameters.Add(parameter);
    }

    private void AddEntityParameters(IDbCommand command, TEntity entity, bool forInsert)
    {
        var excludedProperties = forInsert
            ? _mapping.InsertExcludedProperties
            : _mapping.UpdateExcludedProperties;

        foreach (var (propertyName, _) in _mapping.ColumnMappings)
        {
            if (excludedProperties.Contains(propertyName))
                continue;

            if (_propertyCache.TryGetValue(propertyName, out var property))
            {
                var value = property.GetValue(entity);
                AddParameter(command, $"@{propertyName}", value);
            }
        }
    }

    #endregion

    #region Async Helpers

    private async Task EnsureConnectionOpenAsync(CancellationToken cancellationToken)
    {
        if (_connection.State == ConnectionState.Open)
            return;

        if (_connection is SqlConnection sqlConnection)
        {
            await sqlConnection.OpenAsync(cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await Task.Run(_connection.Open, cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task<IDataReader> ExecuteReaderAsync(IDbCommand command, CancellationToken cancellationToken)
    {
        if (command is SqlCommand sqlCommand)
            return await sqlCommand.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        return await Task.Run(command.ExecuteReader, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<int> ExecuteNonQueryAsync(IDbCommand command, CancellationToken cancellationToken)
    {
        if (command is SqlCommand sqlCommand)
            return await sqlCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        return await Task.Run(command.ExecuteNonQuery, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<object?> ExecuteScalarAsync(IDbCommand command, CancellationToken cancellationToken)
    {
        if (command is SqlCommand sqlCommand)
            return await sqlCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);

        return await Task.Run(command.ExecuteScalar, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<bool> ReadAsync(IDataReader reader, CancellationToken cancellationToken)
    {
        if (reader is SqlDataReader sqlReader)
            return await sqlReader.ReadAsync(cancellationToken).ConfigureAwait(false);

        return await Task.Run(reader.Read, cancellationToken).ConfigureAwait(false);
    }

    private static bool IsDuplicateKeyException(Exception ex)
    {
        var message = ex.Message;
        return message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase)
            || message.Contains("unique constraint", StringComparison.OrdinalIgnoreCase)
            || message.Contains("PRIMARY KEY constraint", StringComparison.OrdinalIgnoreCase)
            || message.Contains("violation of PRIMARY KEY", StringComparison.OrdinalIgnoreCase)
            || message.Contains("Cannot insert duplicate key", StringComparison.OrdinalIgnoreCase);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// This operation is not supported for ADO.NET providers because they lack change tracking.
    /// Use <see cref="ImmutableAggregateHelper.PrepareForUpdate{TAggregate}"/> followed by the
    /// standard <c>UpdateAsync</c> method instead.
    /// </remarks>
    public Task<Either<EncinaError, Unit>> UpdateImmutableAsync(
        TEntity modified,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(modified);

        return Task.FromResult<Either<EncinaError, Unit>>(
            RepositoryErrors.OperationNotSupported<TEntity>("UpdateImmutableAsync"));
    }

    #endregion
}
