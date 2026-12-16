# Implementation Plan: Content Enricher (Typed Enrichers, Ordered Chain, In-Place Pipeline Behavior)

> **Issue**: [#244](https://github.com/dlrivada/Encina/issues/244)
> **Type**: Feature (Enterprise Integration Pattern, pipeline)
> **Related**: #243 (Message Translator; owns the shared EIP diagnostics, registration style and async return type), #340 (request enrichment from the request context, planned in `docs/plans/request-enrichment-implementation-plan-340.md`), #245, #246, #250 (same family), #2184 (pipeline stage contract), ADR-001, ADR-021, ADR-052, ADR-054
> **Complexity**: Medium (small surface; the pipeline cannot replace a request instance)
> **Estimated Scope**: ~400 lines of production code + ~900 lines of tests, in four pull requests of at most 15 files

---

## Summary

### What exists today (read on 2026-12-08, `main` `6be0707c5`, `net11.0`)

- No `IContentEnricher` or content enricher behavior exists in `src/`. `Encina.OpenTelemetry`'s `MessagingEnricherPipelineBehavior` enriches traces, not messages.
- `RequestHandlerCallback<TResponse>` takes **no request** (`src/Encina/Abstractions/RequestHandlerDelegate.cs`), so a pipeline behavior cannot give the handler a modified copy. The issue's example (`return cmd with { ... }`) therefore cannot reach the handler through a behavior; it works only where the caller holds the returned value.
- #340 (planned, not built) enriches requests **in place** from `IRequestContext` (user, tenant, claims, headers), with `IRequestEnricher<TRequest>` mutating the instance. #244 is about data fetched from other sources.
- `Encina.Messaging` references only `Encina`; it has no reference to `Encina.Caching`.

### What this plan delivers

- Namespace `Encina.Messaging.ContentEnrichment`: `IContentEnricher<TMessage>`, `IContentEnricher<TMessage, TEnrichmentData>`, `ContentEnrichmentChain<TMessage>` (ordered, first `Left` stops; threads returned copies, so records work at a boundary), error codes.
- `ContentEnricherPipelineBehavior<TRequest, TResponse>` running the chain before validation, registered per request type (Design Choices 1 and 2).
- Telemetry on the shared `Encina.Messaging.Integration` source and counter created by #243 (pattern `content_enricher`).
- Provider category: none. Affected packages: `Encina.Messaging`, `Encina` (EventId range only).

---

## Design Choices

<details>
<summary><strong>1. How the enriched value reaches the handler</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The behavior runs the chain and requires the final value to be the same instance; a different instance fails the request (`encina.content_enrichment.instance_replaced`); copies work through the chain called directly** | Keeps the `ContentEnricherPipelineBehavior` criterion; no core change; a lost copy is an error, never silently ignored | Request types need a settable property; the `with` example only works outside the pipeline |
| **B) No behavior: the application calls `ContentEnrichmentChain<T>` before `Send` or `Publish`** | Works with immutable records and notifications | Drops "`ContentEnricherPipelineBehavior` for automatic enrichment" |
| **C) The behavior re-dispatches the copy with `IEncina.Send`** | Records work | The same type re-enters the same behavior (loop) unless a context marker is added; gates run twice |

### Chosen Option: **A - Same instance, fail closed** (recommended, pending the maintainer)

### Rationale

- A wins for mutable commands that handlers expect to arrive complete; B wins for immutable messages and boundary integration; C wins only if records must be enriched automatically. A includes B's use because the chain is public. At registration `AddEncinaRequestContentEnrichment` requires `TRequest : class` (a copy of a struct is never the same instance), but an immutable record cannot be recognized there, because only the enricher knows whether it mutates or copies; such a request fails on its first dispatch with `instance_replaced` (a `Left`, logged with EventId 14253) and the Phase 3 tests cover it.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Where the behavior sits in the pipeline</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `PipelineStage.InputPreparation` (800)** | Data is fetched only after authentication and authorization; validators see the enriched request ("validate enriched message") | Validators of raw client input see enriched values |
| **B) `PipelineStage.HandlerPreparation` (1600)** | Raw input is validated first | External calls run inside the transaction; the enriched data is never validated |

### Chosen Option: **A - InputPreparation** (recommended, pending the maintainer)

### Rationale

- A wins when the handler and its validators require the data; B wins when enrichment is expensive and should follow validation. Stages are not yet applied (#2184), so registration order decides until then.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Relation to #340's request enrichment</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Separate: #340 copies context values into requests; #244 adds data from external sources with its own interface and behavior** | No dependency on unbuilt code; each has one job | Two enrichment interfaces and two behaviors |
| **B) Build #244 as an adapter of #340's `IRequestEnricher<TRequest>`; no second behavior** | One pipeline concept | Blocked by #340 and its pending decisions; boundary messages (not requests) still need the chain |

### Chosen Option: **A - Separate** (recommended, pending the maintainer)

### Rationale

- A wins while #340 is unbuilt and the message use cases are not requests; B wins if #340 ships first and the maintainer wants a single behavior.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Interfaces, ordering and conditions</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Both interfaces; chain order is registration order; an enricher with nothing to do returns its input** | Smallest ordering and condition API; both filed interfaces exist | Dependencies between enrichers are expressed by registration order only; the two-argument interface is never run by the behavior |
| **B) Only `IContentEnricher<TMessage>`; an `Order` member and a `ShouldEnrich(message)` default member** | Dependencies are explicit; conditions are visible and traceable | Larger interface; the filed two-argument interface is dropped |

### Chosen Option: **A - Registration order** (recommended, pending the maintainer)

### Rationale

- A wins for a few independent enrichers; B wins when modules register enrichers independently and order cannot be controlled by registration.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. What a failing enricher does</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Every `Left` or exception fails the request** | Handler never runs with missing data | A cosmetic lookup can fail a command |
| **B) A per-registration `optional` flag: log the error code and continue** | Best-effort data does not block | A missing value may be mistaken for real data |

### Chosen Option: **A - Fail the request** (recommended, pending the maintainer)

### Rationale

- A wins when the data drives the handler; B wins for display data. Under both, a `Left` is surfaced (by result or by log), exceptions become `Left` `encina.content_enrichment.failed` and cancellation propagates.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. "Caching support"</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A caching wrapper in this feature, over `ICacheProvider`** | Meets the criterion as written | `Encina.Messaging` would reference `Encina.Caching`; caching needs a key and a split between fetching and applying |
| **B) Defer to a new issue and drop the criterion here** | Keeps this feature small | Criterion not met now |
| **C) No new API: document and test an enricher that injects `ICacheProvider` itself** | Works with all caching providers; no new dependency in the package | Each enricher writes its own key logic |

### Chosen Option: **C - Application-side `ICacheProvider`** (recommended, pending the maintainer)

### Rationale

- C wins because the enricher already owns the lookup and its key; A wins if many enrichers share one cache policy; B wins if the maintainer wants a designed cache API later. Under C the sample is a documentation example and a test with an in-memory `ICacheProvider` double.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Result type, telemetry and registration</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Either<EncinaError, T>` results, opt-in registration per type, shared #243 telemetry, no message content in logs or tags** | Complies with the rules; one telemetry source for the family | Depends on #243 T2 |
| **B) Exceptions for lookup failures, own `ActivitySource`** | Independent of #243 | Breaks ROP; fragments telemetry |

### Chosen Option: **A - Rules and shared pieces**

### Rationale

- The return type (`ValueTask` or `Task`) and the registration style follow the maintainer's answers to #243 Design Choices 3 and 5.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (ROP, errors never swallowed, privacy) and section 1 (opt-in); ADR-001; ADR-054; #243 plan (shared pieces)

</details>

---

## Implementation Phases

### Delivery order and size

| PR | Phase | Content | Files |
|----|-------|---------|-------|
| E1 | 1 | Log class and EventId range | 8 |
| E2 | 2 | Interfaces, chain, error codes | 11 |
| E3 | 3, 4 | Behavior, registration, integration test | 10 |
| E4 | 5 | Documentation | 4 |

E1 needs #243 PR T2 merged (`IntegrationPatternActivitySource`, `IntegrationPatternMetrics`).

### Phase 1: Logging and EventIds (E1)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Messaging/Diagnostics/ContentEnrichmentLog.cs` (`internal static partial`, `[LoggerMessage]`): 14250 message enriched (Debug), 14251 enricher returned an error code (Warning), 14252 enricher threw (Error, exception type and `ForLogging()`), 14253 replaced instance rejected (Error). Arguments: type names and error codes only.
2. **Modify** `src/Encina/Diagnostics/EventIdRanges.cs` (`MessagingContentEnrichment = (14250, 14299)`), `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md`, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`["Encina.Messaging"]`).
3. Manifests `Encina.Messaging.json` and `Encina.json`; unit test `tests/Encina.UnitTests/Messaging/ContentEnrichment/ContentEnrichmentLogTests.cs`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina (net11.0). Issue #244, plan docs/plans/content-enricher-implementation-plan-244.md, phase 1. #243 T2 is merged.
TASK: add ContentEnrichmentLog (14250-14253) and register MessagingContentEnrichment (14250-14299).
KEY RULES: ADR-021; re-check the registry, docs/plans and open PRs for the range first; no message content in logs.
REFERENCE FILES: src/Encina.Messaging/Diagnostics/, src/Encina/Diagnostics/EventIdRanges.cs.
```

</details>

---

### Phase 2: Contracts and Chain (E2)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** in `src/Encina.Messaging/ContentEnrichment/`: `IContentEnricher.cs` (`ValueTask<Either<EncinaError, TMessage>> EnrichAsync(TMessage message, CancellationToken cancellationToken = default)`), `IContentEnricherOfData.cs` (`IContentEnricher<TMessage, TEnrichmentData>` with the extra `data` parameter), `ContentEnrichmentErrorCodes.cs` (`encina.content_enrichment.failed`, `instance_replaced`).
2. **Create** `ContentEnrichmentChain.cs`: `public sealed class ContentEnrichmentChain<TMessage>`, constructor `(IEnumerable<IContentEnricher<TMessage>> enrichers, ILogger<ContentEnrichmentChain<TMessage>> logger)`, `EnrichAsync(message, ct)`: passes each result to the next, stops at the first `Left`, turns exceptions into `failed` (a `null` `Right` too), lets `OperationCanceledException` propagate, records the activity and counter.
3. `PublicAPI.Unshipped.txt`, manifest, `changelog.d/244-content-enricher.added.md` through `mechanical-fixer`.
4. Tests: `ContentEnrichmentChainTests.cs` (unit); `ContentEnrichmentChainGuardTests.cs` (null enrichers, logger, message); `tests/Encina.ContractTests/Messaging/ContentEnrichment/ContentEnricherContractTests.cs` (both interfaces with real implementations); `tests/Encina.PropertyTests/Messaging/ContentEnrichment/ContentEnrichmentChainPropertyTests.cs` (order preserved; first `Left` stops; empty chain is identity).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #244 plan, phase 2. Phase 1 merged.
TASK: two interfaces, ContentEnrichmentChain, error codes with unit, guard, contract and property tests.
KEY RULES: Either<EncinaError, T>; apply the maintainer's answers to Design Choices 4 and 5 and to #243 Design Choice 3; never swallow a Left; cancellation propagates.
REFERENCE FILES: src/Encina.Messaging/ContentRouter/ContentRouter.cs, src/Encina/Results/EitherHelpers.cs.
```

</details>

---

### Phase 3: Behavior and Registration (E3)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `ContentEnricherPipelineBehavior.cs`: `public sealed class ContentEnricherPipelineBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : IRequest<TResponse>`, `[PipelineStage(PipelineStage.InputPreparation)]`, constructor `(ContentEnrichmentChain<TRequest> chain, ILogger<...> logger)`. `Handle`: run the chain; on `Left` return it; if the result is not `ReferenceEquals` to the request, return `instance_replaced`; else call `nextStep`.
2. **Create** `ContentEnrichmentServiceCollectionExtensions.cs`: `AddEncinaContentEnricher<TMessage, TEnricher>()` (`TryAddEnumerable` scoped enricher, `TryAddScoped` chain; any message, no behavior) and `AddEncinaRequestContentEnrichment<TRequest, TResponse, TEnricher>()` (the former plus the closed behavior with `TryAddEnumerable`).
3. `PublicAPI.Unshipped.txt`, manifest, `changelog.d/244-content-enricher-behavior.added.md` through `mechanical-fixer`.
4. Tests: `ContentEnricherPipelineBehaviorTests.cs`; `ContentEnrichmentRegistrationTests.cs` (`ValidateOnBuild` and `ValidateScopes`; nothing registered without the call; two enrichers keep order; idempotent registration); `ContentEnricherPipelineBehaviorGuardTests.cs` (constructor, `Handle` arguments, null `services`); `tests/Encina.ContractTests/Messaging/ContentEnrichment/ContentEnricherBehaviorContractTests.cs` (`nextStep` not called on failure); `tests/Encina.IntegrationTests/Messaging/ContentEnrichment/ContentEnrichmentPipelineIntegrationTests.cs` (real `AddEncina`: validator and handler see the enriched value; no database).
5. Under Design Choice 1 B, drop items 1, the second extension and the behavior tests.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #244 plan, phase 3. Phases 1 and 2 merged. nextStep carries no request.
TASK: behavior and the two registration methods, DI, guard, contract and integration tests.
KEY RULES: confirm Design Choices 1 to 3 first; fail closed on a replaced instance; ValidateOnBuild and ValidateScopes; no scoped service in a singleton.
REFERENCE FILES: src/Encina/Abstractions/IPipelineBehavior.cs, src/Encina.Messaging/Recoverability/RecoverabilityServiceCollectionExtensions.cs.
```

</details>

---

### Phase 4: Cross-Cutting Integration (inside E3)

<details>
<summary><strong>Tasks</strong></summary>

1. Assert in the behavior tests that the span, counter and log events appear and carry no message content.
2. Under Design Choice 6 C, add a unit test of an enricher that uses an `ICacheProvider` test double (`Encina.UnitTests` already references `Encina.Caching`), showing a second call does not refetch; under A a new PR adds the wrapper; under B open the follow-up issue.
3. Prove in the integration test that a validator behavior sees the enriched value.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: issue #244 plan, phase 4, inside E3.
TASK: assert telemetry and validation of the enriched request; apply the caching answer.
KEY RULES: ADR-054; no tenant tag until the #2676 helper exists.
REFERENCE FILES: src/Encina.Caching/Abstractions/ICacheProvider.cs.
```

</details>

---

### Phase 5: Documentation and Finalization (E4)

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: `docs/features/content-enricher.md` (chain versus behavior, the instance rule, ordering, failure, caching pattern, how it differs from #340), `src/Encina.Messaging/README.md`, `docs/INVENTORY.md`, `ROADMAP.md`.
2. XML docs with examples; the example in the issue is corrected so the customer lookup returns `Left` on failure and the pipeline variant mutates the instance.
3. `dotnet build --configuration Release` with zero warnings; each flag reaches the per-file targets. No ADR (no new architectural pattern).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: issue #244 plan, phase 5.
TASK: ask docs-writer for the guide, README, INVENTORY and ROADMAP lines; run build and tests; report per-file coverage.
KEY RULES: no hand-typed coverage figures (covref markers).
REFERENCE FILES: docs/features/, .claude/skills/encina-docs/SKILL.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| Enterprise Integration Patterns, Content Enricher | Add data a message lacks from an external source | The enricher interfaces and chain |
| `AGENTS.md` sections 3 and 6 | ROP, privacy, cross-cutting check | Failure semantics, telemetry, matrix |
| ADR-021, ADR-054 | EventIds and telemetry rules | Phase 1 and diagnostics |
| #2184 | Pipeline stage contract | Placement |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IPipelineBehavior`, `PipelineStage` | `src/Encina/Abstractions/`, `src/Encina/Pipeline/Ordering/` | Behavior and stage |
| `IntegrationPatternActivitySource`, `IntegrationPatternMetrics` | `src/Encina.Messaging/Diagnostics/` (created by #243) | Spans and counter |
| `ExceptionLoggingExtensions.ForLogging` | `src/Encina/Diagnostics/RedactedException.cs` | Exception logging |
| `ICacheProvider` | `src/Encina.Caching/Abstractions/` | Caching pattern in application enrichers |
| `ContentRouter` | `src/Encina.Messaging/ContentRouter/` | Pattern shape and tests |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | `MessagingContentEnrichment` = **14250-14299** (14250-14253 used) | 14000-14199 claimed by earlier plans, 14200-14249 by the #243 plan; no other claim found in `EventIdRanges.cs`, the registry, `docs/plans` or open PR diffs on 2026-12-08 |

### Estimated File Count

| PR | New src | Changed src | New tests | Edited tests | Manifest | Other | Files |
|----|---------|-------------|-----------|--------------|----------|-------|-------|
| E1 | 1 | 2 (`EventIdRanges.cs`, Encina PublicAPI) | 1 | 1 | 2 | 1 (registry) | 8 |
| E2 | 4 | 1 (PublicAPI) | 4 | 0 | 1 | 1 (changelog) | 11 |
| E3 | 2 | 1 (PublicAPI) | 5 | 0 | 1 | 1 (changelog) | 10 |
| E4 | 0 | 0 | 0 | 0 | 0 | 4 (docs) | 4 |

The Design Choice 6 C caching test is added to the behavior test file, so no file is added. The interfaces are new, so there are no existing implementers or callers to change.

Per-file coverage targets:

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `ContentEnrichment/ContentEnrichmentChain.cs` | 95 | 40 | 60 | 80 | 50 | Every outcome unit tested; guard covers null arguments; properties run the loop |
| `ContentEnrichment/ContentEnricherPipelineBehavior.cs` | 90 | 50 | 50 | 0 | 60 | Success, `Left` and replaced-instance paths; integration runs the real pipeline |
| `ContentEnrichment/ContentEnrichmentServiceCollectionExtensions.cs` | 90 | 60 | 0 | 0 | 40 | Unit and DI tests drive both methods and the integration test uses them; guard covers the null `services` and a generic constraint cannot be guarded; contract 0 because the file has no interface or abstract type to keep stable (the behavior and chain contract tests cover its output); property 0 because registration has no input space to generate, it is a fixed sequence of `TryAdd` calls |
| `ContentEnrichment/ContentEnrichmentErrorCodes.cs`, the two interfaces | 0 | 0 | 0 | 0 | 0 | Constants and interfaces, no executable code |
| `Diagnostics/ContentEnrichmentLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated `[LoggerMessage]` delegates, no logic; E1 adds an entry `Diagnostics/ContentEnrichmentLog.cs` with `defaultRule` `*Log.cs` and the reason "Source-generated [LoggerMessage] delegates, no logic" to `Encina.Messaging.json`, as `Encina.Cdc.json` does for its log files |

`EventIdRanges.cs` keeps its existing targets. Load and Benchmark tests are not required: no shared state, and the cost is the application's lookup.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #244 (Content Enricher) in pull requests E1 to E4, plan docs/plans/content-enricher-implementation-plan-244.md, after #243 T2.

PROJECT CONTEXT:
Encina, net11.0, pre-1.0. Edit with Edit/Write only; PublicAPI, manifest, changelog through mechanical-fixer; docs through docs-writer. nextStep has no request parameter.

IMPLEMENTATION OVERVIEW:
E1 log class and EventIds 14250-14299. E2 interfaces and chain. E3 behavior, registration, tests. E4 docs.

KEY PATTERNS:
Either<EncinaError, T>; first Left stops; exceptions become encina.content_enrichment.failed; cancellation propagates; no message content in telemetry; TryAdd; DI tests with ValidateOnBuild and ValidateScopes. Confirm Design Choices 1 to 6 first.

REFERENCE FILES:
src/Encina/Abstractions/IPipelineBehavior.cs, src/Encina.Messaging/ContentRouter/, src/Encina.Messaging/Diagnostics/, docs/plans/message-translator-implementation-plan-243.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ✅ Phase 4 | Under the recommendation, a documented and tested `ICacheProvider` pattern; a wrapper API (choice 6 A) or a follow-up issue to be created (6 B) otherwise |
| 2 | OpenTelemetry | ✅ Phase 2 | Shared integration span and counter, pattern `content_enricher` |
| 3 | Structured Logging | ✅ Phases 1, 2 | EventIds 14250-14253, type names and codes only |
| 4 | Health Checks | ❌ N/A | Encina owns no dependency; the application checks its own data sources (the issue marked this Deferred without an issue) |
| 5 | Validation | ✅ Phase 4 | The behavior runs before validation, so validators check the enriched request |
| 6 | Resilience | ❌ N/A | The lookup is application code that composes its own policies; Encina makes no external call (#742 is about transports) |
| 7 | Distributed Locks | ❌ N/A | No shared state |
| 8 | Transactions | ❌ N/A | Read-only, runs before the transaction stage |
| 9 | Idempotency | ❌ N/A | Enrichment only reads; the inbox stage is unaffected |
| 10 | Multi-Tenancy | ❌ N/A | Enrichers resolve from the request scope and read the ambient context; Encina stores no tenant data |
| 11 | Module Isolation | ❌ N/A | Per-type registration in the application's container; no module data is held |
| 12 | Audit Trail | ❌ N/A | No state change; a pipeline step, not an audited operation |

---

## Prerequisites & Dependencies

| Prerequisite | Status | Notes |
|--------------|--------|-------|
| #243 PR T2 (shared diagnostics, OpenTelemetry source) | Planned | Required before E1 |
| #243 answers to Design Choices 3 and 5 | Pending | Return type and registration style |
| #340 | Planned, open | Not blocking under Design Choice 3 A |
| #2184 | Open | Applies the declared stage |

---

## Next Steps

1. Link this plan from #244 and ask the maintainer to answer Design Choices 1 to 6 when work starts.
2. Merge #243 T2, then implement E1 to E4; re-check the 14250-14299 claim before E1.
3. Maintainer action: update the issue's cross-cutting marks and the "Caching integration support" criterion to the answers (this plan never comments on an issue).
