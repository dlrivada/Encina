# Implementation Plan: Tri-Temporal Modeling Support (`Encina.Marten.Temporal`)

> **Issue**: [#332](https://github.com/dlrivada/Encina/issues/332)
> **Type**: Feature
> **Related**: #328 (bi-temporal, prerequisite), #314 (temporal queries; creates the `Encina.Marten.Temporal` namespace), #326 (Marten multi-tenancy), #697 (aggregate cache), #2676 (tenant tag helper), ADR-027, ADR-036, ADR-054, ADR-062
> **Complexity**: Medium (5 phases, 5 pull requests, one provider; very high only in concept, small in code because it reuses #328)
> **Estimated Scope**: ~500 lines of production code + ~1,500 lines of tests, documentation and manifests, in five pull requests of at most 15 files and 1,500 lines (recommended answers to the Dilemmas assumed)

---

## Summary

### What exists today (read on 2026-12-01, `origin/main` `e6d03e23d`)

- Nothing of `ITriTemporalEvent`, `ITriTemporalRepository` or tri-temporal code exists. The prerequisites are plans, not code: the merged plan of #314 (`docs/plans/temporal-queries-implementation-plan-314.md`) creates the namespace and folder `src/Encina.Marten/Temporal/` inside `Encina.Marten` (it is not a package), and the plan of #328 (`docs/plans/bi-temporal-modeling-implementation-plan-328.md`, opened as its own pull request) adds `IBiTemporalEvent` (`ValidAtUtc`, in `Encina.DomainModeling`), `IBiTemporalRepository<T>`, `BiTemporalFold`, `BiTemporalValidator`, `BiTemporalWriteGuard<T>` and the error codes `marten.temporal_valid_time_invalid` and `marten.temporal_valid_time_missing`. #328 and #314 are open and carry `needs-decision`; their answers shape this plan (Design Choice 4).
- Transaction time is the Marten event timestamp (`EventWithMetadata.Timestamp`, `src/Encina.Marten/IEventMetadataQuery.cs`; Marten 9.38.0 defaults to `EventAppendMode.QuickWithServerTimestamps`, so it is the database server clock and cannot be a property of the event body). Decision time is neither stored nor known to the event store: it is a fact the caller supplies, like valid time.
- The issue's "Related" line points to #319 (today the Idempotency Key Generator); the bi-temporal issue is #328, and #315 (Durable Execution) is unrelated. `ITenantContext` and `IModuleContext` do not exist: the tenant comes from `IRequestContext.TenantId` and `MultiTenancyMarker`, modules from `IModuleExecutionContext`.

### What this plan delivers

- **`ITriTemporalEvent : IBiTemporalEvent`** in `Encina.DomainModeling` with `DateTimeOffset DecisionAtUtc { get; }` (the original sketch's `DecisionTime`, renamed by `AGENTS.md` section 4).
- **`ITriTemporalRepository<TAggregate>`** in `Encina.Marten.Temporal` (every method `Task<Either<EncinaError, ...>>`): `LoadTriTemporalAsync(id, validAtUtc, decisionAtUtc, transactionAtUtc)` and `GetTimelineAsync(id)` returning `TriTemporalTimeline` (rows of version, event type name and the three instants, no payload; non-generic because the timeline is about events, not aggregate state), registered per aggregate by `AddTriTemporalRepository<TAggregate>()`.
- **The decision-time check on the write path**: `BiTemporalWriteGuard<T>` of #328 also refuses an `ITriTemporalEvent` whose `DecisionAtUtc` is `default` (Design Choice 6).
- **Reuse, not a parallel stack**: the fold, the validator, the tenant gate, the instruments and the EventId range of #314 and #328.
- **Not delivered**: a generic N-temporal engine, a `TriTemporalAggregate` base class, a decision-time index or projection (valid-time and decision-time projections belong to #324 and #535, both open), EventStoreDB (ADR-027).
- Affected packages: `Encina.Marten` (code and `.github/coverage-manifest/Encina.Marten.json`), `Encina.DomainModeling` (the interface, its `PublicAPI.Unshipped.txt` and manifest). `Encina` core and `Encina.OpenTelemetry` are not touched. Provider category: event sourcing (Marten, ADR-027); the 10-database rule does not apply.

---

## Design Choices

<details>
<summary><strong>1. Ordering constraints among the three times (Dilemma D1 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Only that every instant is non-`default`; no ordering enforced** | Matches the issue's example (decisions about past or future facts); no false rejections | No guard against nonsensical data such as a decision recorded as made after it was stored |
| **B) Enforce `DecisionAtUtc <= now` at write (the write instant from `TimeProvider`), leaving valid time unconstrained or bounded as in #328 Design Choice 4** | Catches data-entry and fraud signals; fails closed | Blocks recording a decision made in a future meeting as planned; needs a clock-skew allowance; the stored transaction time is the database clock, not the write instant of the application |

### Chosen Option: **A - No ordering constraint** (recommended, pending the maintainer)

### Rationale

- A wins in general domains and keeps the guard consistent with #328 Design Choice 4 A (recommended there too); B wins in claims and regulated audit, where a decision "made after it was stored" is a fraud signal. B adds `TriTemporalOptions.MaxDecisionSkew` (a `TimeSpan`), a `TimeProvider` constructor argument on the write guard and the code `marten.temporal_decision_time_future` (`Validation`), about 4 files and 250 lines inside pull request C3.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Shape of the tri-temporal query (Dilemma D2 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) All three instants required (the issue's sketch)** | Explicit; impossible to forget a dimension | Verbose for the common "as of now, valid today" call |
| **B) A fluent query with optional dimensions, each defaulting to "latest"** | Ergonomic for everyday use | A dimension can be left open by accident; more API surface to test |

### Chosen Option: **A - All three instants required** (recommended, pending the maintainer)

### Rationale

- A wins for audits and legal reconstruction, where every instant matters and "latest" must be a deliberate `DateTimeOffset.MaxValue`; B wins when most callers are application reads. B can be added later as a thin builder over A without changing it, so A does not close B.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Packaging (Dilemma D3 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Inside `Encina.Marten` (folder `Temporal/`) behind its own opt-in registration `AddTriTemporalRepository<T>()`** | No new package, csproj, README, manifest, PublicAPI files or five test-project references; shares internals with #328 | Every user of `Encina.Marten` carries a few more classes, though none is registered or run without the opt-in |
| **B) A separate package, for example `Encina.Marten.Temporal.TriTemporal`** | The rare feature is isolated | The code has no extra dependency to isolate (it uses only `Encina.Marten` and `Encina.DomainModeling`), the shared internals (`BiTemporalFold`, the gate) are `internal` and need `InternalsVisibleTo` or a public surface, and the package adds at least 10 files of ceremony |

### Chosen Option: **A - Inside `Encina.Marten`** (recommended, pending the maintainer)

### Rationale

- A wins because pay-for-what-you-use (`AGENTS.md` section 1) is met by the opt-in registration and there is no dependency weight to avoid; B wins when package count matters less than keeping the rare feature out of the main package's surface, or when a package of its own is wanted for documentation and versioning. Under B, pull request C1 grows by the package skeleton (csproj, two PublicAPI files, solution entry, five test-project references, manifest) and `BiTemporalFold` and the tenant gate become public or visible through `InternalsVisibleTo`.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Meaning of the fold across three dimensions (inherits #328 Design Choice 3)</strong></summary>

### Options Considered

Scenario: v1 recorded with valid Jan 1 and decision Jan 2, v2 recorded with valid Mar 1 and decision Mar 2, v3 recorded last with valid Feb 1 and decision Feb 2, asked at valid Feb 15, decision Feb 15, transaction at infinity.

| Option | Pros | Cons |
|--------|------|------|
| **A) Include an event when its valid time, decision time and transaction time are each at most the requested instant, and fold the included events in version order** | `Apply` order and write-time invariants stay as written; the scenario folds {v1, v3} | A late-recorded earlier fact is applied after later ones, so the state can be semantically odd |
| **B) Include the same set but fold in valid-time order** | Reflects business reality | Reorders events relative to validation; needs aggregate support |

### Chosen Option: **A - Version order, filtered** (recommended, pending the maintainer)

### Rationale

- This repeats #328 Design Choice 3 and #314 Design Choice 8 for a third dimension: the answer must be the same in all three plans, so it is recorded as a Dilemma here too and is answered once by the maintainer for the family. A wins when events commute or the aggregate tolerates reordering; B wins for ledger-like aggregates built for it.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Reuse of the bi-temporal stack</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ITriTemporalEvent : IBiTemporalEvent`; the tri-temporal repository reuses `BiTemporalFold`, `BiTemporalValidator`, the tenant gate, the instruments and the EventId range** | One implementation of the shared logic; every tri-temporal event is also a valid bi-temporal event, so a stream can be read both ways | The tri-temporal feature cannot ship before #328 |
| **B) A parallel stack with its own fold and validator** | Independent of #328 | Two implementations of the same rules to keep equal; every line must serve a current purpose |

### Chosen Option: **A - Build on #328**

### Rationale

- A keeps a single implementation of the shared rules and the issue itself says the feature "cannot be built before #328". What is settled is only the principle: shared fold, validator, gate and instruments are reused, never written twice.
- Sibling dependency: `ITriTemporalEvent : IBiTemporalEvent` exists only if the maintainer answers the #328 plan's Design Choice 1 (where valid time lives) with its option A, a marker interface; under its option B (an event header) there is no `IBiTemporalEvent`, and C1 (the interface), C2 (the repository fold) and C3 (the guard check) change shape while the principle stays. Likewise #328's Design Choices 3 and 4 (fold order, bounds) and 5 (write-check mechanism) decide what this plan's fold and guard look like; this plan follows those answers.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (every line serves a current purpose); the issue's own sequencing (it extends #328)

</details>

<details>
<summary><strong>6. Where the decision-time write check lives</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Extend `BiTemporalWriteGuard<T>` of #328: it checks `ITriTemporalEvent.DecisionAtUtc` as well; `AddTriTemporalRepository<T>()` installs the guard once (skipped when `AddBiTemporalRepository<T>()` already installed it)** | One decorator on the write path; no double decoration | The guard knows two interfaces; it follows #328 Design Choice 5 (decorator, recommended there, pending) |
| **B) A second decorator for tri-temporal events** | Each guard knows one interface | Two decorators stack on one repository; order and duplicate-registration traps |

### Chosen Option: **A - One guard** (recommended, pending the maintainer)

### Rationale

- A wins as long as #328 Design Choice 5 keeps the decorator; if the maintainer picks the session listener or no write check there, this choice follows it (the read-side check of `default` stays in every case). B wins only if the guards must be versioned independently.

**Class:** Dilemma

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | Naming: `DecisionAtUtc` next to `ValidAtUtc` and `TransactionAtUtc`; the concept names stay "valid time", "decision time", "transaction time" | Settled | `AGENTS.md` section 4 |
| C2 | Transaction time is read from the event metadata, never set by the application; decision time and valid time are supplied by the caller | Settled | `AGENTS.md` section 3 (time); #328 plan row C3 |
| C3 | Errors: `marten.temporal_decision_time_invalid` (`Validation`: `DecisionAtUtc` or an instant argument is `default`), `marten.temporal_decision_time_missing` (`Internal`: an event of the stream does not implement `ITriTemporalEvent`); reused from #314 and #328: `marten.temporal_invalid_range` (`Validation`, `default(Guid)`), `marten.temporal_valid_time_invalid` (`Validation`), `marten.temporal_tenant_required` (`InvalidRequest`), `marten.temporal_query_failed` (`Internal`), `marten.aggregate_not_found` (`NotFound`) | Settled | ADR-062 R1, R3, R4; `FailedPrecondition` (valid since the #3420 D4 decision) is deliberately not used because no tri-temporal case needs it |
| C4 | Tenant isolation: under the gate a missing tenant is a `Left` (`marten.temporal_tenant_required`) and the tenant `default` is never invented. The gate itself (condition, first-event header or per-event filter, a foreign or unlabelled stream as `NotFound`) and the identifier collisions across tenants follow the #314 plan's Design Choices 3 and 7, both pending the maintainer, whatever the answer is; no restatement of either is made here | Settled (the fail-closed rule only) | `AGENTS.md` section 3 (compliance and security gates fail closed); SPEC-002 DEC-006 |
| C5 | Telemetry: no new instrument; operation values `tri_temporal` and `tri_timeline` on `encina.marten.temporal.queries`, `encina.marten.temporal.query.duration` and the span `encina.marten.temporal.query` of #314; the issue's `tritemporal_queries`, `tritemporal_query_duration`, `load_tri_temporal` and `tri_timeline` names are dropped as duplicates; no stream id, tenant id or instant in a tag; the tenant tag only through the #2676 helper once merged | Settled | ADR-054 (decision 4 no `_total`; D4 tenant tag); #314 plan row C6 |
| C6 | Reads use `IQuerySession`, never open a unit of work and never call `SaveChangesAsync`; repositories are `TryAddScoped` | Settled | `AGENTS.md` section 3 (registration completeness); #314 plan rows C3 and C4 |
| C7 | The timeline never carries the event payload; crypto-shredded fields stay unreadable exactly as in `LoadAsync` | Trivial | #328 plan rows C7 and C8 |
| C8 | Rejected: a generic N-temporal engine (three dimensions are the only documented need) and a `TriTemporalAggregate` base class (forces inheritance; the interface lets any event take part) | Settled | `AGENTS.md` sections 1 and 3 (pay-for-what-you-use, every line serves a current purpose); the issue's alternatives 2 and 3 |
| C9 | The documentation says up front that most systems do not need tri-temporal and shows the "when to use" table (simple audit trail: #314; backdated corrections: #328; decision audit and fraud detection: this feature) | Trivial | The issue's acceptance criterion "clear guidance on when to use tri-temporal" |

---

## Implementation Phases

### Delivery order and size

Five pull requests after #328's pull requests B1 and B2 have merged (B3 for the write guard, B4 for the log and range ids). Each builds and passes alone with its own tests.

| PR | Phase | Content | Files | Lines (est.) |
|----|-------|---------|-------|--------------|
| C1 | 1 | `ITriTemporalEvent`, `ITriTemporalRepository`, `TriTemporalTimeline`, validator and error codes | 10 | ~450 |
| C2 | 2 | `MartenTriTemporalRepository`, fold, registration, contract, property and integration tests | 11 | ~1,300 |
| C3 | 3 | Decision-time write check in `BiTemporalWriteGuard` | 6 | ~400 |
| C4 | 4 | Observability inside #314's instruments and range | 6 | ~400 |
| C5 | 5 | Guide, README, INVENTORY, ROADMAP, changelog | 5 | ~400 |

### Phase 1: Contracts and Validation (pull request C1)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.DomainModeling/ITriTemporalEvent.cs` (`public interface ITriTemporalEvent : IBiTemporalEvent { DateTimeOffset DecisionAtUtc { get; } }` with XML docs and the claims example), `src/Encina.Marten/Temporal/ITriTemporalRepository.cs` (`LoadTriTemporalAsync(Guid id, DateTimeOffset validAtUtc, DateTimeOffset decisionAtUtc, DateTimeOffset transactionAtUtc, CancellationToken ct)` and `GetTimelineAsync(Guid id, CancellationToken ct)`, each `Task<Either<EncinaError, ...>>`), `src/Encina.Marten/Temporal/TriTemporalTimeline.cs` (`public sealed class TriTemporalTimeline` over `IReadOnlyList<TriTemporalTimelineRow>`; `public sealed record TriTemporalTimelineRow(long Version, string EventTypeName, DateTimeOffset ValidAtUtc, DateTimeOffset DecisionAtUtc, DateTimeOffset TransactionAtUtc)`).
2. **Modify** `src/Encina.Marten/Temporal/BiTemporalValidator.cs` (new `ReadDecisionAt(object @event)` returning `marten.temporal_decision_time_missing` or `marten.temporal_decision_time_invalid`), `src/Encina.Marten/MartenErrorCodes.cs` (the two codes of row C3), `src/Encina.DomainModeling/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Marten.json` and `Encina.DomainModeling.json` (through `mechanical-fixer`).
3. Tests: new `tests/Encina.GuardTests/Marten/Temporal/TriTemporalTimelineGuardTests.cs` (null rows; valid construction; an empty list is valid), edit `tests/Encina.UnitTests/Marten/Temporal/BiTemporalValidatorTests.cs` (default decision time, missing interface, valid event).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #332, plan docs/plans/tri-temporal-modeling-implementation-plan-332.md, phase 1. #328 pull requests B1 and B2 are merged (IBiTemporalEvent, BiTemporalValidator, BiTemporalFold exist).

TASK:
1. Create ITriTemporalEvent (DomainModeling), ITriTemporalRepository and TriTemporalTimeline.
2. Extend BiTemporalValidator and MartenErrorCodes; PublicAPI line and manifests through mechanical-fixer.
3. Guard and unit tests.

KEY RULES:
- Every repository method returns Task<Either<EncinaError, T>>; only DateTimeOffset, names end in AtUtc.
- Error codes carry the ErrorCategory of plan row C3 (ADR-062); never FailedPrecondition.
- The timeline never carries the event payload.
- XML docs with examples on every public member; zero warnings.

REFERENCE FILES:
- src/Encina.Marten/Temporal/ (from #314 and #328), src/Encina.DomainModeling/IBiTemporalEvent.cs (from #328)
- docs/plans/bi-temporal-modeling-implementation-plan-328.md
```

</details>

### Phase 2: Marten Repository and Registration (pull request C2)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.Marten/Temporal/MartenTriTemporalRepository.cs` (`public sealed class MartenTriTemporalRepository<TAggregate> : ITriTemporalRepository<TAggregate> where TAggregate : class, IAggregate, new()`; constructor `(IQuerySession session, IRequestContext requestContext, IOptions<EncinaMartenOptions> options, ILogger<MartenTriTemporalRepository<TAggregate>> logger, IServiceProvider? services = null)` (the optional provider only resolves `MultiTenancyMarker`, as in #314's `MartenTemporalRepository`); `LoadTriTemporalAsync` applies the tenant gate first, restricts to `Timestamp <= transactionAtUtc` (`FetchStreamAsync(id, timestamp: ...)`), then through `TriTemporalFold` keeps the events whose valid and decision times are at most the requested instants and folds them in version order (Design Choice 4 A), `marten.aggregate_not_found` when none qualifies; `GetTimelineAsync` builds rows from the stream's `EventWithMetadata`) and `src/Encina.Marten/Temporal/TriTemporalFold.cs` (`internal static`: the filter-and-fold, built on `BiTemporalFold`).
2. **Modify** `src/Encina.Marten/ServiceCollectionExtensions.cs` (`AddTriTemporalRepository<TAggregate>()` with `TryAddScoped`), `.github/coverage-manifest/Encina.Marten.json` (through `mechanical-fixer`).
3. Tests: new `tests/Encina.UnitTests/Marten/Temporal/MartenTriTemporalRepositoryTests.cs` (substituted `IQuerySession`: empty stream, `default` instants `Validation`, an event without the interface `Internal`, store exception `marten.temporal_query_failed`, gate branches), new `tests/Encina.UnitTests/Marten/Temporal/TriTemporalFoldTests.cs`, new `tests/Encina.GuardTests/Marten/Temporal/MartenTriTemporalRepositoryGuardTests.cs` (null constructor arguments, `default(Guid)`), new `tests/Encina.ContractTests/Marten/Core/ITriTemporalRepositoryContractTests.cs` (shape assertions on the real repository over a substituted session), new `tests/Encina.PropertyTests/Marten/Temporal/TriTemporalFoldPropertyTests.cs` (FsCheck: restricting any one instant only removes events; all three instants at infinity equal the current state), new `tests/Encina.IntegrationTests/Marten/Temporal/MartenTriTemporalRepositoryIntegrationTests.cs` (shared `[Collection(MartenCollection.Name)]`: the issue's claims example `ClaimApproved`, `AmountRevised`, `ClaimPaidOut`, each dimension restricted in turn, two tenants), edit the Marten DI test (`ValidateOnBuild` and `ValidateScopes` for `AddTriTemporalRepository`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT:
Issue #332 plan docs/plans/tri-temporal-modeling-implementation-plan-332.md, phase 2. C1 merged.

TASK:
1. MartenTriTemporalRepository, TriTemporalFold and AddTriTemporalRepository.
2. Unit, guard, contract, property and integration tests on Marten PostgreSQL (shared MartenFixture collection), DI test.

KEY RULES:
- Read through IQuerySession; never SaveChangesAsync; never call a read atomic or transactional.
- Reuse TemporalTenantGate and TemporalOptions of #314; never invent the tenant "default"; a foreign or unlabelled stream is NotFound.
- Fold in version order, filtered by the three instants (Design Choice 4 A); transaction time is EventWithMetadata.Timestamp.
- An event that is not ITriTemporalEvent is marten.temporal_decision_time_missing (Internal).

REFERENCE FILES:
- src/Encina.Marten/Temporal/MartenBiTemporalRepository.cs (from #328), src/Encina.Marten/MartenAggregateRepository.cs
- tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs
```

</details>

### Phase 3: Decision-Time Write Check (pull request C3)

<details>
<summary>Tasks</summary>

1. **Modify** `src/Encina.Marten/Temporal/BiTemporalWriteGuard.cs` (for an event that implements `ITriTemporalEvent`, `BiTemporalValidator.ReadDecisionAt` is checked before delegating; under Design Choice 1 B the bound is checked with a `TimeProvider`), `src/Encina.Marten/ServiceCollectionExtensions.cs` (C3 extracts the descriptor-replacement code of #328's `AddBiTemporalRepository<T>()` (B3: it removes the closed `IAggregateRepository<T>` descriptor and registers a factory that builds the inner repository through `ActivatorUtilities`) into one internal helper, so this PR edits #328's B3 code; `AddTriTemporalRepository<T>()` calls the helper, which skips the replacement when the guard descriptor is already present, so a stream registered for both is decorated once and #328's startup check of the guard still applies), `.github/coverage-manifest/Encina.Marten.json` (through `mechanical-fixer`).
2. Tests: new `tests/Encina.UnitTests/Marten/Temporal/TriTemporalWriteGuardTests.cs` (default decision time never reaches the inner repository; valid events and bi-temporal-only events pass; a `Left` of the inner repository is returned unchanged), edit the DI test (built with `ValidateOnBuild` and `ValidateScopes`; registering both extensions decorates once in both orders, Tri then Bi and Bi then Tri, after `AddAggregateRepository` and after `AddSnapshotableAggregate`; `AddSnapshotableAggregate` after the guard fails #328's startup check), edit `MartenTriTemporalRepositoryIntegrationTests.cs` (a save with a default decision time returns `Validation` and the stream is unchanged).

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT:
Issue #332 plan docs/plans/tri-temporal-modeling-implementation-plan-332.md, phase 3. C1 and C2 merged; #328 B3 (BiTemporalWriteGuard) merged.

TASK:
1. Extend BiTemporalWriteGuard with the decision-time check and make the registration install the guard once.
2. Unit and DI tests, one integration method.

KEY RULES:
- Left (Validation) before anything is appended; a Left of the inner repository is returned unchanged; never call the guard atomic with the append.
- Never double-decorate; never inject a scoped service into a singleton.

REFERENCE FILES:
- src/Encina.Marten/Temporal/BiTemporalWriteGuard.cs (from #328), src/Encina.Marten/ServiceCollectionExtensions.cs
```

</details>

### Phase 4: Observability inside #314's Instruments (pull request C4)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.Marten/Temporal/TriTemporalLog.cs` (`[LoggerMessage]`, `internal static partial class`, ids 12462-12466 inside `MartenTemporal`: 12462 tri-temporal load completed (Debug: events folded, events excluded), 12463 tri-timeline built (Debug: rows), 12464 write guard rejected a decision time (Warning: error code, event type name), 12465 non-tri-temporal event in a tri-temporal stream (Warning: event type name), 12466 tri-temporal query failed (Error: error code, `ex.ForLogging()`)).
2. **Modify** `src/Encina.Marten/Temporal/Diagnostics/TemporalDiagnostics.cs` (the operation values of row C5, no new instrument), `MartenTriTemporalRepository.cs` and `BiTemporalWriteGuard.cs` (record spans, counter, logs), `.github/coverage-manifest/Encina.Marten.json` (through `mechanical-fixer`). `EventIdRanges.cs`, the registry, the allocation map and the OpenTelemetry registration are not edited.
3. Tests: new `tests/Encina.UnitTests/Marten/Temporal/TriTemporalDiagnosticsTests.cs` (a listener sees the operation values; no tag carries an id or an instant); run `EventIdRegistryAgreementTests` and `EncinaEventIdAllocationTests`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
Issue #332 plan docs/plans/tri-temporal-modeling-implementation-plan-332.md, phase 4. C1-C3 merged; #314 T4 and #328 B4 merged (ids 12450-12461 used inside MartenTemporal 12450-12499).

TASK:
1. TriTemporalLog with ids 12462-12466 and the new operation values on the existing instruments.
2. Wire spans, counter, histogram and logs into the repository and the guard.

KEY RULES:
- Ids are packed 12462-12466 without gaps inside the existing range; if #328 B4 did not land, stop and report so the ids are renumbered.
- ADR-054: no new instrument, no _total, no ids or instants in tags.
- Never log EncinaError.Message or an event payload; exceptions go through ForLogging().

REFERENCE FILES:
- src/Encina.Marten/Temporal/BiTemporalLog.cs (from #328), src/Encina/Diagnostics/EventIdRanges.cs
```

</details>

### Phase 5: Documentation and Finalization (pull request C5)

<details>
<summary>Tasks</summary>

1. Through `docs-writer`: `docs/features/tri-temporal-modeling.md` (the "when to use" table up front, the claims example rewritten against `Either`, the three instants and who supplies each, the fold rule, the write guard, the insurance and legal examples), a section in `src/Encina.Marten/README.md`, `docs/INVENTORY.md`, `ROADMAP.md` line for #332. An ADR is written only if the maintainer answers Design Choice 3 with option B or Design Choice 1 with option B (the issue's own condition); the recommended answers need none.
2. `changelog.d/332-tri-temporal-modeling.added.md` through `mechanical-fixer`.
3. Build with zero warnings; every coverage flag reaches the targets below; the PR reports the measured per-file coverage.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
Issue #332 plan docs/plans/tri-temporal-modeling-implementation-plan-332.md, phase 5. All code merged.

TASK:
1. Ask docs-writer for the guide, README section, INVENTORY and ROADMAP lines; the fragment through mechanical-fixer.
2. Report measured per-file coverage against the plan.

KEY RULES:
- Documentation never types coverage figures by hand (covref markers); public text never names a private client application.
- The guide states that most systems do not need tri-temporal, that transaction time is the database clock, and that the feature is Marten-only (ADR-027).

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md, docs/features/
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| Temporal database (Wikipedia, named in the issue); Fowler, Time Narrative | Valid, transaction and decision (knowledge) time | Contract of the query |
| `AGENTS.md` sections 3 and 4 | ROP, fail-closed gates, `AtUtc` naming | Rows C1 to C4 |
| ADR-027, ADR-036, ADR-054, ADR-062 | Marten only; read audit; telemetry; error categories | Scope, rows C3 and C5 |
| SPEC-002 DEC-006 | Gates fail closed | Row C4 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IBiTemporalEvent`, `BiTemporalFold`, `BiTemporalValidator`, `BiTemporalWriteGuard<T>`, `BiTemporalLog` | `src/Encina.Marten/Temporal/`, `src/Encina.DomainModeling/` (planned by #328) | Base interface, shared logic, write path |
| `TemporalTenantGate`, `TemporalOptions`, `TemporalDiagnostics`, `TemporalLog`, range `MartenTemporal` | `src/Encina.Marten/Temporal/` (planned by #314) | Tenant gate, instruments, EventId range |
| `EventWithMetadata`, `EventQueryResult` | `src/Encina.Marten/IEventMetadataQuery.cs` | Transaction time and timeline rows |
| `MartenAggregateRepository<T>.Replay` | `src/Encina.Marten/MartenAggregateRepository.cs` | Fold pattern |
| `MultiTenancyMarker`, `IRequestContext` | `src/Encina/Abstractions/` | Multi-tenant detection, tenant id |
| `MartenFixture` and `[Collection(MartenCollection.Name)]` | `tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs` | Real Marten on PostgreSQL |
| `EncinaEventIdAllocationTests`, `EventIdRegistryAgreementTests` | `tests/Encina.UnitTests/Testing/Architecture/` | Allocation map and registry (already map `Encina.Marten` to `MartenTemporal` after #314 T4) |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Marten` (existing field `MartenTemporal` of #314) | ids `12462-12466` inside `12450-12499` | No new range (ADR-021 lets a package allocate inside its own registered range). #314 uses 12450-12455 and #328 uses 12456-12461; this plan takes the next five, packed without gaps: 12462 tri-temporal load, 12463 tri-timeline, 12464 write guard rejected, 12465 non-tri-temporal event, 12466 query failed. Free after this plan: 12467-12499 |

### Estimated File Count

| PR | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|-------------|-----------|--------------|----------|-------|-------|--------------|
| C1 | 3 (`ITriTemporalEvent`, `ITriTemporalRepository`, `TriTemporalTimeline`) | 2 (`BiTemporalValidator.cs`, `MartenErrorCodes.cs`) | 1 | 1 (`BiTemporalValidatorTests.cs`) | 2 (`Encina.Marten.json`, `Encina.DomainModeling.json`) | 1 (`PublicAPI.Unshipped.txt` of `Encina.DomainModeling`) | 10 | ~450 |
| C2 | 2 (`MartenTriTemporalRepository`, `TriTemporalFold`) | 1 (`ServiceCollectionExtensions.cs`) | 6 (unit x2, guard, contract, property, integration) | 1 (Marten DI test) | 1 | 0 | 11 | ~1,300 |
| C3 | 0 | 2 (`BiTemporalWriteGuard.cs`, `ServiceCollectionExtensions.cs`) | 1 | 2 (DI test, `MartenTriTemporalRepositoryIntegrationTests.cs`) | 1 | 0 | 6 | ~400 |
| C4 | 1 (`TriTemporalLog`) | 3 (`TemporalDiagnostics.cs`, repository, guard) | 1 | 0 | 1 | 0 | 6 | ~400 |
| C5 | 0 | 0 | 0 | 0 | 0 | 5 (guide, README, INVENTORY, ROADMAP, fragment) | 5 | ~400 |
| **Total** | **6** | **8** | **9** | **4** | **5** | **6** | **38** | **~2,950** |

Column check: 6 + 8 + 9 + 4 + 5 + 6 = 38 = 10 + 11 + 6 + 6 + 5. No existing interface changes: `IAggregateRepository`, `IEventMetadataQuery`, `ITemporalRepository` and `IBiTemporalRepository` are untouched; `ITriTemporalRepository` has one implementer (this plan) and no fake. `new MartenTriTemporalRepository<` sites exist only in the plan's own tests. Under Design Choice 3 B pull request C1 gains the package skeleton and exceeds 15 files, so it is split in two. The orchestrator recounts with a grep on the branch when it writes each brief.

Per-file coverage targets (percent of coverable lines; the existing-file baseline is read from `.github/coverage-manifest/*.json` on `origin/main` `e6d03e23d` and a target is never lowered; new rows are added in the pull request that creates the file, which reports the measured per-file coverage against these; guard tests reach constructor and argument checks only, so guard targets are 15 to 30, chosen for that reason and not measured):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Temporal/ITriTemporalRepository.cs` | 0 | 0 | 0 | 0 | 0 | Interface with no executable code; behavior is covered through the implementation |
| `DomainModeling/ITriTemporalEvent.cs` | 0 | 0 | 0 | 0 | 0 | Interface with no executable code |
| `Temporal/TriTemporalTimeline.cs` | 80 | 30 | 0 | 0 | 0 | One class with a single null-checking constructor plus a positional record with no executable code, so guard tests reach only that constructor (30, in the 15-to-30 range this table uses); row construction by unit |
| `Temporal/TriTemporalFold.cs` | 95 | 0 | 0 | 85 | 0 | Pure filter-and-fold: branches by unit, invariants by property |
| `Temporal/MartenTriTemporalRepository.cs` | 35 | 20 | 40 | 0 | 85 | Unit: substituted-session error paths and gate branches; integration: behavior needs a real stream; guard: constructor and argument checks only; contract: shape assertions over a substituted session |
| `Temporal/BiTemporalValidator.cs` (from #328) | 95 | 0 | 0 | 0 | 0 | Target set by #328; this plan adds only the decision-time branch, covered by the extended unit test |
| `Temporal/BiTemporalWriteGuard.cs` (from #328) | 95 | 25 | 0 | 0 | 40 | Target set by #328; the new branch is covered by the unit and integration methods added here |
| `Temporal/TriTemporalLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated `[LoggerMessage]` partial class; bodies are exercised through the integration tests' logger |
| `Temporal/Diagnostics/TemporalDiagnostics.cs` (from #314) | 80 | 0 | 0 | 0 | 0 | Instruments reached by the listener test; internal static, no validated parameter |
| `ServiceCollectionExtensions.cs` (existing, `Encina.Marten.json`) | 95 | 65 | 0 | 0 | 0 | Unchanged from the manifest (unit 95, guard 65); the DI tests of C2 and C3 cover the new registrations |
| `MartenErrorCodes.cs` (existing) | default | default | 0 | 0 | 0 | Manifest has no per-file target (constants); not set by this plan |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #332 - tri-temporal modeling for event-sourced aggregates in Encina.Marten - in five small pull requests
(C1 to C5), in order, after #328's pull requests B1 to B4 have merged. Plan: docs/plans/tri-temporal-modeling-implementation-plan-332.md.

PROJECT CONTEXT:
- Encina .NET 10 / C# 14, pre-1.0, no [Obsolete], no compatibility layers. Edit with Edit/Write only; PublicAPI lines, manifests and
  changelog through mechanical-fixer; the guide and README through docs-writer.
- Encina.Marten has no PublicAPI.Unshipped.txt; Encina.DomainModeling has one. Marten 9.38.0 on PostgreSQL (ADR-027, Marten only).
- Do not build a generic N-temporal engine, a TriTemporalAggregate base class or a decision-time projection.

IMPLEMENTATION OVERVIEW:
1. C1: ITriTemporalEvent, ITriTemporalRepository, TriTemporalTimeline, validator extension, error codes.
2. C2: MartenTriTemporalRepository, TriTemporalFold, AddTriTemporalRepository; contract, property and integration tests.
3. C3: decision-time check in BiTemporalWriteGuard; C4: TriTemporalLog ids 12462-12466 and the operation values on #314's instruments.
4. C5: documentation and the changelog fragment.

KEY PATTERNS:
- ROP: every method returns Task<Either<EncinaError, T>>; errors are never swallowed; EncinaError.Message never reaches a log or tag.
- Fail closed: the tenant gate of #314 is reused; an event without decision time is an Internal Left, never defaulted.
- ADR-062 categories per plan row C3; never FailedPrecondition. ADR-054: no _total, no ids or instants in tags.
- Reads use IQuerySession; never call anything atomic or transactional.
- Guard tests for every public constructor and method parameter; a nullable parameter that accepts null gets a valid-result test.

REFERENCE FILES:
- src/Encina.Marten/Temporal/ (from #314 and #328), src/Encina.Marten/MartenAggregateRepository.cs, src/Encina.Marten/IEventMetadataQuery.cs
- src/Encina.Marten/ServiceCollectionExtensions.cs, src/Encina.DomainModeling/
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ⏭️ | Cached temporal projections follow the aggregate cache plan (#697, open); no separate issue because #697 is the named owner |
| 2 | OpenTelemetry | ✅ Phase 4 | Operation values on #314's span, counter and histogram (row C5); never ids or instants |
| 3 | Structured Logging | ✅ Phase 4 | `TriTemporalLog` ids 12462-12466 inside `MartenTemporal`; error code and exception type only |
| 4 | Health Checks | ❌ N/A | Uses the existing `MartenHealthCheck`; no new dependency |
| 5 | Validation | ✅ Phases 1 and 3 | Decision, valid and transaction instants required and not `default` at write (guard) and read (validator); the ordering rule is Design Choice 1 |
| 6 | Resilience | ❌ N/A | In-process reads on the existing Marten session; Marten and Npgsql own connection retry |
| 7 | Distributed Locks | ❌ N/A | Read-only queries; the event store handles append concurrency |
| 8 | Transactions | ❌ N/A | Reads open no unit of work; the write guard adds no transaction and delegates to the normal save |
| 9 | Idempotency | ❌ N/A | Append-only store; reads are idempotent by nature |
| 10 | Multi-Tenancy | ✅ Phase 2 | The fail-closed `TemporalTenantGate` of #314 is reused (row C4); isolation by construction arrives with #326 (open, plan merged) |
| 11 | Module Isolation | ❌ N/A | Streams and events carry no module identifier in `Encina.Marten` today; the real type is `IModuleExecutionContext`, the issue's `IModuleContext` does not exist |
| 12 | Audit Trail | ✅ Phase 2 | The decision timeline is the audit view of the events themselves (the core use case); read-audit of regulated reads (`IReadAuditStore`, ADR-036) is the opt-in decorator of the [DEBT] issue file proposed by the #314 plan, which covers this repository too, so no second issue is written here |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| #328 pull requests B1 and B2 (`IBiTemporalEvent`, `BiTemporalFold`, `BiTemporalValidator`, the repository), B3 (`BiTemporalWriteGuard`), B4 (`BiTemporalLog`) | Plan written, code not started | C1 and C2 need B1 and B2, C3 needs B3, C4 needs B4 (B4 and C4 are serial: C4 stops and reports if B4 did not land, and renumbers its ids if the shared range was used meanwhile); #328 is open with `needs-decision` and its answers shape this plan (this plan's Design Choices 4 and 6, and Design Choice 5 through #328's Design Choices 1, 3, 4 and 5); #314's Design Choices 3 and 7 decide row C4 |
| #314 pull requests T1, T2 and T4 | Plan merged, code not started | Namespace, tenant gate, instruments and the `MartenTemporal` range; the issue is open with `needs-decision` |
| Marten integration fixture | Merged | `MartenFixture` |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| Per-tenant Marten sessions | #326 | The header gate stays as defence in depth |
| Tenant tag helper | #2676 | C4 adds the tenant tag when it has merged |
| Multi-stream temporal projections | #324, #535 | Owners of any decision-time projection |
| Aggregate cache | #697 | Caching of temporal results |

---

## Next Steps

1. Link this plan from #332 and ask the maintainer to answer Design Choices 1 to 4 and 6 when work starts (the issue's D1 to D3 are Design Choices 1 to 3; Design Choices 4 and 6 are this plan's own and follow the #328 answers). Design Choice 5 and row C4 are settled only as principles and follow the answers to #328's Design Choice 1 (marker interface or header), 3, 4 and 5 and #314's Design Choices 3 and 7; those answers are asked on their own plans, not here.
2. Implement C1 to C4 in order after #328 B1 to B4 and #314 T1, T2 and T4; C5 last. This issue cannot start before #328.
3. Maintainer action: amend the acceptance criteria of #332 that name the generic `TriTemporalTimeline<TAggregate>` and an EventStoreDB path to the outcome of this plan (this plan never comments on an issue); ADR-027 excludes `Encina.EventStoreDB` from new features.
