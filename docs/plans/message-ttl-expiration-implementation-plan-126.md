# Implementation Plan: `Encina.Messaging` message time-to-live and expiration (outbox and inbound requests)

> **Issue**: [#126](https://github.com/dlrivada/Encina/issues/126)
> **Type**: Feature
> **Verified against**: origin/main `123625a56` (2026-12-07); the repository targets `net11.0` (`Directory.Build.props`)
> **Complexity**: Medium (6 phases, 10 database providers, 17 pull requests)
> **Estimated Scope**: ~550-750 lines of production code + ~1,500-1,900 lines of tests

---

## Summary

Messages have no validity deadline today: `IOutboxMessage` and `IScheduledMessage` have no expiry, so a notification that failed for hours is still published when its next retry comes. `IInboxMessage.ExpiresAtUtc` and `IDeadLetterMessage.ExpiresAtUtc` bound how long a record is kept, not how long a message stays valid. [#1200](https://github.com/dlrivada/Encina/issues/1200) is the purge of processed rows, not TTL.

This plan adds, opt-in:

- A deadline declared by `IExpirableMessage` (per instance), `[TimeToLive]` (per type) or `OutboxOptions.DefaultTimeToLive`.
- A nullable `ExpiresAtUtc` column on the outbox of all 10 database providers, stamped when the message is written.
- A check before publishing, in the outbox processor and in the CDC outbox handler, with a configured handling.
- A pipeline behaviour that refuses an already expired inbound `IExpirableMessage` request.
- Expiry metrics and logs.

Scheduled messages and broker-native TTL are Design Choice 9. Provider category: Database (10). Affected packages: `Encina` (EventId registry), `Encina.Messaging`, the six ADO.NET and Dapper packages, `Encina.EntityFrameworkCore`, `Encina.MongoDB`, `Encina.Testing.Fakes`, `Encina.Testing.Bogus`, `Encina.Testing.FsCheck`, `Encina.Cdc`.

---

## Design Choices

<details>
<summary><strong>1. How a deadline is declared, and precedence</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Interface, then attribute, then `DefaultTimeToLive`; the first that yields a value wins** | The most specific statement wins; an instance returning null falls through | An instance cannot say "never expires" when a default exists |
| **B) The earliest of all declared deadlines** | A global ceiling is possible | A long-lived type cannot exceed the default |
| **C) Interface and attribute only, no default** | Nothing expires by accident | The issue's `DefaultTTL` is not delivered |

### Chosen Option: **A — most specific wins** (recommended, pending the maintainer)

### Rationale

A wins when types know their lifetime better than the deployment; B wins when operations need a hard ceiling (for example a data-minimisation limit).

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Stamp the instant at write time, or compute it at dispatch</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Stamp `ExpiresAtUtc` on the row when written** | One column answers every reader (processor, CDC, operator query); per-instance deadlines work without deserializing; comparable to Azure Service Bus and NServiceBus `TimeToBeReceived` | A new column on 10 providers; a changed TTL does not affect rows already written |
| **B) Compute at dispatch from `CreatedAtUtc` plus the type's TTL** | No schema change; a new TTL applies to the backlog | Needs type resolution and deserialization before knowing; CDC and operators cannot see the deadline |

### Chosen Option: **A — stamped column** (recommended, pending the maintainer)

### Rationale

A wins for per-instance deadlines such as the end of a sale; B wins if operators must shorten the lifetime of an existing backlog.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. How the value reaches the message object</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Settable `DateTime? ExpiresAtUtc { get; set; }` on `IOutboxMessage`, assigned by the two write paths after `Create`** | Factory signature unchanged; every pull request builds (properties first, interface member later); same shape as the #1254 plan's choice 7 | Assigned one line after creation |
| **B) New parameter on `IOutboxMessageFactory.Create`** | Complete at creation | Interface, 9 factories, both writers and many test callers change at once, far over 15 files |

### Chosen Option: **A — settable property** (recommended, pending the maintainer)

### Rationale

B wins only if the maintainer wants immutable-at-creation messages and grants the size exception. A deadline already in the past at write time is stored as is and handled by the processor like any expired message.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Where an expired outbox message is detected</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) In `OutboxBatchProcessor` (and the CDC handler), before deserializing** | Handling, counting and dead lettering happen in one place; store queries unchanged; the processor already runs periodically, so no extra cleanup job | A row waiting for a far retry is handled only when it becomes due |
| **B) Filter expired rows out of the fetch query** | Expired rows never reach the application | Nothing handles or counts them; they stay pending forever and distort `GetPendingCountAsync` |
| **C) A separate sweeper with `ExpiredMessageCleanupInterval`** | Handles rows not yet due | A new hosted service, new store query on 8 stores, and a race with the processor |

### Chosen Option: **A — check in the processor** (recommended, pending the maintainer)

### Rationale

C wins when long retry delays make timely dead lettering of expired messages a requirement. With A, `CheckExpirationOnFetch` and `ExpiredMessageCleanupInterval` of the issue are not added.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. How the terminal state of an expired message is recorded</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IOutboxStore.MarkAsExhaustedAsync` with `ErrorMessage = "outbox.message_expired"`** | No new store method or column; the row stays for inspection and is never fetched again | Counts in the exhausted gauge; `RequeueExhaustedAsync` requeues it, and it expires again at the next cycle; not purged by #1200, whose predicate is processed rows |
| **B) New `ExpiredAtUtc` column and `MarkAsExpiredAsync`** | Expired and failed are distinguishable | A second column, a new method on 8 stores, decorator, fake and test doubles; every pending predicate changes |

### Chosen Option: **A — reuse the exhausted state** (recommended, pending the maintainer)

### Rationale

A wins while the error code is enough to tell them apart; B wins if dashboards and purge rules must treat expired messages as a separate population.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Which handling values exist</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ExpiredMessageHandling { Keep, MoveToDeadLetter }`** | Both map to existing operations | No physical delete |
| **B) The issue's `Skip`, `Delete`, `MoveToDeadLetter`, `LogAndDelete`** | Tables stay small | Needs a delete-by-id method on 8 stores; `Delete` removes a message with no trace; `Skip` of the issue ("leave in queue") would refetch it forever |

### Chosen Option: **A — two values** (recommended, pending the maintainer)

### Rationale

Every expiry is logged and counted under both values, so `Delete` versus `LogAndDelete` has no observable difference to preserve. B wins when volume makes keeping expired rows too costly before a purge exists.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Default handling</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Keep`** | Works without the dead letter queue (pay-for-what-you-use) | Rows accumulate until an operator removes them |
| **B) `MoveToDeadLetter`** (the issue's example) | Evidence in the place operators already watch | Requires the dead letter queue; configuring a TTL alone then fails at startup |

### Chosen Option: **A — `Keep`** (recommended, pending the maintainer)

### Rationale

A wins for applications without a dead letter queue; B wins where an unsent message must raise an operational alert.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Inbound expired requests</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `MessageExpirationPipelineBehavior` for any `IExpirableMessage` request, enabled by `InboxOptions.RejectExpiredMessages`, registered before the Inbox behaviour; returns `Left` with code `messaging.message_expired`** | No inbox row for a refused message; the caller or consumer decides to acknowledge | A second registration switch; the Inbox must be enabled, because `RegisterInbox` registers `InboxOptions` only then |
| **B) Inside `InboxPipelineBehavior`, with an `ExpiredAction` of `Acknowledge` (record as processed) or reject** | Matches the issue's `ExpiredAction`; a redelivery is answered from the record | Only for `IIdempotentRequest`; `Acknowledge` has to invent a success response of an arbitrary `TResponse` |
| **C) No inbound check** | Smallest | The issue's inbox integration is dropped |
| **D) The behaviour of A with its own switch on the messaging configuration, independent of the Inbox** | Works for applications without the Inbox | The issue's `config.Inbox.RejectExpiredMessages` is not the switch |

### Chosen Option: **A — separate behaviour** (recommended, pending the maintainer)

### Rationale

A transport consumer acknowledges on this code instead of requeueing. The error category (ADR-062) must be a non-transient one; the recommendation is `ErrorCategory.Conflict`. B wins when the sender cannot interpret a `Left` and redelivers until it gets success.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Scope beyond outbox and inbound requests</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Outbox and inbound only; scheduled-message TTL and broker-native TTL as follow-up issues** | Matches the issue's proposal; one table changes | A late scheduled command is refused only by the inbound behaviour, after dispatch, and the scheduler retries that `Left` until exhausted |
| **B) A plus a scheduled-message column and check** | Scheduled work cannot run late | A second schema sweep across 10 providers, on the table several scheduling plans already change |
| **C) B plus native TTL on the transports** | The broker drops stale messages | Every transport behaves differently; tied to [#253](https://github.com/dlrivada/Encina/issues/253) and the outbox transport publisher plan (#2385) |

### Chosen Option: **A — outbox and inbound** (recommended, pending the maintainer)

### Rationale

B wins if scheduled reminders are the main time-sensitive load; C wins when consumers outside Encina read the queues.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. Metrics set</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Counter of expired messages and histogram of message age at dispatch** | Both come from data already in memory | No look-ahead |
| **B) A plus a "near expiry" gauge** | Early warning | A new count query on 8 stores and a threshold option |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

B wins when operators can act before expiry (scale out the processor).

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Time source, opt-in and handling failures</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `TimeProvider`; nothing expires unless declared; `MoveToDeadLetter` without a capturing dead letter queue fails at startup; a retryable capture or store failure leaves the row pending and is counted as a store error** | No silent loss | A misconfiguration stops the host |
| **B) The issue's `IsExpired` property over `DateTime.UtcNow`, and drop the message when the dead letter queue is off** | Shorter | Breaks the time rule and reports success for a lost message |

### Chosen Option: **A**

### Rationale

`DeadLetterSourceCapture.CaptureSerializedAsync` returns `Right` when the source flag is off, so the startup check is what prevents silent loss. A non-retryable capture rejection records the terminal state, as `OutboxBatchProcessor.ExhaustAsync` does today. A message is expired when `now >= ExpiresAtUtc`.

**Class:** Settled

**Settled by:** AGENTS.md section 3 (`TimeProvider`; errors are never swallowed; registration completeness) and section 1 (opt-in)

</details>

<details>
<summary><strong>12. Existing tables and provider scope</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) All 10 providers; whatever schema change is chosen goes into the creation scripts and mappings; no `ALTER` or migration script** | Coherent, no migration code | A development database is recreated or altered by hand (README note) |
| **B) Migration scripts, or a subset of providers first** | Convenient upgrades | Forbidden |

### Chosen Option: **A**

### Rationale

Pre-1.0 has no users to migrate.

**Class:** Settled

**Settled by:** AGENTS.md section 3 (no migration helpers) and section 5 (all 10 database providers)

</details>

<details>
<summary><strong>13. Who applies the handling when delivery is CDC only</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The CDC handler only withholds publication; the handling needs a running outbox processor, stated as a requirement in the documentation** | One place applies the handling; `Encina.Cdc` needs no store or dead letter dependency | With CDC alone an expired row stays pending and is never dead-lettered |
| **B) The CDC handler applies the configured handling itself** | Complete with CDC alone | `Encina.Cdc` gains the store, the capture and the failure semantics of a second applier, which can race the processor |

### Chosen Option: **A — processor applies** (recommended, pending the maintainer)

### Rationale

A wins when CDC is used alongside the processor; B wins when CDC replaces polling, as `OutboxCdcHandler` documents it can.

**Class:** Dilemma

</details>

---

## Implementation Phases

### Phase 1: Core models and the deadline resolver (PR A)

<details>
<summary><strong>Tasks</strong></summary>

Under `src/Encina.Messaging/Expiration/`, namespace `Encina.Messaging.Expiration`:

1. `IExpirableMessage.cs`: `DateTime? ExpiresAtUtc { get; }`.
2. `TimeToLiveAttribute.cs`: `Seconds`, `Minutes`, `Hours`, `Days` (summed); a negative part throws `ArgumentOutOfRangeException`; a zero total is refused on first use by the resolver (`Left` `messaging.expiration_invalid_ttl`), since `Encina.Messaging` registration receives no assemblies to check at startup.
3. `ExpiredMessageHandling.cs`: enum of choice 6.
4. `MessageExpirationResolver.cs` (internal): `Either<EncinaError, DateTime?> Resolve(object message, DateTime createdAtUtc, TimeSpan? defaultTimeToLive)`, precedence of choice 1, attribute cached per type, saturating addition; a value whose `Kind` is not `Utc` is `Left` `messaging.expiration_not_utc`.
5. `MessageExpirationErrorCodes.cs`: `messaging.message_expired`, `outbox.message_expired`, `messaging.expiration_not_utc`, `messaging.expiration_invalid_ttl`.
6. PublicAPI, manifest, unit, guard, property tests (precedence; deadline never earlier than creation for attribute and default).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: issue #126, plan docs/plans/message-ttl-expiration-implementation-plan-126.md. net11.0, pre-1.0.
TASK: Add the Phase 1 types and tests. Nothing consumes them yet.
KEY RULES: no clock reads (createdAtUtc is a parameter); ROP; XML docs; PublicAPI; at most 15 files.
REFERENCE FILES: src/Encina.Messaging/Outbox/OutboxOrchestrator.cs, src/Encina.Messaging/DeadLetter/DeadLetterInputs.cs
```

</details>

### Phase 2: Persistence on the 10 providers (PRs P1-P8, then C)

<details>
<summary><strong>Tasks</strong></summary>

Column: `ExpiresAtUtc` nullable, with the type each provider uses for `NextRetryAtUtc` (`expiresatutc` on PostgreSQL). No index: it is read from the fetched row, never filtered.

1. **P1-P3 ADO.NET** (SqlServer, PostgreSQL, MySQL), one PR each: `Outbox/OutboxMessage.cs` (property), `Outbox/OutboxStoreADO.cs` (INSERT column and parameter; the reader that builds `new OutboxMessage` maps the column; PostgreSQL's explicit SELECT list in `GetPendingMessagesAsync` gains it; SqlServer and MySQL use `SELECT *` but still need the reader line), `Scripts/000_CreateAllTables.sql`, `Scripts/001_CreateOutboxMessagesTable.sql`, PublicAPI, manifest, the shared schema file (`tests/Encina.TestInfrastructure/Schemas/{SqlServer,PostgreSql,MySql}Schema.cs`), `tests/Encina.BenchmarkTests/Encina.ADO.Benchmarks/Infrastructure/AdoSchemaBuilder.cs`, the package's `OutboxAtomicityTests.cs` DDL, and the package's `tests/Encina.IntegrationTests/ADO/<Database>/Outbox/OutboxStoreADOTests.cs` (its custom-table `CREATE TABLE {customTableName}` DDL, which fails once the INSERT names the column; the round-trip test goes in this file, shared `[Collection]`); SqlServer also `OutboxStoreADORequeueTransactionTests.cs` DDL. At most 11 files.
2. **P4-P6 Dapper**, after the ADO PR of the same database: same list with `OutboxStoreDapper.cs` (PostgreSQL lists columns), `DapperSchemaBuilder.cs` and the package's `Dapper/<Database>/Outbox/OutboxStoreDapperTests.cs` (custom-table DDL and round-trip test); SqlServer also `DapperStoreEnlistmentTests.cs` DDL. Re-check every requeue and fetch query of each store for an explicit column list.
3. **P7 EF Core**: `OutboxMessage.cs`, `OutboxMessageConfiguration.cs`, PublicAPI, manifest, `EFCoreSchema.cs` if it declares the table, integration test for the three databases.
4. **P8 MongoDB**: `OutboxMessage.cs` (`[BsonIgnoreIfNull]`), `OutboxStoreMongoDB.cs` (`AddAsync` copies fields by name when it converts a foreign message), PublicAPI, manifest, integration test.
5. **PR C, the contract**: `IOutboxMessage.cs` gains the property; same PR for the other implementers: `FakeOutboxMessage.cs` (and its `Clone`), `FakeOutboxStore.cs` (`AddAsync` copies by name), `FakeOutboxMessageFactory.cs` unchanged, `Encina.Testing.Bogus/OutboxMessageFaker.cs`, `Encina.Testing.FsCheck/ArbitraryMessages.cs`, the test implementers `TestOutboxMessage` (`OutboxOrchestratorTests.cs`), `PendingMessage` (`RetryAfterCeilingProperties.cs`), the two `BenchmarkEntityFactory.cs` files. Files: 10 source and test files plus PublicAPI ×3 and a contract test = 14; manifests move to PR D1 if the limit is reached. `InstrumentedOutboxStore` passes the message through and is unchanged.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #126 Phase 2. Message factories do not change: the property is assigned after Create.
TASK: One provider package per PR (P1-P8), then the interface member and every non-provider implementer (C).
KEY RULES: nullable column; no ALTER scripts; both script files; every real SELECT and INSERT column list; tests
create their own schema, so update every test DDL for the package; integration tests assert the value round-trips
through AddAsync and GetPendingMessagesAsync, including null.
REFERENCE FILES: src/Encina.ADO.PostgreSQL/Outbox/OutboxStoreADO.cs, src/Encina.Dapper.PostgreSQL/Outbox/OutboxStoreDapper.cs,
src/Encina.Testing.Fakes/Stores/FakeOutboxStore.cs, docs/plans/outbox-partition-key-implementation-plan-1254.md
```

</details>

### Phase 3: Write paths, processor and configuration (PRs D1, D2, D3)

<details>
<summary><strong>Tasks</strong></summary>

**D1, write paths** (merging it alone stamps deadlines that nothing enforces yet; D2 follows):

1. `OutboxOptions.cs`: `TimeSpan? DefaultTimeToLive` (positive or null), `ExpiredMessageHandling ExpiredMessageHandling`.
2. `OutboxOrchestrator.AddAsync` and `OutboxWriter.WriteAsync`: resolve and assign after `Create`; a resolver `Left` is returned and nothing is stored. `OutboxWriter` and `TransactionalOutboxPipelineBehavior` receive the options as an **optional** trailing parameter, so the existing `new OutboxWriter(...)` test callers keep compiling.

**D2, processor side**:

3. `Outbox/OutboxExpiredMessageHandler.cs` (new, internal): for `MoveToDeadLetter` capture first (source `Outbox`, keyed by the message id); a capture `Left` for which `DeadLetterSourceCapture.IsRetryable` is true gives the `StoreError` outcome and leaves the row pending; a non-retryable rejection records the terminal state anyway, as `ExhaustAsync` does. A `Left` from `MarkAsExhaustedAsync` gives `StoreError`.
4. `OutboxBatchProcessor.cs`: check before `Type.GetType`, no publish; `OutboxBatchResult` gains `int Expired = 0` (defaulted, so the existing test constructions compile), included in `Total` and `NotDelivered`. This matters: `OutboxProcessorBase` returns before `SaveChangesAsync` when `Total == 0`, so an all-expired batch would otherwise never be saved on a staging store (EF Core).
5. `Diagnostics/OutboxProcessorMetrics.cs`: `RecordBatch` records the expired outcome (`RecordUnsavedBatch` uses `Total`).
6. `MessagingServiceCollectionExtensions.cs`: startup failure for `MoveToDeadLetter` without the dead letter queue and `IntegrateWithOutbox`; DI test with `ValidateOnBuild` and `ValidateScopes`.
7. Tests: unit with `FakeTimeProvider`, including an all-expired batch through `OutboxProcessorBase` that asserts `SaveChangesAsync` was called, and both capture failure kinds.

**D3, integration only**:

8. One shared scenario (expired message not published, handled as configured, state saved) called from one outbox test class per provider: 11 files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #126 Phase 3, after PR C.
TASK: D1 resolve at write; D2 check before publish, apply the handling, count, validate configuration; D3 scenario.
KEY RULES: with no declaration behaviour is unchanged; a store Left is never success; a retryable capture Left keeps the
row pending, a non-retryable one still records the terminal state (DeadLetterSourceCapture.IsRetryable); Expired counts
in Total; CRAP <= 10 on changed methods (the handler lives in its own class for that reason); error codes only.
REFERENCE FILES: src/Encina.Messaging/Outbox/OutboxBatchProcessor.cs, src/Encina.Messaging/Outbox/OutboxWriter.cs,
src/Encina.Messaging/DeadLetter/DeadLetterSourceCapture.cs
```

</details>

### Phase 4: Cross-cutting integration: CDC and inbound (PRs E and F)

<details>
<summary><strong>Tasks</strong></summary>

1. **PR E, CDC**: `src/Encina.Cdc/Messaging/OutboxCdcHandler.cs` reads `expiresAtUtc` or `ExpiresAtUtc` and does not publish an expired row; optional `TimeProvider` constructor parameter; it returns `Right` and leaves the row to the processor, which applies the handling (choice 13; the documentation states the processor is required for it). An unreadable value is `Left`. `CdcMessagingLog.cs` gains EventId 11894 (re-check it is free). The handler's property lookup is camelCase or PascalCase only: a lower-case PostgreSQL column name is not matched today for `processedAtUtc` either; the PR tests it and files a bug if confirmed.
2. **PR F, inbound**: `Expiration/MessageExpirationPipelineBehavior.cs` (choice 8), `InboxOptions.RejectExpiredMessages` (requires the Inbox under choice 8 option A; documented), registration before `InboxPipelineBehavior`, ordering test, two-tenant test is not needed (the deadline is in the message).
3. Replay: a dead-lettered expired notification replayed by an operator is published, because the replay does not go through the outbox row; the documentation states it.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: issue #126 Phase 4. CDC is a second publish path of outbox rows.
TASK: PR E (CDC check) and PR F (inbound behaviour).
KEY RULES: TimeProvider; fail closed on an unreadable deadline; no payload or EncinaError.Message in logs;
a category must be set where the error is created (ADR-062).
REFERENCE FILES: src/Encina.Cdc/Messaging/OutboxCdcHandler.cs, src/Encina.Messaging/Inbox/InboxPipelineBehavior.cs
```

</details>

### Phase 5: Observability (PR G)

<details>
<summary><strong>Tasks</strong></summary>

1. Register `MessagingExpiration = (14050, 14099)` in `src/Encina/Diagnostics/EventIdRanges.cs` with its registry row, PublicAPI line and `AssemblyRanges` entry.
2. `Diagnostics/MessageExpirationLog.cs`: 14050 outbox message expired (Warning: id, type, deadline), 14051 expired message dead-lettered (Information), 14052 expired outcome not recorded (Error, error code), 14053 inbound request refused as expired (Warning).
3. `Diagnostics/MessageExpirationMetrics.cs`: `encina.messaging.messages.expired` (tags `pattern`, `handling`) and histogram `encina.messaging.message.age` in seconds, on the `Encina.Messaging` meter; tenant tag only when tenancy is on (ADR-054 D3, D4). The issue's underscore names are not used.
4. `OutboxActivitySource`: expired status tag.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: issue #126 Phase 5. Check 14050-14099 is still free (EventIdRanges.cs, registry, docs/plans, open PR diffs).
TASK: Register the range; add log class, metrics and activity tag; call them from the handler and behaviour.
KEY RULES: ADR-021, ADR-054; [LoggerMessage]; pack ids sequentially.
REFERENCE FILES: src/Encina.Messaging/Diagnostics/OutboxProcessorMetrics.cs, src/Encina/Diagnostics/EventIdRanges.cs
```

</details>

### Phase 6: Testing closure and documentation (PR H)

<details>
<summary><strong>Tasks</strong></summary>

1. Load and benchmark justification files (one nullable comparison per message; no new shared state).
2. Documentation: XML docs, `Encina.Messaging` README, provider README note on the new column, `docs/features/message-expiration.md`, `docs/INVENTORY.md`, `ROADMAP.md` if listed, release notes, fragment `changelog.d/126-message-ttl.added.md`. No ADR unless the maintainer chooses choice 5 option B or choice 9 option C.
3. Follow-up issue files for scheduled-message TTL and broker-native TTL (choice 9).
4. Verify: Release build with 0 warnings, per-flag measurement, CRAP table.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: issue #126 Phase 6.
TASK: Justification files, documentation, changelog fragment, follow-up issue files.
KEY RULES: docs through docs-writer; no hand-typed coverage figures.
REFERENCE FILES: AGENTS.md sections 9 and 11
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Requirement | How this feature meets it |
|----------|-------------|---------------------------|
| Message Expiration (EIP) | An expired message is not delivered and may go to a dead letter channel | Choices 4 to 7 |
| Azure Service Bus TTL | Absolute expiry stamped at enqueue; optional dead lettering | Choices 2 and 7 |
| RabbitMQ TTL, NServiceBus `TimeToBeReceived` | Per-message or per-type lifetime | Choice 1 |
| ADR-062, ADR-054, ADR-021 | Error category, metrics, EventIds | Phases 4 and 5 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `OutboxBatchProcessor` | `src/Encina.Messaging/Outbox/` | The single processing cycle gets the check |
| `IOutboxStore.MarkAsExhaustedAsync` | same | Terminal state |
| `DeadLetterSourceCapture` | `src/Encina.Messaging/DeadLetter/` | Dead lettering with the `Outbox` source |
| `OutboxOrchestrator`, `OutboxWriter` | `src/Encina.Messaging/Outbox/` | The two write paths |
| `OutboxCdcHandler` | `src/Encina.Cdc/Messaging/` | Second publish path |
| `TimeProvider` | injected throughout | Deadline comparison |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | `MessagingExpiration` = **14050-14099** (14050-14053 used) | 13000-13999 full; no claim of 14000-14999 found in `EventIdRanges.cs`, the block registry, `docs/plans` or open PR diffs on 2026-12-07. 14000-14049 belongs to the #124 plan |
| `Encina.Cdc` | **11894** inside `Cdc` (11800-11899) | Used on main up to 11853; the registry reserves 11854-11891 (#2393, #634, #635, #636 and follow-ups); #3999 holds 11892-11893 (written as 4892-4893); 11894-11899 are spare, no claim found on 2026-12-08 |

### Per-file coverage targets

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|-----:|------:|---------:|---------:|------------:|---------------|
| `TimeToLiveAttribute.cs` | 100 | 80 | 0 | 0 | 0 | Validated setters |
| `IExpirableMessage.cs`, enum, error codes | 0 | 0 | 0 | 0 | 0 | No executable code |
| `MessageExpirationResolver.cs` | 100 | 0 | 0 | 90 | 60 | Internal pure logic; raise guard if visible to `Encina.GuardTests` |
| `OutboxExpiredMessageHandler.cs` | 95 | 0 | 0 | 0 | 70 | Internal; reached by unit and integration scenarios |
| `OutboxOptions.cs` | 95 | 40 | 0 | 0 | 0 | Current targets |
| `OutboxOrchestrator.cs` | 95 | 85 | 0 | 0 | 85 | Current targets |
| `OutboxWriter.cs` | 95 | 35 | 95 | 95 | 95 | Current targets |
| `TransactionalOutboxPipelineBehavior.cs` | 95 | 20 | 90 | 90 | 90 | Current targets |
| `OutboxBatchProcessor.cs` | 99 | 15 | 0 | 0 | 80 | Current targets |
| `OutboxStoreADO.cs` ×3 | 0 | 7 (PostgreSQL 9) | 0 | 0 | 92 | Current targets |
| `OutboxStoreDapper.cs` ×3 | 0 | 10 | 0 | 0 | 92 | Current targets |
| `OutboxStoreEF.cs` (unchanged, behaviour covered) | 95 | 50 | 45 | 40 | 92 | Current targets |
| `OutboxStoreMongoDB.cs` | 100 | 10 | 80 | 0 | 92 | Current targets |
| Provider `OutboxMessage.cs` ×8 | 0 | 0 | 0 | 0 | 90 | One auto property proven by the round trip |
| `FakeOutboxStore.cs` | 98 | 38 | 85 | 40 | 0 | Current targets |
| `OutboxCdcHandler.cs` | 80 | 25 | 0 | 0 | 70 | Raised from 65 and 15 by the new tests |
| `MessageExpirationPipelineBehavior.cs` | 100 | 80 | 40 | 0 | 60 | Small behaviour with guarded constructor |
| `OutboxProcessorMetrics.cs` | 90 | 0 | 0 | 0 | 0 | Current target; internal wrapper |
| `MessageExpirationMetrics.cs` | 90 | 0 | 0 | 0 | 0 | Internal wrapper asserted by a meter listener |
| `MessageExpirationLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated partials |

Guard tests (`tests/Encina.GuardTests` only): `TimeToLiveAttribute` negative parts, behaviour and CDC handler constructors (null `TimeProvider` accepted), `OutboxOptions.DefaultTimeToLive` zero or negative.

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production, new | 9 | Expiration folder (5), handler, behaviour, log, metrics |
| Production, modified | ~35 | 8 provider packages (message, store, scripts), core outbox, CDC, testing packages |
| Tests and test schemas | ~35 | includes shared schemas, benchmark builders, test doubles |
| Metadata and docs | ~35 | PublicAPI, manifests, README, guide, changelog |

### Pull request split

| PR | Content | Files (max) |
|----|---------|-------------|
| A | Phase 1 | 11 |
| P1-P8 | One provider package each | 11 |
| C | Interface member and non-provider implementers | 15 |
| D1 | Write paths: 4 production files, PublicAPI, manifest, 2 unit, 1 guard test | 9 |
| D2 | Processor side: 4 production files, manifest, 3 unit, 1 DI test | 9 |
| D3 | Integration scenario: 1 shared file and 10 provider classes | 11 |
| E, F | CDC; inbound behaviour | 8 each |
| G | Observability | 10 |
| H | Documentation | 9 |

Each stays under 15 files and 1500 lines. P1-P8 add a property and column nobody assigns yet, so `main` builds and behaves as before after every merge.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
Encina pre-1.0, net11.0, C# 14, nullable, no backward compatibility. Issue #126 adds message validity deadlines.
It is not the purge of #1200 and not retention.

IMPLEMENTATION OVERVIEW:
A: IExpirableMessage, [TimeToLive], handling enum, resolver. P1-P8: ExpiresAtUtc column per provider.
C: IOutboxMessage member and other implementers. D1: write paths. D2: processor check, handling, counts, DI
validation. D3: 10-provider scenario.
E: CDC check. F: inbound behaviour. G: EventIds 14050-14099, metrics. H: docs.

KEY PATTERNS:
Opt-in; TimeProvider; expired when now >= ExpiresAtUtc; terminal state through MarkAsExhaustedAsync with the code
outbox.message_expired; capture before marking; a Left is never success; no payload or error message in telemetry.

REFERENCE FILES:
docs/plans/message-ttl-expiration-implementation-plan-126.md, src/Encina.Messaging/Outbox/,
src/Encina.Cdc/Messaging/OutboxCdcHandler.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | The deadline is read from the fetched row; the pending-outbox cache plan (#700) caches rows that carry it |
| 2 | OpenTelemetry | ✅ | Counter, histogram, activity tag |
| 3 | Structured Logging | ✅ | EventIds 14050-14053 and 11894 |
| 4 | Health Checks | ❌ | No new dependency; expired rows appear in the exhausted count the outbox health check already reads |
| 5 | Validation | ✅ | Attribute values, options, UTC deadlines, startup checks |
| 6 | Resilience | ✅ | A retry is never published after the deadline; the expired error is non-transient |
| 7 | Distributed Locks | ❌ | No new processor; concurrency between processors is [#713](https://github.com/dlrivada/Encina/issues/713) |
| 8 | Transactions | ✅ | The deadline is written with the row inside the business transaction |
| 9 | Idempotency | ✅ | Dead letter capture stays idempotent on the message id; the inbound check precedes the inbox |
| 10 | Multi-Tenancy | ⏭️ | Outbox tenant column is [#737](https://github.com/dlrivada/Encina/issues/737); per-tenant TTL waits for it (no issue yet; add a note there) |
| 11 | Module Isolation | ❌ | The deadline is a property of the message, not of a module |
| 12 | Audit Trail | ❌ | Expiry is an operational outcome recorded in the row, the dead letter and the logs |

---

## Prerequisites & Dependencies

| Issue | Relation | Notes |
|-------|----------|-------|
| [#1254](https://github.com/dlrivada/Encina/issues/1254), [#737](https://github.com/dlrivada/Encina/issues/737), [#1164](https://github.com/dlrivada/Encina/issues/1164) | Change the same outbox table and column lists | No logical dependency; rebase order matters |
| [#1200](https://github.com/dlrivada/Encina/issues/1200) | Related | Purge of processed rows; it does not remove expired (exhausted) rows |
| [#1221](https://github.com/dlrivada/Encina/issues/1221) | Related | Type names; the expiry check runs before type resolution |
| [#583](https://github.com/dlrivada/Encina/issues/583), [#1991](https://github.com/dlrivada/Encina/issues/1991) | Done | Dead letter stores and source wiring |
| [#253](https://github.com/dlrivada/Encina/issues/253) | Related | Transport-level timing; native TTL belongs near it |

---

## Next Steps

1. At pick-up, re-check the choices against today's code and ask the maintainer Dilemmas 1 to 10 and 13; record the answers in `## Maintainer Decisions`, then run `check-plan.ps1` without `-Draft`.
2. Agree the merge order with the other outbox column plans.
3. Start PR A (depends on choices 1 and 6 only).
4. Re-check ids 14050-14099 and 11894 before PRs E and G.
