# Implementation Plan: queue-depth backpressure controller and producer admission

> **Issue**: [#131](https://github.com/dlrivada/Encina/issues/131)
> **Type**: Feature
> **Verified against**: origin/main `61e36e9c7` (2026-12-03)
> **Complexity**: High (6 phases, 12 pull requests)
> **Estimated Scope**: ~1,600 lines of production code + ~2,800 lines of tests

---

## Summary

The issue asks for backpressure and flow control so that fast producers do not overwhelm slow consumers. Most of its original surface now belongs to other plans, so **this plan covers only the uncovered part: a controller that turns queue depth into a pressure level, and admission control for producers**. State of `origin/main` (read and grepped): `IBackpressureController`, `IBackpressureStrategy`, `IProducerRateLimiter` and `IAdaptiveConcurrencyController` do not exist; `Encina.Resilience` does not exist (`src/` has `Encina.Polly` and `Encina.Extensions.Resilience`).

### What other plans own (not planned here)

| Part of the issue | Owner |
|-------------------|-------|
| Bounded in-process channel, `BackpressureStrategy` for buffers, drop-oldest and drop-newest | #144 (plan on `main`) |
| Backlog of scheduled messages: batch size and backoff | #153 (plan on `main`) |
| Per-type rate limit of scheduled messages | #154 (plan on `main`) |
| Adaptive concurrency, `IAdaptiveConcurrencyLimiter`, `ConcurrencyMetrics` | #139 (plan on `main`) |
| Load shedding by process utilization | #138 (plan on `main`) |
| Tenant-scoped rate limits | #740 (plan on `main`), over the partitioned core of #2414 |
| `[RateLimit]` attribute, the partitioned limiter core, the resilience package | #2414, #4380 and ADR-055 (R1 to R3) |
| Distributed limiter state | #704, #4542 |
| Consumer-side pause and breaker | #4392 |
| Broker queue readers (`IQueueHealthReader`, `QueueHealthTarget`, `QueueHealthData`) and queue health check | #263 (plan on `main`) |
| Queue depth, lag, consumer and dead-letter gauges | #264 (plan on `main`) |

**This plan delivers**: in `Encina.Messaging`, `IBackpressureController` with levels, thresholds and hysteresis per target, a signal abstraction (queue depth read through the #263 readers and the InMemory pending count), `IProducerRateLimiter` for producer admission with four strategies, a health check, instruments and log messages.

**Provider category**: Transports (AGENTS.md section 5). RabbitMQ, Kafka (consumer lag), NATS, Azure Service Bus and Amazon SQS read depth through the #263 readers; InMemory reads its pending count. Redis.PubSub and MQTT keep no queue the publisher can read, gRPC and GraphQL are request bridges with no queue (the statement #263 makes), so no depth signal exists for them; an application may still register its own signal. The six planned transports provide their reader with their own delivery (#263).

**Error contract (ADR-062)**: constant messages; no `FailedPrecondition`.

| Code | `ErrorCategory` | Rule | Meaning |
|------|-----------------|------|---------|
| `encina.backpressure.rejected` | `Unavailable` (Design Choice 13) | the #3424 rows | The producer was refused |
| `encina.backpressure.wait_timeout` | `Timeout` | R7 analog | `Block` did not recover in time |
| `encina.backpressure.target_unknown` | `Internal` | R1 (a configuration entry) | No target of that name |
| `encina.backpressure.signal_failed` | `Internal` | R4 | The depth could not be read |

**Estimated size**: 12 pull requests (1, 1b, 2 to 11) of at most 15 files and 1,500 lines.

---

## Design Choices

<details>
<summary><strong>1. Scope of this issue (Dilemma D1 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Keep this issue as the queue-depth controller plus producer admission, after removing what the plans above cover** | One view of pressure across producers; no overlapping surface | Needs the #263 readers |
| **B) Close it as covered, moving the remainder elsewhere** | No new surface | No cross-component controller; the remainder has no owner |
| **C) Keep the full original scope** | One feature | Re-implements #144, #153, #139 and #740 |

### Chosen Option: **A — controller and admission only** (recommended, pending the maintainer)

### Rationale

A wins when an application needs one signal for its producers; B wins if the maintainer judges queue gauges and health checks enough; C wins only if the sibling plans are reshaped to consume this controller. Under B nothing below is built.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Shared backpressure vocabulary (Dilemma D2 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One set of types in core, owned by the first issue implemented** | One dashboard | Forces channel fill, controller level and backlog age into shared enums |
| **B) Each feature keeps its own types (`ProducerBackpressureStrategy`, `BackpressureLevel` here; the types of #144 and #153 there)** | Each fits its domain | Near-synonyms to document |

### Chosen Option: **B — own types** (recommended, pending the maintainer)

### Rationale

The same question is pending in the #144 and #153 plans, which both recommend own types; the three must be answered together.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Adaptive concurrency (Dilemma D3 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) It belongs to #139, whose plan on `main` defines the limiter and metrics** | One implementation, as the #2691 spike report proposes | The "Adaptive concurrency control" acceptance criterion is met by #139, not here |
| **B) A separate `IAdaptiveConcurrencyController` here** | Meets the criterion inside this issue | Two adaptive algorithms |

### Chosen Option: **A — #139 owns it** (recommended, pending the maintainer)

### Rationale

A wins unless producer concurrency must follow different signals; then B. Under B a seventh phase with the controller, its options and tests is planned before the work starts. The #139 plan on `main` names #131 as a consumer of `IAdaptiveConcurrencyLimiter`; under option A this plan consumes nothing of it, so #139 must not be read as having this consumer.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Package home (Dilemma D4 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.Messaging/Backpressure/`** | Next to the queues, health checks and readers; the placement the #2691 spike report proposes | Not usable without messaging |
| **B) Core `Encina`** | Usable anywhere | Core gains a queue notion it does not otherwise have |
| **C) `Encina.Resilience`** | Next to the limiter and shedding | Waits for #4380 |

### Chosen Option: **A — `Encina.Messaging`** (recommended, pending the maintainer)

### Rationale

A wins while the signals are queue depths; B wins for non-messaging producers; C wins if the maintainer groups all overload tools there.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Producer surface (Dilemma D5 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IProducerRateLimiter` with `AdmitAsync(target, ct)` returning `Either<EncinaError, ProducerAdmission>` and `GetStatistics()`; admission follows the controller level, and rate limits stay with the core of #2414** | Meets the acceptance criterion; operations that can fail return `Either`; no new limiter engine | The members differ from the issue's `RateLimitLease` signatures; the name says rate while the decision is depth based |
| **B) The issue's signatures (`AcquireAsync`, `TryAcquireAsync` returning `RateLimitLease`, `RateLimiterStatistics`)** | BCL types | Errors become exceptions or silent leases; a lease implementation to maintain |
| **C) No new interface; producers use the core of #2414** | Less surface | Fails the criterion; the core is not built |

### Chosen Option: **A — interface with `Either`** (recommended, pending the maintainer)

### Rationale

A wins for the project's error model; B wins if BCL interoperability matters more; C only if the criterion is dropped. No limiter engine is written here (issue alternative 4).

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Where the depth comes from</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A loop of this feature calls the #263 `IQueueHealthReader` per target** | No dependency on the metrics feature | Broker calls repeat if the #264 collector also runs |
| **B) Read the snapshot of the #264 collector** | One broker call per interval | Metrics must be on; the snapshot is internal to #264 |
| **C) Own broker calls** | Independent | A third copy of five readers |

### Chosen Option: **A — own loop over the readers** (recommended, pending the maintainer)

### Rationale

A wins when backpressure is on and metrics are not; B wins where the broker API is billed (SQS) and both run, at the price of changing the #264 plan. Kafka's figure is consumer lag, the others depth.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Signal abstraction</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Only `IQueueHealthReader`; InMemory implements a reader** | One abstraction | InMemory would implement a health-oriented contract it does not use |
| **B) `IBackpressureSignal` (`ValueTask<Either<EncinaError, long>> ReadAsync`), with a reader-based implementation, an InMemory one and any application one** | Small; covers InMemory and custom sources | One more interface |

### Chosen Option: **B — `IBackpressureSignal`** (recommended, pending the maintainer)

### Rationale

B wins when applications add their own sources (a database backlog); A wins if every source is a broker queue.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Strategies at admission (acceptance: Drop, Block, Throttle, Adaptive)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Reject` (drop the incoming message), `Block` (wait for recovery, bounded), `Throttle` (fixed delay from `SuggestedDelay`), `Adaptive` (delay grows with the level, reject at `Critical`); no drop-oldest** | Four behaviors for the four criteria; the controller owns no buffer | `DropOldest` stays with the buffers of #144 |
| **B) Reuse the enum of #144** | One enum | `DropOldest` and `DropNewest` mean nothing without a buffer; depends on Design Choice 2 |
| **C) Reject only** | Simplest | Fails the criterion |

### Chosen Option: **A — four producer strategies** (recommended, pending the maintainer)

### Rationale

A wins for producers; B wins if one shared enum is chosen in Design Choice 2.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Extensibility of strategies</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An enum with built-in behaviors** | Small surface, tested set | No custom strategy |
| **B) `IBackpressureStrategy.HandleAsync(context, ct)` (the issue's sketch)** | Custom behaviors | Public extension surface before a second user exists |

### Chosen Option: **A — enum** (recommended, pending the maintainer)

### Rationale

A wins until a custom strategy is asked for; B wins for applications that need their own delay curve.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. Levels, thresholds and defaults</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The issue's values: recovery 5,000, throttle 8,000, reject 9,500, maximum 10,000. Depth at or above the maximum is `Critical`, at or above reject `High`, at or above throttle `Medium`, at or above recovery `Low`, else `None`; once `Medium` or higher, the level stays at least `Medium` until the depth falls below recovery** | One configuration; no flapping | Absolute numbers fit no queue by default |
| **B) No default thresholds: every target must set them** | No wrong numbers | Startup fails for the simplest setup |

### Chosen Option: **A — issue values with hysteresis** (recommended, pending the maintainer)

### Rationale

A wins for a quick start; B wins where silent defaults are dangerous. Validation requires `0 < recovery <= throttle <= reject <= maximum`; per-target overrides exist.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. The depth cannot be read</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Admit (fail open), log, count and report the health check degraded** | A broken management API never stops production | Pressure is invisible meanwhile |
| **B) Reject** | Protects the queue | A monitoring outage stops publishing |
| **C) Keep the last level until `MaxStaleness` (60 s), then admit** | Rides short faults | One more setting |

### Chosen Option: **C — last level, then admit** (recommended, pending the maintainer)

### Rationale

C wins for brief faults; A for pure availability; B where overflow is worse than an outage. Backpressure is a capacity tool, not a compliance or security gate. A target with no reading yet admits.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. Block bound and cancellation</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Block` waits at most `MaxBlockDuration` (30 s) then returns `wait_timeout`; a cancelled token propagates `OperationCanceledException`** | Producers never hang | A long overload fails calls |
| **B) Unbounded wait** | Nothing is refused | A producer can hang forever |

### Chosen Option: **A — bounded, cancellation propagates** (recommended, pending the maintainer)

### Rationale

A wins for services; B only for batch jobs that can wait. Waits use `TimeProvider`; cancellation follows ADR-052.

**Class:** Dilemma

</details>

<details>
<summary><strong>13. The rejection error</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Unavailable` (503), with `RetryAfter` only when a delay is known** | The system is out of capacity; same choice as #138 | A caller may read it as an outage |
| **B) `RateLimited` (429)** | A client backs off | The caller did not exceed a quota |

### Chosen Option: **A — `Unavailable`** (recommended, pending the maintainer)

### Rationale

A wins for capacity; B for per-caller quotas. The rows of #3424 stay owned there.

**Class:** Dilemma

</details>

<details>
<summary><strong>14. Where admission applies</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Explicit: the producer calls `AdmitAsync` before publishing** | No hidden behavior; works today | Every producer must call it |
| **B) A decorator on the Outbox transport publisher of #2385** | Automatic for integration events | Waits for #2385; a refused row goes to retry |
| **C) A pipeline behavior with `[ProducerAdmission("target")]` on commands** | Attribute support without call sites | A behavior on the dispatch path |

### Chosen Option: **A — explicit call** (recommended, pending the maintainer)

### Rationale

A wins for a first delivery; B wins when integration events are the main producer; C wins if the criterion "with attribute support" must be met by this feature. Under A the attribute support of the criterion is the `[RateLimit]` of the core (#4380), not an attribute here.

**Class:** Dilemma

</details>

<details>
<summary><strong>15. Shape of <code>IBackpressureController</code> and manual pressure</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The issue's members, per target and with `Either`: `CanAcceptAsync(target, ct)`, `EvaluateAsync(target, ct)` returning `BackpressureDecision`, `SignalPressureAsync(target, level, ct)`, `MonitorAsync(ct)` (level transitions). A manual signal raises the level to at least the signaled one until `None` is signaled; each subscriber has a bounded buffer that drops its oldest events** | Meets the criterion; a slow subscriber never blocks | More members |
| **B) `EvaluateAsync` and an event only; no manual signal** | Smaller | Drops two members of the issue |

### Chosen Option: **A — issue members** (recommended, pending the maintainer)

### Rationale

A wins when an application knows about pressure the broker does not; B wins for minimal surface.

**Class:** Dilemma

</details>

<details>
<summary><strong>16. Queue depth metric</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The depth gauge is `encina.transport.queue.depth` of #264; this feature adds level, admissions and wait time** | One instrument per figure | The acceptance criterion "metrics for queue depth" is met only when #264 is built |
| **B) This feature also emits its own depth gauge** | Met on its own | Two gauges for one figure |

### Chosen Option: **A — reuse #264** (recommended, pending the maintainer)

### Rationale

A wins if #264 ships first; B wins if backpressure ships first and depth must be visible. "Throttle times" and "dropped messages" are the wait-duration histogram and the rejected-admissions counter here.

**Class:** Dilemma

</details>

<details>
<summary><strong>17. Health mapping</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `None` and `Low` healthy; `Medium` and `High` degraded; `Critical` unhealthy; a stale signal degraded** | Matches the thresholds | A busy but fine system reports degraded |
| **B) Never unhealthy, only degraded** | No restarts from load | A stuck consumer is never unhealthy |
| **C) No health check of its own: rely on the #263 `QueueHealthCheck`** | One check per queue, one set of thresholds | The "health checks for backpressure state" criterion would report queue depth, not the backpressure level or a stale signal |

### Chosen Option: **A — three states** (recommended, pending the maintainer)

### Rationale

A wins when probes drive alerts on the admission state; B wins where a probe restart under load would make it worse; C wins where the #263 check is already on. Under A or B the two checks can disagree on the same queue, because the #263 check maps depth with its own defaults (warning 1000, critical 10000) and this feature with the thresholds of Design Choice 10 (5000 to 10000); the guide says so and tells operators to set them together.

**Class:** Dilemma

</details>

<details>
<summary><strong>18. Rate limiting and per-tenant limits</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No limiter and no per-tenant limit here: they come from the partitioned core and #740** | One limiter; tenant rules enforced once | The per-tenant criterion is met by #740 |
| **B) Per-tenant limits written here** | In one place for producers | A second engine, against the settled core |

### Chosen Option: **A — the core and #740**

### Rationale

The issue records both as settled.

**Class:** Settled
**Settled by:** #131 Alternatives Considered items 4 and 5; #2414 decisions D1 and D3; ADR-055 R1

</details>

<details>
<summary><strong>19. Opt-in and time source</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Nothing registered unless enabled; time from `TimeProvider`** | Project rules | None |
| **B) On by default with the system clock** | None | Forbidden |

### Chosen Option: **A — opt-in, `TimeProvider`**

### Rationale

Settled in the issue's alternative 6.

**Class:** Settled
**Settled by:** AGENTS.md sections 1 and 3; #131 Alternatives Considered item 6

</details>

<details>
<summary><strong>20. Tenant tag on this feature's telemetry</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Admission instruments carry the ambient tenant when multi-tenancy is on; the level gauge, produced by a background loop with no tenant, carries none** | Meets ADR-054 D4 where a tenant exists | The level is per queue, not per tenant |
| **B) No tenant tag anywhere** | Low cardinality | Contradicts ADR-054 D4 |

### Chosen Option: **A — tag where a tenant exists**

### Rationale

Only A follows the tenant-tag rule and the #153 precedent of no tenant where there is none.

**Class:** Settled
**Settled by:** ADR-054 D4

</details>

---

## Implementation Phases

### Phase 1: Core Models, Policy and Errors (pull request 1)

> **Goal**: Levels and decisions are pure, tested functions.

<details>
<summary>Tasks</summary>

1. `src/Encina.Messaging/Backpressure/BackpressureLevel.cs` (`None`, `Low`, `Medium`, `High`, `Critical`), `ProducerBackpressureStrategy.cs` (`Reject`, `Block`, `Throttle`, `Adaptive`), `BackpressureDecision.cs` (`CanAccept`, `CurrentLevel`, `SuggestedDelay`, `Reason`), `BackpressureEvent.cs` (target, previous and new level, depth, `OccurredAtUtc`), `BackpressureOptions.cs` (`Enabled`, `EvaluationInterval` 5 s, `MaxStaleness` 60 s, `MaxBlockDuration` 30 s, defaults of Design Choice 10, per-target overrides, `Targets`), `BackpressureErrors.cs`, `BackpressureLevelPolicy.cs` (internal pure: level from depth and previous level; delay per strategy), `PublicAPI.Unshipped.txt` and manifest.
2. Tests: `BackpressureLevelPolicyTests`, `BackpressureGuardTests`, `BackpressureLevelProperties` (for any depth sequence, no admission is accepted at or above the reject threshold with a fresh reading, and a level of `Medium` or higher is not left before recovery).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT:
- Issue #131, plan docs/plans/backpressure-producer-admission-implementation-plan-131.md; follow Maintainer Decisions if present. Do not build what the sibling plans own.

TASK:
Add the types, options, validation, error codes and the level policy with unit, guard and property tests.

KEY RULES:
- Categories per the table; no FailedPrecondition; UTC properties end in AtUtc.
- No type called BackpressureStrategy (it is the channel type of #144).
- XML docs and PublicAPI lines here.

REFERENCE FILES:
- docs/plans/backpressure-channel-implementation-plan-144.md
- docs/architecture/adr/062-error-category-contract.md
```

</details>

---

### Phase 2: Controller, Monitoring Loop and Health Check (pull request 2)

> **Goal**: A configured target has a level that a health check reports.

<details>
<summary>Tasks</summary>

1. `Backpressure/IBackpressureController.cs` (Design Choice 15), `IBackpressureSignal.cs`, `BackpressureController.cs` (internal singleton: per-target state, manual signals, subscriber buffers), `BackpressureMonitorService.cs` (`BackgroundService`, `PeriodicTimer` on `TimeProvider`, catch per target and per iteration, only cancellation ends it; scoped signals through `IServiceScopeFactory`), `BackpressureHealthCheck.cs` (an `EncinaHealthCheck`), `BackpressureServiceCollectionExtensions.cs` (`AddEncinaBackpressure`, `TryAdd*`, `ValidateOnStart`).
2. PublicAPI and manifest edits; unit tests (controller, loop with `FakeTimeProvider`, stale signal, health states), `BackpressureControllerContractTests` in `Encina.ContractTests`, guard test, DI test with `ValidateOnBuild` and `ValidateScopes`.
3. **Pull request 1b (logging)**, before pull request 2, the first code that logs: `Backpressure/BackpressureLog.cs` (`[LoggerMessage]`), range `MessagingBackpressure` **13450-13499**, ids packed: 13450 level changed, 13451 admission refused, 13452 admission delayed, 13453 wait timed out, 13454 signal read failed, 13455 signal stale, 13456 manual signal set, 13457 subscriber dropped events, 13458 evaluation cycle failed; `EventIdRanges.cs`, allocation test map, registry doc, `Encina` PublicAPI, manifests, unit test with a fake logger. Per #4790 (decided), the 12200-12999 tail is filled first; it has no free slot. This slot of the 13000-13999 block was assigned by the orchestrator among concurrent plans; it is not necessarily the lowest free one, and it is re-checked against the registry and the open plan branches before registration.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT:
- Issue #131, pull request 2; pull requests 1 and 1b are merged.

TASK:
Write the controller, the monitoring loop, the health check and the registration.

KEY RULES:
- A signal failure never escapes the loop and is logged by code; it never counts as depth zero.
- No scoped service in a singleton; MonitorAsync buffers are bounded and drop the oldest event.
- Cancellation propagates.

REFERENCE FILES:
- src/Encina.Messaging/Purge/MessagePurgeService.cs
- src/Encina.Messaging/Health/EncinaHealthCheck.cs
```

</details>

---

### Phase 3: Producer Admission (pull requests 3 and 4)

> **Goal**: A producer can be admitted, delayed, blocked or refused.

<details>
<summary>Tasks</summary>

1. **Pull request 3**: `IProducerRateLimiter.cs`, `ProducerAdmission.cs` (level, waited time), `ProducerRateLimiterStatistics.cs`, `ProducerRateLimiter.cs` (internal; the four strategies; waits with `TimeProvider`), registration edit, PublicAPI, manifest, unit and guard tests, `tests/Encina.LoadTests/Messaging/BackpressureProducerLoadTests.cs` (fast producers, slow consumer; concurrent by nature), `tests/Encina.BenchmarkTests/Encina.Benchmarks/Messaging/BackpressureAdmissionBenchmarks.cs` (admission hot path, in the `Encina.Benchmarks` project, which already references `Encina.Messaging`; run through `BenchmarkSwitcher`, results under `artifacts/performance/`).
2. **Pull request 4**: `src/Encina.InMemory/InMemoryBackpressureSignal.cs` over `IInMemoryMessageBus.PendingCount`, `AddEncinaInMemoryBackpressureSignal()`, the `Encina.Messaging` reference in `Encina.InMemory.csproj`, the abstract suite `tests/Encina.TestInfrastructure/Messaging/BackpressureSignalContract.cs` with its InMemory run in `Encina.ContractTests`, PublicAPI, manifest, unit, guard and DI tests, the `Encina.InMemory` project reference in `Encina.GuardTests` and `Encina.ContractTests`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT:
- Issue #131, pull requests 3 and 4; the controller is merged.

TASK:
Add the producer limiter with its four strategies and the InMemory signal.

KEY RULES:
- The limiter holds no rate limiter engine; it reads the controller.
- Block is bounded by MaxBlockDuration; cancellation propagates, it is not wait_timeout.
- Never log or tag EncinaError.Message.

REFERENCE FILES:
- src/Encina.InMemory/IInMemoryMessageBus.cs
- tests/Encina.LoadTests/
```

</details>

---

### Phase 4: Observability (pull request 5)

> **Goal**: Level, admissions and waits are measured and logged.

<details>
<summary>Tasks</summary>

1. `Backpressure/BackpressureDiagnostics.cs` (`Meter` `Encina.Messaging.Backpressure`: observable gauge `encina.messaging.backpressure.level`, counter `encina.messaging.backpressure.admissions` by strategy and outcome, histogram `encina.messaging.backpressure.wait.duration` in seconds; tags of Design Choice 20; target logical name only).
2. The call sites, manifest and PublicAPI lines and a unit test with a meter listener. The log messages and the range are already there (pull request 1b).

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
- Issue #131, pull request 5.

TASK:
Add the instruments and their call sites.

KEY RULES:
- The log class and range MessagingBackpressure = (13450, 13499) exist since pull request 1b; add no new range.
- Instrument names lowercase and dot separated, seconds (ADR-054); logical target names only, never broker destinations.

REFERENCE FILES:
- docs/engineering/eventid-block-registry.md
- docs/plans/transport-queue-metrics-implementation-plan-264.md
```

</details>

---

### Phase 5: Transport Signals (pull requests 6 to 10)

> **Goal**: Five brokers feed the controller through the #263 readers.

<details>
<summary>Tasks</summary>

1. **Pull request 6**: `Encina.Messaging/Backpressure/QueueReaderBackpressureSignal.cs` (adapts `IQueueHealthReader`: `MessageCount`, or `ConsumerLag` for Kafka; a `null` figure is a failed read, never zero) with its tests, and the RabbitMQ registration (`BackpressureTargets` option, `AddEncinaRabbitMQBackpressureSignal`) with an integration test against a container.
2. **Pull requests 7 to 10**: the same registration and integration test for NATS, Amazon SQS (LocalStack), Kafka (lag) and Azure Service Bus. The Azure Service Bus emulator has no management API (the finding of the #264 plan), so its integration test is replaced by a `.md` justification in that pull request.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
- Issue #131, pull requests 6 to 10; the #263 reader for the transport is merged.

TASK:
Wire the transport's reader to a backpressure signal and test it with a real broker.

KEY RULES:
- Add no broker call; use the reader. A null figure is a failure.
- Logical names only in results, tags and logs.

REFERENCE FILES:
- docs/plans/transport-queue-health-checks-implementation-plan-263.md
- tests/Encina.IntegrationTests/MessageBrokers/<Transport>/
```

</details>

---

### Phase 6: Testing and Documentation (carried by every pull request; pull request 11)

> **Goal**: Targets reached where the code lands; a developer can enable admission.

<details>
<summary>Tasks</summary>

Per-file targets (new files; rows land with their tests; no existing target is lowered):

| File (PR) | Unit | Guard | Contract | Property | Integration | Justification |
|-----------|-----:|------:|---------:|---------:|------------:|---------------|
| Level, strategy, decision, event, errors (1) | 90 | 0 | 0 | 0 | 0 | Enums, records and constants without checked parameters |
| `BackpressureOptions.cs`, `BackpressureLevelPolicy.cs` (1) | 95 | 25 | 0 | 80 | 0 | Guard `BackpressureGuardTests`; property tests of the policy |
| `BackpressureController.cs` (2) | 90 | 25 | 80 | 0 | 0 | Guard `BackpressureControllerGuardTests`; contract suite |
| `BackpressureMonitorService.cs`, `BackpressureHealthCheck.cs`, registration (2) | 90 | 25 | 0 | 0 | 0 | Guard `BackpressureRegistrationGuardTests` |
| `ProducerAdmission.cs`, `ProducerRateLimiterStatistics.cs` (3) | 90 | 0 | 0 | 0 | 0 | Records without checked parameters, read by the limiter tests |
| `ProducerRateLimiter.cs` (3) | 95 | 25 | 0 | 0 | 0 | Guard `ProducerRateLimiterGuardTests` |
| `BackpressureLog.cs` (1b) | 85 | 0 | 0 | 0 | 0 | Generated methods asserted with a fake logger |
| `EventIdRanges.cs` (1b, edit) | 95 | 0 | 0 | 0 | 0 | Manifest target unchanged; one new field |
| `InMemoryBackpressureSignal.cs` (4) | 90 | 25 | 80 | 0 | 0 | Guard `InMemoryBackpressureGuardTests`; signal suite |
| Diagnostics (5) | 85 | 0 | 0 | 0 | 0 | Asserted with a listener |
| `QueueReaderBackpressureSignal.cs` (6) | 90 | 25 | 0 | 0 | 70 | Guard `QueueReaderBackpressureGuardTests`; RabbitMQ run |
| `Encina.InMemory` `ServiceCollectionExtensions.cs` (4, edit) | 85 | 30 | 0 | 0 | 0 | No per-file target today; set with the DI test and `InMemoryBackpressureGuardTests` |
| RabbitMQ `ServiceCollectionExtensions.cs` (6, edit) | 95 | 45 | 0 | 0 | 0 | Manifest targets unchanged; guard `RabbitMQBackpressureGuardTests` |
| NATS `ServiceCollectionExtensions.cs` (7, edit) | 85 | 55 | 0 | 0 | 0 | Manifest targets unchanged; guard `NATSBackpressureGuardTests` |
| Amazon SQS `ServiceCollectionExtensions.cs` (8, edit) | 85 | 30 | 0 | 0 | 55 | Integration target unchanged; unit and guard added (`AmazonSQSBackpressureGuardTests`) |
| Kafka `ServiceCollectionExtensions.cs` (9, edit) | 95 | 38 | 0 | 0 | 0 | Manifest targets unchanged; guard `KafkaBackpressureGuardTests` |
| Azure Service Bus `ServiceCollectionExtensions.cs` (10, edit) | 95 | 95 | 0 | 0 | 90 | Manifest targets unchanged; guard `AzureServiceBusBackpressureGuardTests` |
| `EncinaRabbitMQOptions.cs`, `EncinaNATSOptions.cs`, `EncinaAmazonSQSOptions.cs`, `EncinaKafkaOptions.cs` (6 to 9, edit) | 80 | 0 | 0 | 0 | 0 | No per-file target today; a settable property, no checked parameter |
| `EncinaAzureServiceBusOptions.cs` (10, edit) | 80 | 0 | 0 | 0 | 85 | Integration target unchanged; the property is unit tested |

Integration: real brokers for 6 to 9; `.md` justification for Azure Service Bus (10); no database feature, so no database test. Load: pull request 3. Benchmark: pull request 3. Run `crap-gate` and `coverage-report.cs --check-justifications`.

**Pull request 11 (documentation)**: guide `docs/features/backpressure.md` (what this controller does and which other features cover buffers, scheduling, concurrency, shedding and rate limits), XML `<example>`s, `Encina.Messaging` README section, `docs/INVENTORY.md`, ADR (number assigned when the ADR pull request opens), `changelog.d/131-backpressure-controller.added.md`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT:
- Issue #131; tests land with their code; pull request 11 is documentation.

TASK:
Reach the targets of the table in each pull request, then write the guide through docs-writer.

KEY RULES:
- Tests execute real code; FakeTimeProvider, no Thread.Sleep; every non-zero guard target names its guard test.
- No hand-typed coverage figures.

REFERENCE FILES:
- .github/coverage-manifest/Encina.Messaging.json
- .claude/skills/encina-docs/SKILL.md
```

</details>

---

### Proposed split into pull requests (limit 15 files and 1,500 lines each)

| PR | Content | Files | Approx. lines |
|----|---------|------:|--------------:|
| 1 | 7 source files, PublicAPI, manifest, unit, guard and property tests | 12 | 900 |
| 1b | `BackpressureLog.cs`, `EventIdRanges.cs`, allocation test, registry doc, `Encina` PublicAPI, 2 manifests, unit test | 8 | 300 |
| 2 | Controller interface and class, signal interface, loop, health check, registration, PublicAPI, manifest, unit, contract, guard, DI test | 13 | 1,400 |
| 3 | Limiter interface and class, admission and statistics records, registration, PublicAPI, manifest, unit, guard, load and benchmark tests | 11 | 1,200 |
| 4 | InMemory signal, registration, csproj, PublicAPI, manifest, contract suite and run, unit, guard, DI test, 2 test project references | 12 | 700 |
| 5 | Diagnostics, call sites (2), PublicAPI, manifest, unit test | 6 | 400 |
| 6 | Reader signal, RabbitMQ options and registration, PublicAPI (2), manifests (2), unit, guard, integration test, README | 11 | 900 |
| 7 to 9 | One transport each: options, registration, PublicAPI, manifest, unit, guard, integration test, README | 8 | 500 |
| 10 | Azure Service Bus: options, registration, PublicAPI, manifest, unit, guard, `.md` justification, README | 8 | 400 |
| 11 | Guide, ADR, ADR index, README, inventory, changelog fragment | 6 | 450 |

Order: 1, 1b, 2, 3, 4, 5; then 6 to 10 after the matching #263 reader pull request; 11 last. Each builds alone: nothing in `main` implements a changed interface. Shared files and merge order: `Encina.Messaging` PublicAPI and manifest (1, 1b, 2, 3, 5, 6), `EventIdRanges.cs`, the registry and the allocation test (1b) are also edited by #127 (13750-13799), #248 (13150-13199), #1164 (13100-13149) and other plans, and the transport options and registrations by #263, #264, #127 and #4392: the later pull request rebases. A pull request over the limits when briefed is split again.

---

## Research

### Relevant Standards & Specifications

| Reference | What it defines | Use here |
|-----------|-----------------|----------|
| ADR-055 (R1 to R3) | One limiter core and package | Design Choices 5 and 18 |
| #2414 decisions D1 and D3 | Core and tenant partitions | Design Choice 18 |
| ADR-054 D3 and D4 | Instrument names, tenant tag | Phase 4 |
| ADR-062, ADR-052 | Error categories, cancellation | Design Choices 12 and 13 |
| `System.Threading.Channels` and rate limiting | Drop and block semantics | Naming of strategies |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `EncinaHealthCheck` | `src/Encina.Messaging/Health/EncinaHealthCheck.cs` | Health check base |
| `MessagePurgeService` | `src/Encina.Messaging/Purge/MessagePurgeService.cs` | Loop precedent |
| `IInMemoryMessageBus.PendingCount` | `src/Encina.InMemory/IInMemoryMessageBus.cs` | InMemory signal |
| `IQueueHealthReader` | #263 plan | Broker depth |
| Queue gauges | #264 plan | Depth metric |
| `MultiTenancyMarker` | `src/Encina/Abstractions/MultiTenancyMarker.cs` | Tenancy detection |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` (`MessagingBackpressure`, new) | 13450-13499, ids 13450-13458 | Core and messaging block 13000-13999 (ADR-021). Per #4790 (decided), the 12200-12999 tail is filled first; it has no free slot. This slot was assigned by the orchestrator among concurrent plans; it is not necessarily the lowest free one. No claim of 13450-13499 was found on `main` or the open plan heads on 2026-12-04; re-checked before registration. |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production (new) | 20 | `Encina.Messaging` 16, InMemory 1, transports 3 |
| Production (edited) | 20 | Registrations, options, csproj, `EventIdRanges.cs` |
| PublicAPI, manifests, project references | 25 | Per package |
| Tests | 30 | Unit, guard, contract, property, integration, load, benchmark |
| Documentation | 8 | Guide, ADR, READMEs, fragment |
| **Total** | **about 105 file touches over 12 pull requests (1, 1b, 2 to 11)** | The split table is the authority |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
- Encina pre-1.0, .NET 10 / C# 14; Either<EncinaError, T>; no [Obsolete]; opt-in.
- Issue #131, narrowed to a queue-depth controller and producer admission. Plan: docs/plans/backpressure-producer-admission-implementation-plan-131.md; follow its Maintainer Decisions.

IMPLEMENTATION OVERVIEW:
1 types and policy; 1b log class and EventId range; 2 controller and health; 3 producer limiter; 4 InMemory signal; 5 diagnostics; 6-10 broker signals over the #263 readers; 11 docs.

KEY PATTERNS:
- Do not build channels, adaptive concurrency, shedding, rate limiters or tenant limits: other plans own them.
- A failed or null depth reading is never zero; bounded waits; cancellation propagates.
- Logical target names only in logs and tags.

REFERENCE FILES:
- docs/plans/transport-queue-health-checks-implementation-plan-263.md
- src/Encina.Messaging/Health/EncinaHealthCheck.cs
- docs/architecture/adr/055-resilience-family.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Not applicable: the level is runtime state |
| 2 | OpenTelemetry | ✅ | Phase 4 meter; tenant tag where a tenant exists |
| 3 | Structured Logging | ✅ | Pull request 1b: `MessagingBackpressure` 13450-13499 |
| 4 | Health Checks | ✅ | `BackpressureHealthCheck` (pull request 2) |
| 5 | Validation | ✅ | Options validated at startup (thresholds ordered, intervals positive) |
| 6 | Resilience | ✅ | This is a flow-control mechanism; retries and breakers stay with #4380 and the core |
| 7 | Distributed Locks | ❌ | Not applicable: each instance reads the broker and admits its own producers |
| 8 | Transactions | ❌ | Not applicable: no stored state |
| 9 | Idempotency | ❌ | Not applicable: no message is processed |
| 10 | Multi-Tenancy | ⏭️ | Queue depth is per queue; tenant limits are #740 |
| 11 | Module Isolation | ❌ | Not applicable: targets are named in host configuration and the feature stores no module data |
| 12 | Audit Trail | ❌ | Not applicable: an operational decision, not a compliance event |

---

## Prerequisites & Dependencies

- Pull requests 6 to 10 need the #263 reader code of each transport; pull requests 1 to 5 need nothing unbuilt.
- No dependency on #4380 under the recommended options.
- Related by number: #144, #153, #154, #138, #139, #740, #704, #4542, #4392, #263, #264, #2385.

---

## Next Steps

1. The maintainer answers the Dilemmas when work on #131 starts (choice 2 together with #144 and #153); the answers go into `## Maintainer Decisions`.
2. Re-check the EventId slot, then pull requests in the order of the split table.
