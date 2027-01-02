---
title: "Change Data Capture (CDC) in Encina"
layout: default
parent: "Features"
---

# Change Data Capture (CDC) in Encina

This guide explains how to capture and react to database changes in real-time using Encina's CDC infrastructure. Encina provides a provider-agnostic abstraction layer with connectors for SQL Server, PostgreSQL, MySQL, MongoDB, and Debezium.

## Table of Contents

1. [Overview](#overview)
2. [The Problem](#the-problem)
3. [The Solution](#the-solution)
4. [Quick Start](#quick-start)
5. [Architecture](#architecture)
6. [Configuration Options](#configuration-options)
7. [Core Abstractions](#core-abstractions)
8. [Messaging Integration](#messaging-integration)
9. [Health Checks](#health-checks)
10. [Error Handling](#error-handling)
11. [Provider Support](#provider-support)
12. [Sharded CDC](#sharded-cdc)
13. [Cache Invalidation](#cache-invalidation)
14. [Dead Letter Queue](#dead-letter-queue)
15. [Testing](#testing)
16. [Best Practices](#best-practices)
17. [FAQ](#faq)

---

## Overview

Change Data Capture (CDC) streams database changes as events, enabling reactive architectures without modifying application code.

| Feature | Description |
|---------|-------------|
| **Real-time Streaming** | Capture inserts, updates, and deletes as they happen |
| **Provider-Agnostic** | Same API for SQL Server, PostgreSQL, MySQL, MongoDB, Debezium |
| **Position Tracking** | Resume from the last processed position after restart |
| **Messaging Bridge** | Publish CDC events as `INotification` via Encina's pipeline |
| **Outbox CDC** | Replace polling-based outbox with CDC-driven processing |
| **Health Checks** | Built-in health monitoring for each connector |
| **Railway-Oriented** | All operations return `Either<EncinaError, T>` |

### Why CDC?

| Benefit | Description |
|---------|-------------|
| **Decoupling** | React to changes without modifying the writing application |
| **Event Sourcing** | Build event logs from database mutations |
| **Cache Invalidation** | Invalidate caches when underlying data changes |
| **Replication** | Synchronize data across systems in near real-time |
| **Audit Trail** | Track all changes for compliance and debugging |
| **Microservices** | Propagate state changes across service boundaries |

---

## The Problem

Traditional approaches to detecting database changes have significant drawbacks:

### Challenge 1: Polling is Wasteful

```csharp
// Without CDC - polling for changes every N seconds
while (!cancellationToken.IsCancellationRequested)
{
    var changes = await db.Orders
        .Where(o => o.ModifiedAtUtc > lastCheck)
        .ToListAsync();

    foreach (var order in changes)
    {
        await ProcessChangeAsync(order);
    }

    lastCheck = DateTime.UtcNow;
    await Task.Delay(TimeSpan.FromSeconds(5));
}
// Problems: missed deletes, clock skew, database load, latency
```

### Challenge 2: Trigger-Based Approaches are Fragile

```sql
-- Database triggers couple schema to application logic
CREATE TRIGGER trg_OrderChanged ON Orders
AFTER INSERT, UPDATE, DELETE
AS BEGIN
    -- Tightly coupled, hard to test, vendor-specific
    INSERT INTO ChangeLog (TableName, Operation, Data)
    VALUES ('Orders', 'UPDATE', (SELECT * FROM inserted FOR JSON AUTO));
END
```

### Challenge 3: Provider Lock-In

Each database has a different CDC mechanism (Change Tracking, WAL, binlog, Change Streams), requiring provider-specific code that is hard to swap.

---

## The Solution

Encina provides a unified CDC abstraction layer:

```csharp
// With Encina CDC - provider-agnostic, type-safe
public class OrderChangeHandler : IChangeEventHandler<Order>
{
    public ValueTask<Either<EncinaError, Unit>> HandleInsertAsync(
        Order entity, ChangeContext context)
    {
        Console.WriteLine($"New order created: {entity.Id}");
        return new(Right(unit));
    }

    public ValueTask<Either<EncinaError, Unit>> HandleUpdateAsync(
        Order before, Order after, ChangeContext context)
    {
        Console.WriteLine($"Order {after.Id} updated");
        return new(Right(unit));
    }

    public ValueTask<Either<EncinaError, Unit>> HandleDeleteAsync(
        Order entity, ChangeContext context)
    {
        Console.WriteLine($"Order {entity.Id} deleted");
        return new(Right(unit));
    }
}
```

Switch providers without changing handler code:

```csharp
// SQL Server
services.AddEncinaCdcSqlServer(opts => { opts.ConnectionString = "..."; });

// PostgreSQL
services.AddEncinaCdcPostgreSql(opts => { opts.ConnectionString = "..."; });

// MongoDB
services.AddEncinaCdcMongoDb(opts => { opts.ConnectionString = "..."; });
```

---

## Quick Start

### 1. Install NuGet packages

```bash
dotnet add package Encina.Cdc
dotnet add package Encina.Cdc.SqlServer  # or PostgreSql, MySql, MongoDb, Debezium
```

### 2. Create a change handler

```csharp
public class OrderChangeHandler : IChangeEventHandler<Order>
{
    private readonly ILogger<OrderChangeHandler> _logger;

    public OrderChangeHandler(ILogger<OrderChangeHandler> logger) => _logger = logger;

    public ValueTask<Either<EncinaError, Unit>> HandleInsertAsync(
        Order entity, ChangeContext context)
    {
        _logger.LogInformation("Order {OrderId} created in {Table}",
            entity.Id, context.TableName);
        return new(Right(unit));
    }

    public ValueTask<Either<EncinaError, Unit>> HandleUpdateAsync(
        Order before, Order after, ChangeContext context)
    {
        _logger.LogInformation("Order {OrderId} updated", after.Id);
        return new(Right(unit));
    }

    public ValueTask<Either<EncinaError, Unit>> HandleDeleteAsync(
        Order entity, ChangeContext context)
    {
        _logger.LogInformation("Order {OrderId} deleted", entity.Id);
        return new(Right(unit));
    }
}
```

### 3. Configure services

```csharp
// Register CDC core services
services.AddEncinaCdc(config =>
{
    config.UseCdc()
          .AddHandler<Order, OrderChangeHandler>()
          .WithTableMapping<Order>("dbo.Orders")
          .WithOptions(opts =>
          {
              opts.PollingInterval = TimeSpan.FromSeconds(5);
              opts.BatchSize = 100;
          });
});

// Register a provider (SQL Server example)
services.AddEncinaCdcSqlServer(opts =>
{
    opts.ConnectionString = connectionString;
    opts.TrackedTables = ["dbo.Orders"];
});
```

### 4. Run

The `CdcProcessor` runs as a `BackgroundService` and starts automatically with your host. It streams changes from the connector, dispatches them to handlers, and tracks position.

---

## Architecture

```mermaid
flowchart LR
    A["Database<br/>(changes)"] --> B["ICdcConnector<br/>(provider)"]
    B --> C["CdcProcessor<br/>(background)"]
    C --> D["ICdcDispatcher<br/>(routes by table)"]
    D --> E["IChangeEventHandler<br/>(Order)"]
    D --> F["ICdcEventInterceptor<br/>(MessagingBridge)"]
    D --> G["ICdcPositionStore<br/>(saves progress)"]
```

### Processing Loop

1. **CdcProcessor** (BackgroundService) polls the connector at `PollingInterval`
2. **ICdcConnector** streams `ChangeEvent` instances from the database
3. **ICdcDispatcher** routes events to typed `IChangeEventHandler<T>` based on table mappings
4. **ICdcEventInterceptor** runs after the handler succeeds (e.g., messaging bridge); a `Left` or exception from it fails the dispatch, and later interceptors are skipped
5. **ICdcPositionStore** saves the position after each successful or dead-lettered event

### Error Handling

This section describes `CdcProcessor`. The sharded processor behaves differently: it does not retry or dead-letter a failed event (see [Sharded CDC: Retry Behavior](cdc-sharding.md#retry-behavior)).

**A failed dispatch.** A dispatch that returns `Left` or throws is a failure of that event, whether the failure comes from the typed handler or from an `ICdcEventInterceptor`. This includes an `OperationCanceledException` that the shutdown did not cause.

1. The processor retries the same event in place, inside the open stream, before it reads the next one. Each attempt gets its own DI scope, so a retry resolves the handler, the interceptors and their scoped dependencies again. The handler runs again even if it succeeded and an interceptor failed, so handlers and interceptors must be idempotent (at-least-once).
2. It retries up to `MaxRetries` times. The backoff is `BaseRetryDelay * 2^(retryCount-1)`.
3. When the retries are exhausted, it writes the event to `ICdcDeadLetterStore`. It records the error code; a `Left` without one (as the built-in dispatcher returns) is logged and recorded as the exception type and stack trace, never the message.
4. Only after that write succeeds does it save the event's position and read the next event of the same stream. If saving that position fails, the failure is logged and processing continues.

```mermaid
flowchart TD
    A["Dispatch event"] -->|success| B["Save position"]
    A -->|Left or exception| C["Retry same event with backoff"]
    C -->|retry succeeds| B
    C -->|retries exhausted| D{"Dead letter written?"}
    D -->|yes| B
    D -->|no store, or write fails| E["Wait PollingInterval, new retry series"]
    E --> A
```

**No dead letter.** With no dead letter store configured, or while the write returns `Left` or throws, the same event keeps being retried, one series after another with `PollingInterval` between them. The stream stalls and the processor skips nothing. What a connector still has when its stream is opened again depends on the connector. MySQL restarts at the end of the binlog on every reopen, including after a full batch, not only after a dropped connection ([#2397](https://github.com/dlrivada/Encina/issues/2397)). Debezium Kafka can also skip messages (from reading the code, not from running it): it polls only when the processor asks for the next event, so a stall or retry series longer than `MaxPollIntervalMs` (default 300000) should drop the consumer from its group. The connector commits no offsets, so with `AutoOffsetReset` set to `latest` the rejoined consumer is expected to start at the end of the topic; the default, `earliest`, does not skip this way but can deliver events again.

Two known cases fail on every attempt, so each such event stalls the stream or is dead-lettered:

- MongoDB: every typed handler dispatch fails ([#5229](https://github.com/dlrivada/Encina/issues/5229)).
- PostgreSQL updates with no before image. Set [`REPLICA IDENTITY FULL`](cdc-postgresql.md) on the table.

**Restarts.** An event being retried lives in memory only. After a restart it is read again only if the connector resumes from the saved position. Some connectors have known gaps today:

- MySQL never applies the restored position, and Debezium Kafka never commits offsets ([#2397](https://github.com/dlrivada/Encina/issues/2397)).
- MySQL events carry a placeholder position, so the saved position cannot resume ([#5693](https://github.com/dlrivada/Encina/issues/5693)).
- Debezium HTTP acknowledges events while they are only held in memory, so a stop loses them ([#5848](https://github.com/dlrivada/Encina/issues/5848)).
- SQL Server reads its saved version after a restart, but its change query is invalid and it keeps one version for all tables ([#2395](https://github.com/dlrivada/Encina/issues/2395)).

**A failed stream.** A `Left` yielded by the stream has no event to retry. It ends the cycle, and the next cycle reads the stream again after a backoff. What happens to the item depends on the connector:

- One that has already consumed it (a Debezium Kafka parse failure, a Debezium DDL event) does not yield it again, and a later event saves a position past it.
- One that reads again (a PostgreSQL decode failure) yields it again and does not advance.

These cycle failures, including exceptions from the stream, are counted apart from event retries. After more than `MaxRetries` consecutive ones with no event handled in between, a placeholder entry (table `unknown`) is written to the dead letter store, if one is configured, and no position is saved. An exception from the position save after a successful dispatch also ends the cycle. The dispatch has just reset the count, so it gets the first backoff step and never reaches that entry, unless `MaxRetries` is `0`: then each such exception writes the placeholder entry (if a store is configured), with no backoff step.

**Position saves.** A `Left` from `ICdcPositionStore.SavePositionAsync` after a successful dispatch is currently ignored. Delivery is meant to be at least once, not exactly once (the gaps above can still lose events): an event can be dispatched again, so handlers must be idempotent.

---

## Configuration Options

### CdcOptions

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `Enabled` | `bool` | `false` | Enable CDC processing |
| `PollingInterval` | `TimeSpan` | `5s` | Interval between polling cycles |
| `BatchSize` | `int` | `100` | Max events per batch |
| `MaxRetries` | `int` | `3` | Retries of a failed event, or consecutive failed cycles, before dead-lettering |
| `BaseRetryDelay` | `TimeSpan` | `1s` | Base delay for exponential backoff |
| `TableFilters` | `string[]` | `[]` | Table name filters (empty = all) |
| `EnablePositionTracking` | `bool` | `true` | Enable position persistence |
| `UseMessagingBridge` | `bool` | `false` | Enable CDC-to-messaging bridge |
| `UseOutboxCdc` | `bool` | `false` | Enable CDC-driven outbox processing |

### CdcMessagingOptions

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `TopicPattern` | `string` | `{tableName}.{operation}` | Topic name pattern for notifications |
| `IncludeTables` | `string[]` | `[]` | Tables to include (empty = all) |
| `ExcludeTables` | `string[]` | `[]` | Tables to exclude (takes precedence) |
| `IncludeOperations` | `ChangeOperation[]` | `[]` | Operations to include (empty = all) |

---

## Core Abstractions

### ICdcConnector

The connector streams database changes and tracks position:

```csharp
public interface ICdcConnector
{
    string ConnectorId { get; }

    IAsyncEnumerable<Either<EncinaError, ChangeEvent>> StreamChangesAsync(
        CancellationToken cancellationToken = default);

    Task<Either<EncinaError, CdcPosition>> GetCurrentPositionAsync(
        CancellationToken cancellationToken = default);
}
```

### IChangeEventHandler\<TEntity\>

Typed handler for reacting to changes:

```csharp
public interface IChangeEventHandler<in TEntity>
{
    ValueTask<Either<EncinaError, Unit>> HandleInsertAsync(TEntity entity, ChangeContext context);
    ValueTask<Either<EncinaError, Unit>> HandleUpdateAsync(TEntity before, TEntity after, ChangeContext context);
    ValueTask<Either<EncinaError, Unit>> HandleDeleteAsync(TEntity entity, ChangeContext context);
}
```

### ChangeEvent

Represents a single captured change:

```csharp
public sealed record ChangeEvent(
    string TableName,
    ChangeOperation Operation,   // Insert, Update, Delete, Snapshot
    object? Before,              // null for Insert/Snapshot
    object? After,               // null for Delete
    ChangeMetadata Metadata);
```

### ChangeContext

Context provided to handlers:

```csharp
public sealed record ChangeContext(
    string TableName,
    ChangeMetadata Metadata,
    CancellationToken CancellationToken);
```

### ChangeMetadata

Metadata about the captured change:

```csharp
public sealed record ChangeMetadata(
    CdcPosition Position,
    DateTime CapturedAtUtc,
    string? TransactionId,
    string? SourceDatabase,
    string? SourceSchema);
```

### CdcPosition

Abstract base for provider-specific position tracking:

```csharp
public abstract class CdcPosition : IComparable<CdcPosition>
{
    public abstract byte[] ToBytes();
    public abstract int CompareTo(CdcPosition? other);
    public abstract override string ToString();
}
```

### ICdcPositionStore

Persistent storage for resume positions:

```csharp
public interface ICdcPositionStore
{
    Task<Either<EncinaError, Option<CdcPosition>>> GetPositionAsync(string connectorId, ...);
    Task<Either<EncinaError, Unit>> SavePositionAsync(string connectorId, CdcPosition position, ...);
    Task<Either<EncinaError, Unit>> DeletePositionAsync(string connectorId, ...);
}
```

### ICdcEventInterceptor

Cross-cutting concern invoked after the handler succeeds; its failure fails the dispatch:

```csharp
public interface ICdcEventInterceptor
{
    ValueTask<Either<EncinaError, Unit>> OnEventDispatchedAsync(
        ChangeEvent changeEvent,
        CancellationToken cancellationToken = default);
}
```

### CdcConfiguration

Fluent builder for configuring CDC services:

```csharp
services.AddEncinaCdc(config =>
{
    config.UseCdc()                                              // Enable processing
          .AddHandler<Order, OrderChangeHandler>()               // Register handler
          .WithTableMapping<Order>("dbo.Orders")                 // Map table → entity
          .WithOptions(opts => { opts.BatchSize = 50; })         // Configure options
          .WithMessagingBridge(opts => { ... })                  // Enable messaging bridge
          .UseOutboxCdc("OutboxMessages");                       // Enable outbox CDC
});
```

---

## Messaging Integration

CDC events can be published as `INotification` through Encina's notification pipeline.

### Messaging Bridge

Enable the bridge to automatically publish `CdcChangeNotification` for all captured changes:

```csharp
config.WithMessagingBridge(opts =>
{
    opts.TopicPattern = "cdc.{tableName}.{operation}";
    opts.IncludeTables = ["Orders", "Customers"];
    opts.ExcludeTables = ["__EFMigrationsHistory"];
    opts.IncludeOperations = [ChangeOperation.Insert, ChangeOperation.Update];
});
```

Handle notifications downstream:

```csharp
public class CdcNotificationHandler : INotificationHandler<CdcChangeNotification>
{
    public ValueTask<Either<EncinaError, Unit>> HandleAsync(
        CdcChangeNotification notification, CancellationToken ct)
    {
        // notification.TableName, notification.Operation, notification.TopicName
        // notification.Before, notification.After, notification.Metadata
        return new(Right(unit));
    }
}
```

### CdcChangeNotification

```csharp
public sealed record CdcChangeNotification(
    string TableName,
    ChangeOperation Operation,
    object? Before,
    object? After,
    ChangeMetadata Metadata,
    string TopicName) : INotification;
```

Factory method: `CdcChangeNotification.FromChangeEvent(changeEvent, topicPattern)`.

### Outbox CDC Integration

Replace polling-based outbox processing with CDC-driven processing:

```csharp
config.UseOutboxCdc("OutboxMessages");
```

The `OutboxCdcHandler` monitors the outbox table via CDC and immediately publishes stored notifications when new rows are inserted. It skips already-processed rows (`ProcessedAtUtc != null`) for safe coexistence with the traditional `OutboxProcessor`.

See [Outbox CDC Integration Example](../examples/cdc-outbox-integration.md) for details.

---

## Health Checks

Each provider includes a health check that verifies connector connectivity:

| Provider | Health Check Class |
|----------|-------------------|
| SQL Server | `SqlServerCdcHealthCheck` |
| PostgreSQL | `PostgresCdcHealthCheck` |
| MySQL | `MySqlCdcHealthCheck` |
| MongoDB | `MongoCdcHealthCheck` |
| Debezium | `DebeziumCdcHealthCheck` |

---

## Error Handling

### Error Codes

| Code | Description |
|------|-------------|
| `encina.cdc.connection_failed` | Failed to connect to the CDC source |
| `encina.cdc.position_invalid` | Stored position is invalid or corrupted |
| `encina.cdc.stream_interrupted` | Change stream was interrupted unexpectedly |
| `encina.cdc.handler_failed` | The handler or an interceptor threw, or the handler could not be resolved or its scope could not be disposed |
| `encina.cdc.deserialization_failed` | Failed to deserialize change event payload |
| `encina.cdc.position_store_failed` | Failed to read/write position store |
| `encina.cdc.dead_letter_not_found` | Dead letter entry ID does not exist |
| `encina.cdc.dead_letter_already_resolved` | Dead letter entry was already resolved |
| `encina.cdc.dead_letter_store_failed` | Failed to persist a CDC event to the dead letter store |
| `encina.cdc.dead_letter_invalid_resolution` | Invalid resolution. No built-in store returns it: a resolved entry returns `dead_letter_already_resolved`, an undefined resolution value on a pending entry throws `ArgumentOutOfRangeException` |

### Error Factories

```csharp
CdcErrors.ConnectionFailed("Server unreachable");
CdcErrors.ConnectionFailed("Timeout", exception);
CdcErrors.PositionInvalid(position);
CdcErrors.StreamInterrupted(exception);
CdcErrors.HandlerFailed("dbo.Orders", exception);
CdcErrors.DeserializationFailed("dbo.Orders", typeof(Order), exception);
CdcErrors.PositionStoreFailed("my-connector", exception);
CdcErrors.DeadLetterNotFound(id);
CdcErrors.DeadLetterAlreadyResolved(id);
CdcErrors.DeadLetterAddFailed(exception);
CdcErrors.DeadLetterResolveFailed(id, exception);
```

---

## Provider Support

| Provider | Package | CDC Mechanism | Position Type |
|----------|---------|---------------|---------------|
| SQL Server | `Encina.Cdc.SqlServer` | Change Tracking | `SqlServerCdcPosition` (version long) |
| PostgreSQL | `Encina.Cdc.PostgreSql` | Logical Replication (WAL) | `PostgresCdcPosition` (LSN) |
| MySQL | `Encina.Cdc.MySql` | Binary Log Replication | `MySqlCdcPosition` (GTID or file/pos) |
| MongoDB | `Encina.Cdc.MongoDb` | Change Streams | `MongoCdcPosition` (resume token) |
| Debezium | `Encina.Cdc.Debezium` | HTTP Consumer | `DebeziumCdcPosition` (offset JSON) |

See individual provider documentation:

- [SQL Server CDC](cdc-sqlserver.md)
- [PostgreSQL CDC](cdc-postgresql.md)
- [MySQL CDC](cdc-mysql.md)
- [MongoDB CDC](cdc-mongodb.md)
- [Debezium CDC](cdc-debezium.md)

---

## Sharded CDC

For sharded database topologies, Encina provides `IShardedCdcConnector` which aggregates per-shard `ICdcConnector` instances into a unified change stream with per-shard position tracking.

### Key Features

- **`IShardedCdcConnector`**: Aggregates per-shard connectors via `StreamAllShardsAsync()` or `StreamShardAsync()`
- **`IShardedCdcPositionStore`**: Tracks positions per `(shardId, connectorId)` composite key
- **`ShardedCdcProcessor`**: `BackgroundService` that replaces `CdcProcessor` for sharded topologies
- **Two processing modes**: `Aggregated` (cross-shard ordering) and `PerShardParallel` (independent)
- **Runtime topology changes**: Add/remove shards without restart

### Quick Example

```csharp
services.AddEncinaCdc(config =>
{
    config.UseCdc()
          .AddHandler<Order, OrderChangeHandler>()
          .WithShardedCapture(opts =>
          {
              opts.AutoDiscoverShards = true;
              opts.ProcessingMode = ShardedProcessingMode.Aggregated;
              opts.MaxLagThreshold = TimeSpan.FromMinutes(5);
          });
});
```

For complete documentation, see the **[Sharded CDC Guide](cdc-sharding.md)**.

---

## Cache Invalidation

CDC can automatically invalidate query cache entries across all application instances when database changes are detected from any source (other instances, direct SQL, migrations, external services).

### Key Features

- **`QueryCacheInvalidationCdcHandler`**: Translates CDC events into `RemoveByPatternAsync` calls
- **`CacheInvalidationSubscriberService`**: Receives pub/sub messages and invalidates local cache
- **Pattern matching**: Uses `{prefix}:*:{entityType}:*` to match `QueryCacheInterceptor` keys
- **Resilient**: Cache/pub/sub failures never block the CDC pipeline

### Quick Example

```csharp
services.AddEncinaCdc(config =>
{
    config.UseCdc()
          .WithCacheInvalidation(opts =>
          {
              opts.Tables = ["Orders", "Products"];
              opts.TableToEntityTypeMappings = new Dictionary<string, string>
              {
                  ["dbo.Orders"] = "Order"
              };
          });
});
```

For complete documentation, see the **[CDC Cache Invalidation Guide](cdc-cache-invalidation.md)**.

---

## Dead Letter Queue

When a CDC event fails processing after all retry attempts, `CdcProcessor` writes it to a **Dead Letter Queue (DLQ)** for later inspection, replay, or discard. The DLQ is opt-in. Without it, the failed event keeps being retried, so the stream does not advance past it (see [Error Handling](#error-handling)). The sharded processor never dead-letters events.

### Key Features

| Feature | Description |
|---------|-------------|
| **Automatic persistence** | `CdcProcessor` dead-letters failed events after `MaxRetries` exhaustion |
| **Resolution workflow** | Replay or discard individual entries via `ICdcDeadLetterStore` |
| **Health checks** | Monitor pending DLQ entries with configurable thresholds |
| **OpenTelemetry metrics** | A pending-entries gauge (see [Observability](#observability)) |
| **Fail-safe writes** | A failed DLQ write is logged and never crashes the processor; a failed event keeps being retried and no position is saved past it |
| **Railway-oriented** | All operations return `Either<EncinaError, T>` |

### Configuration

The DLQ is enabled by registering an `ICdcDeadLetterStore` implementation. An in-memory implementation is included by default:

```csharp
services.AddEncinaCdc(config =>
{
    config.UseCdc()
          .AddHandler<Order, OrderChangeHandler>()
          .UseDeadLetterQueue(); // Registers InMemoryCdcDeadLetterStore
});
```

The in-memory store loses its entries when the process restarts, although the positions of those events are already saved. For production environments, provide your own database-backed implementation:

```csharp
services.AddSingleton<ICdcDeadLetterStore, MyDatabaseDeadLetterStore>();
```

### Core Abstractions

#### ICdcDeadLetterStore

```csharp
public interface ICdcDeadLetterStore
{
    Task<Either<EncinaError, Unit>> AddAsync(
        CdcDeadLetterEntry entry, CancellationToken cancellationToken = default);

    Task<Either<EncinaError, IReadOnlyList<CdcDeadLetterEntry>>> GetPendingAsync(
        int maxCount, CancellationToken cancellationToken = default);

    Task<Either<EncinaError, Unit>> ResolveAsync(
        Guid id, CdcDeadLetterResolution resolution, CancellationToken cancellationToken = default);
}
```

#### CdcDeadLetterEntry

```csharp
public sealed record CdcDeadLetterEntry(
    Guid Id,                    // Unique entry identifier
    ChangeEvent OriginalEvent,  // The failed change event
    string ErrorMessage,        // Error code or exception type, never the message
    string StackTrace,          // Exception stack trace, empty when there is none
    int RetryCount,             // Number of retries attempted
    DateTime FailedAtUtc,       // When the event was dead-lettered
    string ConnectorId,         // Source connector identifier
    CdcDeadLetterStatus Status); // Pending, Replayed, or Discarded
```

#### CdcDeadLetterStatus / CdcDeadLetterResolution

```csharp
public enum CdcDeadLetterStatus { Pending, Replayed, Discarded }
public enum CdcDeadLetterResolution { Replay, Discard }
```

### Resolution Workflow

Query pending entries and resolve them individually. Resolving an entry as `Replay` in the in-memory store only marks it `Replayed`; `CdcProcessor` does not dispatch the event again.

```csharp
// Retrieve pending entries
var pending = await dlqStore.GetPendingAsync(maxCount: 50);

foreach (var entry in pending.Match(Right: e => e, Left: _ => []))
{
    // Inspect the original event and error
    logger.LogWarning("DLQ entry {Id}: {Error}", entry.Id, entry.ErrorMessage);

    // Replay or discard
    await dlqStore.ResolveAsync(entry.Id, CdcDeadLetterResolution.Replay);
}
```

### Error Codes

| Code | Description |
|------|-------------|
| `encina.cdc.dead_letter_not_found` | Entry ID does not exist in the store |
| `encina.cdc.dead_letter_already_resolved` | Entry has already been resolved |
| `encina.cdc.dead_letter_store_failed` | Failed to persist entry to the store |
| `encina.cdc.dead_letter_invalid_resolution` | Invalid resolution; not returned by the built-in stores |

### Health Check

`UseDeadLetterQueue()` registers `CdcDeadLetterHealthCheck` as an `IEncinaHealthCheck`. It reports **Degraded** or **Unhealthy** when the pending count is greater than a threshold.

Configure thresholds via `CdcDeadLetterHealthCheckOptions`:

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `WarningThreshold` | `int` | `10` | Degraded above this pending count |
| `CriticalThreshold` | `int` | `100` | Unhealthy above this pending count |

### Observability

The `Encina.Cdc.DeadLetter` meter defines these instruments. Only `pending` is updated today, by the health check:

| Metric | Type | Description |
|--------|------|-------------|
| `cdc.dead_letter.added` | Counter | Events added to the DLQ |
| `cdc.dead_letter.resolved` | Counter | Entries resolved |
| `cdc.dead_letter.pending` | Gauge | Pending entries |

### Testing

Use `FakeCdcDeadLetterStore` from `Encina.Testing.Fakes` for unit and integration tests:

```csharp
var dlqStore = new FakeCdcDeadLetterStore();

// ... run processor logic ...

// Verify entries were dead-lettered
dlqStore.GetEntries().Count.ShouldBe(1);
dlqStore.WasEventDeadLettered(entryId).ShouldBeTrue();
dlqStore.GetEntriesByConnector("my-connector").Count.ShouldBe(1);
```

---

## Testing

### Unit Testing with Test Helpers

Use `IChangeEventHandler<T>` implementations directly in unit tests:

```csharp
var handler = new OrderChangeHandler(logger);
var context = new ChangeContext("dbo.Orders", metadata, CancellationToken.None);

var result = await handler.HandleInsertAsync(new Order { Id = 1 }, context);

result.IsRight.ShouldBeTrue();
```

### Integration Testing with TestCdcConnector

For integration tests, create in-memory connectors with pre-loaded events:

```csharp
var connector = new TestCdcConnector("test");
connector.AddEvent(new ChangeEvent(
    "dbo.Orders",
    ChangeOperation.Insert,
    Before: null,
    After: new Order { Id = 1, Name = "Test" },
    metadata));

services.AddSingleton<ICdcConnector>(connector);
```

### Test Coverage

The CDC feature includes 355+ tests:

- ~156 unit tests
- ~55 integration tests
- ~50 guard tests
- ~47 contract tests
- ~47 property tests

---

## Best Practices

### 1. Keep Handlers Fast

Handlers run in the processing loop. Offload heavy work to background jobs or queues:

```csharp
public ValueTask<Either<EncinaError, Unit>> HandleInsertAsync(
    Order entity, ChangeContext context)
{
    // Fast: enqueue for async processing
    _backgroundQueue.Enqueue(new ProcessOrderCommand(entity.Id));
    return new(Right(unit));
}
```

### 2. Use Position Tracking

Always enable position tracking in production to avoid reprocessing on restart:

```csharp
opts.EnablePositionTracking = true;
```

### 3. Set Appropriate Batch Sizes

Balance latency vs throughput:

```csharp
opts.BatchSize = 100;          // Default: good for most cases
opts.PollingInterval = TimeSpan.FromSeconds(2);  // Lower for near real-time
```

### 4. Filter Tables

Only capture tables you need to reduce overhead:

```csharp
opts.TableFilters = ["dbo.Orders", "dbo.Customers"];
```

### 5. Handle Errors Gracefully

Return `Left(error)` instead of throwing exceptions:

```csharp
try
{
    await ProcessAsync(entity);
    return Right(unit);
}
catch (Exception ex)
{
    return Left(CdcErrors.HandlerFailed(context.TableName, ex));
}
```

### 6. Use Messaging Bridge for Cross-Cutting Concerns

Instead of duplicating logic across handlers, use the messaging bridge to publish `CdcChangeNotification` and handle them centrally with `INotificationHandler<CdcChangeNotification>`.

---

## FAQ

### Can I use multiple providers simultaneously?

For a single database, each application registers one `ICdcConnector`. For **sharded databases**, use `WithShardedCapture()` which aggregates per-shard connectors into a unified stream via `IShardedCdcConnector`. See the [Sharded CDC Guide](cdc-sharding.md) for details. For entirely different databases with different schemas, run separate CDC instances or use Debezium.

### What happens if a handler fails?

With `CdcProcessor`, the stream stops at the failed event, which is retried with backoff and then dead-lettered. Its position is saved only after a successful dispatch or a successful dead letter write. After a restart, that event is read again only if the connector resumes from the saved position. See [Error Handling](#error-handling).

### Does CDC capture schema changes?

No. CDC captures data changes (INSERT, UPDATE, DELETE). Schema migrations (ALTER TABLE) are not captured as change events.

### Can I use CDC without the messaging bridge?

Yes. The messaging bridge is optional. You can use `IChangeEventHandler<T>` directly without enabling `WithMessagingBridge()`.

### How does Outbox CDC differ from the traditional Outbox Processor?

The traditional `OutboxProcessor` polls the outbox table at regular intervals. `UseOutboxCdc()` replaces polling with CDC, publishing notifications immediately when new outbox rows are inserted. Both can coexist safely.

### What happens to events that fail after all retries?

With `CdcProcessor` and a registered `ICdcDeadLetterStore`, the failed event is persisted with its error context (error code or exception type, stack trace, retry count, connector ID) for later inspection. You can query pending entries and mark them as replayed or discarded. With no DLQ store, or while the write fails, the event keeps being retried and the stream does not advance past it. The sharded processor drops failed events.

### What is the `Snapshot` operation?

`ChangeOperation.Snapshot` represents an initial load of existing data. Some providers emit snapshot events when first connecting to capture the current state before streaming live changes.
