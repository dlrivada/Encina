# Implementation Plan: Bi-Temporal Modeling Support (`Encina.Marten.Temporal`)

> **Issue**: [#328](https://github.com/dlrivada/Encina/issues/328)
> **Type**: Feature
> **Related**: #314 (temporal queries; creates the `Encina.Marten.Temporal` namespace and `GetAtAsync`), #332 (tri-temporal, extends this plan), #326 (Marten multi-tenancy), #697 (aggregate cache), #323 (snapshot strategies), #2676 (tenant tag helper), ADR-027, ADR-036, ADR-054, ADR-062
> **Complexity**: Medium (5 phases, 5 pull requests, one provider)
> **Estimated Scope**: ~700 lines of production code + ~1,900 lines of tests, documentation and manifests, in five pull requests of at most 15 files and 1,500 lines (recommended answers to the Dilemmas assumed)

---

## Summary

### What exists today (read on 2026-12-01, `origin/main` `e6d03e23d`)

- **Transaction time already exists.** Marten 9.38.0 (`Directory.Packages.props`) defaults to `EventAppendMode.QuickWithServerTimestamps`, so every stored event carries the database server clock as `Timestamp` (`EventWithMetadata.Timestamp`, `src/Encina.Marten/IEventMetadataQuery.cs`; the repository comment in `MartenAggregateRepository.SaveAsync` records the default). The event body is serialized before that timestamp exists, so transaction time cannot be a property the event carries; it is read from the event metadata.
- **`Encina.Marten.Temporal` is not a package.** The merged plan of #314 (`docs/plans/temporal-queries-implementation-plan-314.md`) creates the namespace and folder `src/Encina.Marten/Temporal/` inside `Encina.Marten`: `ITemporalRepository<T>` (`GetAtAsync`, `GetHistoryAsync`, `GetDiffAsync`), `TemporalRange`, `TemporalOptions` (`RequireTenantContext`), the internal `TemporalTenantGate`, the `TemporalDiagnostics` and `TemporalLog` classes and the EventId range `MartenTemporal` 12450-12499 (ids 12450-12455 used). None of it is on `main` yet (issue #314 open, labelled `needs-decision`, its plan merged). This plan builds on it and never duplicates it: the issue's `LoadAsOfAsync` ("what did we know on date X") is `GetAtAsync`, so it is not added (a second method with the same meaning would be a compatibility alias, `AGENTS.md` section 3).
- `IAggregateRepository<TAggregate>` (`where TAggregate : class, IAggregate`) loads by id and by version only. `IDomainEvent` (`src/Encina.DomainModeling/IDomainEvent.cs`) already has `EventId` and `OccurredAtUtc` (a `DateTime` stamped by the application when the event object is created); that is not valid time (it is the creation instant, not the business instant), so it is not reused. `Encina.DomainModeling` ships `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`; `Encina.Marten` ships neither.
- `ErrorCategory` values and ADR-062 rules R1, R3 and R4 decide the categories below; `MartenErrorCodes` (`src/Encina.Marten/MartenErrorCodes.cs`) is the code class. `ITenantContext` and `IModuleContext` do not exist: the tenant comes from `IRequestContext.TenantId` and `MultiTenancyMarker`, modules from `IModuleExecutionContext`.

### What this plan delivers

- **`IBiTemporalEvent : IDomainEvent`** in `Encina.DomainModeling` with `DateTimeOffset ValidAtUtc { get; }` (recommended, Design Choice 1).
- **`IBiTemporalRepository<TAggregate>`** in `Encina.Marten.Temporal` (every method `Task<Either<EncinaError, ...>>`): `LoadValidAtAsync(id, validAtUtc)` (the state in business time), `LoadBiTemporalAsync(id, validAtUtc, asOfTransactionUtc)` ("what did we think was true on X, as of Y") and `GetTimelineAsync(id)` (`BiTemporalTimeline`: valid time, transaction time, version and event type name per row, no payload), registered per aggregate by `AddBiTemporalRepository<TAggregate>()`.
- **A write guard**, `BiTemporalWriteGuard<TAggregate>`, a decorator of `IAggregateRepository<TAggregate>` that refuses an event whose `ValidAtUtc` is `default` (a `Left`, nothing appended; Design Choice 5).
- **The same fail-closed tenant gate as #314** (reused, not rebuilt), observability inside #314's instruments and EventId range, and documentation with the financial and HR examples.
- **Not delivered**: `LoadAsOfAsync` (it is `GetAtAsync`), a valid-time index or projection (Design Choice 2 keeps replay; temporal projections belong to #324 and #535, the named owners, both open), EventStoreDB (ADR-027).
- Affected packages: `Encina.Marten` (code and `.github/coverage-manifest/Encina.Marten.json`), `Encina.DomainModeling` (the interface, its `PublicAPI.Unshipped.txt` and `.github/coverage-manifest/Encina.DomainModeling.json`). `Encina` core and `Encina.OpenTelemetry` are not touched: the range and the source and meter registration are #314's. Provider category: event sourcing (Marten, ADR-027); the 10-database rule does not apply.

---

## Design Choices

<details>
<summary><strong>1. Where valid time lives (Dilemma D1 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A property on the event through `IBiTemporalEvent`** | Compile-time enforcement that valid time exists; typed access in projections and handlers | Every temporal event type implements the interface; existing events cannot take part without changing |
| **B) An event header (metadata) value** | Works for any existing event; no interface on the domain type; sits next to the transaction time | Not enforced at compile time; a missing header must be handled at read time |

### Chosen Option: **A - `IBiTemporalEvent`** (recommended, pending the maintainer)

### Rationale

- A wins for new regulated event types (finance, insurance), where a forgotten valid time must not compile; B wins when the feature is retrofitted onto an existing stream. Under A a stream read through `IBiTemporalRepository` that holds an event which does not implement the interface is `marten.temporal_valid_time_missing` (`Internal`: a configuration or data problem, ADR-062 R1/R4), never silently treated as "valid at the transaction time". Under B the header is written by an `IEventMetadataEnricher` and the missing-header case is the same code; the PR split below assumes A.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. How a valid-time query is answered (Dilemma D2 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Replay and filter in memory per query** | No new storage or index; correct for any aggregate; reuses #314's `FetchStreamAsync(id, timestamp: ...)` | Cost grows with stream length; no cross-aggregate search by valid time |
| **B) A Marten projection or side table indexed by valid time** | Fast; enables "all changes valid in April" across aggregates | New storage to rebuild and migrate; projection lag (eventual consistency); needs the multi-stream engine of #324 and #535 |
| **C) A JSONB expression index on the event data** | No separate projection | Ties the feature to the payload shape and PostgreSQL; hard to evolve with event versioning |

### Chosen Option: **A - Replay and filter** (recommended, pending the maintainer)

### Rationale

- A wins for short streams and rare audit queries and needs no schema; B wins for large streams or frequent cross-aggregate queries and would be built on the projection plans, so it is not a pull request of this plan; C wins when events are stable and PostgreSQL is fixed. The issue's criterion "projections support bi-temporal queries" is therefore met by A only for single-aggregate reads; the maintainer amends it or schedules B after #324 and #535 (Next Steps). The benchmark in the issue's matrix (replay cost against stream length) is justified with a `.md` while A is chosen.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Meaning of "state at valid time V" (Dilemma D3 of the issue)</strong></summary>

### Options Considered

Scenario: v1 recorded first with valid time Jan 1, v2 recorded second with valid time Mar 1, v3 recorded third with valid time Feb 1 (a late-recorded earlier fact), asked at V = Feb 15.

| Option | Pros | Cons |
|--------|------|------|
| **A) Fold, in transaction (version) order, the events whose valid time is at most V** | The aggregate's `Apply` order stays as recorded; the scenario folds {v1, v3} in that order at V = Feb 15 (v3 is Feb 1, so at Mar 15 all three fold as v1, v2, v3) | Filtering drops events but does not re-validate them: if v3 was written on the assumption that v2 had happened, the filtered state (v2 excluded) breaks that write-time invariant, and a late-recorded earlier fact is applied after later ones, so the state can be semantically odd |
| **B) Fold in valid-time order** | Reflects business reality; the scenario folds {v1, v3} as v1, v3 at V = Feb 15, and at V = Mar 15 folds v1, v3, v2 (valid-time order Jan 1, Feb 1, Mar 1) | Reorders events relative to the order they were validated in, so write-time invariants may not hold; needs aggregate support |

### Chosen Option: **A - Version order, filtered** (recommended, pending the maintainer)

### Rationale

- A wins when events commute or the aggregate tolerates dropping an event without re-validating the later ones; B wins for ledger-like aggregates built for valid-time order. This is independent of #314 Design Choice 8, which decides timestamp filtering versus stopping at a version prefix for the transaction-time cutoff: the answer to #314 applies to the transaction-time cutoff of `LoadBiTemporalAsync` only, and the valid-time fold order here is decided by its own answer, so no #314 answer (A or B) selects it.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Constraint between valid and transaction time (Dilemma D4 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No ordering constraint beyond "valid time is not `default`"** | Allows backdating and future-effective facts as in the issue's example | No guard against abusive backdating |
| **B) Configurable bounds (`MaxBackdating`, `MaxFutureWindow`); a violation is `Left`, category `Validation`, code `marten.temporal_bounds_violated`** | Fraud and compliance guard, fails closed | One more option to configure and document; wrong bounds block legitimate corrections; the bound is checked against the write instant from `TimeProvider`, which is not the stored server timestamp |

### Chosen Option: **A - No ordering constraint** (recommended, pending the maintainer)

### Rationale

- A wins in general business domains, where the issue's own example (valid 2024-04-01 recorded 2024-03-25) is legitimate; B wins in regulated finance and insurance. The original cross-cutting rule "valid time must precede transaction time" contradicts that example and is not assumed. Under B, PR B3 adds `BiTemporalOptions` and the check, 4 files and about 250 lines; the timeline then also flags rows outside the bounds.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Where the write-side check lives (plan-own Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A decorator `BiTemporalWriteGuard<T>` of `IAggregateRepository<T>` registered by `AddBiTemporalRepository<T>()`, returning `Left` (`Validation`)** | A typed `Left` before anything is appended; no change to the Marten repositories | Registration order matters: a later `AddSnapshotableAggregate<T>` (`AddScoped`) or `AddAggregateRepository<T>` call replaces the guard, so a startup check fails the host instead of letting writes bypass it |
| **B) A Marten session listener that validates pending events in `BeforeSaveChanges`** | Order independent; covers every writer | The failure surfaces as an exception inside the repository, so the caller sees `marten.save_failed` (`Internal`) instead of `Validation` |
| **C) No write-side check; the read side fails closed (`marten.temporal_valid_time_invalid`)** | Smallest | A bad event is stored and only found when read |

### Chosen Option: **A - Decorator** (recommended, pending the maintainer)

### Rationale

- A wins when callers need the validation error as a value (railway oriented programming, `AGENTS.md` section 3); B wins when several writers bypass the repository; C wins when the maintainer accepts late detection. The read side checks `default` in every option, so a bad event already stored is never folded silently; on the read side that is `marten.temporal_stored_valid_time_invalid` (`Internal`), not the caller-input `Validation` code of the write side (row C4). Registration mechanism for A: see Phase 3 (an open generic cannot be decorated by Microsoft DI, so the extension replaces the closed descriptor and builds the inner repository itself, and a startup check fails when a later registration bypasses the guard).

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Tenant isolation of the bi-temporal reads</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Reuse `TemporalTenantGate` and `TemporalOptions.RequireTenantContext` of #314 (same assembly, same condition `RequireTenantContext ?? marker-registered`)** | One mechanism; whatever the maintainer answers for #314 (first-event gate, per-event filter, or rejected append) applies identically | Depends on #314's pull request T2 |
| **B) A second gate in this feature** | Independent of #314 | Two gates to keep equal; a security mechanism written twice |

### Chosen Option: **A - Reuse the #314 gate** (recommended, pending the maintainer)

### Rationale

- The one fixed point is row C11 (settled): a missing tenant under the gate is a `Left`, never an invented tenant. Both options satisfy it, so which mechanism carries it is a choice. A wins on one security mechanism written once, without a second implementation (`marten.temporal_tenant_required`, `InvalidRequest`; a foreign or unlabelled stream is `marten.aggregate_not_found`); B wins when this feature must ship before #314's pull request T2. The gate's shape (first-event header gate, per-event filter or rejected append) and the identifier collisions across tenants are #314's Design Choices 3 and 7, both pending the maintainer; this plan depends on those answers and does not restate them.
- Sibling dependency: if the maintainer answers #314's Design Choice 3 or 7 in a way that changes the gate, B2's tenant-gate branches, the tenant cases of its integration test and row C5 change with it; nothing else in this plan does.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Timeline of a stream with events that are not bi-temporal (plan-own Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `GetTimelineAsync` fails the whole timeline with `marten.temporal_valid_time_missing` (`Internal`)** | Consistent with `LoadValidAtAsync`; never invents a valid time | A stream started before the aggregate adopted `IBiTemporalEvent` (the retrofit case of Design Choice 1 B) has no timeline until its events change |
| **B) The timeline lists such a row with no valid time (`ValidAtUtc` as `DateTimeOffset?`, null)** | Retrofit works and the old history is visible | The row type is nullable; a consumer must handle null, and the read-side fold still cannot place the event |

### Chosen Option: **A - Fail the timeline** (recommended, pending the maintainer)

### Rationale

- A wins on consistency with the load methods and on never inventing a time (`AGENTS.md` section 3, gates fail closed); B wins when streams are retrofitted. The answer to Design Choice 1 decides which of the two matters.

**Class:** Dilemma

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | Package placement: the code lives in `src/Encina.Marten/Temporal/` (namespace `Encina.Marten.Temporal`), not in a second package; `Encina.DomainModeling` gets only `IBiTemporalEvent` | Settled | The #314 plan (Phase 1 task 1 creates that folder); `AGENTS.md` section 3 (every line serves a current purpose) |
| C2 | Naming: `ValidAtUtc` and `TransactionAtUtc` (UTC with the `AtUtc` suffix); the concepts keep the names "valid time" and "transaction time" | Settled | `AGENTS.md` section 4 |
| C3 | Transaction time is read from the event metadata (`EventWithMetadata.Timestamp`, the database clock), never set by the application; the repositories take no `TimeProvider` because they never need "now" (the write guard under Design Choice 4 B would, and takes one) | Settled | `AGENTS.md` section 3 (time); `MartenAggregateRepository.SaveAsync` comment on `QuickWithServerTimestamps` |
| C4 | Errors: `marten.temporal_valid_time_invalid` (`Validation`: an instant argument is `default`, or a `ValidAtUtc` of an event about to be written is `default`; caller input only), `marten.temporal_stored_valid_time_invalid` (`Internal`: an event already stored has a `default` `ValidAtUtc`, a data defect, ADR-062 R4), `marten.temporal_valid_time_missing` (`Internal`: an event of the stream does not implement `IBiTemporalEvent`), `marten.temporal_bounds_violated` (`Validation`, only under Design Choice 4 B). Reused from #314: `marten.temporal_invalid_range` (`Validation`, also for `default(Guid)`), `marten.temporal_tenant_required` (`InvalidRequest`), `marten.temporal_query_failed` (`Internal`), `marten.aggregate_not_found` (`NotFound`) | Settled | ADR-062 R1, R3, R4; the #314 plan row C2 |
| C5 | Reads go through `IQuerySession`, never open a unit of work and never call `SaveChangesAsync`; repositories are `TryAddScoped`, never injected into a singleton | Settled | `AGENTS.md` section 3 (registration completeness); the #314 plan rows C3 and C4 |
| C6 | Telemetry: no new instruments; the counter `encina.marten.temporal.queries` and the histogram `encina.marten.temporal.query.duration` of #314 get the operation values `valid_at`, `bi_temporal` and `timeline`, and the span `encina.marten.temporal.query` carries the same tag; the issue's `bitemporal_queries`, `bitemporal_query_duration`, `load_valid_at` and `timeline` names are dropped as duplicates; no stream id, tenant id or timestamp in a tag; the tenant tag only through the #2676 helper once merged | Settled | ADR-054 (decision 4 no `_total`; D4 tenant tag); the #314 plan row C6 |
| C7 | The timeline carries version, event type name, valid time and transaction time, never the event payload (the payload may hold personal data and is reachable through `GetHistoryAsync`) | Trivial | `AGENTS.md` section 3 (`EncinaError.Message` and data minimisation of logs); the issue's timeline table shows type names only |
| C8 | Crypto-shredding: reads return events as stored, so shredded fields stay unreadable exactly as in `LoadAsync` | Trivial | The #314 plan row C7 |
| C9 | Time instants are compared as instants (`DateTimeOffset` comparison); only `default` is rejected, an offset other than zero is not | Trivial | `DateTimeOffset` semantics; the AtUtc suffix names the intent, the type guarantees the comparison |
| C10 | Rejected: SQL temporal tables (database specific, incompatible with an append-only store); a separate read model per query type as the default (kept as the optional follow-up inside Design Choice 2 B) | Trivial | The issue's alternatives 2 and 3 |
| C11 | Fail closed on tenant: under the gate, a read with no tenant is a `Left` (`marten.temporal_tenant_required`); the reserved tenant literal `default` is never invented. The mechanism is Design Choice 6 | Settled | `AGENTS.md` section 3 (compliance and security gates fail closed); SPEC-002 DEC-006 |
| C12 | Timeline rows are in ascending version order (the stream order Marten returns), stated in the XML docs | Trivial | Stream order is the only order the store guarantees; the fold of Design Choice 3 uses the same order |

---

## Implementation Phases

### Delivery order and size

Five pull requests after #314's pull requests T1, T2 and T4 have merged (the namespace, the gate, `TemporalDiagnostics`, `TemporalLog` and the EventId range). Each builds and passes alone with its own tests.

| PR | Phase | Content | Files | Lines (est.) |
|----|-------|---------|-------|--------------|
| B1 | 1 | `IBiTemporalEvent`, `IBiTemporalRepository`, `BiTemporalTimeline`, validator, error codes | 10 | ~500 |
| B2 | 2 | `MartenBiTemporalRepository`, fold helper, registration, contract and integration tests | 11 | ~1,400 |
| B3 | 3 | `BiTemporalWriteGuard` decorator, its registration and the startup check | 9 | ~850 |
| B4 | 4 | Observability inside #314's instruments and range | 6 | ~450 |
| B5 | 5 | Guide, README, ADR, INVENTORY, ROADMAP, changelog, load and benchmark justifications | 8 | ~500 |

B2 has only about 100 lines of headroom, so the split point is fixed now: if B2 measures above 1,500 lines, the property and integration tests move to B2b (about 700 lines, 3 files: `BiTemporalFoldPropertyTests.cs`, `MartenBiTemporalRepositoryIntegrationTests.cs` and the manifest), which then precedes B3. B1 needs #314's T1 (contracts) only; B2, not B1, needs T2 (`TemporalTenantGate`), and B4 needs T4. If B4 slips, #332's rule to stop and renumber its ids is the safeguard for the shared EventId range.

### Phase 1: Contracts and Validation (pull request B1)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.DomainModeling/IBiTemporalEvent.cs` (`public interface IBiTemporalEvent : IDomainEvent { DateTimeOffset ValidAtUtc { get; } }` with XML docs and an example), `src/Encina.Marten/Temporal/IBiTemporalRepository.cs` (`public interface IBiTemporalRepository<TAggregate> where TAggregate : class, IAggregate` with `LoadValidAtAsync`, `LoadBiTemporalAsync`, `GetTimelineAsync`, each returning `Task<Either<EncinaError, ...>>`), `src/Encina.Marten/Temporal/BiTemporalTimeline.cs` (`public sealed class BiTemporalTimeline` with `IReadOnlyList<BiTemporalTimelineRow>`; `public sealed record BiTemporalTimelineRow(long Version, string EventTypeName, DateTimeOffset ValidAtUtc, DateTimeOffset TransactionAtUtc)`; the constructor null-checks the list), `src/Encina.Marten/Temporal/BiTemporalValidator.cs` (`internal static`: `Either<EncinaError, DateTimeOffset> ReadValidAt(object @event)` returning `marten.temporal_valid_time_missing` or `marten.temporal_stored_valid_time_invalid`, both `Internal`, because it reads stored events; `Validate` of an instant argument or of an event about to be written returns `marten.temporal_valid_time_invalid`, `Validation`).
2. **Modify** `src/Encina.Marten/MartenErrorCodes.cs` (the codes of row C4 that are new), `src/Encina.DomainModeling/PublicAPI.Unshipped.txt` (the interface, through `mechanical-fixer`), `.github/coverage-manifest/Encina.Marten.json` and `Encina.DomainModeling.json` (through `mechanical-fixer`).
3. Tests: new `tests/Encina.UnitTests/Marten/Temporal/BiTemporalValidatorTests.cs` (default valid time, missing interface, valid event), new `tests/Encina.GuardTests/Marten/Temporal/BiTemporalTimelineGuardTests.cs` (null rows; valid construction; an empty list is valid).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #328, plan docs/plans/bi-temporal-modeling-implementation-plan-328.md, phase 1. The #314 pull requests T1, T2 and T4 are merged (src/Encina.Marten/Temporal/ exists).
Encina.Marten has no PublicAPI.Unshipped.txt; Encina.DomainModeling has one.

TASK:
1. Create IBiTemporalEvent (DomainModeling), IBiTemporalRepository, BiTemporalTimeline and BiTemporalValidator in src/Encina.Marten/Temporal/.
2. Add the new error codes to MartenErrorCodes; PublicAPI line and manifests through mechanical-fixer.
3. Unit and guard tests.

KEY RULES:
- Every repository method returns Task<Either<EncinaError, T>>; no exceptions for invalid input; only DateTimeOffset, names end in AtUtc.
- Error codes carry the ErrorCategory of plan row C4 (ADR-062); never FailedPrecondition.
- The timeline never carries the event payload.
- XML docs with examples on every public member; zero warnings.

REFERENCE FILES:
- src/Encina.Marten/IAggregateRepository.cs, src/Encina.Marten/IEventMetadataQuery.cs, src/Encina.Marten/MartenErrorCodes.cs
- src/Encina.DomainModeling/IDomainEvent.cs, docs/plans/temporal-queries-implementation-plan-314.md
```

</details>

### Phase 2: Marten Repository and Registration (pull request B2)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.Marten/Temporal/MartenBiTemporalRepository.cs` (`public sealed class MartenBiTemporalRepository<TAggregate> : IBiTemporalRepository<TAggregate> where TAggregate : class, IAggregate, new()`; constructor `(IQuerySession session, IRequestContext requestContext, IOptions<EncinaMartenOptions> options, ILogger<MartenBiTemporalRepository<TAggregate>> logger, IServiceProvider? services = null)` the same shape as `MartenTemporalRepository`; `LoadValidAtAsync` fetches the stream, applies the tenant gate first, keeps the events whose `ValidAtUtc` is at most the instant and folds them in version order (Design Choice 3 A) with `new TAggregate().LoadFromHistory(...)`, `marten.aggregate_not_found` when no event qualifies; `LoadBiTemporalAsync` first restricts to `Timestamp <= asOfTransactionUtc` (`FetchStreamAsync(id, timestamp: ...)`) then the same valid-time filter; `GetTimelineAsync` builds rows in ascending version order (row C12) from the stream's `EventWithMetadata` and fails the whole timeline with `marten.temporal_valid_time_missing` when an event is not an `IBiTemporalEvent` (Design Choice 7 A)) and `src/Encina.Marten/Temporal/BiTemporalFold.cs` (`internal static`: the shared filter-and-fold, so the three methods and the property tests call one function).
2. **Modify** `src/Encina.Marten/ServiceCollectionExtensions.cs` (`AddBiTemporalRepository<TAggregate>()` with `TryAddScoped<IBiTemporalRepository<TAggregate>, MartenBiTemporalRepository<TAggregate>>()`), `.github/coverage-manifest/Encina.Marten.json` (through `mechanical-fixer`).
3. Tests: new `tests/Encina.UnitTests/Marten/Temporal/MartenBiTemporalRepositoryTests.cs` (substituted `IQuerySession`: empty stream, `default` instants are `Validation`, an event without the interface is `Internal`, a store exception is `marten.temporal_query_failed`, tenant gate branches), new `tests/Encina.UnitTests/Marten/Temporal/BiTemporalFoldTests.cs`, new `tests/Encina.GuardTests/Marten/Temporal/MartenBiTemporalRepositoryGuardTests.cs` (null constructor arguments, `default(Guid)` through the method), new `tests/Encina.ContractTests/Marten/Core/IBiTemporalRepositoryContractTests.cs` (the shape assertions on the real repository over a substituted session, modelled on `IAggregateRepositoryContractTests`), new `tests/Encina.PropertyTests/Marten/Temporal/BiTemporalFoldPropertyTests.cs` (FsCheck: for commuting events the valid-time fold does not depend on recording order; the as-of-transaction result only grows as the instant grows; with both instants at infinity the result equals the current state), new `tests/Encina.IntegrationTests/Marten/Temporal/MartenBiTemporalRepositoryIntegrationTests.cs` (shared `[Collection(MartenCollection.Name)]`: the issue's salary example, a backdated correction, a future-effective event, as-of-transaction before and after the correction, two tenants), edit the Marten DI test (`ValidateOnBuild` and `ValidateScopes` for `AddBiTemporalRepository`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT:
Issue #328 plan docs/plans/bi-temporal-modeling-implementation-plan-328.md, phase 2. B1 merged.

TASK:
1. MartenBiTemporalRepository, BiTemporalFold and AddBiTemporalRepository.
2. Unit, guard, contract, property and integration tests on Marten PostgreSQL (shared MartenFixture collection), DI test.

KEY RULES:
- Read through IQuerySession; never SaveChangesAsync; never call a read atomic or transactional.
- Reuse TemporalTenantGate and TemporalOptions of #314; never invent the tenant "default"; a foreign or unlabelled stream is NotFound.
- Fold in version order, filtered by valid time (Design Choice 3 A); transaction time is EventWithMetadata.Timestamp, never set by code.
- An event that is not IBiTemporalEvent is marten.temporal_valid_time_missing (Internal), never treated as valid at the transaction time.
- Catch exceptions at the store boundary only; never swallow a Left.

REFERENCE FILES:
- src/Encina.Marten/Temporal/MartenTemporalRepository.cs (from #314), src/Encina.Marten/MartenAggregateRepository.cs
- tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs
```

</details>

### Phase 3: Write Guard (pull request B3)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.Marten/Temporal/BiTemporalWriteGuard.cs` (`public sealed class BiTemporalWriteGuard<TAggregate> : IAggregateRepository<TAggregate> where TAggregate : class, IAggregate`; constructor `(IAggregateRepository<TAggregate> inner, ILogger<BiTemporalWriteGuard<TAggregate>> logger)`; `SaveAsync` and `CreateAsync` check every uncommitted event through `BiTemporalValidator`: a default `ValidAtUtc` returns `marten.temporal_valid_time_invalid` and an event that does not implement `IBiTemporalEvent` returns `marten.temporal_valid_time_missing` before delegating, because the read contract rejects such events and a successful write would leave the stream unreadable; `LoadAsync` overloads delegate unchanged; under Design Choice 4 B a bounds check is added with a `TimeProvider`).
2. **Create** `src/Encina.Marten/Temporal/BiTemporalGuardStartupCheck.cs` (`IHostedService` or `IValidateOptions` over the service provider: for every `T` passed to `AddBiTemporalRepository<T>()` it resolves `IAggregateRepository<T>` in a scope and fails startup with a `Left`-style configuration error when the instance is not `BiTemporalWriteGuard<T>`).
3. **Modify** `ServiceCollectionExtensions.cs`. Mechanism (checked against `src/Encina.Marten/ServiceCollectionExtensions.cs`: `AddEncinaMarten` registers the open generic `IAggregateRepository<>` with `TryAddScoped` at line 52, `AddAggregateRepository<T>` registers the closed type with `TryAddScoped` at line 143 and `AddSnapshotableAggregate<T>` with `AddScoped` at line 372; Microsoft DI cannot decorate an open generic and the project has no Scrutor): `AddBiTemporalRepository<T>()` removes the existing closed `IAggregateRepository<T>` descriptor if one exists and registers a factory for the closed type that builds the inner repository through `ActivatorUtilities` (the removed descriptor's implementation type, or `MartenAggregateRepository<T>` when only the open generic exists) and wraps it. It never throws for a missing registration because the open generic is always present after `AddEncinaMarten`. A later `AddSnapshotableAggregate<T>` or `AddAggregateRepository<T>` call re-registers the repository and would drop the guard: that order is caught by the startup check above, not silently accepted. `.github/coverage-manifest/Encina.Marten.json` (through `mechanical-fixer`).
4. Tests: new `tests/Encina.UnitTests/Marten/Temporal/BiTemporalWriteGuardTests.cs` (default valid time never reaches the inner repository; valid events pass through; a non-bi-temporal event is rejected with `marten.temporal_valid_time_missing` and never reaches the inner repository; a `Left` of the inner repository is returned, not hidden), new `tests/Encina.GuardTests/Marten/Temporal/BiTemporalWriteGuardGuardTests.cs`; edit `MartenBiTemporalRepositoryIntegrationTests.cs` (new methods: a save with a default valid time returns `Validation` and the stream stays unchanged; a save of a non-bi-temporal event is rejected and a save-then-read case proves every accepted write stays readable through `LoadValidAtAsync`); new `BiTemporalGuardStartupCheckTests.cs` (guard present passes; bypassed guard fails), edit the DI test (built with `ValidateOnBuild` and `ValidateScopes`, both orders: guard after `AddAggregateRepository<T>` resolves the guard over the real repository; guard after `AddSnapshotableAggregate<T>` resolves the guard over `SnapshotAwareAggregateRepository<T>`; guard with only the open generic present resolves the guard over `MartenAggregateRepository<T>`; `AddSnapshotableAggregate<T>` after the guard fails the startup check, including the sequence `AddAggregateRepository<T>(); AddBiTemporalRepository<T>(); AddSnapshotableAggregate<T>();`, because the check compares the instance resolved last, not call order; both snapshot registration orders are covered).

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT:
Issue #328 plan docs/plans/bi-temporal-modeling-implementation-plan-328.md, phase 3. B1 and B2 merged; the maintainer answered Design Choice 5.

TASK:
1. BiTemporalWriteGuard decorator, the descriptor replacement inside AddBiTemporalRepository and BiTemporalGuardStartupCheck.
2. Unit, guard and DI tests, plus one integration method.

KEY RULES:
- The guard returns Left (Validation) before anything is appended; a Left of the inner repository is returned unchanged.
- The decorator never injects a scoped service into a singleton; the inner repository is built through ActivatorUtilities from the replaced descriptor's type (or MartenAggregateRepository<T> when only the open generic exists); a bypassed guard fails startup.
- No comment may call the guard atomic with the append.

REFERENCE FILES:
- src/Encina.Marten/ServiceCollectionExtensions.cs (AddAggregateRepository, AddSnapshotableAggregate), docs/plans/marten-aggregate-cache-implementation-plan-697.md (decorator registration)
```

</details>

### Phase 4: Observability inside #314's Instruments (pull request B4)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.Marten/Temporal/BiTemporalLog.cs` (`[LoggerMessage]`, `internal static partial class`, ids 12456-12461 inside `MartenTemporal`: 12456 valid-time load completed (Debug: events folded, events excluded), 12457 bi-temporal load completed (Debug), 12458 timeline built (Debug: rows), 12459 write guard rejected an event (Warning: error code, event type name), 12460 non-bi-temporal event in a bi-temporal stream (Warning: event type name), 12461 bi-temporal query failed (Error: error code, `ex.ForLogging()`)).
2. **Modify** `src/Encina.Marten/Temporal/Diagnostics/TemporalDiagnostics.cs` (the new operation values of row C6; no new instrument), `MartenBiTemporalRepository.cs` and `BiTemporalWriteGuard.cs` (record spans, counter, logs), `.github/coverage-manifest/Encina.Marten.json` (through `mechanical-fixer`). `EventIdRanges.cs`, the registry, the allocation map and the OpenTelemetry registration are not edited: #314's pull request T4 already registered the range and the source and meter.
3. Tests: new `tests/Encina.UnitTests/Marten/Temporal/BiTemporalDiagnosticsTests.cs` (a listener sees the operation values; no tag carries an id or an instant); run `EventIdRegistryAgreementTests` and `EncinaEventIdAllocationTests`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
Issue #328 plan docs/plans/bi-temporal-modeling-implementation-plan-328.md, phase 4. B1-B3 merged and #314 T4 merged (MartenTemporal 12450-12499).

TASK:
1. BiTemporalLog with ids 12456-12461 and the new operation values on the existing instruments.
2. Wire spans, counter, histogram and logs into the repository and the guard.

KEY RULES:
- Ids are packed 12456-12461 without gaps inside the existing MartenTemporal range; if #314 T4 did not land, stop and report.
- ADR-054: no new instrument, no _total, no ids or instants in tags.
- Never log EncinaError.Message or an event payload; exceptions go through ForLogging().

REFERENCE FILES:
- src/Encina.Marten/Temporal/TemporalLog.cs and Diagnostics/TemporalDiagnostics.cs (from #314), src/Encina/Diagnostics/EventIdRanges.cs
```

</details>

### Phase 5: Documentation and Finalization (pull request B5)

<details>
<summary>Tasks</summary>

1. Through `docs-writer`: `docs/features/bi-temporal-modeling.md` (the three questions with the financial and HR examples rewritten against `Either`, why `LoadAsOfAsync` is `GetAtAsync`, the database-clock semantics, the fold rule, the write guard and its registration order, when bi-temporal is worth its cost), a section in `src/Encina.Marten/README.md`, `docs/INVENTORY.md`, `ROADMAP.md` line for #328, and the ADR for Design Choices 1 and 3 in `docs/architecture/adr/` (the number is assigned when the ADR pull request opens).
2. `changelog.d/328-bi-temporal-modeling.added.md` through `mechanical-fixer`; the two justification files for the test types the issue's matrix lists and Design Choice 2 A skips: `tests/Encina.LoadTests/Marten/Temporal/BiTemporal.md` (replay is read-only and not concurrent) and `tests/Encina.BenchmarkTests/Marten/Temporal/BiTemporal.md` (replay cost against stream length is justified while replay-and-filter is chosen), each in the justification-file format of `AGENTS.md` section 9.
3. Build with zero warnings; every coverage flag reaches the targets below; the PR reports the measured per-file coverage.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
Issue #328 plan docs/plans/bi-temporal-modeling-implementation-plan-328.md, phase 5. All code merged.

TASK:
1. Ask docs-writer for the guide, README section, INVENTORY, ROADMAP line and the ADR; the fragment through mechanical-fixer.
2. Report measured per-file coverage against the plan.

KEY RULES:
- Documentation never types coverage figures by hand (covref markers); public text never names a private client application.
- The guide states that valid time is supplied by the caller, transaction time is the database clock, the feature is Marten-only (ADR-027), and a read is never atomic with a write.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md, docs/features/
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| SQL:2011 temporal tables; Datomic (named in the issue) | Valid time and system time as separate dimensions | Contract of the three queries |
| Arkency, "Fixing the past and dealing with the future using bi-temporal event sourcing"; Fowler, Time Narrative (named in the issue) | Bi-temporal event sourcing patterns | Fold semantics (Design Choice 3) |
| `AGENTS.md` sections 3 and 4 | ROP, fail-closed gates, `TimeProvider`, `AtUtc` naming | Rows C2 to C5 |
| ADR-027, ADR-036, ADR-054, ADR-062 | Marten only; read audit; telemetry; error categories | Scope, rows C4 and C6 |
| SPEC-002 DEC-006 | Gates fail closed | Design Choice 6 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `ITemporalRepository<T>`, `TemporalTenantGate`, `TemporalOptions`, `TemporalDiagnostics`, `TemporalLog` | `src/Encina.Marten/Temporal/` (planned by #314) | Transaction-time reads, tenant gate, instruments, EventId range |
| `EventWithMetadata`, `EventQueryResult` | `src/Encina.Marten/IEventMetadataQuery.cs` | Transaction time and the timeline rows |
| `MartenAggregateRepository<T>.Replay` | `src/Encina.Marten/MartenAggregateRepository.cs` | Fold pattern |
| `IDomainEvent` | `src/Encina.DomainModeling/IDomainEvent.cs` | Base of `IBiTemporalEvent` |
| `MultiTenancyMarker`, `IRequestContext` | `src/Encina/Abstractions/` | Multi-tenant detection, tenant id |
| `MartenFixture` and `[Collection(MartenCollection.Name)]` | `tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs` | Real Marten on PostgreSQL |
| `EncinaEventIdAllocationTests`, `EventIdRegistryAgreementTests` | `tests/Encina.UnitTests/Testing/Architecture/` | Allocation map and registry (already map `Encina.Marten` to `MartenTemporal` after #314 T4) |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Marten` (existing field `MartenTemporal` of #314) | ids `12456-12461` inside `12450-12499` | No new range: ADR-021 lets a package allocate ids inside its own registered range, and `Encina.Marten` already maps to `MartenTemporal` once #314's pull request T4 merges (it uses 12450-12455). #332 takes 12462 onward in the same range; the remaining free ids of the range are 12467-12499. Packed without gaps: 12456 valid-time load, 12457 bi-temporal load, 12458 timeline, 12459 write guard rejected, 12460 non-bi-temporal event, 12461 query failed |

### Estimated File Count

| PR | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|-------------|-----------|--------------|----------|-------|-------|--------------|
| B1 | 4 (`IBiTemporalEvent`, `IBiTemporalRepository`, `BiTemporalTimeline`, `BiTemporalValidator`) | 1 (`MartenErrorCodes.cs`) | 2 | 0 | 2 (`Encina.Marten.json`, `Encina.DomainModeling.json`) | 1 (`PublicAPI.Unshipped.txt` of `Encina.DomainModeling`) | 10 | ~500 |
| B2 | 2 (`MartenBiTemporalRepository`, `BiTemporalFold`) | 1 (`ServiceCollectionExtensions.cs`) | 6 (unit x2, guard, contract, property, integration) | 1 (Marten DI test) | 1 | 0 | 11 | ~1,400 |
| B3 | 2 (`BiTemporalWriteGuard`, `BiTemporalGuardStartupCheck`) | 1 (`ServiceCollectionExtensions.cs`) | 3 (guard unit, guard-argument, startup-check unit) | 2 (DI test, integration test) | 1 | 0 | 9 | ~850 |
| B4 | 1 (`BiTemporalLog`) | 3 (`TemporalDiagnostics.cs`, repository, guard) | 1 | 0 | 1 | 0 | 6 | ~450 |
| B5 | 0 | 0 | 0 | 0 | 0 | 8 (guide, README, INVENTORY, ROADMAP, ADR, fragment, two justification `.md`) | 8 | ~500 |
| **Total** | **9** | **6** | **12** | **3** | **5** | **9** | **44** | **~3,700** |

Column check: 9 + 6 + 12 + 3 + 5 + 9 = 44 = 10 + 11 + 9 + 6 + 8. No existing interface changes: `IAggregateRepository`, `IEventMetadataQuery` and `ITemporalRepository` are untouched; `IBiTemporalRepository` has one implementer (this plan) and no fake; `BiTemporalWriteGuard` is a new implementer of `IAggregateRepository` that the plan owns, and the 64 test files that substitute `IAggregateRepository<T>` with NSubstitute are not affected. `new MartenBiTemporalRepository<` sites exist only in the plan's own tests. Under Design Choice 4 B, B3 adds `BiTemporalOptions` and an `EncinaMartenOptions` property (4 files, about 250 lines, still within the limits). The orchestrator recounts with a grep on the branch when it writes each brief.

Per-file coverage targets (percent of coverable lines; the existing-file baseline is read from `.github/coverage-manifest/*.json` on `origin/main` `e6d03e23d` and a target is never lowered; new rows are added in the pull request that creates the file, which reports the measured per-file coverage against these; guard tests reach constructor and argument checks only, so guard targets are 15 to 30, chosen for that reason and not measured):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Temporal/IBiTemporalRepository.cs` | 0 | 0 | 0 | 0 | 0 | Interface with no executable code; behavior is covered through the implementation |
| `DomainModeling/IBiTemporalEvent.cs` | 0 | 0 | 0 | 0 | 0 | Interface with no executable code |
| `Temporal/BiTemporalTimeline.cs` | 80 | 30 | 0 | 0 | 0 | The file holds one class with a single null-checking constructor and a positional record (no executable code), so guard tests reach only that constructor; row construction by unit |
| `Temporal/BiTemporalGuardStartupCheck.cs` | 90 | 0 | 0 | 0 | 0 | Guard present and bypassed branches by `BiTemporalGuardStartupCheckTests`; it takes a service provider and validates it, no argument check beyond the framework's |
| `Temporal/BiTemporalValidator.cs` | 95 | 0 | 0 | 0 | 0 | Table-driven branches (default, missing interface, valid); no reference-type parameter checked by guard |
| `Temporal/BiTemporalFold.cs` | 95 | 0 | 0 | 85 | 0 | Pure filter-and-fold: branches by unit, invariants by property |
| `Temporal/MartenBiTemporalRepository.cs` | 35 | 20 | 40 | 0 | 85 | Unit: substituted-session error paths and gate branches; integration: behavior needs a real stream; guard: constructor and argument checks only; contract: shape assertions over a substituted session |
| `Temporal/BiTemporalWriteGuard.cs` | 95 | 25 | 0 | 0 | 40 | Small decorator, every branch by unit; one integration save with a default valid time |
| `Temporal/BiTemporalLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated `[LoggerMessage]` partial class; bodies are exercised through the integration tests' logger |
| `Temporal/Diagnostics/TemporalDiagnostics.cs` (from #314) | 80 | 0 | 0 | 0 | 0 | Instruments reached by the listener test; internal static, no validated parameter |
| `ServiceCollectionExtensions.cs` (existing, `Encina.Marten.json`) | 95 | 65 | 0 | 0 | 0 | Unchanged from the manifest (unit 95, guard 65); the DI tests of B2 and B3 cover the new registrations |
| `MartenErrorCodes.cs` (existing) | default | default | 0 | 0 | 0 | Manifest has no per-file target (constants); not set by this plan |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #328 - bi-temporal modeling for event-sourced aggregates in Encina.Marten - in five small pull requests
(B1 to B5), in order, after #314's pull requests T1, T2 and T4 have merged. Plan: docs/plans/bi-temporal-modeling-implementation-plan-328.md.

PROJECT CONTEXT:
- Encina .NET 10 / C# 14, pre-1.0, no [Obsolete], no compatibility layers. Edit with Edit/Write only; PublicAPI lines, manifests and
  changelog through mechanical-fixer; the guide, README and ADR through docs-writer.
- Encina.Marten has no PublicAPI.Unshipped.txt; Encina.DomainModeling has one. Marten 9.38.0 on PostgreSQL (ADR-027, Marten only).
- Do not add LoadAsOfAsync (it is #314's GetAtAsync), a valid-time projection or an EventStoreDB path.

IMPLEMENTATION OVERVIEW:
1. B1: IBiTemporalEvent, IBiTemporalRepository, BiTemporalTimeline, BiTemporalValidator, error codes.
2. B2: MartenBiTemporalRepository, BiTemporalFold, AddBiTemporalRepository; contract, property and integration tests.
3. B3: BiTemporalWriteGuard decorator; B4: BiTemporalLog ids 12456-12461 and the operation values on #314's instruments.
4. B5: documentation and the changelog fragment.

KEY PATTERNS:
- ROP: every method returns Task<Either<EncinaError, T>>; errors are never swallowed; EncinaError.Message never reaches a log or tag.
- Fail closed: the tenant gate of #314 is reused; an event without valid time is an Internal Left, never defaulted.
- ADR-062 categories per plan row C4; never FailedPrecondition. ADR-054: no _total, no ids or instants in tags.
- Reads use IQuerySession; never call anything atomic or transactional.
- Guard tests for every public constructor and method parameter; a nullable parameter that accepts null gets a valid-result test.

REFERENCE FILES:
- src/Encina.Marten/Temporal/ (from #314), src/Encina.Marten/MartenAggregateRepository.cs, src/Encina.Marten/IEventMetadataQuery.cs
- src/Encina.Marten/ServiceCollectionExtensions.cs, src/Encina.DomainModeling/IDomainEvent.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ⏭️ | Cached temporal results follow the aggregate cache plan (#697, open); no separate issue because #697 is the named owner |
| 2 | OpenTelemetry | ✅ Phase 4 | Operation values on #314's span, counter and histogram (row C6); never ids or instants |
| 3 | Structured Logging | ✅ Phase 4 | `BiTemporalLog` ids 12456-12461 inside `MartenTemporal`; error code and exception type only |
| 4 | Health Checks | ❌ N/A | Uses the existing `MartenHealthCheck`; no new dependency |
| 5 | Validation | ✅ Phases 1 and 3 | `ValidAtUtc` required and not `default` at write (guard) and read (validator); the ordering rule is Design Choice 4 |
| 6 | Resilience | ❌ N/A | In-process reads on the existing Marten session; Marten and Npgsql own connection retry |
| 7 | Distributed Locks | ❌ N/A | Read-only queries; the event store handles append concurrency |
| 8 | Transactions | ❌ N/A | Reads open no unit of work; the write guard adds no transaction and delegates to the normal save |
| 9 | Idempotency | ❌ N/A | Append-only store; reads are idempotent by nature |
| 10 | Multi-Tenancy | ✅ Phase 2 | The fail-closed `TemporalTenantGate` of #314 is reused (Design Choice 6); isolation by construction arrives with #326 |
| 11 | Module Isolation | ❌ N/A | Streams and events carry no module identifier in `Encina.Marten` today; the real type is `IModuleExecutionContext`, the issue's `IModuleContext` does not exist |
| 12 | Audit Trail | ✅ Phase 2 | The timeline is the audit view of the events themselves; read-audit of regulated temporal reads (`IReadAuditStore`, ADR-036) is the opt-in decorator of the [DEBT] issue file proposed by the #314 plan, which covers this repository too, so no second issue is written here |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| #314 pull requests T1 (contracts), T2 (`MartenTemporalRepository`, `TemporalTenantGate`) and T4 (`TemporalDiagnostics`, `TemporalLog`, range `MartenTemporal`) | Plan merged, code not started | B1 needs T1, B2 needs T2, B4 needs T4; the issue is open with `needs-decision`, and the maintainer's answers to its Design Choices 3, 7 and 8 shape B2 (see Design Choices 3 and 6 of this plan) |
| `EventWithMetadata.Timestamp` (server clock) | Merged | `src/Encina.Marten/IEventMetadataQuery.cs` |
| Marten integration fixture | Merged | `MartenFixture` |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| Per-tenant Marten sessions | #326 | The header gate stays as defence in depth |
| Tenant tag helper | #2676 | B4 adds the tenant tag when it has merged |
| Multi-stream temporal projections | #324, #535 | Owners of valid-time projections (Design Choice 2 B) |
| Aggregate cache | #697 | Caching of temporal results |

---

## Next Steps

1. Link this plan from #328 and ask the maintainer to answer Design Choices 1 to 7 when work starts (the issue's D1 to D4 are Design Choices 1 to 4; Design Choices 5 to 7 are this plan's own Dilemmas, and 6 follows the answers to #314's Design Choices 3 and 7).
2. Implement B1 to B4 in order after #314's pull requests T1, T2 and T4; B5 last. #332 (tri-temporal) starts only after B2.
3. Maintainer action: amend the acceptance criteria of #328 that name `LoadAsOfAsync`, projection support for bi-temporal queries and an EventStoreDB path to the outcome of this plan (this plan never comments on an issue); ADR-027 excludes `Encina.EventStoreDB` from new features.
