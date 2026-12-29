---
title: "Inbox Pattern"
layout: default
parent: "Messaging"
---

# Inbox Pattern

This page is for developers who receive messages that can arrive more than once (webhooks, queue consumers) and want to understand how Encina makes their processing idempotent, how retries are counted and what the options and error codes mean. The inbox is part of `Encina.Messaging` and is pre-1.0.

## What the inbox does

A message broker or a webhook sender delivers at least once, so the same message can reach a handler twice. The inbox records each message by its `MessageId` in a store. The `MessageId` is not the client's idempotency key itself but a key composed from it (see [The stored key](#the-stored-key)). The first delivery runs the handler and caches its result; later deliveries with the same composed key get the cached result without running the handler again.

The inbox is opt-in, like every messaging pattern in Encina:

```csharp
services.AddEncinaEntityFrameworkCore<AppDbContext>(config =>
{
    config.UseInbox = true;
    config.InboxOptions.MaxRetries = 3;
});
```

`UseInbox` and `InboxOptions` belong to `MessagingConfiguration`, which the ADO.NET, Dapper and EF Core registration methods pass to your callback (the example uses the EF Core one). The MongoDB provider declares the same two members on `EncinaMongoDbOptions`. `InboxOptions` is a read-only property; you set its members, you do not replace it.

A request enters the inbox when its type implements the marker interface `IIdempotentRequest` and the `IRequestContext` carries an `IdempotencyKey`; that key is the client key from which the `MessageId` is composed. `InboxPipelineBehavior<TRequest, TResponse>` does the work: a request without the marker skips the inbox, a marked request with no `IdempotencyKey` fails with `inbox.missing_message_id`, and a marked request sent from inside another dispatch without a key of its own runs without an inbox entry, covered by the entry point's one.

## The stored key

The `MessageId` stored in `IInboxStore` is the composed key built by `InboxMessageKey.Create`: the SHA-256 hash of the tenant, the runtime request type, the client idempotency key and, for a user identity only, the user id, written as 64 lower-case hexadecimal characters. The hash has a fixed width, cannot be parsed back and never exposes the tenant or the user id, which are personal data.

- **Tenant.** A tenant on the request always wins. With no tenant on the request and multi-tenancy off, the fixed tenant `InboxMessageKey.DefaultTenant` (`default`) is used. With multi-tenancy on (`AddEncinaTenancy` ran) and no tenant, the request is refused with `inbox.tenant_required`.
- **User.** Only a user identity adds its user id, so service and anonymous callers share a key per tenant, request type and client key. A service identity's subject is deliberately not part of the key. Within one tenant, two services that send the same client key for the same request type therefore receive the same cached response, so such callers must use client keys that are unique across them. A user identity without a user id, or an anonymous identity that carries one, is refused (see [InboxErrorCodes](#inboxerrorcodes)).
- **Length.** A client key arriving as the HTTP idempotency header is bounded earlier, by `InboundRequestNormalizer.IdempotencyKey` (`InboundRequestInfo.MaxIdempotencyKeyLength`, 255 characters): a header key longer than 255 characters, or with control characters, is dropped, so the request has no key and the client receives `inbox.missing_message_id`. `inbox.message_id_too_long` appears only when a key longer than 255 characters reaches the inbox another way, through `WithIdempotencyKey` on the request context, and the pipeline behavior refuses it through `InboxOrchestrator.ValidateMessageId` (see [InboxErrorCodes](#inboxerrorcodes)).
- **Lookup.** A reader who looks a message up in the store must compose the key the same way, with `InboxMessageKey.Create` and the same tenant, the same client key, the runtime `Type` of the request object (not the stored request type string) and, for a user identity, the same user id; the client key alone finds nothing.

## How a delivery is processed

The pipeline behavior calls `InboxOrchestrator.ProcessAsync`, which takes the request, the client key, the request type, a correlation id, optional `InboxMetadata`, a callback that runs your handler and a `CancellationToken`. It asks `IInboxStore` for the message and then follows one of three paths.

```mermaid
flowchart TD
    A[Delivery with client key] --> K{Compose the MessageId}
    K -- tenant, user or identity refused --> Z[Return inbox.tenant_required, inbox.user_required or inbox.identity_invalid]
    K -- composed --> B{GetMessageAsync}
    B -- Left --> L[Return the store Left]
    B -- Right None --> C[AddAsync new entry]
    C -- Left --> L
    C --> H[Run handler]
    B -- Right Some --> D{Processed with cached response?}
    D -- yes --> R[Return cached response, handler not run]
    D -- no --> E{RetryCount >= MaxRetries?}
    E -- yes --> X[Return inbox.max_retries_exceeded, handler not run]
    E -- no --> H
    H -- returns Right --> P[MarkAsProcessedAsync caches the result]
    H -- returns Left --> Q[CacheHandlerErrorAsync caches the error code]
    H -- throws --> F[MarkAsFailedAsync, RetryCount + 1]
    F --> Y[Return inbox.processing_failed]
    P -- Left --> L
    Q -- Left --> L
    F -- Left --> L
```

## How MaxRetries counts attempts

`InboxOptions.MaxRetries` is the maximum number of handler attempts. For sequential deliveries of a message the handler runs at most `MaxRetries` times; with the default of 3 it runs three times. Two limits apply. The inbox does not serialize concurrent redeliveries of the same message, so two concurrent deliveries can both read the same `RetryCount` and both run the handler. And an attempt that crashes the process before `MarkAsFailedAsync` completes is not counted.

Each attempt that throws is recorded by `IInboxStore.MarkAsFailedAsync`. That method is the single place where the message's `RetryCount` grows, by exactly one per failed attempt. When `RetryCount` reaches `MaxRetries`, the next delivery is rejected with `inbox.max_retries_exceeded` and the handler does not run.

With the dead letter queue on and `DeadLetterOptions.IntegrateWithInbox` set, the attempt that brings `RetryCount` to `MaxRetries` stores the request in the dead letter queue (see [Dead letter queue](../features/dead-letter-queue.md#what-each-source-captures)); a retryable capture failure is returned instead of `inbox.processing_failed`, while a rejected capture is not (see the dead letter page).

Timeline for `MaxRetries = 3` when the handler throws every time:

| Delivery | `RetryCount` before | Handler runs | Result | `RetryCount` after |
|---|---|---|---|---|
| 1 | no entry | yes (attempt 1) | `inbox.processing_failed` | 1 |
| 2 | 1 | yes (attempt 2) | `inbox.processing_failed` | 2 |
| 3 | 2 | yes (attempt 3) | `inbox.processing_failed` | 3 |
| 4 | 3 | no | `inbox.max_retries_exceeded` | 3 |

## Business failures are not failed attempts

Encina uses Railway Oriented Programming: operations return `Either<EncinaError, T>` and a business failure is a `Left`, not an exception ([ADR-001](../architecture/adr/001-railway-oriented-programming.md), [ADR-006](../architecture/adr/006-pure-rop-exception-handling.md)).

- A handler that **returns a `Left`** has finished its work with a business outcome. The inbox caches it as the processed response and does not run the handler again on redelivery. It does not consume attempts. Only the error code is cached, never the error message, because the message can carry personal data. On redelivery the caller receives a `Left` with the code `inbox.cached_error`, whose message is the original error code and whose category is the original one, so the replay keeps the HTTP status of the first delivery ([ADR-062](../architecture/adr/062-error-category-contract.md)). The category is stored as its stable numeric value in the `errorCategory` field of the JSON envelope inside the opaque cached response, so no provider schema changes. A row without the field (written before it existed) or with a value that is not a defined `ErrorCategory` replays as `Internal`. A cached `Right` whose value equals `default(T)` (for example `0`, `false` or `Unit`) is still a success: on redelivery it is returned as that `Right`, not as `inbox.cached_error`.
- A handler that **throws** has failed. The attempt is recorded and counts towards `MaxRetries`. The returned error has the code `inbox.processing_failed`, and only the exception type is stored.
- A **cancellation requested by the caller's `CancellationToken`** is not a failed attempt: the `OperationCanceledException` is rethrown, nothing is recorded and `RetryCount` does not change. An `OperationCanceledException` that the caller's token did not cause (for example an internal timeout) is treated like any other exception and counts as a failed attempt.

## Store errors

Every call the orchestrator makes to `IInboxStore` (`GetMessageAsync`, `AddAsync`, `MarkAsProcessedAsync`, `CacheHandlerErrorAsync`, `MarkAsFailedAsync`) returns an `Either`. A `Left` from any of them fails the operation and is returned to the caller as that same `Left`. The orchestrator never reports success when the store failed.

## Providers

The inbox behaves the same on all 10 database providers, because they share the `IInboxStore` contract and `InboxOptions` from `Encina.Messaging` and differ only in implementation:

| Family | Providers |
|---|---|
| ADO.NET | SqlServer, PostgreSQL, MySQL |
| Dapper | SqlServer, PostgreSQL, MySQL |
| EF Core | SqlServer, PostgreSQL, MySQL |
| MongoDB | MongoDB |

Switching provider means changing the DI registration; the inbox options (`InboxOptions`) stay the same.

The EF Core MySQL variant has its integration tests skipped until Pomelo supports EF Core 10 (issue [#2086](https://github.com/dlrivada/Encina/issues/2086)), so it is verified only by the shared EF Core store code and the other EF Core providers.

## The inbox and the business transaction

A request can run inside a business transaction (the Transaction pattern: `TransactionPipelineBehavior`, registered before the inbox behavior in `AddMessagingServices`, `AddMessagingServicesCore` and the EF Core registration), which rolls back on a `Left` or an exception. `IInboxStore` therefore splits its writes in two kinds, so that the processed mark follows the business effect while the failure records survive the rollback ([ADR-048](../architecture/adr/048-inbox-record-vs-business-transaction.md)):

| Kind | `IInboxStore` methods | Behavior |
|---|---|---|
| Enlisted | `MarkAsProcessedAsync`, `GetMessageAsync`, `GetExpiredMessagesAsync`, `RemoveExpiredMessagesAsync` | Join the active business transaction. |
| Independent | `AddAsync`, `MarkAsFailedAsync`, `CacheHandlerErrorAsync` | Commit on their own, outside the business transaction. |

`InboxOrchestrator` sends a handler `Right` to `MarkAsProcessedAsync`, a handler `Left` to `CacheHandlerErrorAsync` and a thrown exception to `MarkAsFailedAsync`. If the business commit fails after a successful handler, the processed mark rolls back with it: the message stays unprocessed and the redelivery runs the handler again. The entry and the failure records are never lost.

The processed mark is atomic with the business effect only when the request runs inside the Transaction pattern, and which requests are wrapped depends on the provider:

| Family | Requests wrapped in a business transaction |
|---|---|
| EF Core | Only requests that implement `ITransactionalCommand` or carry `[Transaction]` (`RequiresTransaction` in `Encina.EntityFrameworkCore.TransactionPipelineBehavior`). |
| ADO.NET, Dapper | Every request, when `UseTransactions` is on (`Encina.Messaging.TransactionPipelineBehavior`). |
| MongoDB | None; the pipeline has no transaction. |

For an unwrapped request, `MarkAsProcessedAsync` is an immediate write, separate from the handler's own writes. A crash between the handler's writes and the processed mark leaves the business effect committed and the message unprocessed, so the redelivery runs the handler again.

| Family | Mechanism |
|---|---|
| ADO.NET, Dapper | The store reads the open transaction from `IDbTransactionAccessor` through `DbLease`. Enlisted writes use it; independent writes use the shared connection when no transaction is open and otherwise an opened clone of the connection. A connection that decorates another one implements `IWrappedDbConnection` and exposes it as `InnerConnection` (the module-isolation `SchemaValidatingConnection` does); `DbLease` follows the chain to find the business transaction and clones the innermost connection. The innermost connection must implement `ICloneable` (`SqlConnection`, `NpgsqlConnection` and `MySqlConnection` do) and every decorator must implement `IWrappedDbConnection`; otherwise the independent write fails with a `Left` (fail closed). The clone is made with `ICloneable.Clone`: `SqlConnection.Clone` keeps the connection string, `AccessToken` and `Credential` (pinned by `DbLeaseCloneCredentialsTests`), and the `NpgsqlConnection` and `MySqlConnection` clones keep their connection settings (no test pins these two). A real-database scenario runs this path through the module-isolation decorator (`SchemaValidatingConnection`) on ADO.NET and Dapper for SQL Server and PostgreSQL. |
| EF Core | Independent writes run on an isolated `DbContext` built from the injected context's options, with its own connection. `MarkAsProcessedAsync` runs on the injected context and joins its current transaction. Relational providers use `ExecuteUpdate`, so `RetryCount + 1` is atomic. |
| MongoDB | The pipeline has no business transaction, so every write is immediate. |

EF Core requirements:

- The `DbContext` type has a public constructor taking `DbContextOptions<TContext>`; `InboxStoreEF.ValidateContextType` checks it at registration.
- The `DbContext` is configured with a connection string, not a shared `DbConnection` instance; otherwise the first inbox write fails with a `Left`.

Limits:

- While a business transaction is open, each independent write uses a second pooled connection, so size the connection pool for it.
- Under a repeatable-read or serializable `[Transaction]`, the lock taken by the lookup on the business connection can block an independent write until the command timeout.
- The ADO.NET and Dapper `UnitOfWork` (an explicit `IUnitOfWork` transaction) is not visible to the inbox.
- A request outside the Transaction pattern (an EF Core request with neither `ITransactionalCommand` nor `[Transaction]`, or any MongoDB request) has no atomic processed mark: a crash between the handler's writes and `MarkAsProcessedAsync` re-runs the handler.
- Concurrent redeliveries of one message are not serialized; `MaxRetries` holds for sequential deliveries.

## Reference

### InboxOptions

| Option | Type | Default | Effect |
|---|---|---|---|
| `MaxRetries` | `int` | 3 | Maximum handler attempts for one message. |
| `MessageRetentionPeriod` | `TimeSpan` | 30 days | How long a message stays in the inbox so that delayed duplicates are still recognised. Set it longer than your longest expected duplicate delay. |
| `EnableAutomaticPurge` | `bool` | `true` | Whether the purge service deletes processed, expired messages. With `false` the service is not registered. |
| `PurgeInterval` | `TimeSpan` | 24 hours | Pause between two purge cycles. Greater than zero and at most `uint.MaxValue - 1` milliseconds (about 49.7 days, the `Task.Delay` limit). |
| `PurgeBatchSize` | `int` | 100 | Maximum number of messages one purge batch removes. 1 or more, no upper limit (the stores split a batch that exceeds a database limit). |

`MessageRetentionPeriod` must be greater than zero. Setting `MessageRetentionPeriod`, `PurgeInterval` or `PurgeBatchSize` outside its valid range throws `ArgumentOutOfRangeException` at configuration time.

### Purge of processed messages

When `UseInbox` and `EnableAutomaticPurge` are on, the internal hosted service `MessagePurgeService` deletes processed inbox rows whose `ExpiresAtUtc` has passed, on all 10 database providers. An unprocessed or dead-lettered row is never deleted, whatever its age.

```csharp
services.AddEncinaEntityFrameworkCore<AppDbContext>(config =>
{
    config.UseInbox = true;
    config.InboxOptions.MessageRetentionPeriod = TimeSpan.FromDays(14);
    config.InboxOptions.PurgeInterval = TimeSpan.FromHours(6);
    config.InboxOptions.PurgeBatchSize = 500;
});
```

| Aspect | Behavior |
|---|---|
| Schedule | One cycle after a random start-up pause (1 ms to 30 s), then one every `PurgeInterval`. |
| Cycle | Deletes in batches of `PurgeBatchSize` until a batch comes back shorter than the batch size. A cycle where the store returns only ids it already tried ends with a warning (EventId 10912, no progress). |
| Hosts | No distributed lock: the deletes are bounded and idempotent, so several hosts may run the service. It does not depend on any processor being enabled. |
| Failure | A store `Left` or an exception fails that cycle only. It is logged by error code (10910) or exception type (10911), never by message text, counted in `encina.messaging.purge.cycle_failures_total`, and the next cycle still runs. |
| Log events | 10907 loop started, 10908 nothing to purge, 10909 messages purged, 10910 cycle failed (error code), 10911 cycle threw (exception type), 10912 no progress. Range `EventIdRanges.MessagingInbox` (10900-10999). |
| Metrics | `encina.messaging.purge.messages_deleted_total` (dimension `pattern`) and `encina.messaging.purge.cycle_failures_total` (dimensions `pattern`, `error_code`) on the `Encina` meter. |

MongoDB creates an ordinary index `IX_Inbox_Expires` on `ExpiresAtUtc` and no TTL index, so the purge service is the only thing that deletes expired inbox documents. A database created by an earlier build still has the old TTL index `IX_Inbox_Expires_TTL` on the same key: MongoDB rejects the new index (`IndexOptionsConflict`), the host fails to start with `UseInbox = true` until the old index is dropped by hand, and until then it keeps deleting rows, unprocessed ones included; see the [MongoDB package README](https://github.com/dlrivada/Encina/blob/main/src/Encina.MongoDB/README.md#inbox-indexes-and-purge).

### InboxErrorCodes

| Code | Constant | Meaning |
|---|---|---|
| `inbox.missing_message_id` | `MissingMessageId` | An `IIdempotentRequest` arrived with no `IdempotencyKey` in its `IRequestContext`, including one whose HTTP header key was dropped for being longer than 255 characters or containing control characters. |
| `inbox.message_id_too_long` | `MessageIdTooLong` | The pipeline behavior received a key longer than 255 characters that the context carries, for example through `WithIdempotencyKey`. A key longer than 255 characters (or with control characters) in the HTTP idempotency header never reaches the inbox: the request has no key and fails with `inbox.missing_message_id`. Category `InvalidRequest`. |
| `inbox.max_retries_exceeded` | `MaxRetriesExceeded` | `RetryCount` reached `MaxRetries`; the handler was not run. |
| `inbox.deserialization_failed` | `DeserializationFailed` | The cached response could not be deserialized. |
| `inbox.cached_error` | `CachedError` | Redelivery of a message whose cached response was a `Left`. The error keeps its original `ErrorCategory`; `Internal` when the cached row has no valid category ([ADR-062](../architecture/adr/062-error-category-contract.md)). |
| `inbox.tenant_required` | `TenantRequired` | Multi-tenancy is on and the request has no tenant. Category `InvalidRequest`. |
| `inbox.user_required` | `UserRequired` | The identity is a user but carries no user id. Category `InvalidRequest`. |
| `inbox.identity_invalid` | `IdentityInvalid` | The identity contradicts itself: an anonymous identity carries a user id. Category `InvalidRequest`. |
| `inbox.processing_failed` | none (literal in `InboxOrchestrator`) | The handler threw; the attempt was recorded. |

## See also

- [Messaging](index.md) for the other patterns and the persistence providers.
- [Saga Patterns](sagas.md) for distributed transactions with compensation.
