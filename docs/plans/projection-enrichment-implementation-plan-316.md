# Implementation Plan: Batch event enrichment for Encina.Marten projections

> **Issue**: [#316](https://github.com/dlrivada/Encina/issues/316)
> **Type**: Feature
> **Verified against**: origin/main `04ff8106a` (2026-12-10)
> **Complexity**: Medium (2 phases, 2 pull requests of at most 15 files)
> **Estimated Scope**: about 300 lines of production code and 700 lines of tests and documentation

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

Provider category: event sourcing, Marten only (ADR-027). Affected packages: `Encina.Marten`.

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

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) An enricher runs only for a projection registered with one** | No cost for others | One registration per projection |
| **B) A global enricher for all projections** | Less wiring | Every projection pays for lookups it does not use |

### Chosen Option: **A — per projection registration**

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
| **A) A `Left` (`ProjectionErrorCodes.EnrichmentFailed`, `ErrorCategory.Internal`) that fails the dispatch or the rebuild** | The read model is never built from partial data | A lookup outage stops projections |
| **B) Apply the events without the data** | Keeps going | Writes a read model that looks complete and is not |

### Chosen Option: **A — a Left**

### Rationale

- Background processing never reports success on a failure. The existing `ProjectionOptions.ThrowOnProjectionError` still decides whether the aggregate save surfaces an inline failure; the failure is logged either way.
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
- **Settled by:** AGENTS.md section 3 (no sensitive data in logs); issue #316 implicit choice 3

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

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `ProjectionContext` carries the event's tenant id; a batch is split per tenant and the enricher is called once per tenant; Marten's default tenant maps to null** | A lookup never mixes tenants | More calls for multi-tenant batches |
| **B) One call over the mixed batch** | One query | One tenant's reference data can reach another tenant's projection |

### Chosen Option: **A — one call per tenant**

### Rationale

- Cross-tenant data in a read model is a boundary break. Rebuild batches span streams of several tenants, so the grouping is required there. A tenant named like Marten's default marker cannot be created, so the null mapping stays injective.
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (security gates fail closed); AGENTS.md section 6 (multi-tenancy)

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

---

## Implementation Phases

### Phase 1: Hook, registration and inline dispatch (pull request 1)

<details>
<summary><strong>Tasks</strong></summary>

All under `src/Encina.Marten/Projections/` unless noted:

1. `IProjectionEnricher.cs`: `public interface IProjectionEnricher<TReadModel> where TReadModel : class, IReadModel` with `ValueTask<Either<EncinaError, Unit>> EnrichAsync(IReadOnlyList<EnrichableEvent> events, CancellationToken cancellationToken)`.
2. `public sealed record EnrichableEvent(object Event, ProjectionContext Context)`, in the same file.
3. `ProjectionContext.cs`: add `string? TenantId` and the typed bag; the context handed to each projection is a copy so one projection's data never reaches another.
4. `ProjectionContextFactory.cs`: set `TenantId` from the stored event (default tenant to null).
5. `ProjectionEnrichmentRunner.cs` (internal): groups events by projection and tenant, calls the enricher once per group.
6. `InlineProjectionDispatcher.cs`: `DispatchManyAsync` runs the runner before applying events; `DispatchAsync` is a batch of one.
7. `ServiceCollectionExtensions.cs`: `AddProjectionEnricher<TEnricher, TReadModel>()`, `TryAddScoped`.
8. `ProjectionErrorCodes.cs`: `EnrichmentFailed` (`{Prefix}_ENRICHMENT_FAILED`, the style of `ApplyFailed`). `ProjectionLog.cs`: 11503 enrichment failed (Warning, projection name and code), 11504 enrichment completed (Debug, count).
9. `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Marten.json`, `changelog.d/316-projection-enrichment.added.md`.
10. Tests: `tests/Encina.UnitTests/Marten/Projections/ProjectionEnrichmentTests.cs` (one call per group, tenant split, failure, DI with `ValidateOnBuild` and `ValidateScopes`), `tests/Encina.GuardTests/Marten/Projections/ProjectionEnricherGuardTests.cs` (null services, events and context), `tests/Encina.IntegrationTests/Infrastructure/Marten/Projections/MartenProjectionEnrichmentIntegrationTests.cs` (real store, inline).

This pull request is 14 files: 8 production, 3 metadata, 3 tests.

Targets: `ProjectionEnrichmentRunner.cs` unit 95, guard 15, integration 70; `InlineProjectionDispatcher.cs` unit 93, guard 14, integration 70 (current manifest); `ProjectionContext.cs` unit 100, guard 20; interface and record 0.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina.Marten, .NET 10 / C# 14, pre-1.0, Railway Oriented Programming. Issue #316; plan
docs/plans/projection-enrichment-implementation-plan-316.md. Native Marten projections already batch-enrich;
only Encina's IProjection abstractions need a hook.
TASK: Add IProjectionEnricher<TReadModel>, the runner, the context additions, registration, logs and tests.
KEY RULES: constructor injection only; one call per projection and tenant; a Left fails the dispatch; no enriched value
in logs or tags; EventIds 11503-11504 (re-check docs/plans for claims first).
REFERENCE FILES: src/Encina.Marten/Projections/InlineProjectionDispatcher.cs, ProjectionContext.cs,
ProjectionContextFactory.cs, ServiceCollectionExtensions.cs
```

</details>

### Phase 2: Rebuild path (pull request 2)

<details>
<summary><strong>Tasks</strong></summary>

1. `MartenProjectionManager.cs`: `ProcessSingleBatchAsync` runs the same runner for the batch before applying events, so a rebuilt read model equals an inline one; a `Left` fails the rebuild.
2. Unit tests in `MartenProjectionManagerTests.cs`, an integration test comparing inline and rebuilt read models, guard test edit in `MartenProjectionManagerGuardTests.cs`, manifest, changelog, `src/Encina.Marten/README.md` (about 7 files).

Targets: `MartenProjectionManager.cs` keeps unit 65 and guard 31 or higher, with the rebuild enrichment covered by the integration flag at 40.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #316 Phase 2; Phase 1 merged.
TASK: Run enrichment during projection rebuild batches.
KEY RULES: same runner as inline; the rebuild fails on a Left; tests on a real PostgreSQL store.
REFERENCE FILES: src/Encina.Marten/Projections/MartenProjectionManager.cs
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
| Production, new | 2 | Interface with its record, runner |
| Production, modified | 7 | Context, factory, dispatcher, manager, registration, codes, log |
| Tests | 6 | Unit, guard, integration |
| Docs and metadata | 6 | PublicAPI, manifest, changelog, README |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, Marten event sourcing with its own projection abstractions.

IMPLEMENTATION OVERVIEW: PR1 hook, registration and inline dispatch; PR2 rebuild path.

KEY PATTERNS: batch per projection and tenant; Left fails the operation; no personal data in logs; constructor
injection; opt-in registration with TryAdd and a DI test.

REFERENCE FILES: src/Encina.Marten/Projections/
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
| --- | --- | --- | --- |
| 1 | Caching | ❌ | An enricher uses `ICacheProvider` through injection when its data benefits; the hook does not cache |
| 2 | OpenTelemetry | ✅ | The projection span records the enrichment batch size; tenant tag only with multi-tenancy |
| 3 | Structured Logging | ✅ | 11503-11504, names and counts only |
| 4 | Health Checks | ❌ | No dependency of its own |
| 5 | Validation | ✅ | Registration checks that an enricher's read model has a projection |
| 6 | Resilience | ❌ | The enricher owns its lookups |
| 7 | Distributed Locks | ❌ | No shared state added |
| 8 | Transactions | ❌ | Same session and save behavior as today |
| 9 | Idempotency | ❌ | Rebuild replays events; enrichers must be read-only, stated in the XML docs |
| 10 | Multi-Tenancy | ✅ | One call per tenant, tenant carried on the context |
| 11 | Module Isolation | ❌ | Projections are not module-scoped today |
| 12 | Audit Trail | ❌ | No compliance event |

## Prerequisites & Dependencies

| Item | Kind | Needed by |
| --- | --- | --- |
| None blocking | — | Both phases |
| #2383, #2384 | Related | They edit the Marten projection path |

## Next Steps

1. The maintainer answers D1 (and D2 only under C or D) and choices 8 and 9.
2. Open pull request 1.
