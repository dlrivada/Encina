# Implementation Plan: Batch event enrichment for Encina.Marten projections

> **Issue**: [#316](https://github.com/dlrivada/Encina/issues/316)
> **Type**: Feature
> **Verified against**: origin/main `04ff8106a` (2026-12-10)
> **Complexity**: Medium (3 phases, 3 pull requests of at most 15 files)
> **Estimated Scope**: about 350 lines of production code and 900 lines of tests and documentation

---

## Summary

Native Marten projections already enrich in batches: `Marten` 9.38.0 (`Directory.Packages.props`) with `JasperFx.Events` 1.26.1 documents `IEventEnrichment<T>.EnrichEventsAsync` and `EnrichEventsAsync` on the aggregation and event projection base classes (checked in the package XML documentation). `Encina.Marten` has its own `IProjection<TReadModel>` abstractions, dispatched by `MartenInlineProjectionDispatcher` and rebuilt by `MartenProjectionManager`, and they have no such hook. This plan adds one batch enrichment hook for those abstractions only.

Not delivered, and why:

| Part of the issue | Where it lives |
| --- | --- |
| Enrichment of native Marten projections | Marten itself (`EnrichEventsAsync`) |
| Enrichment of messages before the handler | #244 (plan on `main`) |
| Enrichment of requests | #340 (plan on `main`) |
| Event metadata | `IEventMetadataEnricher` in `Encina.Marten` |
| Outbox publish-side enrichment | Not planned under the recommended choice 1; decided with Dilemma D1 and D2 |

Acceptance criteria of the issue and what this plan does with each:

| Criterion | Delivered by | State |
| --- | --- | --- |
| Single event enricher | Phase 1 | A batch of one (choice 8, pending) |
| Batch enricher with efficient queries | Phase 1 | Delivered |
| Integration with Marten projections | Phases 1 and 2 | Delivered (inline and rebuild) |
| Integration with outbox publishing | none | Not delivered under the recommended choice 1 B (Dilemma D1, pending) |
| Performance improvement demonstrated | Phase 3 | Benchmark of one batch call against one call per event |
| Unit and integration tests | Phases 1 and 2 | Delivered, plus contract tests in Phase 1 |
| Documentation | Phases 2 and 3 | Package README, guide, inventory |
| Per-file coverage targets and zero warnings | every phase | Delivered |

The issue defers enrichment data quality (validation), retries of failed lookups (resilience) and a module-scoped registry to later work; this plan does not build them.

Provider category: event sourcing, Marten only (ADR-027). Affected packages: `Encina.Marten`, and `Encina.OpenTelemetry` for one activity source registration.

---

## Design Choices

<details>
<summary><strong>1. Which half of the issue is still wanted (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Close the issue** | No code | Users of `Encina.Marten` projections keep the N+1 query problem |
| **B) A batch hook for `Encina.Marten`'s own projections** | Closes the gap that Marten does not cover | Marten only; no outbox enrichment |
| **C) A common enricher for projections and outbox publishing** | One enricher for both places | Widest scope; enriched personal data would be copied into the outbox |
| **D) Outbox enrichment only** | Serves consumers of published events | Projections stay without the hook |

### Chosen Option: **B — projections hook** (recommended, pending the maintainer)

### Rationale

- A wins when users write native Marten projections and enrich in handlers elsewhere. B wins when the Encina abstractions are the supported projection path. C wins when the same enricher must run in both places. D wins when consumers of published events need the data.
- **Class:** Dilemma

</details>

<details>
<summary><strong>2. How enrichment data reaches consumers on the outbox path (Dilemma D2, only if D1 is C or D)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Copy values into the message before serialization** | External consumers get them | They are persisted in the outbox |
| **B) Metadata headers** | The event contract is unchanged | Needs header support in every transport |
| **C) Enrich on the consumer side with #244** | No duplicate personal data in the outbox | Each consumer looks the data up |

### Chosen Option: **C — consumer side with #244** (recommended, pending the maintainer)

### Rationale

- A wins when external consumers cannot look data up; B when contracts must stay unchanged; C when personal data must not be duplicated. If D1 is answered C or D, an outbox phase is planned and added to this document before any brief.
- **Class:** Dilemma

</details>

<details>
<summary><strong>3. Opt-in</strong></summary>

This choice applies only under D1 B or C.

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) An enricher runs only for a read model with a registered one** | No cost for others | One registration per read model |
| **B) A global enricher for all projections** | Less wiring | Every projection pays for lookups it does not use |

### Chosen Option: **A — per read model registration**

### Rationale

- Every feature is opt-in and pay-for-what-you-use.
- **Class:** Settled
- **Settled by:** AGENTS.md section 1

</details>

<details>
<summary><strong>4. A failed enrichment</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) A `Left` that fails the dispatch or the rebuild** | The read model is never built from partial data | A lookup outage stops projections |
| **B) Apply the events without the data** | Keeps going | Writes a read model that looks complete and is not |

### Chosen Option: **A — a Left**

### Rationale

- Background processing never reports success on a failure. The existing `ProjectionOptions.ThrowOnProjectionError` still decides whether the aggregate save surfaces an inline failure; the failure is logged either way. Which error code the `Left` carries is choice 11.
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (errors are never swallowed); issue #316 implicit choice 2

</details>

<details>
<summary><strong>5. Personal data</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Enriched values never reach logs or tags; logs carry codes, projection name and counts** | No leak | Harder debugging |
| **B) Log values at Debug** | Easier debugging | Names and e-mail addresses in logs |

### Chosen Option: **A — never**

### Rationale

- The data is reference data about people.
- **Class:** Settled
- **Settled by:** issue #316 implicit choice 3 (enriched personal values never reach logs or tags)

</details>

<details>
<summary><strong>6. How an enricher obtains its dependencies</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Constructor injection; the enrichment call receives only the events** | Testable and explicit | No ad-hoc service location |
| **B) `IServiceProvider` in the enrichment context (issue's sketch)** | Flexible | Service location inside projection code |

### Chosen Option: **A — constructor injection**

### Rationale

- The projection rule forbids `IServiceProvider` in projection code.
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (Marten projections take dependencies through `IDocumentOperations` and constructor injection)

</details>

<details>
<summary><strong>7. Tenant handling of a batch</strong></summary>

This choice applies only under D1 B or C. In every option each event's `ProjectionContext` carries its tenant id (Marten's default tenant maps to null), so no option loses the tenant.

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) The runner splits a batch per tenant and calls the enricher once per tenant** | An enricher cannot mix tenants by mistake | More calls for multi-tenant batches |
| **B) One call over the mixed batch; the enricher is not told to group** | One query | One tenant's reference data can reach another tenant's projection when the enricher ignores the tenant |
| **C) One call over the mixed batch with `Context.TenantId` on each `EnrichableEvent`; the enricher groups itself** | One query when the lookup can filter by tenant and id together | Isolation depends on every enricher author |

### Chosen Option: **A — one call per tenant** (recommended, pending the maintainer)

### Rationale

- A wins when enrichers are written by many authors and a mistake must not leak data. C wins when one query across tenants matters and the data store filters by tenant. B wins only when all tenants share the reference data.
- **Class:** Dilemma

</details>

<details>
<summary><strong>8. Single-event and batch enrichers</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) One batch interface; a single event is a batch of one** | One contract, one path | A simple enricher writes a loop |
| **B) Batch and single interfaces (issue's sketch)** | Matches the issue | Two paths to test and an ordering rule between them |

### Chosen Option: **A — batch only** (recommended, pending the maintainer)

### Rationale

- A wins because the hook exists to avoid per-event queries; B wins if single-event enrichment of different event types is common and loops are noise.
- **Class:** Dilemma

</details>

<details>
<summary><strong>9. How the data reaches a handler</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) A typed bag on `ProjectionContext` (`SetEnrichment<T>` and `TryGetEnrichment<T>`)** | Handler signatures unchanged | A missing item is found at run time |
| **B) A generic projection handler with an enrichment type parameter** | Compile-time types | New handler interfaces and registry support |

### Chosen Option: **A — typed bag** (recommended, pending the maintainer)

### Rationale

- A wins for existing projections; B wins when compile-time guarantees matter more than an unchanged handler shape.
- **Class:** Dilemma

</details>

<details>
<summary><strong>10. What a failed enrichment blocks</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Every group is enriched before any event is applied; one failure applies nothing of the batch** | No read model is updated while another of the same save is left behind | A failing enricher also blocks unrelated projections of the batch |
| **B) Each read model is enriched just before its events are applied** | Unrelated projections applied earlier keep going, as the dispatcher behaves today when a projection fails | The batch is left partly applied |

### Chosen Option: **A — enrich all first** (recommended, pending the maintainer)

### Rationale

- A wins when read models of one save must stay consistent with each other; B wins when projections are independent and availability matters more.
- **Class:** Dilemma

</details>

<details>
<summary><strong>11. The error a failed enrichment returns</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Always `ProjectionErrorCodes.EnrichmentFailed` (`ErrorCategory.Internal`); the enricher's own error code is logged** | One code to alert on | The caller does not see the enricher's category |
| **B) The enricher's `Left` is returned unchanged** | The caller keeps the precise code and category | Callers cannot tell an enrichment failure from other errors by code |

### Chosen Option: **A — one code** (recommended, pending the maintainer)

### Rationale

- A wins when operators watch projection failures; B wins when callers react to the cause, for example retrying a transient lookup.
- **Class:** Dilemma

</details>

<details>
<summary><strong>12. A second enricher for the same read model</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `AddProjectionEnricher` throws for a different second enricher type; the same type again does nothing** | Nothing is ignored silently | A composition root cannot replace an enricher by registering again |
| **B) All registered enrichers run in registration order** | Composable | Order becomes part of the behavior and of the tests |
| **C) The first registration wins (`TryAddScoped`)** | Usual registration idiom | The second enricher is dropped without a word |

### Chosen Option: **A — throw** (recommended, pending the maintainer)

### Rationale

- A wins when each read model has one owner of its data; B wins when several modules contribute data to one read model; C wins when applications override a library's default.
- **Class:** Dilemma

</details>

---

## Implementation Phases

### Phase 1: Hook and inline dispatch (pull request 1)

<details>
<summary><strong>Tasks</strong></summary>

All under `src/Encina.Marten/Projections/` unless noted:

1. `IProjectionEnricher.cs`: `public interface IProjectionEnricher<TReadModel> where TReadModel : class, IReadModel` with `ValueTask<Either<EncinaError, Unit>> EnrichAsync(IReadOnlyList<EnrichableEvent> events, CancellationToken cancellationToken)`.
2. `public sealed record EnrichableEvent(object Event, ProjectionContext Context)`, in the same file.
3. `ProjectionContext.cs`: add `string? TenantId` and the typed bag (`SetEnrichment<T>` throws `ArgumentNullException` on null); the context handed to each projection is a copy so one projection's data never reaches another.
4. `ProjectionContextFactory.cs`: set `TenantId` from the stored event (default tenant to null).
5. `ProjectionEnrichmentRunner.cs` (internal): groups events by read model (and tenant under choice 7 A), resolves `IProjectionEnricher<TReadModel>` from the dispatcher's service provider, calls it once per group. A `Left` follows choices 4, 10 and 11. An exception other than cancellation becomes the same `Left`, logged with `ForLogging()`; `OperationCanceledException` propagates.
6. `InlineProjectionDispatcher.cs`: `DispatchManyAsync` runs the runner before applying events; `DispatchAsync` is a batch of one.
7. `ProjectionErrorCodes.cs`: `EnrichmentFailed` (`{Prefix}_ENRICHMENT_FAILED`, the style of `ApplyFailed`). `ProjectionLog.cs`: 11503 enrichment failed (Warning, projection name and code), 11504 enrichment completed (Debug, count).
8. `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Marten.json`, `changelog.d/316-projection-enrichment.added.md`.
9. Tests: `tests/Encina.UnitTests/Marten/Projections/ProjectionEnrichmentTests.cs` (one call per group, tenant split, failure, cancellation), `tests/Encina.GuardTests/Marten/Projections/ProjectionEnricherGuardTests.cs` (`SetEnrichment` null value, `ProjectionContextFactory.FromEvent` null event and one valid event, dispatcher null events and context), `tests/Encina.ContractTests/Marten/Projections/ProjectionEnricherContractTests.cs` (a real `MartenInlineProjectionDispatcher` with a test enricher: the batch holds exactly the events of its read model, and a `Left` applies nothing), `tests/Encina.IntegrationTests/Infrastructure/Marten/Projections/MartenProjectionEnrichmentIntegrationTests.cs` (real store, inline, enricher registered with `AddScoped`).

This pull request is 14 files: 7 production, 3 metadata (PublicAPI, manifest, changelog), 4 tests.

The supported registration method arrives in Phase 2 with the rebuild call, so no documented way to opt in exists while a rebuild would ignore the enricher.

Targets (new or touched files; a flag not listed is not a target):

| File | Targets | Justification |
| --- | --- | --- |
| `ProjectionEnrichmentRunner.cs` | unit 95, guard 15, contract 50, integration 70 | The grouping and failure paths are unit behavior; guard and contract reach it through the dispatcher |
| `InlineProjectionDispatcher.cs` | unit 93, guard 14, integration 70 | Current manifest |
| `ProjectionContext.cs` | unit 100, guard 20 | The guard test covers `SetEnrichment` |
| `ProjectionContextFactory.cs` | unit 100, guard 50 | The guard tests run the null check and one valid event |
| `ProjectionErrorCodes.cs` | unit 0, guard 0 | Constants only, no executable lines |
| `ProjectionLog.cs` | unit 0, guard 0 | Current manifest, source-generated members |
| `IProjectionEnricher.cs` | unit 0, guard 0 | Interface and positional record, no hand-written executable lines |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina.Marten, .NET 10 / C# 14, pre-1.0, Railway Oriented Programming. Issue #316; plan
docs/plans/projection-enrichment-implementation-plan-316.md. Native Marten projections already batch-enrich;
only Encina's IProjection abstractions need a hook. Read the maintainer's answers to choices 7 to 12 first.
TASK: Add IProjectionEnricher<TReadModel>, the runner, the context additions, the inline dispatch call, logs and tests.
No public registration method yet (Phase 2).
KEY RULES: constructor injection only; grouping per choice 7; a Left fails the dispatch; no enriched value
in logs or tags; cancellation propagates; EventIds 11503-11504 (re-check docs/plans for claims first).
REFERENCE FILES: src/Encina.Marten/Projections/InlineProjectionDispatcher.cs, ProjectionContext.cs,
ProjectionContextFactory.cs, ProjectionLog.cs
```

</details>

### Phase 2: Registration, rebuild path and telemetry (pull request 2)

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Marten/ServiceCollectionExtensions.cs`: `AddProjectionEnricher<TEnricher, TReadModel>()`, following choice 12.
2. `MartenProjectionManager.cs`: `ProcessSingleBatchAsync` runs the same runner for the batch before applying events, so a rebuilt read model equals an inline one. The error channel is the return type of the batch delegate: `ProcessEventBatchesAsync` takes `Func<long, Task<Either<EncinaError, BatchResult>>>` (it takes `Func<long, Task<BatchResult>>` today) and returns that `Left` as the result of the rebuild.
3. `Diagnostics/ProjectionEnrichmentDiagnostics.cs` (new, internal): `ActivitySource` `Encina.Marten.Projections` with one span per enrichment run (tags: projection name, batch size, outcome and, only with multi-tenancy, the tenant id, ADR-054 D4) and a failure counter on the existing `Encina` meter. `ProjectionEnrichmentRunner.cs` starts the span.
4. `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs`: `AddSource("Encina.Marten.Projections")`.
5. `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Marten.json`, changelog fragment, `src/Encina.Marten/README.md`.
6. Tests: `MartenProjectionManagerTests.cs` (rebuild enrichment and its `Left`), `ProjectionEnrichmentTests.cs` (DI with `ValidateOnBuild` and `ValidateScopes`, registration rule of choice 12, span recorded), `MartenProjectionManagerGuardTests.cs` and `ProjectionEnricherGuardTests.cs` (`AddProjectionEnricher` null `services`), an integration test comparing inline and rebuilt read models that includes a stream saved for a named tenant. If the rebuild does not read tenanted events, that is a defect of the rebuild path outside this plan and gets its own issue.

This pull request is 14 files: 5 production, 4 metadata and documentation (PublicAPI, manifest, changelog, README), 5 tests.

Targets: `MartenProjectionManager.cs` unit 65 and guard 31 (current) or higher, plus integration 40 for the rebuild enrichment; `ServiceCollectionExtensions.cs` unit 95, guard 65 (current); `ProjectionEnrichmentDiagnostics.cs` unit 90 (the unit tests assert the span and the counter) and guard 0 (static members, no parameters to guard); `Encina.OpenTelemetry/ServiceCollectionExtensions.cs` unit 90, guard 35 (current).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #316 Phase 2; Phase 1 merged.
TASK: Add AddProjectionEnricher, run enrichment during projection rebuild batches, add the span and counter.
KEY RULES: same runner as inline; the rebuild returns the Left; no enriched value in tags; tests on a real
PostgreSQL store.
REFERENCE FILES: src/Encina.Marten/Projections/MartenProjectionManager.cs, src/Encina.Marten/ServiceCollectionExtensions.cs,
src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs
```

</details>

### Phase 3: Benchmark and documentation (pull request 3)

<details>
<summary><strong>Tasks</strong></summary>

1. `tests/Encina.BenchmarkTests/Encina.Benchmarks/ProjectionEnrichmentBenchmarks.cs`: one batch call against one call per event for 100 events with a lookup that costs one simulated round trip; `Encina.Benchmarks.csproj` gets the `Encina.Marten` project reference. Results go to `artifacts/performance/`.
2. `tests/Encina.LoadTests/Marten/ProjectionEnrichment.md`: load-test justification (the hook holds no shared state and adds no concurrency).
3. Via `docs-writer`: `docs/features/projection-enrichment.md` (setup, one enricher per read model, tenant handling, failure behavior, personal data), its link in `docs/features/index.md`, and `docs/INVENTORY.md`.

This pull request is 6 files. No `src/` file changes, so no coverage targets change.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #316 Phase 3; Phases 1 and 2 merged.
TASK: Add the benchmark, the load justification, the guide and the inventory entry.
KEY RULES: BenchmarkSwitcher project conventions; every identifier verified in src/; no hand-typed figures.
REFERENCE FILES: tests/Encina.BenchmarkTests/Encina.Benchmarks, docs/features/index.md, docs/INVENTORY.md
```

</details>

---

## Research

### Standards and Specifications

| Standard | Relevance | Where |
| --- | --- | --- |
| EIP Content Enricher | The pattern | Boundary with #244 |
| ADR-027 | Marten is the event-sourcing provider | Scope |
| ADR-062 | Error category | `EnrichmentFailed` |
| ADR-054 D4 | Tenant tag only with multi-tenancy | Spans |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
| --- | --- | --- |
| `MartenInlineProjectionDispatcher`, `InlineProjectionRelay` | `src/Encina.Marten/Projections/` | Inline path |
| `MartenProjectionManager` | same | Rebuild path |
| `ProjectionContextFactory`, `ProjectionRegistry` | same | Context and routing |
| `ProjectionLog`, `ProjectionErrorCodes` | same | New members |

### Event ID Allocation

| Package | Range | Notes |
| --- | --- | --- |
| `Encina.Marten` | 11503-11504 inside `Marten` (11350-11549) | Sibling plans claim up to 11502 |

### Estimated File Count

| Category | Files | Notes |
| --- | --- | --- |
| Production, new | 3 | Interface with its record, runner, diagnostics |
| Production, modified | 8 | Context, factory, dispatcher, manager, registration, codes, log, OpenTelemetry registration |
| Tests, benchmark and justification | 10 | Unit, guard, contract, integration, benchmark, load note |
| Docs and metadata | 9 | PublicAPI, manifest, changelog, README, guide, index, inventory |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, Marten event sourcing with its own projection abstractions.

IMPLEMENTATION OVERVIEW: PR1 hook and inline dispatch with unit, guard, contract and integration tests;
PR2 registration, rebuild path and telemetry; PR3 benchmark and documentation.

KEY PATTERNS: batch per read model (and tenant, choice 7); Left fails the operation; no personal data in logs;
constructor injection; opt-in registration with a DI test.

REFERENCE FILES: src/Encina.Marten/Projections/
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
| --- | --- | --- | --- |
| 1 | Caching | ❌ | An enricher uses `ICacheProvider` through injection when its data benefits; the hook does not cache |
| 2 | OpenTelemetry | ✅ | Phase 2: `Encina.Marten.Projections` span with batch size and a failure counter; tenant tag only with multi-tenancy |
| 3 | Structured Logging | ✅ | 11503-11504, names and counts only |
| 4 | Health Checks | ❌ | No dependency of its own |
| 5 | Validation | ❌ | The hook receives events Encina itself persisted and takes no application input; data quality of looked-up values is the enricher's, deferred by the issue |
| 6 | Resilience | ❌ | The enricher owns its lookups |
| 7 | Distributed Locks | ❌ | No shared state added |
| 8 | Transactions | ❌ | Same session and save behavior as today |
| 9 | Idempotency | ❌ | Rebuild replays events; enrichers must be read-only, stated in the XML docs |
| 10 | Multi-Tenancy | ✅ | Tenant carried on every context; grouping per choice 7 (pending) |
| 11 | Module Isolation | ❌ | Projections are not module-scoped today |
| 12 | Audit Trail | ❌ | No compliance event |

## Prerequisites & Dependencies

| Item | Kind | Needed by |
| --- | --- | --- |
| None blocking | — | All phases |
| #2383, #2384 | Related | They edit the Marten projection path |

## Next Steps

1. The maintainer answers D1 (and D2 only under C or D) and choices 7 to 12.
2. Open pull request 1.
