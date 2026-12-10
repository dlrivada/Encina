# Implementation Plan: Request composition (combine multiple queries)

> **Issue**: [#342](https://github.com/dlrivada/Encina/issues/342)
> **Type**: Feature (in-process composition of queries; the issue has open Dilemmas and is larger than one pull request)
> **Complexity**: Medium (new public surface in core, parallel execution, one gated pull request)
> **Estimated Scope**: ~700 lines of production code + ~1600 lines of tests, manifests and documentation; 8 pull requests, about 60 file touches
> **Affected packages**: `Encina` (core). `Encina.AspNetCore` and `Encina.Caching.*` are named by the issue but need no code
> **Provider category**: none (in-process, stores nothing, no SQL)
> **Family**: msg-backpressure planning family. Siblings are cited by issue number only: #341 (fanout), #144, #153, #154; related: #383 and #199 (BFF), #349 (request batching), #354 (streaming), #4380 (`Encina.Resilience`), #4382 (deadline)

---

## Summary

### What exists today (read on 2026-12-03, `origin/main` `11eac770c`)

- A caller composes queries by hand with several `IEncina.Send` calls. There is no `QueryComposer`, `ICompositeQuery<TResult>` or `Compose` member in `src/`.
- Only `IQuery<out TResponse> : IRequest<TResponse>` and its `Unit` form exist (`CqrsContracts.cs`).
- `IEncina` is registered scoped; `Send` has an overload with an explicit `IRequestContext`, which is checked against the ambient identity and tenant (`AmbientRequestContext`).
- **Every `Send` already runs in its own DI scope**: `Encina.RequestDispatcher.ExecuteAsync` creates one (`_scopeFactory.CreateScope()`) and resolves the handler and behaviors from it.
- Each `Send` runs the whole pipeline, so a component that carries `[Cache]` is cached by `QueryCachingPipelineBehavior`.
- `MultiTenancyMarker` is the container signal that multi-tenancy is on.
- `IRequestContext` has no deadline member (#4382 is open).

### Corrections to the issue text

- The issue's Dilemma on scope assumes components share the caller's scope unless a new seam is added. They do not: a plain `Send` per component already gets a fresh scope, so parallel handlers do not share a `DbContext`. The `IScopedRequestSender` seam proposed by the #349 plan does the opposite (send in an existing scope) and is needed only if components must share one. Dilemma 4 is restated accordingly.
- The builder sample cannot work as written: `DashboardData` is a positional record, so the builder needs a seed instance to apply `with` mappings to (Dilemma 6).
- A component that uses a `DbContext` does not see uncommitted changes of a caller that composes inside its own transaction, for the same scope reason.
- `ITenantContext` and `IModuleContext` do not exist.
- The acceptance criterion asks for a "`Send`/`Compose` entry point on `IEncina` or an extension". The recommended Dilemma 8 option A (an executor service) is neither, so choosing it changes that criterion; option D meets it as written.

### Out of scope

- Caching the whole composite as one unit (the issue calls it a later option). Each component is cached by its own `[Cache]`. A declared composite sent as one request (Dilemma 2 option B or C) would be cached by the existing behavior; with the builder only, this plan does not provide it.
- A consistent read across components. Under Dilemma 4 option A each component runs in its own scope; only option C would give one.

### What this plan delivers

- Composition of `IQuery<TResponse>` components into one `Either<EncinaError, TResult>`, with parallel execution of independent components, dependent components, optional components, tenant fail-closed, telemetry and, once #4382 lands, timeouts.
- All of it opt-in; nothing changes for applications that do not use it.

The phases follow the recommended options. A phase that rests on a Dilemma is briefed only after the maintainer answers it.

---

## Design Choices

<details>
<summary><strong>1. Core primitive or part of the BFF aggregation</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The composition primitive lives in core `Encina`; `Encina.BFF` (#383) may consume it** | Usable by internal services and handlers; one tested mechanism | The #383 plan also designs aggregation, so the two designs must be reconciled |
| **B) Fold #342 into the BFF aggregation of #383 and close this issue as a duplicate** | One design and one package | Composition only with the BFF package and its HTTP dependencies |

### Chosen Option: **A — core primitive** (recommended, pending the maintainer)

### Rationale

- A wins when composition is needed outside HTTP front ends; B wins when it is only wanted for client-specific responses.
- The #383 plan's own package and failure Dilemmas are still open. Under A, whichever of the two is implemented second reuses the first mechanism and does not add a parallel one.

</details>

<details>
<summary><strong>2. API surface</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Typed builder only (`QueryComposer.Create(seed).Add(...).Build()`)** | Compile-time safe; one way to do it | No declarative class per composite |
| **B) `ICompositeQuery<TResult>` class sent like any query** | Named, reusable; flows through the pipeline as one request (the whole result can be cached) | `object` results and casts; more ceremony |
| **C) Both, plus a fluent `Compose` extension** | Serves both styles | Three entry points to document and keep consistent |

### Chosen Option: **A — builder only** (recommended, pending the maintainer)

### Rationale

- A wins when composites are assembled at the call site; B wins when one composite is reused across endpoints; C wins when both styles are common.

</details>

<details>
<summary><strong>3. Default policy when a component fails</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) All-or-nothing by default; a component can be marked optional** | No half-built result unless asked for | One mandatory component fails the page |
| **B) Partial success by default, with per-component outcomes** | Resilient dashboards | Every consumer handles missing parts; a richer result type |

### Chosen Option: **A — all-or-nothing, optional per component** (recommended, pending the maintainer)

### Rationale

- A wins when the result is only valid whole; B wins when the components are independent views.
- An optional component that fails leaves its mapping unapplied, is logged and counted `failed`, and the composition goes on.

</details>

<details>
<summary><strong>4. Whether independent components run in parallel, and in which scope</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Parallel by default, one plain `Send` per component (each its own scope)** | The latency gain with no new seam; scoped services are not shared | One connection per component at a time; no shared read transaction |
| **B) Sequential by default, parallel opt-in** | Gentle on connection pools and rate limits | No latency gain by default, which is the point of the feature |
| **C) Components share the caller's scope, through the #349 `IScopedRequestSender` seam, sequentially** | A consistent read inside one transaction | Depends on #349; a shared `DbContext` forbids parallel execution |

### Chosen Option: **A — parallel, own scope** (recommended, pending the maintainer)

### Rationale

- A wins for independent reads; B wins when each component is expensive for a shared resource; C wins when the components must see one consistent snapshot.
- Handlers that share mutable singleton state must already be thread-safe, since concurrent requests reach them today.

</details>

<details>
<summary><strong>5. Which error a failed all-or-nothing composition returns, and what happens to the rest</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The first mandatory failure cancels the others; its `EncinaError` is returned unchanged** | Keeps the component's code and category; fails fast | Only one failure is reported |
| **B) Wait for all and return one aggregate code with the failed component names and codes** | Complete picture | A new code whose category hides the components' categories; slower |

### Chosen Option: **A — first failure, unchanged** (recommended, pending the maintainer)

### Rationale

- A wins for request handling, where the HTTP status should follow the failing component; B wins for diagnostics and batch-like screens.
- The failing component's request type is recorded in the log and span, not by copying messages into the error.

</details>

<details>
<summary><strong>6. How the result is assembled</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A seed value plus pure `Func<TResult, TResponse, TResult>` mappings, applied one at a time in declaration order** | The issue's `with` style; deterministic; no concurrent mutation | The caller builds a seed with placeholder values |
| **B) A typed arity builder: components accumulate types and `Build` takes one combine function** | No placeholders; the compiler checks completeness | Generated overloads and a hard limit on components |
| **C) A mutable accumulator class** | Short call sites | Mutable DTOs; ordering matters if mappings run concurrently |

### Chosen Option: **A — seed and mappings** (recommended, pending the maintainer)

### Rationale

- A wins with immutable records; B wins when placeholders are unacceptable; C wins when results are already mutable classes.

</details>

<details>
<summary><strong>7. How a dependent query names what it depends on</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A typed handle returned by `Add`; `AddDependent(handle, response => query, map)`** | Precise graph; a component waits only for what it needs | The handle makes the fluent chain use `out` parameters or variables |
| **B) The factory receives the result assembled so far** | No handles | Waits for every earlier component; reads placeholders silently |
| **C) The factory receives the previous component's response, as in the issue sample** | Shortest | "Previous" is ambiguous once components run in parallel |

### Chosen Option: **A — typed handle** (recommended, pending the maintainer)

### Rationale

- A wins with several independent and dependent components; B wins for two or three sequential steps; C wins only for a single chain.
- Handles refer only to earlier components, so a cycle cannot be expressed. A component that depends on an optional one must itself be optional, checked at `Build`; it is `skipped` when its dependency failed.

</details>

<details>
<summary><strong>8. How a built composite is executed</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An injected `IQueryCompositionExecutor` (`ExecuteAsync(composite, ct)` and an overload with `IRequestContext`)** | Plain DI; logging, telemetry and the tenant gate have their services | Not the issue's `encina.Send(composite)` spelling |
| **B) The composite is an `IRequest<TResult>` sent with `Send`** | One entry point; the composite passes through behaviors | Needs a handler registration per result type, because the open generic shape does not fit `IRequestHandler<,>` |
| **C) A static extension on `IEncina` with no registered services** | No registration | Cannot read `MultiTenancyMarker`, so it cannot fail closed; excluded by `AGENTS.md` section 3 |
| **D) A `Compose` member on `IEncina`, implemented by `Encina`** | Meets the acceptance criterion as written; `Encina` can read `MultiTenancyMarker`, so it fails closed; no extra registration | A new member on the public `IEncina` and on every implementation and fake; the composition logic lands in the central class |

### Chosen Option: **A — executor service** (recommended, pending the maintainer)

### Rationale

- A wins for a builder at the call site and a small `IEncina`; B wins if Dilemma 2 is answered with the declared composite class; D wins when the issue's spelling on the publisher matters. C is listed only to record why it does not qualify.
- Under D, phase 3 adds the member and the fake support instead of the executor interface and its registration, and its file list is re-checked before the brief.

</details>

<details>
<summary><strong>9. A composition with no tenant in a multi-tenant application</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Always denied** | Nothing to misconfigure | Reference-data compositions are impossible without a tenant |
| **B) Denied by default, with an explicit per-composite opt-out that is logged** | Covers tenant-less reads | One more switch to audit |

### Chosen Option: **A — always denied** (recommended, pending the maintainer)

### Rationale

- A wins when every request in the application is tenant-bound; B wins when the application composes global reference data. Either way the default is to deny (design choice 11).

</details>

<details>
<summary><strong>10. Components run their full pipeline</strong></summary>

**Class:** Settled
**Settled by:** the issue (Summary and Alternatives Considered 4), `src/Encina/Dispatchers/Encina.RequestDispatcher.cs` (every dispatch runs the pipeline)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Each component is dispatched as a request, only `IQuery<TResponse>` types accepted** | Caching, validation, authorization, tracing and logging apply unchanged | One dispatch per component |
| **B) Call handlers directly** | Less overhead | Bypasses behaviors, which the issue rejects |

### Chosen Option: **A — full pipeline**

### Rationale

- Restricting to `IQuery<TResponse>` keeps the feature read-only, as its title says.

</details>

<details>
<summary><strong>11. Context and tenant</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 3 (gates fail closed), SPEC-002 DEC-006, ADR-062 R3, the issue (Alternatives Considered 5)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Components run under the caller's context; with `MultiTenancyMarker` registered and no tenant, the composition is denied by default with a coded `Left` before any component is sent** | Fails closed | Tenant-less compositions need a decision (design choice 9) |
| **B) Send anyway and let each component decide** | Nothing to add | Fails open for components without their own gate |

### Chosen Option: **A — same context, deny by default without tenant**

### Rationale

- Error `encina.query.composition.tenant_required`, category `InvalidRequest`. No identifier is built from the tenant, so no reserved tenant segment is composed.

</details>

<details>
<summary><strong>12. Results, errors and telemetry names</strong></summary>

**Class:** Settled
**Settled by:** ADR-001, ADR-006, ADR-062 (R5, and the `Internal` default), the issue (Observability Details table), ADR-054 point 4, D3 and D4

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Either` with categorized codes; the issue's instruments and spans on the core `Encina` source and meter** | Follows the rules and the issue | Tenant tag cardinality, as D4 accepts |
| **B) Exceptions, uncategorized codes or new names** | None | Forbidden or contradicts the issue |

### Chosen Option: **A — coded `Left` and the issue's names**

### Rationale

- A caller-supplied assembly delegate that throws becomes `encina.query.composition.mapping_failed` (`Internal`: no ADR-062 rule names this case, so it takes the default category); caller cancellation is `encina.query.composition.cancelled` (`Cancelled`). Instruments: `encina.query.composition.duration` (`s`) and `encina.query.composition.components` (tag `encina.query.composition.outcome`: `succeeded`, `failed`, `skipped`); spans `encina.query.composition` and `encina.query.composition.component`; the tenant id as attribute and tag only when multi-tenancy is on; request type names on spans only.

</details>

<details>
<summary><strong>13. Opt-in</strong></summary>

**Class:** Settled
**Settled by:** the issue (Alternatives Considered 6), AGENTS.md section 1 (pay-for-what-you-use)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Nothing changes unless the application uses the composer** | No cost for others | One step to opt in |
| **B) Registered by `AddEncina`** | No step | Cost and surface for everyone |

### Chosen Option: **A — opt-in**

### Rationale

- The mechanism follows design choice 8; under its option D opting in is calling the member.

</details>

<details>
<summary><strong>14. A component whose Send throws</strong></summary>

**Class:** Dilemma

The request dispatcher turns caller cancellation into a `Left` and lets every other exception propagate, as a bug (`src/Encina/Dispatchers/Encina.RequestDispatcher.cs`). Under every option the composition cancels as design choice 5 says and awaits every started component before it returns or throws.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The exception propagates, as from a plain `Send`; the other components are cancelled and awaited first** | One contract for `Send` and composition; a bug is not hidden | An optional component that throws fails the whole composition |
| **B) The exception is caught as `Left` `encina.query.composition.component_failed` (`Internal`), logged through `ForLogging()`; an optional component then only counts `failed`** | Optional means the page survives | A bug in a handler becomes a result, unlike a plain `Send` |

### Chosen Option: **A — propagate** (recommended, pending the maintainer)

### Rationale

- A wins when composition must behave like the calls it replaces; B wins when optional components must never take the result down.

</details>

<details>
<summary><strong>15. The caller's idempotency key</strong></summary>

**Class:** Dilemma

When the composition runs at an entry point, or with an explicit context, a `Send` keeps the context's idempotency key; only a nested dispatch drops it (`AmbientRequestContext.Resolve`). All components would then share one key, and the inbox key does not include the request type (#3437).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Clear it per component (`context.WithIdempotencyKey(null)`), as the #349 plan does per item** | No component receives another's cached response | An idempotency behavior on a component has no key |
| **B) Pass the context unchanged** | Nothing to add | Components can collide in the idempotency stores |
| **C) Derive one key per component from the caller's key and the component position** | Keeps idempotency per component | Position-based keys change when the composite changes; a new key format to govern |

### Chosen Option: **A — clear the key** (recommended, pending the maintainer)

### Rationale

- A wins for read-only components, which is what this feature accepts; C wins if a component query must be idempotent across retries; B wins only if no component ever has an idempotency behavior.

</details>

<details>
<summary><strong>16. The outcome counted for a component cancelled by the first mandatory failure</strong></summary>

**Class:** Dilemma

This choice exists only under design choice 5 option A. A component that has not started is covered by the same answer.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `skipped`** | `failed` counts only real failures | `skipped` mixes cancelled and never started components |
| **B) `failed`** | Every component that gave no result is visible as such | One failure inflates the failure count |
| **C) Not counted** | No ambiguity in either value | The outcomes no longer add up to the number of components |

### Chosen Option: **A — `skipped`** (recommended, pending the maintainer)

### Rationale

- A wins when `failed` drives alerts; B wins when dashboards count missing data; C wins when only completed work is measured.

</details>

---

## Implementation Phases

Eight pull requests, merged in this order; each compiles and passes alone, with at most 15 files and 1500 lines. Coverage manifest, `PublicAPI.Unshipped.txt` and the changelog fragment are written through `mechanical-fixer`.

**Merge order for shared files.** `EventIdRanges.cs`, the block registry and the allocation test are shared with #341, #144 and #153; `coverage-manifest/Encina.json` and `PublicAPI.Unshipped.txt` with any core work: the pull request that merges second rebases. The core files of #341 (dispatcher, notification options) are not touched here.

### Phase 1: EventId range (PR-1, 4 files, ~15 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `src/Encina/Diagnostics/EventIdRanges.cs`: `QueryComposition = (12790, 12799)`.
2. **Modify** `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md` (field row and block row), `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```
CONTEXT:
- Issue #342, plan docs/plans/query-composition-implementation-plan-342.md. The 12750-12799 slot is shared by the family: #144 12750-12759, #153 and #154 12760-12779, #341 12780-12789, #342 12790-12799.

TASK:
Register EventIdRanges.QueryComposition (12790, 12799) in the four files.

KEY RULES:
- Re-read the registry and EventIdRanges.cs on origin/main first; if the ids are taken, take the next free 50 slot of the area's current block (fill its unused tail first, per AGENTS.md section 7; open the next 1000 block only when it is full) and say so in the PR.

REFERENCE FILES:
- src/Encina/Diagnostics/EventIdRanges.cs
- docs/engineering/eventid-block-registry.md
```

</details>

### Phase 2: Builder and composite model (PR-2, 10 files, ~400 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** in `src/Encina/Composition/`: `QueryComposer.cs` (`Create<TResult>(TResult seed)`), `CompositeQueryBuilder.cs` (`Add<TResponse>(IQuery<TResponse> query, Func<TResult, TResponse, TResult> map)`, `Build()`; `Build` with no component throws `InvalidOperationException`, a programming error), `CompositeQuery.cs` (immutable), `QueryComponentHandle.cs`, `QueryComponent.cs` (internal typed component, no reflection).
2. **Tests:** `tests/Encina.UnitTests/Core/QueryComposerTests.cs`, `tests/Encina.GuardTests/Core/QueryComposerGuardTests.cs`.
3. **Modify** `.github/coverage-manifest/Encina.json`, `src/Encina/PublicAPI.Unshipped.txt`; **create** `changelog.d/342-query-composition.added.md`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```
CONTEXT:
- Dilemmas 2, 6 and 7 (pending; the plan assumes A, A, A).

TASK:
Add the builder and the immutable composite.

KEY RULES:
- IQuery<TResponse> components only; XML docs with an example; a built composite is reusable and not mutated by later builder calls.

REFERENCE FILES:
- src/Encina/Abstractions/CqrsContracts.cs
```

</details>

### Phase 3: Executor, parallel execution and tenant gate (PR-3, 12 files, ~500 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina/Composition/IQueryCompositionExecutor.cs` (`ValueTask<Either<EncinaError, TResult>> ExecuteAsync<TResult>(CompositeQuery<TResult> composite, CancellationToken cancellationToken = default)` and the overload with `IRequestContext`), `QueryCompositionExecutor.cs` (internal; `IEncina`, `IRequestContextAccessor`, `IServiceProviderIsService`), `QueryCompositionErrorCodes.cs` (`tenant_required`, `cancelled`, `mapping_failed`, categories as in design choices 11 and 12), `QueryCompositionServiceCollectionExtensions.cs` (`AddEncinaQueryComposition()`, `TryAddScoped`; it calls `AddEncinaRequestIdentity()` for the accessor and **requires `AddEncina`** for `IEncina`: without it, `ValidateOnBuild` fails naming `IEncina`, and without validation resolving the executor throws; the XML documentation says so). Under Dilemma 14 option B the codes include `component_failed` (`Internal`).
2. **Modify** `QueryComponent.cs` (send through `IEncina`; the caller's context, explicit or ambient, passed on with its idempotency key treated as Dilemma 15 says).
3. Independent components run with `Task.WhenAll`; the first mandatory failure cancels a linked token and its error is returned unchanged; mappings are applied after completion, in declaration order. Every started task is awaited, also when a component throws (Dilemma 14); the cancelled siblings' `Left` is never reported as the failure.
4. **Tests:** `tests/Encina.UnitTests/Core/QueryCompositionExecutorTests.cs` (real `Encina`, parallelism proven with gates, context and ambient isolation, a throwing component, the idempotency key each component receives, DI with `ValidateOnBuild` and `ValidateScopes` with and without `AddEncina`), `tests/Encina.GuardTests/Core/QueryCompositionExecutorGuardTests.cs`, `tests/Encina.ContractTests/Core/QueryCompositionExecutorContractTests.cs` (the real executor), `tests/Encina.PropertyTests/Core/QueryCompositionPropertyTests.cs` (equals the sequential composition for pure handlers; any mandatory failure is a `Left`).
5. **Modify** manifest, PublicAPI, changelog fragment.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```
CONTEXT:
- IEncina is registered scoped and every Send creates its own scope. Dilemmas 4, 5, 8, 9, 14 and 15 (pending; the plan assumes A).

TASK:
Execute independent components in parallel and add the registration and the tenant gate.

KEY RULES:
- Never log or copy EncinaError.Message; exceptions through ForLogging(); OperationCanceledException from the caller's token returns the cancelled code.
- Deny before sending anything when multi-tenancy is on and there is no tenant.

REFERENCE FILES:
- src/Encina/Core/AmbientRequestContext.cs
- src/Encina/Abstractions/MultiTenancyMarker.cs
- src/Encina/Core/ServiceCollectionExtensions.cs
```

</details>

### Phase 4: Dependent and optional components (PR-4, 10 files, ~400 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `CompositeQueryBuilder.cs` (`AddDependent`, `optional`), `QueryComponent.cs`, `QueryCompositionExecutor.cs` (a component starts when its dependency is `Right`).
2. **Tests:** `tests/Encina.UnitTests/Core/QueryCompositionDependencyTests.cs`, `tests/Encina.PropertyTests/Core/QueryCompositionDependencyPropertyTests.cs` (no component starts before its dependency; each component runs at most once), `tests/Encina.GuardTests/Core/QueryCompositionDependencyGuardTests.cs` (null factory, foreign handle).
3. **Modify** manifest, PublicAPI, changelog fragment, and `QueryComponentHandle.cs`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```
CONTEXT:
- Dilemmas 3 and 7 (pending; the plan assumes A).

TASK:
Add dependent and optional components.

KEY RULES:
- A handle from another builder is rejected; a component depending on an optional one must be optional; a skipped component is counted skipped; a throwing factory is mapping_failed.

REFERENCE FILES:
- src/Encina/Composition/QueryCompositionExecutor.cs
```

</details>

### Phase 5: Observability (PR-5, 6 files, ~250 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina/Diagnostics/QueryCompositionDiagnostics.cs` (meter `Encina`, instruments and spans of design choice 12) and `QueryCompositionLog.cs` (12790 started, 12791 completed, 12792 failed by error code, 12793 optional component failed, 12794 rejected without tenant; 12795-12799 spare).
2. **Modify** the executor (cancelled siblings counted as Dilemma 16 says); **test** `tests/Encina.UnitTests/Core/QueryCompositionDiagnosticsTests.cs` (listeners, tenant tag on and off, the outcome of a cancelled sibling).
3. **Modify** manifest and changelog fragment.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```
CONTEXT:
- ADR-054 point 4, D3, D4; Encina.OpenTelemetry already adds the "Encina" source and meter. Dilemma 16 (pending).

TASK:
Instrument the executor.

KEY RULES:
- Codes only in logs and tags; seconds; no _total; tenant tag only with multi-tenancy.

REFERENCE FILES:
- src/Encina/Composition/QueryCompositionExecutor.cs
- src/Encina/Diagnostics/EventIdRanges.cs
```

</details>

### Phase 6: Scope safety, caching, benchmark and load justification (PR-6, 4 files, ~300 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `tests/Encina.IntegrationTests/Concurrency/QueryCompositionScopeIntegrationTests.cs` (`[Collection("EFCore-PostgreSQL")]`: parallel components over a real `DbContext` do not collide), `tests/Encina.UnitTests/Core/QueryCompositionCachingTests.cs` (a `[Cache]` component hits the cache inside a composition), `tests/Encina.BenchmarkTests/Encina.Benchmarks/QueryCompositionBenchmarks.cs` (against hand-written parallel `Send`), `tests/Encina.LoadTests/Core/QueryComposition.md` (justification: parallelism is bounded by the number of components and each is a normal request).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```
CONTEXT:
- Every Send has its own scope; the integration test proves it.

TASK:
Add the integration test, the caching test, the benchmark and the justification.

KEY RULES:
- Shared collection fixture; ClearAllDataAsync; BenchmarkSwitcher; outputs under artifacts/.

REFERENCE FILES:
- tests/Encina.IntegrationTests/ (Collections.cs files)
- src/Encina.Caching/Behaviors/QueryCachingPipelineBehavior.cs
```

</details>

### Phase 7: Timeouts (PR-7, 10 files, ~350 lines, after #4382)

<details>
<summary><strong>Tasks</strong></summary>

1. Prerequisite: `IRequestContext` carries the deadline (#4382, ADR-055 R6). **Create** `src/Encina/Composition/QueryCompositionOptions.cs` (composition and per-component timeouts); **modify** the registration extension, builder, executor and `QueryCompositionErrorCodes.cs` (`timeout` and `component_timeout`, both `Timeout`).
2. **Tests:** `tests/Encina.UnitTests/Core/QueryCompositionTimeoutTests.cs` (`FakeTimeProvider`), `tests/Encina.GuardTests/Core/QueryCompositionOptionsGuardTests.cs`.
3. **Modify** manifest, PublicAPI, changelog fragment.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```
CONTEXT:
- Gated on #4382. The earlier deadline always wins.

TASK:
Add the timeouts through the context deadline.

KEY RULES:
- TimeProvider only; a timed-out optional component is a failed optional component; validate that timeouts are positive.

REFERENCE FILES:
- docs/plans/pipeline-token-deadline-implementation-plan-4382.md
```

</details>

### Phase 8: Documentation and ADR (PR-8, 6 files, ~300 lines)

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: `docs/features/query-composition.md` (usage, an endpoint sample, composing versus batching, scope and transaction behavior), `src/Encina/README.md`, `docs/INVENTORY.md`, `ROADMAP.md`, an ADR for Dilemmas 1, 2, 4, 8, 14 and 15 (ADR number assigned when the ADR pull request opens) and `docs/architecture/adr/index.md`.
2. Verification: XML documentation (summary, remarks, parameters, returns, example) on every new public API of the earlier phases; `dotnet build Encina.slnx --configuration Release` with 0 errors and 0 warnings; `dotnet test Encina.slnx --configuration Release` passing, with every applicable flag at its manifest target.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 8</strong></summary>

```
CONTEXT:
- Document merged behavior only.

TASK:
Write the feature page, the README and index updates and the ADR.

KEY RULES:
- encina-docs skill; no typed coverage figures.

REFERENCE FILES:
- docs/plans/query-composition-implementation-plan-342.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Requirement | Key Details |
|----------|-------------|-------------|
| ADR-001, ADR-006 | Railway results | Design choice 12 |
| ADR-062 | One category per code; no `FailedPrecondition` before #3420 | `InvalidRequest`, `Internal`, `Cancelled`, `Timeout` |
| ADR-054 point 4, D3, D4 | Names, units, tenant tag | Design choice 12 |
| ADR-055 R6 | Deadline in the context | Phase 7 |
| SPEC-002 DEC-006 | Fail closed | Design choice 11 |
| Gateway Aggregation, GraphQL composition | Industry comparison | Design choices 1 and 10 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|----------------------|
| `IEncina.Send`, `IQuery<TResponse>` | `src/Encina/Abstractions/` | Component dispatch |
| Per-dispatch DI scope | `src/Encina/Dispatchers/Encina.RequestDispatcher.cs` | Parallel safety |
| `IRequestContextAccessor`, `AmbientRequestContext` | `src/Encina/Core/`, `src/Encina/Abstractions/` | Context and tenant |
| `MultiTenancyMarker` | `src/Encina/Abstractions/MultiTenancyMarker.cs` | Tenant gate |
| `QueryCachingPipelineBehavior` | `src/Encina.Caching/Behaviors/` | Per-component caching |
| `EncinaDiagnostics.ActivitySource`, meter `Encina` | `src/Encina/Diagnostics/` | Spans and instruments |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina` (new field `QueryComposition`) | 12790-12799 | Ids 12790-12794 used, packed; the rest spare. Family sub-range of the 50-id slot 12750-12799: 12750-12759 #144, 12760-12779 #153 and #154, 12780-12789 #341; 12800 onwards belongs to other plans |

Per #4790 (decided), the 12200-12999 tail is filled first.

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production, new | 12 | Builder, composite, component, handle, executor, codes, registration, diagnostics, log, options |
| Production, edited | about 12 touches | Executor, builder, component, event ranges |
| Tests | about 16 | Unit, guard, contract, property, integration, benchmark, justification |
| Manifests, PublicAPI, changelog | about 15 touches | Over the pull requests |
| Documentation | 6 | Phase 8 |
| **Total** | **about 62 touches** | PR-1 4, PR-2 10, PR-3 12, PR-4 10, PR-5 6, PR-6 4, PR-7 10, PR-8 6 |

### Per-file coverage targets

`Encina` grants `Encina.GuardTests`, `Encina.ContractTests` and `Encina.PropertyTests` access to internals. Existing manifest values are kept. Every non-zero guard value names its guard test, added in the pull request that creates the file.

| File | Unit | Guard | Property | Contract | Integration | Guard test (PR) | Justification |
|------|-----:|------:|---------:|---------:|------------:|-----------------|---------------|
| `Composition/QueryComposer.cs` | 95 | 80 | 0 | 0 | 0 | `QueryComposerGuardTests` (2) | One checked factory method; property 0: no invariant of its own; contract 0: implements no interface. |
| `Composition/CompositeQueryBuilder.cs` | 95 | 70 | 0 | 0 | 0 | `QueryComposerGuardTests` (2), `QueryCompositionDependencyGuardTests` (4) | Argument checks on every `Add`; property 0: ordering invariants are property-tested through the executor, whose file carries that target; contract 0: implements no interface. |
| `Composition/CompositeQuery.cs`, `QueryComponentHandle.cs` | 90 | 40 | 0 | 0 | 0 | `QueryComposerGuardTests` (2) | Small immutable holders reached while building; property 0: no logic to hold invariants; contract 0: no interface. |
| `Composition/QueryComponent.cs` | 90 | 40 | 0 | 0 | 0 | `QueryComposerGuardTests` (2) | Internal, constructed by every builder call; property 0: its behavior is observable only through the executor; contract 0: no public interface. |
| `Composition/IQueryCompositionExecutor.cs` | 0 | 0 | 0 | 0 | 0 | none | Interface with no executable code. |
| `Composition/QueryCompositionExecutor.cs` | 92 | 40 | 60 | 60 | 0 | `QueryCompositionExecutorGuardTests` (3) | Null arguments and the tenant denial in guard tests; outcomes in unit, property and contract tests. |
| `Composition/QueryCompositionErrorCodes.cs` | 0 | 0 | 0 | 0 | 0 | none | Constants only. |
| `Composition/QueryCompositionServiceCollectionExtensions.cs` | 95 | 70 | 0 | 0 | 0 | `QueryCompositionExecutorGuardTests` (3) | Null `services` check and the registration path; property 0: no invariant; contract 0: a static registration class implements no interface. |
| `Composition/QueryCompositionOptions.cs` | 95 | 70 | 0 | 0 | 0 | `QueryCompositionOptionsGuardTests` (7) | Setters reject non-positive timeouts; property 0: each rule is one comparison covered by unit and guard cases; contract 0: no interface. |
| `Diagnostics/QueryCompositionDiagnostics.cs`, `QueryCompositionLog.cs` | 80 | 0 | 0 | 0 | 0 | none | Internal recording and generated logging: guard 0, no argument checks to reach; property 0, no invariant; contract 0, no interface. |
| `Diagnostics/EventIdRanges.cs` | 95 | 0 | 0 | 0 | 0 | none | Constants read by the allocation tests: guard 0, no parameters; property 0 and contract 0, no logic and no interface. |

The integration test of Phase 6 proves behavior (scope safety); no file carries an integration target, because the composer touches no database.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Combined prompt for all phases</strong></summary>

```
PROJECT CONTEXT:
Encina is a pre-1.0 .NET 10 / C# 14 library; no backward compatibility, no [Obsolete]. Issue #342 adds opt-in composition of queries in core. Dilemmas 1 to 9 and 14 to 16 are pending the maintainer: do not brief a phase before its Dilemmas are answered.

IMPLEMENTATION OVERVIEW:
PR-1 range; PR-2 builder; PR-3 executor and tenant gate; PR-4 dependent and optional components; PR-5 observability; PR-6 integration, caching, benchmark; PR-7 timeouts after #4382; PR-8 docs and ADR.

KEY PATTERNS:
- Coded Left with a declared category; never EncinaError.Message in logs, tags or details.
- One Send per component, each in its own scope; fail closed without a tenant; TimeProvider.
- PublicAPI, manifests and changelog through mechanical-fixer; documentation through docs-writer.

REFERENCE FILES:
- docs/plans/query-composition-implementation-plan-342.md
- src/Encina/Dispatchers/Encina.RequestDispatcher.cs
- src/Encina/Core/AmbientRequestContext.cs
- src/Encina/Abstractions/MultiTenancyMarker.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ✅ | Per component through `[Cache]` (test in Phase 6); caching the whole composite is out of scope (see Out of scope). |
| 2 | OpenTelemetry | ✅ | Phase 5. |
| 3 | Structured Logging | ✅ | Phase 5: ids 12790-12794. |
| 4 | Health Checks | ❌ | No dependency of its own. |
| 5 | Validation | ✅ | Each component is validated by its pipeline; the builder checks its own arguments. |
| 6 | Resilience | ⏭️ | Components keep their own policies; timeouts in Phase 7 (#4382, #4380). |
| 7 | Distributed Locks | ❌ | Read-only. |
| 8 | Transactions | ❌ | The composition mutates no data; a consistent read across components is out of scope under Dilemma 4 option A (see Out of scope). |
| 9 | Idempotency | ❌ | Queries only; the caller's key is handled per Dilemma 15. |
| 10 | Multi-Tenancy | ✅ | Context propagation, fail-closed gate, tenant tag. |
| 11 | Module Isolation | ❌ | Each component is its own dispatch through its own module behaviors, so the composition adds no module boundary of its own. |
| 12 | Audit Trail | ❌ | The issue marks it deferred for read audit; no work is needed: the composition reads no data itself, each component audits as a request, and read audit (`IReadAuditStore`, ADR-036) records at the repository each handler reads through. |

---

## Prerequisites & Dependencies

| Item | Needed by | State |
|------|-----------|-------|
| #383 BFF aggregation (and #199) | Design choice 1 | Open, plan on main; reconcile before Phase 2 |
| #349 `IScopedRequestSender` | Only if Dilemma 4 option C | Open, plan on main |
| #4382 deadline in the context | Phase 7 | Open |
| #4380 `Encina.Resilience` | Not blocking | Open |

---

## Next Steps

1. The maintainer answers Dilemmas 1 to 9 and 14 to 16 when work on #342 starts, Dilemma 1 first; the answers go in `## Maintainer Decisions`.
2. Open the split as sub-issues in the order of the phases and brief pull requests 1 and 2 first.
3. Agree with the #383 lane which of the two is implemented first.
