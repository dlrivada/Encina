# Implementation Plan: Scheduled message backpressure handling (adaptive batch size and backoff)

> **Issue**: [#153](https://github.com/dlrivada/Encina/issues/153)
> **Type**: Feature (resilience of the scheduling processor; the issue is `status:proposal` with `needs-decision`)
> **Complexity**: Medium (no provider code under the recommended signal; 7 pull requests of 4 to 15 files)
> **Estimated Scope**: ~420 lines of production code + ~1,100 lines of tests, manifests and documentation; about 70 file touches
> **Family**: msg-backpressure. Siblings are cited by issue number only: #144 (streaming channel, owns `Encina.Streaming`), #154 (scheduler rate limiting, adds a second optional collaborator to the same orchestrator), #131 (general controller), #152 (scheduling tracing and metrics, plan on main), #159 (scheduling analytics, plan on main, owns the store count), #147 and #301 (scheduled-message priority, plans on main), #138 and #139 (load shedding and adaptive concurrency in `Encina.Resilience`), #716, #735, #739, #740 (lock, idempotency, tenant id, tenant limits)

---

## Summary

### What exists today (read on 2026-12-02, `origin/main` `c95c29853`)

- `SchedulerOrchestrator.ProcessDueMessagesAsync` fetches `SchedulingOptions.BatchSize` (default 100) due messages with `_store.GetDueMessagesAsync(_options.BatchSize, _options.MaxRetries, ct)` (`src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs:311`); the size is a fixed option and nothing measures the backlog.
- `ScheduledMessageProcessor` (a `BackgroundService`) sleeps between cycles with `Task.Delay(_options.ProcessingInterval, stoppingToken)` (`ScheduledMessageProcessor.cs:123`): **the injected `TimeProvider` is used only for the cycle stopwatch** (`:140`, `:154`), so a backoff "through the injected `TimeProvider`", as the issue assumes, needs that delay replaced by `Task.Delay(delay, _timeProvider, stoppingToken)`.
- The only count that exists is `SchedulerOrchestrator.GetPendingCountAsync` (`:424-432`), which loads every due row (`GetDueMessagesAsync(int.MaxValue, ...)`) to count them: running it while overloaded would materialize the whole backlog. `SchedulingHealthCheck` reads `OverdueCriticalThreshold + 1` rows instead (`src/Encina.Messaging/Health/SchedulingHealthCheck.cs`).
- `IScheduledMessageStore` has seven members and no count or lag operation; the stores order by `ScheduledAtUtc` (`ScheduledMessageStoreEF.cs:67`, `ORDER BY ScheduledAtUtc` in the SQL Server ADO store, `:106`). The plan of #159 adds `GetStatisticsAsync` (pending, due, overdue counts) to the interface, and the plans of #147 and #301 change the order to priority first.
- `SchedulingOptions` has no validation and is registered as a singleton instance (`services.AddSingleton(schedulingOptions)`, `MessagingServiceCollectionExtensions.cs`, `RegisterScheduling`), so `ValidateOnStart` does not apply; validation must be called at registration.
- `SchedulerOrchestrator` is built in 8 test files at 28 call sites (`git grep "new SchedulerOrchestrator("`), its constructor already ends in optional parameters, and `Encina.Messaging` references only `Encina`, LanguageExt and `Microsoft.Extensions.*` abstractions (no Polly). The health check is registered by `new SchedulingHealthCheck(store, options)` inside `AddEncinaScheduling` of `Encina.AspNetCore` (`HealthCheckBuilderExtensions.cs:222`).
- `SystemOverloaded` does not exist. The existing `EncinaErrorCodes.RateLimitExceeded` is a different condition (a caller over a quota).

### Corrections to the issue text

- **`Overloaded` as batch size 0 can never recover** (the backlog shrinks only by processing). The issue already records this; the recovery rule is Dilemma 3.
- **A backlog signal slows the drain of the backlog that raised it.** Shrinking the batch under a large backlog protects the database and downstream systems only when they are the bottleneck; if producers merely outrun the processor, it makes the backlog grow. This is Dilemma 5, and the reason the recommended `Overloaded` rule keeps a floor.
- The issue's count thresholds (5,000 / 10,000 / 50,000) cannot be observed from a batch of 100 without a store count; the signal is Dilemma 1.
- The deferrals to #713-#732 and #756-#758 name unrelated issues; observability extends #152, the tenant work is #739 and #740.

### What this plan delivers

- In `Encina.Messaging` (`Scheduling/Backpressure/`): `SchedulingBackpressureState` (`Normal`, `Warning`, `Critical`, `Overloaded`), `SchedulingBackpressureInfo`, `ISchedulingBackpressureDetector`, a lag-based monitor, `SchedulingBackpressurePolicy` (batch size and backoff as pure functions), validated `SchedulingBackpressureOptions` on `SchedulingOptions` (off by default), the integration in `SchedulerOrchestrator` and `ScheduledMessageProcessor`, three instruments, one span, `[LoggerMessage]` events in the new range `MessagingSchedulingFlowControl` (12760-12779, #153 owns 12760-12769) and the backpressure state in `SchedulingHealthCheck`.
- Shared pieces and owner: this plan owns the cycle prelude (batch size and backoff) of the orchestrator and the range registration; #154 owns the per-message permit and ids 12770-12779; #152 owns the `Encina.Messaging` meter registration and the span helpers this plan extends; #159 owns any store count.
- Not delivered: a store count (Dilemma 1 option A consumes #159's `GetStatisticsAsync`, it does not add `CountDueAsync`); priority-aware shedding (a follow-up of #147 and #301); tenant-scoped limits (#739, #740); a metric for downstream health (Dilemma 5 option B).
- Affected packages: `Encina.Messaging`, `Encina.AspNetCore` (one registration line), core `Encina` (the range). Provider category: Scheduling over Database; **no provider code changes under the recommended signal**, so the 10-provider matrix is satisfied by the existing stores.

---

## Design Choices

<details>
<summary><strong>1. The signal the detector reads (Dilemma 1)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A count of due messages: consume `GetStatisticsAsync` of the #159 plan (a new `CountDueAsync` is not added)** | Exact "messages waiting", matches the issue's count thresholds | Depends on #159 landing; one more store call per cycle; the 10-provider integration tests of #159 carry the proof |
| **B) Lag of the longest-due message in the batch the cycle already fetched (`now - (NextRetryAtUtc ?? ScheduledAtUtc)`), observed after each fetch and applied to the next cycle** | No store or SQL change, no extra call, no prerequisite; age is what a user feels (50,000 messages that are 1 second old are healthy, 100 messages that are 2 hours old are not) | Thresholds are durations, not counts; the exact backlog size is unknown; the stores order by `ScheduledAtUtc` (and #147 and #301 put priority first), so the batch may not hold the longest-due row overall; a message that #154 leaves due on a quota keeps its due time and counts as lag |

### Chosen Option: **B — lag of the longest-due fetched message** (recommended, pending the maintainer)

### Rationale

- B wins when the store interface must stay stable and the work should not wait for #159; A wins when operators reason in "messages waiting". `ISchedulingBackpressureDetector.GetInfoAsync` keeps one contract for both: under B it reads the last observation and never fails, under A it reads the store and a `Left` fails the cycle visibly (never read as `Normal`). Under A the `Observe` member of the interface and Phase 3's monitor are replaced by a count-reading detector, and #159 becomes a prerequisite.
- The due time is `NextRetryAtUtc ?? ScheduledAtUtc` because the due query also returns retried rows by `NextRetryAtUtc` while their `ScheduledAtUtc` stays old (`ScheduledMessageStoreADO.cs:101-105`); measuring from `ScheduledAtUtc` would read one retry with a long delay as backlog age. Interaction with #154 (which merges after this plan): under the recommended behavior there, a rate-limited message stays due with unchanged times, so a quota-limited backlog raises this lag and can degrade the processor; that cost is recorded in Dilemma 1 of the #154 plan.

</details>

<details>
<summary><strong>2. Shared backpressure vocabulary (Dilemma 2)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One set in core `Encina`, owned by the first issue implemented (#131 names `BackpressureLevel`, #144 `BackpressureStrategy`)** | One name per concept, one dashboard | Forces a backlog state and a buffer strategy into one model |
| **B) Scheduling keeps its own types in `Encina.Messaging.Scheduling`, named with the `Scheduling` prefix (`SchedulingBackpressureState`)** | Fits the domain; no cross-issue dependency; no ambiguity when both namespaces are imported | Near-synonyms across packages |

### Chosen Option: **B — own prefixed types** (recommended, pending the maintainer)

### Rationale

- B wins when the domains differ (backlog age versus buffer fill), which is the case here and in the #144 plan (its Dilemma 2 recommends the same). A wins when one backpressure signal is wanted across scheduling and streaming; then #131 owns the vocabulary and the rename is local to `SchedulingBackpressureState.cs`. This changes the type names the issue proposes (`BackpressureState`, `BackpressureInfo`, `IBackpressureDetector`).

</details>

<details>
<summary><strong>3. What happens at `Overloaded` (Dilemma 3)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A floor of one message (or an eighth of the batch) per cycle plus the maximum backoff** | Always makes progress and recovers by itself | Keeps adding load while a downstream system is failing |
| **B) Process nothing (batch 0) and reject new schedules with a coded `scheduling.overloaded` error (`Unavailable`, ADR-062; not R1, R3, R4 or R7)** | Shields a failing downstream and the database completely | No recovery without outside action: nothing drains, so it needs an explicit resume signal or a timed probe; `ScheduleAsync` gains a failure path |

### Chosen Option: **A — a floor plus the maximum backoff** (recommended, pending the maintainer)

### Rationale

- A wins when the overload comes from producers (a spike) and draining must go on; B wins when it comes from a downstream outage. Under B, Phase 5 adds `SchedulingErrorCodes.Overloaded`, the rejection in `ScheduleAsync` and a timed probe (one message per `MaxBackoff`), and the health check maps `Overloaded` to unhealthy; under A it is degraded.

</details>

<details>
<summary><strong>4. Defaults, thresholds and the health mapping (Dilemma 4)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Cited starting values: `WarningLag` 1 minute, `CriticalLag` 5 minutes (equal to `SchedulingHealthCheckOptions.OverdueTolerance`), `OverloadLag` 15 minutes, `BaseBackoff` 1 second, `MaxBackoff` 30 seconds (the issue's), batch divisors 2, 4, 8 with a floor of 1; Warning and Critical degrade the health check; calibrated by the load test of Phase 6** | Works when enabled; one switch to adopt | The numbers are starting points, not measurements |
| **B) No defaults: enabling backpressure without every threshold fails at startup** | No invented numbers | Adoption needs a calibration run first |

### Chosen Option: **A — starting values, enabled explicitly** (recommended, pending the maintainer)

### Rationale

- A wins for adoption (the feature is off by default, so a default only matters to someone who turned it on); B wins if the maintainer wants no unmeasured number shipped. The validator rejects thresholds that are not ascending and `BaseBackoff > MaxBackoff` under either option.

</details>

<details>
<summary><strong>5. Direction of the adaptation (Dilemma 5)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Shrink the batch and back off on backlog age (the issue)** | Simple; absorbs spikes that hit the database pool shared with producers | Slows the drain of the backlog that raised it |
| **B) Adapt on dispatch outcomes of the last cycle (failure ratio, cycle duration) and keep the backlog for telemetry and health only** | Reacts to what harms downstream; healthy backlog drains at full speed | Needs a failure count the orchestrator does not return today (it returns successes); a different feature from the issue title |

### Chosen Option: **A — backlog age, with the floor of Dilemma 3** (recommended, pending the maintainer)

### Rationale

- A wins when the database or connection pool is the shared bottleneck; B wins when overload is a downstream outage. B can be added later as a second signal in the same detector.

</details>

<details>
<summary><strong>6. Telemetry names and the tenant tag</strong></summary>

**Class:** Settled
**Settled by:** ADR-054 D3 (a meter per package) and D4 (the tenant is a tag only when multi-tenancy is on and a tenant is resolved), as the Settled row of the #152 plan already applies it.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Instruments on the `Encina.Messaging` meter, no tenant tag: the state is one value per processor instance, so there is no tenant to resolve** | Follows D4; no cardinality risk | No per-tenant view of the backlog |
| **B) A tenant tag on the instance-wide values** | One tag set across scheduling instruments | There is no tenant to put in it |

### Chosen Option: **A — no tenant without a tenant**

### Rationale

- A per-tenant backlog needs the tenant on the row (#739) and would be a follow-up. Instruments: `encina.scheduling.backpressure.state` (observable gauge, 0 to 3), `encina.scheduling.backpressure.transitions` (counter, tag `encina.scheduling.backpressure.to`), `encina.scheduling.batch.effective_size` (histogram); none ends in `_total`, the span is `encina.scheduling.backpressure.evaluate`.

</details>

<details>
<summary><strong>7. Opt-in, failure handling, time and validation</strong></summary>

**Class:** Settled
**Settled by:** AGENTS.md section 3 (every pattern optional and disabled by default; errors are never swallowed in background infrastructure; background loops never let an exception escape; `TimeProvider` by injection; registration completeness proven with `ValidateOnBuild` and `ValidateScopes`).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `SchedulingBackpressureOptions.Enabled = false` by default; nothing is registered when off; a `Left` from the detector fails that cycle (logged by error code, retried on the next tick) and never counts as `Normal`; every delay goes through `Task.Delay(delay, _timeProvider, token)`; the options are validated by a static validator called in `RegisterScheduling`, which throws `OptionsValidationException`** | Complies with each cited rule | A small validator class |
| **B) Enabled by default with the starting values** | Protection without configuration | Changes the behavior of every scheduler; violates the opt-in rule |

### Chosen Option: **A — off by default, fail visibly**

### Rationale

- `SchedulingOptions` is a singleton instance and not `IOptions`, so the validator runs at registration and a DI test builds the provider with `ValidateOnBuild` and `ValidateScopes`. A background `Left` is never read as success.

</details>

<details>
<summary><strong>8. Shape of the options</strong></summary>

**Class:** Trivial
**Settled by:** `SchedulingOptions` is the options object of one pattern; a feature with six settings groups them in one nested object, so `Enabled` needs no `Backpressure` prefix on each name.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `SchedulingOptions.Backpressure` of type `SchedulingBackpressureOptions` (`Enabled`, lags, backoffs)** | One validator and one object to pass to the monitor | Differs from the issue's flat `EnableBackpressure` and settings |
| **B) The issue's flat properties on `SchedulingOptions`** | Matches the issue text | Six prefixed names; the thresholds are durations here, so the issue's names do not fit anyway |

### Chosen Option: **A — nested options**

### Rationale

- The issue's `EnableBackpressure` becomes `Backpressure.Enabled`, its count thresholds become the lags of Dilemma 4 (under Dilemma 1 option B), and `BaseBackoff` and `MaxBackoff` keep their names.

</details>

---

## Implementation Phases

### Phase 1: EventId range (PR-1, 4 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina/Diagnostics/EventIdRanges.cs`: `MessagingSchedulingFlowControl = (12760, 12779)`; `src/Encina/PublicAPI.Unshipped.txt` (through `mechanical-fixer`); the two registry rows (through `docs-writer`).
2. `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`: add `nameof(EventIdRanges.MessagingSchedulingFlowControl)` to the `["Encina.Messaging"]` entry. Run `EventIdRegistryAgreementTests` and `EncinaEventIdAllocationTests`.
3. #154 reuses this range for ids 12770-12779 and registers nothing of its own; by the merge order below, this pull request lands first.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```
CONTEXT:
- Issue #153, plan docs/plans/scheduling-backpressure-implementation-plan-153.md. Block 12750-12799 is the msg-backpressure family's: #144 12750-12759, #153 12760-12769 and #154 12770-12779 (one range), #341 12780-12789, #342 12790-12799. Re-read docs/engineering/eventid-block-registry.md first.

TASK:
Register EventIdRanges.MessagingSchedulingFlowControl = (12760, 12779) and map it to Encina.Messaging. No LoggerMessage yet.

KEY RULES:
- Range first, ids later, packed without gaps.
- PublicAPI and the registry page go through their specialists.

REFERENCE FILES:
- src/Encina/Diagnostics/EventIdRanges.cs
- tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

### Phase 2: Model, policy and options (PR-2, 15 files)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** in `src/Encina.Messaging/Scheduling/Backpressure/`: `SchedulingBackpressureState.cs`, `SchedulingBackpressureInfo.cs` (`sealed record SchedulingBackpressureInfo(SchedulingBackpressureState State, TimeSpan? OldestDueLag, int? PendingCount, TimeSpan RecommendedBackoff)`), `ISchedulingBackpressureDetector.cs` (`ValueTask<Either<EncinaError, SchedulingBackpressureInfo>> GetInfoAsync(CancellationToken)` and `void Observe(SchedulingCycleObservation observation)`), `SchedulingCycleObservation.cs` (`readonly record struct SchedulingCycleObservation(DateTime ObservedAtUtc, DateTime? OldestDueAtUtc, int FetchedCount)`), `SchedulingBackpressureOptions.cs` (`Enabled`, `WarningLag`, `CriticalLag`, `OverloadLag`, `BaseBackoff`, `MaxBackoff`), `SchedulingBackpressureOptionsValidator.cs`, `SchedulingBackpressurePolicy.cs` (`static int CalculateBatchSize(state, baseBatchSize)`: Normal base, Warning `max(1, base/2)`, Critical `max(1, base/4)`, Overloaded `max(1, base/8)`; `static TimeSpan CalculateBackoff(int consecutiveCycles, TimeSpan baseBackoff, TimeSpan maxBackoff)`: `min(max, base * 2^(n-1))`, zero when `n` is 0).
2. **Modify** `SchedulingOptions.cs`: `public SchedulingBackpressureOptions Backpressure { get; } = new();`.
3. `PublicAPI.Unshipped.txt` and `.github/coverage-manifest/Encina.Messaging.json` (through `mechanical-fixer`).
4. Tests (new): `tests/Encina.UnitTests/Messaging/Scheduling/SchedulingBackpressurePolicyTests.cs`, `SchedulingBackpressureOptionsValidatorTests.cs`, `SchedulingBackpressureModelTests.cs` (the records and the option defaults); `tests/Encina.GuardTests/Messaging/Scheduling/SchedulingBackpressureGuardTests.cs` (null and range checks of the policy and validator); `tests/Encina.PropertyTests/Messaging/Scheduling/SchedulingBackpressurePolicyProperties.cs` (batch size is monotonic non-increasing in severity, never below 1 and never above the base; backoff is monotonic and capped).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```
CONTEXT:
- Issue #153, plan Phase 2. Dilemmas 1 to 5 are recommended, pending the maintainer: build the recommended option and keep each choice in one file.
- Pre-1.0: no [Obsolete], no aliases.

TASK:
Create the model, the policy, the options and the validator, add SchedulingOptions.Backpressure, and write the tests.

KEY RULES:
- Pure functions in the policy (no TimeProvider, no I/O) so the CRAP of every method stays at or below 10.
- The validator reports thresholds that are not strictly ascending and BaseBackoff greater than MaxBackoff, naming the property, never a value from a secret source.
- XML docs on every public type, with an example on the options.

REFERENCE FILES:
- src/Encina.Messaging/Scheduling/SchedulingOptions.cs
- src/Encina.Messaging/Scheduling/ExponentialBackoffRetryPolicy.cs
- tests/Encina.GuardTests/Messaging/Scheduling/ExponentialBackoffRetryPolicyGuardTests.cs
```

</details>

### Phase 3: Monitor, orchestrator, processor and registration (PR-3, 14 files)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `SchedulingBackpressureMonitor.cs` (singleton; implements `ISchedulingBackpressureDetector`; `Observe` stores the longest due lag of the last fetched batch and updates the state and the consecutive-cycle count with `Interlocked` and a lock-free snapshot object; the state is recomputed each cycle from the thresholds and steps down one level per cycle; constructor `(SchedulingBackpressureOptions options, ILogger<SchedulingBackpressureMonitor> logger, TimeProvider? timeProvider = null)`) and `SchedulingBackpressureLog.cs` (`[LoggerMessage]`, ids 12760 state transition, 12761 batch reduced, 12762 backoff applied, 12763 detector failed, 12764 backpressure enabled at startup; 12765 schedule rejected while overloaded is declared only by Phase 5, so no id is left unused in the middle).
2. **Modify** `SchedulerOrchestrator.cs`: new optional last constructor parameter `ISchedulingBackpressureDetector? backpressure = null`; in `ProcessDueMessagesAsync` a private `ResolveBatchSizeAsync(ct)` (extracted to keep complexity low) reads the info, a `Left` returns that error before any fetch, and the batch size comes from `SchedulingBackpressurePolicy`; after the fetch, and **before** the early return at `messages.Count == 0`, `Observe` is called with the earliest `NextRetryAtUtc ?? ScheduledAtUtc` of the batch (null when empty) and `_timeProvider.GetUtcNow()`; without the empty-batch call the state would never return to `Normal`. No store call is added and no existing call site of the constructor changes (28 sites in 8 files compile unchanged).
3. **Modify** `ScheduledMessageProcessor.cs`: resolve the optional singleton `ISchedulingBackpressureDetector` once in `ExecuteAsync`; the inter-cycle wait becomes `Task.Delay(interval + info.RecommendedBackoff, _timeProvider, stoppingToken)` (a `Left` waits `MaxBackoff`); the existing `Task.Delay(_options.ProcessingInterval, stoppingToken)` is replaced even when backpressure is off, which also makes the loop testable with `FakeTimeProvider`.
4. **Modify** `MessagingServiceCollectionExtensions.cs` (`RegisterScheduling`): when `schedulingOptions.Backpressure.Enabled`, validate the options, register the monitor as a singleton and as `ISchedulingBackpressureDetector`.
5. `PublicAPI.Unshipped.txt` (the new optional constructor line replaces the old one) and `Encina.Messaging.json`, through `mechanical-fixer`.
6. Tests: new `SchedulingBackpressureMonitorTests.cs` (state per lag, step-down, backoff growth and reset with `FakeTimeProvider`), new `SchedulingBackpressureRegistrationTests.cs` (provider built with `ValidateOnBuild` and `ValidateScopes`, enabled and disabled), additions to `SchedulerOrchestratorTests.cs` (batch size per state, a retried row's lag, an empty batch returning to `Normal`, the detector `Left` fails the cycle and fetches nothing), new `tests/Encina.UnitTests/Messaging/Scheduling/ScheduledMessageProcessorTests.cs` (the delay includes the backoff), new `tests/Encina.ContractTests/Messaging/Scheduling/SchedulingBackpressureDetectorContractTests.cs` (the real monitor keeps the `ISchedulingBackpressureDetector` contract), new `tests/Encina.GuardTests/Messaging/Scheduling/SchedulingBackpressureMonitorGuardTests.cs` (monitor constructor), and a guard case for the new constructor parameter in `SchedulerOrchestratorGuardTests.cs`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```
CONTEXT:
- Issue #153, plan Phase 3. The orchestrator is scoped, the monitor is a singleton: never inject a scoped service into the monitor, and the processor resolves only singletons from the root provider.

TASK:
Implement the monitor, extract ResolveBatchSizeAsync in the orchestrator, change the processor delay and register the services.

KEY RULES:
- A Left from the detector fails that cycle with the error code logged, never read as Normal (AGENTS.md section 3).
- The loop never lets an exception escape; OperationCanceledException from the stopping token ends the loop.
- All time through TimeProvider; the log carries state, sizes and error codes only.

REFERENCE FILES:
- src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs
- src/Encina.Messaging/Scheduling/ScheduledMessageProcessor.cs
- src/Encina.Messaging/MessagingServiceCollectionExtensions.cs
- tests/Encina.UnitTests/Messaging/Scheduling/SchedulerOrchestratorTests.cs
```

</details>

### Phase 4: Observability and health (PR-4, 12 files)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Messaging/Diagnostics/SchedulingBackpressureMetrics.cs` (the three instruments of Design Choice 6 on the `Encina.Messaging` meter; the gauge reads the monitor's snapshot) and extend `SchedulingActivitySource.cs` with `StartBackpressureEvaluate` (the span `encina.scheduling.backpressure.evaluate`, attribute `encina.scheduling.backpressure.state`).
2. **Modify** `SchedulingHealthCheck.cs`: a new optional last constructor parameter `ISchedulingBackpressureDetector? backpressure = null`; Warning and Critical report `Degraded`, `Overloaded` reports `Degraded` (Dilemma 3 option A; `Unhealthy` under option B); the data carries the state name and lag in seconds only.
3. **Modify** `src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs` (`AddEncinaScheduling`): pass `sp.GetService<ISchedulingBackpressureDetector>()` to the check.
4. `PublicAPI.Unshipped.txt` of `Encina.Messaging` and `Encina.AspNetCore`, `Encina.Messaging.json` and `Encina.AspNetCore.json`, through `mechanical-fixer`.
5. Tests: new `SchedulingBackpressureMetricsTests.cs` (a `MeterListener` asserts the gauge, the transition tag and the histogram), additions to `SchedulingHealthCheckTests.cs` and `HealthChecksGuardTests.cs`, and one case in the AspNetCore health extension tests.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```
CONTEXT:
- Issue #153, plan Phase 4. #152 owns the Encina.Messaging meter registration (AddMeter in Encina.OpenTelemetry, its PR T3) and the span helpers; this phase starts only after #152 T3 is on main, so no Encina.OpenTelemetry file is edited here.

TASK:
Add the three instruments, the span helper, the health-check mapping and its registration.

KEY RULES:
- ADR-054: lowercase dotted names, no _total, durations in seconds; no tenant tag (Design Choice 6).
- EncinaError.Message never reaches a tag, a log or the health data; state name and seconds only.
- HasListeners and Instrument.Enabled keep the unobserved path free.

REFERENCE FILES:
- src/Encina.Messaging/Diagnostics/SchedulingProcessorMetrics.cs
- src/Encina.Messaging/Diagnostics/SchedulingActivitySource.cs
- src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs
- tests/Encina.UnitTests/Messaging/Health/SchedulingHealthCheckTests.cs
```

</details>

### Phase 5: Overloaded rejection (PR-5, 12 files, only if Dilemma 3 option B is chosen)

<details>
<summary><strong>Tasks</strong></summary>

1. `SchedulingErrorCodes.Overloaded = "scheduling.overloaded"` (category `Unavailable`; a rejection of a caller's request because the scheduler is saturated is not a lookup, a missing input, a store failure or an outbound call).
2. `SchedulerOrchestrator.ScheduleAsync` returns `Left(scheduling.overloaded)` while the state is `Overloaded`; the policy returns batch size 0 and a timed probe of one message per `MaxBackoff` (so the state can leave `Overloaded`); log id 12765.
3. `PublicAPI.Unshipped.txt` and the manifest through `mechanical-fixer`; unit tests (rejection, probe recovery with `FakeTimeProvider`), a guard case, and the health mapping to unhealthy.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```
CONTEXT:
- Issue #153, plan Phase 5. Build this phase only after the maintainer picked Dilemma 3 option B.

TASK:
Add the overloaded error code, the schedule rejection and the timed probe.

KEY RULES:
- Constant error message; the producer sees only the code.
- The probe must exist: without it the state can never leave Overloaded.

REFERENCE FILES:
- src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs
- src/Encina/Errors/ErrorCategory.cs
```

</details>

### Phase 6: Integration, load and benchmark tests (PR-6, 14 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/Scheduling/SchedulerBackpressureScenarios.cs` plus three thin classes (SQL Server, PostgreSQL, MySQL) on the shared `[Collection("EFCore-<Database>")]` fixtures, `[Trait("Category", "Integration")]`: a seeded old backlog moves the state to `Warning`, the next cycle fetches the reduced batch, the state returns to `Normal` after the backlog drains. Because the lag depends on each store returning the due rows and their times alike, the seven existing store test classes of the other providers (`ADO/{SqlServer,PostgreSQL,MySQL}/Scheduling/ScheduledMessageStoreADOTests.cs`, `Dapper/{SqlServer,PostgreSQL,MySQL}/Scheduling/ScheduledMessageStoreDapperTests.cs`, `Infrastructure/MongoDB/Stores/ScheduledMessageStoreMongoDBIntegrationTests.cs`) each gain a case: an overdue row and a retried row come back with `ScheduledAtUtc` and `NextRetryAtUtc` equal to the seeded UTC values, so the lag is the same on all 10 providers (the EF family through the scenario). `Encina.Messaging.json` gains the orchestrator integration target in this pull request.
2. `tests/Encina.LoadTests/Messaging/Scheduling/SchedulingBackpressureLoadTests.cs`: a growing backlog degrades and recovers without exceeding the connection pool; calibrates the starting values of Dilemma 4.
3. `tests/Encina.BenchmarkTests/Encina.Benchmarks/SchedulingBackpressure.md`: justification file (the evaluation is one comparison per cycle, every 30 seconds by default; adequate coverage from unit, property and load tests).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```
CONTEXT:
- Issue #153, plan Phase 6. Integration tests use the shared collection fixtures; never new SqlServerFixture() and never IClassFixture for database fixtures.

TASK:
Add the scenario, its three provider classes, the case in the seven store test classes, the load test and the benchmark justification.

KEY RULES:
- ClearAllDataAsync in InitializeAsync; time through FakeTimeProvider where the scenario allows it.
- A justification file follows the AGENTS.md section 9 template; never for a database integration test.

REFERENCE FILES:
- tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/Scheduling/SchedulerCycleScenarios.cs
- tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/SqlServer/Scheduling/SchedulerCycleEFSqlServerTests.cs
```

</details>

### Phase 7: Documentation (PR-7, 4 files)

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: `docs/features/scheduling-backpressure.md` (options, calibrating thresholds, the floor and the probe), the `Encina.Messaging` README section, `docs/INVENTORY.md`.
2. Through `mechanical-fixer`: `changelog.d/153-scheduling-backpressure.added.md`.
3. An ADR only if Dilemma 2 option A is chosen (ADR number assigned when the ADR pull request opens). No coverage figure is typed by hand.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```
CONTEXT:
- Issue #153, plan Phase 7. Documentation follows the encina-docs skill: one Diataxis quadrant per page, no walls of text.

TASK:
Write the feature page, the README section, the inventory rows and the changelog fragment.

KEY RULES:
- Identifiers verified in src/; coverage and mutation figures only through covref and mutref markers.
- English only; no private client application named.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md
- docs/plans/scheduling-backpressure-implementation-plan-153.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Requirement | Key Details |
|----------|-------------|-------------|
| Reactive Manifesto (back-pressure), Meta FOQS | Bounded consumption protects the system | Shrink and back off, recover by itself |
| AWS Builders' Library, load shedding | Overload control must not prevent recovery | The floor of Dilemma 3 option A |
| ADR-062 | Error categories | `scheduling.overloaded` is `Unavailable` (Dilemma 3 option B only) |
| ADR-054 D3, D4 | Names, tenant tag | `Encina.Messaging` meter; no tenant to tag (Design Choice 6) |
| ADR-021 | EventId ranges | `MessagingSchedulingFlowControl` registered first |
| AGENTS.md section 3 | Opt-in, background loops, `TimeProvider` | Phase 3 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|----------------------|
| `SchedulerOrchestrator`, `ScheduledMessageProcessor`, `SchedulingOptions` | `src/Encina.Messaging/Scheduling/` | The cycle prelude and the loop delay change |
| `SchedulingHealthCheck`, `AddEncinaScheduling` | `src/Encina.Messaging/Health/`, `src/Encina.AspNetCore/Health/` | State in the health result |
| `SchedulingActivitySource`, `SchedulingProcessorMetrics` | `src/Encina.Messaging/Diagnostics/` | Extended (with #152) |
| `RegisterScheduling` | `src/Encina.Messaging/MessagingServiceCollectionExtensions.cs` | Registration |
| `SchedulerCycleScenarios` | `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/Scheduling/` | Integration scenario base |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (`MessagingSchedulingFlowControl`, new) | 12760-12779 | #153 uses 12760-12764, plus 12765 only under Dilemma 3 option B (the rest up to 12769 spare); #154 uses 12770-12779. The block 12750-12799 is the first free slot after the claims of plans on main through 12749; 12800-12899 belongs to the schema-registry family |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production, new | 10 | `Scheduling/Backpressure/` (8 files: state, info, detector interface, observation, options, validator, policy, monitor), `SchedulingBackpressureLog.cs`, `SchedulingBackpressureMetrics.cs` |
| Production, edited | 8 | `SchedulingOptions.cs`, `SchedulerOrchestrator.cs`, `ScheduledMessageProcessor.cs`, `MessagingServiceCollectionExtensions.cs`, `SchedulingActivitySource.cs`, `SchedulingHealthCheck.cs`, `HealthCheckBuilderExtensions.cs`, `EventIdRanges.cs` |
| Tests | 29 | New unit, guard, property and contract files, edited unit and guard files, 1 scenario with 3 provider classes, 7 edited store test classes, load test, justification |
| Manifests and PublicAPI | 8 | `Encina.Messaging.json`, `Encina.AspNetCore.json`, three PublicAPI files, over several PRs |
| Documentation and changelog | 4 | Feature page, README, INVENTORY, fragment |
| **Total** | **about 70 touches** | 7 pull requests of 4, 15, 14, 12, 12 (conditional), 14 and 4 files; each at most 15 files and 1500 lines |

### Per-file coverage targets

Every target lands in the pull request that carries the file's tests.

| File | PR | Unit | Guard | Property | Contract | Integration | Justification |
|------|----|-----:|------:|---------:|---------:|------------:|---------------|
| `Diagnostics/EventIdRanges.cs` (core, edited) | 1 | 95 | 0 | 0 | 0 | 0 | Keeps the manifest value; constants read by the allocation tests. |
| `Scheduling/Backpressure/SchedulingBackpressureState.cs`, `ISchedulingBackpressureDetector.cs` | 2 | 0 | 0 | 0 | 0 | 0 | An enum and an interface: no executable code. |
| `Scheduling/Backpressure/SchedulingBackpressureInfo.cs`, `SchedulingCycleObservation.cs`, `SchedulingBackpressureOptions.cs` | 2 | 90 | 0 | 0 | 0 | 0 | `SchedulingBackpressureModelTests.cs` builds them; no argument checks. |
| `Scheduling/SchedulingOptions.cs` (edited) | 2 | 90 | 0 | 0 | 0 | 0 | Auto-properties asserted by unit tests; no checks. |
| `Scheduling/Backpressure/SchedulingBackpressurePolicy.cs` | 2 | 95 | 40 | 90 | 0 | 0 | Unit and property tests run every branch of two pure functions; `SchedulingBackpressureGuardTests.cs` reaches the range checks. |
| `Scheduling/Backpressure/SchedulingBackpressureOptionsValidator.cs` | 2 | 95 | 20 | 0 | 0 | 0 | One unit case per rule; the null check is in `SchedulingBackpressureGuardTests.cs`. |
| `Scheduling/Backpressure/SchedulingBackpressureMonitor.cs` | 3 | 90 | 25 | 0 | 60 | 0 | Unit tests drive every transition with `FakeTimeProvider`; `SchedulingBackpressureMonitorGuardTests.cs` covers the constructor; `SchedulingBackpressureDetectorContractTests.cs` pins the interface contract. |
| `Scheduling/SchedulerOrchestrator.cs` (edited) | 3, 6 | 90 | 30 | 0 | 0 | 65 (PR-6) | Unit 90 and guard 30 are the file's manifest values (`SchedulerOrchestratorGuardTests.cs`); 65 is the package integration floor, which #152 writes into the file entry, and PR-6 carries the EF scenario. |
| `Scheduling/ScheduledMessageProcessor.cs` (edited) | 3 | 85 | 25 | 0 | 0 | 0 | The loop delay is driven with `FakeTimeProvider`; `ScheduledMessageProcessorGuardTests.cs` covers the constructor. |
| `MessagingServiceCollectionExtensions.cs` (edited) | 3 | 95 | 60 | 0 | 0 | 70 | Keeps the manifest values; the registration test covers the new branch and `ServiceCollectionExtensionsGuardTests.cs` the null checks. |
| `Diagnostics/SchedulingBackpressureLog.cs` | 3 | 80 | 0 | 0 | 0 | 0 | Exercised through a fake logger; no argument checks to assert. |
| `Diagnostics/SchedulingBackpressureMetrics.cs` | 4 | 80 | 0 | 0 | 0 | 0 | Exercised through `MeterListener`; no argument checks to assert. |
| `Diagnostics/SchedulingActivitySource.cs` (edited) | 4 | 70 | 20 | 0 | 0 | 0 | Keeps the values the #152 plan writes; the new span helper takes no reference argument. |
| `Health/SchedulingHealthCheck.cs` (edited) | 4 | 90 | 25 | 0 | 0 | 0 | One unit case per state; `HealthChecksGuardTests.cs` covers the constructor. |
| `AspNetCore/Health/HealthCheckBuilderExtensions.cs` (edited) | 4 | 70 | 20 | 0 | 0 | 0 | The same values as the #144 plan; the `AddEncinaScheduling` cases of `AspNetCoreGuardTests.cs` and the unit case cover the change. |
| `Scheduling/SchedulingErrorCodes.cs` (edited, Phase 5 only) | 5 | 90 | 0 | 0 | 0 | 0 | Constants; no executable code to guard. |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Combined prompt for all phases</strong></summary>

```
PROJECT CONTEXT:
Encina is a pre-1.0 .NET 10 / C# 14 library; no backward compatibility, no [Obsolete]. Issue #153 adds opt-in backpressure to the scheduled-message processor in Encina.Messaging. Dilemmas 1 to 5 are recommended, pending the maintainer: build the recommended option (lag of the longest-due fetched message, own prefixed types, floor at Overloaded, starting defaults, backlog-age signal).

IMPLEMENTATION OVERVIEW:
PR-1 register EventIdRanges.MessagingSchedulingFlowControl (12760-12779); PR-2 state, info, detector interface, options, validator and the pure policy; PR-3 monitor, orchestrator prelude, processor delay through TimeProvider, DI; PR-4 metrics, span, health check; PR-5 Overloaded rejection only if option B of Dilemma 3; PR-6 integration, load and benchmark justification; PR-7 documentation.

KEY PATTERNS:
- Optional last constructor parameters (orchestrator, health check) so no caller changes.
- A Left from the detector fails the cycle, logged by error code, never treated as Normal; loops never let an exception escape.
- Pure functions for the batch size and the backoff; the monitor is a singleton, the orchestrator is scoped.
- ADR-054 names, no _total; ADR-062 category Unavailable for scheduling.overloaded.
- PublicAPI, manifests and changelog through mechanical-fixer; documentation through docs-writer.

REFERENCE FILES:
- docs/plans/scheduling-backpressure-implementation-plan-153.md
- src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs
- src/Encina.Messaging/Scheduling/ScheduledMessageProcessor.cs
- src/Encina.Messaging/Health/SchedulingHealthCheck.cs
- src/Encina.Messaging/MessagingServiceCollectionExtensions.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | A cached count would hide the pressure it measures. |
| 2 | OpenTelemetry | ✅ | Phase 4: gauge, transition counter, batch-size histogram and an evaluate span on the `Encina.Messaging` meter and source; extends #152 (the issue's deferral to #713-#720 named unrelated issues). |
| 3 | Structured Logging | ✅ | Phase 3: ids 12760-12764 in the range registered by Phase 1; state, sizes and error codes only. |
| 4 | Health Checks | ✅ | Phase 4: `SchedulingHealthCheck` reports the state as degraded (unhealthy under Dilemma 3 option B). |
| 5 | Validation | ❌ | No user input; the options are validated at registration by `SchedulingBackpressureOptionsValidator`. |
| 6 | Resilience | ✅ | Backpressure is the resilience pattern; the processor stays in `Encina.Messaging` with no Polly dependency; admission control is #138 and #139. |
| 7 | Distributed Locks | ❌ | Each instance decides from the shared backlog it reads; multi-instance claiming is #716. |
| 8 | Transactions | ❌ | The detector reads only; the orchestrator never calls `SaveChangesAsync` for this feature beyond its existing batch save. |
| 9 | Idempotency | ❌ | A smaller batch does not change delivery; re-execution safety is #735. |
| 10 | Multi-Tenancy | ⏭️ | The row has no tenant until #739; tenant-scoped limits are #740. No tenant to tag (Design Choice 6). |
| 11 | Module Isolation | ❌ | Module-independent behavior. |
| 12 | Audit Trail | ❌ | Infrastructure concern with no business action. |

---

## Prerequisites & Dependencies

| Item | Needed by | State |
|------|-----------|-------|
| Registry block 12750-12799 | PR-1 | Free on `origin/main`; #154 shares the range |
| #152 (`Encina.Messaging` meter registration in PR T3, span helpers) | PR-4 | Plan on main; PR-4 waits for T3 |
| #159 `GetStatisticsAsync` | Dilemma 1 option A only | Plan on main |
| #147 and #301 (priority order) | Dilemma 1 option B caveat | Plans on main; one of the two is implemented |
| #4380 (`Encina.Resilience`) | None | Not needed: the processor stays in `Encina.Messaging` |

### Merge order for shared files

The plans of #152, #144, #153 and #154 touch common files. Merge order: #152 (its pull requests that do not wait for #739), then #144, then #153, then #154. A later pull request merges `main` first and keeps both sides' entries; #152 T4 (after #739) rebases on whatever has landed.

| Shared file | Order |
|-------------|-------|
| `EventIdRanges.cs`, the EventId registry page, `EncinaEventIdAllocationTests.cs`, core `PublicAPI.Unshipped.txt` | #144 PR-1, then #153 PR-1 |
| `HealthCheckBuilderExtensions.cs`, `Encina.AspNetCore.json` | #144 PR-5, then #153 PR-4 |
| `SchedulerOrchestrator.cs`, `SchedulingOptions.cs`, `MessagingServiceCollectionExtensions.cs`, `SchedulingActivitySource.cs`, the orchestrator tests | #152, then #153, then #154 |
| `ScheduledMessageProcessor.cs` | #152 T2, then #153 PR-3 |
| `Encina.Messaging.json`, `Encina.Messaging` `PublicAPI.Unshipped.txt` | #152, #144, #153, #154 |

---

## Next Steps

1. The maintainer answers Dilemmas 1 to 5 when work on #153 starts; the answers go in `## Maintainer Decisions` and the Chosen Option lines lose "recommended, pending the maintainer".
2. Brief PR-1 and PR-2 together as one lane (no open dependency), then PR-3 and PR-4; PR-5 only after Dilemma 3 is answered with option B.
3. Follow the merge order above: #153 lands before #154, registers the range and adds its optional constructor parameter first.
