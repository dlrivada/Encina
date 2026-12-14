# Implementation Plan: Per-shard resilience (circuit breaker, retry, bulkhead, timeout)

> **Issue**: [#643](https://github.com/dlrivada/Encina/issues/643)
> **Type**: Feature (labels: `enhancement`, `area-resilience`, `area-sharding`, `needs-decision`)
> **Milestone**: v0.18.0 — Integration & Platform Capabilities
> **Prerequisite**: #4380 (`Encina.Resilience`), which does not exist in `src/` yet
> **Complexity**: High (11 pull requests, 10 database providers)

**Today** (`origin/main` 04ff8106a):

1. `ShardedQueryExecutor` (`src/Encina/Sharding/Execution/`) runs one delegate per shard with a global timeout and a parallelism semaphore. It turns an exception from the delegate into a `Left` with the code `ShardNotFound` (#4080) and `ex.Message` in the text (#4253).
2. Single-shard operations do not use the executor. In the eight `FunctionalShardedRepository*` classes, `GetByIdAsync`, `AddAsync`, `UpdateAsync` and `DeleteAsync` open the shard connection or context themselves.
3. The underlying repositories do not throw: they catch every exception and return `Repository.PersistenceError` (`ErrorCategory.Internal`, with the exception, and with `exception.Message` inside the error message, #2130), and a missing row returns `Repository.NotFound` (`NotFound`).
4. `IShardedDatabaseHealthMonitor` is implemented only by MongoDB (#5052).
5. `CachedShardedQueryExecutor` (`Encina.Caching`) replaces the executor registration and forwards `ExecuteAsync` to the inner executor.

---

## Summary

The plan adds one per-shard pipeline (bulkhead, retry for reads, circuit breaker, per-attempt timeout) in `Encina.Resilience`, behind a small seam in core, and applies it to the shard executor (ADR-055 R7) and, under choice 4, to the single-shard operations of all ten database providers. A shard with an open circuit fails fast with a coded `Left` (a new call does not enter the bulkhead queue; a call already queued is refused when it is admitted); data is never rerouted to another shard. Two health checks and a few instruments complete it.

**Not protected, even under choice 4 C**: application code that uses `IShardedConnectionFactory`, the sharded `DbContext` or MongoDB collection factories, the read/write factories or the reference-table stores directly. The guide says so.

**Issue criteria not met under the recommended options**: "Integration with `IShardedDatabaseHealthMonitor` works" (choice 2 A leaves it out, even for MongoDB, and #5052 tracks the missing monitors); "Routing excludes shards with open circuit breakers" (choice 3 B fails fast instead).

**Scope**: about 1,000 lines of production code and 2,400 of tests. **Affected packages**: `Encina` (core seam), `Encina.Resilience`, the eight provider packages that hold sharded repositories (ADO ×3, Dapper ×3, `Encina.EntityFrameworkCore`, `Encina.MongoDB`), `Encina.Messaging` (health checks). **Provider category**: database (10) for the repository seam and the integration tests; resilience for the pipeline.

---

## Design Choices

<details>
<summary><strong>1. A read for a shard whose circuit is open (D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Fail fast with a `Left`** | Wins when stale data is not acceptable; one path | A read fails although a replica may be healthy |
| **B) Read from a replica of that shard when read/write separation is configured** | Wins for read-heavy systems that tolerate replication lag | Silent staleness; needs the replica path in the decorator |
| **C) A per-registration choice with A as the default** | Wins when both kinds of reads exist | More options and tests; B's code is needed anyway |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

A is the smallest behaviour that never returns stale data without being asked. C can be added later without changing it.

Class: Dilemma

</details>

<details>
<summary><strong>2. What opens a shard's circuit (D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Outcomes of the calls only** | Wins for one coherent, standard breaker that works on all 10 providers | A degraded shard is isolated only after calls fail; the issue's monitor integration is not met |
| **B) The health monitor's results too** | Wins when a degraded shard must be isolated before traffic fails against it | Only MongoDB has a monitor today (#5052); probe noise trips the breaker |
| **C) Calls open the circuit; health results only change routing status** | Wins when probes are noisy | Needs routing status types and the nine missing monitors |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

Nine of the ten providers have no health monitor, so B and C would behave differently per provider until #5052 is done.

Class: Dilemma

</details>

<details>
<summary><strong>3. Public health-aware routing and state types (D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Add `IHealthAwareShardRouter` and `ShardHealthStatus` over the decorator** | Wins when applications must query shard state and routing must refuse before a connection is opened | A second surface that repeats what an open circuit does; it must cover every `IShardRouter` member |
| **B) No router types; a read-only `IShardResilienceStateProvider` with a `ShardResilienceSnapshot` (circuit state, active, queued, last failure) for health checks and applications** | Wins for the smallest routing surface | Still adds two public core types; an application cannot ask the router which shards are excluded |

### Chosen Option: **B** (recommended, pending the maintainer)

### Rationale

An open circuit already fails fast before the connection is opened, because the pipeline wraps the opening. The health checks of Phase 10 need only the read-only snapshot.

Class: Dilemma

</details>

<details>
<summary><strong>4. Which operations the per-shard pipeline covers (D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Only the shard executor** (scatter-gather and aggregations) | Wins when the smallest change matters; matches the wording of ADR-055 R7 | `GetByIdAsync` and the writes bypass the breaker and the bulkhead: a bad shard still takes their threads and connections |
| **B) Also a decorator of the sharded connection factories** | Wins when only connection failures matter | Covers opening, not the command; EF and MongoDB have no such factory in the same shape |
| **C) The executor and every single-shard repository operation call one per-shard guard** | Wins when "shard-3 must not affect the others" has to hold for all repository traffic | Eight repository classes and their registrations change |

### Chosen Option: **C** (recommended, pending the maintainer)

### Rationale

The issue's criteria (independent pipelines, per-shard bulkhead, retry per shard) are not met if the usual CRUD path skips them. The seam is a core interface, so provider packages do not reference `Encina.Resilience` and nothing runs unless the application registers it.

Class: Dilemma

</details>

<details>
<summary><strong>5. Which executor runs the shard pipeline (D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An implementation of the core seam `IShardOperationGuard` in `Encina.Resilience`, with its own `ResiliencePipelineRegistry<ShardPipelineKey>`** | Wins when this issue must not wait for #742; it adds the bulkhead and the read/write distinction that shards need | Departs from the wording of ADR-055 R7 and of #643 ("a pipeline of the R2 registry keyed by shard id") and does not give the R3 configuration binding and reload to shard options; a second keyed executor beside #742's; it builds its own Polly strategies |
| **B) Reuse `IProviderResilience` of #742 with keys derived from the shard id** | Wins when #742 merges first and one executor is wanted | Waits on #742's pending choices; string keys must not collide with provider names; it has no operation kind and no bulkhead; providers would need the resilience package |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

#742 is a plan with open choices, and the factories of #4380 add strategies to a pipeline of a request type, so a shard key cannot use them. Only the option types of #4380 are reused (one options model, ADR-055 R3).

Class: Dilemma

</details>

<details>
<summary><strong>6. A thrown database exception becomes a Left with a constant message</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The shard wrapper catches every exception except `OperationCanceledException` and returns a coded `Left` with the exception attached and a constant message** | The breaker and the retry see database faults; the wrapper adds no exception text | One more error code per outcome; a `Left` the delegate already returns is not sanitized |
| **B) Let the exception propagate** | No conversion | Strategies that act on `Left` outcomes would not see a `SqlException` |

### Chosen Option: **A**

### Rationale

The executor already converts these exceptions, with a message that includes `ex.Message`; the wrapper does the same conversion without it, whichever executor runs the pipeline. Codes: `encina.resilience.shard_unavailable` (transient, category `Unavailable`) and `encina.resilience.shard_operation_failed` (otherwise, `Internal`). Which `Left` outcomes then count is choice 10.

**The leak that remains**: this choice covers only exceptions that reach the wrapper. The sharded repositories delegate to repositories that catch their own exceptions, and `RepositoryErrors.PersistenceError` puts `exception.Message` into `EncinaError.Message`. The guard returns such a `Left` unchanged, so that text still reaches the caller. This is an existing defect on `main`, tracked by #2130 (which names `RepositoryErrors`) and fixed at its source there, not by this plan. The plan's own logs, telemetry and health results carry codes and types only.

Class: Settled
Settled by: `AGENTS.md` section 3 (ROP, errors never swallowed, `EncinaError.Message`); [ADR-062](../architecture/adr/062-error-category-contract.md); #4253

</details>

<details>
<summary><strong>7. A write is never retried by the shard pipeline</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Retry reads only; breaker, bulkhead and timeout apply to reads and writes** | A write is never repeated | A transient write fault is returned to the caller |
| **B) Retry every operation** | Fewer visible faults | Duplicate inserts and double updates |

### Chosen Option: **A**

### Rationale

The executor is a query executor and its delegates are reads; `AddAsync`, `UpdateAsync` and `DeleteAsync` are writes and carry no idempotency key. The seam carries `ShardOperationKind` for this.

Class: Settled
Settled by: [ADR-029](../architecture/adr/029-recoverability-error-classification.md) (a command is retried only when idempotent); [ADR-055](../architecture/adr/055-resilience-family.md) R4

</details>

<details>
<summary><strong>8. How the pipeline reaches the shard executor</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A decorator `ResilientShardedQueryExecutor` that wraps each per-shard delegate** | What ADR-055 R7 records; the executor is unchanged | Must be registered after the provider; startup throws when no executor is registered |
| **B) An optional guard parameter inside `ShardedQueryExecutor`** | Independent of registration order | Not a decorator; changes the core executor |

### Chosen Option: **A**

### Rationale

`ShardingCacheServiceCollectionExtensions` already replaces the executor descriptor in the same way. `AddEncinaShardResilience` throws an `InvalidOperationException` when it finds no executor, so a mis-ordered registration never runs unprotected. The order relative to the cache decorator is choice 14.

Class: Settled
Settled by: [ADR-055](../architecture/adr/055-resilience-family.md) R7 (decorators from `Encina.Resilience`); `AGENTS.md` section 3 (gates fail closed)

</details>

<details>
<summary><strong>9. One breaker per shard id, no rerouting of keyed data</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) State is kept per shard id in the container; an open circuit returns a `Left`** | A bad shard affects only its own traffic; no static state | Two entity types that reuse a shard id share its breaker |
| **B) Route a refused operation to another shard** | The call succeeds | The data lives in the entity's shard; a write elsewhere corrupts it |

### Chosen Option: **A**

### Rationale

The shard id is the key that ADR-055 R7 names. State is never static (#2411). Applications that give two topologies the same shard ids share the breaker, and the guide says so.

Class: Settled
Settled by: [ADR-055](../architecture/adr/055-resilience-family.md) R7; #643 (Alternatives Considered, item 5)

</details>

<details>
<summary><strong>10. Which Left outcomes count against the breaker and are retried (D10)</strong></summary>

`DefaultErrorClassifier` returns `Unknown` for `Repository.NotFound` and for an unrecognised `SqlException`, and `Unknown` is treated as transient. With "retry and count unless Permanent", reading a missing id would be retried three times and a few missing ids would open a shard's circuit for every caller. Under both options below, `NotFound`, `Conflict`, `AlreadyExists`, `Validation`, `InvalidRequest`, `FailedPrecondition`, `Unauthenticated`, `Forbidden` and `Cancelled` categories never count and are never retried, and nothing counts when the caller's token is cancelled.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The classifier (`IErrorClassifier`, not `Permanent`) after excluding those categories** | The same classifier as every other retry (ADR-055 R4) | An unknown fault, such as a SQL syntax error, still retries and opens the circuit |
| **B) An allow-list: category `Unavailable` or `Timeout`, or an attached exception that is transient (`DbException.IsTransient`, `TimeoutException`, `IOException`, or one the classifier calls `Transient`)** | A programming error never opens a circuit | Departs from "retry unless permanent"; a driver that does not set `IsTransient` for a real outage opens nothing (verify per driver in Phase 7) |

### Chosen Option: **B** (recommended, pending the maintainer)

### Rationale

A shard breaker blocks every caller of the shard, so a false positive costs more than a late opening. The predicate covers the guard's own timeout rejections as well. `SqlException` of `Microsoft.Data.SqlClient` 7.0.0 declares no `IsTransient` (read from the assembly metadata), while `NpgsqlException`, `PostgresException` and `MySqlException` do, so SQL Server needs choice 13 under this option.

Class: Dilemma

</details>

<details>
<summary><strong>11. A shard retry inside a request that has its own retry (D11)</strong></summary>

A request with `[Retry]` (#4380) whose handler reads a shard with a retrying pipeline multiplies the attempts (up to 4 x 4).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Document it, as ADR-055 R4 does for an HTTP client used inside a handler** | No coupling between request and shard pipelines | An unaware application multiplies load on a failing shard |
| **B) The guard does not retry when the request pipeline already retries, through a context flag** | One retry layer per request | Needs a hook of #4380 (context property keys) and ambient state; the scatter-gather path has no request context |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

The shard read is a different operation from the request, which is how ADR-055 R4 treats a client used by a handler. Whether a shard retry counts as a second layer in the sense of ADR-050 is the question.

Class: Dilemma

</details>

<details>
<summary><strong>12. Spans of a guarded operation (D12)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A span `encina.sharding.resilience.execute` per guarded operation, with `shard.id`, `shard.circuit.state`, `shard.resilience.outcome` and `shard.resilience.retry_count`, plus retry and circuit events on it** | What #643 lists; single-shard CRUD has no shard span today | One more span per operation; scatter-gather already has a per-shard span |
| **B) Only events on the current activity (ADR-055 R5)** | No extra spans | Single-shard operations without an active span show nothing |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

The issue asks for it and no other span covers the single-shard path. The source is `Encina.Resilience`.

Class: Dilemma

</details>

<details>
<summary><strong>13. How a transient SQL Server fault is recognised (D13)</strong></summary>

`SqlException.IsTransient` is never set, and the repositories return the exception inside a `Left`. Without a rule of its own, a SQL Server outage opens no circuit under choice 10 B.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A core `IShardFaultClassifier` that the ADO, Dapper and EF Core SQL Server registrations add; it reads `SqlException.Number` against a documented list of transient numbers** | Precise: syntax and constraint errors open nothing | A new core interface and three small classes; the list needs upkeep |
| **B) Count every `SqlException` (by type name, as `DatabaseTransientErrorPredicate` of `Encina.Polly` does) after the category exclusions of choice 10** | No new type; no provider change | A programming error on SQL Server can open a shard's circuit |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

It keeps the rule of choice 10 B ("a programming error never opens a circuit") for SQL Server too.

Class: Dilemma

</details>

<details>
<summary><strong>14. Composition with the cache decorator (D14)</strong></summary>

`CachedShardedQueryExecutor` offers `ExecuteCachedAsync` and `ExecuteAllCachedAsync`, which are not on `IShardedQueryExecutor`, so a consumer casts the resolved service to reach them. Both decorators replace the same descriptor, and the last one registered is the outer one. Registering resilience and then caching keeps the cast, and a cache miss runs through the guard. Registering caching and then resilience puts the resilient executor outside: the cast fails, and only the two interface methods are left, both guarded.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The supported order is resilience before caching; document the other order as one without cached execution** | Wins when no new type is wanted; applications that use only the interface methods work in either order | A wrong order shows up as an `InvalidCastException` at the first cached call |
| **B) Refuse caching before resilience: a core marker interface that `CachedShardedQueryExecutor` implements, and an `InvalidOperationException` naming the order when the executor is resolved** | Wins when a wrong order must fail with a clear message even for applications that never cast | A new public core type and a change in `Encina.Caching`; refuses a setup that works for the interface methods |

Registering `CachedShardedQueryExecutor` as its own service is not an option: with caching first, that instance wraps the unguarded executor, so cached calls would skip the circuit.

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

Neither order runs a shard query unguarded, so the difference is only how a wrong order is reported. The guide states the order. With `AllowPartialResults`, the cache decorator stores any `Right`, including a partial result with a refused shard, until its duration ends (#4253 proposes not caching it).

Class: Dilemma

</details>

Settled in the issue and not repeated here: the engine is Polly v8 inside `Encina.Resilience` ([ADR-055](../architecture/adr/055-resilience-family.md) R1, R7), the strategy order is its R2, and the pipeline is off unless registered (`AGENTS.md` section 1). The SDK's own retry is disabled by the host where Encina retries (R7); the guide states it per provider.

---

## Implementation Phases

Prerequisites: #4380's project, `ResilienceErrorCodes` and the retry, circuit breaker and bulkhead option types (its PR-1, PR-5, PR-8 and PR-11), and for PR 2 the meter holder and enricher of #728. The guard builds its own Polly strategies (`AddConcurrencyLimiter`, `AddRetry`, `AddCircuitBreaker`, `AddTimeout`) and maps their rejections itself, so it needs neither the factories of #4380 nor #335. Every pull request stays within 15 files and 1500 changed lines and builds alone.

### Phase 1: Core seam and options (PR 1, 11 files)

<details>
<summary>Tasks</summary>

1. `src/Encina/Sharding/Execution/IShardOperationGuard.cs`: `ValueTask<Either<EncinaError, T>> ExecuteAsync<T>(string shardId, ShardOperationKind kind, Func<CancellationToken, ValueTask<Either<EncinaError, T>>> operation, CancellationToken cancellationToken = default)`.
2. `src/Encina/Sharding/Execution/ShardOperationKind.cs`: `Read = 0`, `Write = 1`. Under choice 13 A also `IShardFaultClassifier.cs` (`bool? IsTransient(Exception exception)`, `null` when it does not know the exception).
3. `src/Encina.Resilience/Sharding/ShardResilienceOptions.cs`: `Default` settings plus `ForShard(string shardId, ...)` overrides (retry, breaker, bulkhead with queue limit, `TimeSpan Timeout`). Defaults from the issue: breaker threshold 5, break 30 s, sampling 60 s; 3 retries, exponential with jitter; 10 concurrent, 20 queued; timeout 5 s per attempt.
4. `ShardResilienceOptionsValidator.cs` (`IValidateOptions<ShardResilienceOptions>`, run at startup).
5. Core and Resilience `PublicAPI.Unshipped.txt`, `Encina.json` and `Encina.Resilience.json` rows.
6. Tests: `ShardResilienceOptionsTests.cs` (unit), `ShardResilienceOptionsGuardTests.cs` (null or blank shard id, null configure, null options passed to the validator).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina, .NET 10 / C# 14. #643, plan docs/plans/per-shard-resilience-implementation-plan-643.md. #4380 has created Encina.Resilience and its option types.
TASK: Add the core seam IShardOperationGuard and ShardOperationKind, ShardResilienceOptions and its validator, with unit and guard tests.
KEY RULES: XML docs with examples; options validated at startup; no activation switch; PublicAPI and manifest rows through mechanical-fixer; core takes no new package reference.
REFERENCE FILES: src/Encina/Sharding/Execution/IShardedQueryExecutor.cs; src/Encina.Resilience/ (option types of #4380); .github/coverage-manifest/Encina.json.
```

</details>

---

### Phase 2: The guard and its telemetry (PR 2, 15 files)

<details>
<summary>Tasks</summary>

1. `Sharding/ShardPipelineKey.cs` (internal record), `Sharding/ShardResilienceErrorCodes.cs`.
2. `Sharding/ShardFailurePredicate.cs` (internal static): the rule of choice 10 over `Either` outcomes and `TimeoutRejectedException`, consulting every registered `IShardFaultClassifier` (choice 13 A) first; skips the caller's cancellation.
3. `Sharding/ShardOperationGuard.cs` (internal sealed, singleton): `ResiliencePipelineRegistry<ShardPipelineKey>`; per shard, a read pipeline (bulkhead, retry, breaker, per-attempt timeout, in the ADR-055 R2 order) and a write pipeline without retry that shares the breaker and the bulkhead. The inner delegate converts exceptions as in choice 6 and lets `OperationCanceledException` propagate. The repositories catch cancellation themselves and return a `Left`, which Polly's timeout would pass through, so after the operation returns a `Left` the delegate calls `ThrowIfCancellationRequested` on the attempt token. The timeout strategy then raises `TimeoutRejectedException` when the attempt timed out, and the caller's cancellation still propagates as cancellation. Rejections map to `encina.circuitbreaker.open` (`Unavailable`), `encina.timeout` (`Timeout`) and `encina.bulkhead.full` (the category #4380 gives it). The repositories already turn cancellation into a `Left`, so the guard checks the caller's token before counting an outcome. The executor's scatter-gather timeout reaches the guard as the caller's token and counts nothing.

   **Open circuit before the queue.** The bulkhead is outside the breaker, so the guard also checks the circuit before it calls the pipeline, and returns `encina.circuitbreaker.open` without taking a permit or a queue place. It cannot test `CircuitBreakerStateProvider.CircuitState` for this: Polly leaves the state `Open` after the break duration until an execution reaches the breaker (checked with Polly.Core 8.6.5), so such a check would never let the probe through. The guard keeps a per-shard refuse-until instant from the `TimeProvider` that also drives the pipeline: `OnOpened` and `OnHalfOpened` set it to now plus the break duration, `OnClosed` clears it. The breaker inside the pipeline stays as the second check, for calls that were already queued or that race the transition. The same callbacks keep the per-shard opening instant that Phase 9 exposes: set on the change from closed to open, kept while a probe fails and the circuit opens again, cleared on close.
4. `Sharding/Diagnostics/ShardResilienceTelemetry.cs`: each pipeline builder calls `ConfigureTelemetry(TelemetryOptions)` with the #728 `MeteringEnricher` and a second enricher of its own in this file that adds the `shard.id` tag (#728's enricher adds request type, error code and tenant, and is not edited), and no logger factory, as #728 choice 7 requires; without it a private registry emits no `resilience.polly.*` metric. The span or events of choice 12 are written here.
5. `Sharding/Diagnostics/ShardResilienceLogMessages.cs`: 3936 `ShardOperationRefused` (Warning: shard id, error code; covers an open circuit and a full bulkhead), 3937 `ShardOperationFaulted` (Warning: shard id, error code; exception through `ForLogging()`), 3938 `ShardCircuitOpened` (Warning: shard id, failure ratio, break duration, last error code), 3939 `ShardCircuitHalfOpened` (Information), 3940 `ShardCircuitClosed` (Information), 3941 `ShardRetryAttempt` (Debug: shard id, attempt, delay, exception type). Polly logs nothing, because no logger factory is given, so these are the only logs.
6. `Sharding/ShardResilienceServiceCollectionExtensions.cs`: `AddEncinaShardResilience(Action<ShardResilienceOptions>? configure = null)`, `TryAddSingleton<IShardOperationGuard, ShardOperationGuard>()`, validator, `ValidateOnStart` and the dependencies the guard resolves.
7. `PublicAPI.Unshipped.txt`, manifest.
8. Tests: `ShardOperationGuardTests.cs` (unit, `FakeTimeProvider`: breaker opens per shard only, half-open, retry only reads, bulkhead rejection, with every permit held and the circuit open a new call is refused without queueing, a queued call is refused on admission, after the break duration one call probes, cancellation, N reads of a missing id leave the circuit closed with one call each, and a repository-shaped delegate that swallows cancellation and returns a `Left` still ends in `encina.timeout` and counts), `ShardResilienceRegistrationTests.cs` (`ValidateOnBuild`, `ValidateScopes`), `ShardOperationGuardGuardTests.cs` (guard arguments, a null `services` for the registration, and the null arguments of `ShardFailurePredicate` and `ShardResilienceTelemetry`, visible to `Encina.GuardTests` through the `InternalsVisibleTo` of `Encina.Resilience`), `ShardOperationGuardContractTests.cs` (the result is unchanged on `Right`), `ShardResiliencePropertyTests.cs` (same outcome sequence gives the same circuit state; one shard never changes another), `Encina.PropertyTests.csproj` reference.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: PR-1 merged; #728 enricher exists. Read the maintainer's answers to choices 5, 10, 11 and 12.
TASK: Implement ShardOperationGuard, ShardFailurePredicate, telemetry, logs, error codes and registration, with the tests of the plan.
KEY RULES: state per container, never static; check the refuse-until instant before the bulkhead and keep the breaker after it, never gate on CircuitState alone; reads retried, writes never; NotFound, Conflict, AlreadyExists, Validation outcomes never count or retry; after a Left, throw if the attempt token is cancelled so the timeout fires; consult IShardFaultClassifier (choice 13); caller cancellation propagates; ConfigureTelemetry on every builder, never a logger factory; constant error messages; EventIds 3936-3941 only (inside the registered Polly range; re-grep for claims first); CRAP <= 10.
REFERENCE FILES: docs/plans/resilience-telemetry-implementation-plan-728.md (choice 7); src/Encina/Recoverability/IErrorClassifier.cs; src/Encina.DomainModeling/RepositoryErrors.cs; src/Encina/Sharding/Execution/ShardedQueryExecutor.cs.
```

</details>

---

### Phase 3: Executor decorator (PR 3, 9 files)

<details>
<summary>Tasks</summary>

1. `Sharding/ResilientShardedQueryExecutor.cs` (internal sealed): implements `IShardedQueryExecutor`; wraps each delegate as `(shardId, ct) => guard.ExecuteAsync(shardId, ShardOperationKind.Read, c => new ValueTask<...>(queryFactory(shardId, c)), ct).AsTask()`; `ExecuteAllAsync` delegates to the inner with the same wrapping.
2. `ShardResilienceServiceCollectionExtensions.cs` (modified): replace the `IShardedQueryExecutor` descriptor keeping its lifetime; throw `InvalidOperationException` when none exists.
3. `PublicAPI.Unshipped.txt`, manifest.
4. Tests: `ResilientShardedQueryExecutorTests.cs` (unit), its guard tests, the registration test (modified: missing executor, and both orders with the cache decorator under choice 14: resilience then caching keeps the cast to `CachedShardedQueryExecutor` and an `ExecuteCachedAsync` miss calls the guard; caching then resilience resolves the resilient executor, whose `ExecuteAsync` calls the guard and which is not a `CachedShardedQueryExecutor`, or, under option B, fails with the message that names the order), the contract test (modified), `ShardResilienceExecutorTests.cs` in `Encina.IntegrationTests` (in-process, real Polly: one shard open, partial results from the others).

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: PR-2 merged. Read the maintainer's answer to choice 14.
TASK: Add the executor decorator and its registration with the descriptor replacement.
KEY RULES: lifetime of the replaced descriptor is kept; no executor registered throws at registration; test both registration orders with AddEncinaShardingCaching as choice 14 states; partial results and AllowPartialResults behave as before (#3235 is not changed here); no change to src/Encina (choice 14 B would add one).
REFERENCE FILES: src/Encina.Caching/Sharding/ShardingCacheServiceCollectionExtensions.cs (descriptor replacement); src/Encina/Sharding/Execution/ShardedQueryExecutor.cs.
```

</details>

---

### Phase 4: Repository seam, ADO.NET (PR 4, 15 files). Only under choice 4 option C

<details>
<summary>Tasks</summary>

1. `FunctionalShardedRepositoryADO.cs` of SqlServer, PostgreSQL and MySQL: optional constructor parameter `IShardOperationGuard? operationGuard = null` (last); `GetByIdAsync` as `Read`, `AddAsync`, `UpdateAsync`, `DeleteAsync` as `Write`, through one private helper that calls the operation directly when the guard is null. The helper includes the connection opening. Aggregations already go through the executor.
2. The three `ShardingServiceCollectionExtensions.cs`: pass `sp.GetService<IShardOperationGuard>()` (resolved at run time, so any registration order works).
3. Under choice 13 A, `SqlServerShardFaultClassifier.cs` in `Encina.ADO.SqlServer`, added with `TryAddEnumerable` by its registration.
4. Three `PublicAPI.Unshipped.txt`, three manifests, and two test files. `ShardedRepositoryGuardSeamTests.cs` (unit): for each provider, `AddEncina...Sharding` with a fake guard resolves a repository that calls it for the four single-shard methods (router and connection factory mocked), runs the cross-shard aggregation, query and shard-id methods against a mocked `IShardedQueryExecutor` that returns results and failures, and covers the classifier's numbers. `ShardedRepositoryGuardSeamGuardTests.cs`: null arguments of the constructors and single-shard methods, null `services` of the registration, null exception of the classifier.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: PR-1 merged (seam). Choice 4 is C.
TASK: Route the four single-shard operations of the three ADO.NET repositories through the guard.
KEY RULES: no reference to Encina.Resilience; null guard keeps today's behaviour; same code in the three providers; CRAP <= 10; targets never go down.
REFERENCE FILES: src/Encina.ADO.SqlServer/Sharding/FunctionalShardedRepositoryADO.cs and its ShardingServiceCollectionExtensions.cs.
```

</details>

---

### Phase 5: Repository seam, Dapper (PR 5, 15 files)

<details>
<summary>Tasks</summary>

1. The same change in the three `FunctionalShardedRepositoryDapper.cs`, their registrations, PublicAPI and manifests, `SqlServerShardFaultClassifier.cs` in `Encina.Dapper.SqlServer` (choice 13 A), and the two test files with the same cases as Phase 4.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: PR-4 merged; use its helper shape.
TASK: Apply it to the three Dapper repositories.
KEY RULES: as Phase 4; no reference to Encina.Resilience.
REFERENCE FILES: src/Encina.Dapper.SqlServer/Sharding/FunctionalShardedRepositoryDapper.cs; the ADO change of PR-4.
```

</details>

---

### Phase 6: Repository seam, EF Core and MongoDB (PR 6, 11 files)

<details>
<summary>Tasks</summary>

1. `FunctionalShardedRepositoryEF.cs` (one class for SqlServer, PostgreSQL and MySQL) and `FunctionalShardedRepositoryMongoDB.cs` (the application-level constructor; native sharding mode has no client-side shard id and is not guarded), their registrations, PublicAPI and manifests, the two test files with the same cases as Phase 4, and (choice 13 A) `SqlServerShardFaultClassifier.cs` in `Encina.EntityFrameworkCore`, added by `AddEncinaEFCoreShardingSqlServer`.
2. Document that EF Core's `EnableRetryOnFailure` must stay off for shard contexts when the guard retries reads.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: PR-5 merged.
TASK: Apply the seam to the EF Core and MongoDB sharded repositories.
KEY RULES: as Phase 4; MongoDB's native sharding mode is not guarded, because mongos routes the call and the client knows no shard id (state it in the guide); in application-level mode take the shard id from the router before ResolveCollection, since the guard needs it.
REFERENCE FILES: src/Encina.EntityFrameworkCore/Sharding/FunctionalShardedRepositoryEF.cs; src/Encina.MongoDB/Sharding/FunctionalShardedRepositoryMongoDB.cs.
```

</details>

---

### Phase 7: Real databases, ADO.NET and Dapper (PR 7, 13 files)

<details>
<summary>Tasks</summary>

1. Six integration test classes under `tests/Encina.IntegrationTests/<Family>/<Database>/Sharding/`, each in its `[Collection("<Family>-<Database>")]`, plus one shared scenario file: a failing shard opens its circuit, the others keep working, reads retry, writes do not, and missing ids leave the circuit closed.
2. Six manifest rows raised with their integration targets.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: PR-1 to PR-5 merged.
TASK: Add the six ADO.NET and Dapper integration classes, the shared scenario and the integration targets.
KEY RULES: shared collection fixtures only; ClearAllDataAsync in InitializeAsync; fake clock, no Thread.Sleep; check per driver that real outages count under choice 10.
REFERENCE FILES: tests/Encina.IntegrationTests (Sharding tests of each provider and Collections.cs files); docs/testing/integration-tests.md.
```

</details>

---

### Phase 8: Real databases, EF Core and MongoDB, load and benchmark (PR 8, 9 files)

<details>
<summary>Tasks</summary>

1. Four integration test classes (EF Core x3, MongoDB) reusing the scenario of Phase 7, and two manifest rows with their integration targets.
2. `tests/Encina.LoadTests`: concurrent traffic with one failing shard; healthy shards unaffected and the bulkhead bounded.
3. `tests/Encina.BenchmarkTests`: the pipeline lookup per shard, with `BenchmarkSwitcher`, and its project reference.

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT: PR-6 and PR-7 merged.
TASK: Add the four integration classes, the integration targets, the load test and the benchmark.
KEY RULES: shared collection fixtures only; materialize in benchmarks; no Thread.Sleep.
REFERENCE FILES: the shared scenario of PR-7; tests/Encina.IntegrationTests EF Core and MongoDB sharding tests.
```

</details>

---

### Phase 9: State snapshot and instruments (PR 9, 11 files)

<details>
<summary>Tasks</summary>

1. `src/Encina/Sharding/Execution/IShardResilienceStateProvider.cs` with `ShardResilienceSnapshot` (shard id, circuit state, active, queued, `QueueLimit`, `LastFailureAtUtc`, `CircuitOpenedAtUtc`) in the same file; core PublicAPI and `Encina.json`. `QueueLimit` is the shard's effective limit after `ForShard` overrides. `CircuitOpenedAtUtc` is the opening instant of Phase 2 (`null` while closed), not the last failure, which a concurrent call can move after the circuit opens. `circuit_open_duration` is measured from it when the circuit closes.
2. `ShardOperationGuard` implements it and creates `ShardResilienceMetrics` in its constructor, so no registration cycle exists; `ShardResilienceServiceCollectionExtensions.cs` forwards `IShardResilienceStateProvider` to the same singleton.
3. `ShardResilienceMetrics.cs`, on the meter holder of #728: gauges `encina.sharding.resilience.bulkhead_active_count`, `bulkhead_queued_count`, `healthy_shard_count`, and the histogram `encina.sharding.resilience.circuit_open_duration` (unit ms), tag `shard.id`.
4. `PublicAPI.Unshipped.txt`, manifest; tests: unit (two shards with different queue limits report them; a later failure and a failed probe leave `CircuitOpenedAtUtc` unchanged), guard, and the registration test asserting the forwarding under `ValidateOnBuild`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 9</summary>

```text
CONTEXT: PR-2 merged; #728 has the meter.
TASK: Add the state snapshot, forward it in DI, and the gauges and histogram.
KEY RULES: do not duplicate Polly instruments; tag only shard.id (no tenant); time from TimeProvider; the DI test builds the provider with ValidateOnBuild and ValidateScopes.
REFERENCE FILES: src/Encina.Resilience/Sharding/; docs/plans/resilience-telemetry-implementation-plan-728.md.
```

</details>

---

### Phase 10: Health checks (PR 10, 8 files)

<details>
<summary>Tasks</summary>

1. `src/Encina.Messaging/Health/`: `ShardCircuitBreakerHealthCheck` (unhealthy when a circuit is not closed and `CircuitOpenedAtUtc` is older than a threshold, otherwise degraded when half-open; a shard with no traffic stays open until a call probes it), `ShardBulkheadHealthCheck` (degraded when `queued` is above 80 % of that shard's `QueueLimit`) and `ShardResilienceHealthCheckServiceCollectionExtensions.cs`, following `ShardCreationHealthCheck`.
2. PublicAPI, manifest, unit, guard and a DI registration test.

</details>

<details>
<summary>Prompt for AI Agents — Phase 10</summary>

```text
CONTEXT: PR-9 merged.
TASK: Add the two health checks and their registration.
KEY RULES: read only IShardResilienceStateProvider; results carry codes and states, never error messages.
REFERENCE FILES: src/Encina.Messaging/Health/ShardCreationHealthCheck.cs.
```

</details>

---

### Phase 11: Documentation and records (PR 11, 5 files)

<details>
<summary>Tasks</summary>

1. Via `docs-writer`: `docs/features/sharding-resilience.md` (configuration, reads and writes, which paths are not protected, the registration order with the cache decorator per choice 14, nesting with a request retry per choice 11, per-provider SDK retry settings, bulkhead sizing), its line in `docs/features/index.md`, the `Encina.Resilience` README.
2. `changelog.d/643-per-shard-resilience.added.md`; `ROADMAP.md` if it lists the item.

</details>

<details>
<summary>Prompt for AI Agents — Phase 11</summary>

```text
CONTEXT: all production pull requests merged.
TASK: Write the guide, the README section and the changelog fragment.
KEY RULES: docs through docs-writer; no coverage figures typed by hand; every sample compiles; list the unprotected paths and the shared-breaker limit of equal shard ids.
REFERENCE FILES: docs/features/database-resilience.md; docs/features/index.md.
```

</details>

---

### Per-file, per-flag targets

Each number is set in the pull request that carries its tests; where integration tests arrive later, the integration target is set then. Existing targets never go down.

| File | PR | unit | guard | contract | property | integration | Justification |
|------|----|------|-------|----------|----------|-------------|---------------|
| `IShardOperationGuard.cs`, `ShardOperationKind.cs`, `IShardResilienceStateProvider.cs` | 1, 9 | 0 | 0 | 0 | 0 | 0 | Interfaces, an enum and a record with no logic |
| `ShardResilienceOptions.cs` | 1 | 95 | 40 | 0 | 0 | 0 | The argument checks are most of what guard calls reach |
| `ShardResilienceOptionsValidator.cs` | 1 | 95 | 20 | 0 | 0 | 0 | One null check; the branches are unit behaviour |
| `ShardPipelineKey.cs`, `ShardResilienceErrorCodes.cs`, `ShardResilienceLogMessages.cs` | 2 | 0 | 0 | 0 | 0 | 0 | Record, constants and source-generated code |
| `ShardFailurePredicate.cs` | 2 | 95 | 20 | 0 | 0 | 0 | Pure rules over outcomes; `ShardOperationGuardGuardTests.cs` calls its argument checks |
| `ShardResilienceTelemetry.cs` | 2 | 90 | 20 | 0 | 0 | 0 | Builder wiring; the same guard file calls its argument checks |
| `IShardFaultClassifier.cs` | 1 | 0 | 0 | 0 | 0 | 0 | Interface only |
| `SqlServerShardFaultClassifier.cs` (3) | 4, 5, 6 | 90 | 40 | 0 | 0 | 0 | A short lookup; the unit file of each PR covers the numbers, the guard file the null exception |
| `ShardOperationGuard.cs` | 2, 3 | 95 | 25 | 30 | 40 | 75 (PR 3) | Unit covers the strategies; contract and property tests drive `ExecuteAsync`; integration arrives with PR 3 |
| `ShardResilienceServiceCollectionExtensions.cs` | 2, 3 | 95 | 30 | 0 | 0 | 80 (PR 3) | Registration tests in PR 2; the integration run in PR 3 |
| `ResilientShardedQueryExecutor.cs` | 3 | 95 | 30 | 30 | 0 | 80 | Guard reaches the constructor and null delegates; the PR carries the integration test |
| `ShardResilienceMetrics.cs` | 9 | 90 | 20 | 0 | 0 | 0 | Constructor check; callbacks are unit behaviour |
| `Shard*HealthCheck.cs` and their registration | 10 | 95 | 30 | 0 | 0 | 0 | Constructor checks and one healthy result |
| The eight `FunctionalShardedRepository*` | 4 to 6; integration in 7 and 8 | 30 (EF Core 40) | 10 | 0 | 0 | 60 | Each target is the package target of its manifest or above. The unit tests mock the router, the factory and the executor and reach the single-shard paths, the helper and the aggregation methods' result mapping; the SQL inside the shard delegates is proven against real databases |
| The eight `ShardingServiceCollectionExtensions.cs` | 4 to 6 | 30 (EF Core 40) | 10 | 0 | 0 | 0 | The package targets; the seam test resolves the repository through each registration; the guard file passes null `services` |

---

## Research

### Standards and specifications

| Source | Relevance |
|--------|-----------|
| [ADR-055](../architecture/adr/055-resilience-family.md) R1, R2, R3, R5, R7 | Package, order, options model, instruments, decorators keyed by shard id |
| [ADR-029](../architecture/adr/029-recoverability-error-classification.md), [ADR-050](../architecture/adr/050-modules-may-require-modules.md) | Retry safety, one retry layer |
| [ADR-062](../architecture/adr/062-error-category-contract.md) | Error categories |
| [ADR-054](../architecture/adr/054-observability-conventions-and-trace-propagation.md) D4 | Tenant tag only when multi-tenancy is on |
| SPEC-000 DEC-009 | In 1.0 scope |
| Vitess tablet health, Polly circuit breaker | Comparable behaviour: fail fast per shard |

### Instruments and spans of the issue

| Issue item | Decision | Reason |
|------------|----------|--------|
| `circuit_state_changes_total`, `retry_total`, `bulkhead_rejected_total`, `timeout_total` | `resilience.polly.strategy.events` with the `shard.id` tag | Polly emits them once telemetry is configured; no duplicate |
| `circuit_open_duration_ms` | Own histogram `circuit_open_duration`, unit ms | Polly has no open-duration instrument |
| `bulkhead_active_count`, `bulkhead_queued_count`, `healthy_shard_count` | Own gauges | Polly has none |
| Span `encina.sharding.resilience.execute` and its attributes | Choice 12 | Polly emits no spans |

### Existing Encina infrastructure to leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `IShardedQueryExecutor` | `src/Encina/Sharding/Execution/` | Decorated |
| `FunctionalShardedRepository*` (8) | provider `Sharding/` folders | Seam for single-shard operations |
| Descriptor replacement | `src/Encina.Caching/Sharding/ShardingCacheServiceCollectionExtensions.cs` | Registration pattern |
| `IErrorClassifier` | `src/Encina/Recoverability/IErrorClassifier.cs` | Part of choice 10 |
| `ShardCreationHealthCheck` | `src/Encina.Messaging/Health/` | Health check pattern |
| Option types and error codes | `Encina.Resilience` (#4380) | Retry, breaker, bulkhead |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Resilience` (inside the registered `Polly` range 3900-3949) | 3936-3941 | 3922-3924 #740, 3925-3930 #4380, 3931-3933 the distributed limiter plan, 3934-3935 held by its alternative. No claim on 3936-3941 in `docs/plans` on `origin/main` or the `docs/plan-*` branches (checked on 04ff8106a). `Encina.Resilience` is mapped to the range by #4380; no new range. If #4007 OP-2 moves the range to 60050-60099 first, the same offsets apply |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| New production files | about 18 | core seam 3, Resilience 12, health 3 |
| Modified production files | 16 | eight repositories, eight registrations |
| Tests | about 35 | unit, guard, contract, property, integration, load, benchmark |
| PublicAPI, manifests, docs, changelog | about 35 | across the 11 pull requests |

---

## Combined AI Agent Prompts

<details>
<summary>Full combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0. #643 adds per-shard resilience on Encina.Resilience (#4380, prerequisite). Read the maintainer's answers to choices 1 to 5 and 10 to 14 first.

IMPLEMENTATION OVERVIEW: (1) core seam and options; (2) guard, failure predicate, telemetry and logs; (3) executor decorator; (4-6) seam in the eight repositories of the ten providers; (7-8) database, load and benchmark tests; (9) state and instruments; (10) health checks; (11) docs.

KEY PATTERNS: opt-in; reads retried, writes never; NotFound and Conflict outcomes never open a circuit; open circuit is a coded Left, checked before the bulkhead queue and by the breaker, no rerouting; exceptions converted without their message; cancellation propagates; no EncinaError.Message in logs or health results; EventIds 3936-3941; per-file targets of the plan.

REFERENCE FILES: src/Encina/Sharding/Execution/; src/Encina.ADO.SqlServer/Sharding/; src/Encina.Caching/Sharding/ShardingCacheServiceCollectionExtensions.cs; src/Encina.Messaging/Health/ShardCreationHealthCheck.cs; src/Encina.DomainModeling/RepositoryErrors.cs.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Circuit state is in memory in the container; nothing to cache |
| 2 | OpenTelemetry | ✅ | Telemetry wired on each builder (Phase 2), gauges and histogram (Phase 9) |
| 3 | Structured Logging | ✅ | 3936-3941, codes, shard id and exception type only |
| 4 | Health Checks | ✅ | Two checks in Phase 10 |
| 5 | Validation | ✅ | Options validated at startup |
| 6 | Resilience | ✅ | This is the feature |
| 7 | Distributed Locks | ❌ | Breaker state is per instance by design |
| 8 | Transactions | ❌ | Wraps single operations; no shard transaction is retried (writes are not retried) |
| 9 | Idempotency | ✅ | Only reads are retried (choice 7) |
| 10 | Multi-Tenancy | ✅ | State is keyed by shard, so tenants on a shard share its breaker; no tenant in any key; the tenant tag comes from the enricher (ADR-054 D4) |
| 11 | Module Isolation | ❌ | Shards are not module-scoped |
| 12 | Audit Trail | ❌ | Infrastructure state, logged and metered, not an audited change |

---

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|--------------|-------|--------|
| #4380 `Encina.Resilience` (project, `ResilienceErrorCodes`, retry, breaker and bulkhead option types) | Open, plan on a branch, choices pending | Blocks PR 1 onward |
| #728 meter holder and `MeteringEnricher` | Plan on main | Blocks PR 2 |
| #4007 OP-2 | Open | Ordering of EventId offsets |
| #4080, #4253, #3235 | Open | Advisable before: executor error code, message leak, all-shards-failed result |
| #2130 | Open | `RepositoryErrors` keeps `exception.Message` in the `Left` the guard passes through (choice 6); not planned here |
| #4589 | Open | Same message leak in other sharding errors, not planned here |
| #742 | Plan on main | Only under choice 5 option B |
| #5052 (health monitors of the nine relational providers) | Open | Only under choice 2 options B or C |

## Next Steps

1. Adversarial review of this plan.
2. The maintainer answers choices 1 to 5 and 10 to 14.
3. Brief PR 1 after #4380 has its option types.
