# Implementation Plan: Asynchronous Request-Reply with correlation, reply store and SignalR push

> **Issue**: [#248](https://github.com/dlrivada/Encina/issues/248)
> **Type**: Feature
> **Verified against**: origin/main `dbb991983` (2026-12-03)
> **Complexity**: Very high (7 phases, 25 pull requests: 1, 1b, 2 to 23 and 22b)
> **Estimated Scope**: ~4,000 lines of production code + ~5,000 lines of tests

---

## Summary

The issue asks for the request-reply pattern for operations that take seconds or minutes: send a request, receive a call id, wait or be notified later. State of `origin/main`:

| Item | Today |
|------|-------|
| `IAsyncRequestReply`, `ICorrelatedMessage`, `IAsyncReplyStore` | Do not exist |
| Correlation, reply address, envelopes, transport adapters | Planned by #127 (`#127`), not built |
| Database stores | Ten providers implement outbox, inbox and dead letter; scripts `029_CreateDeadLetterMessagesTable.sql` and later in ADO and Dapper packages |
| Dead letter | `DeadLetterOrchestrator` and `IDeadLetterStore` in `Encina.Messaging/DeadLetter` |
| Redis | `Encina.Caching.Redis` references `Encina.Messaging`; Valkey, KeyDB, Dragonfly and Garnet build on it |
| SignalR | `Encina.SignalR` references `Encina.Messaging`; `SignalRNotificationBroadcaster` broadcasts notifications |

**What this plan does not re-plan** (owned by #127, see its Design Choices): the call id (its choice 7), the headers and envelopes, `IRpcTransport` and its adapters (choices 4 to 6), the destination map (choice 8), the served-request registry and responder host (choices 9, 16 and 17), tenant and identity on the wire (choice 18), reply-address validation (choice 19) and the remote-error shape (choice 15). Those are pending Dilemmas there, and this plan depends on them. #130 and #249 are out of scope.

**What this plan adds**: the `IAsyncRequestReply<TRequest, TResponse>` service, `ICorrelatedMessage`, the reply store (in memory, Redis, ten database providers), the durable reply listener per transport, the wait (polling), notification observers, SignalR push, TTL cleanup and dead-lettering of unclaimed replies.

**Provider category**: Database (10, AGENTS.md section 5) for the reply store, with the in-memory and Redis stores beside it; Transports for the durable reply listener (Design Choice 6).

**Error contract (ADR-062)**: constant messages, no body or credential; no `FailedPrecondition`.

| Code | `ErrorCategory` | Rule | Meaning |
|------|-----------------|------|---------|
| `encina.async_reply.duplicate_request` | `AlreadyExists` | R2 | The tenant already has a record with this request key |
| `encina.async_reply.not_found` | `NotFound` | R1 (an entity addressed by a caller id) | No record for the call id in this tenant (or it expired) |
| `encina.async_reply.unclaimed` | `Timeout` | R7 analog | A reply was never read before its expiry (dead-letter entry) |
| `encina.async_reply.replay_not_supported` | `Conflict` | R2 (invalid transition) | An `AsyncReply` dead-letter entry cannot be replayed (Design Choice 23) |
| `encina.async_reply.timeout` | `Timeout` | R7 analog | No reply within the wait time |
| `encina.async_reply.tenant_required` | `InvalidRequest` | R3 | Tenancy is on and there is no tenant |
| `encina.async_reply.store_failed` | `Internal` | R4 | The store failed |
| `encina.async_reply.transport_unsupported` | `Internal` | R1 | The transport has no durable reply support |

Send and remote failures reuse `encina.rpc.send_failed`, `encina.rpc.serialization_failed`, `encina.rpc.upstream_failed` and `encina.rpc.destination_not_configured` of the #127 plan.

**Estimated size**: 25 pull requests (1, 1b, 2 to 23 and 22b) of at most 15 files and 1,500 lines.

---

## Design Choices

<details>
<summary><strong>1. Relation with #127 (Dilemma D1 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One feature with #127** | One contract | Large single delivery |
| **B) #127 owns the shared mechanism; this plan adds the reply store, wait and notification** | One correlation contract; no duplicated adapters | Starts after the #127 contracts land |
| **C) Independent design** | No dependency | A second correlation scheme and a second set of adapters |

### Chosen Option: **B — build on #127** (recommended, pending the maintainer)

### Rationale

This is the same decision as the #127 plan's choice 1 and must be answered once for both. B wins when the synchronous call is wanted first; A if both ship together; C only if they are expected to diverge, in which case this plan has to plan its own transport layer.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Which reply stores ship (Dilemma D2 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) In memory, Redis and the database (10 providers)** | Meets the issue's acceptance criterion; single-node, cache-based and durable cases | Twelve store implementations |
| **B) Database and in memory** | Less code | Fails "memory, Redis, database" |
| **C) `ICacheProvider` plus in memory** | Eight caching providers | Replies are not durable; the criterion names a database |

### Chosen Option: **A — memory, Redis and database** (recommended, pending the maintainer)

### Rationale

A is the only option that meets the acceptance criterion; B wins if only durable replies matter and the criterion is changed; C wins if replies may be lost. If any database store ships it covers all ten providers (settled by alternative 6 of the issue and AGENTS.md section 5).

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Shape of the store and of the service</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A type-agnostic `IAsyncReplyStore` over records (`AsyncReplyRecord`: call id, request key, tenant, user to notify, status, response type name, body, error code and category, timestamps) with `Either` results; waiting lives in the service** | One polling loop; stores stay simple like the outbox and inbox stores | Differs from the issue's generic `StoreReplyAsync<T>`, `GetReplyAsync<T>` and `WaitForReplyAsync` on the store |
| **B) The issue's generic members on the store** | Matches the sketch | Serialization and polling repeated in 12 stores |

### Chosen Option: **A — record store, generic service** (recommended, pending the maintainer)

### Rationale

A wins with many providers; B wins for a hand-written single store. The issue's usage `_replyStore.StoreReplyAsync(callId, result)` becomes `IAsyncRequestReply.CompleteAsync(callId, Either<EncinaError, TResponse>)`, which serializes and writes the record.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Notification of a reply (Dilemma D3 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Polling and callbacks: `WaitForReplyAsync` polls (and returns at once when the reply arrives on the same instance); `IAsyncReplyObserver` is called when a reply is stored** | SignalR push needs the observer | Two paths to test |
| **B) Polling first, callbacks in a later pull request of this plan** | Smaller start | SignalR waits |

### Chosen Option: **A — polling and observers** (recommended, pending the maintainer)

### Rationale

A wins because the SignalR criterion needs a callback anyway; B wins for a faster first delivery. An observer failure is caught, logged by code and counted: it never fails or loses the stored reply.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. SignalR push (Dilemma D4 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Part of this plan: `AddEncinaAsyncReplySignalR<THub>()` in `Encina.SignalR`** | Meets the acceptance criterion | Edits `Encina.SignalR` |
| **B) Leave it for later delivery** | Smaller | Fails "SignalR integration for push" |

### Chosen Option: **A — in this plan** (recommended, pending the maintainer)

### Rationale

A is the only option that meets the criterion; B wins only if the criterion is dropped. It is the last functional pull request of the plan, so it can be cut by the maintainer without touching the rest.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Durable replies per transport</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Add `IRpcDurableReplyTransport : IRpcTransport` (`ListenForRepliesAsync(destination, onReply, token)`): a shared durable reply destination with competing consumers; transports with no durability fail startup** | A reply survives a restart of the sender | Redis.PubSub is excluded; MQTT and NATS need durability settings |
| **B) Also run over transports with no durability, accepting loss** | Every transport | A reply can vanish and the call waits to its TTL |
| **C) Use #127's per-instance reply channel** | No new interface | The instance that sent may be gone minutes later |

### Chosen Option: **A — durable destination, fail startup where impossible** (recommended, pending the maintainer)

### Rationale

A wins for minute-long operations; B wins if a lost reply is acceptable; C for operations of seconds only. The durable destination (named by Design Choice 24) is always distinct from the per-instance reply destinations of #127, so the two consumers never read each other's replies. Per transport: RabbitMQ a durable queue; NATS a JetStream consumer (`UseJetStream` required); Kafka a separate topic of that name with one shared consumer group (not the shared reply topic of #127); Azure Service Bus and SQS a queue; MQTT a persistent session with QoS 1; InMemory a channel (tests, not durable, exempt by name); Redis.PubSub unsupported (`transport_unsupported`), since pub/sub keeps nothing. gRPC and GraphQL are not brokers (#127 choice 4). The six planned transports (#237 to #242) implement `IRpcDurableReplyTransport` in their own delivery. It is a separate interface, so #127's adapters keep compiling until each adds it. Reply addresses keep the `ReplyPrefix` pattern of #127 choice 19.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. The call id and <code>ICorrelatedMessage</code> (Dilemma D5 of the issue: `ReplyTo` type)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ICorrelatedMessage { string? RequestKey; string? ReplyTo; }`: the caller may supply a per-tenant request key for idempotent submission and a reply address (null means the configured one)** | Same string types as #127; an idempotent submit is possible | Differs from the issue's `Guid` members |
| **B) The issue's `Guid CorrelationId` (used only as the request key) and `Guid? ReplyTo`** | As sketched | `ReplyTo` is not an address; a second id type next to #127's |
| **C) No `ICorrelatedMessage` members from the caller beyond a marker** | Smallest | No idempotent submit |

### Chosen Option: **A — request key and reply address as strings** (recommended, pending the maintainer)

### Rationale

A wins when idempotent submission matters; B wins if the maintainer keeps the `Guid` members; C wins if every submission is new. Under every option the wire call id is generated by the library in the format of #127 choice 7 (32 hexadecimal characters); a caller value is never the correlation key (Design Choice 20). A supplied request key is validated (`[A-Za-z0-9_-]`, 8 to 128) and never leaves the store; a supplied reply address must match the durable prefix.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Submitting the same request key twice</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Left` `duplicate_request` (`AlreadyExists`) with the existing call id in the error metadata; nothing is sent again** | The caller sees the conflict and can wait on that call id | The caller must handle it |
| **B) Return the existing call id as success** | Retries are easy | A different request under the same key is silently ignored |

### Chosen Option: **A — refuse** (recommended, pending the maintainer)

### Rationale

A wins when keys are meant to be unique per request (ADR-062 R2 names duplicates `AlreadyExists`); B wins for blind retries with identical payloads. The key is unique per tenant: (tenant or the reserved `default` segment, request key), so no two tenant and key pairs map to one record; a submission without a key stores the call id as its key, so the unique index never holds a null (SQL Server treats nulls as equal in a unique index).

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Sending the request: direct publish or through the Outbox</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Write the pending record, then publish through the #127 transport; a publish failure marks the record failed and returns `Left`** | Works without the Outbox | A crash between the two leaves a pending record that expires |
| **B) Add the request to the Outbox; the unit of work that the caller owns commits it** | Reliable at-least-once send with the business data | Needs the Outbox transport publisher of #2385 and a committed unit of work |

### Chosen Option: **A — publish after the record** (recommended, pending the maintainer)

### Rationale

A wins for the first delivery and applications without an Outbox; B wins when losing a request is unacceptable. Neither is atomic across broker and database; under B the orchestrator never calls `SaveChangesAsync`.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. Deadline of an asynchronous request</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The envelope deadline is the record's expiry (`PendingTimeToLive`)** | A responder never works for a record already expired | Long TTLs mean long deadlines |
| **B) No deadline on asynchronous requests** | Responder always runs | Work for expired callers |

### Chosen Option: **A — expiry as deadline** (recommended, pending the maintainer)

### Rationale

Depends on #127 choice 10 (pending). A wins for coherence with that rule; B wins if the work matters even when nobody waits.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Defaults: expiry, retention and polling interval</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `PendingTimeToLive` 24 h, `ReplyRetention` 24 h, `PollingInterval` 1 s, `MaxWait` unlimited (the caller's timeout)** | Covers minute and hour jobs | Records live a day |
| **B) 1 h, 1 h, 250 ms** | Small tables | Long jobs expire |

### Chosen Option: **A — 24 h, 24 h, 1 s** (recommended, pending the maintainer)

### Rationale

A wins for batch-like work; B for interactive ones. All are options, validated positive; time comes from `TimeProvider`.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. A wait that times out</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Return `timeout`; the record stays pending until its expiry, so a later wait can still get the reply** | A reply after one wait is not lost | The record lives on |
| **B) Mark the record timed out and discard a later reply (the #127 behavior)** | Frees records early | Contradicts "minutes later" |

### Chosen Option: **A — keep the record** (recommended, pending the maintainer)

### Rationale

A wins for long operations; B wins if a timeout should abort. A cancelled caller token propagates `OperationCanceledException` and changes nothing (ADR-052).

**Class:** Dilemma

</details>

<details>
<summary><strong>13. A reply that finds no pending record, or a second reply</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) First reply wins (compare-and-set on status); an unknown or second reply is discarded, counted and acknowledged** | No unbounded storage from forged ids | A reply to an expired record is gone |
| **B) Store unknown replies** | Nothing lost | Anyone on the broker can fill the store |

### Chosen Option: **A — discard** (recommended, pending the maintainer)

### Rationale

A wins on a shared broker; B only where records may be removed before replies arrive and every publisher is trusted.

**Class:** Dilemma

</details>

<details>
<summary><strong>14. Unclaimed replies: dead letter or delete (issue feature)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A reply never read by expiry is added to the dead letter store when the Dead Letter pattern is on, otherwise deleted and counted** | Meets "dead-letter handling for unclaimed replies" | The body is stored in the dead letter store |
| **B) Delete and count only** | No second copy of the body | Fails the feature |

### Chosen Option: **A — dead letter when on** (recommended, pending the maintainer)

### Rationale

A wins when a lost result must be recoverable; B wins for personal data that must not be copied. A failed dead-letter add keeps the record and retries next cycle (never swallowed, alternative 7 of the issue). The new source name is `AsyncReply` in `DeadLetterSourcePatterns`. The entry is added with `DeadLetterOrchestrator.AddSerializedAsync(responseTypeName, body, context)`, where the `DeadLetterContext` carries the error `encina.async_reply.unclaimed`, source pattern `AsyncReply`, the record's tenant (the cleanup loop has no ambient tenant), the call id as `SourceMessageId` and the record's creation time as first failure; replay is Design Choice 23.

**Class:** Dilemma

</details>

<details>
<summary><strong>15. Cleanup on several instances</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Each record is claimed by compare-and-set before it is processed; no distributed lock** | No lock dependency; the `MessagePurgeService` precedent | Concurrent cycles race on claims |
| **B) One cleaner at a time through `IDistributedLockProvider`** | Simple processing | Requires a lock provider |

### Chosen Option: **A — claim per record** (recommended, pending the maintainer)

### Rationale

A wins without a lock provider; B wins with very large batches. A claim older than its lease is taken again.

**Class:** Dilemma

</details>

<details>
<summary><strong>16. SignalR audience and payload</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Push to the user captured from the request context at send time, with the call id and status only; no user means no push (logged)** | Fail closed; no result data in a push | The client fetches the result |
| **B) A group named by the caller per request** | Flexible audiences | The caller can aim a result at the wrong group |
| **C) Broadcast, or push the body** | Simple for the client | Leaks results to other users |

### Chosen Option: **A — user, id and status** (recommended, pending the maintainer)

### Rationale

A wins for personal data; B wins for shared dashboards. The result is read through the application's authorized query, which calls `GetStatusAsync`. The user id (`RequestIdentity.UserId`) is a field of `AsyncReplyRecord` from pull request 1, captured in pull request 2 and stored by every store, script and mapping, so no store drops it; it is deleted with the record (expiry plus retention) and is not copied to the dead letter entry.

**Class:** Dilemma

</details>

<details>
<summary><strong>17. HTTP status endpoint (the Azure reference)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No endpoint; the guide shows a `202 Accepted` controller over `GetStatusAsync`** | No new web surface or authorization default | Each application writes it |
| **B) `MapEncinaAsyncReplyStatus` in `Encina.AspNetCore`** | Ready to use | A public endpoint needs its own authorization rules |

### Chosen Option: **A — guide only** (recommended, pending the maintainer)

### Rationale

A wins while no acceptance criterion asks for an endpoint; B wins if a ready status URL matters.

**Class:** Dilemma

</details>

<details>
<summary><strong>18. Registration surface and default store</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `config.UseAsyncReply` with `config.AsyncReplyOptions` on `MessagingConfiguration` (the database provider registers its store, like the inbox), plus `AddEncinaAsyncReply()` for the in-memory and Redis cases; a persistent store wins over the in-memory default in any order** | Same shape as the other stored patterns | Two entry points |
| **B) Only `AddEncinaAsyncReply()` and a separate `AddEncinaAsyncReplyStore<Provider>()` per provider** | One style | Ten new registration methods |

### Chosen Option: **A — configuration flag** (recommended, pending the maintainer)

### Rationale

A wins for coherence with the patterns that have stores; B wins if #127 choice 3 (pending) chooses a standalone registration for all messaging features. Either way every option and dependency resolved is registered and tested with `ValidateOnBuild` and `ValidateScopes` (AGENTS.md section 3), and the application's own store is never replaced.

**Class:** Dilemma

</details>

<details>
<summary><strong>19. Acknowledging a reply message</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Acknowledge only after the store write succeeds** | A failed write is retried | Redelivery possible; first reply wins |
| **B) Acknowledge on receipt** | Simple | A store failure loses the reply |

### Chosen Option: **A — after the write**

### Rationale

B would report success for a failed store operation.

**Class:** Settled
**Settled by:** AGENTS.md section 3 (a `Left` from a store inside a processor or adapter fails that operation)

</details>

<details>
<summary><strong>20. Tenant isolation of records and replies</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The call id is generated by the library, globally unique, and the primary key of the record; a reply is matched by that id alone and writes only that record, which keeps the sender's tenant (the wire tenant header is ignored); a caller's request key is a separate per-tenant column never used for correlation; reads and waits are scoped to the current tenant and fail closed without one** | One reply can complete one record only; no cross-tenant read | A system job needs its tenant context |
| **B) The caller's id as correlation key, unique per tenant** | One id | Two tenants with one id give two records and a reply cannot tell them apart |
| **C) Reads by call id alone** | Simpler | Another tenant that learns an id reads the result |

### Chosen Option: **A — library call id, tenant-scoped reads, fail closed**

### Rationale

Only A satisfies the fail-closed gate rule: B can deliver one tenant's result to another tenant and C exposes it. This does not depend on the pending Design Choices 7 and 8, which concern the request key and the reply address. It holds under options A and B of #127 choice 7 (both give a globally unique id); #127 option C (reusing the correlation id) cannot serve this feature.

**Class:** Settled
**Settled by:** AGENTS.md section 3 (gates fail closed); SPEC-002 DEC-006

</details>

<details>
<summary><strong>21. Result type and time source</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Either<EncinaError, T>` and `TimeProvider`** | Project rules | None |
| **B) Exceptions and `DateTime.UtcNow`** | None | Forbidden |

### Chosen Option: **A — the project rules**

### Rationale

Settled in the issue's alternatives 4 and 5.

**Class:** Settled
**Settled by:** AGENTS.md section 3; ADR-001, ADR-006

</details>

<details>
<summary><strong>22. Serialization of stored bodies</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IMessageSerializer` (`src/Encina.Messaging/Serialization/`), as the outbox, inbox and dead letter do** | The `EncryptingMessageSerializer` of `Encina.Messaging.Encryption` applies, for the types it is configured to encrypt, to the 12 stores and the dead letter entry | Reader and writer need the same serializer and keys |
| **B) `System.Text.Json` directly** | No key coupling | Result bodies are plaintext in every store even when message encryption is on |

### Chosen Option: **A — `IMessageSerializer`** (recommended, pending the maintainer)

### Rationale

A wins wherever message encryption is expected to cover stored results; B wins only where the stores are encrypted by other means. The decorator encrypts only types marked `[EncryptedMessage]` unless `MessageEncryptionOptions.EncryptAllMessages` is on, so a result is stored encrypted only then. `AddEncinaAsyncReply` registers `JsonMessageSerializer` with `TryAddSingleton`; the record body is the serializer's string. It must be answered with #127 choice 25, which covers the same bodies on the broker.

**Class:** Dilemma

</details>

<details>
<summary><strong>23. Replaying an <code>AsyncReply</code> dead-letter entry</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `DeadLetterManager` refuses to replay source `AsyncReply` with `replay_not_supported`** | A clear refusal | An edit to the dead letter manager |
| **B) Also store the request body, so a replay re-submits the request** | The result can be produced again | A second body per record, in every store |
| **C) Leave replay as it is** | No change | `DeadLetterManager` sends `RequestType` through `IEncina`, and a response type is not a request, so replay fails with an unclear error |

### Chosen Option: **A — refuse** (recommended, pending the maintainer)

### Rationale

A wins when the entry exists to recover the result; B wins if re-running the work is wanted; C only if nobody replays these entries.

**Class:** Dilemma

</details>

<details>
<summary><strong>24. Name of the durable reply destination</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `{ReplyPrefix}-async-{ApplicationName}`, with `AsyncReplyOptions.ApplicationName` required when durable replies are on (startup fails without it), limited to `[A-Za-z0-9_-]`, 1 to 40 characters; each adapter replaces characters of the prefix its broker does not allow with `-`** | Stable across deployments and instances; legal on every transport; two names never sanitize to one | One more setting |
| **B) Derive the application part from the entry assembly name** | No setting | A renamed or shared assembly silently moves or shares the destination; dots need sanitizing |
| **C) The application gives the full destination name per transport** | Full control | Nothing guarantees it differs from the #127 reply destinations |

### Chosen Option: **A — a required application name** (recommended, pending the maintainer)

### Rationale

A wins when several instances and releases must share one destination; B wins for single-service hosts that never rename; C wins where operators pre-create brokers' objects with their own naming. Amazon SQS queue names allow no dots and at most 80 characters, which is why the separator is `-` and the prefix is sanitized.

**Class:** Dilemma

</details>

---

## Implementation Phases

### Phase 1: Core Models and Abstractions (pull request 1)

> **Goal**: The public contract of the reply side.

<details>
<summary>Tasks</summary>

1. `src/Encina.Messaging/AsyncReply/ICorrelatedMessage.cs`, `IAsyncRequestReply.cs` (`SendRequestAsync(TRequest, ct)` returning `Either<EncinaError, string>`, the library-generated call id; `WaitForReplyAsync(string callId, TimeSpan timeout, ct)`; `GetStatusAsync(string callId, ct)`; `CompleteAsync(string callId, Either<EncinaError, TResponse>, ct)`; `where TRequest : ICorrelatedMessage, IRequest<TResponse>`).
2. `AsyncReply/IAsyncReplyStore.cs` (`AddPendingAsync`, `GetAsync(tenantId, callId)`, `TryCompleteAsync` (first wins), `MarkReadAsync`, `ClaimExpiredAsync`, `DeleteAsync`, `SaveChangesAsync`, all `Either`), `AsyncReplyRecord.cs` (`CallId` primary key, `RequestKey`, `TenantId`, `NotifyUserId`, status, body, error code and category, timestamps), `AsyncReplyStatus.cs` (`Pending`, `Completed`, `Failed`, `Read`), `IAsyncReplyObserver.cs`, `AsyncReplyErrors.cs`, `AsyncReplyOptions.cs` (with `ApplicationName`, Design Choice 24).
3. PublicAPI and manifest lines, unit and guard tests (`AsyncReplyErrorsTests`, `AsyncReplyContractsGuardTests`).
4. **Pull request 1b (logging)**, before any code that logs: `AsyncReplyLog.cs` (`[LoggerMessage]`), `EventIdRanges.cs` (`MessagingAsyncReply` **13150-13199**), registry row, allocation test map, `Encina` PublicAPI, manifests, unit test with a fake logger. Ids packed: 13150 request recorded, 13151 request send failed, 13152 reply stored, 13153 second reply discarded, 13154 unknown reply discarded, 13155 wait timed out, 13156 cleanup cycle completed, 13157 cleanup failed (code), 13158 unclaimed reply dead-lettered, 13159 dead-letter add failed, 13160 observer failed, 13161 reply store write failed. Per #4790 (decided), the 12200-12999 tail is filled first; it has no free slot. 13000-13149 is taken (#642, #645, and 13100-13149 by #1164, PR #4814), so this plan takes 13150-13199, re-checked before registration.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT:
- Issue #248; plan docs/plans/async-request-reply-implementation-plan-248.md; the #127 contracts are merged. Follow Maintainer Decisions of both plans.

TASK:
Add the async reply contracts, record, errors and options in Encina.Messaging/AsyncReply with tests.

KEY RULES:
- Use the #127 call id and envelopes; do not add a second correlation type.
- Categories per the error table; no FailedPrecondition; timestamps end in AtUtc.
- XML docs and PublicAPI lines in the same pull request.

REFERENCE FILES:
- src/Encina.Messaging/Inbox/IInboxStore.cs
- docs/architecture/adr/062-error-category-contract.md
```

</details>

---

### Phase 2: Service, In-Memory Store, Listener and Cleanup (pull requests 2 to 4)

> **Goal**: End to end with the in-memory store and the InMemory transport.

<details>
<summary>Tasks</summary>

1. **PR 2**: `AsyncRequestReply.cs` (internal sealed: generates the call id, captures the user to notify, serializes with `IMessageSerializer`, records, publishes via `IRpcTransport`, waits with `TimeProvider`, observers), `InMemory/AsyncReplyStoreInMemory.cs`, `AsyncReplyServiceCollectionExtensions.cs` (`AddEncinaAsyncReply`, `TryAdd*` including `IMessageSerializer`), unit tests, guard tests, DI test, property test (every reply completes only its own record; the first reply wins under concurrency).
2. **PR 3**: `IRpcDurableReplyTransport.cs`, `AsyncReplyListener.cs` (hosted service: scope per reply, writes the store, acknowledges per choice 19), the InMemory transport implementation (`Encina.InMemory`), the abstract contract suite `AsyncReplyStoreContract` in `tests/Encina.TestInfrastructure/Messaging/` (shared with the integration tests), its in-memory run in `tests/Encina.ContractTests/Messaging/`, unit and guard tests.
3. **PR 4**: `AsyncReplyCleanupProcessor.cs` (`BackgroundService`, `PeriodicTimer` with a per-iteration catch, claims, dead letter through `DeadLetterOrchestrator.AddSerializedAsync` with source `AsyncReply`), `DeadLetterSourcePatterns.cs` edit, the `DeadLetterManager.cs` refusal of Design Choice 23, `AsyncReplyHealthCheck.cs` (listener and cleanup state), tests.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT:
- Issue #248, pull requests 2 to 4.

TASK:
Write the service, the in-memory store, the durable listener, the cleanup processor and health check.

KEY RULES:
- Acknowledge a reply only after the store write succeeds; never swallow a Left.
- Scoped stores are resolved per operation through IServiceScopeFactory; no scoped service in a singleton.
- Fail closed on a missing tenant; the listener never trusts the wire tenant.
- OperationCanceledException propagates; a loop iteration catches everything else.

REFERENCE FILES:
- src/Encina.Messaging/Purge/MessagePurgeService.cs
- src/Encina.Messaging/DeadLetter/DeadLetterOrchestrator.cs
- src/Encina.Messaging/Inbox/InboxOrchestrator.cs
```

</details>

---

### Phase 3: Durable Reply Transports (pull requests 5 to 10)

> **Goal**: Each supported transport implements `IRpcDurableReplyTransport`.

<details>
<summary>Tasks</summary>

One pull request each for RabbitMQ (5), NATS (6), Kafka (7), Azure Service Bus (8), Amazon SQS (9) and MQTT (10), in the adapter files of #127 (each adapter implements the interface; Redis.PubSub does not and is rejected at startup): adapter edit, registration, PublicAPI, manifest, unit, guard, integration test against the broker (restart the listener and still receive the reply), README. Each waits for the #127 adapter of the same transport.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT:
- Issue #248, one transport per pull request; the #127 adapter of that transport is merged.

TASK:
Implement IRpcDurableReplyTransport with durability per choice 6 and an integration test.

KEY RULES:
- Acknowledge only on Right; leave the message for redelivery on Left.
- No bodies or EncinaError.Message in logs; async broker calls with the token.

REFERENCE FILES:
- src/Encina.<Transport>/
- tests/Encina.IntegrationTests/MessageBrokers/<Transport>/
```

</details>

---

### Phase 4: Persistent Reply Stores (pull requests 11 to 21)

> **Goal**: Redis and the ten database providers implement `IAsyncReplyStore`.

<details>
<summary>Tasks</summary>

1. **PR 11**: `src/Encina.Caching.Redis/AsyncReply/AsyncReplyStoreRedis.cs` (compare-and-set by a Lua script, record key `encina:asyncreply:{callId}` with the tenant in the record, plus a request-key index `encina:asyncreply:key:{tenant or default}:{requestKey}` set with `SET NX`, segments percent-encoded; both keys expire at the record expiry plus retention; the two keys may hash to different cluster slots, so no script touches both: the request-key index is set first, then the record) with registration; works for Valkey, KeyDB, Dragonfly and Garnet through the same package; unit, guard, contract (suite of PR 3) and integration tests.
2. **PRs 12 to 20 (ADO, Dapper, EF Core × SqlServer, PostgreSQL, MySQL)** and **PR 21 (MongoDB)**: `AsyncReply/AsyncReplyStore{ADO|Dapper|EF|MongoDB}.cs`, the table script `0NN_CreateAsyncRepliesTable.sql` (next free number at work start, 031 or later: `030_CreateBreakTheGlassElevationsTable.sql` exists) or the EF configuration or the Mongo index, the registration under `UseAsyncReply`, `UseAsyncReply` and `AsyncReplyOptions` on `MessagingConfiguration` (added by PR 12), PublicAPI, manifest, unit, guard and integration tests with the `[Collection("<Family>-<Db>")]` fixtures. Primary key CallId; unique index (TenantId, RequestKey) with the reserved `default` value when tenancy is off; the `NotifyUserId` column of Design Choice 16; async database calls with the token; SQL per database (`TOP`/`LIMIT`, `bit`/boolean).

Provider matrix:

| Provider | Store | PR |
|----------|-------|---:|
| ADO SqlServer / PostgreSQL / MySQL | `AsyncReplyStoreADO` | 12 to 14 |
| Dapper SqlServer / PostgreSQL / MySQL | `AsyncReplyStoreDapper` | 15 to 17 |
| EF Core SqlServer / PostgreSQL / MySQL | `AsyncReplyStoreEF` (one EF store; provider differences in configuration) | 18 to 20 |
| MongoDB | `AsyncReplyStoreMongoDB` | 21 |
| In memory / Redis | `AsyncReplyStoreInMemory` / `AsyncReplyStoreRedis` | 2 / 11 |

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
- Issue #248, one provider per pull request; PR 3 has the contract suite.

TASK:
Implement the reply store for <Provider>, its schema and registration, and run the contract suite against the real database.

KEY RULES:
- TryCompleteAsync is a single conditional update (first reply wins); reads are tenant scoped.
- A database store wins over the in-memory default in any order and never replaces the application's own registration.
- Async calls with CancellationToken; no DateTime.UtcNow; TimeProvider injected.
- Never lower a manifest target.

REFERENCE FILES:
- src/Encina.<Provider>/Inbox/
- src/Encina.<Provider>/ServiceCollectionExtensions.cs
- docs/testing/integration-tests.md
```

</details>

---

### Phase 5: Cross-Cutting Integration and Observability (pull requests 22 and 22b)

> **Goal**: Diagnostics, then SignalR push.

<details>
<summary>Tasks</summary>

1. **PR 22 (diagnostics)**: `AsyncReplyDiagnostics.cs` (`ActivitySource` and `Meter` `Encina.Messaging.AsyncReply`; counters `encina.messaging.async_reply.replies` by outcome, histogram `encina.messaging.async_reply.completion.duration` in seconds, tenant tag only with tenancy, ADR-054 D4), call sites, manifest, unit test. The log class and range are in pull request 1b.
2. **PR 22b (SignalR)**: `src/Encina.SignalR/AsyncReply/AsyncReplySignalRObserver.cs`, `AddEncinaAsyncReplySignalR<THub>()`, reading `NotifyUserId` from the record (stored since pull request 1), two log messages in `Encina.SignalR`'s log class with ids inside `EventIdRanges.SignalR` (4600-4649): 4617 push skipped (record has no user), 4618 push failed (exception type); #3367 claims 4615-4616; re-check, and #4007 may move the range; PublicAPI, manifest, unit, guard and DI tests.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
- Issue #248; service, listener and stores exist.

TASK:
Add the ActivitySource and Meter, then the SignalR observer.

KEY RULES:
- The log class and range MessagingAsyncReply = (13150, 13199) exist since pull request 1b; add no new range.
- Push only call id and status, only to the stored user; no user, no push.
- Codes and validated ids only in logs; no EncinaError.Message.

REFERENCE FILES:
- src/Encina.Messaging/Diagnostics/InboxActivitySource.cs
- src/Encina.SignalR/SignalRNotificationBroadcaster.cs
- docs/engineering/eventid-block-registry.md
```

</details>

---

### Phase 6: Testing (carried by every pull request)

> **Goal**: Every new file reaches its targets in the pull request that adds it.

<details>
<summary>Tasks</summary>

Per-file targets (new files; manifest rows land with their tests; existing targets are never lowered):

| File (PR) | Unit | Guard | Contract | Property | Integration | Justification |
|-----------|-----:|------:|---------:|---------:|------------:|---------------|
| Contracts, record, errors, options (1) | 90 | 0 | 0 | 0 | 0 | Records, constants and interfaces without checked parameters |
| `AsyncRequestReply.cs` (2) | 90 | 25 | 0 | 80 | 0 | Guard `AsyncReplyServiceGuardTests`; property test of routing |
| `AsyncReplyStoreInMemory.cs` (2; contract in 3) | 90 | 25 | 90 | 80 | 0 | Guard `AsyncReplyStoreInMemoryGuardTests`; contract suite lands in 3 and its target with it |
| Registration (2) | 90 | 30 | 0 | 0 | 0 | DI test; guard `AsyncReplyRegistrationGuardTests` on null services |
| `AsyncReplyLog.cs` (1b) | 85 | 0 | 0 | 0 | 0 | Generated methods asserted with a fake logger |
| `EventIdRanges.cs` (1b, edit) | 95 | 0 | 0 | 0 | 0 | Manifest target unchanged; one new field |
| `DeadLetterSourcePatterns.cs` (4, edit) | 0 | 0 | 0 | 0 | 0 | Manifest target unchanged: a constant, no executable code |
| `DeadLetterManager.cs` (4, edit) | 97 | 10 | 0 | 0 | 40 | Manifest targets unchanged; the refusal has its unit test |
| `MessagingConfiguration.cs` (12, edit) | 95 | 0 | 0 | 0 | 0 | Manifest target unchanged |
| `Encina.SignalR` `Log.cs` (22b, edit) | 0 | 0 | 0 | 0 | 0 | Manifest target unchanged: source-generated methods |
| `AsyncReplyListener.cs` (3), cleanup, health check (4) | 90 | 25 | 0 | 0 | 0 | Guard `AsyncReplyBackgroundGuardTests` |
| `InMemoryRpcTransport.cs` (3, edit) | 90 | 25 | 80 | 0 | 0 | The targets #127 sets for this file, unchanged; guard `InMemoryDurableReplyGuardTests` |
| Each broker `<Transport>RpcTransport.cs` of #127 (5 to 10, edits) | 60 | 25 | 30 | 0 | 70 | The targets #127 sets for these files, unchanged; guard `<Transport>DurableReplyGuardTests` |
| Each edited transport `ServiceCollectionExtensions.cs` (5 to 10) | per #127 | per #127 | 0 | 0 | per #127 | The per-file numbers the #127 plan gives each transport (RabbitMQ 95/45, NATS 85/55, Kafka 95/38, Azure Service Bus 95/95/integration 90, SQS 80/30/integration 55, MQTT 80/30), unchanged |
| `AsyncReplyStoreRedis.cs` (11) | 60 | 25 | 0 | 0 | 80 | Guard `RedisAsyncReplyGuardTests`; the contract suite runs against a container as an integration test, so no contract-project target |
| `AsyncReplyStoreADO.cs`, `AsyncReplyStoreDapper.cs` (12 to 17) | 0 | 25 | 0 | 0 | 90 | Real SQL only runs on a database; guard `AsyncReplyStore<Family>GuardTests` per provider; the existing inbox stores are at 95 integration |
| `AsyncReplyStoreEF.cs` (18 to 20) | 60 | 25 | 0 | 0 | 85 | Guard `AsyncReplyStoreEFGuardTests` (PR 18); the contract run is the integration suite |
| `AsyncReplyStoreMongoDB.cs` (21) | 60 | 25 | 0 | 0 | 85 | Guard `AsyncReplyStoreMongoDBGuardTests` |
| Diagnostics (22) | 85 | 0 | 0 | 0 | 0 | Listener asserts |
| `AsyncReplySignalRObserver.cs` (22b) | 90 | 25 | 0 | 0 | 0 | Guard `AsyncReplySignalRGuardTests` |

Contract tests: the `IAsyncReplyStore` suite (PR 3) runs against every store (in memory in `ContractTests`; databases and Redis as integration tests). Integration tests never replaced by a `.md` (AGENTS.md section 9). Load: `Encina.LoadTests` waiter test in PR 2 is justified by `.md` unless the maintainer asks (the poll rate is bounded by `PollingInterval`); benchmark `.md` in PR 12 (store and retrieve), with the reason. Run `crap-gate` and `coverage-report.cs --check-justifications`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT:
- Issue #248; tests land with their code.

TASK:
Reach the table's targets in the pull request that adds each file and measure per flag.

KEY RULES:
- Real code, shared [Collection] fixtures, ClearAllDataAsync in InitializeAsync; FakeTimeProvider, no Thread.Sleep.
- Every non-zero guard target names its guard test in the same pull request.

REFERENCE FILES:
- .github/coverage-manifest/Encina.Messaging.json
- docs/testing/integration-tests.md
```

</details>

---

### Phase 7: Documentation and Finalization (pull request 23)

> **Goal**: A developer can submit a long operation and get its result.

<details>
<summary>Tasks</summary>

1. Guide `docs/features/async-request-reply.md` (the 202 pattern over `GetStatusAsync`, at-least-once behavior, expiry, dead letter, tenant rules, SignalR), XML `<example>`s, package READMEs, `docs/INVENTORY.md`, ADR (number assigned when the ADR pull request opens), `changelog.d/248-async-request-reply.added.md`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT:
- Issue #248, code merged.

TASK:
Write the guide, ADR, README sections and the changelog fragment through docs-writer.

KEY RULES:
- No hand-typed coverage figures; English only; state which transports are unsupported.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md
- changelog.d/README.md
```

</details>

---

### Proposed split into pull requests (limit 15 files and 1,500 lines each)

| PR | Content | Files | Approx. lines |
|----|---------|------:|--------------:|
| 1 | Contracts, record, status, observer, errors, options, PublicAPI, manifest, unit and guard tests | 12 | 700 |
| 1b | `AsyncReplyLog.cs`, `EventIdRanges.cs`, allocation test, registry doc, `Encina` PublicAPI, 2 manifests, unit test | 8 | 300 |
| 2 | Service, in-memory store, registration, PublicAPI, manifest, 2 unit tests, guard, DI, property test | 11 | 1,300 |
| 3 | Durable transport interface, listener, InMemory adapter edit, its PublicAPI and manifest, Messaging PublicAPI and manifest, contract suite (`Encina.TestInfrastructure`) and in-memory run, unit, guard, `Encina.ContractTests.csproj` | 12 | 1,100 |
| 4 | Cleanup processor, health check, `DeadLetterSourcePatterns`, `DeadLetterManager`, registration edit, PublicAPI, manifest, 2 unit tests, dead-letter manager test, guard | 11 | 1,100 |
| 5 to 10 | One transport each: adapter edit, registration, PublicAPI, manifest, unit, guard, integration, README | 8 | 600 to 900 |
| 11 | Redis store, registration, PublicAPI, manifest, unit, guard, integration, README | 8 | 900 |
| 12 | `MessagingConfiguration` flag and options, ADO SqlServer store, script, registration, PublicAPI (2), manifests (2), unit, guard, integration, README, benchmark `.md` | 15 | 1,300 |
| 13 to 17 | One provider each: store, script, registration, PublicAPI, manifest, guard, integration, README | 8 | 700 to 900 |
| 18 | EF store, configuration, registration, PublicAPI, manifest, unit, guard, integration (SqlServer), README | 9 | 900 |
| 19, 20 | EF registration and integration for PostgreSQL, MySQL, manifest, README | 5 | 400 |
| 21 | MongoDB store, index, registration, PublicAPI, manifest, unit, guard, integration, README | 9 | 900 |
| 22 | Diagnostics, call sites (3), manifest, unit test | 6 | 500 |
| 22b | SignalR observer, registration, log edit, PublicAPI, manifest, unit, guard, DI | 9 | 650 |
| 23 | Guide, ADR, ADR index, 3 READMEs, inventory, changelog fragment | 8 | 600 |

Order: #127 pull requests 1, 1b and 2 to 5 first; then 1, 1b, 2, 3, 4; 5 to 10 each after the #127 adapter of its transport; 11 to 21 after 3 (12 before the other database providers because it adds the configuration flag); 22 and 22b after 4; 23 last. Each builds alone: PR 3 adds a new interface that no existing type must implement, and the InMemory adapter implements it in the same pull request; PR 12 adds a configuration property with a default, so no other provider breaks. Shared files and merge order: `Encina.Messaging` PublicAPI and manifest (1 to 4, 1b, 12, 22) and `MessagingConfiguration.cs` (12) are shared with #127 and other plans: the later one rebases; `EventIdRanges.cs`, the registry and allocation test are also edited by #127, #131 and other messaging plans; `Encina.SignalR` log by #3367. A pull request over the limits when briefed is split again.

---

## Research

### Relevant Standards & Specifications

| Reference | What it defines | Use here |
|-----------|-----------------|----------|
| EIP Request-Reply; Azure Asynchronous Request-Reply | Send, then poll or be notified | The service and the guide's 202 pattern |
| ADR-052 | Cancellation propagates | Choice 12 |
| ADR-054 (D4) | Tenant tag | Phase 5 |
| ADR-062 | Error categories | Summary table |
| AGENTS.md sections 3, 5 and 9 | Fail closed, ten providers, tests | Choices 19 and 20, Phase 4 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `IRpcTransport`, envelopes, destination map, responder | #127 plan | Request path |
| `IInboxStore` family | `src/Encina.Messaging/Inbox/`, `src/Encina.<Provider>/Inbox/` | Store shape per provider |
| `MessagePurgeService` | `src/Encina.Messaging/Purge/MessagePurgeService.cs` | Background loop precedent |
| `DeadLetterOrchestrator.AddSerializedAsync`, `DeadLetterSourcePatterns` | `src/Encina.Messaging/DeadLetter/` | Unclaimed replies |
| `SignalROptions`, broadcaster | `src/Encina.SignalR/` | Push |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (`MessagingAsyncReply`, new) | 13150-13199, ids 13150-13161 | Core and messaging block 13000-13999 (ADR-021); 13000-13149 is taken (#642, #645, and 13100-13149 by #1164, PR #4814). Per #4790 (decided), the 12200-12999 tail is filled first; it has no free slot, so this plan takes the next free one. |
| `Encina.SignalR` | 4617 (push skipped) and 4618 (push failed) inside `SignalR` 4600-4649 | Used today 4600-4614; #3367 claims 4615-4616; #4007 may move the range |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production (new) | 40 | Core 14, stores 11, transports and SignalR 4, scripts 7, others |
| Production (edited) | 40 | Registrations, adapters, configuration, PublicAPI-adjacent files |
| PublicAPI, manifests, project references | 45 | Per package |
| Tests | 80 | Unit, guard, contract, property, integration |
| Documentation | 20 | Guide, ADR, READMEs, fragment |
| **Total** | **about 230 file touches over 25 pull requests (1, 1b, 2 to 23 and 22b)** | The split table is the authority |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
- Encina pre-1.0, .NET 10 / C# 14; Either<EncinaError, T>; no [Obsolete]; opt-in.
- Issue #248: asynchronous request-reply. Plan: docs/plans/async-request-reply-implementation-plan-248.md; builds on #127; follow the Maintainer Decisions of both.

IMPLEMENTATION OVERVIEW:
1 contracts; 1b log class and EventId range; 2 service and in-memory store; 3 durable listener and contract suite; 4 cleanup and health; 5-10 durable transports; 11 Redis; 12-21 ten database providers; 22 diagnostics; 22b SignalR; 23 docs.

KEY PATTERNS:
- Reuse #127's correlation, envelopes and adapters; never a second scheme.
- Acknowledge a reply only after the store write; first reply wins; tenant-scoped, fail-closed reads.
- Never log or push bodies or EncinaError.Message; cancellation propagates.

REFERENCE FILES:
- src/Encina.Messaging/Inbox/
- src/Encina.Messaging/Purge/MessagePurgeService.cs
- docs/architecture/adr/062-error-category-contract.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Not applicable: the reply store is the record; the Redis store is a store, not a cache of another one |
| 2 | OpenTelemetry | ✅ | Phase 5 source and meter; tenant tag only with tenancy |
| 3 | Structured Logging | ✅ | `MessagingAsyncReply` 13150-13199 |
| 4 | Health Checks | ✅ | `AsyncReplyHealthCheck` (PR 4) |
| 5 | Validation | ✅ | Options, call ids, reply addresses; requests validate in the responder's pipeline |
| 6 | Resilience | ⏭️ | Retry and breaker come with the #127 resilience decorator and #4380; the issue adds none of its own |
| 7 | Distributed Locks | ❌ | Not applicable: claims are per record (choice 15) |
| 8 | Transactions | ❌ | Not applicable: each store write is a single operation and nothing is atomic across broker and database; the Outbox variant is option B of Design Choice 9 |
| 9 | Idempotency | ✅ | Unique (tenant, request key); one record per library call id; first reply wins |
| 10 | Multi-Tenancy | ✅ | Choice 20: tenant column, scoped reads, fail closed |
| 11 | Module Isolation | ⏭️ | `ModuleId` on stored rows follows the convention of #747 (open) when it lands |
| 12 | Audit Trail | ❌ | Not applicable: the served request is audited by the responder's pipeline |

---

## Prerequisites & Dependencies

- #127 pull requests 1, 1b and 2 to 5 (contracts, log, client, responder, diagnostics, InMemory adapter) before pull request 1 or 2 here; each #127 transport adapter before its durable pull request.
- #4380 only through #127's decorator.
- #747 (module id convention), not blocking.
- No hard dependency on #4392, #1609 or #2385 under the recommended options.

---

## Next Steps

1. The maintainer answers the Dilemmas when work on #248 starts (choices 1, 7 and 22 together with #127); the answers go into `## Maintainer Decisions`.
2. Re-check the EventId slot and the SQL script numbers, then follow the split order.
