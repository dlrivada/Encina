# Implementation Plan: Observability-resilience correlation in `Encina.Resilience`

> **Issue**: [#143](https://github.com/dlrivada/Encina/issues/143)
> **Type**: Feature (ADR-055 R5, ADR-054)
> **Complexity**: Medium (4 phases, no database providers, 4 pull requests)
> **Estimated Scope**: ~300-400 lines of production code and ~700-900 lines of tests and benchmarks

---

## Summary

Correlate every resilience event of a request with its trace: a retry attempt, a circuit-breaker state change, a timeout, a hedged attempt, a fallback or a rejection appears as an event on the span of that request, and Polly's `resilience.polly.*` measurements carry the request type, the error code and the tenant.

The issue text predates [ADR-055](../architecture/adr/055-resilience-family.md) and has to be read through it:

- The public `ResilienceActivityEnricher` and `ResilienceMetrics` classes, the `encina.resilience.retry.*` and `circuit_breaker.*` instruments and the four `AddEncinaOpenTelemetry` switches are not built (choices 4 and 5).
- The engine is the planned `Encina.Resilience` package ([#4380](https://github.com/dlrivada/Encina/issues/4380), plan [resilience-foundation](resilience-foundation-implementation-plan-4380.md)), which removes `Encina.Polly` and `Encina.Extensions.Resilience` and states that "this plan creates no instrument".
- The merged #4380 plan already records an owner for this telemetry, and it is #728, not #143. Its ownership table says "The `Meter` and `ActivitySource` holder, the telemetry enricher | #728 (plan on main) | this plan creates no instrument"; the row of the project, compiler and hooks lists #728 among their users; its cross-cutting matrix defers OpenTelemetry to "#728 (R5)"; and its Phase 8 says "the per-call allocation benchmark is #728 R5".
- The [#728 plan](resilience-telemetry-implementation-plan-728.md) creates the shared names (`ResilienceTelemetry` in core, its Design Choice 1) but its phases instrument only the two packages that #4380 removes: none of them wires the new engine. Whether #143 or #728 does that wiring is choice 1. The rest of this plan describes the work under the recommended option A, which changes the owner that #4380 records.

What exists today (read on `origin/main` at `0fd4471b2`):

- `src/Encina.Resilience` does not exist, and neither does `src/Encina/Diagnostics/ResilienceTelemetry.cs`.
- `src/Encina.Polly/Diagnostics/RetryTelemetry.cs` starts an `Encina.Retry` activity; the breaker callbacks only log.
- `Polly.Core` 8.6.6 exposes `Polly.Telemetry.TelemetryListener` (`Write<TResult,TArgs>(in TelemetryEventArguments<TResult,TArgs>)`); `Polly.Extensions` 8.7.0 exposes `Polly.Telemetry.MeteringEnricher`, `TelemetryOptions` (`TelemetryListeners`, `MeteringEnrichers`, `LoggerFactory`) and `ConfigureTelemetry`.

- **Affected packages**: `Encina.Resilience` (planned), `Encina` core (`ResilienceTelemetry` additions).
- **Provider category**: Resilience and Observability (AGENTS.md section 5). No database, caching, transport, lock or validation matrix applies.
- **Prerequisites**: #4380 PR-1 to PR-4 merged; #728 PR-1a (the shared names) merged; the #2676 helper `TenantTelemetry` merged or created here if still absent.

---

## Design Choices

<details>
<summary><strong>1. What #143 delivers after #728 and #4380</strong></summary>

#728 covers retry, breaker and rejection telemetry in the packages that exist today. #4380 deletes those packages. #143 asks for trace correlation and also for timeout information, which the #728 plan only reaches through `StandardResiliencePipelineBehavior`.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) #143 wires correlation into `Encina.Resilience` (spans, events, enricher, allocation benchmark); #728 keeps the names, the Encina-owned instruments and the current packages** | The wiring has an explicit plan with files and targets; timeout, hedging and fallback are covered once | Changes the owner the merged #4380 plan records (its ownership table and Phase 8 name #728), so that plan needs an amendment; two issues touch the same names |
| **B) Keep the owner #4380 records: re-target #728 to `Encina.Resilience` and close #143 as covered** | Matches the merged #4380 plan; one owner for all resilience telemetry | The merged #728 plan has to be rewritten; the telemetry of the current packages is dropped |
| **C) #143 adds only the timeout, hedging and fallback events** | Smallest | Retry and breaker events in the new engine have no owner |

### Chosen Option: **A — #143 wires the new engine** (recommended, pending the maintainer)

### Rationale

- A wins when #728 ships before `Encina.Resilience` exists and operators need correlation in both. B wins if the maintainer wants the merged #4380 ownership to stand and prefers never to instrument the packages that are going to be deleted. C wins if #4380 takes over the retry and breaker events itself.
- Phases 1 to 4 assume A. Under B the same phases, the benchmark included, move to #728 unchanged.
- **Class**: Dilemma.

</details>

<details>
<summary><strong>2. How Polly events reach the span</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One internal `TelemetryListener` set in `TelemetryOptions.TelemetryListeners` by the pipeline compiler** | One place for every strategy, including the ones that #136, #137, #145 and #335 add later; no capability can forget it | Attributes come from the generic Polly event arguments, matched by type |
| **B) `OnRetry`, `OnOpened`, `OnTimeout` callbacks inside each strategy factory** | Typed arguments per strategy | Every sibling plan and every user-written strategy must remember to add them; the callbacks compete with user callbacks |

### Chosen Option: **A — One listener** (recommended, pending the maintainer)

### Rationale

- A wins when strategies are added by several plans and by users (ADR-055 R2 says a user strategy is a Polly strategy). B wins if an attribute is needed that Polly's event arguments do not carry.
- Each rejection is recorded once. Rate-limiter, bulkhead and timeout rejections are Polly events (`OnRateLimiterRejected`, `OnTimeout`), recorded by the listener or the strategy callback. The behavior adds an event only for the outcomes Polly does not report: a call refused by an open circuit (`encina.circuitbreaker.open`) and an unavailable pipeline (`encina.resilience.pipeline_unavailable`), told apart by error code. This holds under either option.
- **Class**: Dilemma.

</details>

<details>
<summary><strong>3. Names of the new span-event attributes</strong></summary>

The #728 plan defines `resilience.policy`, `resilience.outcome` and `resilience.retry_attempt`. The issue also asks for the retry delay, the breaker state and the timeout duration. These names are public once shipped.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The issue's names next to the #728 keys: `resilience.retry.delay_ms`, `resilience.circuit_breaker.state`, `resilience.timeout.duration_ms`** | Answers "why was it slow" directly; matches the issue | Unit in the name; mixes `retry.` namespacing with the #728 `retry_attempt` key |
| **B) Unit-free keys with seconds as values: `resilience.retry.delay`, `resilience.circuit_breaker.state`, `resilience.timeout.duration`** | Follows the OpenTelemetry habit of no unit suffix | A reader must know the unit |
| **C) Only the #728 keys** | Nothing new to maintain | Delay and timeout values are invisible on the trace |

### Chosen Option: **A — The issue's names** (recommended, pending the maintainer)

### Rationale

- Counter-argument to A: ADR-054 settled point 4 asks for seconds and no unit in the name. That rule is stated for instrument names, not attributes, but it favors B on consistency.
- A wins when the reader is a developer debugging one trace. B wins when the maintainer wants one naming style across all Encina attributes. C wins if the `resilience.polly.*` metrics are enough.
- If #728 lands with other spellings, the keys follow the constants of `ResilienceTelemetry`.
- **Class**: Dilemma.

</details>

<details>
<summary><strong>4. No activation switches</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No switch; the application subscribes with `AddSource` and `AddMeter` (already done by `WithEncina()` after #728)** | No dead options | None |
| **B) `EnrichWithResilience`, `RecordRetryAttempts`, `RecordCircuitBreakerEvents`, `RecordTimeouts`** | As written in the issue | Ruled out by the ADR |

### Chosen Option: **A — No switch**

### Rationale

- The ADR names this issue and removes its switches.
- **Class**: Settled
- **Settled by**: ADR-055 settled points ("the enrichment switches proposed in #143 are out"); #2277; maintainer decision of 2026-10-16 on #728.

</details>

<details>
<summary><strong>5. No own retry or breaker instruments, no public enricher classes</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Enrich Polly's instruments with an internal `MeteringEnricher`; the listener and enricher are internal** | One metric family; no public surface to keep | The issue's class names do not appear |
| **B) The issue's `ResilienceMetrics` counters and public `ResilienceActivityEnricher`** | Full control of names | Duplicates what Polly already measures |

### Chosen Option: **A — Enrich Polly, add no instrument**

### Rationale

- Retry attempts, breaker transitions and delays are native Polly events and durations.
- **Class**: Settled
- **Settled by**: ADR-055 R5 (Encina instruments only for what Polly does not measure; emitting both families is rejected) and ADR-054 D6.2.

</details>

<details>
<summary><strong>6. Content rules for tags: error code only, tenant only when on, no Polly logger</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Error code or exception type; tenant through `TenantTelemetry` only when `MultiTenancyMarker` is registered; `TelemetryOptions.LoggerFactory` left at its default, `NullLoggerFactory.Instance`** | No personal data or message text leaves the process | Polly's own log lines are not available |
| **B) The exception message and Polly's logger** | More detail | Breaks the message rule |

### Chosen Option: **A — Codes only**

### Rationale

- A test asserts that no tag value contains an error or exception message.
- **Class**: Settled
- **Settled by**: AGENTS.md section 3 (`EncinaError.Message` rule); ADR-054 settled point 2 and D4; ADR-055 R5.

</details>

<details>
<summary><strong>7. Which span receives the events</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A span from `ActivitySource("Encina.Resilience")` started by the behavior, carried in a `ResiliencePropertyKey<Activity>` of the `ResilienceContext`; the listener writes only to that span** | Events never land on a span Encina does not own; no cost without a listener | Extra spans per resilient request when subscribed (choice 8) |
| **B) `Activity.Current`, whatever it is** | No extra span | Writes on a caller's or library's span when the source is not subscribed |

### Chosen Option: **A — The Encina span**

### Rationale

- The ADR asks for Encina spans from that source; a request type with no policy compiles no pipeline and starts no span.
- **Class**: Settled
- **Settled by**: ADR-055 R5 ("plus Encina spans" from `ActivitySource("Encina.Resilience")`); ADR-054 settled point 7.

</details>

<details>
<summary><strong>8. Span ownership between the two behaviors</strong></summary>

#4380 has two behaviors, admission and resilience, with other pipeline stages between them, and each runs its own pipeline.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Each behavior that has a pipeline for the request type owns its own span and puts it in the `ResilienceContext` it executes; a behavior without a pipeline starts none** | No state shared across behaviors; each span's lifetime matches one execution | A request with both pipelines gets two spans from the source, told apart by an attribute with the stage |
| **B) One span per request: the admission behavior starts and completes it, and the resilience behavior reuses it through a scoped holder** | One span to read per request | Shared scoped state; the span also covers the stages in between; the resilience behavior must start it when there is no admission pipeline |

### Chosen Option: **A — One span per behavior** (recommended, pending the maintainer)

### Rationale

- A wins when the pipelines stay independent and nested dispatches must not share state. B wins when the reader wants every resilience event of a request on a single span.
- **Class**: Dilemma.

</details>

---

## Implementation Phases

| PR | Phases | Content | Files |
|----|--------|---------|-------|
| 1 | 1 (task 1) | Attribute keys and event helpers in core, with `PublicAPI`, manifest, unit, guard and contract tests | at most 7, about 300 lines |
| 2 | 1 (tasks 2 to 4), 2 | Listener, enricher, configuration extension, property key, compiler wiring, DI; `PublicAPI`, manifest, unit, guard and registration tests | at most 14, about 700 lines |
| 3 | 3 | The two behaviors own their spans, gate the tenant and record the unreported rejections; `PublicAPI`, manifest, unit, guard and integration tests; changelog fragment | at most 10, about 500 lines |
| 4 | 4 | Benchmark project and documentation | at most 8, about 300 lines |

### Phase 1: Names and Listener

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina/Diagnostics/ResilienceTelemetry.cs` (modify; created by #728): add the attribute keys of choice 3 and reuse the helpers #728 Phase 1 creates in the same class (`AddRetryEvent`, `AddBreakerStateEvent`, `AddRejectionEvent`). Add only what is missing: the retry delay on `AddRetryEvent` (the signature changes, pre-1.0, no overload kept) and the new `AddTimeoutEvent`, `AddHedgingEvent` and `AddFallbackEvent`, each with at most seven parameters and a no-op for a null activity. Add the lines to `PublicAPI.Unshipped.txt`. Under #728 Design Choice 1 option C the class lives in `Encina.Resilience` and the same edit applies there.
2. `src/Encina.Resilience/Telemetry/ResilienceTelemetryListener.cs` (`internal sealed class : Polly.Telemetry.TelemetryListener`): reads the span from the context property; returns at once when it is null; maps the Polly events `OnRetry`, `OnCircuitOpened`, `OnCircuitClosed`, `OnCircuitHalfOpened`, `OnTimeout`, `OnHedging`, `OnFallback` and `OnRateLimiterRejected` through small per-family methods (CRAP at most 10). Verify each event name and argument type against the installed Polly before mapping.
3. `src/Encina.Resilience/Telemetry/ResilienceMeteringEnricher.cs` (`internal sealed class : MeteringEnricher`): request type, error code of a `Left` or exception type, tenant through `TenantTelemetry.ValueFor` (create the helper only if #2676 has not merged, following its plan).
4. `src/Encina.Resilience/Telemetry/ResilienceTelemetryConfiguration.cs` (`internal static class`): `ConfigureEncinaTelemetry<T>(this ResiliencePipelineBuilder<T> builder, ResilienceTelemetryListener listener, ResilienceMeteringEnricher enricher)`, `TelemetryOptions.LoggerFactory` left at its default. The `ResiliencePropertyKey<Activity>` for the span is added to `src/Encina.Resilience/ResiliencePropertyKeys.cs`, where #4380 declares the property keys, with its `PublicAPI.Unshipped.txt` line.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina issue #143, plan docs/plans/resilience-correlation-implementation-plan-143.md. Needs #4380 PR-1 to PR-4 and #728 PR-1a merged. ADR-055 R5, ADR-054 D4.
TASK: PR-1: add the attribute keys to ResilienceTelemetry, extend its #728 event helpers and add only the timeout, hedging and fallback ones. PR-2: the internal listener, enricher and configuration extension in src/Encina.Resilience/Telemetry and the span property key in ResiliencePropertyKeys.cs.
KEY RULES: no instrument is created; no activation switch; tags carry request type, error code or exception type, policy, attempt, delay, state, timeout and tenant (only when multi-tenancy is on), never a message; nothing allocates when the context carries no span; XML docs on public members; PublicAPI lines through mechanical-fixer; confirm the Polly member names in the installed package.
REFERENCE FILES: docs/architecture/adr/055-resilience-family.md, docs/plans/resilience-telemetry-implementation-plan-728.md, docs/plans/resilience-foundation-implementation-plan-4380.md, docs/plans/tenant-telemetry-tag-implementation-plan-2676.md
```

</details>

### Phase 2: Compiler Wiring

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Resilience/ResiliencePipelineCompiler.cs` (modify): call `ConfigureEncinaTelemetry` on both builders (admission and resilience) before the strategy factories run.
2. `src/Encina.Resilience/ResilienceServiceCollectionExtensions.cs` (modify): register the listener and enricher with `TryAddSingleton`; the marker is optional (`MultiTenancyMarker?`). The DI test builds with `ValidateOnBuild` and `ValidateScopes`, with and without `AddEncinaTenancy`.
3. Manifest entries for the new files through `mechanical-fixer`, with the targets of the Research table.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Phase 1 types exist. The compiler of #4380 builds one admission and one resilience pipeline per request type.
TASK: Wire the telemetry configuration into both builders and register the two singletons.
KEY RULES: the pipeline is compiled once; the per-request values come from ResilienceContext properties, never from closures over a request; a missing marker means no tenant tag; guard tests for every public parameter go to Encina.GuardTests.
REFERENCE FILES: src/Encina.Resilience/ResiliencePipelineCompiler.cs, src/Encina.Resilience/ResiliencePropertyKeys.cs, src/Encina.Tenancy/ServiceCollectionExtensions.cs
```

</details>

### Phase 3: Behaviors, Rejections and End-to-End Tests

<details>
<summary><strong>Tasks</strong></summary>

1. `AdmissionPipelineBehavior.cs` and `ResiliencePipelineBehavior.cs` (modify): each gains an optional trailing constructor parameter `MultiTenancyMarker? multiTenancy = null` (with `PublicAPI.Unshipped.txt` lines and, in `Encina.GuardTests`, a test that a null marker is valid and yields no tenant tag). Each starts its own span (choice 8) with `ResilienceTelemetry.StartRequestSpan`, passing `TenantTelemetry.ValueFor(context, multiTenancy is not null)` and never the raw `TenantId` (#728 gates on a non-null id only), puts it in the context, and completes it with the success flag and error code. It adds a rejection event only for the outcomes Polly does not report (choice 2). A `Left` stays a `Left`; cancellation propagates.
2. `tests/Encina.IntegrationTests/Resilience/ResilienceCorrelationEndToEndTests.cs` (`[Trait("Category", "Integration")]`, no Docker): an `ActivityListener` and a `MeterListener` over a real compiled pipeline with retry, breaker and a raw Polly timeout strategy; asserts event order, attributes, tenant presence and absence, and that no message text appears. `FakeTimeProvider` drives delays.
3. `changelog.d/143-resilience-correlation.added.md` through `mechanical-fixer`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: PR-1 and PR-2 merged.
TASK: Make each behavior own its span and prove the correlation end to end.
KEY RULES: the tenant goes to the span only through TenantTelemetry.ValueFor with the optional MultiTenancyMarker; one rejection is recorded once (Polly-reported ones by the listener, open circuit and unavailable pipeline by the behavior); telemetry never changes control flow and never throws; no span when the source has no listener; the timeout strategy of #335 is not required, a raw Polly strategy added by a test factory is enough; FakeTimeProvider, no Thread.Sleep.
REFERENCE FILES: src/Encina.Resilience/ResiliencePipelineBehavior.cs, src/Encina.Resilience/AdmissionPipelineBehavior.cs, tests/Encina.IntegrationTests/Resilience/ResiliencePipelineEndToEndTests.cs
```

</details>

### Phase 4: Benchmark and Documentation

<details>
<summary><strong>Tasks</strong></summary>

1. `tests/Encina.BenchmarkTests/Encina.Resilience.Benchmarks/` (project, `Program.cs` with `BenchmarkSwitcher`, `TelemetryBenchmarks.cs`) and the `Encina.slnx` row: allocations per call with no listener, and with listeners (ADR-055 R5, "to verify with a benchmark"). The `benchmarks.yml` entry is the orchestrator's. If #728 or #4380 already created the project, only the benchmark class is added.
2. Package README of `Encina.Resilience` and the resilience guide: what appears on a trace, the attribute table, tenant cardinality (`docs-writer`).
3. `ROADMAP.md`: not affected. ADR: none. `docs/INVENTORY.md` updated by `docs-writer`. XML docs complete; `dotnet build --configuration Release` with zero warnings; every flag reaches its manifest target.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: PR-1 to PR-3 merged.
TASK: Add the allocation benchmark and the documentation.
KEY RULES: BenchmarkSwitcher.FromAssembly(...).Run(args, config); results under artifacts/performance/; documentation through docs-writer with no hand-typed figures; workflows are not edited by the worker.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, tests/Encina.BenchmarkTests, docs/architecture/adr/055-resilience-family.md
```

</details>

---

## Research

### Relevant Standards and Specifications

| Standard | Relevance |
|----------|-----------|
| ADR-055 R5 and settled points | Polly instruments enriched, Encina spans, no switches |
| ADR-054 | One source per package, tenant rule (D4), no message text, no cost without a listener |
| ADR-021 | EventId rule; not triggered |
| SPEC-000 DEC-009 | Resilience family is in the 1.0 scope |
| OpenTelemetry .NET | `ActivityEvent`, `ActivityListener`, `MeterListener` |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `ResilienceTelemetry` | planned by #728 (`src/Encina/Diagnostics/`) | Source, names, helpers |
| Compiler, behaviors, `ResiliencePropertyKeys`, rejection mapper | planned by #4380 | Wiring points |
| `TenantTelemetry` | planned by #2676 (`src/Encina/Diagnostics/`) | Tenant value |
| `MultiTenancyMarker` | `src/Encina/Abstractions/MultiTenancyMarker.cs` | Multi-tenancy on |
| `IRequestContext.TenantId` | `src/Encina/Abstractions/IRequestContext.cs` | Tenant source |
| `WithEncina()` | `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs` | Subscription added by #728; verified by a test here if absent |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| none | none | No new log message: retries, transitions and rejections are span events and Polly metrics. The `Polly` ids 3925-3930 belong to #4380 |

### File Count Estimate

| Category | Count |
|----------|-------|
| New production files | 3 |
| Modified production files | 6 |
| Tests | 9 |
| Benchmark and solution | 4 |
| Documentation, PublicAPI, manifests, fragment | 8 |

### Per-File Coverage Targets (set in the pull request that adds or changes the file, with its tests)

| File (PR) | Unit | Guard | Contract | Integration | Justification |
|-----------|-----:|------:|---------:|------------:|---------------|
| `ResilienceTelemetry.cs` (1; keep the higher of this row and #728's) | 95 | 25 | 30 | 0 | Helpers with null-activity branches are unit-driven; the contract test pins the names through them |
| `ResilienceTelemetryListener.cs` (2) | 95 | 15 | 0 | 60 | Every event family has a unit case; the guard test constructs it and checks the no-span path |
| `ResilienceMeteringEnricher.cs` (2) | 95 | 20 | 0 | 60 | Short class: success, `Left`, exception and tenant cases; null marker valid |
| `ResilienceTelemetryConfiguration.cs` (2) | 90 | 40 | 0 | 60 | Three parameters guarded, about half of the lines |
| `ResiliencePropertyKeys.cs` (2) | 90 | 0 | 0 | 0 | Keeps the #4380 row: static keys, no parameters to guard |
| `ResiliencePipelineCompiler.cs` (2) | 95 | 15 | 0 | 0 | Keeps the #4380 row |
| `ResilienceServiceCollectionExtensions.cs` (2) | 95 | 30 | 0 | 80 | Keeps the #4380 row |
| `AdmissionPipelineBehavior.cs`, `ResiliencePipelineBehavior.cs` (3) | 90 | 25 | 0 | 70 | Keeps the #4380 row; the new branches are unit and end-to-end driven |

Test files: `Encina.UnitTests/Resilience/Telemetry/` (listener, enricher, configuration, behavior span tests), `Encina.GuardTests/Resilience/ResilienceTelemetryGuardTests.cs` (null builder, listener, enricher; null marker as a valid result; null activity as a no-op), the #4380 `ResilienceBehaviorGuardTests.cs` (null marker valid on both behaviors), `Encina.ContractTests/Observability/ResilienceEventNamesContractTests.cs`, and the integration test of Phase 3. Property and load tests: a `.md` justification (no invariant or concurrent state). CRAP of every added or changed method at most 10.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina (pre-1.0, .NET 10, C# 14, ROP). Issue #143 correlates resilience events with request traces in Encina.Resilience (ADR-055 R5, ADR-054). Needs #4380 PR-1 to PR-4 and #728 PR-1a.
IMPLEMENTATION OVERVIEW: (1) attribute keys and the missing event helpers next to the #728 ones, internal TelemetryListener, MeteringEnricher, configuration extension; (2) compiler wiring and DI; (3) each behavior owns its span, gates the tenant and records only unreported rejections, end-to-end test; (4) benchmark and docs. Four pull requests.
KEY PATTERNS: no switches, no new instruments, events only on the span Encina started, codes never messages, tenant only when multi-tenancy is on, no allocation without a listener, no new EventId. Choices 1, 2, 3 and 8 are recommended and pending the maintainer.
REFERENCE FILES: docs/architecture/adr/055-resilience-family.md, docs/architecture/adr/054-observability-conventions-and-trace-propagation.md, docs/plans/resilience-foundation-implementation-plan-4380.md, docs/plans/resilience-telemetry-implementation-plan-728.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Not applicable: nothing is read that could be cached |
| 2 | OpenTelemetry | ✅ | The feature (Phases 1 to 3) |
| 3 | Structured Logging | ❌ | No new log message; the logs of #4380 stay and carry the trace id through the current activity |
| 4 | Health Checks | ⏭️ | Throttled-state check is owned by #728 Phase 6 (after #2274) |
| 5 | Validation | ❌ | Not applicable: no caller input |
| 6 | Resilience | ✅ | The instrumented subject |
| 7 | Distributed Locks | ❌ | No shared state |
| 8 | Transactions | ❌ | Telemetry has no atomicity requirement |
| 9 | Idempotency | ❌ | No operation is repeated by this feature |
| 10 | Multi-Tenancy | ✅ | Tenant tag only when multi-tenancy is on (choice 6) |
| 11 | Module Isolation | ❌ | Pipelines are keyed by request type; no module key |
| 12 | Audit Trail | ❌ | Operational telemetry, not a compliance record |

---

## Prerequisites & Dependencies

| Item | State | Effect |
|------|-------|--------|
| [#4380](https://github.com/dlrivada/Encina/issues/4380) | open | Compiler, behaviors, property keys, rejection mapper: needed for every phase |
| [#728](https://github.com/dlrivada/Encina/issues/728) | open | Shared names, Encina-owned instruments, `WithEncina()` subscription |
| [#2676](https://github.com/dlrivada/Encina/issues/2676) | open | `TenantTelemetry` helper |
| [#335](https://github.com/dlrivada/Encina/issues/335), [#136](https://github.com/dlrivada/Encina/issues/136), [#137](https://github.com/dlrivada/Encina/issues/137) | open | Their events appear through the listener with no further change |
| [#2691](https://github.com/dlrivada/Encina/issues/2691) | closed | Source of ADR-055 |

---

## Next Steps

1. Commit the plan, open its PR and link it from #143.
2. When #143 is picked up, ask the maintainer about choices 1, 2, 3 and 8 and record the answers in a `## Maintainer Decisions` section placed last.
3. Start PR-1 after #4380 PR-4 and #728 PR-1a; the last pull request references `Fixes #143`.
