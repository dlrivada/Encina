# Implementation Plan: `ChoreographyStateStoreMarten`, the Event-Sourced Choreography State Store

> **Issue**: [#593](https://github.com/dlrivada/Encina/issues/593)
> **Type**: Feature
> **Parent**: [#875](https://github.com/dlrivada/Encina/issues/875) (EPIC)
> **Related**: #592 (database stores; owns the contract this plan implements), #762 (`TenantId`/`ModuleId`), #591 (routing slip counterpart), #584 (Marten dead letter store, model precedent), #699 (cache), #1467 (no runtime), #1513 (ADR-027 statement)
> **Complexity**: Medium (1 provider)
> **Estimated Scope**: ~700-900 lines of production code + ~1,500 lines of tests; 5 pull requests (Phase 4)

---

## Summary

Implement `IChoreographyStateStore`, **with the contract that #592 merges**, on Marten (PostgreSQL, ADR-027) as `ChoreographyStateStoreMarten`, so an application that runs Marten keeps choreography progress in the same database as its events. Marten is the scope of this plan; the EventStoreDB half of the issue is Design Choice 1.

What exists today (verified on `origin/main` `44704e048`):

- `IChoreographyStateStore` has no implementation; nothing implements `IChoreographyEventBus` or `IChoreographyState`; there is no choreography registration (#1467).
- `src/Encina.Marten` has aggregate repositories, snapshots, versioning and projections, no choreography code. It already references `Encina.Messaging`, and it has no `PublicAPI.*.txt` files.
- `src/Encina.EventStoreDB` does not exist. `Directory.Packages.props` still pins `EventStore.Client.Grpc.Streams`.
- ADR-027 makes `Encina.Marten` the event-sourcing provider and excludes `Encina.EventStoreDB` from new features; SPEC-000 DEC-009 (later) puts everything not listed in its section 6 inside 1.0.
- The sketches of the issue use types and members that do not exist (`ChoreographyState`, `UpdateStateAsync`, `DateTime.UtcNow`).

- **Affected packages**: `Encina.Marten` (or a new package, Design Choice 4), `Encina` (EventId range only).
- **Provider category**: event sourcing, outside the 10-provider database matrix (`AGENTS.md` section 5).

---

## Design Choices

<details>
<summary><strong>1. Does the EventStoreDB half stay in this issue</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Marten only; EventStoreDB is not built here** | Follows ADR-027 literally; no new package | SPEC-000 section 6 may need a row; differs from the recommendation of the #576 and #585 plans |
| **B) Build `ChoreographyStateStoreEventStoreDB` on the shared package of #585 and amend ADR-027** | Follows SPEC-000 DEC-009; consistent with #576 and #585 | A second store for a package that does not exist; an ADR amendment |

### Chosen Option: **A — Marten only** (recommended, pending the maintainer)

### Rationale

- The two documents disagree, so the maintainer decides. This plan delivers Marten under either answer; under B an EventStoreDB plan is added on top of the #585 package skeleton.
- It is one question for #576, #585, #591 and #593 and should be answered once. The #576 and #585 plans recommend building; A here reflects that a choreography store has no consumer yet (#592 Design Choice 4). B wins if DEC-009 is meant to cover EventStoreDB.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Marten persistence model</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One event stream per choreography plus a projected read model** (the original idea) | History is the primary record | Events carry state data and payloads that cannot be erased; `GetStuckSagasAsync` and pending compensations run on a projection; projection registration and rebuild become failure modes |
| **B) One document per choreography** | Smallest design; exact queries | Loses the history that motivates this issue |
| **C) A document for the state (events and compensations inside it) plus a content-free event stream for the lifecycle** | Exact queries and history; payloads stay in an erasable document | Two writes per change in one session |

### Chosen Option: **C — document plus content-free history** (recommended, pending the maintainer)

### Rationale

- It is the model recommended for #584. The events carry correlation hash, instants, status names, event type and compensation id; never `StateData`, payloads or `ErrorMessage`. The tenant is not stored in them.
- A wins when the full payload history is the product and nothing must ever be erased; B when nobody reads history. Under C no projection exists.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Document and stream identity</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Document id is an injective, length-prefixed string of tenant key and correlation id; the stream id is a `Guid` derived from the same string (SHA-256)** | Works beside the `Guid` aggregates of `Encina.Marten` | Stream ids are not readable; a hash collision is negligible, not impossible |
| **B) Require string stream identity in the host's Marten store** | Readable keys | Conflicts with `Guid` aggregates in the same store |
| **C) A separate ancillary Marten store with string identity** | Both identities work | More configuration; no shared session with the main store |

### Chosen Option: **A — derived identity** (recommended, pending the maintainer)

### Rationale

- No two (tenant key, correlation id) pairs produce the same document id, because the tenant length prefixes the string. The tenant key is the one of #592 Design Choice 7.
- When the host uses string stream identity or conjoined event tenancy, registration throws an `InvalidOperationException` naming the setting (fail closed at startup). B wins in a host dedicated to choreography. Applies only when events are written (Design Choice 2 A or C).

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Package placement</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `Choreography/` folder in `Encina.Marten`** | No new package; the `Encina.Messaging` reference exists | The package gains a surface some users never enable |
| **B) A new `Encina.Marten.Choreography` package** | Package-level opt-in | New csproj, manifest, README and public API files |

### Chosen Option: **A — folder** (recommended, pending the maintainer)

### Rationale

- A is the pattern of the 10 database providers and of the #584 recommendation. B wins if the maintainer wants each Marten capability versioned alone.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Session scope</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A lightweight session per operation, opened from `IDocumentStore`, saved immediately** | A failure is a `Left` of the call that caused it; never flushes the application's pending writes | Cannot commit with the application's own Marten writes |
| **B) The scoped `IDocumentSession`, saved inside each member** | Commits with the application's unit of work | Saves whatever else the caller has pending |

### Chosen Option: **A — own session** (recommended, pending the maintainer)

### Rationale

- #592 Design Choice 13 recommends that database stores join an ambient transaction. A Marten session offers no transaction a store can join without also saving the caller's pending operations, so A is recommended here even under #592 A. B wins if choreography progress must be atomic with the application's Marten writes.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Concurrent writes on one document</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Every write loads the document and stores it under Marten's optimistic revision; appends retry on a revision conflict a bounded number of times (5)** | Same observable contract as the databases; no raw SQL | A very busy choreography can exhaust the retries |
| **B) Server-side patch operations for appends** | No retry loop | Terminal-status and duplicate checks need a second round trip or a patch condition; patch behaviour couples to the JSON shape |

### Chosen Option: **A — revision and bounded retry** (recommended, pending the maintainer)

### Rationale

- The `Version` member of the contract (#592 Design Choice 3) is a plain property, **not** the Marten revision: appends change the revision and must not change `Version`. `UpdateAsync` returns the concurrency conflict only when `Version` differs; a revision conflict caused by an append is retried.
- Exhausted retries return `Left` `choreography.state.concurrency_conflict` (`Conflict`). B wins when appends per choreography are very frequent.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Tenant isolation mechanism</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `TenantId` stored on the document and part of its id; keyed reads build the id from the resolved tenant** | Same behaviour as the database stores; the recovery read covers all tenants | Isolation is enforced by the store, not by Marten |
| **B) Marten conjoined tenancy** | Isolation enforced by the session | The stuck query needs every tenant; changes the tenancy style of the host's store |

### Chosen Option: **A — stored tenant** (recommended, pending the maintainer)

### Rationale

- A keeps the contract of #592 (Design Choices 7 and 8, including the missing-tenant `Left`, taken from `MultiTenancyMarker` as `DeadLetterManager` does) identical across providers. B wins if the host already uses conjoined tenancy for everything.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Registration surface</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `AddEncinaChoreographyMarten(...)` calling the shared helper of #592** | Follows the satellite `AddEncina{Feature}{Provider}` shape | A different surface from a `UseChoreography` flag |
| **B) A `UseChoreography` flag on `EncinaMartenOptions`** | Mirrors #592 Design Choice 5 A | Marten options gain messaging settings |

### Chosen Option: **A — extension method** (recommended, pending the maintainer)

### Rationale

- The method registers the schema configurator and delegates to `AddChoreographyStateStoreServices<ChoreographyStateStoreMarten>`, so the store, options and health check are registered with `TryAdd`. B wins if the maintainer wants one flag spelling on every provider.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Contract, names, time, test doubles</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Implement exactly the contract #592 merges (return types, codes, categories, limits, stuck selection, retention); `ChoreographyStateStoreMarten`; `TimeProvider`; error codes only in storage and logs; no in-memory store** | One behaviour on every provider | Waits for #592 |
| **B) A Marten-specific contract or conventions** | Free to use Marten features | Breaks provider coherence |

### Chosen Option: **A — the #592 contract and the shared conventions**

### Rationale

- The issue states that this work implements what #592 merges; only A keeps providers interchangeable. Unit tests mock `IDocumentStore`; integration tests use real PostgreSQL.

**Class:** Settled
**Settled by:** #593 (Alternatives, item 4), ADR-019, AGENTS.md sections 3, 4 and 5 (TimeProvider, error text, naming, no in-memory event-sourced store, provider coherence)

</details>

<details>
<summary><strong>10. Resilience row: the issue includes connection retries</strong></summary>

### Options Considered

The issue's table marks Resilience as included ("Retry event store connection failures").

| Option | Pros | Cons |
|--------|------|------|
| **A) No retry in the store beyond the revision conflict of Design Choice 6; connection retry is the host's Marten configuration; amend the issue row** | No second retry layer | A transient connection fault reaches the caller as a `Left` |
| **B) Retry connection failures inside the store (bounded)** | Matches the issue as written | A retry the database stores of #592 do not have; stacks on the host's own |

### Chosen Option: **A — no store-level connection retry** (recommended, pending the maintainer)

### Rationale

- It keeps the behaviour of #592 across providers. B wins if hosts of this store run without any retry configured and expect the library to absorb faults.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Idempotency row: redelivered events</strong></summary>

### Options Considered

The issue's table marks Idempotency as included ("Idempotent state transition events"). State transitions are covered by the `Version` check and the #592 duplicate rules; `AddEventAsync` has no event id.

| Option | Pros | Cons |
|--------|------|------|
| **A) Cover transitions; leave redelivered events to the contract follow-up; amend the issue row** | Same behaviour as every provider | A redelivered event is recorded twice until the contract has an id |
| **B) Deduplicate events in this store by a hash of type and payload** | Redeliveries are absorbed here | Two legitimate identical events collapse into one; differs from the database stores |

### Chosen Option: **A — follow the contract** (recommended, pending the maintainer)

### Rationale

- The fix belongs in the shared contract. B wins only if every event payload is known to be unique.

**Class:** Dilemma

</details>

---

## Implementation Phases

### The issue's acceptance criteria under Design Choice 2

The phases below are written for option C. The issue asks for "Event types and aggregate definition" and "Projection for read model (current state)". Under C the document is the read model and there is no aggregate and no projection, so the maintainer's answer must amend those two criteria.

- **Under A**: the events carry the state; add an aggregate, a single-stream projection that builds the read model and its registration in the schema configurator, with at least one integration test that registers the projection with a real store (`AGENTS.md` section 3). Design Choice 6 becomes expected-version appends, and pull request 1 splits into events and aggregate, then projection and store.
- **Under B**: no `ChoreographyLifecycleEvents.cs`, no stream precondition and no stream id (Design Choice 3 reduces to the document id); the two criteria are dropped.

### Phase 1: Document, Events, Schema and Store

<details>
<summary><strong>Tasks</strong></summary>

1. Check that #592 pull requests C1 to C3 are merged; if not, stop.
2. `src/Encina.Marten/Choreography/ChoreographyStateDocument.cs`: `IChoreographyState` with the event and compensation lists, `CompensationSequence`, and the id builder of Design Choice 3.
3. `ChoreographyLifecycleEvents.cs`: `ChoreographyStarted`, `ChoreographyStatusChanged`, `ChoreographyEventRecorded` (event type only), `ChoreographyCompensationRegistered`, `ChoreographyCompensationCompleted` (ids only).
4. `ChoreographyMartenSchema.cs`: `IConfigureOptions<StoreOptions>` (document, numeric revisions, index on status and last update) and the host precondition check.
5. `ChoreographyStateStoreMarten.cs : IChoreographyStateStore`, constructor `(IDocumentStore store, IRequestContextAccessor requestContextAccessor, TimeProvider timeProvider, ILogger<ChoreographyStateStoreMarten> logger, MultiTenancyMarker? tenancy = null)` (the marker tells the store that multi-tenancy is on, #592 Design Choice 8; unit tests and the contract facts cover both modes); one private write helper holds the load, retry and save logic so each member stays at CRAP <= 10. `Create` uses `Insert` (an existing id maps to `already_exists`); lifecycle events are appended in the same `SaveChangesAsync`.
6. `ChoreographyMartenLog.cs` and the range `MartenChoreography = (13350, 13399)` in `EventIdRanges.cs` (13350 store operation failed, 13351 retries exhausted, 13352 host precondition rejected); add it to the `Encina.Marten` entry of `AssemblyRanges`, the block registry and the `Encina` `PublicAPI.Unshipped.txt`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, pre-1.0). #592 merged the IChoreographyStateStore contract and its contract suite.
Plan: docs/plans/marten-choreography-state-store-implementation-plan-593.md; apply its Maintainer
Decisions (recommendations are not decisions).

TASK:
Pull request 1: document, lifecycle events, schema configurator, store, log messages, EventId range,
unit and guard tests, manifest rows.

KEY RULES:
- Async Marten APIs with the CancellationToken; no synchronous calls.
- Events carry no payload, state data, error text or tenant.
- Log the error code or exception type through ForLogging(), never a message.
- The contract Version is not the Marten revision.

REFERENCE FILES:
- src/Encina.Messaging/Choreography/
- src/Encina.Marten/MartenAggregateRepository.cs, ConfigureMartenEventMetadata.cs
- docs/plans/marten-dead-letter-store-implementation-plan-584.md
```

</details>

---

### Phase 2: Registration and Cross-Cutting Integration

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Marten/Choreography/ChoreographyMartenServiceCollectionExtensions.cs`: `AddEncinaChoreographyMarten(this IServiceCollection services, Action<ChoreographyOptions>? configure = null)`: registers the schema configurator (`TryAddEnumerable`), `AddEncinaMartenStoreOptionsBridge()` and the #592 helper.
2. The #592 health check covers the store; the #592 telemetry decorator covers it when registered before `WithEncina`.
3. DI test with `ValidateOnBuild` and `ValidateScopes`, both registration orders, an application's own store kept, with and without `AddEncinaTenancy`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Phase 1 merged ChoreographyStateStoreMarten.

TASK:
Pull request 3: the registration extension, DI test, unit and guard tests, manifest rows.

KEY RULES:
- Register every option and dependency the store resolves; TryAdd; call the options bridge.

REFERENCE FILES:
- src/Encina.Marten/ServiceCollectionExtensions.cs
- src/Encina.Messaging/MessagingServiceCollectionExtensions.cs
```

</details>

---

### Phase 3: Testing

<details>
<summary><strong>Tasks</strong></summary>

1. Contract: `ChoreographyStateStoreMartenContractTests` in `Encina.IntegrationTests` derives the #592 `ChoreographyStateStoreContract` (including `TenantId` and `ModuleId` rows and both tenancy modes) on the `MartenFixture` collection. The `Compile Include` link of the contract file is added by #592 C2; if it is absent, this pull request adds it to `Encina.IntegrationTests.csproj`.
2. Integration facts: parallel appends keep both; stale `Version` conflicts; events and document commit together; no payload appears in any stored event; host precondition rejected.
3. Property tests: the id builder is injective over generated (tenant, correlation id) pairs and the derived `Guid` is stable.
4. Load test of concurrent appends on one correlation id; benchmark justification file.

#### Per-file coverage targets (percent, per flag)

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `ChoreographyStateStoreMarten.cs` | 90 | 8 | 0 | 0 | 90 | Fault and retry branches on mocks; only constructor and argument checks are guard-reachable; the contract suite runs against real PostgreSQL in integration |
| `ChoreographyStateDocument.cs` | 100 | 8 | 0 | 80 | 90 | Property bag and the id builder with its argument checks |
| `ChoreographyLifecycleEvents.cs` | 100 | 0 | 0 | 0 | 90 | Records without validation |
| `ChoreographyMartenSchema.cs` | 95 | 10 | 0 | 0 | 80 | One argument check; applied by every integration store |
| `ChoreographyMartenServiceCollectionExtensions.cs` | 95 | 90 | 0 | 0 | 0 | Registration, DI test and null checks |
| `ChoreographyMartenLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated logging, as `Log.cs` in the manifest; the generated bodies are not coverage subjects of this package |
| `EventIdRanges.cs` (`Encina`) | 95 | 0 | 0 | 0 | 0 | Manifest value; the allocation tests read every range |

Guard tests: `ChoreographyStateStoreMartenGuardTests` (pull request 1; it covers the store, the document id builder and the schema argument checks) and `ChoreographyMartenRegistrationGuardTests` (pull request 3).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Store and registration exist.

TASK:
Pull requests 2 and 4: contract and integration classes, property tests, load test, benchmark note.

KEY RULES:
- Collection fixture MartenFixture; never a per-class fixture; Shouldly only.
- Measure coverage and CRAP and report against the manifest.

REFERENCE FILES:
- tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs
- tests/Encina.ContractTests/Messaging/Choreography/ChoreographyStateStoreContract.cs
```

</details>

---

### Phase 4: Documentation, Finalization and Pull Request Split

<details>
<summary><strong>Tasks</strong></summary>

1. XML docs; `src/Encina.Marten/README.md`; a guide section (no runtime yet, payloads unencrypted, retention as #592); `changelog.d/593-marten-choreography-store.added.md`.
2. ADR number assigned when the ADR pull request opens, only if Design Choice 1 B is chosen.
3. Pull requests, each at most 15 files and 1,500 lines, each building and passing alone:

| PR | Content | Files | Lines (approx.) |
|----|---------|-------|-----------------|
| 1 | Document, events, schema, store, log, `EventIdRanges.cs`, `Encina` `PublicAPI`, registry, allocation test, unit tests, guard tests, manifest | 12 | 1,450 |
| 2 | Contract and integration classes, property test, manifest, and the csproj link only if #592 C2 did not add it | 4-5 | 500 |
| 3 | Registration, unit and DI tests, guard test, manifest | 5 | 350 |
| 4 | Load test, benchmark justification | 2 | 200 |
| 5 | README, guide, changelog fragment (`Fixes #593`) | 3 | 150 |

Pull request 1 declares unit and guard targets; the integration and property targets enter the manifest with pull request 2. If pull request 1 exceeds 1,500 lines when briefed, the log, range and registry changes go first as their own pull request.

**Merge order**: #762, #592 C1 to C3, then 1 to 5. `EventIdRanges.cs`, the block registry, the allocation test and `Encina.Marten.json` are shared with #591: merge one at a time.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT:
Implementation and tests are merged.

TASK:
Write the README section, guide and changelog fragment (docs-writer and mechanical-fixer).

KEY RULES:
- English only; never edit CHANGELOG.md; no hand-typed figures.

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
| ADR-027 | Marten is the event-sourcing provider; EventStoreDB deprecated | Design Choice 1 |
| SPEC-000 DEC-009, REQ-030 | Deferred work is in 1.0 unless excluded in section 6 | Design Choice 1 |
| ADR-019 | Compliance event sourcing on Marten; no in-memory stores | Design Choice 9 |
| ADR-062 | Error categories | Codes of #592 |
| ADR-021 | EventId ranges | Range 13350-13399 |
| Marten optimistic concurrency and document revisions | Revision-checked writes | Design Choice 6 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| Contract, errors, health check, helper and contract suite of #592 | `Encina.Messaging`, `tests/Encina.ContractTests` | Implemented and reused |
| `AddEncinaMartenStoreOptionsBridge` | `src/Encina.Marten/ServiceCollectionExtensions.cs` | Applies the schema configurator |
| `ConfigureMartenEventMetadata` | `src/Encina.Marten/` | Pattern for `IConfigureOptions<StoreOptions>` |
| `MartenFixture` | `tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/` | Real PostgreSQL |
| #584 plan | `docs/plans/marten-dead-letter-store-implementation-plan-584.md` | Store, identity and precondition precedent |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Marten` | 13350-13399 (`MartenChoreography`, new) | 13350-13352 used; Per #4790 (decided), the 12200-12999 tail is filled first; it has no free 50-id slot, so this plan takes the next free one. |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production code | 7 | Five choreography files, registration, `EventIdRanges.cs` |
| Tests | ~9 | Unit, guard, contract, integration, property, DI, load |
| Manifests, `PublicAPI`, registry | ~5 | |
| Documentation | 4 | README, guide, fragment, benchmark note |
| **Total** | **~26** | 5 pull requests |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
Encina is a .NET 10 / C# 14 library, pre-1.0. Marten (PostgreSQL) is the event-sourcing provider
(ADR-027). #592 owns the IChoreographyStateStore contract. Plan:
docs/plans/marten-choreography-state-store-implementation-plan-593.md.

IMPLEMENTATION OVERVIEW:
1. ChoreographyStateStoreMarten with a state document and content-free lifecycle events.
2. AddEncinaChoreographyMarten over the #592 helper.
3. The #592 contract suite on real PostgreSQL, property, load and DI tests; docs.

KEY PATTERNS:
- Session per operation; revision-checked writes with bounded retry; contract Version separate.
- Injective tenant-qualified document id; fail closed on an unsupported host configuration.
- TimeProvider; codes only in logs; EventIds 13350-13399.

REFERENCE FILES:
- src/Encina.Messaging/Choreography/
- src/Encina.Marten/ServiceCollectionExtensions.cs
- tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ⏭️ | Deferred to #699 |
| 2 | OpenTelemetry | ✅ | The #592 decorator covers this store |
| 3 | Structured Logging | ✅ | Range 13350-13399 |
| 4 | Health Checks | ✅ | The #592 `ChoreographyHealthCheck` through the helper |
| 5 | Validation | ✅ | Argument and limit checks of the #592 contract |
| 6 | Resilience | ❌ | Design Choice 10 (the issue marks it included): the only retry is the revision conflict of Design Choice 6 |
| 7 | Distributed Locks | ⏭️ | As in the issue, follows #592 Design Choice 3 (tracked by #592): no lock under optimistic revisions |
| 8 | Transactions | ✅ | Document and lifecycle event commit in one session |
| 9 | Idempotency | ✅ | State transitions through the `Version` check and the #592 duplicate rules; redelivered events are Design Choice 11 (follow-up issue "Choreography state store cannot detect a redelivered event", no number yet: the orchestrator opens it) |
| 10 | Multi-Tenancy | ✅ | Design Choice 7; isolation facts of the contract suite |
| 11 | Module Isolation | ✅ | `ModuleId` persisted from the context |
| 12 | Audit Trail | ✅ | As in the issue, the event history (not under Design Choice 2 B); under C it is content-free. Entries in `IOperationAuditStore` are not part of this issue (matrix row 12 of the #592 plan) |

---

## Prerequisites & Dependencies

| Prerequisite | Status | Notes |
|--------------|--------|-------|
| #592 contract (C1 to C3) | Open | Hard |
| #762 members | Open, plan merged | Hard, through #592 |
| #592 pull request T (telemetry decorator) | Open | Matrix row 2 holds once it merges |
| #1467 runtime | Open | Not blocking: the store has no consumer until a runtime exists |
| #1513 ADR-027 correction | Open | Independent |

---

## Next Steps

1. When work starts, the maintainer answers Design Choices 1 to 8, 10 and 11 (1 together with #576, #585 and #591); the answers go into `## Maintainer Decisions`, the markers are removed and the issue's acceptance criteria and cross-cutting table are amended to match.
2. Brief pull request 1 after #592 C3 merges.
