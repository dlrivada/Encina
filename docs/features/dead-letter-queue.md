---
title: "How to enable the persistent dead letter queue"
layout: default
parent: "Features"
---

# How to enable the persistent dead letter queue

This guide shows you how to turn on the database-backed dead letter queue (DLQ) on any of the 10 database providers, create its table, and use `IDeadLetterManager` to list, replay, count and clean up the messages that failed for good. It assumes you already use one of the Encina provider packages (ADO.NET, Dapper, EF Core or MongoDB). The pre-1.0 API may still change.

The reasons behind the design (oldest-first order, one dead letter per source message, the tenant column, binary collation) are in [ADR-046](../architecture/adr/046-persistent-dead-letter-queue.md). The members of every type are in the generated API reference (`/api/` on the site).

## What you get

```mermaid
sequenceDiagram
    autonumber
    participant Src as Your code or a source
    participant Orc as DeadLetterOrchestrator
    participant Store as IDeadLetterStore
    participant Op as Operator or job
    participant Mgr as IDeadLetterManager
    participant Cln as DeadLetterCleanupProcessor

    Note over Src,Store: Capture
    Src->>Orc: AddAsync(request, DeadLetterContext)
    Orc->>Store: AddAsync(message)
    alt (SourcePattern, SourceMessageId) is new
        Store-->>Orc: Right(true), OnDeadLetter runs once
    else already captured
        Store-->>Orc: Right(false), existing dead letter returned
    end

    Note over Op,Store: Replay
    Op->>Mgr: ReplayAsync(id)
    Mgr->>Store: TryClaimForReplayAsync
    alt claim won
        Mgr->>Mgr: send the stored request through IEncina
        Mgr->>Store: MarkAsReplayedAsync(outcome code)
    else claim held or message gone
        Mgr-->>Op: failed ReplayResult (dlq.replay_in_progress) or Left (dlq.not_found)
    end

    Note over Cln,Store: Expiry
    loop every CleanupInterval
        Cln->>Store: DeleteExpiredAsync
        Store-->>Cln: Right(count) of rows with ExpiresAtUtc at or before now
    end
```

A message is stored in a `DeadLetterMessages` table (a `dead_letter_messages` collection on MongoDB), survives restarts, and expires after `DeadLetterOptions.RetentionPeriod` (default 7 days; `null` disables expiry).

## Before you start

- A provider registration you already call: `AddEncinaADO`, `AddEncinaDapper`, `AddEncinaEntityFrameworkCore<TDbContext>` or `AddEncinaMongoDB`.
- ADO.NET and Dapper stores need a connection that derives from `System.Data.Common.DbConnection` (`SqlConnection`, `NpgsqlConnection`, `MySqlConnection`). Any other `IDbConnection` is rejected with an `ArgumentException`, because the stores never fall back to synchronous calls.
- With the queue on, the built-in sources (recoverability, outbox, inbox, scheduling and sagas) capture their terminal failures on their own; step 1 switches the queue on and "What each source captures" lists what each one stores. You call `DeadLetterOrchestrator` yourself only for your own sources (step 3).

## 1. Switch the queue on

The queue is opt-in. Set `UseDeadLetterQueue` in the same configuration action you already pass to the provider. Registration is first-wins: the store, the factory and `DeadLetterOptions` keep the values of the first call, so a later `AddEncinaDeadLetterQueue` after a provider registered the queue with `UseDeadLetterQueue` does not replace the options. Configure the queue in the first call. The registration adds the store, the message factory, `DeadLetterOrchestrator`, `IDeadLetterManager`, `DeadLetterHealthCheck` and, when `EnableAutomaticCleanup` is `true` and `RetentionPeriod` is set, the `DeadLetterCleanupProcessor` hosted service.

ADO.NET and Dapper (SQL Server shown; PostgreSQL and MySQL use the same call from their own namespace):

```csharp
using Encina.ADO.SqlServer;

services.AddEncinaADO(connectionString, config =>
{
    config.UseDeadLetterQueue = true;
    config.DeadLetterOptions.RetentionPeriod = TimeSpan.FromDays(14);
});
```

With `Encina.Dapper.*`, call `AddEncinaDapper(connectionString, config => { ... })` the same way. On the ADO.NET tenancy path, `AddEncinaADOWithTenancy` (SQL Server), `AddEncinaADOPostgreSQLWithTenancy` and `AddEncinaADOMySQLWithTenancy` also honour `UseDeadLetterQueue`.

EF Core:

```csharp
using Encina.EntityFrameworkCore;

services.AddEncinaEntityFrameworkCore<AppDbContext>(config =>
{
    config.UseDeadLetterQueue = true;
});
```

MongoDB (the options class has the same two members):

```csharp
using Encina.MongoDB;

services.AddEncinaMongoDB(options =>
{
    options.ConnectionString = connectionString;
    options.UseDeadLetterQueue = true;
    options.DeadLetterOptions.RetentionPeriod = TimeSpan.FromDays(14);
});
```

If your application registers its own `IDeadLetterStore` first (or the test fake from `Encina.Testing.Fakes`), that registration is kept: the store and factory use `TryAdd`, and a provider registered first is not replaced by a later call with other types.

## 2. Create the table

Run the script that matches your provider, or apply the EF Core configuration and create a migration.

| Provider family | What to run |
| --- | --- |
| ADO.NET and Dapper, SQL Server | `src/Encina.ADO.SqlServer/Scripts/029_CreateDeadLetterMessagesTable.sql` (the Dapper package has the same file under `src/Encina.Dapper.SqlServer/Scripts/`) |
| ADO.NET and Dapper, PostgreSQL | `029_CreateDeadLetterMessagesTable.sql` in `src/Encina.ADO.PostgreSQL/Scripts/` or `src/Encina.Dapper.PostgreSQL/Scripts/` |
| ADO.NET and Dapper, MySQL | `029_CreateDeadLetterMessagesTable.sql` in `src/Encina.ADO.MySQL/Scripts/` or `src/Encina.Dapper.MySQL/Scripts/` |
| EF Core | `DeadLetterMessageConfiguration` in `OnModelCreating`, then `dotnet ef migrations add AddDeadLetterQueue` |
| MongoDB | nothing: `MongoDbIndexCreator` creates the indexes at startup while `EncinaMongoDbOptions.CreateIndexes` is `true` (the default) |

The scripts, the EF configuration and the MongoDB indexes describe the same table, so switching the provider family does not change the schema. On PostgreSQL the identifiers are quoted PascalCase (`"DeadLetterMessages"`).

### EF Core: pass the collation

`DeadLetterMessageConfiguration` has no parameterless constructor. You must pass the collation of the six filter-key columns (`RequestType`, `ErrorCode`, `CorrelationId`, `SourcePattern`, `SourceMessageId`, `TenantId`). A case-insensitive default would make the unique source key and the filters behave differently from PostgreSQL and MongoDB.

```csharp
using Encina.EntityFrameworkCore.DeadLetter;

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // SQL Server
    modelBuilder.ApplyConfiguration(
        new DeadLetterMessageConfiguration(DeadLetterMessageConfiguration.SqlServerBinaryCollation));

    // MySQL
    // modelBuilder.ApplyConfiguration(
    //     new DeadLetterMessageConfiguration(DeadLetterMessageConfiguration.MySqlBinaryCollation));

    // PostgreSQL: a case-sensitive comparison is the default, so pass null explicitly
    // modelBuilder.ApplyConfiguration(new DeadLetterMessageConfiguration(null));
}
```

`SqlServerBinaryCollation` is `Latin1_General_100_BIN2` and `MySqlBinaryCollation` is `utf8mb4_bin`; the 029 scripts use the same collations.

### MongoDB: collection and unique index

The collection name is `EncinaMongoDbOptions.Collections.DeadLetterMessages` (default `dead_letter_messages`). The index creator builds six indexes, among them the unique `UX_DeadLetterMessages_Source` on `SourcePattern` and `SourceMessageId` that makes capture idempotent. There is no TTL index: expired documents are deleted by the same cleanup loop as on the other providers, so `EnableAutomaticCleanup` and the metrics stay accurate.

## 3. Capture a failed message

The built-in sources capture on their own (see "What each source captures" below). To capture from your own source, resolve `DeadLetterOrchestrator` from a scope and pass the failed request with a `DeadLetterContext`. `SourceMessageId` is the idempotency key. Pass it whenever the failed item has a stable id: a retry of the same item then returns the existing dead letter. If you omit it, `DeadLetterOrchestrator` uses the new dead letter's id, so every capture is unique and nothing is deduplicated. Every store (and the fake store) throws `ArgumentException` for an empty key. It must be unique per `SourcePattern` across tenants, because the unique key has no tenant: if two tenants dead-letter the same source id, the second capture returns the first tenant's message. Use a globally unique id such as a GUID or an inbox message id, as the built-in sources do. The inbox one is the composed inbox key (`InboxMessageKey`, a hash of the tenant, the request type, the client key and, for a user identity, the user id), so it is tenant-scoped as well as unique.

```csharp
using Encina.Messaging.DeadLetter;

// orchestrator is a DeadLetterOrchestrator resolved from the current scope
var result = await orchestrator.AddAsync(
    request,
    new DeadLetterContext(
        Error: error,
        Exception: exception,
        SourcePattern: DeadLetterSourcePatterns.Outbox,
        TotalRetryAttempts: 5,
        FirstFailedAtUtc: firstFailedAtUtc,
        CorrelationId: correlationId,
        SourceMessageId: outboxMessage.Id.ToString("D")),
    cancellationToken);
```

The result is `Either<EncinaError, IDeadLetterMessage>`. A repeated capture of the same `(SourcePattern, SourceMessageId)` returns the existing dead letter and does not invoke `DeadLetterOptions.OnDeadLetter`. The tenant is stamped from `IRequestContext.TenantId`, or from `DeadLetterContext.TenantId` when you set it. The record keeps the error code and the exception type, never the error or exception message.

On EF Core the store shares the scoped `DbContext`, so `SaveChangesAsync` also saves anything else tracked in it. When you capture in a failure path, use a new scope.

## 4. List, replay and delete

Use `IDeadLetterManager`:

```csharp
using Encina.Messaging.DeadLetter;

// manager is an IDeadLetterManager resolved from the current scope
// Oldest pending messages from the outbox
var pending = await manager.GetMessagesAsync(
    DeadLetterFilter.FromSource(DeadLetterSourcePatterns.Outbox), skip: 0, take: 50);

// Replay one message, then everything that matches a filter (at most 100 by default)
var one = await manager.ReplayAsync(messageId);
var batch = await manager.ReplayAllAsync(DeadLetterFilter.FromSource(DeadLetterSourcePatterns.Outbox));

// Counts, statistics and cleanup
var count = await manager.GetCountAsync(DeadLetterFilter.All);
var stats = await manager.GetStatisticsAsync();
var removed = await manager.CleanupExpiredAsync();

// Delete one message or every message that matches (DeadLetterFilter.All deletes the whole queue)
await manager.DeleteAsync(messageId);
await manager.DeleteAllAsync(new DeadLetterFilter { ErrorCode = "orders.invalid" });
```

All methods return `Either<EncinaError, T>`. A replay:

1. rejects a message that is already replayed (`dlq.already_replayed`) or expired (`dlq.expired`);
2. claims the message before dispatching (`ReplayClaimedAtUtc`). If another replay holds a claim younger than `DeadLetterOptions.ReplayClaimTimeout` (default 5 minutes), you get a failed `ReplayResult` with `dlq.replay_in_progress`. A claim older than the timeout is treated as abandoned by a crashed host and can be taken over;
3. sends the stored request through `IEncina`, and records an outcome code in `ReplayResult` (the code, never error text) and `ReplayedAtUtc`. After that the message cannot be replayed again.

## Provider coverage

All 10 providers of the database matrix are covered ([AGENTS.md section 5](https://github.com/dlrivada/Encina/blob/main/AGENTS.md)); Oracle and SQLite are outside the matrix (ADR-009, ADR-024).

| Provider | Registration | Store | Schema | Filter-key comparison |
| --- | --- | --- | --- | --- |
| ADO.NET SQL Server | `AddEncinaADO` | `DeadLetterStoreADO` | `029` script | binary (`Latin1_General_100_BIN2`) |
| ADO.NET PostgreSQL | `AddEncinaADO` | `DeadLetterStoreADO` | `029` script | case-sensitive by default |
| ADO.NET MySQL | `AddEncinaADO` | `DeadLetterStoreADO` | `029` script | binary (`utf8mb4_bin`) |
| Dapper SQL Server | `AddEncinaDapper` | `DeadLetterStoreDapper` | `029` script | binary (`Latin1_General_100_BIN2`) |
| Dapper PostgreSQL | `AddEncinaDapper` | `DeadLetterStoreDapper` | `029` script | case-sensitive by default |
| Dapper MySQL | `AddEncinaDapper` | `DeadLetterStoreDapper` | `029` script | binary (`utf8mb4_bin`) |
| EF Core SQL Server | `AddEncinaEntityFrameworkCore<TDbContext>` | `DeadLetterStoreEF` | `DeadLetterMessageConfiguration(SqlServerBinaryCollation)` | binary |
| EF Core PostgreSQL | `AddEncinaEntityFrameworkCore<TDbContext>` | `DeadLetterStoreEF` | `DeadLetterMessageConfiguration(null)` | case-sensitive by default |
| EF Core MySQL | `AddEncinaEntityFrameworkCore<TDbContext>` | `DeadLetterStoreEF` | `DeadLetterMessageConfiguration(MySqlBinaryCollation)` | binary |
| MongoDB | `AddEncinaMongoDB` | `DeadLetterStoreMongoDB` | indexes created at startup | case-sensitive |

## Behavior to know

- **Order.** `GetMessagesAsync` returns the oldest first (`DeadLetteredAtUtc`, then `Id`); `newestFirst: true` reverses it on the store. The `DeadLetteredAtUtc` order is the contract. The `Id` tie-break is stable within one provider only, because providers compare GUIDs in different byte orders.
- **Tenants.** A store returns every tenant unless `DeadLetterFilter.TenantId` names one. `IDeadLetterManager` reads, replays and deletes default to the ambient `IRequestContext.TenantId` when there is one; an explicit `TenantId` on the filter wins over the ambient tenant, and `AllTenants = true` opts out for operator tooling. The cleanup processor and the health check work across the whole deployment. See "Multi-tenancy fails closed" below for what happens when no tenant is resolved.
- **Expiry.** A message is expired when `ExpiresAtUtc <= now`, with "now" taken from `TimeProvider`. The store contract tests this boundary under a non-UTC PostgreSQL session time zone as well.
- **Duplicates.** A repeated capture of the same `(SourcePattern, SourceMessageId)` is not an error. The PostgreSQL ADO.NET and Dapper stores insert with `ON CONFLICT ("SourcePattern", "SourceMessageId") DO NOTHING`, so no server error is raised and the capture is safe inside an open transaction. On MongoDB without the unique index and on an EF Core lost race, a duplicate is not yet reported as `Right(false)`; this is tracked in [#2079](https://github.com/dlrivada/Encina/issues/2079).
- **Errors.** Every store failure comes back as a `Left`; nothing is reported as "not found" or "not deleted" to hide it. `DeadLetterHealthCheck` reports Unhealthy when the store fails.
- **Limits.** `take` is at most `DeadLetterStoreLimits.MaxPageSize`; the other lengths in `DeadLetterStoreLimits` are checked before any I/O.

### What each source captures

The registration also adds `DeadLetterSourceCapture`, which the built-in sources use. Each source has a flag on `DeadLetterOptions`, `true` by default; a flag set to `false` captures nothing from that source. The decisions behind this wiring are in [ADR-046](../architecture/adr/046-persistent-dead-letter-queue.md), "Decisions added with the source capture".

| Flag | Captures when | `SourceMessageId` | `RequestType` and `RequestContent` | A failed capture |
| --- | --- | --- | --- | --- |
| `IntegrateWithRecoverability` | A permanent failure in `RecoverabilityPipelineBehavior` (a permanent error, or immediate retries exhausted with no delayed retry scheduled), or the end of a delayed-retry chain in `DelayedRetryProcessor`. A cancelled request is not captured. | `FailedMessage.Id`, the retry chain id, so one dead letter per chain | The failed request. A delayed-retry row that cannot be re-dispatched keeps its stored type name and content | In `RecoverabilityPipelineBehavior`: logged (EventId 11746 or 11747, or 11748 for a rejection); the request already returns its failure. In `DelayedRetryProcessor`: the capture runs before the row is failed, so a retryable failure is logged and the row stays pending for a later cycle (the request is dispatched again); `OnPermanentFailure` runs only after a successful capture or a rejected one (a rejection fails the row, see the bullets below) |
| `IntegrateWithOutbox` | The failed delivery that brings the message to `OutboxOptions.MaxRetries` | The outbox message id | The stored notification type and content, kept as is | Captured before the exhausted state is recorded, so after a retryable failure the message stays un-exhausted (a rejection does not, see the bullets below), is logged (EventId 11711, operation `DeadLetterCapture`) and is delivered again later. A requeued message that is exhausted again keeps one dead letter |
| `IntegrateWithInbox` | The attempt that uses up `InboxOptions.MaxRetries`. Only a thrown exception is an attempt: a handler `Left` is a cached business result and never retries | The composed inbox key (`InboxMessageKey`): 64 lower-case hexadecimal characters, not the client's key (lookup: see the inbox bullet below) | The request object (`InboxOrchestrator.ProcessAsync` takes it as its first parameter); the tenant comes from the inbox metadata | A retryable failure is returned as the attempt's `Left`; a rejected capture (`dlq.capture_rejected`) is not, and the inbox answers as without a dead letter queue. A redelivery refused with `inbox.max_retries_exceeded` captures again idempotently, which repairs a failed capture |
| `IntegrateWithScheduling` | The failure that the scheduling retry policy dead-letters | The scheduled message id | The stored request type and content | Captured before the state is recorded, so after a retryable failure the message stays due for a later cycle (a rejection records the dead-lettered state, see the bullets below) |
| `IntegrateWithSagas` | `SagaOrchestrator.FailAsync` ends the saga `Failed` (in `SagaRunner`: a failed compensation, a cancelled run or an unexpected exception). A `Compensated` saga is not captured | The saga id | The saga type name and the saga data | Returned by `FailAsync` after `Failed` was stored. `SagaRunner` returns that `Left` on all three triggers instead of the original error |
| `IntegrateWithSagas` (not found) | A handler of `IHandleSagaNotFound<TMessage>` calls `SagaNotFoundContext.MoveToDeadLetterAsync` | `SagaNotFoundContext.SourceMessageId`, the identity the caller supplies (see below) | The message itself, serialized through `IMessageSerializer`, under source pattern `Saga`. The record stores the error code `saga.not_found`; the reason text stays in memory (`DeadLetterReason`) | Returned to the handler as a `Left`; only a `Right` marks the message as moved (`WasMovedToDeadLetter`) |

- While the dead letter store is failing, or a capture throws (`dlq.capture_failed`, `DeadLetterErrorCodes.CaptureFailed`), an outbox message, a scheduled message or a delayed retry row that reached its terminal failure is not marked terminal, so it is delivered or run again on every processing cycle (its handler runs again) until a capture succeeds. `MaxRetries` does not bound those repeats. Monitor EventIds 11746, 11747 and 11711 and `DeadLetterHealthCheck`. `DeadLetterSourceCapture.IsRetryable` returns `true` for these errors.
- A capture the queue rejects is not retried (`dlq.capture_rejected`, `DeadLetterErrorCodes.CaptureRejected`; `DeadLetterSourceCapture.IsRetryable` returns `false`). It happens when an identity value is over its limit or has leading or trailing white space, when an instant is not UTC, or when the source pattern has no `IntegrateWith*` flag. The outbox records the exhausted state, scheduling the dead-lettered state, and the delayed retry processor fails the row and runs `OnPermanentFailure`; the row stays in its table for inspection and requeue. The rejection is logged (EventId 11748) and counted in `encina.dlq.store_failures_total` with operation `capture`, as is a capture that threw.
- The inbox message id is always 64 hexadecimal characters, so the id itself can no longer be rejected by the dead letter key limit (`DeadLetterStoreLimits.SourceMessageIdMaxLength`). The capture can still be rejected through the tenant id, which the dead letter queue refuses when it has leading or trailing white space or is longer than `DeadLetterStoreLimits.TenantIdMaxLength`. Then the inbox answers as it does without a dead letter queue: `inbox.processing_failed` on the terminal attempt and `inbox.max_retries_exceeded` on redeliveries. The message is never dead-lettered.
- `SagaOrchestrator.FailAsync` returns a rejection after it stored `Failed`; the saga stays `Failed`.
- `CaptureAsync` and `CaptureSerializedAsync` return `dlq.capture_rejected` for a source pattern that has no `IntegrateWith*` flag (for example `Choreography`), so a caller is never told that something was captured when nothing was. A built-in pattern whose flag is `false` returns success and captures nothing.
- Every capture runs in a DI scope of its own, so on EF Core it never saves the source's tracked changes.
- A dead letter from the inbox is found by the composed key, not by the raw client key: a replay or a lookup by the client key must compose the key with `InboxMessageKey.Create`, using the same tenant (`InboxMessageKey.DefaultTenant` when multi-tenancy is off and the request has none), request type and, for a user identity, user id. See [The stored key](../messaging/inbox.md#the-stored-key).
- An outbox dead letter is replayed by publishing the notification again. The dead letter of a failed saga (keyed by the saga id) holds saga data, which is not a request, so its replay is normally recorded as failed (`dlq.deserialization_failed`) unless the stored saga type name resolves to a request or notification type; the record is kept for inspection. A saga-not-found dead letter holds the message itself and is replayed directly, see "Saga not found" below.
- Outbox, scheduled and delayed-retry rows carry no tenant yet (#737, #739). Their dead letters take the ambient tenant of the running cycle, which is none for the hosted processors; under `AddEncinaTenancy` such a dead letter is seen only by an operator using `DeadLetterFilter.AllTenants`. Do not drive those cycles from a tenant-scoped request. The inbox takes the tenant from its metadata, and a saga's context sets none, so a saga dead letter also takes the ambient tenant.
- **Saga not found.** `ISagaNotFoundDispatcher.DispatchAsync` connects `SagaNotFoundContext.MoveToDeadLetterAsync` to the capture while `IntegrateWithSagas` is on. The caller supplies the message's identity, because a saga that was not found has no state to take one from ([ADR-046](../architecture/adr/046-persistent-dead-letter-queue.md), decision 15). `MoveToDeadLetterAsync` returns `Either<EncinaError, Unit>`:

    | Result | When |
    | --- | --- |
    | `Right` | The message was stored, or was already stored for the same `SourceMessageId`. Only this marks the message as moved |
    | `Left` `dlq.not_configured` (`DeadLetterErrorCodes.NotConfigured`) | The dead letter queue is not registered, or `IntegrateWithSagas` is off |
    | `Left` `dlq.source_message_id_required` (`DeadLetterErrorCodes.SourceMessageIdRequired`) | The context was created without a `sourceMessageId`. Encina never guesses a key |
    | `Left` with the capture's error | Storing failed or was rejected (see the bullets above) |

    The id must be unique among all dead letters of the `Saga` source pattern, which also holds failed sagas keyed by their saga id. Never pass `SagaId` (or the saga's id) as `sourceMessageId`: several messages can miss the same saga, and the id would collide with a failed saga's dead letter. Use an id that is unique across queues and tenants, for example the transport's globally unique message id, not a per-queue offset. A redelivery with the same id keeps one dead letter, and a duplicate id finds the existing dead letter and stores nothing new. The caller creates the context:

    ```csharp
    using Encina.Messaging.Sagas;

    // sagaNotFoundDispatcher is an ISagaNotFoundDispatcher; transportMessageId comes from the transport
    var context = new SagaNotFoundContext(
        sagaId, sagaType, typeof(PaymentCompleted), sourceMessageId: transportMessageId);
    var dispatched = await sagaNotFoundDispatcher.DispatchAsync(message, context, cancellationToken);
    // Acknowledge the transport message only when dispatched is Right.
    ```

    and the handler moves the message:

    ```csharp
    using Encina.Messaging.Sagas;

    public sealed class PaymentCompletedNotFoundHandler : IHandleSagaNotFound<PaymentCompleted>
    {
        public async Task HandleAsync(
            PaymentCompleted message, SagaNotFoundContext context, CancellationToken cancellationToken)
        {
            // A Left is not swallowed here: the dispatcher returns it to the caller.
            await context.MoveToDeadLetterAsync("Saga correlation failed", cancellationToken);
        }
    }
    ```

    `DispatchAsync` returns `Right` when the handler completed or no handler is registered. When the handler's last `MoveToDeadLetterAsync` call returned a `Left` and the handler then neither moved the message (a later call that succeeded) nor called `Ignore()`, `DispatchAsync` returns that `Left`, so the caller must not acknowledge the message: it is in no dead letter queue. A handler that wants to drop the message after a failed move calls `context.Ignore()` deliberately. A handler that throws yields `saga.handler.failed` (`SagaErrorCodes.HandlerFailed`), and a cancelled one `saga.handler.cancelled` (`SagaErrorCodes.HandlerCancelled`).

    A saga-not-found dead letter holds the message itself. `IDeadLetterManager` replays it directly, through `IEncina.Publish` when the message is a notification and through `Send` otherwise; it is not re-correlated to a saga. A message type that is neither a request nor a notification records a failed replay.

### Multi-tenancy fails closed

When `AddEncinaTenancy` is registered (it registers the core `Encina.MultiTenancyMarker`, which the ABAC decision audit reader also uses) and no tenant is resolved, `DeadLetterManager` denies the operation instead of working across the whole queue. An empty `TenantId` counts as no tenant.

| Operation | With tenancy in use and no tenant resolved |
| --- | --- |
| `GetMessagesAsync`, `GetCountAsync`, `ReplayAllAsync`, `DeleteAllAsync` | Denied, unless the filter sets `AllTenants = true` or names a `TenantId` |
| `ReplayAsync`, `GetMessageAsync`, `DeleteAsync` (by message id), `GetStatisticsAsync` | Denied: there is no filter to opt out with |
| `CleanupExpiredAsync` | Not gated: it is retention maintenance across the deployment |

A denial returns the error code `encina.authorization.dlq_tenant_required` (`DeadLetterErrorCodes.TenantRequired`). It is an `encina.authorization.*` code, which `Encina.AspNetCore` maps to HTTP 403. Whether the by-id operations and the statistics should get an opt-out is an open question tracked in [#2080](https://github.com/dlrivada/Encina/issues/2080).

Every use of `AllTenants` while tenancy is in use is logged as a warning (EventId 11743), and every denial is logged (EventId 11744); neither records the tenant id (11743 carries the operation; 11744 carries the operation and the error code). Without `AddEncinaTenancy` nothing changes: no ambient tenant means the whole queue.

### Input rules

The orchestrator and the manager enforce these before any store call, so all 10 providers behave the same. A violation throws `ArgumentException`.

- Instants must have `DateTimeKind.Utc`: `DeadLetterContext.FirstFailedAtUtc`, `FailedMessage.FirstAttemptAtUtc` and the filter instants `DeadLetteredAfterUtc`, `DeadLetteredBeforeUtc` and `ExpiresAtOrBeforeUtc`. `Local` and `Unspecified` are rejected, not converted: an `Unspecified` value has no defined instant, so converting it would guess the server's time zone.
- `SourceMessageId`, `SourcePattern`, `RequestType` and `TenantId` (in the context, in the filter, and the ambient tenant id) must not start or end with white space. SQL Server and MySQL ignore trailing spaces when they compare strings; PostgreSQL and MongoDB do not.
- Every store returns instants with `DateTimeKind.Utc` (the EF Core mapping has a UTC value converter).

### Replay of a batch

`ReplayAllAsync` handles failures by kind:

| Situation | Result |
| --- | --- |
| A store returns a `Left` for one message | The whole operation fails with that error. Messages already replayed stay recorded; the abort is logged (EventId 11745) |
| The store throws | The exception propagates |
| Already replayed, expired, payload cannot be deserialized, handler failure, claim held by another replay | A failed `ReplayResult` for that message; the batch continues |
| The handler throws `OperationCanceledException` | A failed replay of that message |
| The caller's `CancellationToken` is cancelled (also between messages) | The cancellation propagates |

## Testing

`AddFakeDeadLetterStore` (`Encina.Testing.Fakes`) uses the `TimeProvider` registered in the container, so a `FakeTimeProvider` drives claim expiry and retention; without one it uses `TimeProvider.System`. The SQL Server `029` schema script is covered by an integration test, like the PostgreSQL and MySQL ones.

## Telemetry

With `Encina.OpenTelemetry` registered, the store is decorated with spans from the activity source `Encina.Messaging.DeadLetter` (`encina.dlq.add`, `encina.dlq.query`, `encina.dlq.count`, `encina.dlq.replay_claim` and the delete operations). `Encina.Messaging` itself emits, on the `Encina` meter, the counters `encina.dlq.messages_added_total`, `encina.dlq.duplicates_ignored_total`, `encina.dlq.messages_replayed_total`, `encina.dlq.messages_deleted_total` and `encina.dlq.store_failures_total`. Their dimensions are the source pattern, an outcome, a reason, an operation name and an error code. Telemetry never carries the tenant id, the request payload or the text of an error or exception, and logs record only error codes and exception types.

## See also

- [ADR-046: Persistent dead letter queue](../architecture/adr/046-persistent-dead-letter-queue.md) (why the contract looks like this)
- [ADR-029: Recoverability error classification](../architecture/adr/029-recoverability-error-classification.md) (which failures reach the queue)
- The README of your provider package, for the short version of steps 1 and 2: [Encina.Messaging](https://github.com/dlrivada/Encina/blob/main/src/Encina.Messaging/README.md), [Encina.EntityFrameworkCore](https://github.com/dlrivada/Encina/blob/main/src/Encina.EntityFrameworkCore/README.md), [Encina.MongoDB](https://github.com/dlrivada/Encina/blob/main/src/Encina.MongoDB/README.md)
