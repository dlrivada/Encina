# Implementation Plan: Message Translator (Typed Translators, Explicit Composition, Opt-In Re-Dispatch Behavior)

> **Issue**: [#243](https://github.com/dlrivada/Encina/issues/243)
> **Type**: Feature (Enterprise Integration Pattern, pipeline)
> **Related**: #244 (Content Enricher, planned next, reuses the shared pieces owned here), #245, #246, #250 (same EIP family, not planned here), #260 (CloudEvents, planned), #340 (request enrichment, planned), #2184 (pipeline stage contract), ADR-001, ADR-006, ADR-018, ADR-021, ADR-052, ADR-054
> **Complexity**: Medium (small surface; the care is in what a behavior can and cannot do to a request)
> **Estimated Scope**: ~450 lines of production code + ~900 lines of tests, in four pull requests of at most 15 files

---

## Summary

### What exists today (read on 2026-12-08, `main` `6be0707c5`, `net11.0`)

- No `IMessageTranslator`, `IAsyncMessageTranslator` or translator behavior exists in `src/` (grep for `MessageTranslat` finds nothing).
- `Encina.Messaging` already ships one EIP component, `ContentRouter` (`src/Encina.Messaging/ContentRouter/`): `ValueTask<Either<EncinaError, T>>`, `TimeProvider`, `[LoggerMessage]`, registered by `MessagingConfiguration.UseContentRouter`. Other patterns have their own extension (`AddEncinaRecoverability`).
- `IPipelineBehavior<TRequest, TResponse>.Handle(request, context, nextStep, ct)` has a `nextStep` callback **without a request parameter** (`src/Encina/Abstractions/RequestHandlerDelegate.cs`). A behavior cannot hand a different message to the next step, and a translation changes the type (`TSource` to `TTarget`). The only way to run a handler of `TTarget` from a behavior on `TSource` is to dispatch it again with `IEncina.Send` and not call `nextStep`.
- `PipelineStage` (`src/Encina/Pipeline/Ordering/PipelineStage.cs`) declares `InputPreparation = 800` before `Validation = 900`, but stages are not yet applied (#2184): behaviors run in registration order.
- `Encina.OpenTelemetry` subscribes messaging sources by name (`ServiceCollectionExtensions.cs`, `Encina.Messaging.Outbox` and others); `Encina.Messaging` metrics use `Meter("Encina")`.

### What this plan delivers

- Namespace `Encina.Messaging.Translation`: `IMessageTranslator<TSource, TTarget>`, `IAsyncMessageTranslator<TSource, TTarget>`, composition (`Then`) and a sync-to-async adapter, error codes.
- `TranslatorPipelineBehavior<TSource, TTarget, TResponse>` that translates a request and re-dispatches it (Design Choice 1), registered explicitly per pair by `AddEncinaRequestTranslation<TSource, TTarget, TResponse, TTranslator>()`.
- **Shared pieces of the EIP family, owned by this plan**: `ActivitySource` `Encina.Messaging.Integration` and the `encina.integration.operations` counter (`src/Encina.Messaging/Diagnostics/`), tagged by pattern, plus its subscription in `Encina.OpenTelemetry`. #244 reuses them; #245, #246 and #250 may reuse them.
- Provider category: none (in-process, provider-independent). Affected packages: `Encina.Messaging`, `Encina.OpenTelemetry`, `Encina` (EventId range only).

---

## Design Choices

<details>
<summary><strong>1. What "automatic translation" means in the pipeline</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The behavior translates `TSource` and re-dispatches `TTarget` with `IEncina.Send(target, context, ct)`; it never calls `nextStep`; both requests share `TResponse`** | Handlers only know the new format (version upcast); satisfies the issue's `TranslatorPipelineBehavior` criterion; the target runs its own validators, authorization and transaction | The source pipeline inside the behavior is skipped; a second dispatch appears in traces and audit |
| **B) No pipeline behavior; the application calls the translator at the messaging boundary (consume, publish) before `Send` or `Publish`** | No nested dispatch; any pair of types, notifications included; nothing hidden | The criterion "`TranslatorPipelineBehavior` for automatic translation" is dropped |
| **C) Change `RequestHandlerCallback<TResponse>` to accept a replaced request** | No nested dispatch | A core contract change over every behavior and cannot change the type anyway |

### Chosen Option: **A - Re-dispatch behavior** (recommended, pending the maintainer)

### Rationale

- A wins when old callers send `OrderV1` and only an `OrderV2` handler exists; B wins for external formats (XML, partner JSON) converted where the message enters or leaves. The explicit translator API of Phase 1 already covers B's use, so A adds only the behavior. C cannot translate a type, so it does not solve the problem.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Where the behavior sits in the pipeline</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `PipelineStage.InputPreparation` (800)** | Authentication, authorization and compliance of the source run first; validators, transaction and inbox run once, on the target | Source validators never run, so the translator must handle malformed old input |
| **B) `PipelineStage.HandlerPreparation` (1600)** | Source validators run | The target is dispatched inside the source's transaction and inbox, giving a nested transaction and two deduplication records |

### Chosen Option: **A - InputPreparation** (recommended, pending the maintainer)

### Rationale

- A wins for version upcasting, where the target owns validation; B wins when the old contract has validation rules the new one lacks. Until #2184 applies stages, the order is the registration order, so the behavior documents that it must be registered before transaction and inbox behaviors, and Phase 3 rejects a `TSource` that implements `IIdempotentRequest` (`src/Encina.Messaging/Inbox/InboxPipelineBehavior.cs`) so one message id is never recorded twice.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Async return type</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ValueTask<Either<EncinaError, TTarget>>`** | Matches `IPipelineBehavior`, `IEncina` and `IContentRouter`; no allocation for synchronous completion | Must be awaited once |
| **B) `Task<Either<EncinaError, TTarget>>`, as filed** | Familiar, can be awaited twice | Differs from the neighbouring contracts |

### Chosen Option: **A - ValueTask** (recommended, pending the maintainer)

### Rationale

- A wins for hot paths and consistency; B wins for implementers who cache or share the task. The maintainer's answer also applies to `IContentEnricher` in #244.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Chaining several translators (V1 to V2 to V3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Explicit composition `v1ToV2.Then(v2ToV3)`; the first `Left` stops the chain** | Type-safe at compile time; visible; no resolution rules | The application wires each ladder |
| **B) Resolve a path from the registered translators at runtime** | Less wiring for long version ladders | Ambiguous paths and cycles need rules and runtime errors |

### Chosen Option: **A - Explicit composition** (recommended, pending the maintainer)

### Rationale

- A wins with two or three versions; B wins with long ladders and many source types.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. How translation is switched on</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `services.AddEncinaRequestTranslation<TSource, TTarget, TResponse, TTranslator>()`, one call per pair** | Nothing is registered unless called; closed generic behavior only for that pair; no provider package is touched | Differs from `UseContentRouter` |
| **B) A flag in `MessagingConfiguration` (`UseMessageTranslator`) plus a translation registry** | Same shape as `UseContentRouter` | The flag cannot name the pairs; every provider registration path that calls the `Register*` helpers must call the new one |

### Chosen Option: **A - Per-pair extension** (recommended, pending the maintainer)

### Rationale

- A wins because the types must be named anyway; B wins if the maintainer wants every messaging pattern switched on in one configuration object. #244 follows this answer.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Failure semantics</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `Left` from the translator fails the request unchanged; an exception becomes `Left` `encina.translation.failed` (`ErrorCategory.Internal`); `OperationCanceledException` propagates; a `Right` with `null` is `failed`; the target `Send` result is returned as is** | Nothing is swallowed; the caller sees the translator's own code | None material |
| **B) Fall back to the untranslated request** | Request still handled | Hides a broken translator; for a re-dispatch there is no handler for the old type |

### Chosen Option: **A - Fail the request**

### Rationale

- Rules require `Either` results, never swallowed errors, and cancellation to propagate. The error message carries no message content, and logs carry type names and error codes only.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (ROP; errors never swallowed; `EncinaError.Message` never logged); ADR-001; ADR-052 (cancellation is not an error); ADR-062 and `src/Encina/Errors/ErrorCategory.cs` (`Internal` is "a server fault: a bug", which is what a thrown translator exception is; a translator that finds malformed legacy input returns its own `Left`, for example `InvalidRequest`, and that code passes through unchanged)

</details>

<details>
<summary><strong>7. Placement and public surface</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.Messaging/Translation/`, both the sync and async interfaces** | The issue's affected package; next to `ContentRouter`; both interfaces are acceptance criteria | `Encina.Messaging` grows |
| **B) A new `Encina.Translation` package** | Smaller messaging package | A project for a handful of files, not asked for |

### Chosen Option: **A - Encina.Messaging**

### Rationale

- The abstractions of the messaging patterns live in `Encina.Messaging` and the closest precedent, `ContentRouter`, is in that package. The plan also touches `Encina` (the EventId range, which section 7 requires to be registered there) and `Encina.OpenTelemetry` (the source subscription), which the issue leaves unticked; both edits are small and listed in the file counts.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (provider coherence: abstractions and options live in `Encina.Messaging`) and section 7 (ranges registered in `src/Encina/Diagnostics/EventIdRanges.cs`); precedent `src/Encina.Messaging/ContentRouter/`

</details>

<details>
<summary><strong>8. When registration is validated and what it rejects</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `AddEncinaRequestTranslation` throws `InvalidOperationException` at registration for: `TSource == TTarget` (endless re-dispatch), a `TSource` that implements `IIdempotentRequest` (one message id would be recorded twice), a pair that closes a cycle, and a second translation for the same `TSource` (the first behavior never calls `nextStep`, so a second one would be silently shadowed, depending on registration order)** | Wiring faults appear at startup, in the DI test, never as a silent skip | Registrations spread over modules fail at the second call, not at first use |
| **B) Accept every registration and return `Left` `encina.translation.misconfigured` on the first dispatch of an invalid pair** | Never throws while building the container | The fault shows only when that request type is first sent, and a shadowed translation is only found by reading code |

### Chosen Option: **A - Fail at registration** (recommended, pending the maintainer)

### Rationale

- A wins for startup validation and for DI tests; B wins if modules register translations independently and the application wants the container to build whatever the wiring. Registration state is kept in a singleton marker listing the registered pairs; the rule "one translation per `TSource`" holds under both options, and the Phase 3 tests cover each rejection (same type, idempotent source, cycle, `A->B` followed by `A->C`).

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Lifetime and ownership of the shared telemetry</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Translator registered with `TryAddScoped` as `ContentRouter` is; one family source `Encina.Messaging.Integration` and counter `encina.integration.operations` (tags `pattern`, `outcome`) created by this plan and reused by #244** | One subscription for every EIP pattern; follows the per-pattern sources and `Meter("Encina")` of the other messaging patterns | Later EIP plans depend on this plan's PR T2 |
| **B) Each pattern owns its own source and counter** | No cross-plan dependency | One more `AddSource` per pattern; no family-level view |

### Chosen Option: **A - Scoped translator, one family source**

### Rationale

- The scoped lifetime lets a translator use scoped dependencies and matches `AddScoped<IContentRouter, ContentRouter>` (`src/Encina.Messaging/MessagingServiceCollectionExtensions.cs`); the naming follows `OutboxActivitySource` (`Encina.Messaging.Outbox`) and `Meter("Encina", "1.0")` of `MessagingStoreMetrics`, and ADR-054 (lowercase dotted names, no personal data in tags).

**Class:** Trivial
**Settled by:** precedent `src/Encina.Messaging/MessagingServiceCollectionExtensions.cs` (`AddScoped<IContentRouter, ContentRouter>`), `src/Encina.Messaging/Diagnostics/OutboxActivitySource.cs`, `src/Encina.Messaging/Diagnostics/MessagingStoreMetrics.cs`; ADR-054

</details>

---

## Implementation Phases

### Delivery order and size

| PR | Phase | Content | Files |
|----|-------|---------|-------|
| T1 | 1 | Interfaces, composition, error codes, load and benchmark justifications | 13 |
| T2 | 2 | Shared diagnostics, log class, EventId range | 12 |
| T3 | 3 | Behavior, registration, telemetry wiring, integration test | 10 |
| T4 | 4 | Documentation | 4 |

### Phase 1: Contracts and Composition (T1)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Messaging/Translation/IMessageTranslator.cs`: `public interface IMessageTranslator<in TSource, TTarget> { Either<EncinaError, TTarget> Translate(TSource source); }`.
2. **Create** `IAsyncMessageTranslator.cs`: `ValueTask<Either<EncinaError, TTarget>> TranslateAsync(TSource source, CancellationToken cancellationToken = default);` (return type per Design Choice 3).
3. **Create** `MessageTranslatorExtensions.cs` (`public static`): `AsAsync(this IMessageTranslator<TSource, TTarget>)`, `Then(this IAsyncMessageTranslator<TSource, TMiddle>, IAsyncMessageTranslator<TMiddle, TTarget>)`; the private adapters are nested sealed classes.
4. **Create** `MessageTranslationErrorCodes.cs` (`encina.translation.failed`).
5. `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Messaging.json` and `changelog.d/243-message-translator.added.md` through `mechanical-fixer`.
6. Tests: `tests/Encina.UnitTests/Messaging/Translation/MessageTranslatorExtensionsTests.cs`; `tests/Encina.GuardTests/Messaging/Translation/MessageTranslatorExtensionsGuardTests.cs` (null translators); `tests/Encina.ContractTests/Messaging/Translation/MessageTranslatorContractTests.cs` (real implementations: `Left` propagates, cancellation propagates, composed result equals sequential result); `tests/Encina.PropertyTests/Messaging/Translation/TranslatorCompositionPropertyTests.cs` (associativity; first `Left` stops).
7. **Create** the two justification files required by AGENTS.md section 9 for the skipped test types: `tests/Encina.LoadTests/Messaging/Translation/MessageTranslation.md` and `tests/Encina.BenchmarkTests/Messaging/Translation/MessageTranslation.md`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina (net11.0, pre-1.0). Issue #243, plan docs/plans/message-translator-implementation-plan-243.md, phase 1.
TASK: create the two interfaces, MessageTranslatorExtensions (AsAsync, Then) and error codes in src/Encina.Messaging/Translation/ with unit, guard, contract and property tests.
KEY RULES: Either<EncinaError, T>; first Left stops a chain; OperationCanceledException propagates; no [Obsolete]; PublicAPI, manifest, changelog through mechanical-fixer; apply the maintainer's answers to Design Choices 3 and 4 first.
REFERENCE FILES: src/Encina.Messaging/ContentRouter/, src/Encina/Results/EitherHelpers.cs.
```

</details>

---

### Phase 2: Shared Diagnostics of the EIP Family (T2)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Messaging/Diagnostics/IntegrationPatternActivitySource.cs` (`internal static`; source `Encina.Messaging.Integration`; `Start(string pattern, string sourceType, string targetType)` guarded by `HasListeners()`; span `encina.integration.<pattern>`, so `translator` here and `content_enricher` in #244; tags `encina.integration.pattern`, `encina.integration.source_type`, `encina.integration.target_type`; `Fail(activity, errorCode)`).
2. **Create** `IntegrationPatternMetrics.cs` (`Meter("Encina", "1.0")`, `Counter<long>` `encina.integration.operations`, tags `pattern` and `outcome` = `succeeded` or `failed`). No tenant, id or message content.
3. **Create** `Diagnostics/MessageTranslationLog.cs` (`[LoggerMessage]` partial): 14200 translated (Debug), 14201 translation returned an error code (Warning), 14202 translator threw (Error, exception type plus `ForLogging()`).
4. **Modify** `src/Encina/Diagnostics/EventIdRanges.cs` (`MessagingTranslation = (14200, 14249)`), `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md` (row and "Current block"), `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`["Encina.Messaging"]` gains the name).
5. **Modify** `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs` (`tracing.AddSource("Encina.Messaging.Integration")`).
6. Manifests `Encina.Messaging.json`, `Encina.json`, `Encina.OpenTelemetry.json`; unit test `tests/Encina.UnitTests/Messaging/Translation/IntegrationPatternDiagnosticsTests.cs` (`ActivityListener` and `MeterListener`).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #243 plan, phase 2. Phase 1 merged.
TASK: add the shared EIP ActivitySource and counter, the translation [LoggerMessage] class (14200-14202), register the range and the OpenTelemetry source.
KEY RULES: ADR-021 (register before use, re-check the registry, docs/plans and open PRs for 14200-14249); ADR-054 (lowercase dotted names, no _total, no personal data in tags); EncinaError.Message never logged.
REFERENCE FILES: src/Encina.Messaging/Diagnostics/OutboxActivitySource.cs, MessagingStoreMetrics.cs, src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs.
```

</details>

---

### Phase 3: Behavior and Registration (T3)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `Translation/TranslatorPipelineBehavior.cs`: `public sealed class TranslatorPipelineBehavior<TSource, TTarget, TResponse> : IPipelineBehavior<TSource, TResponse> where TSource : IRequest<TResponse> where TTarget : IRequest<TResponse>`, `[PipelineStage(PipelineStage.InputPreparation)]`, constructor `(IAsyncMessageTranslator<TSource, TTarget> translator, IEncina encina, ILogger<TranslatorPipelineBehavior<TSource, TTarget, TResponse>> logger)`. `Handle`: translate, on `Left` return it, on exception return `encina.translation.failed`, else `encina.Send(target, context, ct)`; `nextStep` is never called.
2. **Create** `Translation/MessageTranslationServiceCollectionExtensions.cs`: `AddEncinaRequestTranslation<TSource, TTarget, TResponse, TTranslator>(this IServiceCollection services)` with `TTranslator : class, IAsyncMessageTranslator<TSource, TTarget>`; registers the translator (`TryAddScoped`) and `IPipelineBehavior<TSource, TResponse>` with `TryAddEnumerable`. Applies Design Choices 8 and 9: throws `InvalidOperationException` at registration when `TSource == TTarget`, when `TSource` implements `IIdempotentRequest`, when the pair closes a cycle with an earlier registration, or when `TSource` already has a translation (a marker singleton records the pairs). A sync translator registers through `AsAsync()` in an overload.
4. `PublicAPI.Unshipped.txt`, manifest, `changelog.d/243-message-translator-behavior.added.md` through `mechanical-fixer`.
5. Tests: `tests/Encina.UnitTests/Messaging/Translation/TranslatorPipelineBehaviorTests.cs`; `.../MessageTranslationRegistrationTests.cs` (provider built with `ValidateOnBuild` and `ValidateScopes`; absent without the call; same type, cycle, idempotent source and a second translation for the same source `A->B` then `A->C` rejected, the first one still working); `tests/Encina.GuardTests/Messaging/Translation/TranslatorPipelineBehaviorGuardTests.cs` (constructor, request, context, nextStep, and null `services` on the registration extension); `tests/Encina.ContractTests/Messaging/Translation/TranslatorBehaviorContractTests.cs` (`nextStep` never invoked).
6. `tests/Encina.IntegrationTests/Messaging/Translation/MessageTranslationPipelineIntegrationTests.cs` (real `AddEncina`: V1 sent, V2 handler answers; the V2 validator and authorization behaviors run on the nested dispatch; the correlation id is unchanged; no database, so no collection fixture).
7. Wire the Phase 2 activity, counter and log calls into the behavior (`pattern` = `translator`; no tenant tag until the #2676 helper exists) and assert them in the behavior tests.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #243 plan, phase 3. Phases 1 and 2 merged. nextStep has no request parameter, so the behavior re-dispatches with IEncina.Send.
TASK: TranslatorPipelineBehavior and AddEncinaRequestTranslation with the registration checks, DI test with ValidateOnBuild and ValidateScopes, guard, contract and integration tests.
KEY RULES: never call nextStep; never swallow a Left; no message content in logs or tags; pass the same IRequestContext to the nested Send; apply the maintainer's answers to Design Choices 1, 2, 5 and 8 (under 1 B there is no behavior and T3 documents the boundary pattern).
REFERENCE FILES: src/Encina/Abstractions/IEncina.cs, IPipelineBehavior.cs, src/Encina.Messaging/Recoverability/RecoverabilityServiceCollectionExtensions.cs.
```

</details>

---

### Phase 4: Documentation and Finalization (T4)

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: `docs/features/message-translator.md` (usage, composition, re-dispatch semantics, registration order, what source gates run), `src/Encina.Messaging/README.md`, `docs/INVENTORY.md`, `ROADMAP.md`.
2. XML docs with examples on every public member (done per phase); no ADR (Design Choice 1 changes no core contract).
3. `dotnet build --configuration Release` with zero warnings; each flag reaches the per-file targets below.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: issue #243 plan, phase 4.
TASK: ask docs-writer for the feature guide, README, INVENTORY and ROADMAP lines; run build and tests; report measured per-file coverage.
KEY RULES: no hand-typed coverage figures (covref markers).
REFERENCE FILES: docs/features/, .claude/skills/encina-docs/SKILL.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| Enterprise Integration Patterns, Message Translator | Convert one message format into another between systems | The two translator interfaces |
| `AGENTS.md` section 3 | ROP, errors never swallowed, privacy of messages | Failure semantics and telemetry |
| ADR-021 | EventId range registered first | Phase 2 |
| ADR-054 | Telemetry naming and privacy | Phase 2 |
| ADR-052 | Cancellation propagates | Failure semantics |
| #2184 | Pipeline stage contract | Placement |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IPipelineBehavior`, `IEncina.Send(request, context, ct)` | `src/Encina/Abstractions/` | Re-dispatch behavior |
| `ContentRouter` | `src/Encina.Messaging/ContentRouter/` | Pattern shape, logging, tests |
| `MessagingStoreMetrics`, `OutboxActivitySource` | `src/Encina.Messaging/Diagnostics/` | Meter and ActivitySource style |
| `PipelineStage` | `src/Encina/Pipeline/Ordering/PipelineStage.cs` | Declared stage |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | `MessagingTranslation` = **14200-14249** (14200-14202 used) | 14000-14199 are claimed by the #124, #126 and open PR plans; searched `EventIdRanges.cs`, the block registry, `docs/plans` and open PR diffs on 2026-12-08, nothing claims 14200 or above. #244 takes 14250-14299 |

### Estimated File Count

| PR | New src | Changed src | New tests | Edited tests | Manifest | Other | Files |
|----|---------|-------------|-----------|--------------|----------|-------|-------|
| T1 | 4 | 1 (PublicAPI) | 4 | 0 | 1 | 3 (changelog, load and benchmark justification files) | 13 |
| T2 | 3 | 3 (`EventIdRanges.cs`, Encina PublicAPI, OpenTelemetry) | 1 | 1 | 3 | 1 (registry) | 12 |
| T3 | 2 | 1 (PublicAPI) | 5 | 0 | 1 | 1 (changelog) | 10 |
| T4 | 0 | 0 | 0 | 0 | 0 | 4 (docs) | 4 |

T2 adds no new PublicAPI line to `Encina.Messaging` (the diagnostics are internal). Interfaces added are new, so there are no existing implementers or callers to update. `Encina.Messaging` already has `InternalsVisibleTo` for the unit, guard, contract and property test projects.

Per-file coverage targets (new manifest entries; a 0 means the flag cannot reach it):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Translation/MessageTranslatorExtensions.cs` | 95 | 60 | 80 | 80 | 0 | Composition is pure and table-driven; guard covers null translators; contract and property tests run the chain |
| `Translation/TranslatorPipelineBehavior.cs` | 90 | 50 | 50 | 0 | 60 | All outcomes unit tested; the integration test dispatches through the real pipeline |
| `Translation/MessageTranslationServiceCollectionExtensions.cs` | 90 | 60 | 0 | 0 | 40 | Registration checks driven by DI and guard tests |
| `Translation/MessageTranslationErrorCodes.cs` | 0 | 0 | 0 | 0 | 0 | Constants only, no executable code |
| `Translation/IMessageTranslator.cs`, `IAsyncMessageTranslator.cs` | 0 | 0 | 0 | 0 | 0 | Interfaces, no executable code |
| `Diagnostics/IntegrationPatternActivitySource.cs`, `IntegrationPatternMetrics.cs` | 85 | 0 | 0 | 0 | 0 | Listener tests; internal static, no validated public parameter |
| `Diagnostics/MessageTranslationLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated logging, excluded like `ContentRouterLog` |

Test types skipped: Load and Benchmark (stateless, no shared state; the translator is application code). AGENTS.md section 9 requires the justification files, so PR T1 creates `tests/Encina.LoadTests/Messaging/Translation/MessageTranslation.md` and `tests/Encina.BenchmarkTests/Messaging/Translation/MessageTranslation.md` in the format of section 9 (Status, Justification, Adequate Coverage from Other Test Types, Recommended Alternative, Related Files, Date, Issue).

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #243 (Message Translator) in four pull requests T1 to T4, plan docs/plans/message-translator-implementation-plan-243.md.

PROJECT CONTEXT:
Encina, net11.0, pre-1.0, no compatibility layers. Edit with Edit/Write only; PublicAPI, manifest, changelog through mechanical-fixer; docs through docs-writer. nextStep carries no request, so translation re-dispatches.

IMPLEMENTATION OVERVIEW:
T1 interfaces, composition, codes. T2 shared EIP diagnostics, EventIds 14200-14249, OpenTelemetry source. T3 behavior, registration, tests. T4 docs.

KEY PATTERNS:
Either<EncinaError, T>; cancellation propagates; no message content in logs or tags; TryAdd; DI test with ValidateOnBuild and ValidateScopes; guard tests for every public parameter. Confirm the maintainer's answers to Design Choices 1 to 5 and 8 before T1.

REFERENCE FILES:
src/Encina.Messaging/ContentRouter/, src/Encina/Abstractions/IPipelineBehavior.cs, IEncina.cs, src/Encina.Messaging/Diagnostics/OutboxActivitySource.cs.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | In-memory transformation, nothing to cache |
| 2 | OpenTelemetry | ✅ Phases 2, 3 | Shared `Encina.Messaging.Integration` source and `encina.integration.operations` counter |
| 3 | Structured Logging | ✅ Phases 2, 3 | EventIds 14200-14202, type names and codes only |
| 4 | Health Checks | ❌ N/A | No dependency to check |
| 5 | Validation | ✅ Phase 3 | The translated request is dispatched, so its registered validators run; proved by the integration test |
| 6 | Resilience | ❌ N/A | No external call by Encina; an async translator owns its own |
| 7 | Distributed Locks | ❌ N/A | Stateless |
| 8 | Transactions | ❌ N/A | The behavior opens none; the target's transaction behavior applies to the nested dispatch |
| 9 | Idempotency | ✅ Phase 3 | An `IIdempotentRequest` source is rejected at registration so one id is never recorded twice |
| 10 | Multi-Tenancy | ❌ N/A | Same `IRequestContext` flows to the target; translation itself is tenant-agnostic |
| 11 | Module Isolation | ❌ N/A | In-process step; the context (module included) is passed through unchanged |
| 12 | Audit Trail | ❌ N/A | No state change; the audit behavior records both dispatches as it does today |

---

## Prerequisites & Dependencies

| Prerequisite | Status | Notes |
|--------------|--------|-------|
| Pipeline stages applied | #2184 (open) | Until then registration order decides; documented in Phase 4 |
| #244 | Follows T2 | Reuses the shared diagnostics; nothing else blocks, the code builds on `main` today |

---

## Next Steps

1. Link this plan from #243 and ask the maintainer to answer Design Choices 1 to 5 and 8 when work starts.
2. Implement T1 to T4 in order; re-check the 14200-14249 claim before T2.
