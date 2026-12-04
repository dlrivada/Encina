# Implementation Plan: Persistent `IChoreographyStateStore` for the 10 Database Providers

> **Issue**: [#592](https://github.com/dlrivada/Encina/issues/592)
> **Type**: Feature
> **Parent**: [#875](https://github.com/dlrivada/Encina/issues/875) (EPIC)
> **Related**: #593 (event-sourced store, builds on this contract), #590 (routing slip stores, same contract questions), #762 (`TenantId`/`ModuleId` on the state), #699 (cache of state lookups, waits for this), #1467 (choreography has no runtime), #1257 (tenant scope primitive)
> **Complexity**: High (10 providers, a contract with no consumer yet)
> **Estimated Scope**: ~3,500-4,500 lines of production code + ~7,000 lines of tests; 22 pull requests (Phase 9)

---

## Summary

### What exists today (verified on `origin/main` `527bd2a58`)

- `IChoreographyStateStore` (`src/Encina.Messaging/Choreography/IChoreographyStateStore.cs`) has eight `Task`-returning members: `CreateAsync(correlationId, sagaType, initialState)`, `GetAsync(correlationId)`, `UpdateAsync(state)`, `AddEventAsync`, `AddCompensationAsync`, `GetPendingCompensationsAsync` (payloads only, most recent first), `MarkCompensationCompletedAsync(correlationId, compensationId)` and `GetStuckSagasAsync(timeout, batchSize)`. **There is no implementation and no entity.**
- `IChoreographyState` has `CorrelationId`, `SagaType`, `StateData`, `Status`, `StartedAtUtc`, `LastUpdatedAtUtc`, `CompletedAtUtc`, `ErrorMessage`, `EventCount`; `ChoreographyStatus` is `Running`, `Completed`, `Compensating`, `Compensated`, `Failed`.
- `IChoreographyEventBus`, `IChoreographySaga`, `IEventReaction<T>` and `IEventHandlerScope` are interfaces with no implementer. `ChoreographyOptions` and `ChoreographyErrorCodes` are read by nothing. There is no `UseChoreography` flag and no registration (#1467).
- ADR-050 has one row "Routing slips, choreography" whose required store is only `IRoutingSlipStore` (line 53).
- A contract gap: `GetPendingCompensationsAsync` returns payload strings, while `MarkCompensationCompletedAsync` needs the `compensationId`; a caller cannot connect the two (Design Choice 10).

### What this plan delivers

`ChoreographyStateStore{ADO,Dapper,EF,MongoDB}` for the 10 providers with their entities, scripts or indexes and registration; the contract changes of the Design Choices; a shared store contract suite (which #593 reuses); a health check, a telemetry decorator and tests against real databases. **This plan owns the contract changes of `IChoreographyStateStore` and `IChoreographyState` that #593 builds on.** `TenantId` and `ModuleId` on `IChoreographyState` belong to #762.

- Affected packages: `Encina.Messaging`, `Encina.ADO.{SqlServer,PostgreSQL,MySQL}`, `Encina.Dapper.{SqlServer,PostgreSQL,MySQL}`, `Encina.EntityFrameworkCore`, `Encina.MongoDB`, `Encina.OpenTelemetry`, `Encina.Testing.Fakes`, `Encina` (EventId range only).
- Provider category: Database (10), `AGENTS.md` section 5.

---

## Design Choices

<details>
<summary><strong>1. Return types: <code>Either&lt;EncinaError, T&gt;</code> or <code>Task</code> and exceptions</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Change every member to `Either<EncinaError, T>`** | ROP (ADR-001, ADR-006); infrastructure faults, conflicts and duplicates are typed values; no implementer to break | Changes a public interface; `IChoreographyEventBus` stays `Task`-based until its runtime is built |
| **B) Keep `Task` and exceptions** | No change to the core | Two error conventions in `Encina.Messaging`; conflicts surface as exceptions the caller must know to catch |

### Chosen Option: **A — `Either`** (recommended, pending the maintainer)

### Rationale

- Pre-1.0 changes the interface completely (`AGENTS.md` section 1). It is the same question as Design Choice 2 of #590 and of #594; the answers should match. B wins only if the maintainer wants this issue to leave the core contract alone.
- #699 describes the current `Task` contract and says this issue owns any change to it.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Storage of events and compensations</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Child storage**: relational providers use `ChoreographyStates`, `ChoreographyEvents` and `ChoreographyCompensations`; MongoDB uses one document with two arrays | Appends do not rewrite history; pending compensations are a query; queryable history | Multi-statement writes inside a transaction on the relational providers; a MongoDB document is limited to 16 MB |
| **B) One row with serialized collections** | Smallest and identical everywhere | Every append is a read-modify-write of the whole row; concurrent appends from several services lose data without a version check |

### Chosen Option: **A — child storage** (recommended, pending the maintainer)

### Rationale

- Several services append to one choreography, so appends are the contended path. Under A the append is one transaction that first runs `UPDATE ... SET EventCount = EventCount + 1` on the parent row (the row lock serializes appends and yields the event sequence), then inserts the child row. MongoDB uses `$push` and `$inc` on one document, atomic without a replica set.
- B wins when choreographies have a single writer and the history is never queried.

**Schema under A** (names follow the state members): `ChoreographyStates` (tenant key, `CorrelationId`, `ModuleId`, `SagaType`, `StateData`, `Status` as the enum name, `StartedAtUtc`, `LastUpdatedAtUtc`, `CompletedAtUtc`, `ErrorMessage`, `EventCount`, `CompensationSequence`, `Version`); `ChoreographyEvents` (tenant key, `CorrelationId`, `Sequence`, `EventType`, `Payload`, `RecordedAtUtc`); `ChoreographyCompensations` (tenant key, `CorrelationId`, `CompensationId`, `Sequence`, `Payload`, `RegisteredAtUtc`, `CompletedAtUtc`). Indexes: `(Status, LastUpdatedAtUtc)` on states; `(tenant key, CorrelationId, CompletedAtUtc, Sequence)` on compensations. On SQL Server the primary keys of the child tables are `NONCLUSTERED` because their key columns exceed the 900-byte clustered limit. `AddEventAsync` has no source-service parameter, so none is stored. No member reads events back; adding one is not in scope.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Concurrent writes to one choreography</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Optimistic concurrency**: a `Version` member on `IChoreographyState`; `UpdateAsync` is conditional on it | No lost state updates; no extra module | A new member; callers handle a conflict |
| **B) An `IDistributedLockProvider` lock per correlation id** | No schema change | Makes a lock module required (ADR-050 terms); the lock must cover the caller's read-modify-write, which the store does not see |
| **C) Last write wins** | Simplest | Safe only with one writer, which choreography does not guarantee |

### Chosen Option: **A — optimistic concurrency** (recommended, pending the maintainer)

### Rationale

- A stale `UpdateAsync` is reported as `choreography.state.concurrency_conflict` (category `Conflict`, ADR-062 R2) and writes nothing. The caller reads again and decides.
- Appends (`AddEventAsync`, `AddCompensationAsync`, `MarkCompensationCompletedAsync`) do not check or change `Version`: they are independent facts, serialized by the parent row lock. `UpdateAsync` never writes `EventCount`, so a later state update cannot overwrite the counter.
- C wins when one orchestrating service is the only writer.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. The missing runtime: nothing implements <code>IChoreographyEventBus</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Stores, registration and health only** | The issue stays a database feature; the contract suite fixes the behaviour the runtime will rely on | No consumer calls the store until a runtime exists |
| **B) Also implement `IChoreographyEventBus` and its reaction dispatch** | The feature works end to end | Much larger; its design questions (dispatch, compensation delegates that cannot be persisted, retries) are not in the issue |
| **C) Open a separate feature issue for the runtime and block this one on it** | The contract is validated against a real consumer first | Delays the stores; no open issue implements the runtime today |

### Chosen Option: **A — stores only** (recommended, pending the maintainer)

### Rationale

- The issue is the persistence half; under A the runtime stays outside this issue and #1467, #1471 and #1472 keep owning the unfinished feature.
- Note for that runtime: `IEventHandlerScope.AddCompensation` takes a delegate while the store keeps a string payload, so the runtime has to define how a payload becomes an action.
- B wins when the maintainer wants choreography usable in one step; C when the contract must not be fixed before a consumer exists.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Registration surface</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `UseChoreography` flag and `ChoreographyOptions` on `MessagingConfiguration` and `EncinaMongoDbOptions`, wired by each provider registration** | Same shape as `UseSagas` and `UseDeadLetterQueue`; opt-in | A flag whose name suggests a whole feature while only storage exists under Design Choice 4 A |
| **B) A separate `AddEncinaChoreographyStateStore<TStore>()` call by the application** | Says exactly what it registers | Unlike every other store; the application names provider types |

### Chosen Option: **A — the flag** (recommended, pending the maintainer)

### Rationale

- No flag, registration or `AddEncinaChoreography` exists today. A shared helper `AddChoreographyStateStoreServices<TStore>(useChoreography, options)` in `Encina.Messaging` registers the options, `TimeProvider`, `IRequestContextAccessor`, the store with `TryAddScoped` and the health check; `false` registers nothing. B wins if the flag must be reserved for the runtime of Design Choice 4.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. ADR-050: is a persistent choreography state store a required module dependency</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Leave ADR-050 as it is; amend it with the runtime** | The row describes what a running module needs, and no runtime runs | The row names choreography with only `IRoutingSlipStore` |
| **B) Amend the row now to require `IChoreographyStateStore` with a startup check** | The requirement is recorded with the store | A check that fires for a flag with no runtime; an ADR change before the runtime's design |

### Chosen Option: **A — amend with the runtime** (recommended, pending the maintainer)

### Rationale

- Under A the registration of Design Choice 5 registers the store itself, so a host with the flag on has one. B wins if the maintainer reads the row as already requiring both stores; it then adds a startup check to pull request C3 (Phase 9).

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Correlation id uniqueness and the tenant key</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Unique on (tenant key, `CorrelationId`); the tenant key column is `NOT NULL` and holds the reserved `default` when no tenant applies** | The same external id can exist in two tenants; no `NULL` in a unique key (PostgreSQL and MySQL treat `NULL`s as distinct); injective: two columns, no concatenation | Depends on the reserved id of #1257, itself pending |
| **B) Globally unique `CorrelationId`** | Simplest; wins when ids are always generated by the library | Tenant A can block tenant B's id and can detect that it exists |

### Chosen Option: **A — per tenant** (recommended, pending the maintainer)

### Rationale

- `CorrelationId` is caller-supplied (`CreateAsync`), so global uniqueness cannot be assumed. The `default` value follows Design Choice 2 B of the #1257 plan; if that choice lands differently, this one follows it. The state's `TenantId` member reads `null` for a row stored under `default` (#762 documents `null` as not scoped).
- MongoDB uses a compound `_id` of tenant key and correlation id.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. How the tenant and module reach the store, and a missing tenant</strong></summary>

### Options Considered

The members take only a correlation id.

| Option | Pros | Cons |
|--------|------|------|
| **A) The store reads the ambient `IRequestContextAccessor` and takes an optional `MultiTenancyMarker`; with the marker registered and no tenant, every keyed member returns `choreography.tenant_required` and writes nothing** | No signature change; fail closed (`AGENTS.md` section 3) | The store depends on ambient context; background callers must set it |
| **B) Explicit `tenantId` parameters on every member** | Visible at each call | Every caller passes it; a wrong argument crosses tenants |
| **C) No tenant scoping in the store** | Simplest | A tenant can read another tenant's choreography by id: fails open |

### Chosen Option: **A — ambient, fail closed** (recommended, pending the maintainer)

### Rationale

- Multi-tenancy is known from `MultiTenancyMarker` (`src/Encina/Abstractions/MultiTenancyMarker.cs`, registered by `AddEncinaTenancy`), the signal `DeadLetterManager` takes. With the marker: no ambient tenant is denied, and an ambient tenant equal to the reserved `default` is denied the same way, so no tenant can share the tenant-less key. Without the marker: the ambient tenant keys the row when there is one, else `default`.
- `UpdateAsync` builds the key from the ambient tenant, never from `state.TenantId`, and never changes the stored tenant. A non-null `state.TenantId` that differs from the resolved tenant returns `choreography.saga.not_found` and writes nothing, so the answer does not reveal another tenant's row. Ignoring the member instead is the alternative if callers are expected to rebuild states by hand.
- `ModuleId` is taken from the same context when the state is created, normalized with the #747 helper once it exists; it is recorded, not used to filter keyed reads. B wins if the project prefers explicit scope over ambient scope for stores. C violates the fail-closed rule and is listed only for completeness.
- The new code has category `InvalidRequest` (ADR-062 R3).

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Duplicates, unknown ids and writes after a terminal status</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Report**: duplicate `CreateAsync` gives `choreography.saga.already_exists`; a second `AddCompensationAsync` with the same id gives `already_exists`; a write on an unknown correlation id (or compensation id) gives `not_found`; marking a completed compensation again succeeds; events or compensations added to `Completed`, `Compensated` or `Failed` give `choreography.saga.invalid_state` | Nothing is silently lost; a redelivered mark is harmless | Redelivered `Create` and `AddCompensation` are errors the caller must treat |
| **B) Idempotent success on every repeat** (`Right` with no change), and appends accepted in any status | Redeliveries are invisible | A payload that differs from the stored one is dropped without notice; late events change a finished choreography |

### Chosen Option: **A — report** (recommended, pending the maintainer)

### Rationale

- `AGENTS.md` section 3 forbids a swallowed `Left` in background infrastructure, and a silent no-op on an unknown id hides lost writes. Categories: `AlreadyExists` and `Conflict` (ADR-062 R2), `NotFound` for the caller-supplied id (R1). `GetAsync` of an unknown id stays `Right(None)`.
- `AddEventAsync` has no event id, so a redelivered event is recorded twice (follow-up, matrix row 9). B wins when every producer is at-least-once and never changes a payload.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. What <code>GetPendingCompensationsAsync</code> returns</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A record `ChoreographyCompensation(CompensationId, Payload)` per pending compensation, most recent first** | The caller can run a compensation and mark it by id | Changes the return type |
| **B) Keep payload strings; require callers to embed the id in the payload** | No change | An unwritten convention the store cannot check |

### Chosen Option: **A — id and payload** (recommended, pending the maintainer)

### Rationale

- With B the pair `GetPending...` / `MarkCompensationCompleted...` cannot be used from the contract alone. B wins if the runtime of Design Choice 4 defines a payload envelope that carries the id.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Which choreographies are stuck</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Running` and `Compensating` with `LastUpdatedAtUtc <= now - timeout`, oldest first, across every tenant, at most `batchSize`** | Covers crashed compensations; a recovery job needs every tenant | A `Failed` choreography is not returned although it needs a person |
| **B) Also `Failed`** | Everything that needs attention in one call | `Failed` rows return forever and can fill every batch |

### Chosen Option: **A — `Running` and `Compensating`** (recommended, pending the maintainer)

### Rationale

- The method takes no tenant argument; the #762 plan documents such reads as covering every tenant, and each returned state carries its own `TenantId`. B wins if `Failed` is meant to be reviewed by the same job and rows are purged soon after.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. Retention of finished choreographies</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No automatic purge in this issue; the guide states that rows and payloads stay, and a follow-up issue adds purge** | No new member or processor; no data removed unasked | Payloads (possibly personal data) accumulate |
| **B) A retention option and a purge processor now (the `DeadLetterCleanupProcessor` shape)** | Bounded growth and a deletion path | A new member, a hosted service per provider and locking questions |

### Chosen Option: **A — no purge now** (recommended, pending the maintainer)

### Rationale

- No runtime writes rows yet (Design Choice 4 A). B wins if the stores must be usable with personal data on day one. Payloads are not encrypted by the store; the guide says so.

**Class:** Dilemma

</details>

<details>
<summary><strong>13. Transactions and who saves in EF Core</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Join the ambient business transaction like the saga stores (`IDbTransactionAccessor`, `IMongoSessionAccessor`); without one, the store opens its own transaction for multi-statement writes. EF uses the scoped `DbContext` and saves inside each member** | State commits with the business change; no `SaveChangesAsync` member needed | EF saving also flushes the caller's other tracked changes |
| **B) Always the store's own connection and transaction (EF: its own context)** | The store never touches the caller's unit of work | A rolled-back request leaves choreography rows behind |

### Chosen Option: **A — enlist** (recommended, pending the maintainer)

### Rationale

- It matches `SagaStoreADO`, `SagaStoreMongoDB` and ADR-050's Transactions row. The interface has no `SaveChangesAsync`, so EF must save inside the call. B wins for audit-like progress records that must survive a rollback.

**Class:** Dilemma

</details>

<details>
<summary><strong>14. Time, error text, names and provider scope</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The shared conventions**: `TimeProvider`; asynchronous calls with a `CancellationToken`; `ErrorMessage` documented as an error code or exception type; `ChoreographyStateStore{ADO,Dapper,EF,MongoDB}`; the 10 providers | Complies with the cited rules | One store per provider |
| **B) Deviate** (system clock, raw error text, other names, fewer providers) | Less work | Breaks a cited rule |

### Chosen Option: **A — the shared conventions**

### Rationale

- Only A complies. SQLite is out (ADR-024). Whether an in-memory store ships is Design Choice 17.

**Class:** Settled
**Settled by:** AGENTS.md section 3 (TimeProvider, async database calls, EncinaError.Message never in storage), section 4 (naming), section 5 (10 providers), ADR-024

</details>

<details>
<summary><strong>15. Tenant and module members</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Use the `TenantId` and `ModuleId` members that #762 adds, persist them and cover them in the store contract suite** | One owner for the shape; #762 expects this suite | This issue waits for the #762 pull request |
| **B) Add them in this issue** | No wait | Duplicates #762 |

### Chosen Option: **A — #762 owns the members**

### Rationale

- The merged #762 plan adds the two members to `IChoreographyState` under both of its options and names this issue's contract suite as their test. Its Design Choice 1 is a pending Dilemma that only decides who adds the routing slip members, so this row holds whatever the answer.

**Class:** Settled
**Settled by:** the #762 plan (Design Choices 1 and 4, `docs/plans/choreography-routing-slip-tenant-implementation-plan-762.md`)

</details>

<details>
<summary><strong>16. Size limits and string comparison</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ChoreographyStoreLimits` constants (correlation id 256, compensation id 256, saga and event type 1000, tenant and module 128); payloads unbounded; binary, case-sensitive collation; over-limit input throws `ArgumentException`** | Identical on every provider | Fixed limits |
| **B) Provider-default lengths and collations** | None | Case-insensitive ids on SQL Server and MySQL; truncation differs |

### Chosen Option: **A — shared limits**

### Rationale

- Follows `DeadLetterStoreLimits` and the collation note of `029_CreateDeadLetterMessagesTable.sql`.

**Class:** Trivial
**Settled by:** `DeadLetterStoreLimits` and `029_CreateDeadLetterMessagesTable.sql` (precedent, #583), AGENTS.md section 3 (provider coherence)

</details>

<details>
<summary><strong>17. Is an in-memory store shipped</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) None; tests use `FakeChoreographyStateStore` in `Encina.Testing.Fakes`** | Nothing non-durable can reach production | A local run needs a database |
| **B) A Development-only in-memory store in `Encina.Messaging`** | Local runs without a database | A second implementation to keep on the contract, and a startup rule to reject it outside Development |

### Chosen Option: **A — no in-memory store** (recommended, pending the maintainer)

### Rationale

- The #590 plan ships none for routing slips and `FakeDeadLetterStore` is the precedent for the test double. B wins if the runtime of Design Choice 4 is meant to be tried without infrastructure.

**Class:** Dilemma

</details>

<details>
<summary><strong>18. Resilience row: the issue defers retries, this plan finds none needed</strong></summary>

### Options Considered

The issue's table marks Resilience as deferred with a follow-up still to be opened.

| Option | Pros | Cons |
|--------|------|------|
| **A) Not applicable: a failed write returns a `Left`; connection retry is the provider's connection configuration; amend the issue table** | No second retry layer over the application's own | A transient fault reaches the caller |
| **B) Keep it deferred and open a follow-up issue for database retry of these stores** | Matches the issue as written | A per-store retry that the other messaging stores do not have |

### Chosen Option: **A — not applicable** (recommended, pending the maintainer)

### Rationale

- The other messaging stores add no retry of their own. B wins if the maintainer wants retries inside the stores for all messaging patterns.

**Class:** Dilemma

</details>

### Contract under the recommendations

All members take a trailing `CancellationToken cancellationToken = default`.

| Member | Returns |
|--------|---------|
| `CreateAsync(string correlationId, string sagaType, string? initialState)` | `Task<Either<EncinaError, Unit>>` |
| `GetAsync(string correlationId)` | `Task<Either<EncinaError, Option<IChoreographyState>>>` |
| `UpdateAsync(IChoreographyState state)` | `Task<Either<EncinaError, Unit>>` |
| `AddEventAsync(string correlationId, string eventType, string eventPayload)` | `Task<Either<EncinaError, Unit>>` |
| `AddCompensationAsync(string correlationId, string compensationId, string compensationPayload)` | `Task<Either<EncinaError, Unit>>` |
| `GetPendingCompensationsAsync(string correlationId)` | `Task<Either<EncinaError, IReadOnlyList<ChoreographyCompensation>>>` |
| `MarkCompensationCompletedAsync(string correlationId, string compensationId)` | `Task<Either<EncinaError, Unit>>` |
| `GetStuckSagasAsync(TimeSpan timeout, int batchSize)` | `Task<Either<EncinaError, IReadOnlyList<IChoreographyState>>>` |

`IChoreographyState` gains `int Version { get; set; }` (`TenantId` and `ModuleId` come from #762).

### Error codes and categories (ADR-062)

| Code | Category | Note |
|------|----------|------|
| `choreography.saga.not_found` (existing) | `NotFound` | A caller-supplied correlation or compensation id (R1) |
| `choreography.saga.already_exists` (existing) | `AlreadyExists` | Duplicate create or compensation |
| `choreography.saga.invalid_state` (existing) | `Conflict` | Append to a finished choreography |
| `choreography.state.concurrency_conflict` (new) | `Conflict` | Stale `Version` |
| `choreography.persistence.failed` (existing) | `Internal` | Non-transient driver fault |
| `choreography.persistence.unavailable` (new) | `Unavailable` | Connection failure where the driver distinguishes it |
| `choreography.tenant_required` (new) | `InvalidRequest` | `MultiTenancyMarker` registered and no usable tenant (R3) |

`FailedPrecondition` is not used (ADR-062 R2, until #3420). Errors are created by one factory, `ChoreographyStoreErrors`, with a `GetCategory` test per row.

---

## Implementation Phases

### Phase 1: Contract, Fake and Contract Suite

<details>
<summary><strong>Tasks</strong></summary>

1. Check that #762 is merged (`TenantId`, `ModuleId` on `IChoreographyState`); if not, stop.
2. **Modify** `Choreography/IChoreographyStateStore.cs` (the signatures above), `IChoreographyState.cs` (`Version`) and `ChoreographyErrorCodes.cs` (new codes).
3. **Create** `Choreography/ChoreographyCompensation.cs` (record, rejects blank id or payload), `ChoreographyStoreLimits.cs`, `ChoreographyStoreErrors.cs`.
4. **Create** `src/Encina.Testing.Fakes/Messaging/FakeChoreographyStateStore.cs` (constructor `(IRequestContextAccessor requestContextAccessor, TimeProvider? timeProvider = null, MultiTenancyMarker? tenancy = null)`) and `FakeChoreographyState.cs` with the same semantics; `PublicAPI.Unshipped.txt` of both packages.
5. **Create** `tests/Encina.ContractTests/Messaging/Choreography/ChoreographyStateStoreContract.cs` (abstract, like `DeadLetterStoreContract`: round trip including `TenantId`, `ModuleId`, `Version`; tenant isolation; both tenancy modes, with and without `MultiTenancyMarker`, including the denial of a missing and of a `default` ambient tenant and the `UpdateAsync` tenant mismatch; every code of the table; compensation order; stuck selection) and `FakeChoreographyStateStoreContractTests.cs`; property tests `tests/Encina.PropertyTests/Messaging/Choreography/ChoreographyStateStorePropertyTests.cs`. The same pull request (C2) adds the `Compile Include` link of the contract file to `Encina.IntegrationTests.csproj` (the dead letter precedent), so every provider pull request can derive it in any order.

Methods stay small enough for CRAP <= 10 (one validation helper, one status rule).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). IChoreographyStateStore (src/Encina.Messaging/Choreography/) has no
implementation. Plan: docs/plans/choreography-state-stores-implementation-plan-592.md; apply its
Maintainer Decisions (recommendations are not decisions). #762 added TenantId/ModuleId to IChoreographyState.

TASK:
Pull request C1: change the contract, add ChoreographyCompensation, ChoreographyStoreLimits,
ChoreographyStoreErrors, the fake store, its unit and guard tests and manifest rows.
Pull request C2: the abstract ChoreographyStateStoreContract, its fake derivation and the property tests.

KEY RULES:
- No compatibility overloads. Every error through ChoreographyStoreErrors with an ADR-062 category.
- TimeProvider only. Test data timestamps are whole seconds (MongoDB keeps milliseconds).

REFERENCE FILES:
- src/Encina.Messaging/Choreography/*.cs
- src/Encina.Testing.Fakes (FakeDeadLetterStore)
- tests/Encina.ContractTests/Messaging/DeadLetter/DeadLetterStoreContract.cs
```

</details>

---

### Phase 2: Registration, Health Check and Logging

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `MessagingConfiguration.cs` (`UseChoreography`, `ChoreographyOptions`; add to `IsAnyPatternEnabled` and the pattern flag list) and `MessagingServiceCollectionExtensions.cs` (`AddChoreographyStateStoreServices<TStore>(bool, ChoreographyOptions)`).
2. **Create** `Health/ChoreographyHealthCheck.cs` (`EncinaHealthCheck`, `DefaultName` `encina-choreography`, static tags; `GetStuckSagasAsync(options.SagaTimeout, batch)`; a store `Left` gives Unhealthy with the code only).
3. **Create** `Choreography/ChoreographyStateLog.cs` (`[LoggerMessage]`: 13300 stuck choreographies detected, 13301 store query failed with the error code).
4. **Register** `MessagingChoreography = (13300, 13349)` in `src/Encina/Diagnostics/EventIdRanges.cs` (Encina `PublicAPI.Unshipped.txt`), add it to the `Encina.Messaging` entry of `AssemblyRanges`, and add the row to `docs/engineering/eventid-block-registry.md`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Phase 1 merged the contract and fake. No choreography registration exists.

TASK:
Pull request C3: the configuration flag, AddChoreographyStateStoreServices, the health check, the log
messages and the EventId range 13300-13349, with unit, guard and DI tests.

KEY RULES:
- TryAdd registration; the application's own store wins in any order; false registers nothing.
- The DI test builds with ValidateOnBuild and ValidateScopes and uses the fake as TStore.
- EncinaError.Message never reaches logs or health data.

REFERENCE FILES:
- src/Encina.Messaging/MessagingServiceCollectionExtensions.cs (AddDeadLetterQueueServices)
- src/Encina.Messaging/Health/DeadLetterHealthCheck.cs
- src/Encina/Diagnostics/EventIdRanges.cs
```

</details>

---

### Phase 3: ADO.NET Stores (SQL Server, PostgreSQL, MySQL)

<details>
<summary><strong>Tasks</strong></summary>

1. Per package `Choreography/ChoreographyStateEntity.cs` and `ChoreographyStateStoreADO.cs : IChoreographyStateStore`, constructor `(IDbConnection connection, IRequestContextAccessor requestContextAccessor, IDbTransactionAccessor? transactionAccessor = null, TimeProvider? timeProvider = null, MultiTenancyMarker? tenancy = null)`; the marker is resolved by DI when registered (Design Choice 8).
2. Per package `Scripts/0NN_CreateChoreographyTables.sql` (next free number at implementation time; #590 and other plans claim numbers too). Time columns `datetime2(7)` / `timestamptz` / `DATETIME(6)`; binary collations on SQL Server and MySQL; `TOP (@n)` or `LIMIT @n` per database.
3. Schema in `tests/Encina.TestInfrastructure/Schemas/{SqlServer,PostgreSql,MySql}Schema.cs` and the fixtures (the contract link comes from C2).
4. Registration pull request: `ServiceCollectionExtensions.cs`, `Tenancy/TenancyServiceCollectionExtensions.cs`, `Scripts/000_CreateAllTables.sql`; its DI test covers a host with and without `AddEncinaTenancy`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Phases 1-2 are merged. Each ADO provider is two pull requests: (a) store, entity, script, test schema,
unit, guard and contract integration tests; (b) registration, script aggregate, DI test.

TASK:
Implement ChoreographyStateStoreADO for the database of the brief.

KEY RULES:
- Parameterized SQL, OpenAsync/ExecuteNonQueryAsync with the CancellationToken, DbLease.Enlisted.
- Multi-statement writes are one transaction (Design Choice 13); appends update the parent row first.
- Duplicate-key errors map to already_exists (SQL Server 2627/2601, PostgreSQL 23505, MySQL 1062).
- Same observable behaviour on the three databases; the shared contract runs on each.

REFERENCE FILES:
- src/Encina.ADO.SqlServer/Sagas/SagaStoreADO.cs
- src/Encina.ADO.SqlServer/DeadLetter/DeadLetterStoreADO.cs
- src/Encina.ADO.SqlServer/Scripts/029_CreateDeadLetterMessagesTable.sql
```

</details>

---

### Phase 4: Dapper Stores (SQL Server, PostgreSQL, MySQL)

<details>
<summary><strong>Tasks</strong></summary>

1. Per package `Choreography/ChoreographyStateEntity.cs` and `ChoreographyStateStoreDapper.cs`, same constructor shape as ADO.
2. Per package script with the same schema as Phase 3 (the test schema classes already exist from Phase 3).
3. Registration pull request: `ServiceCollectionExtensions.cs`, tenancy extensions, `000_CreateAllTables.sql` where the package has one.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT:
The ADO store of the same database fixes the SQL and the semantics.

TASK:
Implement ChoreographyStateStoreDapper for the database of the brief, in two pull requests as for ADO.

KEY RULES:
- CommandDefinition with the CancellationToken on every call; the same transaction rules as ADO.

REFERENCE FILES:
- src/Encina.Dapper.SqlServer/DeadLetter/DeadLetterStoreDapper.cs
- the merged ADO choreography store of the same database
```

</details>

---

### Phase 5: EF Core Store (SQL Server, PostgreSQL, MySQL)

<details>
<summary><strong>Tasks</strong></summary>

1. In `src/Encina.EntityFrameworkCore/Choreography/`: `ChoreographyStateEntity.cs`, `ChoreographyEventEntity.cs`, `ChoreographyCompensationEntity.cs`, `ChoreographyStateConfiguration.cs` (keys, indexes, `Version` concurrency token) and `ChoreographyStateStoreEF.cs : IChoreographyStateStore` (constructor `(DbContext dbContext, IRequestContextAccessor requestContextAccessor, TimeProvider? timeProvider = null, MultiTenancyMarker? tenancy = null)`; the DI test covers both tenancy modes).
2. `TestEFDbContext` gets the three sets.
3. `ServiceCollectionExtensions.cs` registration; integration classes for the three EF collections.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT:
One package serves three EF providers. EF has no SaveChangesAsync member on this interface.

TASK:
E1: entities, configuration, store, unit, guard and SQL Server contract tests.
E2: registration, PostgreSQL and MySQL contract classes, DI test.

KEY RULES:
- The store saves inside each member (Design Choice 13); DbUpdateConcurrencyException is the
  concurrency conflict Left; the EventCount increment uses ExecuteUpdateAsync inside the transaction.
- No global tenant query filter may hide rows from GetStuckSagasAsync.

REFERENCE FILES:
- src/Encina.EntityFrameworkCore/DeadLetter/
- src/Encina.EntityFrameworkCore/ServiceCollectionExtensions.cs
```

</details>

---

### Phase 6: MongoDB Store

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.MongoDB/Choreography/ChoreographyStateDocument.cs` (compound `_id`, event and compensation arrays) and `ChoreographyStateStoreMongoDB.cs` (it takes `IRequestContextAccessor` and an optional `MultiTenancyMarker` like the other stores; the DI test of M2 covers both tenancy modes).
2. `EncinaMongoDbOptions.cs` (`UseChoreography`, `ChoreographyOptions`, collection `choreography_states`) and `MongoDbIndexCreator.cs` (index on status and last update). Any log message uses the existing MongoDB range.
3. Registration pull request: `ServiceCollectionExtensions.cs`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT:
MongoDB stores one choreography per document under Design Choice 2 A.

TASK:
M1: document, store, options, index, tests. M2: registration and DI test.

KEY RULES:
- $push and $inc for appends; filters carry _id and, for UpdateAsync, Version; the session of
  IMongoSessionAccessor on every call; duplicate key (11000) maps to already_exists.

REFERENCE FILES:
- src/Encina.MongoDB/Sagas/SagaStoreMongoDB.cs
- src/Encina.MongoDB/DeadLetter/DeadLetterStoreMongoDB.cs
- src/Encina.MongoDB/EncinaMongoDbOptions.cs, MongoDbIndexCreator.cs
```

</details>

---

### Phase 7: Observability

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.OpenTelemetry/MessagingStores/InstrumentedChoreographyStateStore.cs`: `ActivitySource` `Encina.Messaging.Choreography`; spans `encina.choreography.*`; counter `encina.choreography.store.operations` and histogram `encina.choreography.store.duration` (unit `s`), tags operation and outcome (ADR-054 naming and D6).
2. Tenant attribute and metric tag only when multi-tenancy is on (`MultiTenancyMarker` registered; the decorator receives it and the request context accessor as optional dependencies; ADR-054 D4). No correlation id, payload or error text on spans or metrics; the error code only.
3. `ServiceCollectionExtensions.cs`: `DecorateService<IChoreographyStateStore>` and the source registration.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```text
CONTEXT:
All stores are merged. Telemetry is added once by a decorator.

TASK:
Add InstrumentedChoreographyStateStore and its registration with unit and guard tests.

KEY RULES:
- No per-provider meter. ADR-054 names; durations in seconds; no _total suffix.

REFERENCE FILES:
- src/Encina.OpenTelemetry/MessagingStores/InstrumentedDeadLetterStore.cs
- src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs
- docs/architecture/adr/054-observability-conventions-and-trace-propagation.md
```

</details>

---

### Phase 8: Testing

<details>
<summary><strong>Tasks</strong></summary>

1. Integration: the shared contract on all 10 providers through `ADO-`, `Dapper-`, `EFCore-` collections and `MongoDbCollection`, plus per-provider concurrency facts (two appends in parallel keep both and `EventCount` 2; two stale updates give one success and one conflict); `ClearAllDataAsync` in `InitializeAsync`; never a `.md` justification.
2. Load: one load test of concurrent appends to one correlation id; a benchmark justification file.
3. Coverage and CRAP measured with `coverage-report.cs` in each pull request.

#### Per-file coverage targets (percent, per flag)

Modified files with existing targets keep at least the manifest value (never lowered).

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `ChoreographyStateStore{ADO,Dapper}.cs` (6) | 95 | 8 | 0 | 0 | 90 | Like the dead letter stores; only constructor and argument checks are guard-reachable; contract and properties run on the fake, behaviour on the database in integration |
| `ChoreographyStateStoreEF.cs`, `ChoreographyStateStoreMongoDB.cs` | 95 | 8 | 0 | 0 | 85 | Same reason; fault branches are unit tested |
| `ChoreographyStateEntity.cs` and EF child entities, `ChoreographyStateDocument.cs` | 100 | 0 | 0 | 0 | 90 | Property bags with no validated parameter |
| `ChoreographyStateConfiguration.cs` | 90 | 8 | 0 | 0 | 90 | One argument check; the model is built by every EF run |
| `ChoreographyCompensation.cs` | 100 | 90 | 80 | 0 | 0 | The constructor validation is the only executable code and the guard tests reach it |
| `ChoreographyStoreErrors.cs` | 100 | 30 | 80 | 0 | 0 | A factory: guard tests reach only its argument checks, the codes and categories are asserted by unit and contract tests |
| `ChoreographyStoreLimits.cs` | 0 | 0 | 0 | 0 | 0 | Constants only, no executable code |
| `IChoreographyStateStore.cs`, `IChoreographyState.cs` | 0 | 0 | 0 | 0 | 0 | Interfaces without executable code (the #762 entry) |
| `ChoreographyErrorCodes.cs` (no targets today) | 0 | 0 | 0 | 0 | 0 | Constants only |
| `EventIdRanges.cs` | 95 | 0 | 0 | 0 | 0 | Manifest value; the allocation tests read every range |
| `FakeChoreographyStateStore.cs` | 90 | 25 | 90 | 60 | 0 | Guard tests reach only the argument checks; contract and property suites run the behaviour |
| `FakeChoreographyState.cs` | 100 | 0 | 60 | 0 | 0 | Property bag |
| `ChoreographyHealthCheck.cs` | 95 | 8 | 0 | 0 | 0 | Mocked store; only the constructor is a guard |
| `ChoreographyStateLog.cs` | 60 | 0 | 0 | 0 | 0 | Source-generated logging |
| `InstrumentedChoreographyStateStore.cs` | 90 | 8 | 0 | 0 | 0 | Like `InstrumentedDeadLetterStore.cs`; only the constructor and argument checks are guard-reachable |
| `MessagingConfiguration.cs` | 95 | 0 | 0 | 0 | 0 | Manifest value; settings class |
| `MessagingServiceCollectionExtensions.cs` | 95 | 60 | 0 | 0 | 70 | Manifest values; DI tests reach the new method |
| ADO.SqlServer `ServiceCollectionExtensions.cs` | 55 | 55 | 0 | 0 | 40 | Manifest values |
| ADO.PostgreSQL and ADO.MySQL `ServiceCollectionExtensions.cs` | 60 | 55 | 0 | 0 | 40 | Manifest values |
| ADO `TenancyServiceCollectionExtensions.cs` (3) | 90 | 0 | 0 | 0 | 35 | Manifest values (no guard target) |
| Dapper.SqlServer `ServiceCollectionExtensions.cs` | 52 | 5 | 0 | 0 | 0 | Manifest values |
| Dapper.PostgreSQL and Dapper.MySQL `ServiceCollectionExtensions.cs` | 60 | 5 | 0 | 0 | 0 | Manifest values |
| Dapper `TenancyServiceCollectionExtensions.cs` (3) | 90 | 25 | 0 | 0 | 0 | Manifest values |
| EF `ServiceCollectionExtensions.cs` | 64 | 60 | 0 | 0 | 40 | Manifest values |
| MongoDB `ServiceCollectionExtensions.cs` | 55 | 2 | 0 | 0 | 20 | Manifest values |
| `EncinaMongoDbOptions.cs` | 95 | 65 | 0 | 0 | 85 | Manifest values |
| `MongoDbIndexCreator.cs` | 80 | 10 | 0 | 0 | 0 | Manifest values |
| OpenTelemetry `ServiceCollectionExtensions.cs` | 90 | 35 | 0 | 0 | 0 | Manifest values |

C1 declares the unit and guard targets of the files it creates; C2 adds their contract and property targets to the manifests together with those tests.

Guard tests per pull request (every non-zero guard target has one): `ChoreographyStoreContractGuardTests` (C1: compensation, errors, fake), `ChoreographyRegistrationGuardTests` (C3, and extended by each registration pull request for the files it changes), `ChoreographyStateStore{ADO|Dapper|EF|MongoDB}<Database>GuardTests` (each store pull request; the EF one also covers the configuration, the MongoDB one the options and index creator), `InstrumentedChoreographyStateStoreGuardTests` (T, also its registration extension).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 8</strong></summary>

```text
CONTEXT:
Per-flag coverage obligations (AGENTS.md section 9) apply to every file this feature touches.

TASK:
Write the integration, concurrency, load and justification files of Phase 8 and measure coverage.

KEY RULES:
- Shared collection fixtures only; Shouldly; each guard target has its guard test in the same PR.

REFERENCE FILES:
- tests/Encina.IntegrationTests/ADO/SqlServer/DeadLetter/DeadLetterStoreADOTests.cs
- .github/scripts/coverage-report.cs
```

</details>

---

### Phase 9: Documentation, Finalization and Pull Request Split

<details>
<summary><strong>Tasks</strong></summary>

1. XML docs; changelog fragments `592-choreography-store-contract.changed.md` (C1) and `592-choreography-stores.added.md` (last PR); package READMEs; a configuration guide that states: no runtime yet, payloads unencrypted and not purged; `docs/INVENTORY.md`.
2. ADR number assigned when the ADR pull request opens, only if the answers to Design Choices 1, 4 or 6 set a policy.
3. Pull requests, each at most 15 files and 1,500 lines, each building and passing alone:

| PR | Content | Files | Lines (approx.) |
|----|---------|-------|-----------------|
| C1 | Contract (6 source), `PublicAPI` ×2, fake (2), unit and guard test files, 2 manifests, fragment | 15 | 1,200 |
| C2 | Contract suite, fake derivation, property tests, contract link in `Encina.IntegrationTests.csproj`, 2 manifests | 6 | 900 |
| C3 | Configuration, registration, health, log, `EventIdRanges`, 2 `PublicAPI`, block registry, allocation test, unit, DI and guard tests, manifest | 13 | 900 |
| A-SS-a | ADO SQL Server: entity, store, `PublicAPI` none (RS0016 suppressed), script, test schema, fixture, unit, guard, integration, manifest | 9 | 1,450 |
| A-PG-a, A-MY-a | Same | 9 each | 1,350 |
| A-*-b (3) | `ServiceCollectionExtensions`, tenancy, `000_CreateAllTables.sql`, DI test, guard test, schema scripts test, manifest | 7 each | 400 |
| D-*-a (3) | Entity, store, script, unit, guard, integration, manifest | 7 each | 1,200 |
| D-*-b (3) | As A-*-b | 6-7 each | 350 |
| E1 | 3 entities, configuration, store, test context, fixture, unit, guard, integration, manifest | 11 | 1,500 |
| E2 | Registration, 2 integration classes, 2 fixtures, DI test, guard test, manifest | 8 | 450 |
| M1 | Document, store, options, index creator, unit, guard, integration, manifest | 8 | 1,200 |
| M2 | Registration, DI test, guard test, manifest | 4 | 250 |
| T | Decorator, registration, unit, guard, manifest | 5 | 500 |
| L | Load test, benchmark justification | 2 | 200 |
| Z | READMEs, guide, INVENTORY, final fragment (`Fixes #592`) | up to 14 | 400 |

If a store pull request exceeds 1,500 lines when briefed, its integration class moves to the `-b` pull request together with that store's integration target.

**Merge order**: #762, then C1, C2, C3, then the providers (the ADO pull request of a database before the Dapper one, which reuses its test schema), then T, L, Z. Pull requests that touch shared files (`ServiceCollectionExtensions.cs` per package, `000_CreateAllTables.sql`, test schemas and fixtures, script numbers, `MessagingServiceCollectionExtensions.cs`, `EventIdRanges.cs`, `PublicAPI`, manifests) merge one at a time and are rebased against #590 and #594, which touch the same files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 9</strong></summary>

```text
CONTEXT:
The stores and decorator are merged.

TASK:
Write the READMEs, guide and changelog fragment (docs-writer and mechanical-fixer) and close the issue.

KEY RULES:
- English only; no hand-typed coverage figures; never edit CHANGELOG.md.

REFERENCE FILES:
- changelog.d/README.md
- .claude/skills/encina-docs/SKILL.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| Enterprise Integration Patterns, choreography-based saga | Participants react to events; progress and compensations are tracked | The state, event and compensation storage |
| SPEC-000 DEC-009 | Items not listed in section 6 are inside 1.0 | Scope |
| ADR-050 line 53 | Module dependency row | Design Choice 6 |
| ADR-062 | Error categories | Error table |
| ADR-054 | Telemetry names, tenant tag | Phase 7 |
| ADR-024, ADR-021, ADR-018 | Provider matrix, EventIds, cross-cutting | Scope, ids, matrix |
| SPEC-002 REQ-061 | Tenant for capabilities SPEC-002 adds or changes | Design Choices 7, 8 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| Choreography contract, options, codes | `src/Encina.Messaging/Choreography/` | Starting point |
| `EitherHelpers.TryAsync` | `src/Encina/Results/EitherHelpers.cs` | Driver faults to `Left`, cancellation rethrown |
| `IDbTransactionAccessor`, `DbLease`, `IMongoSessionAccessor` | `src/Encina.Messaging/Transactions/`, `Encina.MongoDB` | Enlistment |
| Dead letter stores and contract suite | `*/DeadLetter/`, `tests/Encina.ContractTests/Messaging/DeadLetter/` | Pattern for stores, scripts, shared contract |
| `AddDeadLetterQueueServices` | `MessagingServiceCollectionExtensions.cs` | Pattern for the registration helper |
| `InstrumentedDeadLetterStore` | `src/Encina.OpenTelemetry/MessagingStores/` | Decorator pattern |
| Shared collections | `tests/Encina.IntegrationTests` | The 10 providers |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | 13300-13349 (`MessagingChoreography`, new) | 13300 and 13301 used; Per #4790 (decided), the 12200-12999 tail is filled first; it has no free 50-id slot, so this plan takes the next free one. |
| ADO, Dapper, EF Core, MongoDB packages | existing database package ranges | Only if a provider needs a message; next free ids inside the range (#4007 DB-2 may move them first) |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production code | ~45 | Contract, health, log, 6 ADO/Dapper stores and entities, EF and MongoDB types, decorator, registrations |
| SQL scripts | ~12 | 6 table scripts and the aggregate scripts |
| Tests and test infrastructure | ~65 | Unit, guard, contract, property, integration, DI, load |
| Manifests, `PublicAPI`, registry | ~20 | Per pull request |
| Documentation | ~14 | READMEs, guide, INVENTORY, fragments |
| **Total** | **~155** | 22 pull requests |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
Encina is a .NET 10 / C# 14 library, pre-1.0. Database category: ADO.NET, Dapper and EF Core on SQL
Server, PostgreSQL and MySQL, plus MongoDB. IChoreographyStateStore exists with no implementation and no
runtime. Plan: docs/plans/choreography-state-stores-implementation-plan-592.md (apply the Maintainer
Decisions; recommendations are not decisions).

IMPLEMENTATION OVERVIEW:
1. Contract changes, fake and shared contract suite (C1, C2).
2. Registration flag, helper, health check, log range 13300-13349 (C3).
3. Ten provider stores, two pull requests each (EF counts once), then decorator, load test, docs.

KEY PATTERNS:
- Either returns, ADR-062 categories through one factory, TimeProvider, async with CancellationToken.
- (tenant key, correlation id) is the key; missing tenant with tenancy on fails closed.
- Optimistic Version on UpdateAsync; appends serialize on the parent row and never bump Version.
- TryAdd registration; DI tests with ValidateOnBuild and ValidateScopes.
- Shared collection fixtures; guard test for every non-zero guard target.

REFERENCE FILES:
- src/Encina.Messaging/Choreography/IChoreographyStateStore.cs, IChoreographyState.cs
- src/Encina.ADO.SqlServer/Sagas/SagaStoreADO.cs, DeadLetter/DeadLetterStoreADO.cs
- tests/Encina.ContractTests/Messaging/DeadLetter/DeadLetterStoreContract.cs
- src/Encina.OpenTelemetry/MessagingStores/InstrumentedDeadLetterStore.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ⏭️ | Deferred to #699 (waits for this issue and #1467) |
| 2 | OpenTelemetry | ✅ | Phase 7 decorator for all 10 providers; tenant tag per ADR-054 D4 |
| 3 | Structured Logging | ✅ | Range 13300-13349; provider messages in the existing database ranges |
| 4 | Health Checks | ✅ | `ChoreographyHealthCheck` registered by the helper (Phase 2) |
| 5 | Validation | ✅ | Argument and limit checks on every public member, with guard tests |
| 6 | Resilience | ❌ | Design Choice 18 (the issue marks it deferred): connection retry is the provider's connection configuration and a failed write returns a `Left` |
| 7 | Distributed Locks | ⏭️ | As in the issue, follows Design Choice 3: no lock under option A (optimistic concurrency and row locks), one arrives only under option B; tracked by this issue |
| 8 | Transactions | ✅ | Design Choice 13; multi-statement writes are one transaction |
| 9 | Idempotency | ⏭️ | Duplicate events cannot be detected without an event id; follow-up issue "Choreography state store cannot detect a redelivered event" (no number yet: the orchestrator opens it) |
| 10 | Multi-Tenancy | ✅ | Design Choices 7, 8, 15; tenant isolation facts in the contract |
| 11 | Module Isolation | ✅ | `ModuleId` persisted from the context (#762 member) |
| 12 | Audit Trail | ⏭️ | Transition audit follows the pattern of #750; follow-up issue "Choreography state transitions have no audit trail" (no number yet: the orchestrator opens it) |

---

## Prerequisites & Dependencies

| Prerequisite | Status | Notes |
|--------------|--------|-------|
| #762 (`TenantId`, `ModuleId` on `IChoreographyState`) | Open, plan merged | Hard: merge before C1 |
| #1257 reserved tenant id | Open | Design Choice 7 follows it; its resolver is not required (the store reads the accessor and `MultiTenancyMarker`) |
| #747 module normalizer | Open | Used when present |
| #593 event-sourced store | Open | Builds on C1 and C2 |
| #699 cache decorator | Open | Starts after this issue and #1467; if Design Choice 1 is A, its Settled row that rests on `Task`-returning members must be revisited |
| Two follow-up issues (matrix rows 9 and 12) | Not opened | The orchestrator opens them before this plan merges and puts their numbers in the matrix |
| #590, #594 | Open | Share registration, script and test files; not blocking |

---

## Next Steps

1. When work starts, the maintainer answers Design Choices 1 to 13, 17 and 18; the answers go into `## Maintainer Decisions` and the markers are removed. The issue's cross-cutting table is amended to the answers (rows 6, 7, 9 and 12).
2. If Design Choice 4 is A, the runtime stays with #1467 until the maintainer asks for it as a feature.
3. Brief C1 after #762 merges.
