# Implementation Plan: Message Filter (Selective Message Processing)

> **Issue**: [#250](https://github.com/dlrivada/Encina/issues/250)
> **Type**: Feature (Enterprise Integration Pattern, pipeline)
> **Related**: #243 (Message Translator; owns the shared EIP diagnostics and registration style), #244 (Content Enricher), #245 (Splitter), #246 (Aggregator), #251 (Priority Queue, listed in the issue), ADR-001, ADR-021, ADR-052, ADR-054
> **Complexity**: Low to Medium (small surface; the design weight is what a filtered request returns and what `Acknowledge` and `DeadLetter` mean outside a broker)
> **Estimated Scope**: ~380 lines of production code + ~900 lines of tests, in four pull requests of at most 15 files

---

## Summary

### What exists today (read on 2026-12-09, `main` `d1533d2b9`, `net11.0`)

- No `IMessageFilter`, `IAsyncMessageFilter`, `FilterAttribute`, `FilterBehavior` or `MessageFilterPipelineBehavior` exists in `src/`. The Content Router (`src/Encina.Messaging/ContentRouter/`, `IContentRouter.RouteAsync`) selects a handler by content; it does not drop messages, so this plan complements it and shares nothing with it but conventions.
- `IPipelineBehavior<TRequest, TResponse>.Handle(request, context, nextStep, cancellationToken)` returns `ValueTask<Either<EncinaError, TResponse>>` and may short-circuit by not calling `nextStep` (`src/Encina/Abstractions/IPipelineBehavior.cs`). There is no behavior contract for notifications (`INotification` has no pipeline behavior), so a behavior filters requests only.
- `IRequestContext` has `CorrelationId`, `TenantId` (nullable), `Metadata` and `WithMetadata` (`src/Encina/Abstractions/IRequestContext.cs`). The `ITenantContext` in the issue example does not exist; `Encina.Tenancy` has `ITenantProvider`. The filter example uses the context's `TenantId`.
- Behaviors are registered as open generics (`AddEncinaRecoverability` does `AddScoped(typeof(IPipelineBehavior<,>), typeof(RecoverabilityPipelineBehavior<,>))`) and ordered by `PipelineStage` (`Admission = 200` ... `Application = 1500`, `src/Encina/Pipeline/Ordering/PipelineStage.cs`).
- `DeadLetterOrchestrator.AddAsync<TRequest>` stores a failed message and returns `Either<EncinaError, IDeadLetterMessage>` (`src/Encina.Messaging/DeadLetter/DeadLetterOrchestrator.cs`); it is registered by `AddEncinaRecoverability`.
- The #243 plan (T2) creates the shared `Encina.Messaging.Integration` `ActivitySource` and the `encina.integration.operations` counter; this plan reuses them. The #243 to #246 plans claim EventIds 14000-14399.

### What this plan delivers

- Namespace `Encina.Messaging.Filtering`: `IMessageFilter<TMessage>`, `IAsyncMessageFilter<TMessage>`, `FilterAttribute` (repeatable) and `FilterBehavior` as filed, `MessageFilterEvaluator` (resolves, composes and evaluates filters, usable for any message, including notifications at a consumer), `AnyOfMessageFilter<TMessage>` (the OR combinator), `MessageFilterPipelineBehavior<TRequest, TResponse>`, `MessageFilterOptions`, error codes.
- Registration `AddEncinaMessageFilter(...)` and `AddEncinaMessageFilter<TMessage, TFilter>()`, opt-in, telemetry on the shared EIP source (pattern `filter`).
- Provider category: none (in-process, stateless). Affected packages: `Encina.Messaging`, `Encina` (EventId range only), tests, docs.

---

## Design Choices

<details>
<summary><strong>1. What a filtered request returns</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `Left` with a distinct error code per outcome (`encina.filter.skipped`, `acknowledged`, `dead_lettered`); consumers (inbox, transport adapters) translate the code into their own action** | A command with a typed response never fabricates a success; the caller sees the decision; fits ROP | A silent skip shows as an error to a naive caller |
| **B) A successful `default` response for `Skip` and `Acknowledge`** | Matches "silently skip"; no error noise | Impossible for a typed response without inventing a value; hides a lost command |

### Chosen Option: **A - Distinct `Left` codes** (recommended, pending the maintainer)

### Rationale

- A wins because `Either<EncinaError, TResponse>` has no honest success value for a message that did not run, and `AGENTS.md` section 3 forbids reporting success for an operation that did not happen; B wins for notification-like requests that return `Unit`, where a consumer can treat the three codes as non-errors. Under both options a failed dead-letter write is a `Left`, never a success.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Default `OnFilter` and the meaning of the three behaviors outside a broker</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Default `Skip` as filed; `Acknowledge` and `Skip` differ only by error code (consumer decides the broker action); `DeadLetter` stores the request through `DeadLetterOrchestrator` and returns `Left dead_lettered`** | Matches the issue; works in process and at a consumer | `Skip` and `Acknowledge` look alike in process |
| **B) No default: `OnFilter` is required, and `Acknowledge` is valid only when the request arrives through a consumer that declares ack support** | A lost command is always an explicit decision | Larger contract; needs a consumer capability flag that does not exist today |

### Chosen Option: **A - Filed default, distinct codes** (recommended, pending the maintainer)

### Rationale

- A wins for feature flags and A/B tests (the issue's motivation); B wins when a silently lost command is unacceptable. `DeadLetter` needs `AddEncinaRecoverability` (the dead-letter orchestrator); when it is missing the behavior returns `Left encina.filter.dead_letter_unavailable` instead of dropping the request.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Scope: which requests are filtered</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Attribute-gated: the behavior acts only on a request type that carries `[Filter]`, and the attribute set is read once per closed type and cached; notifications and consumers call `MessageFilterEvaluator` directly** | Pay-for-what-you-use; every other request runs the behavior as a single cached check | Notifications are not filtered automatically |
| **B) Global: filters registered per message type in the container, applied to every request** | No attribute | Every request pays; hidden behavior; filtered types are not visible at the type |

### Chosen Option: **A - Attribute-gated** (recommended, pending the maintainer)

### Rationale

- A wins on opt-in and visibility (the issue's declarative `[Filter]`); B wins when a filter must be attached to types the application does not own, which `AddEncinaMessageFilter<TMessage, TFilter>()` plus the evaluator already covers for a consumer.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. AND/OR composition</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Several `[Filter]` attributes combine with AND (all must pass, evaluated in `Order`, stopping at the first failure); OR is an explicit `AnyOfMessageFilter<TMessage>` the application subclasses or registers** | Safe default (a message must satisfy every gate); no extra attribute state | OR needs one more class |
| **B) `FilterAttribute.Mode` (`All` or `Any`) per message** | One place to read | Mixed AND/OR across attributes has no clear meaning |

### Chosen Option: **A - AND by default, explicit OR combinator** (recommended, pending the maintainer)

### Rationale

- A wins for predictability; B wins for the simplest declarative OR. When the filters mix `Skip` and `DeadLetter`, the first failing filter in order decides the behavior.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Filter contract shape</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) As filed: `bool ShouldProcess(message, context)` and `ValueTask<bool> ShouldProcessAsync(message, context, cancellationToken)`** | Minimal; matches the issue (`Task<bool>` becomes `ValueTask<bool>` as every Encina async contract) | A business failure inside a filter can only be an exception, which the evaluator turns into `Left encina.filter.evaluation_failed` |
| **B) Return `Either<EncinaError, bool>`** | Typed failures | Larger contract; every filter wraps its result |

### Chosen Option: **A - As filed** (recommended, pending the maintainer)

### Rationale

- A wins because a predicate is the common case; B wins for filters that call a store. Under both, an exception or a missing filter fails closed (Design Choice 7), and `OperationCanceledException` propagates.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Pipeline stage of the behavior</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `PipelineStage.Admission` (200)** | Drops irrelevant work before authorization, validation and transaction ("reduce unnecessary processing") | The filter runs before authentication, so a predicate that reads identity sees an unauthenticated context; a dead-lettered request is stored before it is validated |
| **B) `PipelineStage.Application` (1500)** | Identity, validation and transaction are done; the filter sees a trusted request | Work already spent on a request that is then dropped |

### Chosen Option: **A - Admission** (recommended, pending the maintainer)

### Rationale

- A wins for the stated motivation (tenant and feature-flag drops are cheap and need only the context's `TenantId`); B wins when filters depend on the authenticated principal. Under A, the dead-letter path stores only what `DeadLetterOrchestrator` already stores for a failed request, and the plan's integration test asserts the stage order.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Failure, registration and telemetry rules</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Fail closed: a filter that throws, a `FilterType` not registered in the container or not implementing `IMessageFilter<T>` or `IAsyncMessageFilter<T>`, or a missing tenant or principal that a filter needs returns `Left` (`evaluation_failed`, `filter_not_registered`, `invalid_filter`) and the request does not run (a programming error, a null `message` or `context` passed to the public evaluator, is an `ArgumentNullException` guard; the pipeline behavior never passes null because the pipeline always supplies a context, and a filter that finds `TenantId` or identity missing denies, which is a `Left`, never a throw); registration: `AddEncinaMessageFilter` is idempotent (`TryAddEnumerable` for the behavior, options through `Configure`), `AddEncinaMessageFilter<TMessage, TFilter>()` is a `TryAddScoped<TFilter>()` so repeating the same pair is a no-op and a different filter type for the same message is simply another filter (filters are additive, so no conflict exists); telemetry: shared span and counter, pattern `filter`, tag `outcome` (`passed`, `skipped`, `acknowledged`, `dead_lettered`, `error`), no message content, ids or tenant** | Complies with the rules; no silent pass | A misconfigured filter blocks its message |
| **B) Fail open: a filter error lets the message through** | Availability | A security or tenant gate that opens on error |

### Chosen Option: **A - Fail closed, additive registration, shared telemetry**

### Rationale

- A tenant filter is a security gate: it denies when context is missing or its lookup fails.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (compliance and security gates fail closed; errors never swallowed; opt-in; no message content in telemetry or logs), section 1 (opt-in), ADR-054 and the #243 plan (shared telemetry pieces)

</details>

---

## Implementation Phases

### Delivery order and size

| PR | Phase | Content | Files |
|----|-------|---------|-------|
| F1 | 1 | Log class and EventId range | 8 |
| F2 | 2 | Contracts, attribute, evaluator, OR combinator, error codes | 14 |
| F3 | 3, 4 | Pipeline behavior, options, registration, `Filter` dead-letter source pattern, integration test, justifications | 15 |
| F4 | 5 | Documentation | 4 |

F1 needs #243 PR T2 merged (shared source and counter).

### Phase 1: Logging and EventIds (F1)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Messaging/Diagnostics/MessageFilterLog.cs` (`internal static partial`, `[LoggerMessage]`): 14400 message passed (Debug), 14401 message filtered with the behavior name (Information), 14402 message dead-lettered (Warning), 14403 filter threw (Error, exception type and `ForLogging()`), 14404 filter type not registered or invalid (Error), 14405 dead-letter write failed (Error, error code). Arguments: type names, behavior and error codes only.
2. **Modify** `src/Encina/Diagnostics/EventIdRanges.cs` (`MessagingFilter = (14400, 14449)`), `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md`, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`["Encina.Messaging"]`).
3. Manifests `Encina.Messaging.json` and `Encina.json` (entry `Diagnostics/MessageFilterLog.cs`, rule `*Log.cs`); unit test `tests/Encina.UnitTests/Messaging/Filtering/MessageFilterLogTests.cs`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina (net11.0). Issue #250, plan docs/plans/message-filter-implementation-plan-250.md, phase 1. #243 T2 is merged.
TASK: add MessageFilterLog (14400-14405) and register MessagingFilter (14400-14449).
KEY RULES: ADR-021; re-check the registry, docs/plans and open PRs for the range first (14000-14399 are claimed by #124, #126, #243 to #246); no message content in logs.
REFERENCE FILES: src/Encina.Messaging/Diagnostics/, src/Encina/Diagnostics/EventIdRanges.cs.
```

</details>

---

### Phase 2: Contracts and Evaluator (F2)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** in `src/Encina.Messaging/Filtering/`: `IMessageFilter.cs`, `IAsyncMessageFilter.cs` (Design Choice 5), `FilterBehavior.cs` (`Skip`, `Acknowledge`, `DeadLetter`), `FilterAttribute.cs` (`[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]`, constructor `(Type filterType)` throws `ArgumentNullException` on null, `FilterType`, `OnFilter` default `Skip`, `Order` default 0), `MessageFilterErrorCodes.cs` (`encina.filter.skipped`, `acknowledged`, `dead_lettered`, `dead_letter_unavailable`, `evaluation_failed`, `filter_not_registered`, `invalid_filter`), `AnyOfMessageFilter.cs` (`public class AnyOfMessageFilter<TMessage> : IAsyncMessageFilter<TMessage>`, constructor takes `IEnumerable<IAsyncMessageFilter<TMessage>>`; passes when any passes; empty set fails closed, i.e. denies), `MessageFilterEvaluator.cs`.
2. `MessageFilterEvaluator`: `public sealed class`, constructor `(IServiceProvider services, ILogger<MessageFilterEvaluator> logger)` (the provider resolves the attribute's `FilterType` by type at call time, as `SagaOrchestrator` resolves by type; no dependency is hidden), method `ValueTask<Either<EncinaError, FilterDecision>> EvaluateAsync<TMessage>(IReadOnlyList<FilterAttribute> filters, TMessage message, IRequestContext context, CancellationToken cancellationToken)` where `FilterDecision` is `readonly record struct FilterDecision(bool Passed, FilterBehavior Behavior)`. Behavior: null `context` or `message` is `ArgumentNullException` at the public boundary (guard), filters evaluated in `Order` then declaration order, first failing filter decides, a thrown exception (not `OperationCanceledException`), an unresolved or incompatible `FilterType` is `Left` (Design Choice 7), cancellation propagates, the span, counter and logs are recorded.
3. `PublicAPI.Unshipped.txt`, manifest `Encina.Messaging.json`, `changelog.d/250-message-filter.added.md` through `mechanical-fixer`.
4. Tests: `tests/Encina.UnitTests/Messaging/Filtering/MessageFilterEvaluatorTests.cs` (pass, fail, order, first failure decides, sync and async, `AnyOf` pass and empty, throwing filter, unregistered type, wrong type, cancellation, telemetry carries no content); `tests/Encina.GuardTests/Messaging/Filtering/MessageFilterGuardTests.cs` (evaluator constructor and `EvaluateAsync` with null `filters`, `message` and `context` each throwing `ArgumentNullException`, attribute constructor, `AnyOfMessageFilter` constructor); `tests/Encina.ContractTests/Messaging/Filtering/MessageFilterContractTests.cs` (both interfaces with real implementations); `tests/Encina.PropertyTests/Messaging/Filtering/MessageFilterCompositionPropertyTests.cs` (AND of any list equals "all pass", `AnyOf` equals "any passes", result independent of resolution order).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #250 plan, phase 2. Phase 1 merged.
TASK: the two interfaces, FilterAttribute, FilterBehavior, error codes, AnyOfMessageFilter and MessageFilterEvaluator, with unit, guard, contract and property tests.
KEY RULES: Either<EncinaError, T>; apply the maintainer's answers to Design Choices 1 to 6 first; fail closed; never swallow a Left; cancellation propagates; no message content, ids or tenant in telemetry.
REFERENCE FILES: src/Encina.Messaging/ContentRouter/ContentRouter.cs, src/Encina.Messaging/Sagas/SagaOrchestrator.cs, src/Encina/Abstractions/IRequestContext.cs.
```

</details>

---

### Phase 3: Behavior and Registration (F3)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `MessageFilterPipelineBehavior.cs` (`IPipelineBehavior<TRequest, TResponse>`, `[PipelineStage(PipelineStage.Admission)]` per Design Choice 6; constructor `(MessageFilterEvaluator evaluator, IServiceProvider services, ILogger<...> logger)`; the `[Filter]` attributes of `TRequest` are read once per closed type into a static cache). A request without the attribute calls `nextStep` immediately. A passed decision calls `nextStep`. A failed decision maps by behavior: `Skip` returns `Left skipped`, `Acknowledge` returns `Left acknowledged`, `DeadLetter` resolves `DeadLetterOrchestrator` (a missing one is `Left dead_letter_unavailable`), calls `AddAsync(request, new DeadLetterContext(Error: <EncinaError code encina.filter.dead_lettered>, Exception: null, SourcePattern: DeadLetterSourcePatterns.Filter, TotalRetryAttempts: 0, FirstFailedAtUtc: <TimeProvider UtcNow>, CorrelationId: context.CorrelationId, SourceMessageId: null, TenantId: context.TenantId), cancellationToken)` (it requires a non-empty `SourcePattern` and a non-null `Error`) and returns `Left dead_lettered` on success; a `Left` from `AddAsync` fails the operation and is returned as is (logged by code at 14405), never swallowed and never turned into success (Design Choice 1). The behavior takes `TimeProvider` by injection. The behavior never calls `nextStep` after a failed or errored decision.
1b. **Modify** `src/Encina.Messaging/DeadLetter/DeadLetterSourcePatterns.cs` (add `public const string Filter = "Filter";`, same capitalized style as `Outbox` and `Saga`) and `src/Encina.Messaging/DeadLetter/DeadLetterOrchestrator.cs` (add `DeadLetterSourcePatterns.Filter` to `SourcePatternsCounted`, so `GetStatisticsAsync` counts filter dead letters; a one-line change to a static array, no method logic changes). `DeadLetterSourceCapture` is not touched: the filter calls `AddAsync` directly, not through the runtime-capture switch, so no `IntegrateWith*` option is added. Edit `tests/Encina.UnitTests/Messaging/DeadLetter/DeadLetterOrchestratorTests.cs` with a statistics test that a message with source pattern `Filter` is counted by `GetStatisticsAsync`. The new constant goes in `PublicAPI.Unshipped.txt` of `Encina.Messaging` (already in F3).
2. **Create** `MessageFilterOptions.cs` (`public sealed class`, `bool EnableLogging` style flags only if the maintainer's answers need them; otherwise omit the file and keep `AddEncinaMessageFilter()` parameterless: decided in this phase from Design Choices 2 and 6) and `MessageFilterServiceCollectionExtensions.cs`: `AddEncinaMessageFilter(this IServiceCollection services)` (`TryAddScoped<MessageFilterEvaluator>()` and `TryAddEnumerable` of `ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(MessageFilterPipelineBehavior<,>))`) and `AddEncinaMessageFilter<TMessage, TFilter>(this IServiceCollection services)` (`TryAddScoped<TFilter>()`; also calls the first method); a repeated call is a no-op (Design Choice 7). Nothing is registered unless the application calls it.
3. `PublicAPI.Unshipped.txt`, manifest, `changelog.d/250-message-filter-behavior.added.md` through `mechanical-fixer`.
4. Tests: `MessageFilterPipelineBehaviorTests.cs` (no attribute, pass, each of the three behaviors, missing orchestrator, failed dead-letter write, evaluator `Left`, `nextStep` never called on a deny, cancellation); `MessageFilterRegistrationTests.cs` (`ValidateOnBuild` and `ValidateScopes`; nothing registered without the call; idempotent; behavior resolved once); `tests/Encina.GuardTests/Messaging/Filtering/MessageFilterRegistrationGuardTests.cs` (null `services`, behavior constructor); `tests/Encina.IntegrationTests/Messaging/Filtering/MessageFilterPipelineIntegrationTests.cs` (real `AddEncina` plus `AddEncinaRecoverability`: a tenant filter on `context.TenantId` skips a foreign tenant, passes an own tenant and denies a missing tenant, a dead-lettered request is stored, the stage is `Admission`; no database provider, so no collection fixture).
5. **Create** the justification files of `AGENTS.md` section 9: `tests/Encina.LoadTests/Messaging/Filtering/MessageFilter.md` and `tests/Encina.BenchmarkTests/Messaging/Filtering/MessageFilter.md` (stateless; the only shared state is a read-only per-type attribute cache; the cost is the application's filters).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #250 plan, phase 3. Phases 1 and 2 merged.
TASK: the pipeline behavior, the registration methods, DI and integration tests, and the load and benchmark justification files.
KEY RULES: confirm Design Choices 1, 2, 3 and 6; fail closed; ValidateOnBuild and ValidateScopes; verify DeadLetterOrchestrator.AddAsync's current signature; justification format of AGENTS.md section 9.
REFERENCE FILES: src/Encina.Messaging/Recoverability/RecoverabilityPipelineBehavior.cs, src/Encina.Messaging/Recoverability/RecoverabilityServiceCollectionExtensions.cs, tests/Encina.LoadTests/Messaging/DeadLetter/DeadLetterStore.md.
```

</details>

---

### Phase 4: Cross-Cutting Integration (inside F3)

<details>
<summary><strong>Tasks</strong></summary>

1. Assert in the behavior tests that the span, counter (`outcome` tag) and log events appear and carry no message content, ids or tenant value.
2. Prove in the integration test that a filtered request never reaches validation, the transaction or the handler, and that a request with no `[Filter]` passes through unchanged.
3. Record that `Priority Queue` (#251) and the Content Router stay independent: no code dependency in either direction.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: issue #250 plan, phase 4, inside F3.
TASK: assert telemetry and the no-handler-on-deny guarantee.
KEY RULES: ADR-054; no tenant tag until the #2676 helper exists.
REFERENCE FILES: src/Encina.Messaging/Diagnostics/ (IntegrationPatternActivitySource from #243).
```

</details>

---

### Phase 5: Documentation and Finalization (F4)

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: `docs/features/message-filter.md` (interfaces, attribute, the three behaviors and their error codes, AND/OR, notification use through the evaluator, relation to the Content Router), `src/Encina.Messaging/README.md`, `docs/INVENTORY.md`, `ROADMAP.md`.
2. XML docs with examples; the issue example is corrected to read `IRequestContext.TenantId` instead of the non-existent `ITenantContext`.
3. `dotnet build --configuration Release` with zero warnings; each flag reaches the per-file targets. No ADR unless the maintainer's answers to Design Choices 1 or 6 change an existing contract.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: issue #250 plan, phase 5.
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
| Enterprise Integration Patterns, Message Filter | A filter that eliminates undesired messages from a channel based on criteria | Interfaces, behavior, evaluator |
| `AGENTS.md` sections 3 and 6 | ROP, fail-closed gates, privacy, cross-cutting check | Failure semantics, telemetry, matrix |
| ADR-021, ADR-054 | EventIds and telemetry rules | Phase 1 and diagnostics |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IPipelineBehavior`, `PipelineStage` | `src/Encina/Abstractions/IPipelineBehavior.cs`, `src/Encina/Pipeline/Ordering/` | Short-circuit and ordering |
| `IRequestContext.TenantId`, `WithMetadata` | `src/Encina/Abstractions/IRequestContext.cs` | Context-aware filtering |
| `DeadLetterOrchestrator` | `src/Encina.Messaging/DeadLetter/` | `DeadLetter` behavior |
| `IntegrationPatternActivitySource`, `IntegrationPatternMetrics` | `src/Encina.Messaging/Diagnostics/` (created by #243) | Spans and counter |
| `ExceptionLoggingExtensions.ForLogging` | `src/Encina/Diagnostics/RedactedException.cs` | Exception logging |
| `RecoverabilityServiceCollectionExtensions` | `src/Encina.Messaging/Recoverability/` | Registration and behavior shape |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | `MessagingFilter` = **14400-14449** (14400-14405 used) | 14000-14399 are claimed by the #124, #126, #243, #244, #245 and #246 plans; searched `EventIdRanges.cs`, `docs/plans` and the block registry on 2026-12-09, nothing claims 14400 or above; re-check open PR diffs before F1 |

### Estimated File Count

| PR | New src | Changed src | New tests | Edited tests | Manifest | Other | Files |
|----|---------|-------------|-----------|--------------|----------|-------|-------|
| F1 | 1 | 2 (`EventIdRanges.cs`, Encina PublicAPI) | 1 | 1 | 2 | 1 (registry) | 8 |
| F2 | 7 | 1 (PublicAPI) | 4 | 0 | 1 | 1 (changelog) | 14 |
| F3 | 3 | 3 (PublicAPI, `DeadLetterSourcePatterns.cs`, `DeadLetterOrchestrator.cs`) | 4 | 1 (`DeadLetterOrchestratorTests.cs`) | 1 | 3 (changelog 1, load and benchmark justifications 2) | 15 |
| F4 | 0 | 0 | 0 | 0 | 0 | 4 (docs) | 4 |

The interfaces are new, so there are no existing implementers or callers to change. F3 is at the 15-file limit: `MessageFilterOptions` is the file to omit (Phase 3 task 2, 14 files), and the implementer must not add a file to F3 without moving one to F4. `DeadLetterSourcePatterns.cs` and `DeadLetterOrchestrator.cs` keep their existing per-file targets in `Encina.Messaging.json` (the edits add a constant and an array element, covered by the existing tests plus the new statistics test).

Per-file coverage targets:

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Filtering/MessageFilterEvaluator.cs` | 95 | 40 | 40 | 70 | 50 | Every outcome unit tested; guard covers the constructor and null arguments; contract runs real filters through the interfaces; properties cover composition; integration resolves real filters |
| `Filtering/MessageFilterPipelineBehavior.cs` | 95 | 35 | 0 | 0 | 60 | Every branch unit tested; guard covers constructor and null arguments; contract 0 because the behavior implements the already contract-tested `IPipelineBehavior`; property 0 because the decision table is finite and unit tested; integration drives the real pipeline |
| `Filtering/AnyOfMessageFilter.cs` | 95 | 50 | 40 | 70 | 0 | Unit and property tests cover pass, fail and empty; guard covers the null filter list; integration 0 because the class is exercised through the evaluator in the integration test |
| `Filtering/FilterAttribute.cs` | 90 | 60 | 0 | 0 | 40 | Constructor and defaults unit tested; guard covers the null `filterType`; contract 0 because an attribute is not an interface; property 0 because it holds two values with no logic |
| `Filtering/MessageFilterServiceCollectionExtensions.cs` | 90 | 60 | 0 | 0 | 40 | DI tests drive both methods; guard covers null `services`; contract 0 because there is no interface to keep stable; property 0 because registration is a fixed sequence of `TryAdd` calls |
| `Filtering/MessageFilterOptions.cs` (if kept) | 80 | 0 | 0 | 0 | 0 | Property defaults unit tested; guard 0 because it has no parameters |
| `Filtering/MessageFilterErrorCodes.cs`, `FilterBehavior.cs`, `IMessageFilter.cs`, `IAsyncMessageFilter.cs` | 0 | 0 | 0 | 0 | 0 | Constants, an enum and interfaces, no executable code |
| `Diagnostics/MessageFilterLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated `[LoggerMessage]` delegates, no logic; F1 adds the `*Log.cs` rule entry to `Encina.Messaging.json` as the #244 plan does |

`EventIdRanges.cs` keeps its existing targets. Load and Benchmark tests are not required: no shared mutable state; the justification files are in F3. Every changed method must stay at CRAP 10 or below: the behavior's decision table is split into one method per behavior.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #250 (Message Filter) in pull requests F1 to F4, plan docs/plans/message-filter-implementation-plan-250.md, after #243 T2.

PROJECT CONTEXT:
Encina, net11.0, pre-1.0. Edit with Edit/Write only; PublicAPI, manifest, changelog through mechanical-fixer; docs through docs-writer. A pipeline behavior filters requests only (notifications have no behavior contract); the evaluator serves notifications at a consumer.

IMPLEMENTATION OVERVIEW:
F1 log class and EventIds 14400-14449. F2 interfaces, attribute, evaluator, AnyOf. F3 behavior, registration, integration test, justifications. F4 docs.

KEY PATTERNS:
Either<EncinaError, T>; a filtered request is a Left with a distinct code, never a success; fail closed on filter exception, missing or invalid filter type and missing context; DeadLetter never reports success when the write fails; AND by default, explicit OR; Admission stage; TryAdd registration, idempotent; no message content in telemetry; DI tests with ValidateOnBuild and ValidateScopes. Confirm Design Choices 1 to 6 first.

REFERENCE FILES:
src/Encina/Abstractions/IPipelineBehavior.cs, src/Encina.Messaging/Recoverability/, src/Encina.Messaging/DeadLetter/, src/Encina.Messaging/Diagnostics/, docs/plans/message-translator-implementation-plan-243.md, docs/plans/message-splitter-implementation-plan-245.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | Filter rules are in-memory; only a read-only per-type attribute cache |
| 2 | OpenTelemetry | ✅ Phases 2, 3, 4 | Shared integration span and counter, pattern `filter`, tag `outcome` (passed and filtered counts as the issue asks) |
| 3 | Structured Logging | ✅ Phases 1, 2, 3 | EventIds 14400-14405: filter decisions, type names and codes only |
| 4 | Health Checks | ❌ N/A | Stateless in-process logic with no dependency of its own |
| 5 | Validation | ❌ N/A | Filter predicates are not validation; the behavior sits at the `Admission` stage before the validation behavior |
| 6 | Resilience | ❌ N/A | No external call of its own; a filter that calls an external system composes its own policy |
| 7 | Distributed Locks | ❌ N/A | No shared state |
| 8 | Transactions | ❌ N/A | A deny happens before the transaction stage; nothing to commit or roll back |
| 9 | Idempotency | ❌ N/A | Deterministic given the filters; a dead-lettered request carries its existing idempotency key through the dead-letter store |
| 10 | Multi-Tenancy | ❌ N/A | The behavior reads `IRequestContext.TenantId` and stores no tenant data; the issue's "Deferred" mark is updated by the maintainer (a tenant filter is a user filter, shown in the guide and tested in F3) |
| 11 | Module Isolation | ❌ N/A | Per-type registration in the application's container; no module data held; the issue's "Deferred" mark is updated by the maintainer |
| 12 | Audit Trail | ❌ N/A | A pipeline decision with no state change except the dead-letter record, which the dead-letter store owns; the decision is logged and counted |

---

## Prerequisites & Dependencies

| Prerequisite | Status | Notes |
|--------------|--------|-------|
| #243 PR T2 (shared diagnostics, OpenTelemetry source) | Planned | Required before F1 |
| `AddEncinaRecoverability` (dead-letter orchestrator) | Merged | Needed only for `FilterBehavior.DeadLetter` |

---

## Next Steps

1. Link this plan from #250 and ask the maintainer to answer Design Choices 1 to 6 when work starts.
2. Merge #243 T2, then implement F1 to F4; re-check the 14400-14449 claim before F1.
3. Maintainer action: update the issue's cross-cutting marks to the matrix above (this plan never comments on an issue).
