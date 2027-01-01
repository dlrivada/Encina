using Encina.Caching;
using Encina.Compliance.Anonymization;
using Encina.Compliance.Anonymization.InMemory;
using Encina.Compliance.GDPR;
using Encina.Compliance.Retention;
using Encina.Database;
using Encina.DomainModeling;
using Encina.DomainModeling.Auditing;
using Encina.EntityFrameworkCore.Auditing;
using Encina.EntityFrameworkCore.BreakTheGlass;
using Encina.EntityFrameworkCore.BulkOperations;
using Encina.EntityFrameworkCore.Caching;
using Encina.EntityFrameworkCore.DeadLetter;
using Encina.EntityFrameworkCore.DomainEvents;
using Encina.EntityFrameworkCore.Health;
using Encina.EntityFrameworkCore.Inbox;
using Encina.EntityFrameworkCore.Modules;
using Encina.EntityFrameworkCore.Outbox;
using Encina.EntityFrameworkCore.ReadWriteSeparation;
using Encina.EntityFrameworkCore.Repository;
using Encina.EntityFrameworkCore.Resilience;
using Encina.EntityFrameworkCore.Sagas;
using Encina.EntityFrameworkCore.Scheduling;
using Encina.EntityFrameworkCore.SoftDelete;
using Encina.EntityFrameworkCore.Temporal;
using Encina.EntityFrameworkCore.Tenancy;
using Encina.EntityFrameworkCore.Transactions;
using Encina.EntityFrameworkCore.UnitOfWork;
using Encina.Messaging;
using Encina.Messaging.Health;
using Encina.Messaging.Inbox;
using Encina.Messaging.Outbox;
using Encina.Messaging.ReadWriteSeparation;
using Encina.Messaging.Sagas;
using Encina.Messaging.Scheduling;
using Encina.Messaging.Transactions;
using Encina.Modules.Isolation;
using Encina.Security.ABAC.Persistence;
using Encina.Security.Audit;
using Encina.Security.BreakTheGlass;
using Encina.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Encina.EntityFrameworkCore;

/// <summary>
/// Extension methods for configuring Encina Entity Framework Core integration.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds Entity Framework Core messaging patterns support to Encina with opt-in configuration.
    /// </summary>
    /// <typeparam name="TDbContext">The type of DbContext.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Configuration action for enabling messaging patterns.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <remarks>
    /// <para>
    /// This method provides a unified configuration for all messaging patterns.
    /// All patterns are opt-in (disabled by default). Enable only what you need:
    /// </para>
    /// <para>
    /// <b>Available Patterns</b>:
    /// <list type="bullet">
    /// <item><description><b>Transactions</b>: Automatic database transaction management</description></item>
    /// <item><description><b>Outbox</b>: Reliable event publishing (at-least-once delivery)</description></item>
    /// <item><description><b>Inbox</b>: Idempotent message processing (exactly-once semantics)</description></item>
    /// <item><description><b>Sagas</b>: Distributed transactions with compensation</description></item>
    /// <item><description><b>Scheduling</b>: Delayed/recurring command execution</description></item>
    /// <item><description><b>Tenancy</b>: Multi-tenant data isolation and automatic tenant assignment</description></item>
    /// <item><description><b>ReadWriteSeparation</b>: Route queries to read replicas and commands to primary</description></item>
    /// <item><description><b>QueryCache</b>: Second-level query caching with automatic invalidation</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// <b>Requirements</b>:
    /// <list type="bullet">
    /// <item><description><typeparamref name="TDbContext"/> must be registered in DI</description></item>
    /// <item><description>Encina must be configured first</description></item>
    /// <item><description>For each enabled pattern, the corresponding DbSet and configuration must be added to your DbContext</description></item>
    /// </list>
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// // Simple app - only transactions
    /// services.AddEncinaEntityFrameworkCore&lt;AppDbContext&gt;(config =>
    /// {
    ///     config.UseTransactions = true;
    /// });
    ///
    /// // Multi-tenant app with tenancy support
    /// services.AddEncinaEntityFrameworkCore&lt;AppDbContext&gt;(config =>
    /// {
    ///     config.UseTransactions = true;
    ///     config.UseTenancy = true;
    ///
    ///     // Configure tenancy-specific options
    ///     config.TenancyOptions.AutoAssignTenantId = true;
    ///     config.TenancyOptions.ValidateTenantOnSave = true;
    /// });
    ///
    /// // Complex distributed system - all patterns
    /// services.AddEncinaEntityFrameworkCore&lt;AppDbContext&gt;(config =>
    /// {
    ///     config.UseTransactions = true;
    ///     config.UseOutbox = true;
    ///     config.UseInbox = true;
    ///     config.UseSagas = true;
    ///     config.UseScheduling = true;
    ///     config.UseTenancy = true;
    ///
    ///     // Configure pattern-specific options
    ///     config.OutboxOptions.ProcessingInterval = TimeSpan.FromSeconds(30);
    ///     config.InboxOptions.MaxRetries = 5;
    /// });
    ///
    /// // Read/Write separation - route queries to replicas
    /// services.AddEncinaEntityFrameworkCore&lt;AppDbContext&gt;(config =>
    /// {
    ///     config.UseReadWriteSeparation = true;
    ///     config.ReadWriteSeparationOptions.WriteConnectionString = "Server=primary;...";
    ///     config.ReadWriteSeparationOptions.ReadConnectionStrings.AddRange(new[]
    ///     {
    ///         "Server=replica1;...",
    ///         "Server=replica2;..."
    ///     });
    ///     config.ReadWriteSeparationOptions.ReplicaStrategy = ReplicaStrategy.RoundRobin;
    /// });
    /// </code>
    /// </example>
    public static IServiceCollection AddEncinaEntityFrameworkCore<TDbContext>(
        this IServiceCollection services,
        Action<MessagingConfiguration> configure)
        where TDbContext : DbContext
    {
        var config = new MessagingConfiguration();
        configure(config);

        // The inbox writes its attempt records on an isolated context created from the injected one's
        // options (ADR-048): fail at registration when the context type cannot be created that way.
        if (config.UseInbox)
        {
            InboxStoreEF.ValidateContextType(typeof(TDbContext));
        }

        // Register TimeProvider for consistent timestamps across all EF Core components
        services.TryAddSingleton(TimeProvider.System);

        // Register the ambient request context accessor so audit/soft-delete/query-cache
        // interceptors can resolve the current context even when the host only wires
        // Encina.EntityFrameworkCore, without the core mediator's AddEncina() (TryAdd is
        // idempotent when both are called).
        services.TryAddSingleton<IRequestContextAccessor, RequestContextAccessor>();

        // Outbox, inbox, saga and scheduling components take IMessageSerializer as a required
        // dependency; TryAdd keeps a registration made by AddEncinaMessageEncryption.
        services.TryAddDefaultMessageSerializer();

        // Register the DbContext as DbContext (non-generic) for behaviors
        services.TryAddScoped<DbContext>(sp => sp.GetRequiredService<TDbContext>());

        // The scope's shared transaction: the transaction behavior, the unit of work and the transactional
        // outbox take a lease on it, so they commit or roll back together (#718).
        AddTransactionAccessor(services);

        // EF Core has its own DbContext-bound TransactionPipelineBehavior (it takes its lease from the
        // DbContext transaction accessor), unlike the generic Encina.Messaging behavior ADO.NET
        // and Dapper share, so this pattern stays registered here instead of going through the
        // shared helper. It registers first so it runs outside the transactional outbox behavior.
        //
        // Recoverability registers before it, so it is the outermost Encina behavior: a retry begins a
        // new transaction instead of re-running inside the failed one (ADR-050). The helper is the
        // one AddMessagingServices uses for ADO.NET and Dapper, so the flag behaves identically.
        MessagingServiceCollectionExtensions.RegisterRecoverability(services, config);
        RegisterTransactionBehavior(services, config.UseTransactions);

        // Register the Outbox, Inbox, Saga and Scheduling patterns through the shared helper, the
        // same registrations ADO.NET and Dapper get from AddMessagingServices, so a change to the
        // shared registrations (for example ISagaRunner/ISagaNotFoundDispatcher) reaches EF Core
        // automatically instead of drifting out of sync with a hand-rolled block (#1333).
        services.AddOutboxInboxSagaSchedulingServices<
            OutboxStoreEF,
            OutboxMessageFactory,
            InboxStoreEF,
            InboxMessageFactory,
            SagaStoreEF,
            SagaStateFactory,
            ScheduledMessageStoreEF,
            ScheduledMessageFactory,
            OutboxProcessor>(
            config.UseOutbox, config.OutboxOptions,
            config.UseInbox, config.InboxOptions,
            config.UseSagas, config.SagaOptions,
            config.UseScheduling, config.SchedulingOptions);

        // Routing slips, content router and scatter-gather are plain services (no pipeline behavior),
        // registered through the same helpers as ADO.NET and Dapper.
        //
        // Soft delete is deliberately not registered through the pipeline here: AddMessagingServices
        // adds SoftDeleteQueryFilterBehavior and ISoftDeleteFilterContext for ADO.NET and Dapper, but EF
        // Core soft delete is SoftDeleteInterceptor plus the named query filter Encina.SoftDelete
        // (see RegisterSoftDeleteInterceptor), so the behavior would be a second, unused mechanism (#2711).
        MessagingServiceCollectionExtensions.RegisterRoutingSlips(services, config);
        MessagingServiceCollectionExtensions.RegisterContentRouter(services, config);
        MessagingServiceCollectionExtensions.RegisterScatterGather(services, config);

        services.AddDeadLetterQueueServices<DeadLetterStoreEF, DeadLetterMessageFactory>(config.UseDeadLetterQueue, config.DeadLetterOptions);

        RegisterTenancy<TDbContext>(services, config);
        RegisterModuleIsolation(services, config);
        RegisterReadWriteSeparation<TDbContext>(services, config);
        RegisterDomainEvents(services, config);
        RegisterAuditingInterceptor<TDbContext>(services, config);
        RegisterAuditLogStore(services, config);
        RegisterSoftDeleteInterceptor<TDbContext>(services, config);
        RegisterInterceptorWiringCheck<TDbContext>(services, config);
        RegisterOperationAuditStore(services, config);
        RegisterReadAuditStore(services, config);
        RegisterBreakTheGlassStore<TDbContext>(services, config);
        RegisterAnonymization(services, config);
        RegisterABACPolicyStore(services, config);
        RegisterTemporalTables(services, config);
        RegisterQueryCache(services, config);
        RegisterProviderHealthCheck(services, config);

        // Register database health monitor for resilience infrastructure
        // EF Core shares the same underlying connection pool as the ADO.NET driver
        services.TryAddSingleton<IDatabaseHealthMonitor>(sp =>
            new EfCoreDatabaseHealthMonitor(sp));

        // Register connection pool monitoring interceptor
        services.TryAddSingleton<ConnectionPoolMonitoringInterceptor>();

        return services;
    }

    /// <summary>
    /// Registers the scope's shared transaction: <see cref="IDbTransactionAccessor"/> and the neutral
    /// <see cref="ITransactionLeaseSource"/> resolved from the same instance (TryAdd, so the application wins).
    /// </summary>
    private static void AddTransactionAccessor(IServiceCollection services)
    {
        services.TryAddScoped<IDbTransactionAccessor, DbContextTransactionAccessor>();
        services.TryAddScoped<ITransactionLeaseSource>(sp => sp.GetRequiredService<IDbTransactionAccessor>());
    }

    /// <summary>
    /// Registers EF Core's own DbContext-bound <see cref="TransactionPipelineBehavior{TRequest, TResponse}"/>
    /// when <paramref name="useTransactions"/> is enabled.
    /// </summary>
    private static void RegisterTransactionBehavior(IServiceCollection services, bool useTransactions)
    {
        if (!useTransactions) return;

        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(TransactionPipelineBehavior<,>));
    }

    /// <summary>
    /// Registers multi-tenancy services when <see cref="MessagingConfiguration.UseTenancy"/> is enabled.
    /// </summary>
    private static void RegisterTenancy<TDbContext>(IServiceCollection services, MessagingConfiguration config)
        where TDbContext : DbContext
    {
        if (!config.UseTenancy) return;

        // Register EF Core tenancy options based on messaging configuration
        var efCoreTenancyOptions = new EfCoreTenancyOptions
        {
            AutoAssignTenantId = config.TenancyOptions.AutoAssignTenantId,
            ValidateTenantOnSave = config.TenancyOptions.ValidateTenantOnSave,
            UseQueryFilters = config.TenancyOptions.UseQueryFilters,
            ThrowOnMissingTenantContext = config.TenancyOptions.RequireTenantContext
        };
        services.AddSingleton(Options.Create(efCoreTenancyOptions));

        // DefaultTenantSchemaConfigurator needs IOptions<TenancyOptions>, which the options system
        // provides. Registering a closed instance here would override the application's Configure calls.
        services.AddOptions();

        // Register default schema configurator if not already registered
        services.TryAddScoped<ITenantSchemaConfigurator, DefaultTenantSchemaConfigurator>();

        // Register TenantDbContextFactory for database-per-tenant scenarios
        services.TryAddScoped<TenantDbContextFactory<TDbContext>>();
    }

    /// <summary>
    /// Registers module isolation services when <see cref="MessagingConfiguration.UseModuleIsolation"/>
    /// is enabled.
    /// </summary>
    private static void RegisterModuleIsolation(IServiceCollection services, MessagingConfiguration config)
    {
        if (!config.UseModuleIsolation) return;

        // Register module isolation options
        services.AddSingleton(config.ModuleIsolationOptions);

        // Register core module isolation services
        services.TryAddSingleton<IModuleSchemaRegistry, ModuleSchemaRegistry>();
        services.TryAddScoped<IModuleExecutionContext, ModuleExecutionContext>();

        // Register the pipeline behavior that sets module context
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ModuleExecutionContextBehavior<,>));

        // Register the interceptor for SQL validation
        services.AddScoped<ModuleSchemaValidationInterceptor>();

        // Register appropriate permission script generator based on configuration
        // (Users can override this with their own generator if needed)
        services.TryAddSingleton<IModulePermissionScriptGenerator, SqlServerPermissionScriptGenerator>();
    }

    /// <summary>
    /// Registers read/write separation services when
    /// <see cref="MessagingConfiguration.UseReadWriteSeparation"/> is enabled.
    /// </summary>
    private static void RegisterReadWriteSeparation<TDbContext>(IServiceCollection services, MessagingConfiguration config)
        where TDbContext : DbContext
    {
        if (!config.UseReadWriteSeparation) return;

        // Register read/write separation options
        services.AddSingleton(config.ReadWriteSeparationOptions);

        RegisterReadWriteConnectionSelector(services, config.ReadWriteSeparationOptions);

        // Register DbContext factory for read/write routing
        services.AddScoped<IReadWriteDbContextFactory<TDbContext>, ReadWriteDbContextFactory<TDbContext>>();

        // Register the pipeline behavior for automatic routing
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ReadWriteRoutingPipelineBehavior<,>));

        // Register health check for read/write separation
        services.AddSingleton<IEncinaHealthCheck, ReadWriteSeparationHealthCheck>();
    }

    /// <summary>
    /// Registers the replica-aware or primary-only <see cref="IReadWriteConnectionSelector"/>,
    /// depending on whether read replicas are configured.
    /// </summary>
    private static void RegisterReadWriteConnectionSelector(
        IServiceCollection services, ReadWriteSeparationOptions options)
    {
        // Create and register the replica selector only if replicas are configured
        if (options.ReadConnectionStrings.Count > 0)
        {
            var replicaSelector = ReplicaSelectorFactory.Create(options);
            services.AddSingleton<IReplicaSelector>(replicaSelector);

            // Register connection selector with replica support
            services.AddSingleton<IReadWriteConnectionSelector>(sp =>
                new ReadWriteConnectionSelector(options, sp.GetRequiredService<IReplicaSelector>()));
            return;
        }

        // Register connection selector without replica support (uses primary for all operations)
        services.AddSingleton<IReadWriteConnectionSelector>(
            new ReadWriteConnectionSelector(options, replicaSelector: null));
    }

    /// <summary>
    /// Registers the domain event dispatcher interceptor when
    /// <see cref="MessagingConfiguration.UseDomainEvents"/> is enabled.
    /// </summary>
    private static void RegisterDomainEvents(IServiceCollection services, MessagingConfiguration config)
    {
        if (!config.UseDomainEvents) return;

        // Register domain event dispatcher options
        var dispatcherOptions = new DomainEventDispatcherOptions
        {
            Enabled = config.DomainEventsOptions.Enabled,
            StopOnFirstError = config.DomainEventsOptions.StopOnFirstError,
            RequireINotification = config.DomainEventsOptions.RequireINotification,
            ClearEventsAfterDispatch = config.DomainEventsOptions.ClearEventsAfterDispatch
        };
        services.TryAddSingleton(dispatcherOptions);

        // Register the interceptor as singleton
        services.TryAddSingleton<DomainEventDispatcherInterceptor>();
    }

    /// <summary>
    /// Registers the audit interceptor when <see cref="MessagingConfiguration.UseAuditing"/> is enabled.
    /// </summary>
    private static void RegisterAuditingInterceptor<TDbContext>(IServiceCollection services, MessagingConfiguration config)
        where TDbContext : DbContext
    {
        if (!config.UseAuditing) return;

        // Register audit interceptor options
        var auditOptions = new AuditInterceptorOptions
        {
            Enabled = true,
            TrackCreatedAt = config.AuditingOptions.TrackCreatedAt,
            TrackCreatedBy = config.AuditingOptions.TrackCreatedBy,
            TrackModifiedAt = config.AuditingOptions.TrackModifiedAt,
            TrackModifiedBy = config.AuditingOptions.TrackModifiedBy,
            LogAuditChanges = config.AuditingOptions.LogAuditChanges,
            LogChangesToStore = config.AuditingOptions.LogChangesToStore
        };
        services.TryAddSingleton(auditOptions);

        // Register TimeProvider for consistent timestamps
        services.TryAddSingleton(TimeProvider.System);

        // Register the interceptor as singleton. The scoped IAuditLogStore is not injected: a singleton that takes a
        // scoped service fails with a circular dependency at the first context. The audit log write that needs a
        // store lands with #2477; until then AuditingOptions.LogChangesToStore is rejected at host start.
        services.TryAddSingleton(static sp => new AuditInterceptor(
            sp,
            sp.GetRequiredService<AuditInterceptorOptions>(),
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<AuditInterceptor>>()));

        // The instance attached to TDbContext has the options of this registration: a registration for another
        // context type never decides them (the unkeyed instance above keeps the first registration's options).
        services.AddKeyedSingleton(typeof(TDbContext), (sp, _) => new AuditInterceptor(
            sp,
            auditOptions,
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<AuditInterceptor>>()));

        // Attach it to the DbContext: registering the type alone does nothing (#5612).
        DbContextInterceptorWiring.Attach<TDbContext, AuditInterceptor>(services, typeof(TDbContext));
    }

    /// <summary>
    /// Registers the host start check that an enabled audit or soft delete option is not silently ignored (#5612).
    /// </summary>
    private static void RegisterInterceptorWiringCheck<TDbContext>(IServiceCollection services, MessagingConfiguration config)
        where TDbContext : DbContext
    {
        if (!config.UseAuditing && !config.UseSoftDelete) return;

        // The expectations follow the interceptors that are effectively registered: a later call adds to the earlier
        // ones (an audit interceptor attached by an earlier call is still attached), like the keyed interceptors.
        var earlier = services
            .LastOrDefault(static d => d.ServiceType == typeof(InterceptorWiringExpectations<TDbContext>))
            ?.ImplementationInstance as InterceptorWiringExpectations<TDbContext>;
        services.Replace(ServiceDescriptor.Singleton(new InterceptorWiringExpectations<TDbContext>(
            config.UseAuditing,
            config.UseSoftDelete,
            config.UseAuditing && config.AuditingOptions.LogChangesToStore).After(earlier)));
        services.TryAddEnumerable(ServiceDescriptor.Singleton<
            Microsoft.Extensions.Hosting.IHostedService, InterceptorWiringStartupCheck<TDbContext>>());
    }

    /// <summary>
    /// Registers the persistent audit log store when
    /// <see cref="MessagingConfiguration.UseAuditLogStore"/> is enabled.
    /// </summary>
    private static void RegisterAuditLogStore(IServiceCollection services, MessagingConfiguration config)
    {
        if (!config.UseAuditLogStore) return;

        // Register persistent audit log store
        services.AddScoped<IAuditLogStore, AuditLogStoreEF>();
    }

    /// <summary>
    /// Registers the soft delete interceptor when <see cref="MessagingConfiguration.UseSoftDelete"/>
    /// is enabled.
    /// </summary>
    private static void RegisterSoftDeleteInterceptor<TDbContext>(IServiceCollection services, MessagingConfiguration config)
        where TDbContext : DbContext
    {
        if (!config.UseSoftDelete) return;

        // Register soft delete interceptor options
        var softDeleteOptions = new SoftDeleteInterceptorOptions
        {
            Enabled = true,
            TrackDeletedAt = config.SoftDeleteOptions.TrackDeletedAt,
            TrackDeletedBy = config.SoftDeleteOptions.TrackDeletedBy,
            LogSoftDeletes = config.SoftDeleteOptions.LogSoftDeletes
        };
        services.TryAddSingleton(softDeleteOptions);

        // Register TimeProvider for consistent timestamps (if not already registered by UseAuditing)
        services.TryAddSingleton(TimeProvider.System);

        // Register the interceptor as singleton
        services.TryAddSingleton<SoftDeleteInterceptor>();

        // Per context type, like the audit interceptor: each context has the options of its own registration.
        services.AddKeyedSingleton(typeof(TDbContext), (sp, _) => new SoftDeleteInterceptor(
            sp,
            softDeleteOptions,
            sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<SoftDeleteInterceptor>>()));

        // Attach it to the DbContext: registering the type alone does nothing (#5612).
        DbContextInterceptorWiring.Attach<TDbContext, SoftDeleteInterceptor>(services, typeof(TDbContext));
    }

    /// <summary>
    /// Registers the operation audit trail store when
    /// <see cref="MessagingConfiguration.UseOperationAuditStore"/> is enabled.
    /// </summary>
    private static void RegisterOperationAuditStore(IServiceCollection services, MessagingConfiguration config)
    {
        if (!config.UseOperationAuditStore) return;

        // Same rule as the ADO, Dapper and MongoDB providers: the in-memory default from
        // Encina.Security.Audit is removed so the database store wins in any registration order,
        // and a store the application registered itself is never overridden (#1269).
        OperationAuditStoreRegistration.RemoveInMemoryDefault(services);
        services.TryAddScoped<IOperationAuditStore, OperationAuditStoreEF>();
    }

    /// <summary>
    /// Registers the read audit trail store when <see cref="MessagingConfiguration.UseReadAuditStore"/>
    /// is enabled.
    /// </summary>
    private static void RegisterReadAuditStore(IServiceCollection services, MessagingConfiguration config)
    {
        if (!config.UseReadAuditStore) return;

        // Register read audit trail store (Encina.Security.Audit)
        services.AddScoped<IReadAuditStore, ReadAuditStoreEF>();
    }

    /// <summary>
    /// Registers the break-the-glass elevation store when
    /// <see cref="MessagingConfiguration.UseBreakTheGlassStore"/> is enabled.
    /// </summary>
    /// <remarks>
    /// The store writes through <c>IDbContextFactory&lt;TDbContext&gt;</c>, which the application registers with
    /// <c>AddDbContextFactory</c>: building a provider with scope validation fails when it is missing, because the store's
    /// constructor requires it. The in-memory default is removed so the database store wins in any registration order, and a
    /// store the application registered itself is never overridden.
    /// </remarks>
    private static void RegisterBreakTheGlassStore<TDbContext>(IServiceCollection services, MessagingConfiguration config)
        where TDbContext : DbContext
    {
        if (!config.UseBreakTheGlassStore) return;

        for (var i = services.Count - 1; i >= 0; i--)
        {
            if (services[i].ServiceType == typeof(IBreakTheGlassStore) &&
                services[i].ImplementationType == typeof(InMemoryBreakTheGlassStore))
            {
                services.RemoveAt(i);
            }
        }

        services.TryAddScoped<IBreakTheGlassStore, BreakTheGlassStoreEF<TDbContext>>();
    }

    /// <summary>
    /// Registers the Anonymization token mapping store when
    /// <see cref="MessagingConfiguration.UseAnonymization"/> is enabled.
    /// </summary>
    private static void RegisterAnonymization(IServiceCollection services, MessagingConfiguration config)
    {
        if (!config.UseAnonymization) return;

        RemoveInMemoryTokenMappingStore(services);

        services.TryAddScoped<ITokenMappingStore, Anonymization.TokenMappingStoreEF>();
    }

    /// <summary>
    /// Removes the in-memory default <see cref="ITokenMappingStore"/> from
    /// <c>Encina.Compliance.Anonymization</c> so the database-backed store wins regardless of the
    /// order in which <c>AddEncinaAnonymization</c> and this provider run. A custom
    /// <see cref="ITokenMappingStore"/> the application registered itself is never removed here, so
    /// it keeps winning (#1295).
    /// </summary>
    private static void RemoveInMemoryTokenMappingStore(IServiceCollection services)
    {
        for (var i = services.Count - 1; i >= 0; i--)
        {
            if (services[i].ServiceType == typeof(ITokenMappingStore) &&
                services[i].ImplementationType == typeof(InMemoryTokenMappingStore))
            {
                services.RemoveAt(i);
            }
        }
    }

    // Retention: migrated to Marten event sourcing (registered in Encina.Compliance.Retention)

    /// <summary>
    /// Registers the ABAC policy store when <see cref="MessagingConfiguration.UseABACPolicyStore"/>
    /// is enabled.
    /// </summary>
    private static void RegisterABACPolicyStore(IServiceCollection services, MessagingConfiguration config)
    {
        if (!config.UseABACPolicyStore) return;

        services.TryAddScoped<IPolicyStore, ABAC.PolicyStoreEF>();
    }

    /// <summary>
    /// Registers temporal table options when <see cref="MessagingConfiguration.UseTemporalTables"/>
    /// is enabled.
    /// </summary>
    private static void RegisterTemporalTables(IServiceCollection services, MessagingConfiguration config)
    {
        if (!config.UseTemporalTables) return;

        // Register temporal table options for point-in-time queries
        services.TryAddSingleton(config.TemporalTableOptions);
    }

    /// <summary>
    /// Registers query caching services when <see cref="MessagingConfiguration.UseQueryCache"/> is
    /// enabled.
    /// </summary>
    private static void RegisterQueryCache(IServiceCollection services, MessagingConfiguration config)
    {
        if (!config.UseQueryCache) return;

        // Register query caching services, mapping messaging-level options to provider-specific options
        services.AddQueryCaching(options =>
        {
            options.Enabled = config.QueryCacheOptions.Enabled;
            options.DefaultExpiration = config.QueryCacheOptions.DefaultExpiration;
            options.KeyPrefix = config.QueryCacheOptions.KeyPrefix;
            options.ThrowOnCacheErrors = config.QueryCacheOptions.ThrowOnCacheErrors;
        });
    }

    /// <summary>
    /// Registers the provider health check when
    /// <see cref="MessagingConfiguration.ProviderHealthCheck"/> is enabled.
    /// </summary>
    private static void RegisterProviderHealthCheck(IServiceCollection services, MessagingConfiguration config)
    {
        if (!config.ProviderHealthCheck.Enabled) return;

        services.AddSingleton(config.ProviderHealthCheck);
        services.AddSingleton<IEncinaHealthCheck, EntityFrameworkCoreHealthCheck>();
    }

    /// <summary>
    /// Adds Entity Framework Core messaging patterns support with default configuration (no patterns enabled).
    /// </summary>
    /// <typeparam name="TDbContext">The type of DbContext.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <remarks>
    /// This overload registers the DbContext mapping but doesn't enable any patterns.
    /// Use the overload with configuration action to enable patterns.
    /// </remarks>
    public static IServiceCollection AddEncinaEntityFrameworkCore<TDbContext>(
        this IServiceCollection services)
        where TDbContext : DbContext
    {
        // Register the ambient request context accessor so audit/soft-delete/query-cache
        // interceptors can resolve the current context even when the host only wires this
        // no-pattern overload, without the core mediator's AddEncina() (TryAdd is idempotent
        // when both are called).
        services.TryAddSingleton<IRequestContextAccessor, RequestContextAccessor>();

        // Just register DbContext mapping, no patterns enabled
        services.TryAddScoped<DbContext>(sp => sp.GetRequiredService<TDbContext>());
        AddTransactionAccessor(services);
        return services;
    }

    /// <summary>
    /// Adds a functional repository for an entity type with Railway Oriented Programming support.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <typeparam name="TId">The entity identifier type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <remarks>
    /// <para>
    /// This method registers both <see cref="IFunctionalRepository{TEntity, TId}"/> and
    /// <see cref="IFunctionalReadRepository{TEntity, TId}"/> with scoped lifetime.
    /// </para>
    /// <para>
    /// The repository uses <see cref="DbContext"/> which must be registered separately.
    /// Typically, you would call <see cref="AddEncinaEntityFrameworkCore{TDbContext}(IServiceCollection)"/>
    /// first to register the DbContext mapping.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// // Register DbContext and repository
    /// services.AddDbContext&lt;AppDbContext&gt;(options => ...);
    /// services.AddEncinaEntityFrameworkCore&lt;AppDbContext&gt;();
    /// services.AddEncinaRepository&lt;Order, OrderId&gt;();
    ///
    /// // Use in a service
    /// public class OrderService(IFunctionalRepository&lt;Order, OrderId&gt; repository)
    /// {
    ///     public Task&lt;Either&lt;EncinaError, Order&gt;&gt; GetOrderAsync(OrderId id, CancellationToken ct)
    ///         =&gt; repository.GetByIdAsync(id, ct);
    /// }
    /// </code>
    /// </example>
    public static IServiceCollection AddEncinaRepository<TEntity, TId>(
        this IServiceCollection services)
        where TEntity : class
        where TId : notnull
    {
        // Register the concrete implementation
        services.TryAddScoped<FunctionalRepositoryEF<TEntity, TId>>();

        // Register both interfaces pointing to the same implementation
        services.TryAddScoped<IFunctionalRepository<TEntity, TId>>(
            sp => sp.GetRequiredService<FunctionalRepositoryEF<TEntity, TId>>());

        services.TryAddScoped<IFunctionalReadRepository<TEntity, TId>>(
            sp => sp.GetRequiredService<FunctionalRepositoryEF<TEntity, TId>>());

        return services;
    }

    /// <summary>
    /// Adds a read-only functional repository for an entity type with Railway Oriented Programming support.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <typeparam name="TId">The entity identifier type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <remarks>
    /// <para>
    /// This method registers only <see cref="IFunctionalReadRepository{TEntity, TId}"/> with scoped lifetime.
    /// Use this when you only need read operations for CQRS query handlers.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// // Register read-only repository for query handlers
    /// services.AddEncinaReadRepository&lt;Order, OrderId&gt;();
    ///
    /// // Use in a query handler
    /// public class GetOrderHandler(IFunctionalReadRepository&lt;Order, OrderId&gt; repository)
    /// {
    ///     public Task&lt;Either&lt;EncinaError, OrderDto&gt;&gt; HandleAsync(GetOrderQuery query, CancellationToken ct)
    ///         =&gt; repository.GetByIdAsync(query.Id, ct).Map(o =&gt; new OrderDto(o));
    /// }
    /// </code>
    /// </example>
    public static IServiceCollection AddEncinaReadRepository<TEntity, TId>(
        this IServiceCollection services)
        where TEntity : class
        where TId : notnull
    {
        services.TryAddScoped<IFunctionalReadRepository<TEntity, TId>, FunctionalRepositoryEF<TEntity, TId>>();

        return services;
    }

    /// <summary>
    /// Adds Unit of Work pattern support for Entity Framework Core.
    /// </summary>
    /// <typeparam name="TDbContext">The type of DbContext.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <remarks>
    /// <para>
    /// <b>This is completely optional.</b> Most applications work perfectly fine using
    /// <c>DbContext</c> directly. The <c>DbContext</c> is already a Unit of Work.
    /// </para>
    /// <para>
    /// Consider using this when you need:
    /// <list type="bullet">
    /// <item><description>Explicit transaction control with Railway Oriented Programming</description></item>
    /// <item><description>Coordination between different repository instances</description></item>
    /// <item><description>Clear separation of read and write operations</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// <b>Requirements</b>:
    /// <list type="bullet">
    /// <item><description><typeparamref name="TDbContext"/> must be registered in DI</description></item>
    /// <item><description>Call <see cref="AddEncinaEntityFrameworkCore{TDbContext}(IServiceCollection)"/> first</description></item>
    /// </list>
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// // Registration
    /// services.AddDbContext&lt;AppDbContext&gt;(options => ...);
    /// services.AddEncinaEntityFrameworkCore&lt;AppDbContext&gt;();
    /// services.AddEncinaUnitOfWork&lt;AppDbContext&gt;();
    ///
    /// // Usage in a handler
    /// public class TransferHandler(IUnitOfWork unitOfWork)
    /// {
    ///     public async Task&lt;Either&lt;EncinaError, Unit&gt;&gt; HandleAsync(TransferCommand cmd, CancellationToken ct)
    ///     {
    ///         var accounts = unitOfWork.Repository&lt;Account, AccountId&gt;();
    ///
    ///         var beginResult = await unitOfWork.BeginTransactionAsync(ct);
    ///         if (beginResult.IsLeft) return beginResult;
    ///
    ///         // ... perform operations
    ///
    ///         var saveResult = await unitOfWork.SaveChangesAsync(ct);
    ///         if (saveResult.IsLeft)
    ///         {
    ///             await unitOfWork.RollbackAsync(ct);
    ///             return saveResult.Map(_ =&gt; Unit.Default);
    ///         }
    ///
    ///         return await unitOfWork.CommitAsync(ct);
    ///     }
    /// }
    /// </code>
    /// </example>
    public static IServiceCollection AddEncinaUnitOfWork<TDbContext>(
        this IServiceCollection services)
        where TDbContext : DbContext
    {
        // Ensure DbContext is registered as DbContext (non-generic)
        services.TryAddScoped<DbContext>(sp => sp.GetRequiredService<TDbContext>());

        // The unit of work takes a lease on the scope's shared transaction, so it needs the accessor.
        AddTransactionAccessor(services);

        // Register UnitOfWork with scoped lifetime
        services.TryAddScoped<IUnitOfWork, UnitOfWorkEF>();

        return services;
    }

    /// <summary>
    /// Adds a soft delete repository for an entity type with soft delete support.
    /// </summary>
    /// <typeparam name="TEntity">The entity type that implements <see cref="ISoftDeletable"/>.</typeparam>
    /// <typeparam name="TId">The entity identifier type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <remarks>
    /// <para>
    /// This method registers <see cref="ISoftDeleteRepository{TEntity, TId}"/> with scoped lifetime.
    /// The repository provides operations for querying soft-deleted entities, restoring them,
    /// and performing hard deletes.
    /// </para>
    /// <para>
    /// <b>Requirements</b>:
    /// <list type="bullet">
    /// <item><description><see cref="DbContext"/> must be registered in DI</description></item>
    /// <item><description><typeparamref name="TEntity"/> must implement <see cref="ISoftDeletable"/></description></item>
    /// <item><description>For restore operations, entity should implement <see cref="ISoftDeletableEntity"/></description></item>
    /// </list>
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// // Register DbContext and soft delete repository
    /// services.AddDbContext&lt;AppDbContext&gt;(options => ...);
    /// services.AddEncinaEntityFrameworkCore&lt;AppDbContext&gt;(config =>
    /// {
    ///     config.UseSoftDelete = true;
    /// });
    /// services.AddEncinaSoftDeleteRepository&lt;Order, OrderId&gt;();
    ///
    /// // Use in a service
    /// public class OrderService(ISoftDeleteRepository&lt;Order, OrderId&gt; repository)
    /// {
    ///     public Task&lt;Either&lt;RepositoryError, Order&gt;&gt; RestoreOrderAsync(OrderId id, CancellationToken ct)
    ///         =&gt; repository.RestoreAsync(id, ct);
    ///
    ///     public Task&lt;Either&lt;RepositoryError, Unit&gt;&gt; PermanentDeleteAsync(OrderId id, CancellationToken ct)
    ///         =&gt; repository.HardDeleteAsync(id, ct);
    /// }
    /// </code>
    /// </example>
    public static IServiceCollection AddEncinaSoftDeleteRepository<TEntity, TId>(
        this IServiceCollection services)
        where TEntity : class, IEntity<TId>, ISoftDeletable
        where TId : notnull
    {
        services.TryAddScoped<ISoftDeleteRepository<TEntity, TId>, SoftDeleteRepositoryEF<TEntity, TId>>();

        return services;
    }

    /// <summary>
    /// Adds a temporal repository for an entity type with SQL Server temporal table support.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <typeparam name="TId">The entity identifier type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <remarks>
    /// <para>
    /// This method registers <see cref="ITemporalRepository{TEntity, TId}"/> with scoped lifetime.
    /// The repository provides point-in-time query capabilities for entities stored in
    /// SQL Server temporal tables (system-versioned tables).
    /// </para>
    /// <para>
    /// <b>Requirements</b>:
    /// <list type="bullet">
    /// <item><description><see cref="DbContext"/> must be registered in DI</description></item>
    /// <item><description>SQL Server 2016 or later</description></item>
    /// <item><description>Entity must be configured as temporal using <c>ConfigureTemporalTable</c></description></item>
    /// <item><description><see cref="MessagingConfiguration.UseTemporalTables"/> must be enabled</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// <b>Temporal Query Capabilities</b>:
    /// <list type="bullet">
    /// <item><description><c>GetAsOfAsync</c>: Query entity state at a specific point in time</description></item>
    /// <item><description><c>GetHistoryAsync</c>: Retrieve all historical versions of an entity</description></item>
    /// <item><description><c>GetChangedBetweenAsync</c>: Query changes within a time range</description></item>
    /// <item><description><c>ListAsOfAsync</c>: Combine point-in-time queries with specifications</description></item>
    /// </list>
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// // Register DbContext and temporal repository
    /// services.AddDbContext&lt;AppDbContext&gt;(options => ...);
    /// services.AddEncinaEntityFrameworkCore&lt;AppDbContext&gt;(config =>
    /// {
    ///     config.UseTemporalTables = true;
    /// });
    /// services.AddEncinaTemporalRepository&lt;Order, OrderId&gt;();
    ///
    /// // Use in a service
    /// public class OrderAuditService(ITemporalRepository&lt;Order, OrderId&gt; repository)
    /// {
    ///     public Task&lt;Either&lt;RepositoryError, Order&gt;&gt; GetOrderLastWeekAsync(OrderId id, CancellationToken ct)
    ///         =&gt; repository.GetAsOfAsync(id, DateTime.UtcNow.AddDays(-7), ct);
    ///
    ///     public Task&lt;Either&lt;RepositoryError, IReadOnlyList&lt;Order&gt;&gt;&gt; GetOrderHistoryAsync(OrderId id, CancellationToken ct)
    ///         =&gt; repository.GetHistoryAsync(id, ct);
    /// }
    /// </code>
    /// </example>
    public static IServiceCollection AddEncinaTemporalRepository<TEntity, TId>(
        this IServiceCollection services)
        where TEntity : class, IEntity<TId>
        where TId : notnull
    {
        services.TryAddScoped<ITemporalRepository<TEntity, TId>, TemporalRepositoryEF<TEntity, TId>>();

        return services;
    }

    /// <summary>
    /// Registers bulk operations for an entity type using Entity Framework Core.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <remarks>
    /// <para>
    /// Registers <see cref="IBulkOperations{TEntity}"/> implemented by
    /// <see cref="BulkOperationsEF{TEntity}"/> with scoped lifetime.
    /// </para>
    /// <para>
    /// <b>Requirements</b>:
    /// <list type="bullet">
    /// <item><description><see cref="DbContext"/> must be registered in DI</description></item>
    /// <item><description><typeparamref name="TEntity"/> must be configured in the DbContext model</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// Unlike ADO.NET and Dapper providers, EF Core implementation uses
    /// <see cref="DbContext.Model"/> metadata for automatic column mapping resolution.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// // Register DbContext and bulk operations
    /// services.AddDbContext&lt;AppDbContext&gt;(options => ...);
    /// services.AddEncinaEntityFrameworkCore&lt;AppDbContext&gt;();
    /// services.AddEncinaBulkOperations&lt;Order&gt;();
    ///
    /// // Usage in service
    /// public class OrderBatchService(IBulkOperations&lt;Order&gt; bulkOps)
    /// {
    ///     public async Task&lt;Either&lt;EncinaError, int&gt;&gt; ImportOrdersAsync(
    ///         IEnumerable&lt;Order&gt; orders,
    ///         CancellationToken ct)
    ///     {
    ///         var config = BulkConfig.Default with { BatchSize = 5000 };
    ///         return await bulkOps.BulkInsertAsync(orders, config, ct);
    ///     }
    /// }
    /// </code>
    /// </example>
    public static IServiceCollection AddEncinaBulkOperations<TEntity>(
        this IServiceCollection services)
        where TEntity : class, new()
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddScoped<IBulkOperations<TEntity>, BulkOperationsEF<TEntity>>();

        return services;
    }

    /// <summary>
    /// Adds GDPR Processing Activity persistent store using Entity Framework Core.
    /// Registers <see cref="IProcessingActivityRegistry"/> as a scoped service
    /// that uses the registered <see cref="DbContext"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Remember to apply the entity configuration in your <c>OnModelCreating</c> override:
    /// </para>
    /// <code>
    /// protected override void OnModelCreating(ModelBuilder modelBuilder)
    /// {
    ///     modelBuilder.ApplyProcessingActivityConfiguration();
    /// }
    /// </code>
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddEncinaProcessingActivityEFCore(
        this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddScoped<IProcessingActivityRegistry, ProcessingActivity.ProcessingActivityRegistryEF>();

        return services;
    }
}
