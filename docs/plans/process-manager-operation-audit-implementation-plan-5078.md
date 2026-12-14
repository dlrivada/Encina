# Implementation Plan: Process Manager Lifecycle in the Operation Audit Store

> **Issue**: [#5078](https://github.com/dlrivada/Encina/issues/5078)
> **Type**: Feature
> **Complexity**: Medium (7 phases, no database provider of its own, 41 distinct files in 5 pull requests of at most 13 files each)
> **Estimated Scope**: ~700 lines of production code + ~1,600 lines of tests + ~500 lines of manifests, registry and documentation (about 3,300 lines in total, the sum of the pull request table)

---

## Summary

Write one operation audit entry (`IOperationAuditStore`, ADR-036 decision 2) for each status change of a process of `Encina.ProcessManager`: started, completed, failed, cancelled. Plan #392 records each step in the process's own step list (the process audit trail) and defers the operation audit of ADR-036 (its matrix item 12, `docs/plans/process-manager-implementation-plan-392.md` line 706); the operation audit store is the cross-system compliance record (ADR-018, function 12). The reference application handles health data (SPEC-002), where a process (for example a care episode) is a record that an auditor asks about.

**What exists today** (checked on `origin/main` at `149a32876`, 2026-12-11):

- There is no `Encina.ProcessManager` package and no `ProcessManager` type in `src/` (`git grep -il ProcessManager origin/main -- src` returns nothing). The package is designed by plans #392 (core), #317 (Marten and commands) and #296 (decision-driven definitions), all merged as plans, none implemented. This feature is **blocked by #392** (its issue says so): every Process Manager name below (`ProcessStatus`, `ProcessId`, `ProcessManagerRoutingHandler<TEvent>`, `ProcessManagerOptions`, `IProcessManagerStore.SaveAsync`) is the name that plan fixes, not code that can be read today. Phase 2 starts by re-reading the merged code.
- `IOperationAuditStore` (`src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs`) has `RecordAsync(OperationAuditEntry, CancellationToken)` returning `ValueTask<Either<EncinaError, Unit>>`, and the queries `GetByEntityAsync`, `GetByUserAsync`, `GetByCorrelationIdAsync`, `QueryAsync` and `PurgeEntriesAsync`. Implementations exist for the database providers: `OperationAuditStoreADO` (SqlServer, PostgreSQL, MySQL), `OperationAuditStoreDapper` (same three), `OperationAuditStoreEF`, `OperationAuditStoreMongoDB`, plus `InMemoryOperationAuditStore` (`src/Encina.ADO.*/Auditing/`, `src/Encina.Dapper.*/Auditing/`, `src/Encina.EntityFrameworkCore/Auditing/`, `src/Encina.MongoDB/Auditing/`).
- **The dependency direction is the same problem as the saga audit (#750)**: `Encina.Security.Audit` references `Encina.Messaging`, `Encina.DomainModeling` and `Encina` (`src/Encina.Security.Audit/Encina.Security.Audit.csproj`), and `Encina.ProcessManager` references only `Encina` core (plan #392, Phase 1 task 1). `Encina.ProcessManager` cannot reference `Encina.Security.Audit` without pulling the messaging and domain-modeling assemblies into every host that uses a process manager, so the package owns a small sink (`IProcessLifecycleAuditSink`, resolved optionally) and an adapter writes through `IOperationAuditStore` (Design Choice 2 decides where the adapter lives). The saga precedent is `docs/plans/saga-audit-implementation-plan-750.md` (merged); this plan reuses its facts and cites them where they apply.
- The audit stores are **not idempotent on a duplicate id**: `InMemoryOperationAuditStore.RecordAsync` upserts (`_entries.TryAdd`, else `_entries[entry.Id] = entry`), but the ADO.NET store runs a plain `INSERT INTO` (`src/Encina.ADO.PostgreSQL/Auditing/OperationAuditStoreADO.cs` line 61) and the MongoDB store `InsertOneAsync` (`src/Encina.MongoDB/Auditing/OperationAuditStoreMongoDB.cs` line 66); plan #750 (Design Choice 7) verified the same for Dapper and EF Core. The interface only says implementations "should handle duplicate IDs gracefully (e.g., update or reject)". A deterministic entry id therefore does not by itself make a repeated write one entry; Design Choice 3 is about this.

**Correction to the issue text**: the issue says "`IOperationAuditStore.RecordAsync` documents that implementations handle duplicate ids gracefully (update or reject)". The documentation says "should", and eight of the ten stores (the in-memory store upserts, the Marten store appends) reject a duplicate with the same generic store error as any other failure, so the adapter cannot tell a duplicate from a real failure (above). The plan departs from the issue text in five more places, each decided in a Design Choice: (1) no no-op default sink is registered (the issue says "a no-op default"; a registered default would block the adapter and defeat the startup check, Design Choice 11); (2) the entry id hashes the process id, the new status and a retry discriminator (the idempotency key when there is one, else the process start time), not "process type, tenant, new status and idempotency key" (Design Choice 3); (3) the issue's table says "No span", the plan adds one tag on the existing `handle_event` span (Phase 5); (4) the counter gains a third tag `outcome` (`recorded`, `duplicate`, `failed`) next to the issue's `process_type` and `status`; (5) the issue marks Resilience as deferred, the plan marks it not applicable (the publisher retries the returned `Left`).

**Scope**: the sink contract, the option `AuditLifecycle` and its startup check, the shared auditor called by the routing handler, the adapter and its registration, one counter, four log messages, tests, documentation. **Not in scope**: the process's own step list (plan #392), the read audit of the dashboard, the entity-change history (`IAuditLogStore`, #1778), module scoping (#747).

**Open Dilemmas for the maintainer** (all recommended, pending): D1 write order versus the save, D2 where the adapter lives, D3 entry identity and repeated writes, D4 how the entry names the process, D5 the audit outcome of a cancelled process (`Success` recommended; `Failure` wins where an auditor reads failures as "did not reach its goal").

**Affected packages**: `Encina.ProcessManager` (sink, event record, option, validation, emission), `Encina.Security.Audit` (adapter and registration, where Design Choice 2 puts it), `Encina` (the `EventIdRanges.cs` registration only).

**Provider category**: none of its own. The adapter has no provider-specific code, so the 10 database providers are covered by the existing operation audit stores; the plan adds no store and no SQL (Provider Matrix below).

**Related**: #392 (blocks this issue), #317 and #296 (add commands and decisions that change status through the same save, so they inherit the emission), #750 (saga precedent; its Dilemma D1 on the adapter location is the same question), #4997 (denial audit, `docs/plans/tenant-boundary-audit-implementation-plan-4997.md` on branch `origin/docs/plan-4997-tenant-boundary-audit`; its volume bound is Design Choice 9 here).

---

## Design Choices

<details>
<summary><strong>1. When the entry is written relative to the process save (Dilemma D1)</strong></summary>

Evidence: `IProcessManagerStore.SaveAsync` commits by itself on every provider (plan #392, Design Choice 8, recommended A) and the operation audit stores write on their own connection: `OperationAuditStoreADO` and `OperationAuditStoreDapper` receive only an `IDbConnection` and no transaction accessor, `OperationAuditStoreEF` calls `SaveChangesAsync` itself, `OperationAuditStoreMongoDB` has no session accessor (plan #750, Design Choice 2, where the same files were read). So the two writes share no transaction. A duplicate delivery of an already recorded `(idempotency key, step ordinal)` pair returns `Right(Unit)` from `SaveAsync` without applying the snapshot (plan #392, Phase 1 task 6), so the handler cannot tell a repeated save from a first one.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Write ahead and await, then save** | Every applied status change has an entry: no change goes unaudited | A version conflict (`processmanager.concurrency_conflict`) or a failed save after the write leaves an entry for a change that did not happen; the publisher's retry writes the entry again |
| **B) Save, then write and await** | An entry never describes a change that was not saved | If the process stops between the two, the change is applied and unaudited, and stays so: a redelivery loads the already changed process, sees no status change and writes nothing (an unlisted cost of B) |

### Chosen Option: **A — Write ahead, then save** (recommended, pending the maintainer)

### Rationale

- A wins in regulated deployments, where an unaudited change is the unacceptable case and the process is health-care evidence (SPEC-002); it is the order ADR-058 D17 chose for administration commands (the audit is written ahead and awaited; an audit failure fails the command). B wins where a phantom entry is the unacceptable case, for example when the audit trail is read as proof that a change happened.
- Cost of the recommendation in the losing scenario: a conflicted or failed save leaves an entry whose change was not applied; the entry carries `process_started_at` and the new status, and the retry that applies the change finds it (Design Choice 3 keeps it one entry).
- In both options the repeated write must not fail or duplicate; Design Choice 3 owns that.
- **Class:** Dilemma

</details>

<details>
<summary><strong>2. Where the adapter over `IOperationAuditStore` lives (Dilemma D2)</strong></summary>

The issue says the answer follows the maintainer's answer to Dilemma D1 of plan #750, the same dependency question. Plan #750 recommends A (an adapter in `Encina.Security.Audit`); this plan states the options for the Process Manager and asks that one answer cover both patterns.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ProcessLifecycleAuditSink` (internal) in `Encina.Security.Audit`, registered by `AddEncinaAudit()` with `TryAddScoped`; the audit project gains a `ProjectReference` to `Encina.ProcessManager`** | No new package; a host that calls `AddEncinaAudit` gets the adapter; the same shape as the saga adapter of #750 | Every host that uses `Encina.Security.Audit` restores `Encina.ProcessManager`, whether it uses a process manager or not (pay-for-what-you-use cost is one small assembly); `Encina.Security.Audit` grows a reference per audited pattern |
| **B) The adapter in `Encina.ProcessManager`, which references `Encina.Security.Audit`** | The audit dependency sits with the pattern that wants it | Every process manager host restores `Encina.Security.Audit`, `Encina.Messaging` and `Encina.DomainModeling`, which breaks "references only `Encina` core" (plan #392) |
| **C) A new package `Encina.ProcessManager.Audit` referencing both** | Neither package gains a reference; pay-for-what-you-use is exact | One more package, README, manifest and registration call (`AddEncinaProcessManagerAudit()`) to forget |

### Chosen Option: **A — Adapter in `Encina.Security.Audit`** (recommended, pending the maintainer)

### Rationale

- A wins on the same ground as #750: a single answer for the family, the least new surface, and `AddEncinaAudit()` as the one call that turns audit on. C wins if the maintainer prefers that `Encina.Security.Audit` never references a pattern package (when several patterns, such as the outbox of #749 and the DLQ adapter of #2013, would each add a reference). B is the weakest: it removes the property that makes the sink necessary.
- The sink contract and the optional resolution are the same in all three options, so Phases 1 and 2 do not depend on the answer; only Phase 3's project placement does.
- **Class:** Dilemma

</details>

<details>
<summary><strong>3. Entry identity and a repeated write (Dilemma D3)</strong></summary>

The issue wants one entry per change through a deterministic id derived from process type, tenant, new status and the event's idempotency key. Two facts break that as written: the id would be the same on a retry, so a plain-insert store (Summary) turns the retry's write into the generic store `Left` forever (a poison event under Design Choice 6); and `IRequestContext.IdempotencyKey` is optional (`string? IdempotencyKey`, `src/Encina/Abstractions/IRequestContext.cs`), so an event with no key has nothing to derive from. The status machine gives a better natural key: a process starts once and ends once (a status change on a terminal process returns `processmanager.invalid_status`, plan #392 Phase 1 task 5), so `(process, new status)` is unique, and `StartedAtUtc` of the snapshot separates a process re-created after `PurgeCompletedAsync`.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A random `Guid` per entry; duplicates distinguishable by the metadata (`process_ref`, `new_status`, `process_started_at`)** | A retry never fails because of the audit; no store change | A retry of the same change can write two entries (at-least-once audit); consumers deduplicate on the metadata |
| **B) A deterministic `Guid` (SHA-256 over the length-prefixed process id (tenant, process type, correlation key), the new status and the retry discriminator, first 16 bytes), and before writing the adapter reads `GetByEntityAsync(EntityType, EntityId)` and treats an entry whose `Id` equals the derived id as already recorded (success, no write). The id also hashes a retry discriminator: the event's idempotency key when there is one, else the ticks of the process start time** | Exactly one entry per change on every store with no store change; the primary key is the backstop when two redeliveries race (one gets a duplicate `Left` and its retry finds the entry); with a key the id is stable across attempts, so the comparison and the key agree | One extra read per lifecycle change (at most two per process); the id hashes the correlation key (a pseudonym of a low-entropy key is guessable by whoever holds candidate keys, so the id is not anonymous) |
| **C) The deterministic id of B and `RecordAsync` made insert-or-ignore in all eight persistent stores** | Exactly-once with no read | Changes the behavior of eight store implementations and their tests, outside this feature (a separate issue would own it) |

### Chosen Option: **B — Deterministic id and a read before the write** (recommended, pending the maintainer)

### Rationale

- B wins because it is correct with the stores as they are and gives one entry per change; the extra read is rare (lifecycle changes, not events). A wins where the audit store cannot be read by the process's identity or its latency matters more than duplicates (it is the #750 recommendation; the maintainer's answer there should be one answer for both patterns). C wins if the maintainer wants insert-or-ignore as the audit contract and accepts the eight-store change.
- Cost of the recommendation in the losing scenario: a read permission on the audit store for the adapter; a pseudonymous id derived from the correlation key.
- Timestamps come from the event, which takes them from `TimeProvider` (`AGENTS.md` section 3).
- **What B guarantees, per store**: on the eight stores with a primary key (ADO.NET 3, Dapper 3, EF Core, MongoDB) one entry per change, with the key as the backstop for a race. `Encina.Audit.Marten` (`src/Encina.Audit.Marten/MartenOperationAuditStore.cs`, a tenth `IOperationAuditStore`) appends to an entity stream with no id uniqueness and reads async-projected read models that may lag, so there the guarantee is at-least-once: a redelivery right after the first write can append a duplicate, and consumers deduplicate on the metadata. The in-memory store upserts, so it is exactly-once.
- **The discriminator of the Started entry**: a terminal change loads `StartedAtUtc` from the store, so its id is stable across retries; a start builds a new snapshot (plan #392 Phase 3 task 2), so `StartedAtUtc` can differ between a failed attempt and its retry. The discriminator hashed into the id is therefore the event's idempotency key when there is one (`ProcessLifecycleAuditEvent.IdempotencyKey`, taken by the auditor from `IRequestContext.IdempotencyKey`), else the ticks of `ProcessStartedAtUtc`; the key is hashed, never stored raw (a key can carry a business value). The read-before-write compares `entry.Id` with the derived id for every action, so one rule covers the keyed case, the changed-start-time case and terminal entries, and `process_started_at` stays metadata only (no comparison on a value that each store returns in a different type). Without a key a conflicted write-ahead retry (D1 A) can leave two Started entries (a new start time gives a new id), an accepted residual duplicate that the metadata exposes.
- **Class:** Dilemma

</details>

<details>
<summary><strong>4. How the entry names the process (Dilemma D4)</strong></summary>

The issue forbids the correlation key in an entry, and an `OperationAuditEntry` without an entity reference cannot answer "what happened to process X" (`EntityId` is the query key of `GetByEntityAsync`). The process id is `(TenantId, ProcessType, CorrelationKey)` (plan #392, Design Choice 4); the correlation key is the business key (an order number, a care-episode id) and is exactly what an auditor asks about.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `EntityType = "ProcessManager"`, `EntityId` = an opaque reference: lowercase hex of the first 16 bytes of SHA-256 over the length-prefixed form of the process id** | Entries of one process share a reference; an auditor who knows the key computes the reference with a documented tool; the key itself is never stored | The reference is guessable from a low-entropy key by anyone who can read the audit store and holds candidate keys; an auditor needs the documented derivation |
| **B) `EntityId` null; the entry carries only process type, status and tenant** | No derivative of the key at all | Entries of one process cannot be joined; "where did this process fail" is unanswerable from the store |
| **C) The reference is an HMAC-SHA-256 under a configured secret (`ProcessManagerOptions.AuditReferenceKey`)** | Not guessable without the secret | A new secret option to protect (`[JsonIgnore]`, `ToString()` override, #851), rotate and lose; the entries of a deployment become unreadable if the key is lost |

### Chosen Option: **A — Opaque SHA-256 reference** (recommended, pending the maintainer)

### Rationale

- A wins for most deployments: the key is not in the store, the join works, and the audit store already has the access control that protects the rest of the trail. C wins in a deployment where the audit store is read by people who must not be able to confirm a candidate key (then B or C; B if they must not even join entries). The reference is also the `EntityId` the adapter reads in Design Choice 3, so a change here changes that read.
- The process type is not personal data and goes in `Metadata` (`process_type`) and the counter tag; the tenant goes in `OperationAuditEntry.TenantId`.
- **Class:** Dilemma

</details>

<details>
<summary><strong>5. Which audit abstraction records the event</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IOperationAuditStore` (operation audit entries)** | The abstraction `AGENTS.md` section 6 names for operation audit; stores exist for the 10 providers | An entry needs a `CorrelationId`, `Action` and `EntityType` |
| **B) `IAuditLogStore` (entity change history)** | None for this purpose | It records entity changes, not operations; #1778 renames it |

### Chosen Option: **A — `IOperationAuditStore`**

### Rationale

- **Class:** Settled
- **Settled by:** `AGENTS.md` section 6, function 12 (`IOperationAuditStore`, `IEntityChangeAuditStore`, `IReadAuditStore`); ADR-036 decision 2 (operation audit); the issue itself.
- The member-by-member sub-decisions of the mapping below are registered as Design Choice 13.
- Mapping to `OperationAuditEntry` (`src/Encina.Security.Audit/OperationAuditEntry.cs`): `Action` = `ProcessManager.<Started|Completed|Failed|Cancelled>`, `EntityType` = `ProcessManager`, `EntityId` = the reference of Design Choice 4, `TenantId` = the tenant of the process id (null when it is the reserved `default` segment of a single-tenant host), `CorrelationId` = `IRequestContext.CorrelationId` of the ambient context, or the reference when there is none (an event handled outside a request) or when the ambient id contains the process's correlation key (ordinal containment; the ambient id is a free string that a caller may fill with a business key, so the reference replaces it; the check is a guard, not a guarantee for derived values, and neither value is decoded or logged), `Outcome` = `Success` for Started and Completed, `Failure` for Failed and, per Design Choice 14 (recommended `Success`, pending the maintainer), `Success` for Cancelled (`AuditOutcome` has `Success`, `Failure`, `Denied`, `Error`), `UserId` = the context's user id or null, `Metadata` = `process_type`, `previous_status`, `new_status`, `process_started_at` (ISO 8601 `O`), `error_code` or `exception_type` (never both).
- The required members: `Id` (Design Choice 3), `TimestampUtc` = `OccurredAtUtc.UtcDateTime`, `StartedAtUtc` and `CompletedAtUtc` = `OccurredAtUtc` (a change is instantaneous), all from the event. `ErrorMessage`, `IpAddress`, `UserAgent`, `RequestPayload`, `ResponsePayload` and `RequestPayloadHash` stay null; the process state (`StateJson`) is never copied.

</details>

<details>
<summary><strong>6. A sink failure fails the event handling</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `Left` from the sink is returned by the routing handler, so the publisher retries or dead-letters** | Nothing reports success when the audit failed | The caller sees an error although the process state may be saved (Design Choice 1 B) |
| **B) Log and continue** | The process is never affected by the audit | Swallows an error in background infrastructure |

### Chosen Option: **A — Return the `Left`**

### Rationale

- **Class:** Settled
- **Settled by:** `AGENTS.md` section 3 (errors are never swallowed in background infrastructure: a `Left` from a store inside a processor or orchestrator fails that operation); ADR-050 sub-decision 5; the same choice as plan #750, Design Choice 5. The audit is opt-in here (`AuditLifecycle`), so only an application that switched it on can see this failure.
- **Verified:** adversarial-reviewer 2026-12-14
- The error returned is the sink's own (`processmanager.audit_failed`, `ErrorCategory.Unavailable`, ADR-062), so the publisher can tell an audit failure from a store failure; the message names the code and the type only.

</details>

<details>
<summary><strong>7. What the entry records about errors</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The error code or the exception type only; never `EncinaError.Message`, never the correlation key, never the state** | Complies; no personal data in the audit trail | Less detail for the investigator |
| **B) The message and a state hash** | More detail | `EncinaError.Message` can carry personal data (#1259, #1274) |

### Chosen Option: **A — Code or exception type only**

### Rationale

- **Class:** Settled
- **Settled by:** `AGENTS.md` section 3 (`EncinaError.Message` never reaches logs, activity tags, health-check results or plaintext storage; an exception passed to a logger goes through `ForLogging()`); the issue.
- **Verified:** adversarial-reviewer 2026-12-14
- The failing status carries the code the manager passed to `Fail(string errorCode)` (plan #392, Phase 1 task 5). The auditor checks its shape (Phase 1 task 4) and applies to it the same ordinal containment guard as to the ambient `CorrelationId`: a code that contains the process's correlation key (for example `order-4711-failed` for the key `4711`) is replaced by the constant `processmanager.invalid_error_code`, so the key never reaches the store. The guard covers the key as a substring only; a derived value is not caught, and the guide says so.

</details>

<details>
<summary><strong>8. The audit write is awaited</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The handler awaits `RecordAsync` and uses its result** | The failure can be returned (Design Choice 6); no lost write | The handler waits for the audit store |
| **B) Fire and forget on a background queue** | The handler does not wait | A failure cannot be returned; a crash loses the entry; a new background loop to own |

### Chosen Option: **A — Awaited**

### Rationale

- **Class:** Settled
- **Settled by:** ADR-050 sub-decision 5 (the audit write is awaited and its failure fails the operation); `AGENTS.md` section 3.
- **Verified:** adversarial-reviewer 2026-12-14

</details>

<details>
<summary><strong>9. No volume bound on lifecycle entries</strong></summary>

Plan #4997 (Design Choices 9 and 13) asks the maintainer whether denial rows, which an anonymous client can trigger without limit, need a bound. The lifecycle case differs in kind.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No separate bound: the status machine and the publisher's retry limit bound the rows** | A process applies at most one Started and one terminal change (a change on a terminal process returns `processmanager.invalid_status`, plan #392 Phase 1 task 5). With an idempotency key every attempt of a change has the same id, so it is one entry. Without a key, each failed write-ahead attempt (D1 A) of a Started change can add one entry (a new start time gives a new id), so rows per process are bounded by the publisher's retry limit (for notifications published through the outbox, the `maxRetries` of `IOutboxStore.GetPendingMessagesAsync`, `src/Encina.Messaging/Outbox/IOutboxStore.cs` line 37) plus the one terminal entry; nothing to configure or flush | A host that starts millions of processes writes up to two million rows plus the keyless retry residue; retention of the audit store (`OperationAuditRetentionService`) is the control |
| **B) Rate limit or aggregate the entries** | A hard ceiling | Shared mutable state and a flush timer (the timer rules of `AGENTS.md` section 3); aggregation loses the per-process evidence the issue asks for |

### Chosen Option: **A — No separate bound**

### Rationale

- **Class:** Trivial
- **Settled by:** the status machine of plan #392 (Phase 1 task 5, `ProcessStatus` and `invalid_status`) and the existing retention of `src/Encina.Security.Audit/OperationAuditRetentionService.cs`; contrasted with the denial case of plan #4997, Design Choice 13.
- A repeated delivery with an idempotency key does not add rows (Design Choice 3); without a key the retry residue above applies.

</details>

<details>
<summary><strong>10. Emission point: one auditor called at every save of a status change</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An internal `ProcessLifecycleAuditor` (status compare, event build, sink call, counter, log) called at every site that saves a status change: `ProcessManagerRoutingHandler<TEvent>` around its `SaveAsync` (order per Design Choice 1), and the saves of #296 (the decision engine saves `Decision.Complete`/`Decision.Fail` itself, plan #296 lines 258-260) and #317 (the post-save step)** | One implementation of the rule; every writer of a status goes through it, so no terminal change goes unaudited | The #296 and #317 implementations must call it (Prerequisites); the handler gains a step; with no sink nothing is allocated |
| **A2) Only the routing handler records** | Smallest change | A terminal status saved by the #296 engine or the #317 post-save step is never audited, so "every lifecycle change writes one entry" fails for those flows |
| **B) `ProcessManagerBase<TState>.Start/Complete/Fail/Cancel` call the sink** | Closest to the change | The base class has no store, no async and no tenant context; a manager would call the sink before the process is saved |
| **C) A decorator over `IProcessManagerStore`** | Covers every writer of the store with no cooperation from the #296 and #317 implementers; one place | The store sees snapshots, so the decorator needs one extra read for the previous status and the request context through `IRequestContextAccessor`; the audit write would sit inside the store call, after the order of D1 is fixed by the store, not by the caller |

### Chosen Option: **A — One internal auditor, called at every save site**

### Rationale

- **Class:** Trivial
- **Settled by:** the single-emission-point precedent of plan #750 (Design Choice 4: the orchestrator is the single place that persists transitions) and the issue's acceptance criterion "Every lifecycle change writes one entry" (option A2 misses the saves of #296 and #317, and B has no store or context); the handler design of plan #392 (Phase 3 task 2) and the decision engine's own saves in plan #296 (lines 258-260). Option C also meets the criterion; A is chosen because the auditor can write ahead of the save at the caller's chosen order (D1) and needs no extra read.
- Events: Started (`NotStarted` to `InProgress`), Completed, Failed, Cancelled (`ProcessStatus` has `NotStarted`, `InProgress`, `Completed`, `Failed`, `Cancelled`). A step that changes no status writes nothing. A process created and completed by one event writes two entries (Started then Completed) in the order of Design Choice 1.

</details>

<details>
<summary><strong>11. Opt-in switch and startup validation</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ProcessManagerOptions.AuditLifecycle` (default false), checked by an order-independent startup check (an `IHostedService` that throws in `StartAsync`, as ADR-050 lines 100-106 prescribe): true while no `IProcessLifecycleAuditSink` is resolvable fails with a clear message. No default sink is registered; the auditor resolves the sink optionally** | The name in the issue and the example `AddEncinaProcessManager(o => o.AuditLifecycle = true)`; works in either registration order (a `TryAdd` default would block the adapter); fails fast | The requirement is the adapter (`AddEncinaAudit()`), not just a store: an application with its own `IOperationAuditStore` and no `AddEncinaAudit()` must register its own sink |
| **B) `MessagingConfiguration.UseProcessLifecycleAudit`** | Same naming as `UseSagaAudit` of #750 | `Encina.ProcessManager` has no `MessagingConfiguration`; the options class is where its switches live |

### Chosen Option: **A — `AuditLifecycle` on `ProcessManagerOptions`**

### Rationale

- **Class:** Trivial
- **Settled by:** `AGENTS.md` section 3 (every pattern optional, disabled by default; registration completeness with a `ValidateOnBuild` DI test); ADR-050 (requirements between modules are enforced by an order-independent startup check, and a `TryAdd` default never counts as satisfying the requirement; the closed list is amended with a row "Process Manager lifecycle audit requires an operation audit sink"); the options of plan #392 Phase 2 (`ProcessManagerOptions`).
- The in-memory audit store outside Development is already rejected by the audit-store row of the ADR-050 table, so this plan adds no second check for it.
- **Verified:** adversarial-reviewer 2026-12-14

</details>

<details>
<summary><strong>12. EventId slot</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A new field `ProcessManagerAudit = (14650, 14699)`, ids 14650-14653** | The slot is free on 2026-12-11 (absent from `EventIdRanges.cs`, `docs/engineering/eventid-block-registry.md`, `docs/plans` on `origin/main` and on every `origin/docs/plan-*` branch); plan #307 holds 14600-14649 (moved there from 14650-14699 on 2026-12-11), which is why this plan takes the next slot | A second range for `Encina.ProcessManager` (the assembly map takes a list) |
| **B) A second field `ProcessManagerAudit = (12290, 12299)` in the spare of the Process Manager family (a 10-id remainder, not a 50-id slot; plan #392; plan #296 line 35 says the next consumer of the family takes it, plan #128 lists it as spare)** | One family block; the issue text names it; four ids fit | Uses the family's only growth room (#317 and #296 each hold six ids with no reserve) |

### Chosen Option: **A — 14650-14699**

### Rationale

- **Class:** Settled
- **Settled by:** `AGENTS.md` section 7 (the next free 50-id slot of the area's current block; fill the unused tail first) and step 1 of `docs/engineering/eventid-block-registry.md` (take the first slot that neither the registry nor any plan claims; the registry page also says to search `docs/plans` for claims first). On 2026-12-14 every 50-id slot of 12200-13999 and of 14000-14649 is claimed by a plan on `origin/main` or an `origin/docs/plan-*` branch, so 14650-14699 is the first free one. The family spare 12290-12299 is a 10-id remainder inside a block four plans already claim, not a 50 or 100 id slot, so the procedure does not offer it. `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` maps an assembly to a list of ranges (`["Encina.Messaging"]` has six), so a second range for `Encina.ProcessManager` is allowed.
- Re-verify the slot when Phase 2 starts (the first phase that registers it) and take the next free 50-id slot if it was claimed meanwhile.

</details>

<details>
<summary><strong>13. Mapping of a lifecycle change to the entry members</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Outcome` = `Success` for Started and Completed and `Failure` for Failed (the outcome of Cancelled is Design Choice 14); `TenantId` null for the reserved `default` segment; `CorrelationId` falls back to the opaque reference; `StartedAtUtc` = `CompletedAtUtc` = `OccurredAtUtc`; `Denied` and `Error` unused** | Matches the member meanings; a failed process is a business failure, not an audit-pipeline error | None found |
| **B) `Failed` as `Error`** | Marks the failed process as an error | `Error` is the audit pipeline's own failure outcome (`AuditOutcome.Error`), which would mix the two |

### Chosen Option: **A — The mapping of Design Choice 5 without Cancelled**

### Rationale

- **Class:** Trivial
- **Settled by:** the members of `AuditOutcome` (`Success`, `Failure`, `Denied`, `Error`, `src/Encina.Security.Audit/AuditOutcome.cs`) and the XML docs of `OperationAuditEntry` (`CorrelationId` required, `TenantId` optional); `ProcessId` of plan #392 (Design Choice 4: `default` is the reserved tenant segment of a single-tenant host, so it is not a tenant id).

</details>

<details>
<summary><strong>14. The audit outcome of a cancelled process (Dilemma D5)</strong></summary>

`AuditOutcome` has `Success` ("completed successfully"), `Failure` (validation or business rules), `Denied` and `Error` (`src/Encina.Security.Audit/AuditOutcome.cs`); none of them says "cancelled".

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Cancelled` as `Success`: the cancellation was requested and carried out** | An auditor filtering failures sees only processes that went wrong; matches `Success` as "completed successfully" for the operation (the status change) | A cancelled process reads as a success when the business process did not reach its goal |
| **B) `Cancelled` as `Failure`** | An auditor filtering failures sees every process that did not complete, cancellations included | Cancellation is a requested outcome, not a rule violation |

### Chosen Option: **A — `Cancelled` as `Success`** (recommended, pending the maintainer)

### Rationale

- A wins where the audit trail records operations and a cancellation is a normal, authorized operation (the entry says the status change was applied); B wins where the audit trail is read as "which processes did not reach their goal" (for example a care episode abandoned before completion that an auditor must see in a failure filter). The `new_status` metadata carries `Cancelled` either way, so a reader can always filter on it.
- **Class:** Dilemma

</details>

---

## Implementation Phases

### Phase 1: Core Models and the Sink Abstraction

> **Goal**: The contract in `Encina.ProcessManager` (after #392 lands).

<details>
<summary>Tasks</summary>

1. `ProcessLifecycleAuditEvent` (sealed record, `src/Encina.ProcessManager/Auditing/`): `ProcessId ProcessId`, `ProcessStatus PreviousStatus`, `ProcessStatus NewStatus`, `DateTime ProcessStartedAtUtc`, `string? IdempotencyKey` (the retry discriminator of Design Choice 3; hashed by the adapter, never stored raw), `string? ErrorCode`, `string? ExceptionType`, `DateTimeOffset OccurredAtUtc`, `string? CorrelationId`, `string? UserId`. No correlation key outside `ProcessId` (the adapter hashes it; nothing logs it).
2. `IProcessLifecycleAuditSink`: `ValueTask<Either<EncinaError, Unit>> RecordAsync(ProcessLifecycleAuditEvent lifecycleEvent, CancellationToken cancellationToken = default)`.
3. No default sink is registered (a `TryAdd` default would block the adapter in one registration order); the auditor resolves `IProcessLifecycleAuditSink?` optionally and does nothing when `AuditLifecycle` is false.
4. `ProcessManagerOptions.AuditLifecycle` (default false) and `ProcessLifecycleAuditStartupCheck` (an `IHostedService`, registered by `AddEncinaProcessManager`): in `StartAsync` it resolves the sink inside `CreateScope()` (the adapter is scoped, and resolving it from the root provider throws under `ValidateScopes`) and throws when `AuditLifecycle` is true and none is resolvable, with `processmanager.audit_sink_missing` (`ErrorCategory.FailedPrecondition`); it is order-independent. `ErrorCode` of an event is checked by the auditor: it must match `^[a-z0-9_.-]{1,100}$` and must not contain the process's correlation key (ordinal containment, the same guard as the ambient `CorrelationId` of Design Choice 5); otherwise the auditor records the constant `processmanager.invalid_error_code` in its place; the guard does not catch a value derived from the key (stated in the guide). The code comes from the step the handler builds for `SaveAsync` (`ProcessStep.ErrorCode`, from the `Fail(string errorCode)` argument; `ProcessSnapshot` carries no step and `Fail` stores nothing itself, plan #392 Phase 1 tasks 5 and 6), and `ExceptionType` only when the handler converted a thrown exception (plan #392 returns `Left`, so it is normally null).
5. `processmanager.audit_failed` (`Unavailable`), `processmanager.audit_sink_missing` (`FailedPrecondition`) and the constant `processmanager.invalid_error_code` (`InvalidRequest`; recorded as the value of `error_code`, never returned as an error) in `ProcessManagerErrors.cs`.
6. `PublicAPI.Unshipped.txt` of `Encina.ProcessManager`, the manifest entries of this pull request's files in `.github/coverage-manifest/Encina.ProcessManager.json` (Phase 6 table), and the tests of Phase 6 for these files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```
CONTEXT:
- Issue #5078; plan docs/plans/process-manager-operation-audit-implementation-plan-5078.md. Dilemmas D1-D5 are recommended, pending the maintainer: follow the Maintainer Decisions section if it exists.
- Encina.ProcessManager (plan #392) references only Encina core; Encina.Security.Audit cannot be referenced from it.

TASK:
Create the event record, the sink interface, the option, the startup check and the error codes (no default sink is registered).

KEY RULES:
- Sealed records, XML docs, nullable enabled; the event carries an error code or exception type only.
- Timestamps use the AtUtc suffix; no DateTime.UtcNow.
- Errors over EncinaErrors.Create with the ADR-062 category; messages name codes and types only.
- Update PublicAPI.Unshipped.txt; zero warnings.

REFERENCE FILES:
- src/Encina.ProcessManager/ (created by #392)
- src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs
- docs/plans/process-manager-implementation-plan-392.md (Phases 1 and 2)
```

</details>

---

### Phase 2: Emission from the Routing Handler

> **Goal**: Every status change is recorded in the order of Design Choice 1 (D1 option A: write ahead, then save).

<details>
<summary>Tasks</summary>

1. `ProcessLifecycleAuditor` (internal, `src/Encina.ProcessManager/Auditing/`): the one place that compares statuses, builds the event, calls the sink, counts and logs; `ProcessManagerRoutingHandler<TEvent>` calls it, and the #296 engine and the #317 post-save step call it at their saves when they are implemented (Prerequisites). When `AuditLifecycle` is false do not build an event. In the handler, after the manager handled the event and the snapshot's status differs from the loaded one, build a `ProcessLifecycleAuditEvent` (time from the injected `TimeProvider`; correlation id, user id and idempotency key from `IRequestContext`) and call the sink before `SaveAsync` (D1 A) or after it (D1 B); a `Left` is returned (Design Choice 6). A process created and completed by one event records Started then Completed.
2. No change of `IProcessManagerStore`; #317 and #296 reach the sink through `ProcessLifecycleAuditor`.
3. `ProcessLifecycleAuditLog` (`internal static partial`, `src/Encina.ProcessManager/Diagnostics/`): `[LoggerMessage]` entries 14650 (entry recorded, Debug, process type and new status), 14651 (audit write failed, Error, process type and error code), 14652 (entry already recorded, Debug), 14653 (audit enabled for a process type at the first change, Information, once per type); exceptions go through `ForLogging()`.
4. Register `ProcessManagerAudit = (14650, 14699)` in `src/Encina/Diagnostics/EventIdRanges.cs`, the registry page row, `src/Encina/PublicAPI.Unshipped.txt`, and add the range name to the `Encina.ProcessManager` entry of `AssemblyRanges` in `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`, all BEFORE the first `[LoggerMessage]`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```
CONTEXT:
- Phase 1 created IProcessLifecycleAuditSink and ProcessLifecycleAuditEvent (issue #5078). Plan #392 created ProcessManagerRoutingHandler<TEvent>.

TASK:
Emit the events from the routing handler around its one SaveAsync call and add the log class and its EventId range.

KEY RULES:
- Register the range in EventIdRanges.cs, the registry page, PublicAPI.Unshipped.txt and AssemblyRanges BEFORE the first [LoggerMessage]; ids packed from 14650 without gaps.
- Record only when the snapshot's status changed; return the sink's Left to the caller, never swallow it.
- Log the process type and the error code only, never the correlation key or EncinaError.Message.
- Time from the injected TimeProvider.
- Unit tests: each of the four changes is emitted once; no change emits nothing; opt-out builds no event; a sink Left is returned; the order of D1 (a fake store and a fake sink record the call order); a duplicate delivery adds no second entry (Design Choice 3).

REFERENCE FILES:
- src/Encina.ProcessManager/ProcessManagerRoutingHandler.cs (from #392)
- src/Encina/Diagnostics/EventIdRanges.cs
- docs/engineering/eventid-block-registry.md
```

</details>

---

### Phase 3: Adapter in Encina.Security.Audit and DI

> **Goal**: `IOperationAuditStore` records the events; registration is complete.

<details>
<summary>Tasks</summary>

1. `ProcessLifecycleAuditSink` (internal, `src/Encina.Security.Audit/ProcessManager/`; project placement per Design Choice 2): maps `ProcessLifecycleAuditEvent` to `OperationAuditEntry` (Design Choice 5), derives the reference (Design Choice 4) and the id (Design Choice 3, option B: SHA-256 over the length-prefixed process id, new status and discriminator, the discriminator being the hashed idempotency key or else the `ProcessStartedAtUtc` ticks), reads `GetByEntityAsync("ProcessManager", reference)` and returns `Right(Unit)` without a write when an entry with `Id` equal to the derived id exists, otherwise calls `RecordAsync`. The `CorrelationId` of the entry is the ambient one unless it is absent or contains the process's correlation key (ordinal), in which case it is the reference (Design Choice 5). Any `Left` becomes `processmanager.audit_failed` (code of the store error kept in the log, not the message). Dependencies: `IOperationAuditStore`.
2. `AddEncinaAudit()` (`src/Encina.Security.Audit/ServiceCollectionExtensions.cs`, line 79, beside the `TryAddSingleton<IOperationAuditStore, InMemoryOperationAuditStore>()` at line 96) registers `IProcessLifecycleAuditSink` with `TryAddScoped`, so an application sink wins and a database store registered earlier or later wins over the in-memory one without overriding the application's registration.
3. DI test with `ValidateOnBuild` and `ValidateScopes`: `AuditLifecycle = true` with and without `AddEncinaAudit()` (the second fails when the host starts, `processmanager.audit_sink_missing`), in either registration order of the process manager and the audit package, and with an application sink registered first.
4. The `Encina.Security.Audit` manifest entries of this pull request's files and their tests (Phase 6 table). No `PublicAPI` change: the adapter is internal and `AddEncinaAudit` keeps its public signature.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```
CONTEXT:
- Phases 1-2 are done (issue #5078). The operation audit stores for the 10 providers already exist; this phase adds none.

TASK:
Implement the adapter and its registration.

KEY RULES:
- TryAdd registrations; ValidateOnBuild and ValidateScopes DI test in both registration orders.
- RequestPayload, ResponsePayload, RequestPayloadHash and ErrorMessage stay null; Metadata holds process type, statuses, process_started_at and one of error_code or exception_type only.
- The correlation key never appears in the entry: only the hashed id and reference; an ambient CorrelationId containing the key is replaced by the reference.
- The read before write compares entry.Id with the derived id.
- The mapping of status to AuditOutcome and the other members is in Design Choice 5 of the plan.
- A read before write only through IOperationAuditStore.GetByEntityAsync.

REFERENCE FILES:
- src/Encina.Security.Audit/ServiceCollectionExtensions.cs
- src/Encina.Security.Audit/OperationAuditEntry.cs
- src/Encina.Security.Audit/AuditOutcome.cs
- src/Encina.Security.Audit/InMemoryOperationAuditStore.cs
```

</details>

---

### Phase 4: Cross-Cutting Integration

<details>
<summary>Tasks</summary>

1. **OpenTelemetry**: `Counter<long>` `encina.process_manager.audit_entries` on the `Encina.ProcessManager` meter of #392 (no `_total` suffix), tags `process_type`, `status` and `outcome` (`recorded`, `duplicate`, `failed`); the tenant tag only when multi-tenancy is on (ADR-054 D4); never the correlation key, the reference or the process id.
2. **Structured logging**: the Phase 2 messages.
3. **Idempotency**: deterministic id plus the read before the write (Design Choice 3); a redelivered event leaves one entry, tested on the duplicate path and with an event that has no idempotency key.
4. **Multi-tenancy**: `TenantId` of the process id goes into the entry; a missing tenant is already refused by the routing handler before the sink is reached (`processmanager.tenant_required`, plan #392), so the sink never sees one except under the `AllowMissingTenant` opt-out (reserved `default` segment, written as a null tenant).
5. **Audit trail**: the feature itself; the process's own step list stays (plan #392).
6. **Deferred**: transactions (no shared transaction with the audit store), module scoping (#747).

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```
CONTEXT:
- Cross-cutting matrix of docs/plans/process-manager-operation-audit-implementation-plan-5078.md.

TASK:
Add the counter and the tenant propagation; leave the deferred items out.

KEY RULES:
- Counter tags are bounded (process type, status, outcome); the tenant is a tag only when multi-tenancy is on (ADR-054 D4).
- Instruments have no _total suffix.

REFERENCE FILES:
- src/Encina.ProcessManager/Diagnostics/ProcessManagerMetrics.cs (from #392)
- src/Encina.Messaging/Diagnostics/MessagingStoreMetrics.cs
```

</details>

---

### Phase 5: Observability

<details>
<summary>Tasks</summary>

1. The Phase 4 counter and a tag `audit_status` (same style as the sibling tags `process_type`, `outcome` and `error_code`) on the existing `encina.process_manager.handle_event` span of `ProcessManagerActivitySource` (#392) with its `HasListeners()` guard.
2. Confirm the architecture tests: `EncinaEventIdAllocationTests` (assembly map), `EventIdRegistryAgreementTests` (registry and `EventIdRanges.cs`), `EventIdUniquenessRule`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```
CONTEXT:
- Issue #5078.

TASK:
Add the span tag and confirm the architecture tests pass.

KEY RULES:
- HasListeners() guard; no payload, message, correlation key or reference in any tag.

REFERENCE FILES:
- src/Encina.ProcessManager/Diagnostics/ProcessManagerActivitySource.cs (from #392)
- tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

---

### Phase 6: Testing

<details>
<summary>Tasks</summary>

1. **Unit**: each of the four changes is emitted at its point; opt-out emits nothing; a sink `Left` is returned; the order of D1; mapping to `OperationAuditEntry` (action, outcome, metadata keys, required timestamps, user id or null, no payload, no `ErrorMessage`, no correlation key anywhere in the entry's serialized form); the deterministic id is stable for the same process, status and key and differs for another process; a retry of Started with a new start time and the same idempotency key writes nothing (the entry with the derived id is found); without a key a retry with a new start time writes a second entry (the documented residue); a repeated delivery (the adapter finds the entry) writes nothing; an event with no idempotency key still writes once; an ambient `CorrelationId` containing the correlation key is replaced by the reference, and one that does not contain it is kept; an error code containing the key (`order-4711-failed` for the key `4711`) is replaced by `processmanager.invalid_error_code`; the key is never present in the serialized entry; the startup check resolves the scoped sink without a `ValidateScopes` failure; a duplicate-key `Left` from the store is returned as `processmanager.audit_failed`.
2. **Guard**: every new public member with parameters that is checked (the constructors of the auditor, the startup check and the adapter, the registration extension); the event record is a positional record whose members are nullable or value types, so it has no guard test (a nullable parameter that accepts null is not an exception test, #3798).
3. **Contract**: `IProcessLifecycleAuditSink` implemented by the adapter and a fake; it reaches the adapter only.
4. **Property (FsCheck)**, driving `ProcessLifecycleAuditor` with a recording fake sink: any sequence of valid status changes of one process applied once each yields one Started and one terminal entry, in order, with consistent previous and new status; the same sequence delivered twice yields the same entries (in-memory and fake store).
5. **Integration**: the adapter against `OperationAuditStoreADO` on one real database through `[Collection("ADO-PostgreSQL")]` and against `OperationAuditStoreMongoDB` through its collection (two families, because the read-before-write depends on each store's duplicate-key behavior; the adapter has no provider-specific code and the other stores have their own integration tests), including a second delivery of the same change leaving one row, and a documented at-least-once case for `Encina.Audit.Marten`.
6. **Load and Benchmark**: justification files `tests/Encina.LoadTests/ProcessManager/ProcessLifecycleAudit.md` and `tests/Encina.BenchmarkTests/ProcessManager/ProcessLifecycleAudit.md` (one write per lifecycle change, not a hot path).
7. **Per-file targets**, written with each file in the pull request that adds it (a manifest entry never waits for a later pull request; a target never goes down, `AGENTS.md` section 9), each with a one-sentence justification in the manifest. One row per file; starting values:

   | File (manifest) | PR | Unit | Guard | Contract | Property | Integration | Justification |
   |---|---|---|---|---|---|---|---|
   | `Auditing/ProcessLifecycleAuditEvent.cs` (ProcessManager) | 1a | 0 | 0 | 0 | 0 | 0 | A positional record with no executable code of its own and no argument checks (members are nullable or value types); the auditor tests construct it |
   | `Auditing/IProcessLifecycleAuditSink.cs` (ProcessManager) | 1a | 0 | 0 | 0 | 0 | 0 | An interface has no executable lines; the contract flag measures its implementation |
   | `Auditing/ProcessLifecycleAuditStartupCheck.cs` (ProcessManager) | 1a | 95 | 90 | 0 | 0 | 0 | Two branches (switch off, sink missing) and one scope, fully reachable with a provider built in the test; the guard flag covers the constructor null checks |
   | `ServiceCollectionExtensions.cs` (ProcessManager, changed lines) | 1a | 95 | 90 | 0 | 0 | 0 | The registration of the check is covered by the DI test; the extension's existing targets from #392 stay |
   | `Auditing/ProcessLifecycleAuditor.cs` (ProcessManager) | 1b | 90 | 90 | 0 | 0, then 70 in PR 3 | 0 | Every status change, the order, the shape and containment checks of the error code and the `Left` return are testable with fakes; the property flag drives the auditor with generated status sequences, and its target is raised to 70 in PR 3 with the property test |
   | `ProcessManagerRoutingHandler.cs` (ProcessManager, changed lines) | 1b | 90 | 90 | 0 | 0 | 0 | The call to the auditor and the order around `SaveAsync` are testable with fakes; the property flag measures the auditor, not the handler; the handler's other targets from #392 stay |
   | `Diagnostics/ProcessLifecycleAuditLog.cs` (ProcessManager) | 1b | 90 | 0 | 0 | 0 | 0 | Source-generated messages reached through the auditor tests; no parameters to guard |
   | `ProcessLifecycleAuditSink.cs` (Security.Audit) | 2 | 95 | 90 | 80 | 0 | 0, then 70 in PR 3 | Pure mapping plus one read and one write; the contract flag runs the adapter and a fake through one contract; the real stores prove the entry is written once, and the integration target is raised to 70 in PR 3 with the integration tests |
   | `ServiceCollectionExtensions.cs` (Security.Audit, changed lines) | 2 | 95 | 90 | 0 | 0 | 0 | One `TryAddScoped` line covered by the DI test with and without `AddEncinaAudit()`; the file's existing targets stay |

   `ProcessManagerMetrics.cs` and `ProcessManagerActivitySource.cs` change by one instrument and one tag; their #392 targets stay and the auditor tests reach the new lines.

8. **CRAP**: every method the diff adds or changes at or below 10 (`AGENTS.md` section 9); the mapping is one method per concern (id, reference, outcome, metadata) to keep each switch small.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```
CONTEXT:
- Phases 1-5 are implemented (issue #5078).

TASK:
Write the tests of Phase 6 Tasks and fill the manifest targets.

KEY RULES:
- Shouldly via Encina.Testing.Shouldly; real implementations; shared [Collection] fixtures, ClearAllDataAsync in InitializeAsync.
- A test never swallows an exception; a fake clock through TimeProvider.
- Run the crap-gate table locally before pushing.

REFERENCE FILES:
- tests/Encina.UnitTests/ (the ProcessManager folder from #392)
- .github/coverage-manifest/Encina.Security.Audit.json
```

</details>

---

### Phase 7: Documentation & Finalization

<details>
<summary>Tasks</summary>

1. XML docs on every public member; `PublicAPI.Unshipped.txt`; `changelog.d/5078-process-lifecycle-audit.added.md`; the Process Manager guide section on lifecycle audit and the ordering and duplicate behavior (through docs-writer); the ADR-050 amendment adding the row "Process Manager lifecycle audit: requires an operation audit store"; an ADR for D2 only if the maintainer's answer to #750 D1 does not already cover it; `Encina.Security.Audit` README note; package README of `Encina.ProcessManager`.
2. `dotnet build --configuration Release` with 0 warnings; `dotnet test` with every flag at its target.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```
CONTEXT:
- Issue #5078 is implemented and tested.

TASK:
Write the documentation set.

KEY RULES:
- Pages go through the docs-writer agent; coverage figures only with covref markers.
- The guide states the order of D1, the duplicate behavior of D3, that the correlation key is never stored (and that the containment guard on the ambient correlation id is a guard, not a guarantee for derived values), that the containment guard on the error code is a guard too, and that a very short process key (one character such as `7`) is a substring of most ambient correlation ids, so most entries of that process carry the opaque reference instead of the ambient id, and most error codes that contain that character are replaced by `processmanager.invalid_error_code`: this fails safe (no leak) but `GetByCorrelationIdAsync` then no longer joins those entries to the request's other audit entries; a minimum key length would make the guard leak, so none is imposed.

REFERENCE FILES:
- changelog.d/README.md
- docs/architecture/adr/050-modules-may-require-modules.md
```

</details>

---

### Proposed split into pull requests

Every count includes source, tests, manifest, `PublicAPI` and EventId registry files; the limit is 15 files and 1500 lines per pull request (`AGENTS.md` section 11).

| PR | Content | Files (list) | Approx. lines |
|----|---------|--------------|---------------|
| 1a | Phase 1: contract, option, error codes, startup check | 11: event, sink interface, startup check, `ProcessManagerOptions`, `ProcessManagerErrors.cs`, `ServiceCollectionExtensions.cs` (6 source); `PublicAPI.Unshipped.txt`; `Encina.ProcessManager.json`; startup-check unit test; DI test; guard test (3 tests) | 750 |
| 1b | Phase 2, the counter of Phase 4, the tag of Phase 5: auditor, log, emission, EventId registration | 13: auditor, log class, routing handler, `ProcessManagerMetrics.cs`, `ProcessManagerActivitySource.cs` (5 source); `EventIdRanges.cs`, registry page, `AssemblyRanges` test, `Encina` `PublicAPI.Unshipped.txt` (4 registry); `Encina.ProcessManager.json`; auditor unit test; handler unit test; guard test for the auditor and handler (3 tests) | 900 |
| 2 | Phase 3: adapter, registration, project reference | 8: adapter, `ServiceCollectionExtensions.cs`, `Encina.Security.Audit.csproj` (3 source); `Encina.Security.Audit.json`; adapter unit test; contract test; DI test; guard test for the adapter and the extension (4 tests) | 800 |
| 3 | Phase 6 remainder: property and integration tests, justifications, the flag targets they reach | 7: property test; ADO.NET PostgreSQL integration test; MongoDB integration test; load and benchmark justification files; `Encina.ProcessManager.json` (auditor Property) and `Encina.Security.Audit.json` (adapter Integration) raised to their targets | 550 |
| 4 | Phase 7: documentation | 5: changelog fragment, guide section, ADR-050 amendment, two README notes | 300 |

File entries: 11 + 13 + 8 + 7 + 5 = 44, 41 distinct (`Encina.ProcessManager.json` is edited in 1a, 1b and 3; `Encina.Security.Audit.json` in 2 and 3). The largest pull request is 1b with 13 files.

---

## Research

### Relevant Standards & Specifications

| Reference | What it defines | Use in this feature |
|-----------|-----------------|---------------------|
| `AGENTS.md` section 6, function 12 | Audit abstractions | `IOperationAuditStore` |
| `AGENTS.md` section 3 | Errors never swallowed; error message never stored; timers; registration completeness | Design Choices 6, 7, 11 |
| ADR-036 | Three audit stores | Decision 2, the operation audit store |
| ADR-050 | Modules may require modules; sub-decision 5 (audit awaited) | Choices 6, 8, 11 |
| ADR-054 D4, ADR-062 | Tenant tag, error categories | Counter tags, error codes |
| [ADR-058](../architecture/adr/058-encina-cli-command-architecture.md) D17 | Audit written ahead and awaited for administration commands | Design Choice 1 |
| [SPEC-002](../specifications/SPEC-002-eu-regulatory-readiness.md) | Reference application handles health data | Motivation for D1 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IOperationAuditStore`, `OperationAuditEntry`, `AuditOutcome` | `src/Encina.Security.Audit/` | Recording, mapping |
| `AddEncinaAudit` | `src/Encina.Security.Audit/ServiceCollectionExtensions.cs` (line 79) | Adapter registration |
| `InMemoryOperationAuditStore` | `src/Encina.Security.Audit/InMemoryOperationAuditStore.cs` | Upsert on a duplicate id (the default store) |
| Operation audit stores | `src/Encina.ADO.*/Auditing/`, `Encina.Dapper.*/Auditing/`, `Encina.EntityFrameworkCore/Auditing/`, `Encina.MongoDB/Auditing/` | Existing persistence for the 10 providers (plain insert on a duplicate id) |
| `OperationAuditMeter`, `OperationAuditStoreHealthCheck`, `OperationAuditRetentionService` | `src/Encina.Security.Audit/` | Existing metric, health check and retention that apply to the new entries |
| Process Manager routing handler, options, errors, meter, activity source | `src/Encina.ProcessManager/` (plan #392, not yet built) | Emission point, option, error codes, instruments |
| `IRequestContext` | `src/Encina/Abstractions/IRequestContext.cs` | Correlation id, tenant, user, idempotency key |
| `EventIdRanges`, registry page | `src/Encina/Diagnostics/EventIdRanges.cs`, `docs/engineering/eventid-block-registry.md` | New range |
| Saga audit plan | `docs/plans/saga-audit-implementation-plan-750.md` | Sink-plus-adapter shape, store behavior on duplicates |
| Tenant boundary audit plan | `docs/plans/tenant-boundary-audit-implementation-plan-4997.md` (branch `origin/docs/plan-4997-tenant-boundary-audit`) | Sink contract, volume-bound reasoning |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.ProcessManager` (plan #392) | 12270-12289 | `ProcessManager`: #392 12270-12277, #317 12278-12283, #296 12284-12289; family spare 12290-12299 untouched |
| **This plan (#5078)** | **14650-14699** | **New field `ProcessManagerAudit`; ids 14650-14653 used (recorded, failed, already recorded, enabled), 14654-14699 free; verified free on 2026-12-11 on `origin/main` and every `origin/docs/plan-*` branch; #307 holds 14600-14649** |
| `Encina.Security.Audit` | 50200-50299, 50100-50199 | Existing; the adapter logs nothing, the handler logs |

### Provider Matrix

| Provider | Applies | Reason |
|----------|---------|--------|
| Database (10) | No new code | No table, store or SQL is added; the operation audit stores of ADO.NET (3), Dapper (3), EF Core (3 databases) and MongoDB keep their own coverage; the integration test uses one provider because the adapter has no provider-specific code |
| Caching, Transport, Locks, Validation, Cloud | No | No cache, broker, lock or cloud call |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Process Manager source | 11 | Event, sink, startup check, option, errors, extension, auditor, log, handler, meter, activity source |
| Security.Audit source | 3 | Adapter, registration, csproj reference |
| Registry, manifests, PublicAPI | 7 | `EventIdRanges.cs`, registry page, `AssemblyRanges` test, `Encina` PublicAPI, `Encina.ProcessManager` PublicAPI, two manifests |
| Tests | 15 | Startup check, DI, guard (PM), auditor, handler, guard (auditor and handler), adapter, contract, DI (audit), guard (adapter), property, two integration, two justifications |
| Documentation | 5 | Changelog fragment, guide, ADR-050 amendment, two README notes |
| **Total** | **41 distinct files** | Equals the distinct files of the split table below |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```
PROJECT CONTEXT:
- Encina is a pre-1.0 .NET 10 / C# 14 library; Either<EncinaError, T>; no [Obsolete]; XML docs; zero warnings.
- Issue #5078: opt-in audit of Process Manager lifecycle changes (started, completed, failed, cancelled) through IOperationAuditStore. Encina.ProcessManager references only Encina core and Encina.Security.Audit references Encina.Messaging, so the package owns a sink interface with no registered default; the auditor resolves it optionally. Plan: docs/plans/process-manager-operation-audit-implementation-plan-5078.md; Dilemmas D1-D5 are recommended, pending the maintainer. Blocked by #392.

IMPLEMENTATION OVERVIEW:
1. Event record, sink, AuditLifecycle option, order-independent startup check, error codes (Phase 1).
2. Emission from ProcessManagerRoutingHandler around its one SaveAsync, EventId range 14650-14699 registered first (Phase 2).
3. Adapter and registration in Encina.Security.Audit (Phase 3).
4. Cross-cutting, observability, tests, documentation (Phases 4-7).

KEY PATTERNS:
- A Left from the sink is returned to the caller, never swallowed; error code or exception type only in entries and logs; never EncinaError.Message, the correlation key or the state.
- Deterministic id (process id, status, idempotency key or start time) plus a read before the write comparing entry.Id (D3 B) so a retried delivery leaves one entry on stores that insert plainly; the correlation key enters only a hash, and an ambient CorrelationId that contains it is replaced by the reference.
- TimeProvider for time; TryAdd registrations with a ValidateOnBuild and ValidateScopes DI test; the order of the audit write follows D1.

REFERENCE FILES:
- src/Encina.ProcessManager/ProcessManagerRoutingHandler.cs (from #392)
- src/Encina.Security.Audit/ServiceCollectionExtensions.cs
- src/Encina.Security.Audit/OperationAuditEntry.cs
- docs/plans/saga-audit-implementation-plan-750.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Not applicable: write-only path |
| 2 | OpenTelemetry | ✅ | Phase 4 and 5: counter `encina.process_manager.audit_entries` (process type, status, outcome) and a span tag; tenant tag only when multi-tenancy is on (ADR-054 D4) |
| 3 | Structured Logging | ✅ | Phase 2: messages in 14650-14653, process type and error code only |
| 4 | Health Checks | ❌ | Not applicable: the audit store has its own `OperationAuditStoreHealthCheck`; the sink holds no dependency of its own |
| 5 | Validation | ❌ | Not applicable: no external input; the startup check of `AuditLifecycle` and the sink is registration completeness (Phase 1 and 3) |
| 6 | Resilience | ❌ | Not applicable: the handler makes no retry of its own; a failed write is returned as a `Left` and the publisher retries it (Design Choice 6); the audit store owns the resilience of its connection |
| 7 | Distributed Locks | ❌ | Not applicable: no shared state is locked; concurrent events for one process are handled by the optimistic concurrency of plan #392 |
| 8 | Transactions | ⏭️ | Deferred: the audit store has no transaction support and writes on its own connection, so no atomicity with the process save is claimed (Design Choice 1); a shared transaction needs `IOperationAuditStore` to join the caller's connection, the same item #750 defers; issue file `artifacts/issues/operation-audit-store-transaction-enlistment.md` |
| 9 | Idempotency | ✅ | Phase 4: deterministic id plus read-before-write (Design Choice 3); a redelivered event leaves one entry, tested with and without an idempotency key |
| 10 | Multi-Tenancy | ✅ | Phase 4: the tenant of the process id is a field of the entry; a missing tenant is refused earlier by the routing handler (plan #392) |
| 11 | Module Isolation | ⏭️ | Deferred to #747 (existing issue: ModuleId on messaging entities); the Process Manager has no module scope until then |
| 12 | Audit Trail | ✅ | This is the feature |

---

## Prerequisites & Dependencies

- #392 (Process Manager core) must land first: this plan adds to its routing handler, options, errors, meter and activity source. #317 and #296 add status changes through their own saves and call the auditor there (below).
- The maintainer's answers to D1 to D5 (D1 write order, D2 adapter location, D3 entry identity, D4 process reference, D5 outcome of a cancelled process; D2 and D3 are the same questions as Dilemmas D1 and D3 of plan #750; one answer for both patterns).
- The #296 and #317 implementations must call `ProcessLifecycleAuditor` at each save that changes a status (Design Choice 10); the orchestrator adds one line to each of their briefs, and their plans need no edit beyond that note.
- `Encina.Audit.Marten` dedups only at-least-once (Design Choice 3); no change to it is planned here.
- #1581 (saga runner discards `Left`) is a saga item and does not apply: the routing handler returns every `Left` by design (plan #392, Design Choice 7).

---

## Next Steps

1. The maintainer answers D1 to D5 (including D5, the audit outcome of a cancelled process) when work on #5078 starts; the answers go into `## Maintainer Decisions` and the markers are removed.
2. Wait for #392 pull request 4 (routing handler and registration), then brief pull request 1 of this plan.
3. Open the deferred-transactions issue from `artifacts/issues/operation-audit-store-transaction-enlistment.md`.
