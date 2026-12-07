# Implementation Plan: `RoutingSlipStoreMarten`, the Event-Sourced Routing Slip Store

> **Issue**: [#591](https://github.com/dlrivada/Encina/issues/591)
> **Type**: Feature
> **Parent**: [#875](https://github.com/dlrivada/Encina/issues/875) (EPIC)
> **Related**: #590 (database routing slip stores; its merged plan owns the contract), #762 (`TenantId`/`ModuleId`), #593 (choreography counterpart), #584 (Marten dead letter store, model precedent), #1513 (ADR-027 statement)
> **Complexity**: Medium (1 provider)
> **Estimated Scope**: ~600-800 lines of production code + ~1,300 lines of tests; 5 pull requests (Phase 4)

---

## Summary

Implement `IRoutingSlipStore`, **with the contract that #590 merges**, on Marten (PostgreSQL, ADR-027) as `RoutingSlipStoreMarten`, so an application that runs Marten keeps its routing slips in the same database as its events. Marten is the scope of this plan; the EventStoreDB half of the issue is Design Choice 1.

What exists today (verified on `origin/main` `3c2a3670e`):

- `IRoutingSlipStore` has six `Task` members (`GetAsync(Guid)`, `AddAsync`, `UpdateAsync`, `GetStuckAsync`, `GetExpiredAsync`, `SaveChangesAsync`) and no implementation; `RoutingSlipRunner` uses no store.
- The store receives whole states (`Data`, `Itinerary`, `ActivityLog` as serialized strings), not step transitions, so any lifecycle event is derived from the difference between the stored and the new state.
- `src/Encina.Marten` has no routing slip code, references `Encina.Messaging` and has no `PublicAPI.*.txt` files. `src/Encina.EventStoreDB` does not exist.
- The merged #590 plan (`docs/plans/routing-slip-stores-implementation-plan-590.md`) proposes `Either` returns, `Version`, `TenantId` and `ModuleId` on `IRoutingSlipState`, optimistic concurrency, a recovery processor, a telemetry decorator, a health check and an abstract `RoutingSlipStoreContractTests`. Its Dilemmas are unanswered; this plan does not decide them again.

- **Affected packages**: `Encina.Marten` (or a new package, Design Choice 3), `Encina` (EventId range only).
- **Provider category**: event sourcing, outside the 10-provider database matrix (`AGENTS.md` section 5).

---

## Design Choices

<details>
<summary><strong>1. Does the EventStoreDB half stay in this issue</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Marten only; EventStoreDB is not built here** | Follows ADR-027 literally; no new package | The title changes and SPEC-000 section 6 may need a row; differs from the recommendation of the #576 and #585 plans |
| **B) Build `RoutingSlipStoreEventStoreDB` on the shared package of #585 and amend ADR-027** | Follows SPEC-000 DEC-009; consistent with #576 and #585 | A second store on a package that does not exist; an ADR amendment |

### Chosen Option: **A — Marten only** (recommended, pending the maintainer)

### Rationale

- ADR-027 and SPEC-000 DEC-009 disagree, so the maintainer decides; this plan delivers Marten under either answer, and under B an EventStoreDB plan is added on top of the #585 skeleton.
- It is one question for #576, #585, #591 and #593. B wins if DEC-009 is meant to cover EventStoreDB.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Marten persistence model</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One event stream per slip plus a projected read model** (the original idea) | History is the primary record | Events would carry `Data` and `ActivityLog`, which cannot be erased; stuck and expired queries run on a projection; the store receives states, not transitions |
| **B) One document per slip** | Smallest design; exact queries | No history, which motivates the issue |
| **C) A document for the state plus a content-free event stream for the lifecycle** | Exact queries and history; payload stays in an erasable document | Two writes per change in one session; the events are derived by comparing states |

### Chosen Option: **C — document plus content-free history** (recommended, pending the maintainer)

### Rationale

- It is the model recommended for #584 and #593. Events (`RoutingSlipCreated`, `RoutingSlipStepAdvanced`, `RoutingSlipStatusChanged`) carry the id, instants, `CurrentStep` and status only; never `Data`, `Itinerary`, `ActivityLog`, `ErrorMessage` or the tenant.
- Under A or C, a host with string stream identity or conjoined event tenancy fails registration with an `InvalidOperationException` naming the setting (fail closed at startup).
- A wins when the full payload history is the product; B when only state and recovery matter. Under C there is no projection to register.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Package placement</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `RoutingSlip/` folder in `Encina.Marten`** | No new package; the `Encina.Messaging` reference exists | A surface some users never enable |
| **B) A separate package** | Package-level opt-in | New csproj, manifest, README and public API files |

### Chosen Option: **A — folder** (recommended, pending the maintainer)

### Rationale

- A is the pattern of the database providers and of the #584 recommendation. B wins when most Marten users never enable routing slips and want no extra types.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Stream key</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The routing slip id (`Guid`) is the document id and, where a stream is written, the stream id** | Matches the `Guid` stream identity `Encina.Marten` uses; no derived keys | None in this package |
| **B) A derived string key** | Readable | Needs string stream identity, which conflicts with `Guid` aggregates |

### Chosen Option: **A — the routing slip id**

### Rationale

- `IRoutingSlipStore.GetAsync` takes a `Guid`, and `IAggregateRepository<TAggregate>.LoadAsync(Guid)` is the identity the package already uses.

**Class:** Settled
**Settled by:** #591 (Alternatives Considered, item 4), AGENTS.md section 5 (provider coherence: the contract fixes the id type)

</details>

<details>
<summary><strong>5. Session scope and transactions</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A lightweight session per operation from `IDocumentStore`, saved immediately; `SaveChangesAsync` returns success without writing** | A conflict or fault is a `Left` of the call that caused it; never flushes the application's pending writes | Cannot commit with the application's Marten writes |
| **B) The scoped `IDocumentSession`, written on `SaveChangesAsync`** | Joins the application's unit of work | The concurrency conflict surfaces later than the update; the runner would have to call `SaveChangesAsync` after each step |

### Chosen Option: **A — own session** (recommended, pending the maintainer)

### Rationale

- The #590 plan recommends the same for EF (its own context, save inside the call). B wins if slip progress must be atomic with the application's own Marten writes.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Duplicate add and unknown id</strong></summary>

### Options Considered

The #590 plan names `routingslip.already_exists` for a reported duplicate and leaves the behaviour of `AddAsync` on an existing id to this choice.

`routingslip.already_exists` does not exist in `RoutingSlipErrorCodes` yet, so some pull request has to own it.

| Option | Pros | Cons |
|--------|------|------|
| **A) `AddAsync` of an existing id returns `routingslip.already_exists` (`AlreadyExists`), owned by #590: its plan already carries the recommended path (amended 2026-12-07), so P1 adds the code, the category, the contract fact and the fake, and the database stores follow. `UpdateAsync` of an unknown id returns `routingslip.not_found` (`NotFound`); `GetAsync` of an unknown id is an empty success** | Lost or repeated writes are visible; one behaviour from the first store | A redelivered add is an error the caller handles |
| **B) The same behaviour, added by a core pull request of this plan before pull request 1** | #590 pull requests carry no duplicate-add work | If #590 stores have merged, that pull request must change each of them too |
| **C) A repeated add succeeds without change** | Redeliveries are invisible; no new code | A different payload under the same id is dropped silently |

### Chosen Option: **A — report, owned by #590** (recommended, pending the maintainer)

### Rationale

- Categories follow ADR-062 R2 and R1. The answer must be the same for the database stores, so the case belongs in the contract of #590 and its `RoutingSlipStoreContractTests`. B wins if #590 P1 has already merged when this is answered; C if callers retry adds blindly.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Tenant isolation mechanism and a missing tenant</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `TenantId` and `ModuleId` stored on the document as the state carries them; no store-level tenant filter, like the database stores of #590; the recovery processor of #590 fails a resumed slip that has no tenant** | Identical behaviour across providers; the recovery reads cover every tenant | `GetAsync(Guid)` is not tenant-scoped |
| **B) Marten conjoined tenancy, failing a call with no tenant** | Isolation enforced by the session | Recovery needs every tenant; changes the host store's tenancy style; differs from the other providers |

### Chosen Option: **A — stored field** (recommended, pending the maintainer)

### Rationale

- The id is a library-generated `Guid` and the #590 contract takes no tenant argument. The missing-tenant gate for execution stays in the runner and processor (#590 Design Choice 9). B wins if slips must be isolated even from a caller that knows another tenant's id.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Retention of finished slips</strong></summary>

### Options Considered

The contract has no delete member and the #590 plan has no purge.

| Option | Pros | Cons |
|--------|------|------|
| **A) No purge, like the database stores; the guide says documents and events accumulate** | Nothing removed unasked | `Data` stays until the application removes it |
| **B) A Marten-only purge of terminal slips after a retention period** | Bounded growth | Differs from every other provider; a hosted service and options |

### Chosen Option: **A — no purge** (recommended, pending the maintainer)

### Rationale

- A purge belongs to all providers at once. B wins if `Data` holds personal data and this store ships before a general purge.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Registration surface</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `AddEncinaRoutingSlipMarten()`: `TryAdd` of the store and the schema configurator** | Satellite shape `AddEncina{Feature}{Provider}`; works with the startup check of #590 | The application also sets `UseRoutingSlips` |
| **B) A flag on `EncinaMartenOptions`** | One call | Marten options gain messaging settings |

### Chosen Option: **A — extension method** (recommended, pending the maintainer)

### Rationale

- The registration of the database stores lives in their provider registrations; Marten has no messaging configuration. B wins if the maintainer wants one `AddEncinaMarten` call to enable everything.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. Contract, names, time and test doubles</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Implement exactly what #590 merges; `RoutingSlipStoreMarten`; `TimeProvider`; error codes only in storage and logs; no in-memory store** | One behaviour on every provider | Waits for #590 |
| **B) A Marten-specific contract** | Free to use Marten features | Breaks provider coherence |

### Chosen Option: **A — the #590 contract and shared conventions**

### Rationale

- The issue says this work follows what #590 merges. The store creates its `Left` values through the codes and categories of the merged contract. Unit tests mock `IDocumentStore`; integration tests use real PostgreSQL.

**Class:** Settled
**Settled by:** #591 (Alternatives Considered, items 5 and 6), ADR-019, AGENTS.md sections 3 and 4 (TimeProvider, error text, naming, no in-memory event-sourced store)

</details>

<details>
<summary><strong>11. Resilience row: the issue includes connection retries</strong></summary>

### Options Considered

The issue's table marks Resilience as included ("Retry event store connection failures").

| Option | Pros | Cons |
|--------|------|------|
| **A) No retry in the store; connection retry is the host's Marten configuration; amend the issue row** | No second retry layer; same behaviour as the #590 stores | A transient connection fault reaches the caller as a `Left` |
| **B) Retry connection failures inside the store (bounded)** | Matches the issue as written | A retry the database stores do not have; stacks on the host's own |

### Chosen Option: **A — no store-level retry** (recommended, pending the maintainer)

### Rationale

- The #590 plan marks the function not applicable for the same reason. B wins if hosts run without any retry configured and expect the library to absorb faults.

**Class:** Dilemma

</details>

### Error codes used (under the #590 recommendations)

| Code | Category |
|------|----------|
| `routingslip.concurrency_conflict` | `Conflict` |
| `routingslip.already_exists` (Design Choice 6) | `AlreadyExists` |
| `routingslip.not_found` | `NotFound` |
| `routingslip.store_failed` | `Internal` |
| `routingslip.store_unavailable` | `Unavailable` |

The store emits no `FailedPrecondition` code (ADR-062 R2, until #3420).

---

## Implementation Phases

### The issue's acceptance criteria under Design Choice 2

The phases below are written for option C. The issue asks for "Event types and aggregate" and "Projection for read model". Under C the document is the read model and there is no aggregate and no projection, so the maintainer's answer must amend those two criteria.

- **Under A**: the events carry the state; add an aggregate, a single-stream projection that builds the read model and its registration in the schema configurator, with at least one integration test that registers the projection with a real store (`AGENTS.md` section 3). The store appends events with an expected version, and pull request 1 splits into events and aggregate, then projection and store.
- **Under B**: no `RoutingSlipLifecycleEvents.cs`, no stream precondition and no property test over derived events; the two criteria are dropped.

### Phase 1: Document, Events, Schema and Store

<details>
<summary><strong>Tasks</strong></summary>

1. Check that #590 pull request P1 (contract) is merged and `TenantId`/`ModuleId` exist on `IRoutingSlipState` (#762 or #590); if not, stop. If Design Choice 6 is A or B, check that `routingslip.already_exists` exists; if not, stop.
2. `src/Encina.Marten/RoutingSlip/RoutingSlipDocument.cs`: `IRoutingSlipState` implementation.
3. `RoutingSlipLifecycleEvents.cs`: the three content-free records.
4. `RoutingSlipMartenSchema.cs`: `IConfigureOptions<StoreOptions>` (document, numeric revisions, indexes on status with last update and with timeout) and the host precondition check.
5. `RoutingSlipStoreMarten.cs : IRoutingSlipStore`, constructor `(IDocumentStore store, TimeProvider timeProvider, ILogger<RoutingSlipStoreMarten> logger)`. `AddAsync` uses `Insert`; `UpdateAsync` loads the document, returns the conflict when `Version` differs, stores under Marten's revision check (a revision conflict is the same `Left`) and appends the derived events in the same `SaveChangesAsync`; `GetStuckAsync` and `GetExpiredAsync` use the predicates of the #590 plan. Keep each member at CRAP <= 10.
6. `RoutingSlipMartenLog.cs` and the range `MartenRoutingSlip = (13400, 13449)` in `EventIdRanges.cs` (13400 store operation failed, 13401 concurrency conflict, 13402 host precondition rejected); add it to the `Encina.Marten` entry of `AssemblyRanges`, the block registry and the `Encina` `PublicAPI.Unshipped.txt`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, pre-1.0). #590 merged the IRoutingSlipStore contract and its contract suite. Plan:
docs/plans/marten-routing-slip-store-implementation-plan-591.md; apply its Maintainer Decisions
(recommendations are not decisions) and the merged #590 contract.

TASK:
Pull request 1: document, events, schema configurator, store, log messages, EventId range, unit and
guard tests, manifest rows.

KEY RULES:
- Async Marten APIs with the CancellationToken.
- No payload, error text or tenant in any event; log codes and exception types through ForLogging().
- TimeProvider for "now".

REFERENCE FILES:
- src/Encina.Messaging/RoutingSlip/
- src/Encina.Marten/ConfigureMartenEventMetadata.cs, MartenAggregateRepository.cs
- docs/plans/marten-dead-letter-store-implementation-plan-584.md
```

</details>

---

### Phase 2: Registration and Cross-Cutting Integration

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Marten/RoutingSlip/RoutingSlipMartenServiceCollectionExtensions.cs`: `AddEncinaRoutingSlipMarten(this IServiceCollection services)`: `AddEncinaMartenStoreOptionsBridge()`, the schema configurator (`TryAddEnumerable`), `TimeProvider` (`TryAddSingleton`), `TryAddScoped<IRoutingSlipStore, RoutingSlipStoreMarten>`.
2. `AddEncinaRoutingSlipMarten` also registers the #590 routing slip health check with `TryAddEnumerable` (the `AddDeadLetterQueueServices` precedent), so a Marten-only host has it, together with every option type its constructor needs; `InstrumentedRoutingSlipStore` decorates the store. The DI test of task 3 asserts exactly one health check registration.
3. DI test with `ValidateOnBuild` and `ValidateScopes`, both registration orders; the #590 startup check passes with only this registration.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
Phase 1 merged RoutingSlipStoreMarten.

TASK:
Pull request 3: the registration extension, DI test, unit and guard tests, manifest rows.

KEY RULES:
- TryAdd; the application's own store wins; call the options bridge.

REFERENCE FILES:
- src/Encina.Marten/ServiceCollectionExtensions.cs
- src/Encina.Messaging/MessagingServiceCollectionExtensions.cs (RegisterRoutingSlips)
```

</details>

---

### Phase 3: Testing

<details>
<summary><strong>Tasks</strong></summary>

1. Contract: `RoutingSlipStoreMartenContractTests` in `Encina.IntegrationTests` derives the #590 `RoutingSlipStoreContractTests` (add its `Compile Include` link if no database provider pull request has), on the `MartenFixture` collection; `TenantId` and `ModuleId` round trip.
2. Integration facts: events and document commit together; no payload in any stored event; two stale updates give one success and one conflict; precondition rejected.
3. Property tests: for generated state sequences, the derived events never contain payload text and `CurrentStep` events are consistent with the state.
4. Load test of concurrent updates of one slip; benchmark justification file.

#### Per-file coverage targets (percent, per flag)

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `RoutingSlipStoreMarten.cs` | 90 | 8 | 0 | 0 | 90 | Faults on mocks; only constructor and argument checks are guard-reachable; the contract suite runs on real PostgreSQL in integration |
| `RoutingSlipDocument.cs` | 100 | 0 | 0 | 0 | 90 | Property bag without validation |
| `RoutingSlipLifecycleEvents.cs` | 100 | 0 | 0 | 80 | 90 | Records and the derivation exercised by the property test |
| `RoutingSlipMartenSchema.cs` | 95 | 10 | 0 | 0 | 80 | One argument check; applied by every integration store |
| `RoutingSlipMartenServiceCollectionExtensions.cs` | 95 | 90 | 0 | 0 | 0 | Registration, DI test, null checks |
| `RoutingSlipMartenLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated logging, as `Log.cs` in the manifest |
| `EventIdRanges.cs` (`Encina`) | 95 | 0 | 0 | 0 | 0 | Manifest value; the allocation tests read every range |

Guard tests: `RoutingSlipStoreMartenGuardTests` (pull request 1; it covers the store and the schema argument checks) and `RoutingSlipMartenRegistrationGuardTests` (pull request 3).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
Store and registration exist.

TASK:
Pull requests 2 and 4: contract and integration classes, property tests, load test, benchmark note.

KEY RULES:
- MartenFixture collection only; Shouldly only; report coverage and CRAP against the manifest.

REFERENCE FILES:
- tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs
- the RoutingSlipStoreContractTests merged by #590
```

</details>

---

### Phase 4: Documentation, Finalization and Pull Request Split

<details>
<summary><strong>Tasks</strong></summary>

1. XML docs; `src/Encina.Marten/README.md`; a guide section (no purge, `Data` stored as serialized); `changelog.d/591-marten-routing-slip-store.added.md`.
2. ADR number assigned when the ADR pull request opens, only if Design Choice 1 B is chosen.
3. Pull requests, each at most 15 files and 1,500 lines, each building and passing alone:

| PR | Content | Files | Lines (approx.) |
|----|---------|-------|-----------------|
| 1 | Document, events, schema, store, log, `EventIdRanges.cs`, `Encina` `PublicAPI`, registry, allocation test, unit tests, guard tests, manifest | 12 | 1,300 |
| 2 | Contract and integration classes, property test, csproj link, manifest | 5 | 450 |
| 3 | Registration, unit and DI tests, guard test, manifest | 5 | 300 |
| 4 | Load test, benchmark justification | 2 | 200 |
| 5 | README, guide, changelog fragment (`Fixes #591`) | 3 | 150 |

Pull request 1 declares unit and guard targets; the integration and property targets enter the manifest with pull request 2. Under Design Choice 6 B, a core pull request (error code, category, contract fact, fake and every database store already merged) comes before pull request 1, split into as many pull requests as the limit of 15 files and 1,500 lines requires.

**Merge order**: #762 and #590 P1 first, then 1 to 4 (pull request 3 after #590 P11, which brings the health check it registers and follows P3, which brings the startup check), then 5. `EventIdRanges.cs`, the block registry, the allocation test and `Encina.Marten.json` are shared with #593: merge one at a time.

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
| Enterprise Integration Patterns, Routing Slip | An itinerary tracked through its steps | The persisted state |
| ADR-027 | Marten is the event-sourcing provider | Design Choice 1 |
| SPEC-000 DEC-009 | Deferred work is in 1.0 unless excluded in section 6 | Design Choice 1 |
| ADR-019 | No in-memory event-sourced stores | Design Choice 10 |
| ADR-062 | Error categories | Error table |
| ADR-021 | EventId ranges | Range 13400-13449 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| Contract, suite, decorator, health check and startup check of #590 | `Encina.Messaging`, `Encina.OpenTelemetry`, tests | Implemented and reused |
| `AddEncinaMartenStoreOptionsBridge` | `src/Encina.Marten/ServiceCollectionExtensions.cs` | Applies the schema configurator |
| `MartenFixture` | `tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/` | Real PostgreSQL |
| #584 plan | `docs/plans/marten-dead-letter-store-implementation-plan-584.md` | Store and precondition precedent |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Marten` | 13400-13449 (`MartenRoutingSlip`, new) | 13400-13402 used; Per #4790 (decided), the 12200-12999 tail is filled first; it has no free 50-id slot, so this plan takes the next free one. |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production code | 7 | Five routing slip files, registration, `EventIdRanges.cs` |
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
(ADR-027). #590 owns the IRoutingSlipStore contract. Plan:
docs/plans/marten-routing-slip-store-implementation-plan-591.md.

IMPLEMENTATION OVERVIEW:
1. RoutingSlipStoreMarten with a state document and content-free lifecycle events.
2. AddEncinaRoutingSlipMarten.
3. The #590 contract suite on real PostgreSQL, property, load and DI tests; docs.

KEY PATTERNS:
- Session per operation; contract Version checked under Marten's revision.
- TimeProvider; codes only in logs; EventIds 13400-13449; fail closed on unsupported host settings.

REFERENCE FILES:
- src/Encina.Messaging/RoutingSlip/
- src/Encina.Marten/ServiceCollectionExtensions.cs
- tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ⏭️ | Deferred to #701 |
| 2 | OpenTelemetry | ✅ | The #590 `InstrumentedRoutingSlipStore` covers this store (tenant tag per ADR-054 D4) |
| 3 | Structured Logging | ✅ | Range 13400-13449 |
| 4 | Health Checks | ✅ | The #590 routing slip health check |
| 5 | Validation | ✅ | Argument checks of the contract with guard tests |
| 6 | Resilience | ❌ | Design Choice 11 (the issue marks it included) |
| 7 | Distributed Locks | ⏭️ | As in the issue, follows #590 Design Choice 3 (tracked by #590): no lock under optimistic concurrency |
| 8 | Transactions | ✅ | Document and events commit in one session |
| 9 | Idempotency | ✅ | The `Version` check turns a duplicate step update into a conflict (follows #590) |
| 10 | Multi-Tenancy | ✅ | Design Choice 7 |
| 11 | Module Isolation | ✅ | `ModuleId` persisted from the state |
| 12 | Audit Trail | ✅ | As in the issue, the event history (not under Design Choice 2 B); under C it is content-free, and the `ActivityLog` on the document holds the step detail |

---

## Prerequisites & Dependencies

| Prerequisite | Status | Notes |
|--------------|--------|-------|
| #590 contract (P1) and startup check (P3) | Open, plan merged | Hard |
| #762 members | Open, plan merged | Hard (or through #590 P1) |
| #590 decorator and health check (P11) | Open | Matrix rows 2 and 4 hold once merged; the health check type must exist before pull request 3 |
| `routingslip.already_exists` in the #590 contract (Design Choice 6 A) | Named in the #590 plan, not yet in code | Answer Design Choice 6 before #590 P1 is briefed |
| #590 plan error categories | Aligned with ADR-062 (amended 2026-12-07) | No routing slip code uses `FailedPrecondition` |
| #1513 ADR-027 correction | Open | Independent |

---

## Next Steps

1. When work starts, the maintainer answers Design Choices 1 to 3, 5 to 9 and 11 (1 together with #576, #585 and #593; 6 and 8 together with #590, and 6 before #590 P1 is briefed); the answers go into `## Maintainer Decisions`, the markers are removed and the issue's acceptance criteria and cross-cutting table are amended to match.
2. Brief pull request 1 after #590 P1 merges.
