---
title: "Audit Trail Tracking in Encina"
layout: default
parent: "Features"
---

# Audit Trail Tracking in Encina

This guide explains how to automatically track audit information (who created/modified an entity and when) across all database providers. Encina provides both automatic tracking via EF Core interceptors and explicit helpers for non-EF Core providers.

## Table of Contents

1. [Overview](#overview)
2. [The Problem](#the-problem)
3. [The Solution](#the-solution)
4. [Quick Start](#quick-start)
5. [API Reference](#api-reference)
6. [Configuration Options](#configuration-options)
7. [Best Practices](#best-practices)
8. [Provider Support](#provider-support)
9. [Testing](#testing)
10. [FAQ](#faq)

---

## Overview

Audit tracking captures essential metadata about entity lifecycle:

| Field | Description | Interface |
|-------|-------------|-----------|
| **CreatedAtUtc** | UTC timestamp when entity was created | `ICreatedAtUtc` |
| **CreatedBy** | User ID who created the entity | `ICreatedBy` |
| **ModifiedAtUtc** | UTC timestamp of last modification | `IModifiedAtUtc` |
| **ModifiedBy** | User ID who last modified the entity | `IModifiedBy` |

### Why Audit Tracking?

| Benefit | Description |
|---------|-------------|
| **Compliance** | Meet regulatory requirements (GDPR, SOX, HIPAA) |
| **Debugging** | Know when and who made changes |
| **Analytics** | Track user activity patterns |
| **Security** | Detect unauthorized modifications |
| **Accountability** | Clear ownership of changes |

---

## The Problem

Manual audit field management leads to several issues:

### Challenge 1: Repetitive Code

Every create/update operation requires setting audit fields:

```csharp
// Without Encina - repetitive and error-prone
public async Task<Order> CreateOrderAsync(CreateOrderRequest request)
{
    var order = new Order
    {
        // ... business fields
        CreatedAtUtc = DateTime.UtcNow,
        CreatedBy = _currentUser.Id
    };

    await _context.Orders.AddAsync(order);
    return order;
}

public async Task UpdateOrderAsync(Order order)
{
    order.ModifiedAtUtc = DateTime.UtcNow;  // Easy to forget!
    order.ModifiedBy = _currentUser.Id;     // Inconsistent naming?

    await _context.SaveChangesAsync();
}
```

### Challenge 2: Inconsistency Across Providers

Different data access patterns require different approaches:

```csharp
// EF Core
context.Entry(entity).State = EntityState.Modified;

// Dapper
await connection.ExecuteAsync("UPDATE...", entity);

// ADO.NET
command.Parameters.AddWithValue("@ModifiedAtUtc", DateTime.UtcNow);

// MongoDB
var update = Builders<Order>.Update.Set(o => o.ModifiedAtUtc, DateTime.UtcNow);
```

### Challenge 3: Testing Difficulty

Tests become dependent on system time:

```csharp
// Flaky test - depends on system clock
[Fact]
public void Order_WhenCreated_HasCreatedAtUtc()
{
    var order = new Order();
    order.CreatedAtUtc.ShouldBe(DateTime.UtcNow); // Might fail by milliseconds!
}
```

---

## The Solution

Encina provides two complementary approaches:

### 1. Automatic Interception (EF Core)

For EF Core, the `AuditInterceptor` automatically populates audit fields during `SaveChanges`:

```mermaid
flowchart LR
    App["Application<br/>SaveChanges()"] --> Interceptor["AuditInterceptor<br/>Populates fields"]
    Interceptor --> DB["Database<br/>Persists"]
    Interceptor --> Detects["Detects:<br/>- ICreatedAtUtc<br/>- ICreatedBy<br/>- IModifiedAtUtc<br/>- IModifiedBy"]
```

### 2. Automatic Population via Repository (Dapper/ADO.NET/MongoDB)

Starting with v0.12.0, Dapper, ADO.NET, and MongoDB repositories **automatically populate audit fields** when the repository is configured with `IRequestContext` and/or `TimeProvider`:

```mermaid
flowchart LR
    App["Application<br/>AddAsync()"] --> Repo["Repository.AddAsync<br/>Calls Populator"]
    Repo --> DB["Database<br/>Persists"]
    Repo --> Populator["AuditFieldPopulator:<br/>- PopulateForCreate(entity)<br/>- PopulateForUpdate(entity)"]
```

This provides feature parity with EF Core's `AuditInterceptor` for non-EF Core providers.

### 3. Explicit Helpers (Manual Usage)

For scenarios requiring manual control, use `AuditFieldPopulator` or extension methods:

```csharp
// Static helper
AuditFieldPopulator.PopulateForCreate(entity, userId, timeProvider);

// Extension method
entity.WithAuditCreate(userId, timeProvider);
```

---

## Quick Start

### EF Core Approach

**Step 1: Configure services**

```csharp
services.AddEncinaEntityFrameworkCore<AppDbContext>(config =>
{
    config.UseAuditing = true;
    config.AuditingOptions.TrackCreatedBy = true;
    config.AuditingOptions.TrackModifiedBy = true;
});
```

> **Note:**
>
> - `UseAuditing = true` is all that is needed. Encina attaches `AuditInterceptor` to `AppDbContext` itself, so do not call `AddInterceptors` for it by hand.
> - This works when `AppDbContext` is registered with `AddDbContext`, `AddDbContextPool` or `AddDbContextFactory`, in any registration order. A context you build with `new` and your own options is not covered.
> - If your `AddDbContext` registered before `AddEncinaEntityFrameworkCore` already attaches `AuditInterceptor`, Encina does not attach it a second time. If your own `AddDbContext` configuration runs after `AddEncinaEntityFrameworkCore` and attaches the same interceptor instance, EF Core runs it twice.
> - `UseAuditLogStore` with `AuditingOptions.LogChangesToStore` writes the audit log rows through the context being saved, for `AddDbContext`, `AddDbContextPool` and `AddDbContextFactory` contexts alike. That context must therefore map the audit log table (apply `AuditLogEntryEntityConfiguration`); the host start check below fails when it does not, and the interceptor itself logs a warning once per context type and writes no rows if the mapping is missing at run time, while the save and the audit columns still work. A custom `IAuditLogStore` that your application registers is honoured for `AddDbContext` contexts only, and only when it wins the registration over the built-in store (the last registration wins). For pooled and factory contexts rows are written only when `UseAuditLogStore` is enabled, through the built-in store; with only a custom store the host start check fails.
> - Contexts that Encina builds itself in the tenant, sharding and reference-table factories (`TenantDbContextFactory`, `ShardedDbContextFactory`, `ShardedReadWriteDbContextFactory`, `ReferenceTableStoreFactoryEF`) start from empty options and do not get `AuditInterceptor`. Tracked by [#5714](https://github.com/dlrivada/Encina/issues/5714).
> - The audit log write is a second, separate commit after the business commit. It is not atomic with the business save: a failed audit write is only logged, by exception type, while the business save stays committed. The failed audit row is detached from the context, so no later save retries it, and the other entries of the same batch are still written. The write ignores the caller's cancellation token, because the business save has already committed.
> - `SaveChanges(acceptAllChangesOnSuccess: false)` writes no audit rows. The interceptor skips the write and logs a warning once per context type, because writing through the same context would send the still-tracked entities again. A proper write for this case is tracked in a follow-up issue.
> - With `UseAuditing` enabled, the host fails at start (hosted service `InterceptorWiringStartupCheck`) naming `UseAuditing` when `AuditInterceptor` is not in the resolved options of the context type given to `AddEncinaEntityFrameworkCore`. With `AuditingOptions.LogChangesToStore` enabled, it also fails, with an error naming `AuditingOptions.LogChangesToStore`, in three cases: no `IAuditLogStore` is registered; the context does not map `AuditLogEntryEntity` (call `modelBuilder.ApplyConfiguration(new AuditLogEntryEntityConfiguration())` in `OnModelCreating`); or a context registered with `AddDbContextPool` or `AddDbContextFactory` has `LogChangesToStore` but `UseAuditLogStore` is off, because a custom store is only used for `AddDbContext` contexts. If the options of the context cannot be built at start (for example, the `AddDbContext` lambda needs a per-request service), the check logs a warning once and does not stop the host. If you register the context as `AddDbContext<TService, TImplementation>`, pass the implementation type. The check runs only in a host that runs hosted services.
> - The two filtered indexes of the audit log table quote their column identifiers (`"UserId" IS NOT NULL`), so PostgreSQL can create them.
> - The audit interceptor runs before the soft delete interceptor. With both enabled and `LogChangesToStore` on, a soft delete is logged as a `Deleted` action with no new values, and `ModifiedAtUtc` and `ModifiedBy` are not updated.

> **Warning:** the audit log stores the raw, unmasked old and new values of every tracked entity, including Encina's own outbox, inbox and scheduled message rows. It has no retention or erasure path today. See [#2424](https://github.com/dlrivada/Encina/issues/2424) and [#1778](https://github.com/dlrivada/Encina/issues/1778).

**Step 2: Implement the interface on your entity**

```csharp
// Option A: Implement interface directly
public class Order : IAuditableEntity
{
    public Guid Id { get; set; }
    public string Description { get; set; } = string.Empty;

    // IAuditableEntity implementation
    public DateTime CreatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? ModifiedAtUtc { get; set; }
    public string? ModifiedBy { get; set; }
}

// Option B: Extend base class (recommended for DDD)
public class Order : AuditedAggregateRoot<Guid>
{
    public string Description { get; set; } = string.Empty;

    public Order(Guid id) : base(id) { }
}
```

**Step 3: Use normally - fields are auto-populated**

```csharp
public async Task<Order> CreateOrderAsync(CreateOrderRequest request)
{
    var order = new Order(Guid.NewGuid())
    {
        Description = request.Description
    };

    await _context.Orders.AddAsync(order);
    await _context.SaveChangesAsync();

    // order.CreatedAtUtc and order.CreatedBy are automatically set!
    return order;
}
```

### Non-EF Core Approach (Dapper/ADO.NET/MongoDB)

**Option A: Automatic via Repository (Recommended)**

Configure your repository with `IRequestContext` and `TimeProvider` for automatic audit field population:

**Step 1: Register IRequestContext and TimeProvider**

```csharp
// In your DI configuration
services.AddScoped<IRequestContext, HttpRequestContext>();
services.TryAddSingleton(TimeProvider.System);

// Add Dapper repository
services.AddEncinaDapper(config =>
{
    config.ConnectionString = connectionString;
    // IRequestContext and TimeProvider are automatically resolved
});

// Or ADO.NET repository
services.AddEncinaADO(config =>
{
    config.ConnectionString = connectionString;
});

// Or MongoDB repository
services.AddEncinaMongoDB(config =>
{
    config.ConnectionString = connectionString;
    config.DatabaseName = "mydb";
});
```

**Step 2: Implement the interface on your entity**

```csharp
public class Order : IAuditableEntity
{
    public Guid Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? ModifiedAtUtc { get; set; }
    public string? ModifiedBy { get; set; }
}
```

**Step 3: Use the repository - fields are auto-populated!**

```csharp
public class OrderService
{
    private readonly IFunctionalRepository<Order, Guid> _repository;

    public OrderService(IFunctionalRepository<Order, Guid> repository)
    {
        _repository = repository;
    }

    public async Task<Order> CreateOrderAsync(CreateOrderRequest request)
    {
        var order = new Order
        {
            Id = Guid.NewGuid(),
            Description = request.Description
        };

        // Audit fields are automatically populated!
        await _repository.AddAsync(order);

        // order.CreatedAtUtc and order.CreatedBy are set
        return order;
    }

    public async Task UpdateOrderAsync(Order order)
    {
        order.Description = "Updated";

        // Modified fields are automatically populated!
        await _repository.UpdateAsync(order);

        // order.ModifiedAtUtc and order.ModifiedBy are set
    }
}
```

**Option B: Manual with Helpers**

For scenarios requiring manual control:

```csharp
// Using static helper
public async Task<Order> CreateOrderAsync(CreateOrderRequest request)
{
    var order = new Order
    {
        Id = Guid.NewGuid(),
        Description = request.Description
    };

    // Manually populate audit fields
    AuditFieldPopulator.PopulateForCreate(order, _currentUser.Id, _timeProvider);

    // Persist with Dapper
    await _connection.ExecuteAsync(
        "INSERT INTO Orders (Id, Description, CreatedAtUtc, CreatedBy) VALUES (@Id, @Description, @CreatedAtUtc, @CreatedBy)",
        order);

    return order;
}

// Using extension methods
public async Task UpdateOrderAsync(Order order)
{
    order.WithAuditUpdate(_currentUser.Id, _timeProvider);

    await _connection.ExecuteAsync(
        "UPDATE Orders SET Description = @Description, ModifiedAtUtc = @ModifiedAtUtc, ModifiedBy = @ModifiedBy WHERE Id = @Id",
        order);
}
```

---

## API Reference

### Interfaces

#### Granular Interfaces

| Interface | Property | Type | Description |
|-----------|----------|------|-------------|
| `ICreatedAtUtc` | `CreatedAtUtc` | `DateTime` | Creation timestamp |
| `ICreatedBy` | `CreatedBy` | `string?` | Creator user ID |
| `IModifiedAtUtc` | `ModifiedAtUtc` | `DateTime?` | Last modification timestamp |
| `IModifiedBy` | `ModifiedBy` | `string?` | Last modifier user ID |

#### Composite Interfaces

| Interface | Inherits From | Use Case |
|-----------|---------------|----------|
| `IAuditableEntity` | All four granular interfaces | EF Core interceptor pattern |
| `IAuditable` | All four (read-only) | Immutable records pattern |

#### Soft Delete Interface

| Interface | Properties | Description |
|-----------|------------|-------------|
| `ISoftDeletable` | `IsDeleted`, `DeletedAtUtc`, `DeletedBy` | Soft delete tracking |

### Base Classes

| Class | Description | Use Case |
|-------|-------------|----------|
| `AuditedEntity<TId>` | Entity with audit fields | Simple audited entities |
| `AuditedAggregateRoot<TId>` | Aggregate with audit + concurrency | DDD aggregates |
| `FullyAuditedAggregateRoot<TId>` | Audit + soft delete | Full audit trail |
| `AuditableAggregateRoot<TId>` | Immutable audit pattern | Records |
| `SoftDeletableAggregateRoot<TId>` | Immutable soft delete | Records with soft delete |

### AuditFieldPopulator

Static utility for populating audit fields:

```csharp
public static class AuditFieldPopulator
{
    // For entity creation
    public static T PopulateForCreate<T>(T entity, string? userId, TimeProvider timeProvider);

    // For entity modification
    public static T PopulateForUpdate<T>(T entity, string? userId, TimeProvider timeProvider);

    // For soft delete
    public static T PopulateForDelete<T>(T entity, string? userId, TimeProvider timeProvider);

    // For restore from soft delete
    public static T RestoreFromDelete<T>(T entity);
}
```

### Extension Methods

Available in provider-specific packages:

```csharp
// Creation
entity.WithAuditCreate(userId, timeProvider);

// Update
entity.WithAuditUpdate(userId, timeProvider);

// Soft delete
entity.WithAuditDelete(userId, timeProvider);

// Restore
entity.WithAuditRestore();
```

---

## Configuration Options

### AuditInterceptorOptions

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `Enabled` | `bool` | `true` | Enable/disable auditing |
| `TrackCreatedAt` | `bool` | `true` | Track creation timestamps |
| `TrackCreatedBy` | `bool` | `true` | Track creator user ID |
| `TrackModifiedAt` | `bool` | `true` | Track modification timestamps |
| `TrackModifiedBy` | `bool` | `true` | Track modifier user ID |
| `LogAuditChanges` | `bool` | `false` | Log audit changes (debug) |
| `LogChangesToStore` | `bool` | `false` | Persist audit entries to IAuditLogStore |

### Example Configuration

```csharp
services.AddEncinaEntityFrameworkCore<AppDbContext>(config =>
{
    config.UseAuditing = true;
    config.AuditingOptions = new AuditInterceptorOptions
    {
        Enabled = true,
        TrackCreatedAt = true,
        TrackCreatedBy = true,
        TrackModifiedAt = true,
        TrackModifiedBy = true,
        LogAuditChanges = false,  // Enable for debugging
        LogChangesToStore = true  // Enable for full audit trail
    };
});

// Register audit log store for detailed history
// Option 1: Use built-in database-backed store (recommended for production)
config.UseAuditLogStore = true;  // Auto-registers AuditLogStoreEF

// Option 2: Use InMemoryAuditLogStore for TESTING ONLY
// services.AddSingleton<IAuditLogStore, InMemoryAuditLogStore>();
```

---

## Best Practices

### When to Use Automatic Interceptor (EF Core)

- Standard CRUD operations with DbContext
- Need transparent audit tracking
- Want consistent behavior across all entities

### When to Use Manual Helpers

- Dapper raw SQL queries
- ADO.NET operations
- MongoDB driver
- Bulk operations bypassing EF Core
- Import/migration scripts

### Interface Selection

| Scenario | Recommended Interface |
|----------|----------------------|
| Standard mutable entity | `IAuditableEntity` |
| DDD aggregate root | `AuditedAggregateRoot<TId>` |
| With soft delete | `FullyAuditedAggregateRoot<TId>` |
| Immutable record | `IAuditable` + `AuditableAggregateRoot<TId>` |

### Soft Delete Pattern

```csharp
// Entity with soft delete
public class Order : FullyAuditedAggregateRoot<Guid>
{
    public Order(Guid id) : base(id) { }

    public void Cancel(string userId)
    {
        // Business logic
        Delete(userId);  // Sets IsDeleted, DeletedAtUtc, DeletedBy
    }

    public void Reinstate()
    {
        // Business logic
        Restore();  // Clears deletion fields
    }
}
```

---

## Provider Support

Audit tracking is supported across all 10 database providers:

| Provider | Automatic (Interceptor/Repository) | Manual (Helpers) |
|----------|-----------------------------------|------------------|
| EF Core SQL Server | ✅ via `AuditInterceptor` | ✅ |
| EF Core PostgreSQL | ✅ via `AuditInterceptor` | ✅ |
| EF Core MySQL | ✅ via `AuditInterceptor` | ✅ |
| Dapper SQL Server | ✅ via Repository (v0.12.0+) | ✅ |
| Dapper PostgreSQL | ✅ via Repository (v0.12.0+) | ✅ |
| Dapper MySQL | ✅ via Repository (v0.12.0+) | ✅ |
| ADO.NET SQL Server | ✅ via Repository (v0.12.0+) | ✅ |
| ADO.NET PostgreSQL | ✅ via Repository (v0.12.0+) | ✅ |
| ADO.NET MySQL | ✅ via Repository (v0.12.0+) | ✅ |
| MongoDB | ✅ via Repository (v0.12.0+) | ✅ |

### Graceful Degradation

When `IRequestContext` is not available (null), audit operations continue normally:

- **Timestamps** (`CreatedAtUtc`, `ModifiedAtUtc`) are still populated using `TimeProvider`
- **User IDs** (`CreatedBy`, `ModifiedBy`) remain `null`
- **No exceptions** are thrown - operations complete successfully

```csharp
// Repository without IRequestContext - still works!
var repository = new FunctionalRepositoryDapper<Order, Guid>(
    connection,
    mapping,
    requestContext: null,  // No user context available
    TimeProvider.System);

var order = new Order { Id = Guid.NewGuid() };
await repository.AddAsync(order);

// order.CreatedAtUtc is set to current time
// order.CreatedBy is null (no user context)
```

---

## Testing

### Using FakeTimeProvider

For deterministic tests, inject `Microsoft.Extensions.Time.Testing.FakeTimeProvider` (package `Microsoft.Extensions.TimeProvider.Testing`, referenced by `Encina.Testing`). The convention is in the [testing guide](https://github.com/dlrivada/Encina/blob/main/docs/en/guides/TESTING.md#testing-time).

```csharp
using Microsoft.Extensions.Time.Testing;

[Fact]
public async Task Order_WhenCreated_SetsCreatedAtUtc()
{
    // Arrange
    var fakeTime = new FakeTimeProvider(new DateTimeOffset(2024, 1, 15, 10, 30, 0, TimeSpan.Zero));
    var order = new Order(Guid.NewGuid());

    // Act
    AuditFieldPopulator.PopulateForCreate(order, "user-123", fakeTime);

    // Assert
    order.CreatedAtUtc.ShouldBe(new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Utc));
    order.CreatedBy.ShouldBe("user-123");
}
```

### Testing EF Core Interceptor

```csharp
[Fact]
public async Task SaveChangesAsync_AddedEntity_SetsCreatedFields()
{
    // Arrange
    var fakeTime = new FakeTimeProvider(new DateTimeOffset(2024, 1, 15, 10, 30, 0, TimeSpan.Zero));
    var serviceProvider = CreateServiceProviderWithUser("test-user");
    var options = new AuditInterceptorOptions { Enabled = true };
    var interceptor = new AuditInterceptor(serviceProvider, options, fakeTime, logger);

    await using var context = CreateInMemoryContext(interceptor);
    var entity = new Order(Guid.NewGuid());
    context.Orders.Add(entity);

    // Act
    await context.SaveChangesAsync();

    // Assert
    entity.CreatedAtUtc.ShouldBe(new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Utc));
    entity.CreatedBy.ShouldBe("test-user");
}
```

---

## FAQ

### How do I handle system operations without a user?

Pass `null` as the user ID - timestamps are still set:

```csharp
// Background job with no user context
AuditFieldPopulator.PopulateForCreate(entity, userId: null, timeProvider);
// entity.CreatedAtUtc is set
// entity.CreatedBy is null
```

### Can I use different interfaces on different entities?

Yes! Implement only the interfaces you need:

```csharp
// Only track creation time (no user tracking)
public class SimpleEntity : ICreatedAtUtc
{
    public DateTime CreatedAtUtc { get; set; }
}

// Only track who modified (no timestamps)
public class ModifierOnly : IModifiedBy
{
    public string? ModifiedBy { get; set; }
}
```

### What about performance?

- **EF Core interceptor**: Minimal overhead - runs during SaveChanges
- **Manual helpers**: Zero overhead - just property assignment
- **Audit log store**: Consider async logging for high-throughput scenarios

### What about persistent audit log storage?

Encina provides persistent database-backed `IAuditLogStore` implementations for all 10 database providers:

- **EF Core**: `AuditLogStoreEF` - works with SQL Server, PostgreSQL, MySQL
- **Dapper**: `AuditLogStoreDapper` - provider-specific implementations for all 3 databases
- **ADO.NET**: `AuditLogStoreADO` - provider-specific implementations for all 3 databases
- **MongoDB**: `AuditLogStoreMongoDB` - with optimized indexes for efficient history lookups

Enable persistent audit logging:

```csharp
// EF Core
services.AddEncinaEntityFrameworkCore<AppDbContext>(config =>
{
    config.UseAuditing = true;
    config.AuditingOptions.LogChangesToStore = true;
    config.UseAuditLogStore = true;  // Registers AuditLogStoreEF
});

// MongoDB
services.AddEncinaMongoDB(config =>
{
    config.UseAuditLogStore = true;  // Registers AuditLogStoreMongoDB
    config.CreateIndexes = true;     // Creates optimized indexes
});
```

### How do I query soft-deleted entities?

Use global query filters in EF Core:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // Automatically filter out deleted entities
    modelBuilder.Entity<Order>().HasQueryFilter(o => !o.IsDeleted);
}

// To include deleted entities
var allOrders = await context.Orders
    .IgnoreQueryFilters()
    .ToListAsync();
```

### Can I customize the user ID source?

Yes, implement `IRequestContext` to provide user ID:

```csharp
public class HttpRequestContext : IRequestContext
{
    private readonly IHttpContextAccessor _accessor;

    public HttpRequestContext(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public string? UserId => _accessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    public string? TenantId => _accessor.HttpContext?.User?.FindFirst("tenant_id")?.Value;
    public string? CorrelationId => _accessor.HttpContext?.TraceIdentifier;
}

// Register in DI
services.AddScoped<IRequestContext, HttpRequestContext>();
```

---

## Audit Log Storage

### Current Implementations

| Store | Package | Status | Use Case |
|-------|---------|--------|----------|
| `InMemoryAuditLogStore` | `Encina.DomainModeling` | ✅ Available | **Testing only** |
| `AuditLogStoreEF` | `Encina.EntityFrameworkCore` | ✅ Available | EF Core (all 3 providers) |
| `AuditLogStoreDapper` | `Encina.Dapper.*` | ✅ Available | Dapper (SqlServer, PostgreSQL, MySQL) |
| `AuditLogStoreADO` | `Encina.ADO.*` | ✅ Available | ADO.NET (SqlServer, PostgreSQL, MySQL) |
| `AuditLogStoreMongoDB` | `Encina.MongoDB` | ✅ Available | MongoDB |

### Custom Implementation

To implement your own persistent store:

```csharp
public class SqlAuditLogStore : IAuditLogStore
{
    private readonly IDbConnection _connection;

    public SqlAuditLogStore(IDbConnection connection)
    {
        _connection = connection;
    }

    public async Task LogAsync(AuditLogEntry entry, CancellationToken ct = default)
    {
        await _connection.ExecuteAsync(@"
            INSERT INTO AuditLog (Id, EntityType, EntityId, Action, UserId, TimestampUtc, OldValues, NewValues)
            VALUES (@Id, @EntityType, @EntityId, @Action, @UserId, @TimestampUtc, @OldValues, @NewValues)",
            new
            {
                entry.Id,
                entry.EntityType,
                entry.EntityId,
                Action = entry.Action.ToString(),
                entry.UserId,
                entry.TimestampUtc,
                OldValues = JsonSerializer.Serialize(entry.OldValues),
                NewValues = JsonSerializer.Serialize(entry.NewValues)
            });
    }

    public async Task<IEnumerable<AuditLogEntry>> GetHistoryAsync(
        string entityType,
        string entityId,
        CancellationToken ct = default)
    {
        return await _connection.QueryAsync<AuditLogEntry>(@"
            SELECT * FROM AuditLog
            WHERE EntityType = @EntityType AND EntityId = @EntityId
            ORDER BY TimestampUtc DESC",
            new { EntityType = entityType, EntityId = entityId });
    }
}

// Register in DI
services.AddScoped<IAuditLogStore, SqlAuditLogStore>();
```

---

## Security Audit Trail (Pipeline Behavior)

Starting with v0.12.0, Encina provides a comprehensive **Security Audit Trail** system that automatically logs all command and query operations through a pipeline behavior. This is separate from entity-level audit fields and provides operation-level audit logging.

### Overview

The Security Audit system captures:

| Field | Description |
|-------|-------------|
| **Action** | The operation type (Create, Update, Delete, Get, List, etc.) |
| **EntityType** | The request/command type being executed |
| **UserId** | Who performed the operation |
| **Outcome** | Success, Failure, or Denied |
| **Duration** | How long the operation took |
| **Payloads** | Request and response data (with PII redaction) |
| **Metadata** | IP address, user agent, correlation ID |

### Quick Start

```csharp
// The audit module requires a PII masker (see "IPiiMasker Interface" below)
services.AddSingleton<IPiiMasker, DefaultSensitiveDataRedactor>();

// Enable audit trail logging
services.AddEncinaAudit(options =>
{
    options.AuditAllCommands = true;    // Audit all commands
    options.AuditAllQueries = false;    // Don't audit queries by default
    options.IncludeRequestPayload = true;
    options.IncludeResponsePayload = false;
    options.EnableAutoPurge = true;     // Auto-delete old entries
    options.RetentionDays = 90;
});

// Mark specific operations for auditing
[Auditable(Action = "CreateOrder", SensitiveFields = ["CreditCard", "Password"])]
public record CreateOrderCommand(string CustomerId, string CreditCard) : ICommand<OrderId>;
```

### Payload Capture Configuration

Control what data is captured in audit entries:

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `IncludeRequestPayload` | `bool` | `true` | Capture request data |
| `IncludeResponsePayload` | `bool` | `false` | Capture response data |
| `MaxPayloadSizeBytes` | `int` | `65536` | Maximum payload size (truncated if exceeded) |
| `IncludePayloadHash` | `bool` | `true` | Include SHA256 hash of original payload |

**Configuration Example (appsettings.json):**

```json
{
  "Encina": {
    "Audit": {
      "AuditAllCommands": true,
      "AuditAllQueries": false,
      "IncludeRequestPayload": true,
      "IncludeResponsePayload": false,
      "MaxPayloadSizeBytes": 65536,
      "IncludePayloadHash": true,
      "RetentionDays": 90,
      "EnableAutoPurge": true,
      "PurgeIntervalHours": 24
    }
  }
}
```

### Sensitive Data Redaction

Encina automatically redacts sensitive fields from audit payloads to protect PII:

**Default Sensitive Field Patterns:**

- `password`, `secret`, `token`, `key`, `apikey`, `api_key`
- `authorization`, `bearer`, `credential`
- `ssn`, `socialsecuritynumber`, `social_security_number`
- `creditcard`, `credit_card`, `cardnumber`, `card_number`, `cvv`, `cvc`, `pin`
- `accesstoken`, `access_token`, `refreshtoken`, `refresh_token`
- `privatekey`, `private_key`, `connectionstring`, `connection_string`

**Adding Global Sensitive Fields:**

```csharp
// DefaultSensitiveDataRedactor is the masker that honors GlobalSensitiveFields
services.AddSingleton<IPiiMasker, DefaultSensitiveDataRedactor>();
services.AddEncinaAudit(options =>
{
    options.GlobalSensitiveFields = ["AccountNumber", "TaxId", "DateOfBirth"];
});
```

**Per-Operation Sensitive Fields:**

```csharp
[Auditable(SensitiveFields = ["CreditCard", "CVV", "BankAccount"])]
public record ProcessPaymentCommand(string CreditCard, string CVV) : ICommand<PaymentResult>;
```

**Redacted Payload Example:**

```json
{
  "customerId": "cust-123",
  "creditCard": "[REDACTED]",
  "cvv": "[REDACTED]",
  "amount": 99.99
}
```

### IPiiMasker Interface

The `IPiiMasker` interface allows custom redaction implementations:

```csharp
public interface IPiiMasker
{
    T MaskForAudit<T>(T request) where T : notnull;
    object MaskForAudit(object request);
}
```

`AddEncinaAudit` registers no `IPiiMasker`. The audit module requires one, so that raw personal data cannot reach the audit store by omission (compliance gates fail closed, [SPEC-002](../specifications/SPEC-002-eu-regulatory-readiness.md) DEC-006).

**Available Implementations:**

| Implementation | Description |
|----------------|-------------|
| `DefaultSensitiveDataRedactor` | JSON-based field redaction (register it yourself); the only masker that honors `[Auditable(SensitiveFields = ...)]` and `OperationAuditOptions.GlobalSensitiveFields` |
| `PIIMasker` (`Encina.Security.PII`) | Attribute-based masking (`[PII]` properties), registered as `IPiiMasker` by `AddEncinaPII()` in either registration order. It is called as `MaskForAudit(object)` and does not receive the sensitive-field lists, so fields named there but not marked `[PII]` are stored as is in `RequestPayload` and `ResponsePayload` |
| `NullPiiMasker` | No redaction; registered only by the opt-out `AllowUnmaskedPayloads = true` |
| Your own `IPiiMasker` | Any custom implementation; it masks the payloads and the payload hash |

**Using DefaultSensitiveDataRedactor:**

```csharp
services.AddSingleton<IPiiMasker, DefaultSensitiveDataRedactor>();
services.AddEncinaAudit(options =>
{
    options.GlobalSensitiveFields = ["Password", "ApiKey"];
});
```

**Failure behavior (fail closed):** `IOperationAuditEntryFactory.Create(...)` (both overloads) returns `Either<EncinaError, OperationAuditEntry>`. When the masker, the redactor or the serializer fails, `DefaultOperationAuditEntryFactory` catches the exception at its boundary and returns a Left with code `audit.masking_failed` (`OperationAuditErrors.MaskingFailedCode`; details `requestType` and `cause`, the exception type name, never a message) and builds no entry. `AuditPipelineBehavior` propagates that Left as the request's result when `OperationAuditOptions.FailureMode` is `OperationAuditFailureMode.FailClosed` (the default); under `BestEffort` it only logs it (EventId 50200, the error code). In both cases nothing is stored. In both failure modes the masking failure is also logged with EventId 50212 (the error code and the cause exception type, never a message) and counted by the `operation_audit.masking_failures.total` counter on the `Encina.OperationAudit` meter, with the tags `error_code` and `request_type`. A custom `IOperationAuditEntryFactory` must return the `Either`; a Left means nothing is stored. `DefaultSensitiveDataRedactor` and the `IPiiMasker` implementations still throw on malformed JSON or a masking failure, as the `IPiiMasker` contract says, instead of returning the unmasked input.

#### Troubleshooting: the host stops at startup

When no `IPiiMasker` is registered, or only `NullPiiMasker` is, the startup validator (`IHostedLifecycleService.StartingAsync`) throws before any request is audited:

```text
System.InvalidOperationException: The audit module requires an IPiiMasker. Register one (for example DefaultSensitiveDataRedactor, or AddEncinaPII() from Encina.Security.PII), or set OperationAuditOptions.AllowUnmaskedPayloads = true to run explicitly without masking (set it in the configure action of AddEncinaAudit, not only through configuration binding).
```

Fix it by registering a masker, in any order relative to `AddEncinaAudit`:

```csharp
services.AddSingleton<IPiiMasker, DefaultSensitiveDataRedactor>();
// or
services.AddEncinaPII();
```

The only opt-out is explicit. It registers `NullPiiMasker` and logs a Warning (EventId 50211) at every start:

```csharp
services.AddEncinaAudit(options => options.AllowUnmaskedPayloads = true);
```

The flag is read from the configure action at registration time. If it is set only through `IConfiguration` binding, no `NullPiiMasker` is registered and the startup validator still throws the exception above when no masker is registered, even though `AllowUnmaskedPayloads` is `true` in the bound options. Set it in the configure action of `AddEncinaAudit`.

### Auto-Purge Configuration

Automatically delete old audit entries to manage storage:

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `EnableAutoPurge` | `bool` | `false` | Enable automatic purging |
| `RetentionDays` | `int` | `2555` | Days to keep entries (~7 years) |
| `PurgeIntervalHours` | `int` | `24` | Hours between purge runs |

```csharp
// AddEncinaAudit requires an IPiiMasker at startup (or call AddEncinaPII() instead)
services.AddSingleton<IPiiMasker, DefaultSensitiveDataRedactor>();
services.AddEncinaAudit(options =>
{
    options.EnableAutoPurge = true;
    options.RetentionDays = 90;        // Keep 90 days
    options.PurgeIntervalHours = 12;   // Run every 12 hours
});
```

The `OperationAuditRetentionService` is a `BackgroundService` that runs automatically when `EnableAutoPurge` is true.

### Querying Audit Entries

Use `IOperationAuditStore.QueryAsync` with `OperationAuditQuery` for flexible querying:

**OperationAuditQuery Properties:**

| Property | Type | Description |
|----------|------|-------------|
| `UserId` | `string?` | Filter by user |
| `TenantId` | `string?` | Filter by tenant |
| `EntityType` | `string?` | Filter by entity/request type |
| `EntityId` | `string?` | Filter by specific entity |
| `Action` | `string?` | Filter by action (Create, Update, etc.) |
| `Outcome` | `AuditOutcome?` | Filter by outcome (Success, Failure, Denied) |
| `CorrelationId` | `string?` | Filter by correlation ID |
| `FromUtc` | `DateTime?` | Filter by minimum timestamp |
| `ToUtc` | `DateTime?` | Filter by maximum timestamp |
| `IpAddress` | `string?` | Filter by IP address |
| `MinDuration` | `TimeSpan?` | Filter by minimum duration |
| `MaxDuration` | `TimeSpan?` | Filter by maximum duration |
| `PageNumber` | `int` | Page number (default: 1) |
| `PageSize` | `int` | Page size (default: 50, max: 1000) |

**Query Examples:**

```csharp
// Inject the audit store
public class AuditController
{
    private readonly IOperationAuditStore _auditStore;

    public AuditController(IOperationAuditStore auditStore) => _auditStore = auditStore;

    // Query by user with date range
    public async Task<PagedResult<OperationAuditEntry>> GetUserActivity(string userId)
    {
        var query = new OperationAuditQuery
        {
            UserId = userId,
            FromUtc = DateTime.UtcNow.AddDays(-30),
            PageSize = 100
        };

        var result = await _auditStore.QueryAsync(query);
        return result.Match(
            Right: pagedResult => pagedResult,
            Left: error => throw new InvalidOperationException(error.Message));
    }

    // Query failed operations
    public async Task<PagedResult<OperationAuditEntry>> GetFailedOperations()
    {
        var query = OperationAuditQuery.Builder()
            .WithOutcome(AuditOutcome.Failure)
            .InDateRange(DateTime.UtcNow.AddDays(-7), DateTime.UtcNow)
            .WithPageSize(50)
            .Build();

        var result = await _auditStore.QueryAsync(query);
        return result.Match(r => r, e => throw new Exception(e.Message));
    }

    // Query slow operations
    public async Task<PagedResult<OperationAuditEntry>> GetSlowOperations()
    {
        var query = new OperationAuditQuery
        {
            MinDuration = TimeSpan.FromSeconds(5),
            Outcome = AuditOutcome.Success,
            PageSize = 20
        };

        var result = await _auditStore.QueryAsync(query);
        return result.Match(r => r, e => throw new Exception(e.Message));
    }
}
```

**PagedResult Structure:**

```csharp
public sealed record PagedResult<T>
{
    public IReadOnlyList<T> Items { get; }
    public int TotalCount { get; }
    public int PageNumber { get; }
    public int PageSize { get; }
    public int TotalPages { get; }
    public bool HasPreviousPage { get; }
    public bool HasNextPage { get; }
}
```

### Store-Specific Setup

The operation audit store (ADR-036) is enabled by the `UseOperationAuditStore` flag on `MessagingConfiguration` (ADO.NET, Dapper and EF Core, each on SQL Server, PostgreSQL and MySQL) and on `EncinaMongoDbOptions` (MongoDB).

#### EF Core (SQL Server, PostgreSQL, MySQL)

```csharp
services.AddEncinaEntityFrameworkCore<AppDbContext>(config =>
{
    config.UseOperationAuditStore = true;  // Registers OperationAuditStoreEF
});

// Run migrations to create the OperationAuditEntries table
dotnet ef migrations add AddOperationAuditEntries
dotnet ef database update
```

**Migration adds:**

```csharp
migrationBuilder.CreateTable(
    name: "OperationAuditEntries",
    columns: table => new
    {
        Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
        CorrelationId = table.Column<string>(nullable: false),
        UserId = table.Column<string>(nullable: true),
        TenantId = table.Column<string>(nullable: true),
        Action = table.Column<string>(nullable: false),
        EntityType = table.Column<string>(nullable: false),
        EntityId = table.Column<string>(nullable: true),
        Outcome = table.Column<int>(nullable: false),
        ErrorMessage = table.Column<string>(nullable: true),
        TimestampUtc = table.Column<DateTime>(nullable: false),
        StartedAtUtc = table.Column<DateTimeOffset>(nullable: false),
        CompletedAtUtc = table.Column<DateTimeOffset>(nullable: false),
        IpAddress = table.Column<string>(nullable: true),
        UserAgent = table.Column<string>(nullable: true),
        RequestPayloadHash = table.Column<string>(nullable: true),
        RequestPayload = table.Column<string>(nullable: true),
        ResponsePayload = table.Column<string>(nullable: true),
        Metadata = table.Column<string>(nullable: true)
    });
```

#### Dapper and ADO.NET (SQL Server, PostgreSQL, MySQL)

Dapper and ADO.NET share the same script, one per database, at `src/Encina.<ADO|Dapper>.<SqlServer|PostgreSQL|MySQL>/Scripts/028_CreateOperationAuditEntriesTable.sql`. Enable the store with `config.UseOperationAuditStore = true;` in `AddEncinaADO` or `AddEncinaDapper`, then run the script for your database:

**SQL Server:**

```sql
CREATE TABLE [dbo].[OperationAuditEntries] (
    [Id]                 UNIQUEIDENTIFIER NOT NULL,
    [CorrelationId]      NVARCHAR(256)    NOT NULL,
    [UserId]             NVARCHAR(256)    NULL,
    [TenantId]           NVARCHAR(128)    NULL,
    [Action]             NVARCHAR(128)    NOT NULL,
    [EntityType]         NVARCHAR(256)    NOT NULL,
    [EntityId]           NVARCHAR(256)    NULL,
    [Outcome]            INT              NOT NULL,
    [ErrorMessage]       NVARCHAR(2048)   NULL,
    [TimestampUtc]       DATETIME2(7)     NOT NULL,
    [StartedAtUtc]       DATETIMEOFFSET(7) NOT NULL,
    [CompletedAtUtc]     DATETIMEOFFSET(7) NOT NULL,
    [IpAddress]          NVARCHAR(45)     NULL,
    [UserAgent]          NVARCHAR(512)    NULL,
    [RequestPayloadHash] NVARCHAR(64)     NULL,
    [RequestPayload]     NVARCHAR(MAX)    NULL,
    [ResponsePayload]    NVARCHAR(MAX)    NULL,
    [Metadata]           NVARCHAR(MAX)    NULL,

    CONSTRAINT [PK_OperationAuditEntries] PRIMARY KEY CLUSTERED ([Id]),

    INDEX [IX_OperationAuditEntries_Entity] ([EntityType], [EntityId]),
    INDEX [IX_OperationAuditEntries_Timestamp] ([TimestampUtc]),
    INDEX [IX_OperationAuditEntries_Outcome] ([Outcome]),
    INDEX [IX_OperationAuditEntries_UserId] ([UserId]) WHERE [UserId] IS NOT NULL,
    INDEX [IX_OperationAuditEntries_TenantId] ([TenantId]) WHERE [TenantId] IS NOT NULL,
    INDEX [IX_OperationAuditEntries_CorrelationId] ([CorrelationId]),
    INDEX [IX_OperationAuditEntries_Action] ([Action])
);
```

**PostgreSQL:**

```sql
CREATE TABLE IF NOT EXISTS "OperationAuditEntries" (
    "Id"                 UUID           NOT NULL PRIMARY KEY,
    "CorrelationId"      VARCHAR(256)   NOT NULL,
    "UserId"             VARCHAR(256)   NULL,
    "TenantId"           VARCHAR(128)   NULL,
    "Action"             VARCHAR(128)   NOT NULL,
    "EntityType"         VARCHAR(256)   NOT NULL,
    "EntityId"           VARCHAR(256)   NULL,
    "Outcome"            INTEGER        NOT NULL,
    "ErrorMessage"       VARCHAR(2048)  NULL,
    "TimestampUtc"       TIMESTAMP      NOT NULL,
    "StartedAtUtc"       TIMESTAMPTZ    NOT NULL,
    "CompletedAtUtc"     TIMESTAMPTZ    NOT NULL,
    "IpAddress"          VARCHAR(45)    NULL,
    "UserAgent"          VARCHAR(512)   NULL,
    "RequestPayloadHash" VARCHAR(64)    NULL,
    "RequestPayload"     TEXT           NULL,
    "ResponsePayload"    TEXT           NULL,
    "Metadata"           TEXT           NULL
);

CREATE INDEX IF NOT EXISTS "IX_OperationAuditEntries_Entity" ON "OperationAuditEntries" ("EntityType", "EntityId");
CREATE INDEX IF NOT EXISTS "IX_OperationAuditEntries_Timestamp" ON "OperationAuditEntries" ("TimestampUtc");
CREATE INDEX IF NOT EXISTS "IX_OperationAuditEntries_Outcome" ON "OperationAuditEntries" ("Outcome");
CREATE INDEX IF NOT EXISTS "IX_OperationAuditEntries_UserId" ON "OperationAuditEntries" ("UserId") WHERE "UserId" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_OperationAuditEntries_TenantId" ON "OperationAuditEntries" ("TenantId") WHERE "TenantId" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_OperationAuditEntries_CorrelationId" ON "OperationAuditEntries" ("CorrelationId");
CREATE INDEX IF NOT EXISTS "IX_OperationAuditEntries_Action" ON "OperationAuditEntries" ("Action");
```

**MySQL:**

```sql
CREATE TABLE IF NOT EXISTS `OperationAuditEntries` (
    `Id`                 CHAR(36)      NOT NULL,
    `CorrelationId`      VARCHAR(256)  NOT NULL,
    `UserId`             VARCHAR(256)  NULL,
    `TenantId`           VARCHAR(128)  NULL,
    `Action`             VARCHAR(128)  NOT NULL,
    `EntityType`         VARCHAR(256)  NOT NULL,
    `EntityId`           VARCHAR(256)  NULL,
    `Outcome`            INT           NOT NULL,
    `ErrorMessage`       VARCHAR(2048) NULL,
    `TimestampUtc`       DATETIME(6)   NOT NULL,
    `StartedAtUtc`       DATETIME(6)   NOT NULL,
    `CompletedAtUtc`     DATETIME(6)   NOT NULL,
    `IpAddress`          VARCHAR(45)   NULL,
    `UserAgent`          VARCHAR(512)  NULL,
    `RequestPayloadHash` VARCHAR(64)   NULL,
    `RequestPayload`     LONGTEXT      NULL,
    `ResponsePayload`    LONGTEXT      NULL,
    `Metadata`           LONGTEXT      NULL,

    PRIMARY KEY (`Id`),
    INDEX `IX_OperationAuditEntries_Entity` (`EntityType`, `EntityId`),
    INDEX `IX_OperationAuditEntries_Timestamp` (`TimestampUtc`),
    INDEX `IX_OperationAuditEntries_Outcome` (`Outcome`),
    INDEX `IX_OperationAuditEntries_UserId` (`UserId`),
    INDEX `IX_OperationAuditEntries_TenantId` (`TenantId`),
    INDEX `IX_OperationAuditEntries_CorrelationId` (`CorrelationId`),
    INDEX `IX_OperationAuditEntries_Action` (`Action`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
```

#### MongoDB

```csharp
services.AddEncinaMongoDB(config =>
{
    config.UseOperationAuditStore = true;  // Registers OperationAuditStoreMongoDB
});
```

**Collection: `operation_audit_entries`** (configurable through `EncinaMongoDbOptions.Collections.OperationAuditEntries`)

The background index creator enabled by `CreateIndexes` does not create indexes for this collection. Create the ones your queries need, for example:

```javascript
db.operation_audit_entries.createIndex({ "UserId": 1 })
db.operation_audit_entries.createIndex({ "EntityType": 1, "EntityId": 1 })
db.operation_audit_entries.createIndex({ "TimestampUtc": -1 })
db.operation_audit_entries.createIndex({ "CorrelationId": 1 })
db.operation_audit_entries.createIndex({ "TenantId": 1 })
```

#### InMemoryOperationAuditStore (Testing/Development)

```csharp
// Default store - InMemoryOperationAuditStore is registered automatically
// (a masker is still required: register an IPiiMasker or set AllowUnmaskedPayloads)
services.AddSingleton<IPiiMasker, DefaultSensitiveDataRedactor>();
services.AddEncinaAudit();

// For testing
var store = new InMemoryOperationAuditStore();
await store.RecordAsync(entry);
var entries = store.GetAllEntries();  // Testing helper
store.Clear();  // Reset between tests
```

### Provider Comparison Table

| Provider | GUID Column | DateTime Column | Payload Column | Index Support |
|----------|-------------|-----------------|----------------|---------------|
| SQL Server | `UNIQUEIDENTIFIER` | `DATETIMEOFFSET` | `NVARCHAR(MAX)` | Full |
| PostgreSQL | `UUID` | `TIMESTAMPTZ` | `TEXT` | Full + JSON |
| MySQL | `CHAR(36)` | `DATETIME(6)` | `LONGTEXT` | Full + JSON |
| MongoDB | `UUID` (BSON) | `Date` | `Document` | Full + TTL |
| EF Core | Provider-dependent | Provider-dependent | Provider-dependent | Via migrations |

### Performance Recommendations

| Scenario | Recommendation |
|----------|----------------|
| High-volume writes | Use async `RecordAsync`, consider batching |
| Large payloads | Set `MaxPayloadSizeBytes` limit, disable response capture |
| Query performance | Create indexes on frequently queried fields |
| Storage management | Enable `EnableAutoPurge` with appropriate `RetentionDays` |
| PII compliance | Configure `GlobalSensitiveFields` comprehensively |

---

## See Also

- [Immutable Domain Models](./immutable-domain-models.md) - Using records with audit tracking
- [Multi-Tenancy](./multi-tenancy.md) - Combining audit tracking with tenant isolation
- [Issue #395](https://github.com/dlrivada/Encina/issues/395) - Security Audit Trail implementation
