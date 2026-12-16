# Implementation Plan: EventQL-Style Preconditions for Fine-Grained Consistency (`Encina.Marten`)

> **Issue**: [#331](https://github.com/dlrivada/Encina/issues/331)
> **Type**: Feature
> **Related**: #326 (Marten multi-tenancy), #697 (aggregate cache), #320 (decider pattern), #314 (temporal queries; shares `EventWithMetadata`), #2379 (dead `UseOptimisticConcurrency` option), #3420 (FailedPrecondition decision), ADR-027, ADR-052, ADR-054, ADR-062
> **Complexity**: Medium (5 phases, 5 pull requests, one provider)
> **Estimated Scope**: ~1,000 lines of production code + ~3,000 lines of tests, documentation and manifests, in five pull requests of at most 15 files and 1,500 lines (recommended answers to the Dilemmas assumed)

---

## Summary

### What exists today (read on 2026-12-01, `origin/main` `e6d03e23d`)

- `IAggregateRepository<TAggregate>` (`src/Encina.Marten/IAggregateRepository.cs`) has `LoadAsync(id)`, `LoadAsync(id, version)`, `SaveAsync(aggregate, ct)` and `CreateAsync(aggregate, ct)`, all `Task<Either<EncinaError, ...>>`; there is no precondition overload. It has two implementers in `src/` (`MartenAggregateRepository` and `SnapshotAwareAggregateRepository`) and no hand-written fake in `tests/`; 64 test files substitute it with NSubstitute, so an added member does not break them. `MartenAggregateRepository.SaveAsync` appends with `_session.Events.Append(aggregate.Id, aggregate.Version, events)` (Marten's expected version is the version the stream must have after the append) and commits with `SaveChangesOrEjectAsync`; a stale append fails with a concurrency exception that the repository turns into `marten.concurrency_conflict`.
- Marten 9.38.0 is pinned (`Directory.Packages.props`). Its documentation file (`Marten.xml`, local NuGet cache) shows `FetchStreamStateAsync` (stream version and last timestamp without loading events), `AppendOptimistic` and `AppendExclusive`, and `FetchForWriting`; the event timestamp is the database server clock under the default `QuickWithServerTimestamps`.
- `EncinaMartenOptions.UseOptimisticConcurrency` (default `true`) is read nowhere (open issue #2379): `SaveAsync` always passes the expected version. This plan relies on that behavior, not on the option, and follows #2379's outcome.
- `IAppendPrecondition`, `Preconditions` and `EncinaErrors.PreconditionFailed` do not exist. `ErrorCategory.FailedPrecondition` exists; ADR-062 rule R2 on `main` still reads "Do not use `FailedPrecondition` before #3420", and the maintainer decided on #3420 (D4, comment of 2026-11) that a missing prerequisite is `FailedPrecondition` with final HTTP status 409. `IEvent` in the issue's sketch is not an Encina type; the existing vocabulary is `IDomainEvent` and `EventWithMetadata` (`src/Encina.Marten/IEventMetadataQuery.cs`, with `Version`, `Timestamp`, `EventTypeName`, `Data`, `Headers`).
- `Encina.EventStoreDB` is not in `src/` and is excluded from new features by ADR-027. No plan for #331 exists on `main`. `ITenantContext` and `IModuleContext` do not exist: the tenant comes from `IRequestContext.TenantId` and `MultiTenancyMarker`, modules from `IModuleExecutionContext`.

### What this plan delivers

- **`IAppendPrecondition`** in `Encina.Marten.Preconditions` with `EvaluateAsync(PreconditionContext, ct)` returning `Task<Either<EncinaError, bool>>` and `FailureError` (category `FailedPrecondition`). The evaluation context (`PreconditionContext`: stream id, existence, version, last-modified instant, the clock, and a memoized `LoadEventsAsync`) replaces the sketch's `existingEvents` list so metadata preconditions never load the stream and the preconditions of one save share a single load (the issue's Performance section).
- **Built-in preconditions** through the static `Preconditions`: `StreamExists`, `StreamNotExists`, `ExpectedVersion(n)`, `NoEventOfType<T>`, `Query(Func<IReadOnlyList<object>, bool>)`, `ModifiedWithin(TimeSpan)`, `All(...)`, `Any(...)`.
- **A precondition overload of `SaveAsync`** on `IAggregateRepository<TAggregate>` (Design Choice 4) implemented by both repositories, and the fluent form as an extension method, `repository.BeginSave(aggregate).WithPrecondition(...).ExecuteAsync(ct)`.
- **Serialization of evaluate and append by the stream's expected version** (Design Choice 1, recommended A): the evaluation reads the stream version, a version other than the aggregate's own is `marten.concurrency_conflict` with nothing appended, and a concurrent append between evaluation and commit fails the commit the same way, so two concurrent saves cannot both pass the same precondition on the same stream state.
- **Not delivered**: cross-stream or tag-based preconditions (Design Choice 2), a translated server-side query language (Design Choice 3), caching of evaluations (#697), an EventStoreDB path (ADR-027).
- Affected packages: `Encina.Marten` (code and `.github/coverage-manifest/Encina.Marten.json`); `Encina` core only for the EventId range (`EventIdRanges.cs`, `PublicAPI.Unshipped.txt`, `Encina.json`); `Encina.OpenTelemetry` for one `AddSource` and one `AddMeter` line if #314 has not added them. `Encina.DomainModeling` is not used: the abstractions use `EventWithMetadata`, a Marten-package type. Provider category: event sourcing (Marten, ADR-027); the 10-database rule does not apply.

---

## Design Choices

<details>
<summary><strong>1. How evaluate-then-append stays safe under concurrency (Dilemma D1 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Evaluate inside the same Marten session and append with the expected version already used today; a stream version different from the aggregate's own, or an append by anyone between evaluation and commit, fails the save with `marten.concurrency_conflict`** | No extra infrastructure; uses the existing optimistic concurrency; the caller retries | Spurious conflicts under contention (any append invalidates, not only a relevant one); serializes one stream only |
| **B) A per-stream lock (`IDistributedLockProvider`, ADR-052 outcomes) around evaluate and append** | Serializes writers; no spurious conflicts | Lock dependency and lock-ordering risk, contention latency, a lock failure mode on every save; `Encina.Marten` takes a new project reference |
| **C) A SERIALIZABLE transaction for the save** | The database guarantees it | Marten and PostgreSQL serialization failures need retries; broader locking; needed only if cross-stream preconditions (Design Choice 2 B) are added |

### Chosen Option: **A - Expected version in the same session** (recommended, pending the maintainer)

### Rationale

- A wins for low-contention aggregates (the normal case of aggregate-local invariants); B wins for hot aggregates with expensive evaluations; C wins when cross-stream preconditions exist. A never states more than it provides: it is serialization by the stream version, not an "atomic check and append" claim about the database, and the orchestrator never calls `SaveChangesAsync` (each repository commits its own session). Under B, `PreconditionEvaluator` takes the lock provider and `Encina.Marten.csproj` gains a project reference, which adds a pull request.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. What a precondition can read (Dilemma D2 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The target stream only (the sketch)** | Simple; consistent with one stream's expected version | Cannot express rules across aggregates ("no other order uses this coupon") |
| **B) Cross-stream or tag-based queries (dynamic consistency boundaries)** | Expresses rules that span aggregates without a saga | Needs tag or event-type indexing, stronger isolation (Design Choice 1 C) and a much larger surface; its own issue |

### Chosen Option: **A - Target stream only** (recommended, pending the maintainer)

### Rationale

- A wins for aggregate-local invariants, the scope of every example in the issue; B wins for domains with cross-aggregate invariants and would be a separate feature with its own plan. Choosing A closes nothing: `PreconditionContext` is an extensible record, so a later feature can add a scope.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Form of the custom query precondition (Dilemma D3 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An in-process delegate over the loaded events** | Any C# logic; no translation limits | Loads the stream; cannot be pushed to the database; not serializable |
| **B) A restricted expression (type, field comparison, count, sum) translated to a Marten query** | Server-side, no full load | A limited language and translation code to maintain |

### Chosen Option: **A - In-process delegate** (recommended, pending the maintainer)

### Rationale

- A wins for small streams and custom rules; B wins for long streams. A delegate that throws is caught at the evaluator boundary and denies the save (`marten.precondition_evaluation_failed`, `Internal`): a failed evaluation is never "true". The metadata preconditions (`StreamExists`, `ExpectedVersion`, `ModifiedWithin`) already avoid the load, which covers the long-stream case the issue worries about; the benchmark justified by `.md` in the issue's matrix is implemented only if B is chosen.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Where the precondition overload lives (plan-own Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A new overload `SaveAsync(aggregate, IAppendPrecondition, ct)` on `IAggregateRepository<T>` (the issue's usage)** | One type to inject; the issue's sample compiles as written | Every implementer must add it: the two repositories now, and the planned decorators (the aggregate cache of #697, the bi-temporal write guard of #328) when they merge |
| **B) A separate opt-in interface `IPreconditionAggregateRepository<T>` implemented by the two repositories** | Decorators and fakes are untouched; strict opt-in | Two repository types to inject; a decorator that wraps only the first interface hides the second |

### Chosen Option: **A - Overload on `IAggregateRepository<T>`** (recommended, pending the maintainer)

### Rationale

- A wins on discoverability and the issue's examples; B wins when many decorators exist and most never need preconditions. The added member lands with both implementers in the same pull request (P3), so the build never breaks; a decorator that merges later (the planned #697 and #328 pull requests) adds its pass-through, and a cache decorator must bypass the cached aggregate for a save with a precondition, because a cached version must never feed the expected version (#697 plan, "cached state goes stale across instances"). The fluent `BeginSave` is an extension method, so it adds nothing to the interface under either option.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Failure semantics, categories and the failure error</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A false precondition is `Left(FailureError)`; the built-ins map to the categories below; `All` and `Any` report the first failing precondition's error; a `Left` or exception from evaluation denies the save** | Fails closed; categories follow ADR-062 | Each built-in carries its own code and category |
| **B) One generic `marten.precondition_failed` for every false precondition** | Smallest | Loses the distinction between "stream missing" (`NotFound`), "already exists" (`AlreadyExists`) and "version mismatch" (`Conflict`) that ADR-062 R1 and R2 require |

### Chosen Option: **A - Per-precondition errors**

### Rationale

- A follows ADR-062: `StreamExists` false is `marten.aggregate_not_found` (`NotFound`, the id is supplied by the caller, R1); `StreamNotExists` false is `marten.stream_already_exists` (`AlreadyExists`, R2); `ExpectedVersion` false is `marten.concurrency_conflict` (`Conflict`, R2, a version mismatch); `NoEventOfType` false is `marten.precondition_event_present`, `Query` false is `marten.precondition_query_false` and `ModifiedWithin` false is `marten.precondition_not_modified_within`, all `FailedPrecondition` (HTTP 409 by the #3420 D4 decision, so the prerequisite-missing meaning is kept); evaluation failure is `marten.precondition_evaluation_failed` (`Internal`, R4). A custom precondition supplies its own `FailureError`.

**Class:** Settled
**Settled by:** ADR-062 rules R1, R2, R4 and the #3420 D4 decision; `AGENTS.md` section 3 (Railway Oriented Programming; gates fail closed and errors are not swallowed)

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | Opt-in: the existing `SaveAsync(aggregate, ct)` keeps its behavior; preconditions are explicit per call and nothing is registered globally | Settled | `AGENTS.md` section 1 (pay-for-what-you-use) |
| C2 | Time comes from `TimeProvider` through the evaluation context (the repository's injected clock: the existing `timeProvider` parameter of `SnapshotAwareAggregateRepository`, and a new optional trailing `TimeProvider?` parameter of `MartenAggregateRepository` defaulting to `TimeProvider.System`, so no existing caller is edited); `ModifiedWithin` compares the stream's last event timestamp (the database clock) with that clock, and the guide documents the skew | Settled | `AGENTS.md` section 3 (time) |
| C3 | Evaluation reads the store, never a cache: a cached aggregate version never feeds an expected version | Settled | #697 plan ("a cached state goes stale across instances"); `AGENTS.md` section 3 |
| C4 | `All` short-circuits on the first false or `Left`; `Any` short-circuits on the first true and, with no true, reports the first false precondition's error; a `Left` inside `Any` before a true result is returned, not skipped; an empty `All` is true and an empty `Any` is false | Settled | `AGENTS.md` section 3 (errors are never swallowed, a `Left` fails the operation); the empty cases are the boolean identities |
| C5 | Logs and tags carry the precondition type name and outcome only; never the aggregate or stream id, event payloads or `EncinaError.Message` | Settled | `AGENTS.md` section 3 (`EncinaError.Message` rule); ADR-054 |
| C6 | Telemetry: `ActivitySource` and `Meter` named `Encina.Marten`; span `encina.marten.precondition.evaluate` with tags `encina.marten.precondition.type` and `encina.marten.precondition.outcome` (`true`, `false`, `error`); counter `encina.marten.precondition.evaluations` (no `_total`); histogram `encina.marten.precondition.duration` in seconds; the tenant tag only when multi-tenancy is on and through the #2676 helper once merged | Settled | ADR-054 (decision 4, D4) |
| C7 | Tenant isolation: preconditions run on the repository's own session and read only the stream that the save writes, so they add no access beyond the save itself and inherit whatever tenant isolation the session has (none today, as for `LoadAsync`; per-tenant sessions arrive with #326); the evaluator has no gate of its own and never invents the tenant `default` | Trivial | The save already reads and writes that stream by `Guid`; #326 plan (tenant-bound sessions) |
| C8 | Naming: `IAppendPrecondition`, `Preconditions`, `PreconditionContext`; no `Store` suffix problem | Trivial | `AGENTS.md` section 4 |
| C9 | Rejected: validation as a separate step before `SaveAsync` (not serialized with the append) and guards only inside aggregate methods (kept for rules that need no store state) | Settled | The issue's alternatives 1 and 2; `AGENTS.md` section 3 |
| C10 | `EncinaMartenOptions.ThrowOnConcurrencyConflict` is honored by the precondition overload exactly as by the plain `SaveAsync` (`MartenAggregateRepository.cs` line 226, `SnapshotAwareAggregateRepository.cs` line 196): a stale stream version found by the evaluator or a concurrent append is a `Left` `marten.concurrency_conflict`, and with the option on it is rethrown as the plain save does, so the same stale stream gives the same outcome through either overload; a test per implementer covers option on and off | Settled | The existing contract of the option on both repositories; `AGENTS.md` section 3 (one behavior per failure, not two) |
| C11 | An empty save (no `UncommittedEvents`): the plain `SaveAsync` returns `Right` without appending (`MartenAggregateRepository.cs` line 181); the precondition overload still evaluates the precondition and denies the save with its `FailureError` when it is false, and returns `Right` without appending when it is true, so a gate never reports success without being evaluated | Settled | `AGENTS.md` section 3 (gates fail closed; errors are never swallowed) |
| C12 | Two checks of a version, one code: the evaluator's implicit check (stream version against `aggregate.Version - events.Count`) runs first and `ExpectedVersion(n)` runs in precondition order; both return `marten.concurrency_conflict` (`Conflict`), the first failing one is reported and nothing is appended. The implicit check assumes the stream version equals the aggregate version; archival or compaction (#327) can change what `FetchStreamStateAsync` reports, so this plan depends on #327's Design Choices 6 and 10 (what a compacted or restored stream reports as its version): P2's integration test adds a compacted-stream case when #327's compaction has merged, and until then the assumption is documented in the guide | Trivial | Deterministic evaluation order; the sibling dependency is stated, not decided here |

---

## Implementation Phases

### Delivery order and size

Five pull requests; each builds and passes alone with its own tests. Counts include every edited file (manifest, error codes, interface, implementers, existing test files, registry, allocation test, PublicAPI of `Encina`, fragment). Implementer and caller counts are greps on `origin/main` `e6d03e23d`.

| PR | Phase | Content | Files | Lines (est.) |
|----|-------|---------|-------|--------------|
| P1 | 1 | Abstractions, context, metadata preconditions, error codes | 10 | ~700 |
| P2 | 2 | Event preconditions, composite, evaluator | 9 | ~1,200 |
| P3 | 3 | Repository overload on both implementers, `BeginSave`, race integration test | 12 | ~1,400 |
| P4 | 4 | Observability: diagnostics, log, EventId range, OpenTelemetry | 11 | ~800 |
| P5 | 5 | Guide, README, ADR, INVENTORY, ROADMAP, changelog | 6 | ~450 |

### Phase 1: Abstractions and Metadata Preconditions (pull request P1)

<details>
<summary>Tasks</summary>

1. **Create** in `src/Encina.Marten/Preconditions/`: `IAppendPrecondition.cs` (`Task<Either<EncinaError, bool>> EvaluateAsync(PreconditionContext context, CancellationToken ct)` and `EncinaError FailureError { get; }`, XML docs with the issue's examples), `PreconditionContext.cs` (`public sealed class PreconditionContext` with `Guid StreamId`, `bool Exists`, `long Version`, `DateTimeOffset? LastModifiedAtUtc`, `TimeProvider TimeProvider`, and `Task<Either<EncinaError, IReadOnlyList<EventWithMetadata>>> LoadEventsAsync(CancellationToken ct)` memoized over a supplied loader delegate, so one save loads the stream once), `Preconditions.cs` (static factory; this PR adds `StreamExists`, `StreamNotExists`, `ExpectedVersion`, `ModifiedWithin`), `MetadataPreconditions.cs` (internal sealed classes of those four, each with the `FailureError` of Design Choice 5), `PreconditionErrors.cs` (internal static: builds the `EncinaError` of each code with its category).
2. **Modify** `src/Encina.Marten/MartenErrorCodes.cs` (`marten.precondition_event_present`, `marten.precondition_query_false`, `marten.precondition_not_modified_within`, `marten.precondition_evaluation_failed`; the reused codes already exist), `.github/coverage-manifest/Encina.Marten.json` (through `mechanical-fixer`). `Encina.Marten` has no `PublicAPI.Unshipped.txt`, so no PublicAPI line is written.
3. Tests: new `tests/Encina.UnitTests/Marten/Preconditions/MetadataPreconditionsTests.cs` (each built-in true and false, `ModifiedWithin` with a fake `TimeProvider` at the window edge, the error code and category of each), new `tests/Encina.UnitTests/Marten/Preconditions/PreconditionContextTests.cs` (the loader runs once for several `LoadEventsAsync` calls; a `Left` from the loader is returned, not cached as success), new `tests/Encina.GuardTests/Marten/Preconditions/PreconditionsGuardTests.cs` (negative `ExpectedVersion`, non-positive window, null context; a valid construction).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #331, plan docs/plans/eventql-preconditions-implementation-plan-331.md, phase 1.
Encina.Marten has no PublicAPI.Unshipped.txt; do not create one.

TASK:
1. Create IAppendPrecondition, PreconditionContext, Preconditions (StreamExists, StreamNotExists, ExpectedVersion, ModifiedWithin), MetadataPreconditions and PreconditionErrors in src/Encina.Marten/Preconditions/.
2. Add the four new error codes to MartenErrorCodes; manifest targets through mechanical-fixer.
3. Unit and guard tests.

KEY RULES:
- Every method returns Task<Either<EncinaError, T>>; EvaluateAsync returns Right(false) for an unmet condition (so Any(false, true) still passes) and Left only for an evaluation failure; PreconditionEvaluator.EnsureAsync converts the final false into Left(FailureError) with the category of plan Design Choice 5 (NotFound, AlreadyExists, Conflict or FailedPrecondition); never an exception for a business rule.
- Time only from the TimeProvider in the context; never DateTime.UtcNow. Metadata preconditions never load the stream.
- Never put a stream id, payload or EncinaError.Message in a log or tag; XML docs with examples; zero warnings.

REFERENCE FILES:
- src/Encina.Marten/MartenAggregateRepository.cs, src/Encina.Marten/IEventMetadataQuery.cs, src/Encina.Marten/MartenErrorCodes.cs
- docs/architecture/adr/062-error-category-contract.md
```

</details>

### Phase 2: Event Preconditions, Composite and Evaluator (pull request P2)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.Marten/Preconditions/EventPreconditions.cs` (internal sealed `NoEventOfTypePrecondition<T>` and `QueryPrecondition` over `Func<IReadOnlyList<object>, bool>` on the events' `Data`; a delegate that throws is caught here and returned as `marten.precondition_evaluation_failed` with the exception attached), `CompositePrecondition.cs` (internal sealed `All` and `Any`, row C4), `PreconditionEvaluator.cs` (internal sealed: `Task<Either<EncinaError, Unit>> EnsureAsync(IQuerySession session, Guid streamId, long expectedVersionBeforeAppend, IAppendPrecondition precondition, CancellationToken ct)` reads `FetchStreamStateAsync`, returns `marten.concurrency_conflict` when the stream version differs from `expectedVersionBeforeAppend` (nothing appended), builds the `PreconditionContext` with a loader over `Events.FetchStreamAsync`, evaluates inside an exception boundary around the `EvaluateAsync` call (any exception other than the caller's cancellation becomes `marten.precondition_evaluation_failed`), converts a `Right(false)` into `Left(FailureError)` and returns the `Left` when evaluation fails). **Modify** `Preconditions.cs` (`NoEventOfType<T>`, `Query`, `All`, `Any`), `.github/coverage-manifest/Encina.Marten.json` (through `mechanical-fixer`).
2. Tests: new `EventPreconditionsTests.cs`, `CompositePreconditionTests.cs` (short-circuit, empty cases, a `Left` before a true in `Any` is returned), `PreconditionEvaluatorTests.cs` (substituted session: stale version is a conflict with nothing evaluated, true passes, false returns its error, a `Left`, a throwing `Query` delegate and a throwing custom `IAppendPrecondition.EvaluateAsync` deny with `marten.precondition_evaluation_failed`, caller cancellation propagates, and `Any(false, true)` passes), new `tests/Encina.GuardTests/Marten/Preconditions/PreconditionEvaluatorGuardTests.cs`, new `tests/Encina.PropertyTests/Marten/Preconditions/PreconditionAlgebraPropertyTests.cs` (FsCheck: `All` identity and associativity of results, `Any` identity, result independent of the order of true preconditions, short-circuit never evaluates later ones).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT:
Issue #331 plan docs/plans/eventql-preconditions-implementation-plan-331.md, phase 2. P1 merged.

TASK:
1. EventPreconditions, CompositePrecondition, PreconditionEvaluator and the Preconditions factory methods.
2. Unit, guard and property tests.

KEY RULES:
- A Left or an exception from evaluation denies the save; it is never treated as true.
- A stream version different from the aggregate's expected version is marten.concurrency_conflict and nothing is appended; never call the check atomic with the commit.
- The evaluator reads the store, never a cache; the precondition list of one save shares one stream load.
- Catch exceptions at two boundaries only: the Query delegate and the invocation of any IAppendPrecondition.EvaluateAsync (custom ones included), each mapped to marten.precondition_evaluation_failed (Internal) so the repositories' generic save_failed catch is never reached; an OperationCanceledException from the caller's token propagates; never swallow a Left.

REFERENCE FILES:
- src/Encina.Marten/MartenAggregateRepository.cs (expected version on append, IsConcurrencyException), src/Encina.Marten/MartenEventMetadataQuery.cs
```

</details>

### Phase 3: Repository Overload and Fluent Builder (pull request P3)

<details>
<summary>Tasks</summary>

1. **Modify** `src/Encina.Marten/IAggregateRepository.cs` (`Task<Either<EncinaError, Unit>> SaveAsync(TAggregate aggregate, IAppendPrecondition precondition, CancellationToken cancellationToken = default)`), `MartenAggregateRepository.cs` and `Snapshots/SnapshotAwareAggregateRepository.cs` (the precondition overload runs `PreconditionEvaluator.EnsureAsync` with `aggregate.Version - uncommittedEvents.Count` as the expected version before the append and then the existing append and commit path; only `MartenAggregateRepository` gains an optional trailing `TimeProvider? timeProvider = null` (its constructor ends at `IInlineProjectionDispatcher? projectionDispatcher = null` and has no clock); `SnapshotAwareAggregateRepository` already has `TimeProvider? timeProvider = null` and a `_timeProvider` field (`src/Encina.Marten/Snapshots/SnapshotAwareAggregateRepository.cs` lines 29, 50, 65), which the overload reuses, so none of the existing `new MartenAggregateRepository<` or `new SnapshotAwareAggregateRepository<` callers in the 20 test files that construct them is edited; the precondition overload follows the existing `SaveAsync` paths exactly as rows C10 and C11 state), `.github/coverage-manifest/Encina.Marten.json` (through `mechanical-fixer`). **Create** `src/Encina.Marten/Preconditions/AggregateRepositoryPreconditionExtensions.cs` (`BeginSave<TAggregate>(this IAggregateRepository<TAggregate>, TAggregate)` returning `SaveBuilder<TAggregate>` with `WithPrecondition(IAppendPrecondition)`, `WithPrecondition(Func<PreconditionFactory, IAppendPrecondition>)` and `ExecuteAsync(ct)` combining the added preconditions with `All`).
2. Tests: new `tests/Encina.UnitTests/Marten/Preconditions/SaveBuilderTests.cs`, new `tests/Encina.GuardTests/Marten/Preconditions/SaveBuilderGuardTests.cs`, new `tests/Encina.IntegrationTests/Marten/Preconditions/MartenPreconditionIntegrationTests.cs` (shared `[Collection(MartenCollection.Name)]` on real Marten: every built-in true and false, two concurrent saves racing on one precondition where exactly one succeeds and the other is `marten.concurrency_conflict`, a stale aggregate never appends, a failed precondition appends nothing, snapshot-aware repository too); edit `tests/Encina.ContractTests/Marten/Core/IAggregateRepositoryContractTests.cs` and `SnapshotAwareAggregateRepositoryContractTests.cs` (the overload on the real repositories), `tests/Encina.UnitTests/Marten/MartenAggregateRepositoryTests.cs` and `Snapshots/SnapshotAwareAggregateRepositoryTests.cs` (false precondition, evaluation `Left`, no append, `ThrowOnConcurrencyConflict` on and off per row C10, an empty save per row C11: a false precondition denies, a true one returns `Right` with nothing appended).
3. If the measured size of P3 exceeds 1,500 lines, the snapshot-aware implementer and its tests move to a follow-up pull request that lands before the interface member, with the member added to both in the second one.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT:
Issue #331 plan docs/plans/eventql-preconditions-implementation-plan-331.md, phase 3. P1 and P2 merged; the maintainer answered Design Choice 4.

TASK:
1. Add the SaveAsync precondition overload to IAggregateRepository and both implementers; only MartenAggregateRepository gains an optional TimeProvider constructor parameter (the snapshot-aware one has it); honor ThrowOnConcurrencyConflict and evaluate on an empty save (rows C10 and C11).
2. BeginSave extension and SaveBuilder.
3. Unit, guard, contract and integration tests, including the concurrent-save race.

KEY RULES:
- Evaluate on the expected version the save itself uses; any difference or any append before commit is marten.concurrency_conflict; never claim an atomic check-and-append, say serialized by the expected version.
- The existing SaveAsync(aggregate, ct) is unchanged; a false precondition appends nothing; a Left or exception from evaluation denies the save.
- Existing callers of the repository constructors are not edited (optional trailing parameter).

REFERENCE FILES:
- src/Encina.Marten/MartenAggregateRepository.cs, src/Encina.Marten/Snapshots/SnapshotAwareAggregateRepository.cs
- tests/Encina.ContractTests/Marten/Core/IAggregateRepositoryContractTests.cs, tests/Encina.IntegrationTests/Infrastructure/Marten/Core/MartenAggregateRepositoryIntegrationTests.cs
```

</details>

### Phase 4: Observability and EventIds (pull request P4)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.Marten/Preconditions/Diagnostics/PreconditionDiagnostics.cs` (internal static: `ActivitySource` and `Meter` named `Encina.Marten`, instruments of row C6) and `PreconditionLog.cs` (`[LoggerMessage]`, `internal static partial class`, ids 12650-12655: 12650 precondition true (Debug: type), 12651 precondition false, save denied (Warning: type, error code), 12652 evaluation failed (Error: error code, `ex.ForLogging()`), 12653 stale stream version, conflict (Warning: expected version, actual version), 12654 events loaded for evaluation (Debug: count), 12655 custom delegate threw (Error: type, `ex.ForLogging()`)).
2. **Modify** `src/Encina/Diagnostics/EventIdRanges.cs` (field `MartenPreconditions = (12650, 12699)`), `src/Encina/PublicAPI.Unshipped.txt` (one line, through `mechanical-fixer`), `docs/engineering/eventid-block-registry.md` (a `Block | Area | Owner | Status` row and a `Name | Block | Area | Zone` row), `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`Encina.Marten` also maps to `MartenPreconditions`), `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs` (`AddSource` and `AddMeter` lines for `Encina.Marten`, only if the #314 pull request T4 has not already added them), `PreconditionEvaluator.cs` (record spans, counter, logs), `.github/coverage-manifest/Encina.json` and `Encina.Marten.json`.
3. Tests: new `tests/Encina.UnitTests/Marten/Preconditions/PreconditionDiagnosticsTests.cs` (a listener sees the span and instruments; no tag carries an id; the outcome tag is `error` for a `Left`); run `EventIdRegistryAgreementTests` and `EncinaEventIdAllocationTests`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
Issue #331 plan docs/plans/eventql-preconditions-implementation-plan-331.md, phase 4. P1-P3 merged.

TASK:
1. PreconditionDiagnostics and PreconditionLog; register EventIdRanges.MartenPreconditions (12650, 12699) BEFORE using an id; registry rows; allocation map.
2. Wire spans, counter, histogram and logs into PreconditionEvaluator.

KEY RULES:
- ADR-021 and ADR-054: ids packed 12650-12655 without gaps; instrument names lowercase dotted, no _total, durations in seconds.
- Re-read docs/engineering/eventid-block-registry.md first: if 12650-12699 was taken meanwhile, take the next free 50 slot and say so in the PR.
- Never log or tag a stream id, payload or EncinaError.Message; exceptions go through ForLogging(); instrumentation costs nothing without a listener.

REFERENCE FILES:
- src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md
- src/Encina.Marten/Snapshots/SnapshotLog.cs, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

### Phase 5: Documentation and Finalization (pull request P5)

<details>
<summary>Tasks</summary>

1. Through `docs-writer`: `docs/features/append-preconditions.md` (usage guide: the built-ins, composites, the fluent form, what each failure returns, the cost of query preconditions, why the check is serialized by the expected version and not "atomic", retry on `marten.concurrency_conflict`, the clock-skew note of `ModifiedWithin`), a section in `src/Encina.Marten/README.md`, `docs/INVENTORY.md`, `ROADMAP.md` line for #331, and the ADR for Design Choice 1 (the number is assigned when the ADR pull request opens).
2. `changelog.d/331-eventql-style-preconditions.added.md` through `mechanical-fixer`.
3. Build with zero warnings; every coverage flag reaches the targets below; the PR reports the measured per-file coverage.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
Issue #331 plan docs/plans/eventql-preconditions-implementation-plan-331.md, phase 5. All code merged.

TASK:
1. Ask docs-writer for the guide, README section, INVENTORY, ROADMAP line and the ADR; the fragment through mechanical-fixer.
2. Report measured per-file coverage against the plan.

KEY RULES:
- Documentation never types coverage figures by hand (covref markers); public text never names a private client application.
- The guide states that the feature is Marten-only (ADR-027) and that a failed precondition is FailedPrecondition (HTTP 409) while a version mismatch is a Conflict.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md, docs/features/
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| EventSourcingDB EventQL preconditions and dynamic consistency boundaries (named in the issue) | Query-based append conditions | Comparable product; the scope is Design Choice 2 |
| Marten 9.38.0 documentation (`Marten.xml`) | `FetchStreamStateAsync`, `AppendOptimistic`, `AppendExclusive`, `FetchForWriting` | Metadata evaluation and expected-version appends |
| `AGENTS.md` section 3 | ROP, errors never swallowed, `TimeProvider`, gates fail closed, `EncinaError.Message` rule | Rows C2, C5 and Design Choice 5 |
| ADR-027, ADR-052, ADR-054, ADR-062 | Marten only; lock failure contract; telemetry names; error categories | Scope, Design Choice 1 B, rows C6, Design Choice 5 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IAggregateRepository<T>`, `MartenAggregateRepository<T>`, `SnapshotAwareAggregateRepository<T>` | `src/Encina.Marten/` | The overload and its two implementers |
| `EventWithMetadata`, `EventQueryResult` | `src/Encina.Marten/IEventMetadataQuery.cs` | Shape of the loaded events |
| `MartenErrorCodes.ConcurrencyConflict`, `StreamAlreadyExists`, `AggregateNotFound` | `src/Encina.Marten/MartenErrorCodes.cs` | Reused codes |
| `IsConcurrencyException` handling in `SaveAsync` | `src/Encina.Marten/MartenAggregateRepository.cs` | Conflict on a concurrent append |
| `MartenFixture` and `[Collection(MartenCollection.Name)]` | `tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs` | Real Marten on PostgreSQL |
| `IAggregateRepositoryContractTests` | `tests/Encina.ContractTests/Marten/Core/` | Contract of the overload |
| `EncinaEventIdAllocationTests`, `EventIdRegistryAgreementTests` | `tests/Encina.UnitTests/Testing/Architecture/` | Allocation map and registry |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Marten` (new field `MartenPreconditions`) | `12650-12699`, ids 12650-12655 used | Area Core and messaging (where the Marten ranges are mapped). First free 50-id slot after the plan claims on main through 12599 (#314 12450-12499, #315 12500-12549, #330 12550-12599) and the sibling #327 claim 12600-12649 of this family; #328 and #332 use ids inside #314's `MartenTemporal` range, so they need no slot; #393 takes 12700-12749. The existing `Marten` range (2600-2799, moving to 11350-11549 in #4007 CM-6) is not used because its ids are claimed by other plans. P4 re-reads the registry before registering. Ids: 12650 precondition true, 12651 precondition false (save denied), 12652 evaluation failed, 12653 stale stream version, 12654 events loaded, 12655 custom delegate threw |

### Estimated File Count

| PR | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|-------------|-----------|--------------|----------|-------|-------|--------------|
| P1 | 5 (`IAppendPrecondition`, `PreconditionContext`, `Preconditions`, `MetadataPreconditions`, `PreconditionErrors`) | 1 (`MartenErrorCodes.cs`) | 3 | 0 | 1 | 0 | 10 | ~700 |
| P2 | 3 (`EventPreconditions`, `CompositePrecondition`, `PreconditionEvaluator`) | 0 | 5 | 0 | 1 | 0 | 9 | ~1,200 |
| P3 | 1 (`AggregateRepositoryPreconditionExtensions`) | 3 (`IAggregateRepository.cs`, `MartenAggregateRepository.cs`, `SnapshotAwareAggregateRepository.cs`) | 3 | 4 (two contract tests, two unit test files) | 1 | 0 | 12 | ~1,400 |
| P4 | 2 (`PreconditionDiagnostics`, `PreconditionLog`) | 4 (`EventIdRanges.cs`, `PublicAPI.Unshipped.txt` of `Encina`, OpenTelemetry registration, `PreconditionEvaluator.cs`) | 1 | 1 (`EncinaEventIdAllocationTests.cs`) | 2 (`Encina.json`, `Encina.Marten.json`) | 1 (registry) | 11 | ~800 |
| P5 | 0 | 0 | 0 | 0 | 0 | 6 (guide, README, INVENTORY, ROADMAP, ADR, fragment) | 6 | ~450 |
| **Total** | **11** | **8** | **12** | **5** | **5** | **7** | **48** | **~4,550** |

Column check: 11 + 8 + 12 + 5 + 5 + 7 = 48 = 10 + 9 + 12 + 11 + 6. Interface change (P3): `IAggregateRepository` gains one member; its implementers on `origin/main` are exactly `MartenAggregateRepository` and `SnapshotAwareAggregateRepository` (grep of `: IAggregateRepository<` in `src/` and `tests/`), both changed in the same pull request; there is no hand-written fake or test double of the interface, and the 64 test files that substitute it with NSubstitute are unaffected. The planned decorators of #697 and #328 are future implementers and add the pass-through when they merge after P3. Only `MartenAggregateRepository` gains an optional trailing constructor parameter (`TimeProvider`; the snapshot-aware repository already has one), so the callers in the 20 test files that construct the repositories (grep of `new MartenAggregateRepository<` and `new SnapshotAwareAggregateRepository<` in `tests/`) are not edited. The orchestrator recounts with a grep on the branch when it writes each brief.

Per-file coverage targets (percent of coverable lines; the existing-file baseline is read from `.github/coverage-manifest/*.json` on `origin/main` `e6d03e23d` and a target is never lowered; new rows are added in the pull request that creates the file, which reports the measured per-file coverage against these; guard tests reach constructor and argument checks only, so guard targets are 15 to 30, chosen for that reason and not measured):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Preconditions/IAppendPrecondition.cs` | 0 | 0 | 0 | 0 | 0 | Interface with no executable code; behavior is covered through the implementations |
| `Preconditions/PreconditionContext.cs` | 95 | 40 | 0 | 0 | 0 | Memoized loader branches by unit; constructor null checks by guard (P1 reports the measured guard number) |
| `Preconditions/Preconditions.cs` | 95 | 60 | 0 | 0 | 0 | Factory methods: argument checks by guard, construction by unit |
| `Preconditions/MetadataPreconditions.cs` | 95 | 0 | 0 | 0 | 40 | Table-driven true and false branches by unit; the integration test reads real stream state |
| `Preconditions/EventPreconditions.cs` | 95 | 0 | 0 | 0 | 60 | Branches including the throwing delegate by unit; real events by integration |
| `Preconditions/CompositePrecondition.cs` | 95 | 0 | 0 | 90 | 0 | Short-circuit branches by unit; algebra invariants by property |
| `Preconditions/PreconditionEvaluator.cs` | 90 | 25 | 0 | 0 | 80 | Stale-version, false, `Left` and throw branches by unit with a substituted session; integration drives the real stream state |
| `Preconditions/PreconditionErrors.cs` | 95 | 0 | 0 | 0 | 0 | Code and category per precondition, asserted by every failure test |
| `Preconditions/AggregateRepositoryPreconditionExtensions.cs` | 95 | 40 | 0 | 0 | 60 | Builder branches by unit; the end-to-end save by integration |
| `Preconditions/Diagnostics/PreconditionDiagnostics.cs` | 80 | 0 | 0 | 0 | 0 | Instruments reached by the listener test; internal static, no validated parameter |
| `Preconditions/PreconditionLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated `[LoggerMessage]` partial class with no hand-written lines to cover |
| `MartenAggregateRepository.cs` (existing, `Encina.Marten.json`) | 95 | 14 | 22 | 0 | 68 | Unchanged from the manifest (unit 95, guard 14, contract 22, integration 68); the new overload is covered by the extended unit, contract and integration tests |
| `Snapshots/SnapshotAwareAggregateRepository.cs` (existing) | 85 | 16 | 16 | 0 | 50 | Unchanged from the manifest (unit 85, guard 16, contract 16, integration 50); same extended tests |
| `Encina/Diagnostics/EventIdRanges.cs` (existing, `Encina.json`) | 95 | 0 | 0 | 0 | 0 | Unchanged from the manifest (unit 95); constants measured by the allocation and registry agreement tests |
| `Encina.OpenTelemetry/ServiceCollectionExtensions.cs` (existing) | 90 | 35 | 0 | 0 | 0 | Unchanged from the manifest (unit 90, guard 35); the new lines run inside a method its existing tests already execute |
| `MartenErrorCodes.cs` (existing) | default | default | 0 | 0 | 0 | Manifest has no per-file target (constants); not set by this plan |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #331 - EventQL-style append preconditions for Encina.Marten - in five small pull requests
(P1 to P5), in order. Plan: docs/plans/eventql-preconditions-implementation-plan-331.md.

PROJECT CONTEXT:
- Encina .NET 10 / C# 14, pre-1.0, no [Obsolete], no compatibility layers. Edit with Edit/Write only; PublicAPI lines, manifests and
  changelog through mechanical-fixer; the guide, README and ADR through docs-writer.
- Encina.Marten has no PublicAPI.Unshipped.txt (only the field of Encina's EventIdRanges is a PublicAPI line). Marten 9.38.0 on PostgreSQL (ADR-027, Marten only).
- Do not implement cross-stream preconditions, a translated query language, evaluation caching or an EventStoreDB path.

IMPLEMENTATION OVERVIEW:
1. P1: IAppendPrecondition, PreconditionContext, Preconditions and the metadata built-ins, error codes.
2. P2: NoEventOfType, Query, All, Any and PreconditionEvaluator.
3. P3: SaveAsync(aggregate, precondition, ct) on IAggregateRepository and both implementers, BeginSave builder, race test.
4. P4: diagnostics, PreconditionLog and the EventId range 12650-12699 (ids 12650-12655).
5. P5: documentation and the changelog fragment.

KEY PATTERNS:
- ROP: every method returns Task<Either<EncinaError, T>>; EvaluateAsync returns Right(false) for an unmet condition and Left only for an evaluation failure; the evaluator converts the final false into Left(FailureError) with the category of Design Choice 5; a Left or exception during evaluation denies the save.
- Serialization by the expected version: never say atomic or same transaction; a stale or racing append is marten.concurrency_conflict.
- ADR-062 categories: FailedPrecondition (HTTP 409) only for the three precondition codes; NotFound, AlreadyExists and Conflict for the existence and version built-ins; Internal for evaluation failure.
- ADR-054: no _total, no ids in tags. The evaluator reads the store, never a cache (#697).
- Guard tests for every public constructor and method parameter; a nullable parameter that accepts null gets a valid-result test.

REFERENCE FILES:
- src/Encina.Marten/IAggregateRepository.cs, src/Encina.Marten/MartenAggregateRepository.cs, src/Encina.Marten/Snapshots/SnapshotAwareAggregateRepository.cs
- src/Encina.Marten/IEventMetadataQuery.cs, src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ⏭️ | Evaluation caching is rejected for correctness (row C3: a cached version must never feed an expected version); cache interplay belongs to the aggregate cache plan (#697, open), no separate issue because #697 is the named owner |
| 2 | OpenTelemetry | ✅ Phase 4 | `Encina.Marten` source and meter, span and instruments of row C6; never ids |
| 3 | Structured Logging | ✅ Phase 4 | `PreconditionLog` ids 12650-12655 of `MartenPreconditions`; precondition type, error code and exception type only |
| 4 | Health Checks | ❌ N/A | No new dependency: the existing `MartenHealthCheck` covers the event store |
| 5 | Validation | ✅ Phase 1 | Preconditions are validation at the persistence boundary; argument validation (negative version, non-positive window) is `Validation` |
| 6 | Resilience | ⏭️ | The caller retries on `marten.concurrency_conflict` (the guide documents the pattern); a retry policy around the save belongs to `Encina.Polly` and the application's pipeline, not to this feature; no separate issue |
| 7 | Distributed Locks | ❌ N/A | Not used under the recommended Design Choice 1 A; moves to included only if the maintainer chooses B (ADR-052 outcomes then apply) |
| 8 | Transactions | ✅ Phase 3 | The check is serialized with the append by the stream's expected version inside the repository's own session commit; the plan never calls it atomic and `SaveChangesAsync` stays inside the repositories |
| 9 | Idempotency | ❌ N/A | `StreamNotExists` helps creation commands, but deduplication of commands is `InboxPipelineBehavior`'s job; no new behavior here |
| 10 | Multi-Tenancy | ⏭️ | Preconditions run on the repository's own session and read only the stream the save writes (row C7); per-tenant sessions come with #326 (open, plan merged); the tenant tag follows #2676 |
| 11 | Module Isolation | ❌ N/A | Streams and events carry no module identifier in `Encina.Marten` today; the real type is `IModuleExecutionContext`, the issue's `IModuleContext` does not exist |
| 12 | Audit Trail | ✅ Phase 4 | Events are the audit trail; a denied save is logged by error code and counted (the issue's own note) |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| Marten `FetchStreamStateAsync` and expected-version appends | Merged | Marten 9.38.0, `MartenAggregateRepository.SaveAsync` |
| Marten integration fixture | Merged | `MartenFixture` |
| ADR-062 text on `FailedPrecondition` | Decision made on #3420 (D4), ADR text pending; on `main` rule R2 still reads "Do not use `FailedPrecondition` before #3420" and the table row shows 400 provisional (`docs/architecture/adr/062-error-category-contract.md` lines 51 and 69) | The plan uses `FailedPrecondition` for the three precondition codes under that decision. The ADR-062 amendment (R2 and the 409 row, owned by #3420) is a prerequisite of P1, the first pull request that uses the category: P1 does not start until it merges, or P1 states the dependency in its body; P5's guide cites 409 only after the amendment has merged |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| Dead option `UseOptimisticConcurrency` | #2379 (open) | If it becomes live, preconditions require it to be `true`; the guide says so |
| Per-tenant Marten sessions | #326 | Tenant isolation of the session |
| Aggregate cache | #697 | The cache decorator adds the overload pass-through and bypasses the cache for a save with a precondition |
| Decider pattern | #320 | A decider decides on state, preconditions guard the append; no code overlap on `main` |

---

## Next Steps

1. Link this plan from #331 and ask the maintainer to answer Design Choices 1 to 4 when work starts (the issue's D1 to D3 are Design Choices 1 to 3; Design Choice 4 is this plan's own).
2. Implement P1 to P4 in order; P5 last. Whichever of #697 and #328 merges second adds the overload pass-through to its decorator.
3. Maintainer action: amend the acceptance criteria of #331 that name `IEvent`, `EncinaErrors.PreconditionFailed` and `EventStoreDB` to the outcome of this plan (this plan never comments on an issue); ADR-027 excludes `Encina.EventStoreDB` from new features.
