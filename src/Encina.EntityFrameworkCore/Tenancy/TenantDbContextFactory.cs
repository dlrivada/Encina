using Encina;
using Encina.Tenancy;
using LanguageExt;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Encina.EntityFrameworkCore.Tenancy;

/// <summary>
/// Factory for creating DbContext instances with tenant-specific configuration.
/// </summary>
/// <typeparam name="TContext">The type of DbContext.</typeparam>
/// <remarks>
/// <para>
/// This factory supports database-per-tenant scenarios by configuring
/// connection strings based on the current tenant context.
/// </para>
/// <para>
/// <b>Supported isolation strategies:</b>
/// <list type="bullet">
/// <item><description><see cref="TenantIsolationStrategy.DatabasePerTenant"/>: Uses tenant-specific connection string</description></item>
/// <item><description><see cref="TenantIsolationStrategy.SchemaPerTenant"/>: Uses default connection with tenant schema</description></item>
/// <item><description><see cref="TenantIsolationStrategy.SharedSchema"/>: Uses default connection</description></item>
/// </list>
/// </para>
/// <para>
/// <b>Fail closed:</b> a tenant id that the store does not know is rejected with
/// <see cref="TenancyErrors.TenantNotFoundCode"/>. A blank tenant id (null, empty or whitespace) is rejected
/// with <see cref="TenancyErrors.TenantRequiredCode"/> while <see cref="TenancyOptions.RequireTenant"/> is
/// <c>true</c>, and uses the default connection string only when it is <c>false</c>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // The tenant connection string is applied only by an options delegate: register one,
/// // and the factory (registered when UseTenancy is enabled) receives it
/// services.AddSingleton&lt;Func&lt;DbContextOptionsBuilder&lt;AppDbContext&gt;, IServiceProvider, TenantInfo?,
///     DbContextOptionsBuilder&lt;AppDbContext&gt;&gt;&gt;((builder, sp, tenant) =>
///     builder.UseNpgsql(tenant is { HasDedicatedDatabase: true } &amp;&amp; !string.IsNullOrWhiteSpace(tenant.ConnectionString)
///         ? tenant.ConnectionString
///         : sp.GetRequiredService&lt;IOptions&lt;TenancyOptions&gt;&gt;().Value.DefaultConnectionString));
///
/// var factory = scope.ServiceProvider.GetRequiredService&lt;TenantDbContextFactory&lt;AppDbContext&gt;&gt;();
/// var result = await factory.CreateDbContextAsync(cancellationToken);
///
/// // A Left carries tenancy.tenant_not_found or tenancy.tenant_required
/// await result.Match(
///     Right: async context => { await using (context) { /* use the context */ } },
///     Left: error => Task.CompletedTask);
/// </code>
/// </example>
public sealed class TenantDbContextFactory<TContext>
    where TContext : DbContext
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ITenantProvider _tenantProvider;
    private readonly ITenantStore _tenantStore;
    private readonly TenancyOptions _tenancyOptions;
    private readonly Func<DbContextOptionsBuilder<TContext>, IServiceProvider, TenantInfo?, DbContextOptionsBuilder<TContext>>? _configureOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantDbContextFactory{TContext}"/> class.
    /// </summary>
    /// <param name="serviceProvider">The service provider.</param>
    /// <param name="tenantProvider">The tenant provider.</param>
    /// <param name="tenantStore">The tenant store.</param>
    /// <param name="tenancyOptions">The tenancy options.</param>
    /// <param name="configureOptions">Optional custom options configurator.</param>
    public TenantDbContextFactory(
        IServiceProvider serviceProvider,
        ITenantProvider tenantProvider,
        ITenantStore tenantStore,
        IOptions<TenancyOptions> tenancyOptions,
        Func<DbContextOptionsBuilder<TContext>, IServiceProvider, TenantInfo?, DbContextOptionsBuilder<TContext>>? configureOptions = null)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _tenantProvider = tenantProvider ?? throw new ArgumentNullException(nameof(tenantProvider));
        _tenantStore = tenantStore ?? throw new ArgumentNullException(nameof(tenantStore));
        _tenancyOptions = tenancyOptions?.Value ?? throw new ArgumentNullException(nameof(tenancyOptions));
        _configureOptions = configureOptions;
    }

    /// <summary>
    /// Creates a new DbContext instance configured for the current tenant.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    /// An <see cref="Either{EncinaError, TContext}"/> containing a new DbContext instance on success.
    /// <see cref="TenancyErrors.TenantNotFoundCode"/> when the store does not know the current tenant id,
    /// <see cref="TenancyErrors.TenantRequiredCode"/> when there is no tenant id and
    /// <see cref="TenancyOptions.RequireTenant"/> is <c>true</c>, or an error when no connection string
    /// can be resolved.
    /// </returns>
    public async ValueTask<Either<EncinaError, TContext>> CreateDbContextAsync(CancellationToken cancellationToken = default)
    {
        var tenant = await ResolveCurrentTenantAsync(cancellationToken);
        return tenant.Bind(resolved => CreateDbContextForTenant(resolved.Info));
    }

    /// <summary>
    /// Creates a new DbContext instance for a specific tenant.
    /// </summary>
    /// <param name="tenantId">The tenant ID. Null, empty or whitespace means no tenant.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    /// An <see cref="Either{EncinaError, TContext}"/> containing a new DbContext instance on success.
    /// <see cref="TenancyErrors.TenantNotFoundCode"/> when the store does not know <paramref name="tenantId"/>,
    /// <see cref="TenancyErrors.TenantRequiredCode"/> when it is blank and
    /// <see cref="TenancyOptions.RequireTenant"/> is <c>true</c>, or an error when no connection string
    /// can be resolved.
    /// </returns>
    public async ValueTask<Either<EncinaError, TContext>> CreateDbContextForTenantAsync(
        string tenantId,
        CancellationToken cancellationToken = default)
    {
        var tenant = string.IsNullOrWhiteSpace(tenantId)
            ? NoTenant()
            : KnownTenant(await _tenantStore.GetTenantAsync(tenantId, cancellationToken));
        return tenant.Bind(resolved => CreateDbContextForTenant(resolved.Info));
    }

    /// <summary>
    /// Gets the connection string for the current tenant.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    /// An <see cref="Either{EncinaError, String}"/> containing the connection string on success.
    /// <see cref="TenancyErrors.TenantNotFoundCode"/> when the store does not know the current tenant id,
    /// <see cref="TenancyErrors.TenantRequiredCode"/> when there is no tenant id and
    /// <see cref="TenancyOptions.RequireTenant"/> is <c>true</c>, or an error when no connection string
    /// can be resolved.
    /// </returns>
    public async ValueTask<Either<EncinaError, string>> GetConnectionStringAsync(CancellationToken cancellationToken = default)
    {
        var tenant = await ResolveCurrentTenantAsync(cancellationToken);
        return tenant.Bind(resolved => GetConnectionStringForTenant(resolved.Info));
    }

    /// <summary>
    /// Configures DbContext options for the current tenant.
    /// </summary>
    /// <param name="optionsBuilder">The options builder to configure.</param>
    /// <remarks>
    /// <para>
    /// This method is synchronous and uses the current tenant context.
    /// For async scenarios, use <see cref="CreateDbContextAsync"/>.
    /// </para>
    /// <para>
    /// Since this is used during DI registration (startup) and by design-time and migration tooling, it throws
    /// <see cref="InvalidOperationException"/> on failure rather than returning Either. An unknown tenant id
    /// (<see cref="TenancyErrors.TenantNotFoundCode"/>) and a missing one while
    /// <see cref="TenancyOptions.RequireTenant"/> is <c>true</c>
    /// (<see cref="TenancyErrors.TenantRequiredCode"/>) throw before any custom configurator runs. The
    /// exception message carries the error code, never a tenant id; a missing connection string has no code,
    /// so the message says which setting to add.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The tenant or the connection string cannot be resolved.</exception>
    public void ConfigureOptions(DbContextOptionsBuilder<TContext> optionsBuilder)
    {
        var tenantId = _tenantProvider.GetCurrentTenantId();

        // Sync lookup - consider caching in production
        var tenant = string.IsNullOrWhiteSpace(tenantId)
            ? NoTenant()
            : KnownTenant(_tenantStore.GetTenantAsync(tenantId).AsTask().GetAwaiter().GetResult());

        // ROP boundary: DI configuration errors must prevent application startup per .NET conventions.
        _ = tenant
            .Bind(resolved => ApplyOptions(optionsBuilder, resolved.Info))
            .Match(
                Right: unit => unit,
                Left: error => throw new InvalidOperationException(Describe(error)));
    }

    private Either<EncinaError, Unit> ApplyOptions(DbContextOptionsBuilder<TContext> optionsBuilder, TenantInfo? tenantInfo)
    {
        if (_configureOptions is not null)
        {
            _configureOptions(optionsBuilder, _serviceProvider, tenantInfo);
            return Unit.Default;
        }

        return GetConnectionStringForTenant(tenantInfo).Map(_ => Unit.Default);
    }

    private static string Describe(EncinaError error)
        => error.GetCode().Match(
            Some: code => $"Tenant resolution failed with error code '{code}'.",
            None: () => error.Message);

    private async ValueTask<Either<EncinaError, ResolvedTenant>> ResolveCurrentTenantAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_tenantProvider.GetCurrentTenantId()))
        {
            return NoTenant();
        }

        return KnownTenant(await _tenantProvider.GetCurrentTenantAsync(cancellationToken));
    }

    // No tenant id: fail closed unless the application opted out with RequireTenant = false.
    private Either<EncinaError, ResolvedTenant> NoTenant()
        => _tenancyOptions.RequireTenant ? TenancyErrors.TenantRequired() : new ResolvedTenant(null);

    // A tenant id the store does not know never falls back to the default database.
    private static Either<EncinaError, ResolvedTenant> KnownTenant(TenantInfo? tenantInfo)
        => tenantInfo is null ? TenancyErrors.TenantNotFound() : new ResolvedTenant(tenantInfo);

    /// <summary>The outcome of tenant resolution: <see cref="Info"/> is null only when no tenant is required.</summary>
    private readonly record struct ResolvedTenant(TenantInfo? Info);

    private Either<EncinaError, TContext> CreateDbContextForTenant(TenantInfo? tenantInfo)
    {
        var optionsBuilder = new DbContextOptionsBuilder<TContext>();

        if (_configureOptions is not null)
        {
            _configureOptions(optionsBuilder, _serviceProvider, tenantInfo);
            return ActivatorUtilities.CreateInstance<TContext>(
                _serviceProvider,
                optionsBuilder.Options);
        }

        // Default behavior: validate connection string resolution
        return GetConnectionStringForTenant(tenantInfo).Map(_ =>
            ActivatorUtilities.CreateInstance<TContext>(
                _serviceProvider,
                optionsBuilder.Options));
    }

    private Either<EncinaError, string> GetConnectionStringForTenant(TenantInfo? tenantInfo)
    {
        // For DatabasePerTenant, use tenant-specific connection string
        if (tenantInfo?.HasDedicatedDatabase == true &&
            !string.IsNullOrWhiteSpace(tenantInfo.ConnectionString))
        {
            return tenantInfo.ConnectionString;
        }

        // Fall back to default connection string
        if (!string.IsNullOrWhiteSpace(_tenancyOptions.DefaultConnectionString))
        {
            return _tenancyOptions.DefaultConnectionString;
        }

        return EncinaError.New(
            "No connection string available. Either configure a tenant-specific connection string " +
            "or set TenancyOptions.DefaultConnectionString.");
    }
}
