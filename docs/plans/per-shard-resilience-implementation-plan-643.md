# Implementation Plan: Per-shard resilience (circuit breaker, retry, bulkhead, timeout)

> **Issue**: [#643](https://github.com/dlrivada/Encina/issues/643)
> **Type**: Feature (labels: `enhancement`, `area-resilience`, `area-sharding`, `needs-decision`)
> **Milestone**: v0.18.0 — Integration & Platform Capabilities
> **Prerequisite**: #4380 (`Encina.Resilience`), which does not exist in `src/` yet
> **Complexity**: High (9 pull requests, 10 database providers)

**Today** (`origin/main` 04ff8106a):

1. `ShardedQueryExecutor` (`src/Encina/Sharding/Execution/`) runs one delegate per shard with a global timeout and a parallelism semaphore. It turns an exception from the delegate into a `Left` with the code `ShardNotFound` (#4080) and `ex.Message` in the text (#4253).
2. Single-shard operations do not use the executor. In the eight `FunctionalShardedRepository*` classes, `GetByIdAsync`, `AddAsync`, `UpdateAsync` and `DeleteAsync` open the shard connection or context themselves.
3. `IShardedDatabaseHealthMonitor` is implemented only by MongoDB, so "integration with the health monitor" has no data on the nine relational providers.
4. `CachedShardedQueryExecutor` (`Encina.Caching`) replaces the executor registration and forwards `ExecuteAsync` to the inner executor.

---

## Summary

The plan adds one per-shard pipeline (circuit breaker, retry for reads, bulkhead, timeout) in `Encina.Resilience`, behind a small seam in core, and applies it to the shard executor (ADR-055 R7) and, under choice 4, to the single-shard operations of all ten database providers. A shard with an open circuit fails fast with a coded `Left`; data is never rerouted to another shard. Two health checks and two gauges complete it.

**Scope**: about 900 lines of production code and 2,200 of tests. **Affected packages**: `Encina` (core seam), `Encina.Resilience`, the eight provider packages that hold sharded repositories (ADO ×3, Dapper ×3, `Encina.EntityFrameworkCore`, `Encina.MongoDB`), `Encina.Messaging` (health checks). **Provider category**: database (10) for the repository seam and the integration tests; resilience for the pipeline.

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
| **A) Outcomes of the calls only** | Wins for one coherent, standard breaker that works on all 10 providers | A degraded shard is isolated only after calls fail |
| **B) The health monitor's results too** | Wins when a degraded shard must be isolated before traffic fails against it | Only MongoDB has a monitor today; probe noise trips the breaker |
| **C) Calls open the circuit; health results only change routing status** | Wins when probes are noisy | Needs routing status types and the nine missing monitors |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

Nine of the ten providers have no health monitor, so B and C would behave differently per provider until the monitors exist (follow-up issue file `sharded-health-monitor-relational.md`).

Class: Dilemma

</details>

<details>
<summary><strong>3. Public health-aware routing types (D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Add `IHealthAwareShardRouter` and `ShardHealthStatus` over the decorator** | Wins when applications must query shard state and routing must refuse before a connection is opened | A second public surface that repeats what an open circuit does; it must cover every `IShardRouter` member |
| **B) No router types; the pipeline refuses, telemetry and health checks report** | Wins for the smallest public surface | An application cannot ask the router which shards are excluded |

### Chosen Option: **B** (recommended, pending the maintainer)

### Rationale

An open circuit already fails fast before the connection is opened, because the pipeline wraps the opening. The health checks of Phase 8 need only a read-only state snapshot.

Class: Dilemma

</details>

<details>
<summary><strong>4. Which operations the per-shard pipeline covers (D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Only the shard executor** (scatter-gather and aggregations) | Wins when the smallest change matters; matches the wording of ADR-055 R7 | `GetByIdAsync` and the writes bypass the breaker and the bulkhead: a bad shard still takes their threads and connections |
| **B) Also a decorator of the sharded connection factories** | Wins when only connection failures matter | Covers opening, not the command; EF and MongoDB have no such factory in the same shape |
| **C) The executor and every single-shard repository operation call one per-shard guard** | Wins when "shard-3 must not affect the others" has to hold for all traffic | Eight repository classes and their registrations change |

### Chosen Option: **C** (recommended, pending the maintainer)

### Rationale

The issue's criteria (independent pipelines, per-shard bulkhead, retry per shard) are not met if the usual CRUD path skips them. The seam is a core interface, so provider packages do not reference `Encina.Resilience` and nothing runs unless the application registers it.

Class: Dilemma

</details>

<details>
<summary><strong>5. Which executor runs the shard pipeline</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An implementation of the core seam `IShardOperationGuard` in `Encina.Resilience`, with its own `ResiliencePipelineRegistry<ShardPipelineKey>`** | Wins when this issue must not wait for #742; it adds the bulkhead and the read/write distinction that shards need | A second small keyed executor beside #742's |
| **B) Reuse `IProviderResilience` of #742 with keys derived from the shard id** | Wins when #742 merges first and one executor is wanted | Waits on #742's pending choices; string keys must not collide with provider names; providers would need the resilience package |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

#742 is a plan with open choices. The strategies and their options still come from #4380 (one options model, ADR-055 R3), so nothing is written twice except the registry lookup.

Class: Dilemma

</details>

<details>
<summary><strong>6. A thrown database exception becomes a Left before the pipeline sees it</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The guard catches non-cancellation exceptions and returns a coded `Left` with the exception attached and a constant message** | The breaker and the retry see database faults; no text leaks | One more error code per outcome |
| **B) Let the exception propagate** | No conversion | The strategies of this package act on `Left` outcomes, so a `SqlException` would never open the circuit |

### Chosen Option: **A**

### Rationale

The executor already converts these exceptions, with a message that includes `ex.Message`. The guard does the same conversion without it. `IErrorClassifier.Classify(error, exception)` then decides transient or permanent. Codes: `encina.resilience.shard_unavailable` (transient, category `Unavailable`) and `encina.resilience.shard_operation_failed` (otherwise, `Internal`).

Class: Settled
Settled by: `AGENTS.md` section 3 (ROP, errors never swallowed, `EncinaError.Message`); ADR-062; #4253

</details>

<details>
<summary><strong>7. Only reads are retried</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The guard takes a `ShardOperationKind` (`Read`, `Write`); the retry strategy runs for reads only, breaker, bulkhead and timeout for both** | A write is never repeated | A transient write fault is returned to the caller |
| **B) Retry every operation** | Fewer visible faults | Duplicate inserts and double updates |

### Chosen Option: **A**

### Rationale

The executor is a query executor and its delegates are reads; `AddAsync`, `UpdateAsync` and `DeleteAsync` are writes and carry no idempotency key.

Class: Settled
Settled by: ADR-029 (a command is retried only when idempotent); ADR-055 R4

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

`ShardingCacheServiceCollectionExtensions` already replaces the executor descriptor in the same way. `AddEncinaShardResilience` throws an `InvalidOperationException` when it finds no executor, so a mis-ordered registration never runs unprotected. With caching, the cache decorator forwards to the inner executor, so a cache decision is unaffected.

Class: Settled
Settled by: ADR-055 R7 (decorators from `Encina.Resilience`); `AGENTS.md` section 3 (gates fail closed)

</details>

<details>
<summary><strong>9. One pipeline per shard id, no rerouting of keyed data</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Key `ShardPipelineKey(ShardId)` in a registry held by a singleton; an open circuit returns a `Left`** | A breaker per shard is a key; no static state; keys cannot collide with request types or providers | Two entity types that reuse a shard id share its breaker |
| **B) Route a refused operation to another shard** | The call succeeds | The data lives in the entity's shard; a write elsewhere corrupts it |

### Chosen Option: **A**

### Rationale

The shard id is the key that ADR-055 R7 names. State lives in the registry of the container (#2411), never in a static field. Applications that give two topologies the same shard ids share the breaker, and the guide says so.

Class: Settled
Settled by: ADR-055 R7; #643 (Alternatives Considered, item 5)

</details>

Settled in the issue and not repeated here: the engine is Polly v8 inside `Encina.Resilience` (ADR-055 R1, R7), the strategy order is ADR-055 R2, the instruments are Polly's enriched by Encina (R5), and the pipeline is off unless registered (`AGENTS.md` section 1). The SDK's own retry is disabled by the host where Encina retries (R7); the guide states it per provider.

---

## Implementation Phases

Prerequisites: #4380 pull requests that create the project, the retry, circuit breaker and bulkhead options and strategies and their rejection mappers. Every pull request stays within 15 files and 1500 changed lines and builds alone. `ShardResilienceOptions` reuses the retry, breaker and bulkhead option types of #4380.

### Phase 1: Core seam and options (PR 1, 10 files)

<details>
<summary>Tasks</summary>

1. `src/Encina/Sharding/Execution/IShardOperationGuard.cs`: `ValueTask<Either<EncinaError, T>> ExecuteAsync<T>(string shardId, ShardOperationKind kind, Func<CancellationToken, ValueTask<Either<EncinaError, T>>> operation, CancellationToken cancellationToken = default)`.
2. `src/Encina/Sharding/Execution/ShardOperationKind.cs`: `Read = 0`, `Write = 1`.
3. `src/Encina.Resilience/Sharding/ShardResilienceOptions.cs`: `Default` settings plus `ForShard(string shardId, ...)` overrides (retry, breaker, bulkhead with queue limit, `TimeSpan Timeout`). Defaults from the issue: breaker threshold 5, break 30 s, sampling 60 s; 3 retries, exponential with jitter; 10 concurrent, 20 queued; timeout 5 s.
4. `ShardResilienceOptionsValidator.cs` (`IValidateOptions<ShardResilienceOptions>`, run at startup).
5. Core and Resilience `PublicAPI.Unshipped.txt`, `Encina.json` and `Encina.Resilience.json` rows.
6. Tests: `ShardResilienceOptionsTests.cs` (unit: defaults, overrides, invalid values), `ShardResilienceOptionsGuardTests.cs` (guard: null or blank shard id, null configure).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina, .NET 10 / C# 14. #643, plan docs/plans/per-shard-resilience-implementation-plan-643.md. #4380 has created Encina.Resilience.
TASK: Add the core seam IShardOperationGuard and ShardOperationKind, ShardResilienceOptions and its validator, with unit and guard tests.
KEY RULES: XML docs with examples; options validated at startup; no activation switch; PublicAPI and manifest rows through mechanical-fixer; core takes no new package reference.
REFERENCE FILES: src/Encina/Sharding/Execution/IShardedQueryExecutor.cs; src/Encina.Resilience/ (options and validator of #4380); .github/coverage-manifest/Encina.json.
```

</details>

---

### Phase 2: The guard (PR 2, 13 files)

<details>
<summary>Tasks</summary>

1. `Sharding/ShardPipelineKey.cs` (internal record), `Sharding/ShardResilienceErrorCodes.cs`.
2. `Sharding/ShardOperationGuard.cs` (internal sealed, singleton): `ResiliencePipelineRegistry<ShardPipelineKey>`; per key, a read pipeline (bulkhead, timeout, retry, breaker, per ADR-055 R2) and a write pipeline without retry that shares the same breaker instance and bulkhead; exceptions become the coded `Left` of choice 6; `OperationCanceledException` from the caller's token propagates and counts nothing; Polly rejections map through the mappers of #4380 (`encina.circuitbreaker.open` `Unavailable`, `encina.timeout` `Timeout`, `encina.bulkhead.full` with the category #4380 gives it).
3. `Sharding/Diagnostics/ShardResilienceLogMessages.cs`: 3936 `ShardOperationRefused` (Warning: shard id, error code), 3937 `ShardOperationFaulted` (Warning: shard id, error code; the exception through `ForLogging()`). Circuit transitions and retry attempts are Polly telemetry (ADR-055 R5), not new messages.
4. `Sharding/ShardResilienceServiceCollectionExtensions.cs`: `AddEncinaShardResilience(Action<ShardResilienceOptions>? configure = null)`, `TryAddSingleton<IShardOperationGuard, ShardOperationGuard>()`, validator, `ValidateOnStart`, and the dependencies the guard resolves.
5. `PublicAPI.Unshipped.txt`, manifest.
6. Tests: `ShardOperationGuardTests.cs` (unit, `FakeTimeProvider`: breaker opens per shard only, half-open, retry only reads, bulkhead rejection, cancellation), `ShardResilienceRegistrationTests.cs` (`ValidateOnBuild`, `ValidateScopes`), `ShardOperationGuardGuardTests.cs`, `ShardOperationGuardContractTests.cs` (any `IShardOperationGuard` returns the operation's result unchanged on `Right`), `ShardResiliencePropertyTests.cs` (same outcome sequence gives the same circuit state; failures of one shard never change another), `Encina.PropertyTests.csproj` reference if #4380 did not add it.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: PR-1 merged. Polly v8 strategies and rejection mappers come from #4380.
TASK: Implement ShardOperationGuard, its error codes, logs and registration, with the tests of the plan.
KEY RULES: one registry per container, no static state; reads retried, writes never; caller cancellation propagates; constant error messages; EventIds 3936-3937 only (inside the registered Polly range; re-grep for claims first); no shard connection string or EncinaError.Message in logs; CRAP <= 10.
REFERENCE FILES: src/Encina.Resilience/ (compiler, retry and breaker factories of #4380); src/Encina/Recoverability/IErrorClassifier.cs; src/Encina/Sharding/Execution/ShardedQueryExecutor.cs.
```

</details>

---

### Phase 3: Executor decorator (PR 3, 9 files)

<details>
<summary>Tasks</summary>

1. `Sharding/ResilientShardedQueryExecutor.cs` (internal sealed): implements `IShardedQueryExecutor`; wraps each delegate as `(shardId, ct) => guard.ExecuteAsync(shardId, ShardOperationKind.Read, c => new ValueTask<...>(queryFactory(shardId, c)), ct).AsTask()`; `ExecuteAllAsync` delegates to the inner with the same wrapping.
2. `ShardResilienceServiceCollectionExtensions.cs` (modified): replace the `IShardedQueryExecutor` descriptor keeping its lifetime; throw `InvalidOperationException` when none exists.
3. `PublicAPI.Unshipped.txt`, manifest.
4. Tests: `ResilientShardedQueryExecutorTests.cs` (unit), its guard tests, the registration test (modified: order, missing executor), the contract test (modified), `ShardResilienceExecutorTests.cs` in `Encina.IntegrationTests` (in-process, real Polly: one shard open, partial results from the others).

With #4380 choice 4 unanswered the wrapper behaves the same, because it converts exceptions itself.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: PR-2 merged.
TASK: Add the executor decorator and its registration with the descriptor replacement.
KEY RULES: lifetime of the replaced descriptor is kept; no executor registered throws at registration; partial results and AllowPartialResults behave as before (#3235 is not changed here); no change to src/Encina.
REFERENCE FILES: src/Encina.Caching/Sharding/ShardingCacheServiceCollectionExtensions.cs (descriptor replacement); src/Encina/Sharding/Execution/ShardedQueryExecutor.cs.
```

</details>

---

### Phase 4: Repository seam, ADO.NET (PR 4, 14 files). Only under choice 4 option C

<details>
<summary>Tasks</summary>

1. `FunctionalShardedRepositoryADO.cs` of SqlServer, PostgreSQL and MySQL: optional constructor parameter `IShardOperationGuard? operationGuard = null` (last); `GetByIdAsync` as `Read`, `AddAsync`, `UpdateAsync`, `DeleteAsync` as `Write`, through one private helper that calls the operation directly when the guard is null. The helper includes the connection opening. Aggregations already go through the executor.
2. The three `ShardingServiceCollectionExtensions.cs`: pass `sp.GetService<IShardOperationGuard>()` (resolved at run time, so any registration order works).
3. Three `PublicAPI.Unshipped.txt`, three manifests, one unit test and one guard test for the three repositories.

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

### Phase 5: Repository seam, Dapper (PR 5, 14 files)

<details>
<summary>Tasks</summary>

1. The same change in the three `FunctionalShardedRepositoryDapper.cs`, their registrations, PublicAPI and manifests, with one unit and one guard test.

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

### Phase 6: Repository seam, EF Core and MongoDB (PR 6, 10 files)

<details>
<summary>Tasks</summary>

1. `FunctionalShardedRepositoryEF.cs` (one class for SqlServer, PostgreSQL and MySQL) and `FunctionalShardedRepositoryMongoDB.cs` (the application-level constructor; native sharding mode has no client-side shard id and is not guarded), their registrations, PublicAPI and manifests, one unit and one guard test.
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

### Phase 7: Real databases, load and benchmark (PR 7, 14 files)

<details>
<summary>Tasks</summary>

1. One integration test class per provider (ten files) under `tests/Encina.IntegrationTests/<Family>/<Database>/Sharding/`, each in its `[Collection("<Family>-<Database>")]`, plus one shared scenario file: a failing shard opens its circuit, the others keep working, reads retry, writes do not.
2. `tests/Encina.LoadTests`: concurrent traffic with one failing shard; healthy shards unaffected and the bulkhead bounded.
3. `tests/Encina.BenchmarkTests`: the pipeline lookup per shard, with `BenchmarkSwitcher`, and its project reference.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: PR-1 to PR-6 merged.
TASK: Add the ten integration classes, the shared scenario, the load test and the benchmark.
KEY RULES: shared collection fixtures only; ClearAllDataAsync in InitializeAsync; fake clock, no Thread.Sleep; materialize in benchmarks.
REFERENCE FILES: tests/Encina.IntegrationTests (Sharding tests of each provider and Collections.cs files); docs/testing/integration-tests.md.
```

</details>

---

### Phase 8: Health checks, state and gauges (PR 8, 15 files). Waits for the meter holder of #728

<details>
<summary>Tasks</summary>

1. `src/Encina/Sharding/Execution/IShardResilienceStateProvider.cs` with `ShardResilienceSnapshot` (shard id, circuit state, active, queued, `LastFailureAtUtc`) in the same file; core PublicAPI and `Encina.json`.
2. `Encina.Resilience`: the guard implements it; `ShardResilienceMetrics.cs` (observable gauges `encina.sharding.resilience.bulkhead_active_count`, `bulkhead_queued_count`, `healthy_shard_count`, tag `shard.id`, on the holder of #728); PublicAPI, manifest. The counters, histogram and span names of the issue that Polly already emits are not duplicated (ADR-055 R5).
3. `src/Encina.Messaging/Health/`: `ShardCircuitBreakerHealthCheck` (unhealthy when a circuit stays open longer than a threshold, degraded when half-open), `ShardBulkheadHealthCheck` (degraded above 80 % of the queue) and `ShardResilienceHealthCheckServiceCollectionExtensions.cs`, following `ShardCreationHealthCheck`; PublicAPI and manifest.
4. Tests: unit, guard and DI registration test (15 files in total).

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT: PR-2 merged; #728 has created the Encina.Resilience meter and enricher.
TASK: Add the state snapshot, gauges and two health checks.
KEY RULES: no duplicate Polly instruments; tag only shard.id on gauges (no tenant); health results carry codes and states, never error messages; time from TimeProvider.
REFERENCE FILES: src/Encina.Messaging/Health/ShardCreationHealthCheck.cs; docs/plans/resilience-telemetry-implementation-plan-728.md.
```

</details>

---

### Phase 9: Documentation and records (PR 9, 5 files)

<details>
<summary>Tasks</summary>

1. Via `docs-writer`: `docs/features/sharding-resilience.md` (configuration, reads and writes, per-provider SDK retry settings, bulkhead sizing), its line in `docs/features/index.md`, the `Encina.Resilience` README.
2. `changelog.d/643-per-shard-resilience.added.md`; `ROADMAP.md` if it lists the item.

</details>

<details>
<summary>Prompt for AI Agents — Phase 9</summary>

```text
CONTEXT: all production pull requests merged.
TASK: Write the guide, the README section and the changelog fragment.
KEY RULES: docs through docs-writer; no coverage figures typed by hand; every sample compiles; state that two topologies with equal shard ids share a breaker.
REFERENCE FILES: docs/features/database-resilience.md; docs/features/index.md.
```

</details>

---

### Per-file, per-flag targets

Set in the pull request that adds or touches the file, with its tests. Existing rows keep their values or rise; targets never go down.

| File | PR | unit | guard | integration | Justification |
|------|----|------|-------|-------------|---------------|
| `IShardOperationGuard.cs`, `ShardOperationKind.cs`, `IShardResilienceStateProvider.cs` | 1, 8 | 0 | 0 | 0 | Interfaces, enum and a record declaration with no executable logic |
| `ShardResilienceOptions.cs` | 1 | 95 | 40 | 0 | The builder's argument checks are most of what guard calls reach |
| `ShardResilienceOptionsValidator.cs` | 1 | 95 | 15 | 0 | One null check; the branches are unit behaviour |
| `ShardPipelineKey.cs`, `ShardResilienceErrorCodes.cs` | 2 | 0 | 0 | 0 | Record declaration and constants, no executable code |
| `ShardOperationGuard.cs` | 2 | 95 | 25 | 75 | Argument checks and one successful call; the strategy paths are unit and database behaviour |
| `ShardResilienceLogMessages.cs` | 2 | 0 | 0 | 0 | Source-generated, excluded from coverage |
| `ShardResilienceServiceCollectionExtensions.cs` | 2, 3 | 95 | 30 | 80 | Registration with `ValidateOnBuild` and the integration run |
| `ResilientShardedQueryExecutor.cs` | 3 | 95 | 30 | 80 | Guard reaches the constructor and null delegates |
| `ShardResilienceMetrics.cs` | 8 | 90 | 15 | 0 | Constructor check; the callbacks are unit behaviour |
| `Shard*HealthCheck.cs` and their registration | 8 | 95 | 30 | 0 | Constructor checks and one healthy result |
| The eight `FunctionalShardedRepository*` and their registrations | 4 to 6 | keep or raise the current manifest row | keep or raise (one null-guard call and one guarded call) | keep or raise (Phase 7 raises it) | Only a helper and one optional parameter are added |

---

## Research

### Standards and specifications

| Source | Relevance |
|--------|-----------|
| ADR-055 R1, R2, R3, R5, R7 | Package, order, options model, instruments, decorators keyed by shard id |
| ADR-029, ADR-050 | Retry safety, one retry layer |
| ADR-062 | Error categories |
| ADR-054 D4 | Tenant tag only when multi-tenancy is on |
| SPEC-000 DEC-009 | In 1.0 scope |
| Vitess tablet health, Polly circuit breaker | Comparable behaviour: fail fast per shard |

### Existing Encina infrastructure to leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `IShardedQueryExecutor` | `src/Encina/Sharding/Execution/` | Decorated |
| `FunctionalShardedRepository*` (8) | provider `Sharding/` folders | Seam for single-shard operations |
| Descriptor replacement | `src/Encina.Caching/Sharding/ShardingCacheServiceCollectionExtensions.cs` | Registration pattern |
| `IErrorClassifier` | `src/Encina/Recoverability/IErrorClassifier.cs` | Transient or permanent |
| `ShardCreationHealthCheck` | `src/Encina.Messaging/Health/` | Health check pattern |
| Strategy factories and options | `Encina.Resilience` (#4380) | Retry, breaker, bulkhead |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Resilience` (inside the registered `Polly` range 3900-3949) | 3936-3937 | 3922-3924 #740, 3925-3930 #4380, 3931-3933 the distributed limiter plan, 3934-3935 held by its alternative. No claim on 3936 or above in `docs/plans` on `origin/main` or the `docs/plan-*` branches (checked on 04ff8106a). `Encina.Resilience` is mapped to the range by #4380; no new range. If #4007 OP-2 moves the range to 60050-60099 first, the same offsets apply |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| New production files | 16 | core seam 3, Resilience 9, health 3, registration 1 |
| Modified production files | 16 | eight repositories, eight registrations |
| Tests | about 35 | unit, guard, contract, property, integration, load, benchmark |
| PublicAPI, manifests, docs, changelog | about 30 | across the 9 pull requests |

---

## Combined AI Agent Prompts

<details>
<summary>Full combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0. #643 adds per-shard resilience on Encina.Resilience (#4380, prerequisite). Read the maintainer's answers to choices 1 to 5 first.

IMPLEMENTATION OVERVIEW: (1) core seam and options; (2) the guard with a registry keyed by shard id; (3) executor decorator; (4-6) seam in the eight repositories of the ten providers; (7) database, load and benchmark tests; (8) state, gauges, health checks; (9) docs.

KEY PATTERNS: opt-in; reads retried, writes never; open circuit is a coded Left, no rerouting; exceptions converted without their message; cancellation propagates; no EncinaError.Message in logs or health results; EventIds 3936-3937; per-file targets of the plan.

REFERENCE FILES: src/Encina/Sharding/Execution/; src/Encina.ADO.SqlServer/Sharding/; src/Encina.Caching/Sharding/ShardingCacheServiceCollectionExtensions.cs; src/Encina.Messaging/Health/ShardCreationHealthCheck.cs.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Circuit state is in memory in the container; nothing to cache |
| 2 | OpenTelemetry | ✅ | Polly telemetry enriched by #728, plus the gauges of Phase 8 |
| 3 | Structured Logging | ✅ | 3936-3937, codes and shard id only |
| 4 | Health Checks | ✅ | Two checks in Phase 8 |
| 5 | Validation | ✅ | Options validated at startup |
| 6 | Resilience | ✅ | This is the feature |
| 7 | Distributed Locks | ❌ | Breaker state is per instance by design |
| 8 | Transactions | ❌ | Wraps single operations; no shard transaction is retried (writes are not retried) |
| 9 | Idempotency | ✅ | Only reads are retried (choice 7) |
| 10 | Multi-Tenancy | ✅ | Pipelines are keyed by shard, so tenants on a shard share its breaker; the tenant tag comes from the enricher (ADR-054 D4); routing already fails closed without a tenant |
| 11 | Module Isolation | ❌ | Shards are not module-scoped |
| 12 | Audit Trail | ❌ | Infrastructure state, logged and metered, not an audited change |

---

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|--------------|-------|--------|
| #4380 `Encina.Resilience` (project, retry, breaker, bulkhead strategies and rejection mappers) | Open, plan on a branch, choices pending | Blocks PR 2 onward; PR 1's options reuse its types |
| #728 meter and enricher | Plan on main | Blocks PR 8 |
| #4007 OP-2 | Open | Ordering of EventId offsets |
| #4080, #4253, #3235 | Open | Advisable before: executor error code, message leak, all-shards-failed result |
| #4589 | Open | Same message leak in other sharding errors, not planned here |
| #742 | Plan on main | Only under choice 5 option B |
| `sharded-health-monitor-relational.md` | Issue file | Only under choice 2 options B or C |

## Next Steps

1. Adversarial review of this plan.
2. The maintainer answers choices 1 to 5.
3. Brief PR 1 after #4380 creates the project.
