# Implementation Plan: Scheduled message rate limiting per request type

> **Issue**: [#154](https://github.com/dlrivada/Encina/issues/154)
> **Type**: Feature (resilience of the scheduling processor; the issue is `status:proposal` with `needs-decision`)
> **Complexity**: Medium (no provider code under the recommended behavior; 4 core pull requests of 4 to 13 files, 5 conditional ones)
> **Estimated Scope**: ~260 lines of production code + ~700 lines of tests, manifests and documentation; about 40 file touches (about 75 if Dilemma 1 option B is chosen)
> **Family**: msg-backpressure. Siblings are cited by issue number only: #153 (scheduler backpressure, changes the cycle prelude of the same orchestrator and owns the EventId range), #144, #131, #2414 (rate-limiting decisions D1 to D3), #4380 (`Encina.Resilience`), #3424 (rejection categories and `RetryAfter`), #704, #4542, #3995 (limiter state stores), #740 (tenant-scoped limits), #739 (tenant id on scheduled messages), #147 and #301 (priority), #152 (scheduling metrics), #735, #716

---

## Summary

### What exists today (read on 2026-12-02, `origin/main` `c95c29853`)

- **The premise of the issue is half true.** `[RateLimit]` (`RateLimitAttribute`: `MaxRequestsPerWindow` 100, `WindowSizeSeconds` 60, adaptive-throttling properties), `IRateLimiter`, `AdaptiveRateLimiter` and `RateLimitingPipelineBehavior<TRequest, TResponse>` exist in `Encina.Polly`, and the scheduled dispatcher calls `IEncina.Send` or `Publish`, so a limited type is limited at dispatch. **But a rejection is not coded:** the behavior returns `EncinaError.New(errorMessage)` (`src/Encina.Polly/Behaviors/RateLimitingPipelineBehavior.cs:79`), a code-less error whose message carries the type name and counters. `EncinaErrorCodes.RateLimitExceeded` (`encina.ratelimit.exceeded`, `src/Encina/Errors/EncinaErrorCodes.cs:93`) is declared and listed as transient by `IErrorClassifier` (`IErrorClassifier.cs:176`), but `git grep RateLimitExceeded -- src` finds no producer. The plan of #4380 records the same fact (every old rejection is uncoded).
- The orchestrator turns that rejection into `Log.DispatchFailed` with code `unknown` (`error.GetCode().IfNone("unknown")`, `SchedulerOrchestrator.cs:470`) and `MarkAsFailedAsync`, which asks `IScheduledMessageRetryPolicy.Compute(message.RetryCount, _options.MaxRetries, now)` (`:536`): a limited message consumes one of its `MaxRetries` (default 3) and can be dead-lettered by a quota it did nothing wrong against.
- The stored `IScheduledMessage.RequestType` is an assembly-qualified name; the orchestrator resolves the `Type` with `Type.GetType` before dispatch (`:444`). The Polly behavior keys its bucket by `typeof(TRequest).Name`, the short name, so two request types with the same short name in different namespaces share one bucket; the future core must key by the full type identity.
- `IScheduledMessage` has no `TenantId` (#739). `EncinaErrorMetadataKeys.RetryAfter` (`encina.retry_after`, a `TimeSpan`) exists and `error.GetDetails()` reads it (`ErrorCategoryHttp.cs:134`).
- The maintainer decisions D1 to D3 of #2414 (2026-10-23) and ADR-055 R1, R3 and R8 define the target: one partitioned core in `Encina.Resilience` (not built; #4380, and the plan of #740 states the core has no implementation issue), attributes and options feeding one model, tenant partition by default with fail-closed denial, state stores per cache (#704, #4542). `IScheduledMessageRateLimiter`, `RateLimitDecision` and `RateLimitBehavior` do not exist. `Encina.Messaging` has no Polly or Resilience reference.

### Corrections to the issue text

- The error code is **not** produced today; Phase 2 makes it true for the interim limiter (category `RateLimited`, `RetryAfter` in the details), and #4380 PR-14 deletes that file later.
- The scheduler quota is the **same quota as live traffic**: a provider limit (SendGrid, Twilio) is shared by a direct `Send` and a scheduled one. A second, scheduler-only acquisition would count one dispatch twice (once by the scheduler, once by the behavior inside `Send`). That is why Dilemma 2 gains an option C (react to the coded rejection) that the issue does not list.
- "Skip needs a store operation" holds only for deferring to a later time; leaving a message untouched keeps it due and consumes no retry, with a cost described in Dilemma 1.
- `ITenantContext` does not exist (`ITenantProvider`, `IRequestContext.TenantId`); the deferrals to #713-#732 and #756-#758 name unrelated issues.

### What this plan delivers

- Phase 2: the interim limiter rejects with `encina.ratelimit.exceeded`, `ErrorCategory.RateLimited` and `RetryAfter` (skipped if #3424 or #4380 PR-11 lands first).
- Phase 3: `SchedulingRateLimitBehavior` (`Fail`, `Wait`, `Skip`) and `SchedulingOptions.RateLimit` (behavior and a bounded wait), and the orchestrator branch that handles a coded rate-limit rejection without calling `MarkAsFailedAsync`: `Wait` sleeps the `RetryAfter` (capped) through `TimeProvider` and dispatches once more, then leaves the message due; `Skip` leaves it due at once; neither touches `RetryCount`.
- Phase 4: two instruments, a slow-path span and logs (ids 12770-12774 of the range `MessagingSchedulingFlowControl`, owned by #153).
- Phases 5 and 6 are conditional on Dilemmas 1 and 2.
- Not delivered: the partitioned core, a distributed counter and a tenant partition (#2414, #4380, #704, #4542, #740, #739); a health signal from limiter state (the core does not expose one yet).
- Affected packages: `Encina.Messaging`, `Encina.Polly` (Phase 2 only), core `Encina` (range, already registered by #153). Provider category: Scheduling over Database; **no provider code** unless Dilemma 1 option B is chosen (then all 10 database providers).

---

## Design Choices

<details>
<summary><strong>1. What the processor does with a rate-limited due message (Dilemma 1)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Wait` for `RetryAfter`, bounded by `RateLimitMaxWait`, dispatch once more, then leave the message due (no store call, `RetryCount` untouched)** | No store change; keeps due order inside a type; no retry burned | Head-of-line blocking inside the cycle (bounded by the cap); a limited message stays at the head of the due query, so a batch full of limited messages starves other types until the quota frees |
| **B) `Skip`: defer the message to a later time with a store operation that does not touch `RetryCount`** | Other types keep flowing; no starvation | A new method on 3 ADO, 3 Dapper, the EF Core store (3 providers) and MongoDB stores, `FakeScheduledMessageStore` and `InstrumentedScheduledMessageStore`; must keep the message priority of #147 and #301 |
| **C) `Fail` through the retry policy (today)** | No new code | A quota rejection consumes retries and can dead-letter the message |

### Chosen Option: **A — bounded `Wait`, then leave due** (recommended, pending the maintainer)

### Rationale

- A wins when volumes are low or batches mix types, with no store change; B wins when several types share a batch with very different quotas; C wins when a message that never gets a slot should surface as a failure quickly. The default of `SchedulingRateLimitBehavior` is `Fail`, so the adoption is opt-in and today's behavior is unchanged. Under B, Phase 5 splits into four pull requests (below) and the enum member `Skip` defers instead of leaving due.

</details>

<details>
<summary><strong>2. How `Encina.Messaging` reaches the limiter (Dilemma 2)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A seam `IScheduledMessageRateLimiter` in `Encina.Messaging`, implemented by `Encina.Resilience` (the issue's proposal)** | Messaging keeps no Resilience dependency; the scheduler can have limits different from live traffic | A second acquisition per dispatch, so a type with `[RateLimit]` is counted twice unless the pipeline is told a permit is held; one more abstraction; nothing implements it until the core exists |
| **B) `Encina.Messaging` references `Encina.Resilience`** | No duplicated contract | A new package dependency that ADR-050 must allow; `Encina.Resilience` does not exist (#4380) |
| **C) No limiter reference: react to the coded rejection (`encina.ratelimit.exceeded`, `RateLimited`, `RetryAfter`) that the dispatch already returns from the pipeline** | One quota for all traffic and no double counting; works with the interim limiter and the future core unchanged; no new abstraction; tenant partition follows the pipeline | The rejection happens after deserialization and the pipeline up to the limiter; depends on the limiter coding its rejection (Phase 2 and #4380); cannot give the scheduler limits different from live traffic |

### Chosen Option: **C — react to the coded rejection** (recommended, pending the maintainer)

### Rationale

- C wins when a provider quota is shared by every path that calls the provider, which is the use case of the issue; A wins when scheduled traffic needs its own quota (for example a nightly bulk send that must not use the daytime allowance); B wins if the maintainer extends the resilience row of ADR-050 and ships messaging with resilience. Under A, Phase 6 adds the seam, its decision type and the permit-held context key that makes the behavior skip.

</details>

<details>
<summary><strong>3. Telemetry names and the tenant tag (Dilemma 3)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Instruments on the `Encina.Messaging` meter (ADR-054 D3) tagged by request type and behavior, no tenant tag: the row has no tenant until #739** | Correct today; bounded cardinality (the request types of the application) | Deviates from ADR-054 D4 and SPEC-002 AC-044 (tenant tag when tenancy is on; #2676) |
| **B) Tenant tag when tenancy is registered** | Follows ADR-054 D4 | No tenant to read before #739 |

### Chosen Option: **A — no tenant tag until #739** (recommended, pending the maintainer)

### Rationale

- A wins until #739 lands; B follows in that issue's telemetry phase. Instruments: `encina.scheduling.ratelimit.limited` (counter; tags `encina.scheduling.request_type` and `encina.scheduling.ratelimit.behavior`), `encina.scheduling.ratelimit.wait` (histogram, unit `s`); neither ends in `_total`; the span is `encina.scheduling.ratelimit.wait`, started only when a wait happens.

</details>

<details>
<summary><strong>4. Error code and category of a rate-limit rejection</strong></summary>

**Class:** Settled
**Settled by:** ADR-062 (the `RateLimited` row: "the caller exceeded a rate", HTTP 429, `Retry-After` when known; choice rules R1, R3, R4 and R7 do not apply to a quota rejection), ADR-029 and `IErrorClassifier` (`encina.ratelimit.exceeded` is transient), #2414 decision (reuse, no new `RateLimitExceeded` code).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Reuse `EncinaErrorCodes.RateLimitExceeded` with `ErrorCategory.RateLimited` and the `RetryAfter` detail** | The code already exists and is classified; one code for every limiter | Phase 2 edits an interim file |
| **B) A new scheduling-specific code** | Local | A second code for one condition; the classifier would not know it |

### Chosen Option: **A — reuse the existing code**

### Rationale

- The rejection message never reaches a log or storage: the orchestrator records the error code only (AGENTS.md section 3). #3424 owns `RetryAfter` for the other rejections (circuit breaker, timeout, bulkhead); Phase 2 covers only the rate limiter and is skipped if that issue or #4380 PR-11 lands first.

</details>

<details>
<summary><strong>5. Tenant partition, opt-in and time</strong></summary>

**Class:** Settled
**Settled by:** #2414 decision D3 and SPEC-002 DEC-006 (request type by tenant by default when tenancy is registered; a request without a tenant is denied unless it opts out explicitly and the opt-out is logged), AGENTS.md section 3 (every pattern optional, disabled by default; `TimeProvider` by injection; background loops never let an exception escape).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The scheduler implements no partition of its own: the partition is whatever the limiter in the pipeline applies to the dispatch context, and the scheduled message's tenant reaches that context with #739; the behavior defaults to `Fail` (today's) and the wait uses `Task.Delay(delay, _timeProvider, token)`** | One rule in one place; complies with D3 and DEC-006 | Until #739 a tenant-partitioned limiter denies a tenantless scheduled dispatch with its own tenant code, which the scheduler treats as a normal failure (not as a rate limit), so it is never waited on |
| **B) The scheduler partitions by request type itself** | Works before #739 | A second partition rule; bypasses the fail-closed tenant gate |

### Chosen Option: **A — no partition in the scheduler**

### Rationale

- Only A keeps the fail-closed rule in one place. A request-type key must be injective (a pair of tenant and full type identity, never string concatenation, and never the short type name).

</details>

---

## Implementation Phases

### Phase 1: EventId range (PR-1, 4 files, skipped when #153 PR-1 is on main)

<details>
<summary><strong>Tasks</strong></summary>

1. Register `EventIdRanges.MessagingSchedulingFlowControl = (12760, 12779)` exactly as Phase 1 of the #153 plan does (range, `PublicAPI.Unshipped.txt`, registry rows, `["Encina.Messaging"]` mapping in `EncinaEventIdAllocationTests`). This plan uses ids 12770-12774 (12775-12779 spare).
2. If #153's PR-1 is already on `origin/main`, this phase is empty.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```
CONTEXT:
- Issue #154, plan docs/plans/scheduling-rate-limit-implementation-plan-154.md. The range is shared with #153 (12760-12769 are #153's, 12770-12779 are #154's). Re-read docs/engineering/eventid-block-registry.md and EventIdRanges.cs first.

TASK:
Register the range only if it is absent from origin/main; otherwise do nothing.

KEY RULES:
- Never register the same range twice; never use an id outside 12770-12779 in this plan.

REFERENCE FILES:
- src/Encina/Diagnostics/EventIdRanges.cs
- docs/plans/scheduling-backpressure-implementation-plan-153.md
```

</details>

### Phase 2: Coded rejection in the interim limiter (PR-2, 4 files)

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `src/Encina.Polly/Behaviors/RateLimitingPipelineBehavior.cs`: on `!acquireResult.IsAllowed` return `EncinaErrors.Create(EncinaErrorCodes.RateLimitExceeded, ErrorCategory.RateLimited, "Rate limit exceeded", details: new Dictionary<string, object?> { [EncinaErrorMetadataKeys.RetryAfter] = acquireResult.RetryAfter })` (only when `RetryAfter` is known); the constant message replaces the interpolated one (the counters stay in the existing structured log, which already logs numbers and the type name only).
2. Tests: edit `tests/Encina.UnitTests/Polly/RateLimitingPipelineBehaviorTests.cs` (the rejected path asserts the code, the category through `GetCategory()` and the detail); `.github/coverage-manifest/Encina.Polly.json` per-file entry for the touched file (through `mechanical-fixer`); `changelog.d/154-ratelimit-coded-rejection.fixed.md` (through `mechanical-fixer`).
3. #4380 PR-14 deletes this file; the PR body says so, and the change is skipped when #3424 or #4380 PR-11 has landed.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```
CONTEXT:
- Issue #154, plan Phase 2. Today the behavior returns EncinaError.New(errorMessage), code-less and carrying the type name and counters in its message.

TASK:
Return a coded RateLimited error with the RetryAfter detail and update the unit test.

KEY RULES:
- The message is constant; no type name, count or tenant in EncinaError.Message.
- The ErrorCategory is passed as the named category: argument.
- No change to AdaptiveRateLimiter.

REFERENCE FILES:
- src/Encina.Polly/Behaviors/RateLimitingPipelineBehavior.cs
- src/Encina/Errors/EncinaErrorMetadataKeys.cs
- tests/Encina.UnitTests/Polly/RateLimitingPipelineBehaviorTests.cs
```

</details>

### Phase 3: Options and the orchestrator reaction (PR-3, 13 files)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** in `src/Encina.Messaging/Scheduling/RateLimiting/`: `SchedulingRateLimitBehavior.cs` (`Fail`, `Wait`, `Skip`; `Skip` here leaves the message due and is renamed `Defer` only if Dilemma 1 option B is chosen), `SchedulingRateLimitOptions.cs` (`Behavior = Fail`, `MaxWait = 30 s`), `SchedulingRateLimitOptionsValidator.cs` (`MaxWait` above zero when the behavior is `Wait`), `SchedulingRateLimitLog.cs` (ids 12770 message limited, 12771 waiting, 12772 gave up and left due, 12773 limiter rejection without `RetryAfter`, 12774 spare).
2. **Modify** `SchedulingOptions.cs` (`public SchedulingRateLimitOptions RateLimit { get; } = new();`), `MessagingServiceCollectionExtensions.cs` (`RegisterScheduling` validates the options at registration), and `SchedulerOrchestrator.cs`: in `DispatchMessageAsync`, before `MarkAsFailedAsync`, a private `HandleRateLimitedAsync(message, error, requestType, ct)` runs when `error.GetCode()` equals `EncinaErrorCodes.RateLimitExceeded` and the behavior is not `Fail`; it returns a small result (`Handled`, `Redispatch`), keeps the cyclomatic complexity of `DispatchMessageAsync` unchanged by the extraction, and reads the delay from `error.GetDetails()` (`EncinaErrorMetadataKeys.RetryAfter`, capped at `MaxWait`, `MaxWait` when absent).
3. `PublicAPI.Unshipped.txt` and `.github/coverage-manifest/Encina.Messaging.json` (through `mechanical-fixer`).
4. Tests: new `SchedulingRateLimitOptionsValidatorTests.cs` and `SchedulingRateLimitRegistrationTests.cs` (provider built with `ValidateOnBuild` and `ValidateScopes`), additions to `SchedulerOrchestratorTests.cs` (each behavior; `RetryCount` untouched and `MarkAsFailedAsync` never called under `Wait` and `Skip`; a second rejection leaves the message due; a non-rate-limit `Left` still fails; `FakeTimeProvider` advances the wait), `SchedulingRateLimitGuardTests.cs`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```
CONTEXT:
- Issue #154, plan Phase 3. Dilemmas 1 to 3 are recommended, pending the maintainer: build bounded Wait and leave-due, reaction to the coded rejection, no tenant tag.
- #153 adds an optional constructor parameter to the same orchestrator; this phase adds no constructor parameter (the options are read from SchedulingOptions).

TASK:
Add the options, the validator, the log class and the orchestrator branch, and the tests.

KEY RULES:
- A rate-limit rejection never reaches MarkAsFailedAsync under Wait and Skip, and never touches RetryCount.
- EncinaError.Message never reaches a log; only the error code and the request type name.
- The wait uses Task.Delay(delay, _timeProvider, cancellationToken); OperationCanceledException propagates as the existing safety net expects.

REFERENCE FILES:
- src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs
- src/Encina/Errors/EncinaErrorMetadataKeys.cs
- tests/Encina.UnitTests/Messaging/Scheduling/SchedulerOrchestratorTests.cs
```

</details>

### Phase 4: Observability (PR-4, 6 files)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Messaging/Diagnostics/SchedulingRateLimitMetrics.cs` (the two instruments of Design Choice 3 on the `Encina.Messaging` meter); extend `SchedulingActivitySource.cs` with `StartRateLimitWait`; call both from the orchestrator branch of Phase 3.
2. `Encina.Messaging.json` (through `mechanical-fixer`); tests: new `SchedulingRateLimitMetricsTests.cs` (`MeterListener`), an orchestrator assertion that a wait emits the span.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```
CONTEXT:
- Issue #154, plan Phase 4. #152 owns the Encina.Messaging meter registration; #153 adds other instruments to the same meter.

TASK:
Add the two instruments and the slow-path span, and call them from the orchestrator.

KEY RULES:
- ADR-054: lowercase dotted names, no _total, seconds with unit s; tags are request type and behavior only; no tenant tag (Dilemma 3 option A).
- The span starts only when a wait happens and HasListeners() is true.

REFERENCE FILES:
- src/Encina.Messaging/Diagnostics/SchedulingProcessorMetrics.cs
- src/Encina.Messaging/Diagnostics/SchedulingActivitySource.cs
```

</details>

### Phase 5: Defer without a retry (conditional on Dilemma 1 option B; PR-5 ADO, PR-6 Dapper, PR-7 EF Core and MongoDB, PR-8 interface)

<details>
<summary><strong>Tasks</strong></summary>

1. A store operation `DeferAsync(Guid messageId, DateTime nextAtUtc, CancellationToken)` that updates `ScheduledAtUtc` and leaves `RetryCount` and the priority untouched. Implementations first, interface last, so every pull request builds: PR-5 the three ADO stores (SQL Server `@param`, PostgreSQL, MySQL with backtick identifiers) with their integration tests on the shared `[Collection("ADO-<Database>")]` fixtures; PR-6 the three Dapper stores; PR-7 `ScheduledMessageStoreEF` (one store, tested on three providers) and `ScheduledMessageStoreMongoDB`; PR-8 the member on `IScheduledMessageStore`, `FakeScheduledMessageStore`, `InstrumentedScheduledMessageStore` and the orchestrator call.
2. Each PR: PublicAPI and manifest lines, unit, guard, contract and integration tests for its providers, at most 15 files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```
CONTEXT:
- Issue #154, plan Phase 5. Build only after the maintainer picked Dilemma 1 option B. All 10 database providers are required (ADO x3, Dapper x3, EF Core x3 through one store, MongoDB).

TASK:
Add DeferAsync to every store, then to the interface and the orchestrator.

KEY RULES:
- Asynchronous with a CancellationToken; never the synchronous ADO overloads.
- The new time comes from the injected TimeProvider; RetryCount and priority are not touched.
- Integration tests use the shared collection fixtures; no .md justification.

REFERENCE FILES:
- src/Encina.ADO.SqlServer/Scheduling/ScheduledMessageStoreADO.cs
- src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageStoreEF.cs
- src/Encina.MongoDB/Scheduling/ScheduledMessageStoreMongoDB.cs
```

</details>

### Phase 6: Limiter seam (conditional on Dilemma 2 option A; PR-9, about 8 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `IScheduledMessageRateLimiter` (`ValueTask<Either<EncinaError, RateLimitDecision>> TryAcquireAsync(ScheduledRateLimitRequest request, CancellationToken)`; `ScheduledRateLimitRequest(Type RequestType, string? TenantId)`; `RateLimitDecision(bool Allowed, TimeSpan? RetryAfter)`), the orchestrator acquisition before dispatch, a `Left` treated as a denial that leaves the message due (fail closed, logged by code), and the permit-held key in the request context so the interim behavior skips its own acquisition. Registration fails at startup when `Behavior` is not `Fail` and no implementation is registered.
2. The implementation lives in `Encina.Resilience` and is written by the core's issue, not here.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```
CONTEXT:
- Issue #154, plan Phase 6. Build only after the maintainer picked Dilemma 2 option A.

TASK:
Add the seam, its types and the orchestrator acquisition with the startup check.

KEY RULES:
- Fail closed: a Left or a missing tenant under registered tenancy denies; the opt-out is explicit and logged.
- The seam keys by Type and tenant as a pair, never by a concatenated string.

REFERENCE FILES:
- docs/plans/tenant-rate-limiting-implementation-plan-740.md
- src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs
```

</details>

### Phase 7: Integration, load and benchmark justification (PR-10, 6 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/Scheduling/SchedulerRateLimitScenarios.cs` and three thin provider classes (SQL Server, PostgreSQL, MySQL) on the shared `[Collection("EFCore-<Database>")]` fixtures: a limited message is left due, `RetryCount` is unchanged in the database, and it dispatches in a later cycle once the fake limiter allows it. The ADO, Dapper and MongoDB stores have no scheduler cycle scenario today and receive no provider code under the recommended options; under Dilemma 1 option B each provider PR carries its own integration test.
2. `tests/Encina.LoadTests/Messaging/Scheduling/SchedulingRateLimitLoadTests.cs` (many due messages of several types against different limits; the wait stays bounded).
3. `tests/Encina.BenchmarkTests/Encina.Benchmarks/SchedulingRateLimit.md`: justification (one code comparison per failed dispatch, not a hot path; the core's own benchmarks cover the limiter).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```
CONTEXT:
- Issue #154, plan Phase 7. Integration tests use shared collection fixtures; the justification file follows the AGENTS.md section 9 template and is never used for a database integration test.

TASK:
Add the scenario with its three provider classes, the load test and the benchmark justification.

KEY RULES:
- ClearAllDataAsync in InitializeAsync; FakeTimeProvider for waits.

REFERENCE FILES:
- tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/Scheduling/SchedulerCycleScenarios.cs
```

</details>

### Phase 8: Documentation (PR-11, 4 files)

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: `docs/features/scheduling-rate-limits.md` (put `[RateLimit]` on the request type, choose the behavior, why the quota is shared with live traffic), the `Encina.Messaging` README section, `docs/INVENTORY.md`.
2. Through `mechanical-fixer`: `changelog.d/154-scheduling-rate-limit.added.md`. An ADR only if Dilemma 2 option B extends ADR-050 (ADR number assigned when the ADR pull request opens).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 8</strong></summary>

```
CONTEXT:
- Issue #154, plan Phase 8. Documentation follows the encina-docs skill.

TASK:
Write the feature page, the README section, the inventory rows and the fragment.

KEY RULES:
- Identifiers verified in src/; no hand-typed coverage figure (covref markers only); English only.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md
- docs/plans/scheduling-rate-limit-implementation-plan-154.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Requirement | Key Details |
|----------|-------------|-------------|
| ADR-055 R1, R3, R8 and #2414 D1 to D3 | One partitioned core; attributes and options feed one model; tenant partition | The scheduler consumes the quota, it does not own a limiter |
| ADR-062 | `RateLimited` category, `Retry-After` when known | Design Choice 4 |
| ADR-029, `IErrorClassifier` | `encina.ratelimit.exceeded` is transient | Retry semantics stay in the policy |
| ADR-054 D3, D4 | Names, tenant tag | `Encina.Messaging` meter; no tenant tag until #739 (Dilemma 3) |
| SPEC-002 DEC-006 | Fail closed on missing tenant | Design Choice 5 |
| AGENTS.md section 3 | Opt-in, `TimeProvider`, no swallowed errors | Phase 3 |
| Token bucket (BullMQ, Polly rate limiter) | Industry comparison | The core's concern |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|----------------------|
| `RateLimitingPipelineBehavior`, `RateLimitAttribute`, `AdaptiveRateLimiter` | `src/Encina.Polly/` | The interim limiter; Phase 2 codes its rejection |
| `EncinaErrorCodes.RateLimitExceeded`, `EncinaErrorMetadataKeys.RetryAfter`, `ErrorCategory.RateLimited` | `src/Encina/Errors/` | Code, detail and category |
| `SchedulerOrchestrator`, `SchedulingOptions`, `IScheduledMessageRetryPolicy` | `src/Encina.Messaging/Scheduling/` | The reaction branch |
| `SchedulingActivitySource`, `SchedulingProcessorMetrics` | `src/Encina.Messaging/Diagnostics/` | Extended |
| `SchedulerCycleScenarios` | `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/Scheduling/` | Scenario base |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (`MessagingSchedulingFlowControl`, registered by #153 PR-1) | 12770-12779 | #154 uses 12770-12773 (12774-12779 spare); #153 owns 12760-12769. Block 12750-12799 is the first free slot after the claims of plans on main through 12749; 12800-12899 belongs to the schema-registry family |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production, new | 5 | `Scheduling/RateLimiting/` (4 files), `SchedulingRateLimitMetrics.cs` |
| Production, edited | 6 | `RateLimitingPipelineBehavior.cs`, `SchedulingOptions.cs`, `SchedulerOrchestrator.cs`, `MessagingServiceCollectionExtensions.cs`, `SchedulingActivitySource.cs`, `EventIdRanges.cs` (only if #153 has not landed) |
| Tests | 13 | 6 new unit and guard files, 3 edited, scenario with 3 provider classes, load test, justification |
| Manifests, PublicAPI, changelog | 6 | `Encina.Polly.json`, `Encina.Messaging.json`, `PublicAPI.Unshipped.txt` and 2 fragments, over several PRs |
| Documentation | 3 | Feature page, README, INVENTORY |
| **Total** | **about 40 touches** | PR-1 4 (conditional), PR-2 4, PR-3 13, PR-4 6, PR-10 6, PR-11 4; conditional PR-5 to PR-9 about 35 more touches; each at most 15 files and 1500 lines |

### Provider Matrix (only if Dilemma 1 option B)

| Provider | `DeferAsync` | Notes |
|----------|:-:|-------|
| ADO SqlServer, PostgreSQL, MySQL | PR-5 | `UPDATE ... SET ScheduledAtUtc = @next` without `RetryCount`; MySQL backtick identifiers |
| Dapper SqlServer, PostgreSQL, MySQL | PR-6 | Same SQL through Dapper |
| EF Core SqlServer, PostgreSQL, MySQL | PR-7 | One `ScheduledMessageStoreEF`, tested on three providers |
| MongoDB | PR-7 | `UpdateOne` on the due filter |

### Per-file coverage targets

| File | Unit | Guard | Property | Contract | Integration | Justification |
|------|-----:|------:|---------:|---------:|------------:|---------------|
| `Scheduling/SchedulerOrchestrator.cs` (edited) | 90 | 30 | 0 | 0 | 65 | Keeps the manifest values of the file; the new branch is driven by unit tests for every behavior and by the EF scenario. |
| `Scheduling/RateLimiting/SchedulingRateLimitOptionsValidator.cs` | 95 | 20 | 0 | 0 | 0 | One unit case per rule. |
| `Scheduling/RateLimiting/SchedulingRateLimitOptions.cs`, `SchedulingRateLimitBehavior.cs` | 80 | 0 | 0 | 0 | 0 | Property bags and an enum with no parameters to guard. |
| `Diagnostics/SchedulingRateLimitMetrics.cs`, `SchedulingRateLimitLog.cs` | 80 | 0 | 0 | 0 | 0 | Internal types exercised through `MeterListener` and a fake logger; guard tests cannot reach them. |
| `Encina.Polly/Behaviors/RateLimitingPipelineBehavior.cs` (edited) | 70 | 20 | 0 | 0 | 60 | Raises the package floors (unit 60, guard 15, integration 60) for a file the PR touches; unit tests drive the rejected path and the existing guard tests the constructor. |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Combined prompt for all phases</strong></summary>

```
PROJECT CONTEXT:
Encina is a pre-1.0 .NET 10 / C# 14 library; no backward compatibility, no [Obsolete]. Issue #154 lets the scheduled-message processor handle a rate-limited dispatch without burning retries. Dilemmas 1 to 3 are recommended, pending the maintainer: bounded Wait then leave due, react to the coded rejection (no seam), no tenant tag until #739.

IMPLEMENTATION OVERVIEW:
PR-1 range (only if #153 has not registered it); PR-2 the interim limiter rejects with encina.ratelimit.exceeded, RateLimited and RetryAfter; PR-3 SchedulingRateLimitBehavior, options, validator, logs and the orchestrator branch; PR-4 instruments and span; PR-5 to PR-8 DeferAsync on every store (only if Dilemma 1 option B); PR-9 the seam (only if Dilemma 2 option A); PR-10 integration, load and benchmark justification; PR-11 documentation.

KEY PATTERNS:
- A coded rate-limit Left is handled by the orchestrator before MarkAsFailedAsync; RetryCount is never touched by Wait or Skip.
- Constant error messages; logs carry the error code and the request type name only.
- TimeProvider for every wait; the loop never lets an exception escape.
- Registration validated at registration time; DI proven with ValidateOnBuild and ValidateScopes.
- PublicAPI, manifests and changelog through mechanical-fixer; documentation through docs-writer.

REFERENCE FILES:
- docs/plans/scheduling-rate-limit-implementation-plan-154.md
- src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs
- src/Encina.Polly/Behaviors/RateLimitingPipelineBehavior.cs
- src/Encina/Errors/EncinaErrorMetadataKeys.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Limits act on live counters; shared counter state across instances is #704 and #4542. |
| 2 | OpenTelemetry | ✅ | Phase 4: limited counter and wait histogram on the `Encina.Messaging` meter, slow-path span; extends #152 (the issue's deferral to #713-#720 named unrelated issues). |
| 3 | Structured Logging | ✅ | Phase 3: ids 12770-12773 in the range registered by #153; error code and type name only. |
| 4 | Health Checks | ⏭️ | The limiter state reaches `SchedulingHealthCheck` only when the core exposes it (#4380, #728); no issue is needed now, it is part of the core's telemetry plan. |
| 5 | Validation | ❌ | No user input; the options are validated at registration. |
| 6 | Resilience | ✅ | Rate limiting is the resilience pattern; the scheduler reacts to the quota and stays independent of the circuit breaker (#2278 decision A). |
| 7 | Distributed Locks | ❌ | Counting is limiter state, not a lock; multi-instance claiming is #716. |
| 8 | Transactions | ❌ | The scheduler manages its own state; a waiting message is not committed or changed. |
| 9 | Idempotency | ❌ | A message left due is the same message; re-execution safety is #735. |
| 10 | Multi-Tenancy | ⏭️ | The tenant partition is the limiter's rule (#2414 D3), reaching scheduled dispatches with #739 and #740. |
| 11 | Module Isolation | ❌ | Module-independent behavior. |
| 12 | Audit Trail | ❌ | Infrastructure concern with no business action. |

---

## Prerequisites & Dependencies

| Item | Needed by | State |
|------|-----------|-------|
| #153 PR-1 (the range) | PR-3 logs | Plan in this batch; PR-1 here registers it if #153 has not |
| #4380 and the partitioned core | A production limiter beyond the interim one | Open; the interim `Encina.Polly` limiter (Phase 2) covers the first delivery |
| #3424 (rejection categories and `RetryAfter`) | Phase 2 | Open bug; Phase 2 is skipped if it lands first |
| #739 (tenant id on scheduled messages) | A tenant partition for scheduled dispatches | Open |
| #147 and #301 | Dilemma 1 option B | Plans on main; a deferred message must keep its priority |

---

## Next Steps

1. The maintainer answers Dilemmas 1 to 3 when work on #154 starts; the answers go in `## Maintainer Decisions` and the Chosen Option lines lose "recommended, pending the maintainer".
2. Brief PR-2 and PR-3 first (with #153's PR-1 on main); PR-5 to PR-9 only after Dilemmas 1 and 2 are answered with options B and A.
3. Agree with the #153 lane that the range is registered once and that each plan's changes to `SchedulerOrchestrator` land in separate pull requests.
