# Implementation Plan: Resilience policies for the Marten event-store operations of `Encina.Compliance.AIAct`

> **Issue**: [#1965](https://github.com/dlrivada/Encina/issues/1965)
> **Type**: Feature
> **Related**: #764 (the DPIA sibling: owns the Marten repository decorators, `MartenFailureClassification`, `AddEncinaMartenResilience()`), #742 (owns `IProviderResilience`), #4380 (the `Encina.Resilience` foundation), #4382 (token and deadline), #847 (AIAct on Marten, the issue's blocker), #842 (record keeping: the recorder, retention and export), ADR-055 (resilience family), ADR-029, ADR-062, ADR-054
> **Complexity**: Medium (4 phases of code, five pull requests, 1 public executor in `Encina.Marten`, 3 AIAct seams)
> **Estimated Scope**: ~600 lines of production code + ~1,700 lines of tests + ~300 lines of documentation (about 2,600 changed lines)

---

## Summary

Make the Marten operations of `Encina.Compliance.AIAct` survive a transient PostgreSQL failure without giving up the fail-closed rule. Two kinds of operation exist once #847 and #842 land:

1. **Aggregate and read-model operations** of #847 (`IAggregateRepository<AISystemAggregate>`, `IAggregateRepository<HumanOversightAggregate>` and their read models). They go through the closed registrations `AddAggregateRepository<T>()` and `AddProjection<,>()`, which the plan of #764 makes resilience-aware: turning on `AddEncinaMartenResilience()` already retries them. **This plan adds nothing for them** and proves it with one end-to-end test.
2. **Operations that use the Marten session directly**, which no repository decorator sees: the `UsageStarted` and `UsageCompleted` append of `MartenAIEventRecorder`, the per-period shredding of the retention policy, the per-page reads of the conformity exporter (all #842) and the history read of `DefaultAISystemService` (#847). This plan wraps those with one executor.

All of it is opt-in and uses the one provider policy of #742 under the provider name `marten`: the same retry, timeout and circuit breaker as the DPIA module, no second options model.

### What is in the code today (verified on `origin/main` `e6d03e23d`, 2026-12-01)

| Item | Location | State |
|---|---|---|
| `Encina.Resilience`, `IProviderResilience` | none in `src/` | Plans: #4380 (foundation), #742 (executor); ADR-055 R7 puts provider resilience in decorators over the executor |
| Marten resilience decorators, `MartenFailureClassification`, `AddEncinaMartenResilience()` | none | Plan of #764 (on `main`); `MartenFailureClassification` is `internal` and `Encina.Marten.csproj` grants `InternalsVisibleTo` only to the five test assemblies |
| AIAct on Marten, record keeping | none | Plans of #847 and #842 (on `main`); `src/Encina.Compliance.AIAct/` still holds the in-memory registry and no recorder |
| Recorder append and fail-closed rule | plan of #842, Design Choice 5 and Phase 3 | The pipeline appends `UsageStarted` before `nextStep()`; a failed append returns `Left(aiact.record_keeping_unavailable)` in `Block` mode; `RecordingFailureMode.FailOpen` is the explicit, logged opt-out |
| The recorder uses the session directly | plan of #842, Phase 3 task 4 (`IDocumentSession`), Phase 5 (`IQuerySession`), Phase 6 (`IQuerySession`) | No repository decorator can wrap these |
| Classification contract | `src/Encina/Recoverability/IErrorClassifier.cs:193` (`ClassifyDeclaredTransience`), `OutboundErrorMetadataKeys.cs:9` | Done; a producer's declaration wins (the mechanism of #764 choice 6) |
| Health check pattern | `src/Encina.Compliance.DPIA/Health/DPIAHealthCheck.cs:131-154` (a store `Left` is `Unhealthy`) | Done; reused for the open breaker |
| EventIds | `ComplianceAIAct` 9500-9599 fully claimed | See Research |

### Deviations from the issue text (each is a choice below or follows a binding rule)

- **No `TransientRetryAttempts` option on `AddAIActRecordKeeping`** (choice 2): attempts, delays, timeout and breaker come from `ProviderResilienceOptions.ForProvider("marten", ...)`.
- **No `aiact.marten.retry_attempts` counter and no `aiact.retry_attempt` span attribute** (choice 8): the executor's Polly instruments and span events carry them.
- **The "optional circuit breaker" is the provider policy's breaker** (choice 1), not an AIAct feature.
- **No exactly-once claim for the raw stream** (choice 5): the retry wraps #842's own check-then-append, so the guarantee is at least once in the stream and exactly once in the read model.
- **Ownership differs from the #764 plan** (its line 34 says #1965 adds only a wiring test): this plan adds a public executor to `Encina.Marten` and extends #764's registration method; #764's ownership line is amended by its owner (posted on #764, open: https://github.com/dlrivada/Encina/issues/764#issuecomment-7318601607).
- **The `UsageStarted` retry sits inside the request budget** by the deadline of #4382: the earliest deadline wins, so the total stays under the request timeout (the issue's wording).

### Scope per pull request (one worker issue = one PR, `AGENTS.md` section 11)

Five pull requests, each building and passing alone; counts include tests, the manifest and the registration.

| PR | Phases | Content | Files | Lines (est.) |
|---|---|---|---|---|
| 1 | 1 | `Encina.Marten`: `IMartenOperationExecutor`, `MartenOperationExecutor`, registration inside `AddEncinaMartenResilience()`, unit, guard, contract and integration tests, manifest | 8 | ~800 |
| 2 | 2 | `MartenAIEventRecorder` through the executor, unit, guard, contract and integration tests, test double, manifest, `Encina.ContractTests.csproj` reference | 8 | ~750 |
| 3 | 3 | Retention per period, export per page, history read, `RetentionPolicyResult.PeriodsFailed`, `PublicAPI`, unit, guard, contract and integration tests, manifest (13: 4 modified sources, `PublicAPI`, 3 unit, 1 guard file covering the three changed constructors, 2 contract, 1 integration, manifest) | 13 | ~1,250 |
| 4 | 4, 5 | Health check (modified), log messages, architecture map, registry claims row, DI test, health test, end-to-end test for the #847 aggregates, the load and the benchmark `.md` justifications (`tests/Encina.LoadTests/Compliance/AIAct/MartenResilience.md`, `tests/Encina.BenchmarkTests/Compliance/AIAct/MartenResilience.md`), manifest | 11 (13 with the range) | ~600 |
| 5 | 6 | Documentation (`docs-writer`), changelog fragment | 4 | ~300 |

**Affected packages**: `Encina.Marten` (PR-1), `Encina.Compliance.AIAct` (PR-2 to PR-4). The issue also ticks `Encina.Polly`: it gets no code (ADR-055 R1 removes it). **Provider category**: event sourcing (Marten on PostgreSQL, `AGENTS.md` section 5, "Other categories"); the 10-provider database matrix and the caching, transport, lock and validation categories do not apply.

**Family coordination (AI Act modules #836, #837, #839, #844, and #1965).** This plan owns `IMartenOperationExecutor` and the resilience of the AIAct recorder, retention, export and history read; #764 owns the repository decorators it builds on; the four new modules (#836, #837, #839, #844) register their aggregates through `AddAggregateRepository<T>()` and `AddProjection<,>()`, so they are covered by #764's decorators with no work here. Order: #847, #842, the foundation (#4380, #742 PR-1) and #764 PR-2 first; PR-1 of this plan needs #742 PR-1 and #764 PR-2 only; PR-2 to PR-4 need #842.

---

## Design Choices

<details>
<summary><strong>1. Which mechanism</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Run each Marten operation through the provider executor of #742 (retry, timeout, breaker under the provider name `marten`), through the decorators of #764 for repositories and through one executor for session operations** | One engine, one options model, one telemetry (ADR-055 R3, R5, R7); the breaker is shared with every Marten module | Depends on the foundation and #742 |
| **B — The pipeline-level `DatabaseCircuitBreakerPipelineBehavior` (the issue's alternative 2)** | Exists today | It wraps a whole request, not the Marten call, does not retry, does not cover the retention loop or the exporter, and `Encina.Polly` is removed by ADR-055 R1 |
| **C — A Polly pipeline built inside the AIAct package** | Not blocked | Option 7b of ADR-055 R7, rejected there: each provider package building its own pipeline |

### Chosen Option: **A — Provider executor and decorators**

### Rationale

A is the only option the ADR allows, and it is what the DPIA module does (#764).

**Class:** Settled
**Settled by:** ADR-055 R7 (provider resilience through decorators from `Encina.Resilience`; 7b rejected) and R1 (`Encina.Polly` removed); the issue's comment of 2026-10-17 ("settled by elimination")

</details>

<details>
<summary><strong>2. Where the retry settings live</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — No new setting: `services.AddEncinaResilience(o => o.ForProvider("marten", p => p.Retry.MaxAttempts = 3))`, defaults of #742 (3 attempts, jittered, 30 s breaker)** | One options model for every Marten module | A user tunes AIAct and DPIA together |
| **B — `AIActRecordKeepingOptions.TransientRetryAttempts` (issue text)** | Local and visible | A second model next to the provider options; two places set the same retry |

### Chosen Option: **A — The provider options**

### Rationale

ADR-055 says every provider decorator uses the one options model of R3.

**Class:** Settled
**Settled by:** ADR-055 R3 and R7 ("One options model (R3) and one telemetry (R5) apply")

</details>

<details>
<summary><strong>3. The policy and breaker key</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — One key, the provider name `marten`, for every AIAct operation (the key of #764 choice 9)** | The PostgreSQL behind Marten is one dependency, so one breaker protects it whichever module calls; bounded keys | One policy for the hot-path append and the background export |
| **B — Separate keys per workload (`marten.aiact.record` for the request path, `marten.aiact.maintenance` for retention and export)** | The request path gets a tight policy and the background work a patient one | An outage opens up to three breakers in turn, each after its own threshold; more keys to document |

### Chosen Option: **A — The `marten` key** (recommended, pending the maintainer)

### Rationale

A wins because the request path is bounded by the request deadline anyway (#4382), so a patient policy for the background work costs the request nothing; B wins if the maintainer wants different `MaxAttempts` for the request path and the background loops. A key holds no tenant, so no tenant-qualified key is built and the reserved `default` segment does not apply.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Where the executor for session operations lives</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — A public `IMartenOperationExecutor` in `Encina.Marten/Resilience/`, next to the decorators of #764, registered by `AddEncinaMartenResilience()`; any Marten consumer (AIAct now, #842 and #847 services, DPIA history later) takes it as an optional dependency** | `MartenFailureClassification` stays internal and shared; one place for exception-to-`Left` conversion and the transient declaration; no change to the `Encina.Marten` assembly grants | A new public type in `Encina.Marten` for one first consumer |
| **B — An internal helper in `Encina.Compliance.AIAct` that copies the classification** | No change to `Encina.Marten` | The transient rules exist twice and drift; `Encina.Marten` grants `InternalsVisibleTo` to tests only, so the AIAct package cannot reuse the internal classifier |
| **C — Grant `InternalsVisibleTo Encina.Compliance.AIAct` and call `MartenFailureClassification` directly** | Reuses the classifier | Couples the assemblies; a second consumer needs another grant |

### Chosen Option: **A — A public executor in `Encina.Marten`** (recommended, pending the maintainer)

### Rationale

A wins when more than one consumer needs it (the DPIA history read has the same gap); B wins if the maintainer does not want a new public type in `Encina.Marten` before a second consumer exists. If #764's choice 3 moves the decorators to a package `Encina.Marten.Resilience`, the executor moves with them. Without `AddEncinaMartenResilience()` no executor is registered and consumers take it as `IMartenOperationExecutor? executor = null`: nothing changes (opt-in).

**Class:** Dilemma

</details>

<details>
<summary><strong>5. What the retry wraps: the append alone, or the existence check and the append together</strong></summary>

The #842 recorder already checks `AISystemEventReadModel` for the `EventId` before every append and returns success with `DuplicateEventSkipped` when it exists (`docs/plans/aiact-record-keeping-implementation-plan-842.md:330`). So the existence check is #842's, it runs on the success path too, and it is not added here. The guarantee is "at least once in the stream, exactly once in the read model": when the executor's timeout cancels the linked token while the server still commits, the next attempt's check can read "absent" and append again, and the inline projection upserts the same document id, so no constraint rejects the second event (no unique index and no fixed Marten event id exist to do it).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Wrap the recorder's whole operation (check, then append) in one executor call: each attempt repeats the check, so a lost acknowledgement is resolved by the next attempt's check; the check reads the raw `IQuerySession` inside the callback, never the decorated `IReadModelRepository` (whose `ResilientReadModelRepository` would nest a second retry on the same `marten` key: up to 3x3 attempts, failures counted twice, deadline spent twice); a unit test asserts one pipeline execution per attempt** | A duplicate needs the timeout race; no change to #842's logic | In that race the raw stream can hold two events of one use; the read model and the export (which read the read model) still count one |
| **B — Wrap only the append; the check stays outside, once** | Fewer reads | A lost acknowledgement is not resolved: the retry appends again without a check, so a duplicate event is likely, not rare |
| **C — A real guard: a fixed Marten event id per use with a unique index, so a second append fails** | Exactly-once in the stream | Changes #842's storage design (event ids and indexes) for a rare race |

### Chosen Option: **A — One executor call around check and append, raw session for the check** (recommended, pending the maintainer)

### Rationale

A wins because it needs no storage change; C wins if the maintainer requires exactly-once in the raw stream (then #842's design takes the fixed event id, and this plan only wraps it). B is the worse of the two retries.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. A failed period or page after the retries</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Retention: each period is attempted and retried on its own; a period that still fails is counted in `PeriodsFailed`, the other periods are still processed, and the cycle returns `Left(aiact.retention_failed)` (`Internal`, R4) so the hosted service logs it by code and the next cycle retries; Export: a page that still fails fails the export (`aiact.export_failed`, `Internal`) and the manifest is not written as complete** | One bad period does not block the rest; nothing is reported as done that was not; no silent skip | The cycle reports an error although most periods succeeded |
| **B — Stop at the first failed period and return the `Left`** | The cycle fails fast; the next cycle starts where the failure was | A permanently failing early period blocks every later period, which delays erasure (storage limitation, GDPR Art. 5(1)(e)) |
| **C — Skip and log** | The cycle always "succeeds" | A failed period is reported as handled: the swallowed error the rules forbid |

### Chosen Option: **A — Continue with the rest, then report the failure** (recommended, pending the maintainer)

### Rationale

A and B both satisfy the never-swallow rule; A wins when erasure must not stall behind one bad period, B wins when a failing period signals an outage that makes the other periods fail too and the loop should not hammer the database. C is excluded under both (`AGENTS.md` section 3: errors are never swallowed in background infrastructure; loops catch per iteration). The export has no such choice: a failed page fails the export.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Cancellation</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — The caller's cancellation throws `OperationCanceledException` out of the executor, is never retried and never counted by the breaker (the callback throws before the executor classifies a `Left`, as in #764 choice 8)** | The recorder, the retention loop (which ends on its stopping token) and the exporter keep treating cancellation as not an error | A host that wants a coded result catches it |
| **B — A `*.cancelled` `Left`** | No exception | Reports a cancellation as a failure and counts it |

### Chosen Option: **A — Propagate**

### Rationale

Cancellation is not an error and propagates (ADR-052, `AGENTS.md` section 3); an executor timeout, which cancels only the linked token, is declared transient and retried.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (a `PeriodicTimer` loop lets the stopping token's cancellation end the loop; cancellation is not an error); ADR-052; ADR-062 R5

</details>

<details>
<summary><strong>8. Telemetry</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Only the executor's: Polly's instruments enriched with provider, operation, error code and, with multi-tenancy on, the tenant tag, plus the retry and breaker events on the request span; AIAct adds log events by error code only** | One family of instruments, no double counting | The issue's counter and attribute names do not exist |
| **B — `aiact.marten.retry_attempts` and `aiact.retry_attempt` as in the issue** | Named for AIAct | Duplicates what Polly measures (ADR-054 D6.2) |

### Chosen Option: **A — The executor's telemetry**

### Rationale

Encina creates its own instruments only for what Polly does not measure.

**Class:** Settled
**Settled by:** ADR-055 R5; ADR-054 D4 (tenant tag only with multi-tenancy) and D6.2 (no duplicate of the library underneath)

</details>

<details>
<summary><strong>9. How the health check sees an open breaker</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — The existing read-model query of the health check goes through the executor: an open circuit returns the foundation's coded `Left` and the check is `Unhealthy`, as `DPIAHealthCheck` treats any store `Left`** | No new API; the same signal the requests see | The probe is ordinary traffic for the breaker |
| **B — Ask #742 for a breaker-state accessor** | No probe load | A new public member on `IProviderResilience`, owned by another plan |

### Chosen Option: **A — Probe through the executor**

### Rationale

`DPIAHealthCheck.cs:131-154` already maps a store `Left` to `Unhealthy`; no new contract is needed.

**Class:** Trivial
**Settled by:** `src/Encina.Compliance.DPIA/Health/DPIAHealthCheck.cs:131-154` (a store `Left` is `Unhealthy`)

</details>

---

## Implementation Phases

Five pull requests (table in the Summary). Phase 5 is spread over pull request 4 and Phase 6 is the documentation pull request.

### Phase 1: The session operation executor (PR-1)

<details>
<summary>Tasks</summary>

1. `src/Encina.Marten/Resilience/IMartenOperationExecutor.cs` (public interface): `ValueTask<Either<EncinaError, T>> ExecuteAsync<T>(string operation, Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken)`.
2. `src/Encina.Marten/Resilience/MartenOperationExecutor.cs` (public sealed; constructor `(IProviderResilience resilience)`, null-guarded): runs `action` inside `resilience.ExecuteAsync(MartenResilience.ProviderName, operation, ...)`; inside the callback an exception other than the caller's cancellation becomes a `Left` with code `marten.operation_failed` (`Internal`, R4), the exception attached, and `MartenFailureClassification.Declare` adds the transient declaration (transient `NpgsqlException`, `TimeoutException`, `IOException`; permanent otherwise); the caller's cancellation (the method's token, not the callback's linked token) throws `OperationCanceledException` out of the callback so the executor neither retries nor counts it (choice 7).
3. `MartenResilienceServiceCollectionExtensions.cs` (modified, created by #764 PR-2): `AddEncinaMartenResilience()` also registers `IMartenOperationExecutor` with `TryAddSingleton`; no second public method name.
4. Tests: unit (a fake `IProviderResilience`: success passthrough, a transient exception is retried, a permanent one is not, the last `Left` after exhaustion, cancellation throws and is not counted, an executor timeout is transient), guard (constructor, `operation` blank, `action` null), contract (the interface contract over a fake executor: a result is never an exception), integration (`[Collection(MartenCollection.Name)]`: a fault-injecting wrapper over a real session fails the first attempts with a transient exception and the third succeeds), `.github/coverage-manifest/Encina.Marten.json` rows (mechanical-fixer).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #1965, plan docs/plans/aiact-marten-resilience-implementation-plan-1965.md, Phase 1 (choices 4 and 7). The foundation (Encina.Resilience), IProviderResilience of #742 and the #764 PR-2 files (MartenFailureClassification, MartenResilienceServiceCollectionExtensions, the marker) are merged; if any is missing, stop and report.
TASK: Create IMartenOperationExecutor and MartenOperationExecutor, register the executor inside AddEncinaMartenResilience(), and write the unit, guard, contract and integration tests.
KEY RULES: opt-in (nothing changes without AddEncinaMartenResilience); the caller's cancellation throws and is never retried or counted; a Left is never turned into an exception to drive a retry; no EncinaError.Message or exception message in logs, only the code (ForLogging for exceptions); no scoped service captured by a singleton; every public constructor argument guarded; a public constructor takes only public types; time only through the executor's TimeProvider; unit tests use a fake executor, integration tests use Marten on PostgreSQL through MartenCollection; CRAP <= 10.
REFERENCE FILES: docs/plans/dpia-marten-resilience-implementation-plan-764.md, docs/plans/transport-resilience-implementation-plan-742.md, src/Encina.Marten/MartenAggregateRepository.cs, src/Encina/Recoverability/IErrorClassifier.cs
```

</details>

### Phase 2: The recorder append (PR-2)

<details>
<summary>Tasks</summary>

1. `RecordKeeping/MartenAIEventRecorder.cs` (modified, created by #842): the constructor gains `IMartenOperationExecutor? executor = null`; the append of `UsageStarted` and `UsageCompleted` goes through `executor.ExecuteAsync("aiact.record_event", ...)` when present; the callback is #842's own check-then-append (it already returns success and logs `DuplicateEventSkipped` when the `EventId` exists), reading through the raw `IQuerySession`, never the decorated `IReadModelRepository` (choice 5); the constructor change (one optional parameter) gets its guard case; with no executor the code path is #842's own.
2. The outcome mapping: after the retries the store `Left` is returned with its own code and category (`marten.*`, `Internal`, R4; the foundation's open-circuit `Left`, `Unavailable`, R7) and the pipeline wraps it as #842 defines `aiact.record_keeping_unavailable`, so no code carries two categories; `RecordingFailureMode.FailClosed` denies the request, `FailOpen` logs and proceeds (the explicit, logged opt-out); a failed `UsageCompleted` append is logged at error level and counted, never swallowed (the rule of #842).
3. Tests: unit (fake executor and mocked session: success, transient then success, exhausted, circuit open, a duplicate skipped by the check, the check failing, both failure modes, cancellation, and one pipeline execution per attempt, so no nested retry), guard (the recorder constructor with the new parameter, `RecordKeeping/MartenAIEventRecorderResilienceGuardTests.cs`), contract (`MartenAIEventRecorderResilienceContractTests.cs`: fail closed in `Block` mode, `FailOpen` proceeds), integration (a fault injector at the session seam: after a lost acknowledgement the read model holds one document; the stream may hold a second event only in the timeout race, which the test documents); manifest rows. PR-2 files (8): recorder (modified), unit, guard, contract and integration tests, one test double, the manifest, the `Encina.ContractTests.csproj` reference.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #1965, plan docs/plans/aiact-marten-resilience-implementation-plan-1965.md, Phase 2 (choices 5 and 7). #842 (record keeping) and PR-1 of this plan are merged; if the recorder is missing, stop and report.
TASK: Route the recorder's appends through the executor with the existence check and the failure mapping of the Tasks, with unit and integration tests.
KEY RULES: fail closed in Block mode (an exhausted retry or an open circuit denies the request), FailOpen is the explicit logged opt-out; the check runs only after a failed attempt; the success path makes no extra call; no scoped service in a singleton; the executor is an optional constructor dependency (null means #842's own behavior); error codes and categories as ADR-062 (store failure Internal, open circuit Unavailable); no EncinaError.Message in logs.
REFERENCE FILES: docs/plans/aiact-record-keeping-implementation-plan-842.md, src/Encina.Marten/Resilience/MartenOperationExecutor.cs (after PR-1), tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs
```

</details>

### Phase 3: Retention, export and the history read (PR-3)

<details>
<summary>Tasks</summary>

1. `RecordKeeping/CryptoShredAILogRetentionPolicy.cs` (modified, created by #842): each period's read and its `DeleteSubjectKeysAsync` call run as one executor operation (`aiact.retention_period`); a failed period increments `PeriodsFailed`, is logged by code, the loop continues with the next period, and the method returns `Left(aiact.retention_failed)` after the last one when any failed (choice 6); a legal-hold lookup that fails still defers the period (fail closed), unchanged.
2. `RecordKeeping/RetentionPolicyResult.cs` (modified): `int PeriodsFailed`; `PublicAPI.Unshipped.txt` line.
3. `RecordKeeping/JsonLinesConformityLogExporter.cs` (modified): each page read is an executor operation (`aiact.export_page`); a page that still fails fails the export with `aiact.export_failed` and the manifest is not completed.
4. `Services/DefaultAISystemService.cs` (modified, created by #847): `GetSystemHistoryAsync`, which reads the event stream through `IDocumentSession`, goes through the executor (`aiact.system_history`) and returns the `Left` unchanged.
5. Tests: unit (a fake executor: a period fails permanently while others succeed, a page fails permanently, a transient failure then success, the history read, cancellation ends the loop), guard (the changed constructors of the retention policy, the exporter and `DefaultAISystemService` with the optional executor parameter), contract (a failed period is never reported as done; an incomplete export has no completed manifest), integration (one period's key deletion fails then succeeds, the export retries a page); manifest rows.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #1965, plan docs/plans/aiact-marten-resilience-implementation-plan-1965.md, Phase 3 (choices 6 and 7). #842, #847 and PR-1 are merged.
TASK: Wrap each retention period, each export page and the system history read in the executor, add PeriodsFailed and map the outcomes as in the Tasks, with tests.
KEY RULES: no error is swallowed (the cycle processes every period, then returns the Left); the background loop catches per iteration and keeps running, and the stopping token ends it; cancellation is never a Left; unit tests use a fake executor, integration tests use MartenCollection with a fault injector; PublicAPI.Unshipped.txt for the new member; CRAP <= 10 (extract the per-period operation into a small method).
REFERENCE FILES: docs/plans/aiact-record-keeping-implementation-plan-842.md, docs/plans/aiact-marten-event-sourcing-implementation-plan-847.md, src/Encina.Compliance.DPIA/DPIAReviewReminderService.cs
```

</details>

### Phase 4: Health check, cross-cutting integration and the aggregate end-to-end test (PR-4)

<details>
<summary>Tasks</summary>

1. `RecordKeeping/Health/AIActRecordKeepingHealthCheck.cs` (modified, created by #842): the read-model probe goes through the executor when present (choice 9); an open circuit or an exhausted retry is `Unhealthy` by error code; the existing `Degraded` rule for failed `UsageCompleted` appends is unchanged.
2. `tests/Encina.IntegrationTests/Compliance/AIAct/AIActResilienceIntegrationTests.cs` (new, `[Collection(MartenCollection.Name)]`): `AddEncinaAIAct` with `AddEncinaMartenResilience()` over real Marten and a fault injector at the repository seam: a transient failure while registering a system is retried and the system exists once; in `Block` mode the pipeline denies after the last attempt with the store error, not "system not registered".
3. DI test (`ValidateOnBuild`, `ValidateScopes`): `AddEncinaMartenResilience()` before and after `AddEncinaAIAct`, and `AddAIActRecordKeeping`, resolves the recorder with and without the executor.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina issue #1965, plan docs/plans/aiact-marten-resilience-implementation-plan-1965.md, Phase 4 (choice 9). PR-1 to PR-3 are merged.
TASK: Route the health probe through the executor and write the end-to-end and DI tests of the Tasks.
KEY RULES: collection fixtures only (MartenCollection, never IClassFixture); a fault injector at the repository seam, not a stopped container; FakeTimeProvider, never Thread.Sleep; assert codes and categories, never messages; Block mode denies on a store failure.
REFERENCE FILES: src/Encina.Compliance.DPIA/Health/DPIAHealthCheck.cs, docs/plans/dpia-marten-resilience-implementation-plan-764.md (Phase 4), tests/Encina.IntegrationTests/Compliance/DPIA/
```

</details>

### Phase 5: Observability (PR-4)

<details>
<summary>Tasks</summary>

1. No instrument and no span attribute is created (choice 8).
2. `Diagnostics/AIActResilienceLogMessages.cs` (`[LoggerMessage]` source generator): six events packed without gaps: append retries exhausted (error), circuit open on append (warning), retention period failed after retries (error), retention cycle ended with failed periods (error), export page failed after retries (error), history read failed (warning); error code and counts only, exceptions through `ForLogging()`; the duplicate case is #842's own `DuplicateEventSkipped`, not repeated here. EventIds: 53104-53109 of the new block `ComplianceAIActExtended` (53050-53149) in the Security and compliance zone, assigned by the orchestrator and checked free; this PR adds its claims row to `docs/engineering/eventid-block-registry.md` and the architecture-test map row (the block range itself is registered by the first plan of the family to land).

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Encina issue #1965, plan docs/plans/aiact-marten-resilience-implementation-plan-1965.md, Phase 5. The ids are confirmed by the orchestrator before this phase; never invent a range.
TASK: Add the six log messages and their test.
KEY RULES: ADR-021 (registered range, packed ids, XML line "Event IDs: a-b (see EventIdRanges.X)"); error code or exception type only, never EncinaError.Message; run EncinaEventIdAllocationTests and EventIdRegistryAgreementTests.
REFERENCE FILES: src/Encina.Compliance.AIAct/Diagnostics/AIActLogMessages.cs, docs/engineering/eventid-block-registry.md, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

### Phase 6: Documentation and finalization (PR-5)

<details>
<summary>Tasks</summary>

1. XML documentation with an example on `IMartenOperationExecutor`; `docs-writer`: a resilience section in the record-keeping page of #842 (what is retried, what the pipeline does in `Block` and `FailOpen` on a store failure, how to tune: `ForProvider("marten", ...)`), the executor in the Marten resilience page of #764, the AIAct and Marten READMEs.
2. `changelog.d/1965-aiact-marten-resilience.added.md` through `mechanical-fixer`.
3. Verification: `dotnet build --configuration Release` with zero warnings, `dotnet test` for the five flags of the touched packages, per-flag measurement and `coverage-report.cs --check-justifications` (`AGENTS.md` section 9).

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Encina issue #1965, plan docs/plans/aiact-marten-resilience-implementation-plan-1965.md, Phase 6 (PR-5).
TASK: Finish XML docs, hand pages to docs-writer and the fragment to mechanical-fixer, run the verification commands.
KEY RULES: documentation never types coverage figures by hand (covref markers); no client application is named; English only; state the limits: only operations through the executor and the closed repository registrations are covered.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, docs/features/marten-resilience.md (after #764), changelog.d/README.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Relevance |
|--------|-----------|
| Regulation (EU) 2024/1689 Art. 12, Art. 19(1), Art. 26(6) | The per-use log must be complete and kept; a transient failure must not lose a record or report one that was not made |
| ADR-055 R3, R5, R7 | One options model, Polly's instruments, decorators over the provider registry |
| ADR-019, ADR-027, ADR-029 | Marten for compliance modules, event-store operations, the classification contract |
| ADR-052, ADR-062 R4, R5, R7 | Cancellation, store failures `Internal`, cancelled, open circuit `Unavailable` |
| ADR-054 D4, D6.2 | Tenant tag only with multi-tenancy; no duplicate instrumentation |
| `AGENTS.md` section 3 | Fail closed, errors never swallowed in background infrastructure, loops catch per iteration |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `IProviderResilience` (planned by #742), `Encina.Resilience` (#4380) | `src/Encina.Resilience/` (not on `main`) | The executor's engine |
| Repository decorators, `MartenFailureClassification`, `AddEncinaMartenResilience()` (planned by #764) | `src/Encina.Marten/Resilience/` | Cover #847's aggregates; the executor extends the same folder and registration |
| `MartenAIEventRecorder`, retention policy, exporter, health check (planned by #842) | `src/Encina.Compliance.AIAct/RecordKeeping/` | The seams wrapped |
| `DefaultAISystemService.GetSystemHistoryAsync` (planned by #847) | `src/Encina.Compliance.AIAct/Services/` | The history read wrapped |
| `ClassifyDeclaredTransience`, `OutboundErrorMetadataKeys.Transient` | `src/Encina/Recoverability/IErrorClassifier.cs:193`, `OutboundErrorMetadataKeys.cs:9` | The transience declaration |
| `DPIAHealthCheck` | `src/Encina.Compliance.DPIA/Health/DPIAHealthCheck.cs:131-154` | The health pattern |
| `MartenCollection`, `MartenFixture` | `tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs:112` | Integration collection |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Compliance.AIAct` (log messages of this plan) | 53104-53109 (6 ids) | New block `ComplianceAIActExtended` = (53050, 53149), decided by the orchestrator and grep-verified free; #836 holds 53050-53063, #837 53064-53077, #839 53078-53091, #844 53092-53103. `ComplianceAIAct` 9500-9599 has no free id and nothing below 10000 is assignable (5958 is claimed by the #2616 plan). PR-4 adds the claims row to `docs/engineering/eventid-block-registry.md` |
| `Encina.Marten` | none | The executor logs nothing of its own; its retries are the foundation's telemetry |

### Estimated File Count

| PR | Files | Content |
|----|-------|---------|
| PR-1 | 8 | `IMartenOperationExecutor.cs`, `MartenOperationExecutor.cs`, `MartenResilienceServiceCollectionExtensions.cs` (modified), `Encina.Marten.json`, unit, guard, contract and integration test files |
| PR-2 | 8 | `MartenAIEventRecorder.cs` (modified), unit, guard, contract and integration test files, one test double, `Encina.Compliance.AIAct.json`, `Encina.ContractTests.csproj` |
| PR-3 | 13 | `CryptoShredAILogRetentionPolicy.cs`, `JsonLinesConformityLogExporter.cs`, `RetentionPolicyResult.cs`, `DefaultAISystemService.cs` (all modified), `PublicAPI.Unshipped.txt`, three unit test files, one guard test file (`MartenExecutorConstructorGuardTests.cs`: the three changed constructors, retention, exporter and service), two contract test files, one integration test file, manifest |
| PR-4 | 11 | `AIActRecordKeepingHealthCheck.cs` (modified), `AIActResilienceLogMessages.cs`, `EncinaEventIdAllocationTests.cs` (modified), `eventid-block-registry.md` (claims row), DI test, health unit test (modified), `AIActResilienceIntegrationTests.cs`, the load and the benchmark `.md` justifications, manifest (11 files; 13 when it also registers the block range in `EventIdRanges.cs` and the core `PublicAPI.Unshipped.txt`) |
| PR-5 | 4 | the three documentation pages or READMEs and the changelog fragment |

Each pull request is at most 15 files and 1,500 lines (counted by file name: `PublicAPI` appears in PR-3 only because `RetentionPolicyResult` gains a public member; the changed constructors of the recorder, the retention policy, the exporter and `DefaultAISystemService` each gain the optional executor parameter and a guard case in a guard file of the same PR, as #3798 requires; the load and benchmark `.md` justifications the issue's test matrix asks for are in PR-4). Implementers of changed interfaces: none (`IMartenOperationExecutor` is new, the recorder, retention policy, exporter and service keep their interfaces). `new MartenOperationExecutor` sites are the registration and the tests; `new MartenAIEventRecorder` sites are the registration and the tests of #842.

Per-file coverage targets (all files are created by sibling plans that are not on `main`, so no row exists on `origin/main`; each target is set by the PR that adds its tests and never lowers a row a sibling plan set; a guard target needs its guard test in the same PR):

| File | Unit | Guard | Contract | Integration | Justification |
|------|------|-------|----------|-------------|---------------|
| `Encina.Marten/Resilience/MartenOperationExecutor.cs` (PR-1) | 90 | 30 | 40 | 60 | A fake executor drives retry, exhaustion, permanence and cancellation; guard covers the constructor and the `operation` and `action` checks; the contract class asserts a result is never an exception; the fault injector reaches the real retry on PostgreSQL |
| `Encina.Marten/Resilience/MartenResilienceServiceCollectionExtensions.cs` (PR-1, modified; the row comes from #764 PR-2: unit 92, guard 30 in its plan) | 92 | 30 | 0 | 0 | The registration of the executor is one more line covered by the DI test; the numbers stay at the #764 plan's |
| `RecordKeeping/MartenAIEventRecorder.cs` (PR-2) | 90 | 30 | 40 | 60 | Every outcome of choice 5 and both failure modes by mocks; the contract class asserts fail closed in `Block` mode; the integration test proves one read-model document after a lost acknowledgement (the raw stream can hold a second event only in the timeout race) |
| `RecordKeeping/CryptoShredAILogRetentionPolicy.cs` (PR-3) | 90 | 30 | 40 | 50 | Per-period failure paths with a fake executor; the contract class asserts a failed period is never reported as done; one integration cycle |
| `RecordKeeping/JsonLinesConformityLogExporter.cs` (PR-3) | 90 | 30 | 40 | 50 | Page failure paths; the contract class asserts an incomplete export has no completed manifest; one integration export |
| `RecordKeeping/Health/AIActRecordKeepingHealthCheck.cs` (PR-4) | 95 | 20 | 0 | 0 | Healthy, degraded, open-circuit and exhausted paths with mocks; `IHealthCheck` is a BCL interface |
| `Diagnostics/AIActResilienceLogMessages.cs` (PR-4) | 0 | 0 | 0 | 0 | Source-generated `[LoggerMessage]` partial methods: no executable line a test can cover; the log assertions are part of the recorder tests |

The CRAP of each added method is at most 10: the executor keeps one method per outcome, and the retention loop extracts the per-period operation.

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina (pre-1.0, .NET 10, C# 14). Issue #1965: resilience for the Marten operations of Encina.Compliance.AIAct (ADR-055 R7). AGENTS.md rules apply: ROP, fail closed, errors never swallowed in background infrastructure, cancellation never a Left, no EncinaError.Message in logs, no InMemory store for event-sourced compliance modules. #764 owns the repository decorators; #742 owns IProviderResilience; #842 and #847 own the seams wrapped here.

IMPLEMENTATION OVERVIEW: (1) IMartenOperationExecutor in Encina.Marten, registered by AddEncinaMartenResilience(); (2) the recorder append through the executor with an existence check before a repeat; (3) retention per period, export per page, system history read; (4) health probe through the executor, end-to-end test for #847's aggregates, six log messages; (5) documentation and changelog fragment.

KEY PATTERNS: one provider key "marten" and one options model (ForProvider("marten", ...)); opt-in, an optional constructor dependency that is null without resilience; a transient exception becomes a Left declared transient and retried, a permanent one is not; the caller's cancellation throws and is never counted; a failed period or page is reported, never skipped; Block mode denies on an exhausted retry or an open circuit and FailOpen is the explicit logged opt-out; error categories per ADR-062 (store failure Internal, open circuit Unavailable); collection fixtures and fault injectors at the seam in integration tests; specialists for changelog, manifest and documentation.

REFERENCE FILES: docs/architecture/adr/055-resilience-family.md, docs/plans/dpia-marten-resilience-implementation-plan-764.md, docs/plans/transport-resilience-implementation-plan-742.md, docs/plans/aiact-record-keeping-implementation-plan-842.md, docs/plans/aiact-marten-event-sourcing-implementation-plan-847.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | No read is added; the registry cache of #847 sits above the decorators |
| 2 | OpenTelemetry | ✅ | The executor's Polly instruments and span events with provider and operation, tenant tag only with multi-tenancy (ADR-054 D4); the AIAct package creates no instrument (choice 8) |
| 3 | Structured Logging | ✅ | Phase 5: six `[LoggerMessage]` events by error code and counts, ids confirmed by the orchestrator |
| 4 | Health Checks | ✅ | Phase 4: the record-keeping probe goes through the executor, so an open circuit is `Unhealthy` (choice 9) |
| 5 | Validation | ✅ | Guards on the executor and the optional parameter; the retry settings are validated by #742's options validator, not here |
| 6 | Resilience | ✅ | This is the capability: retry, timeout and breaker around the session operations, decorators for the repositories |
| 7 | Distributed Locks | ❌ | No new shared state; the retention loop's multi-instance lock is #842's (`encina:aiact:log-retention`) |
| 8 | Transactions | ❌ | A retried unit is one `SaveChanges`; #842's check-then-append makes a repeat append idempotent in the read model; no cross-operation transaction exists |
| 9 | Idempotency | ✅ | #842's `EventId` check-then-append (choice 5) keeps the read model at one document per use and the expected-version appends of #764 protect the aggregates; the raw log stream is at least once, because in the timeout race a second event can be appended |
| 10 | Multi-Tenancy | ❌ | No tenant handling changes; the breaker key is the provider name, so no tenant-qualified key is built and the reserved `default` segment does not apply; telemetry carries the tenant tag only with multi-tenancy |
| 11 | Module Isolation | ❌ | The executor serves every Marten module the same way; module scoping is #846 |
| 12 | Audit Trail | ❌ | No new auditable action: a retry is not a compliance event and the log of uses is #842's own |

---

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|--------------|-------|--------|
| #4380 foundation, #742 PR-1 (`IProviderResilience`) | Plans on `main`, issues open | PR-1 needs them |
| #764 PR-2 (decorators, `MartenFailureClassification`, `AddEncinaMartenResilience()`) | Plan on `main`, issue open | PR-1 extends its registration; the aggregate end-to-end test of PR-4 needs the decorators |
| #847 AIAct on Marten (the issue's blocker) | Open, plan on `main` | PR-3 (history read) and PR-4 (aggregate test) need its services |
| #842 record keeping | Open, plan on `main` | PR-2 to PR-4 need the recorder, retention policy, exporter and health check |
| Event ids 53104-53109 | Assigned by the orchestrator; the block is registered by the first plan of the family to land | PR-4 |
| Finding for #842 (open), no work here | Its plan builds the bucket stream id from `aiact-log:{tenant or "-"}:{systemId}:{yyyy-MM-dd}`: `-` for no tenant collides with a tenant whose id is `-`, the colon-joined parts are not injective when an id contains a colon, and the convention differs from the reserved `default` tenant segment | The existence check of choice 5 relies on `EventId`, not on the stream id, so this plan is unaffected; the owner of #842 should make the id injective before its worker is briefed |

---

## Next Steps

1. Commit this plan, open its pull request and link it from #1965.
2. When #1965 is picked up, re-check the choices against today's code, #764's answers (its choices 3 and 9) and the state of #842 and #847, then ask the maintainer the Dilemmas (choices 3, 4 and 5).
3. Brief PR-1 as soon as #742 PR-1 and #764 PR-2 are merged, then PR-2 to PR-4 after #842, then PR-5.
