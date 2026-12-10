# Implementation Plan: Message Splitter (Decompose a Composite Message into Sub-Messages)

> **Issue**: [#245](https://github.com/dlrivada/Encina/issues/245)
> **Type**: Feature (Enterprise Integration Pattern, orchestration)
> **Related**: #243 (Message Translator; owns the shared EIP diagnostics and registration style), #244 (Content Enricher, same family), #246 (Aggregator, the natural consumer of the split metadata; planned in `docs/plans/message-aggregator-implementation-plan-246.md`), #250 (same family), ADR-001, ADR-021, ADR-052, ADR-054
> **Complexity**: Medium (small surface; the design weight is the sub-message metadata and partial failure)
> **Estimated Scope**: ~450 lines of production code + ~1000 lines of tests, in four pull requests of at most 15 files

---

## Summary

### What exists today (read on 2026-12-09, `main` `84323ad86`, `net11.0`)

- No `IMessageSplitter`, `IAsyncMessageSplitter` or `SplitterOrchestrator` exists in `src/`. `src/Encina.Messaging/ScatterGather/` is the opposite shape (one request fanned out to several handlers, then gathered) and does not split a message.
- `IEncina` dispatches with `Send<TResponse>(IRequest<TResponse>, IRequestContext, CancellationToken)` and `Publish<TNotification>(TNotification, IRequestContext, CancellationToken)`, both returning `ValueTask<Either<EncinaError, ...>>` (`src/Encina/Abstractions/IEncina.cs`). `IRequestContext` carries `CorrelationId`, `TenantId`, `Metadata` and `WithMetadata(key, value)`, so a sub-message dispatched with a derived context goes through the full pipeline (validation, authorization, transaction) without touching the domain type.
- A pipeline behavior cannot replace or fan out a request: `RequestHandlerCallback<TResponse>` takes no request (`src/Encina/Abstractions/RequestHandlerDelegate.cs`). The splitter is therefore an orchestrator the application (or a handler) calls, as `SagaOrchestrator` and `ScatterGatherRunner` are called.
- `Encina.Messaging` references only `Encina`. The #243 plan (T2) creates the shared `Encina.Messaging.Integration` `ActivitySource`, the `encina.integration.operations` counter and the OpenTelemetry subscription; this plan reuses them.

### What this plan delivers

- Namespace `Encina.Messaging.Splitting`: `IMessageSplitter<TComposite, TElement>`, `IAsyncMessageSplitter<TComposite, TElement>`, `SplitInfo` (correlation id, sequence, total, last marker, carried in the request context), `SplitterOrchestrator` (`SendAllAsync` and `PublishAllAsync`), `SplitResult`, error codes.
- Registration `AddEncinaMessageSplitter<TComposite, TElement, TSplitter>()` and `AddEncinaAsyncMessageSplitter<...>()`, opt-in, with telemetry on the shared EIP source (pattern `splitter`).
- Provider category: none (in-process, stateless). Affected packages: `Encina.Messaging`, `Encina` (EventId range only), tests, docs.

---

## Design Choices

<details>
<summary><strong>1. Error semantics of the splitter</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The splitter is a pure projection (filed signatures); an exception it throws becomes `Left` `encina.splitter.split_failed`, and the orchestrator returns `Either`** | Matches the filed interfaces; trivial to implement; the orchestrator owns every `Left` | A business failure is expressed only by throwing |
| **B) The splitter returns `Either<EncinaError, ...>` itself (per call for sync, per element for async)** | Business failures are typed; no exception for control flow | Larger interface than filed; every implementation wraps its result |

### Chosen Option: **A - Pure projection, orchestrator returns `Either`** (recommended, pending the maintainer)

### Rationale

- A wins for the common case (project line items); B wins when splitting validates the composite (a malformed document) and the failure is a normal outcome. Under both, `OperationCanceledException` propagates and the orchestrator never reports success when a part failed.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Where correlation, sequence and total travel</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Properties on each sub-message, as in the issue example** | Explicit; serialized with the message | Every element type must declare them; the splitter author can forget or falsify them |
| **B) `SplitInfo` in `IRequestContext.Metadata` (key `encina.split`), set by the orchestrator; `SplitInfo.From(context)` reads it; `CorrelationId` is the context's** | Domain messages stay clean; the orchestrator guarantees the values; the Aggregator (#246) reads the same record | Not carried across a transport hop unless the transport copies metadata; in-process dispatch only |

### Chosen Option: **B - `SplitInfo` in the request context** (recommended, pending the maintainer)

### Rationale

- B wins for in-process fan-out, where the pipeline and the Aggregator read the context; A wins when sub-messages leave the process through a transport that drops context metadata. A message that needs the values on the wire can copy them from `SplitInfo` to its own property.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Dispatch order and concurrency</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Sequential, in split order** | Order preserved; deterministic tests; one scope at a time | Slow for large composites |
| **B) Parallel with `MaxDegreeOfParallelism` in options** | Meets the "parallel processing" motivation | Order lost; concurrent handlers; failure ordering undefined |

### Chosen Option: **A - Sequential** (recommended, pending the maintainer)

### Rationale

- A wins by default (the Aggregator copes with any order but ordering is the safe baseline); B wins for large independent batches and can be added as an option without changing the interfaces.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Partial failure</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Stop at the first `Left`; return it with the count already dispatched in the error details** | Fail fast; no wasted work; simple | The rest of the composite is not processed |
| **B) Dispatch every element; return a `Left` `encina.splitter.partial_failure` carrying all error codes** | Maximum progress | Later elements run after an earlier failure (side effects) |

### Chosen Option: **A - Stop at the first `Left`** (recommended, pending the maintainer)

### Rationale

- A wins for dependent elements; B wins for independent line items where one bad item must not block the rest. Neither may report success (`AGENTS.md` section 3). Already dispatched elements are not rolled back; compensation belongs to a saga.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Streaming total and the empty composite</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `SplitInfo.Total` is `int?` (null for the async splitter); `IsLast` is set through a one-element look-ahead; an empty composite is a success with zero dispatched** | Streaming stays lazy; the Aggregator can complete on the last marker | An aggregator waiting for N elements never sees any for an empty composite |
| **B) The async splitter must buffer to know the total; an empty composite is a `Left` `encina.splitter.empty`** | Total always known; the empty case is visible | Defeats streaming; an empty list may be legitimate |

### Chosen Option: **A - Nullable total, look-ahead, empty is success** (recommended, pending the maintainer)

### Rationale

- A wins for large streams; B wins when every consumer needs the total up front. The one-element look-ahead means a failed enumeration is reported before the held element is dispatched.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Registration of conflicting splitters</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One splitter per `(TComposite, TElement)`; registering a different implementation for the same pair throws `InvalidOperationException` at registration; the same implementation is idempotent (`TryAddScoped`)** | A conflict is a startup error, never a silent first-wins | A pair cannot have two strategies |
| **B) `TryAdd` and ignore the second** | No exception | The wrong splitter may run unnoticed |

### Chosen Option: **A - Reject conflicts at registration** (recommended, pending the maintainer)

### Rationale

- A wins because a duplicate is a configuration error; B wins only if modules are expected to register defaults the application overrides, which the splitter has no case for.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Dispatch verbs, activation, shared pieces</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `SendAllAsync<TResponse>` for `IRequest<TResponse>` elements and `PublishAllAsync` for notifications; opt-in registration; shared #243 telemetry; no message content in logs or tags** | Follows the two verbs of `IEncina`; complies with the rules | Two methods |
| **B) A single method with a delegate** | One method | Hides which verb runs; weaker typing |

### Chosen Option: **A - Two verbs, rules and shared pieces**

### Rationale

- `IEncina` has exactly two dispatch verbs, and each sub-message must traverse the pipeline; features are opt-in and errors are `Either`.

**Class:** Settled
**Settled by:** `src/Encina/Abstractions/IEncina.cs` (`Send`, `Publish`); `AGENTS.md` section 1 (opt-in) and section 3 (ROP, errors never swallowed, privacy); ADR-054; #243 plan (shared pieces)

</details>

---

## Implementation Phases

### Delivery order and size

| PR | Phase | Content | Files |
|----|-------|---------|-------|
| S1 | 1 | Log class and EventId range | 8 |
| S2 | 2 | Contracts, `SplitInfo`, orchestrator, error codes | 14 |
| S3 | 3, 4 | Registration, integration test, justifications | 9 |
| S4 | 5 | Documentation | 4 |

S1 needs #243 PR T2 merged (shared source and counter).

### Phase 1: Logging and EventIds (S1)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Messaging/Diagnostics/SplitterLog.cs` (`internal static partial`, `[LoggerMessage]`): 14300 composite split (Debug), 14301 splitter threw (Error, exception type and `ForLogging()`), 14302 sub-message dispatch returned an error code (Warning), 14303 empty composite (Debug). Arguments: type names, counts and error codes only.
2. **Modify** `src/Encina/Diagnostics/EventIdRanges.cs` (`MessagingSplitter = (14300, 14349)`), `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md`, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`["Encina.Messaging"]`).
3. Manifests `Encina.Messaging.json` and `Encina.json` (entry `Diagnostics/SplitterLog.cs`, `defaultRule` `*Log.cs`); unit test `tests/Encina.UnitTests/Messaging/Splitting/SplitterLogTests.cs`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina (net11.0). Issue #245, plan docs/plans/message-splitter-implementation-plan-245.md, phase 1. #243 T2 is merged.
TASK: add SplitterLog (14300-14303) and register MessagingSplitter (14300-14349).
KEY RULES: ADR-021; re-check the registry, docs/plans and open PRs for the range first; no message content in logs.
REFERENCE FILES: src/Encina.Messaging/Diagnostics/, src/Encina/Diagnostics/EventIdRanges.cs.
```

</details>

---

### Phase 2: Contracts and Orchestrator (S2)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** in `src/Encina.Messaging/Splitting/`: `IMessageSplitter.cs` (`IEnumerable<TElement> Split(TComposite message)`), `IAsyncMessageSplitter.cs` (`IAsyncEnumerable<TElement> SplitAsync(TComposite message, CancellationToken cancellationToken)`), `SplitInfo.cs` (`public sealed record SplitInfo(string CorrelationId, int Sequence, int? Total, bool IsLast)`, `const string MetadataKey = "encina.split"`, `static Option<SplitInfo> From(IRequestContext)`), `SplitResult.cs` (`record SplitResult(int Dispatched)`), `SplitterErrorCodes.cs` (`encina.splitter.split_failed`, `null_element`, `dispatch_failed`).
2. **Create** `SplitterOrchestrator.cs`: `public sealed class SplitterOrchestrator`, constructor `(IEncina encina, IServiceProvider services, ILogger<SplitterOrchestrator> logger)` (the `IServiceProvider` is there because the splitter is generic over `(TComposite, TElement)` chosen per call, so the orchestrator resolves `IMessageSplitter<TComposite, TElement>` by closed type and returns a `Left` when none is registered; this is a resolver by type, not a service locator for dependencies). Methods, each with the composite, the `IRequestContext` and a `CancellationToken`: `SendAllAsync<TComposite, TElement, TResponse>` (`where TElement : IRequest<TResponse>`) and `PublishAllAsync<TComposite, TElement>` (`where TElement : INotification`), both `ValueTask<Either<EncinaError, SplitResult>>`. Behavior: resolve the splitter (a missing one is `Left`, never an exception), derive each context with `WithMetadata(SplitInfo.MetadataKey, ...)`, dispatch in order, stop at the first `Left` (Design Choice 4), turn splitter exceptions and a `null` element into `Left`, let cancellation propagate, record the activity, counter (`pattern` = `splitter`) and logs.
3. `PublicAPI.Unshipped.txt`, manifest `Encina.Messaging.json`, `changelog.d/245-message-splitter.added.md` through `mechanical-fixer`.
4. Tests: `SplitterOrchestratorTests.cs` (order, metadata, first `Left`, null element, exception, cancellation, empty, async look-ahead), `SplitInfoTests.cs`; `tests/Encina.GuardTests/Messaging/Splitting/SplitterOrchestratorGuardTests.cs` (constructor and every public method); `tests/Encina.ContractTests/Messaging/Splitting/MessageSplitterContractTests.cs` (both interfaces with real implementations); `tests/Encina.PropertyTests/Messaging/Splitting/SplitterOrchestratorPropertyTests.cs` (sequence is 0..n-1, `Total` equals n, only the last has `IsLast`, correlation preserved).
5. Under Design Choice 1 B the interfaces return `Either`; under Design Choice 3 B add `MaxDegreeOfParallelism` to a `SplitterOptions` file.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #245 plan, phase 2. Phase 1 merged. nextStep carries no request, so the orchestrator dispatches with IEncina.
TASK: the two interfaces, SplitInfo, SplitResult, error codes and SplitterOrchestrator, with unit, guard, contract and property tests.
KEY RULES: Either<EncinaError, T>; apply the maintainer's answers to Design Choices 1 to 5 first; never swallow a Left; cancellation propagates; no message content in telemetry.
REFERENCE FILES: src/Encina.Messaging/ContentRouter/ContentRouter.cs, src/Encina.Messaging/ScatterGather/ScatterGatherRunner.cs, src/Encina/Abstractions/IEncina.cs.
```

</details>

---

### Phase 3: Registration (S3)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `SplitterServiceCollectionExtensions.cs`: `AddEncinaMessageSplitter<TComposite, TElement, TSplitter>(this IServiceCollection services)` and `AddEncinaAsyncMessageSplitter<...>()`: `TryAddScoped` of the splitter and of `SplitterOrchestrator`; a different splitter already registered for the same `(TComposite, TElement)` throws `InvalidOperationException` (Design Choice 6); the same one is a no-op.
2. `PublicAPI.Unshipped.txt`, manifest, `changelog.d/245-message-splitter-registration.added.md` through `mechanical-fixer`.
3. Tests: `SplitterRegistrationTests.cs` (`ValidateOnBuild` and `ValidateScopes`; nothing registered without the call; idempotent; conflict throws); `SplitterServiceCollectionExtensionsGuardTests.cs` (null `services`); `tests/Encina.IntegrationTests/Messaging/Splitting/SplitterPipelineIntegrationTests.cs` (real `AddEncina`: each sub-message reaches its validator and handler with the same correlation id; no database, so no collection fixture).
4. **Create** the justification files of `AGENTS.md` section 9: `tests/Encina.LoadTests/Messaging/Splitting/MessageSplitter.md` and `tests/Encina.BenchmarkTests/Messaging/Splitting/MessageSplitter.md` (stateless, no shared state; the cost is the application's handlers).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #245 plan, phase 3. Phases 1 and 2 merged.
TASK: the two registration methods, DI and integration tests, and the load and benchmark justification files.
KEY RULES: confirm Design Choice 6; ValidateOnBuild and ValidateScopes; no scoped service in a singleton; justification format of AGENTS.md section 9.
REFERENCE FILES: src/Encina.Messaging/Recoverability/RecoverabilityServiceCollectionExtensions.cs, tests/Encina.LoadTests/Messaging/DeadLetter/DeadLetterStore.md.
```

</details>

---

### Phase 4: Cross-Cutting Integration (inside S3)

<details>
<summary><strong>Tasks</strong></summary>

1. Assert in the orchestrator tests that the span, counter and log events appear and carry no message content or ids.
2. Prove in the integration test that a validation behavior runs on each sub-message (the issue's "validate split parts").
3. Document that the Aggregator (#246) reads `SplitInfo.From(context)`; no code dependency in either direction.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: issue #245 plan, phase 4, inside S3.
TASK: assert telemetry and per-element validation.
KEY RULES: ADR-054; no tenant tag until the #2676 helper exists.
REFERENCE FILES: src/Encina.Messaging/Diagnostics/ (IntegrationPatternActivitySource from #243).
```

</details>

---

### Phase 5: Documentation and Finalization (S4)

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: `docs/features/message-splitter.md` (interfaces, `SplitInfo`, partial failure, relation to the Aggregator and to Scatter-Gather), `src/Encina.Messaging/README.md`, `docs/INVENTORY.md`, `ROADMAP.md`.
2. XML docs with examples; the issue example is corrected so the correlation id comes from the context.
3. `dotnet build --configuration Release` with zero warnings; each flag reaches the per-file targets. No ADR (no new architectural pattern).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: issue #245 plan, phase 5.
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
| Enterprise Integration Patterns, Splitter and Composed Message Processor | Break a composite into messages processed individually, with correlation | Interfaces, orchestrator, `SplitInfo` |
| `AGENTS.md` sections 3 and 6 | ROP, privacy, cross-cutting check | Failure semantics, telemetry, matrix |
| ADR-021, ADR-054 | EventIds and telemetry rules | Phase 1 and diagnostics |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IEncina.Send` / `Publish` | `src/Encina/Abstractions/IEncina.cs` | Dispatch of each sub-message through the pipeline |
| `IRequestContext.WithMetadata` | `src/Encina/Abstractions/IRequestContext.cs` | Carrying `SplitInfo` |
| `IntegrationPatternActivitySource`, `IntegrationPatternMetrics` | `src/Encina.Messaging/Diagnostics/` (created by #243) | Spans and counter |
| `ExceptionLoggingExtensions.ForLogging` | `src/Encina/Diagnostics/RedactedException.cs` | Exception logging |
| `ScatterGatherRunner`, `ContentRouter` | `src/Encina.Messaging/` | Orchestrator shape and tests |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | `MessagingSplitter` = **14300-14349** (14300-14303 used) | 14000-14299 are claimed by the #124, #126, #243 and #244 plans; searched `EventIdRanges.cs`, the block registry, `docs/plans` and open PR diffs on 2026-12-09, nothing claims 14300 or above. #246 takes 14350-14399 |

### Estimated File Count

| PR | New src | Changed src | New tests | Edited tests | Manifest | Other | Files |
|----|---------|-------------|-----------|--------------|----------|-------|-------|
| S1 | 1 | 2 (`EventIdRanges.cs`, Encina PublicAPI) | 1 | 1 | 2 | 1 (registry) | 8 |
| S2 | 6 | 1 (PublicAPI) | 5 | 0 | 1 | 1 (changelog) | 14 |
| S3 | 1 | 1 (PublicAPI) | 3 | 0 | 1 | 3 (changelog 1, load and benchmark justifications 2) | 9 |
| S4 | 0 | 0 | 0 | 0 | 0 | 4 (docs) | 4 |

The interfaces are new, so there are no existing implementers or callers to change.

Per-file coverage targets:

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Splitting/SplitterOrchestrator.cs` | 95 | 45 | 50 | 70 | 60 | Every outcome unit tested; guard covers constructor and method arguments; properties run the loop; integration dispatches through the real pipeline |
| `Splitting/SplitInfo.cs` | 90 | 40 | 0 | 60 | 40 | Record and `From` unit tested; guard covers the null `context` of the public `From` and the record's null `CorrelationId` (cases in `SplitterOrchestratorGuardTests.cs`); contract 0 because it is a record, not an interface |
| `Splitting/SplitterServiceCollectionExtensions.cs` | 90 | 60 | 0 | 0 | 40 | DI tests drive both methods; guard covers null `services`; contract 0 because the file has no interface to keep stable; property 0 because registration is a fixed sequence of `TryAdd` calls with no input space |
| `Splitting/SplitterErrorCodes.cs`, `SplitResult.cs`, the two interfaces | 0 | 0 | 0 | 0 | 0 | Constants, a record without logic and interfaces, no executable code |
| `Diagnostics/SplitterLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated `[LoggerMessage]` delegates, no logic; S1 adds the `*Log.cs` rule entry to `Encina.Messaging.json` as the #244 plan does |

`EventIdRanges.cs` keeps its existing targets. Load and Benchmark tests are not required: no shared state; the justification files are in S3.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #245 (Message Splitter) in pull requests S1 to S4, plan docs/plans/message-splitter-implementation-plan-245.md, after #243 T2.

PROJECT CONTEXT:
Encina, net11.0, pre-1.0. Edit with Edit/Write only; PublicAPI, manifest, changelog through mechanical-fixer; docs through docs-writer. nextStep has no request parameter, so the orchestrator dispatches sub-messages with IEncina.Send/Publish.

IMPLEMENTATION OVERVIEW:
S1 log class and EventIds 14300-14349. S2 interfaces, SplitInfo, orchestrator. S3 registration, integration test, justifications. S4 docs.

KEY PATTERNS:
Either<EncinaError, T>; first Left stops; splitter exceptions become encina.splitter.split_failed; cancellation propagates; SplitInfo travels in the request context; no message content in telemetry; TryAdd with conflict rejection; DI tests with ValidateOnBuild and ValidateScopes. Confirm Design Choices 1 to 6 first.

REFERENCE FILES:
src/Encina/Abstractions/IEncina.cs, src/Encina.Messaging/ScatterGather/, src/Encina.Messaging/Diagnostics/, docs/plans/message-translator-implementation-plan-243.md, docs/plans/content-enricher-implementation-plan-244.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | In-memory decomposition, nothing to cache |
| 2 | OpenTelemetry | ✅ Phases 2, 4 | Shared integration span and counter, pattern `splitter`; split count as a span tag |
| 3 | Structured Logging | ✅ Phases 1, 2 | EventIds 14300-14303, type names, counts and codes only |
| 4 | Health Checks | ❌ N/A | Stateless, no dependency of its own |
| 5 | Validation | ✅ Phase 4 | Each sub-message is dispatched through the pipeline, so its validators run; proved by the integration test |
| 6 | Resilience | ❌ N/A | No external call; the handlers compose their own policies |
| 7 | Distributed Locks | ❌ N/A | No shared state |
| 8 | Transactions | ❌ N/A | Each sub-message runs in its own pipeline transaction; atomicity across parts is a saga concern (Design Choice 4) |
| 9 | Idempotency | ❌ N/A | Deterministic split; idempotent consumption is the inbox stage's job per sub-message |
| 10 | Multi-Tenancy | ❌ N/A | The derived context keeps the caller's `TenantId`; the splitter stores nothing |
| 11 | Module Isolation | ❌ N/A | Per-type registration in the application's container; no module data held |
| 12 | Audit Trail | ❌ N/A | A pipeline step with no state change; the sub-message handlers audit their own operations |

---

## Prerequisites & Dependencies

| Prerequisite | Status | Notes |
|--------------|--------|-------|
| #243 PR T2 (shared diagnostics, OpenTelemetry source) | Planned | Required before S1 |
| #246 Aggregator | Planned | Reads `SplitInfo`; no build dependency in either direction |

---

## Next Steps

1. Link this plan from #245 and ask the maintainer to answer Design Choices 1 to 6 when work starts.
2. Merge #243 T2, then implement S1 to S4; re-check the 14300-14349 claim before S1.
3. Maintainer action: update the issue's cross-cutting marks to the matrix above (this plan never comments on an issue).
