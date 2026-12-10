# Implementation Plan: Stream pipeline behaviors for caching, parallel processing and rate limiting

> **Issue**: [#354](https://github.com/dlrivada/Encina/issues/354)
> **Type**: Feature
> **Verified against**: origin/main `04ff8106a` (2026-12-10)
> **Complexity**: Medium (4 phases, 5 pull requests of at most 14 files each)
> **Estimated Scope**: about 550 lines of production code and 1,100 lines of tests and documentation

---

## Summary

`IStreamRequest<TItem>`, `IStreamRequestHandler<TRequest, TItem>`, `IStreamPipelineBehavior<TRequest, TItem>` and `IEncina.Stream` exist (`src/Encina/Abstractions/`, `src/Encina/Core/StreamDispatcher.cs`, `src/Encina/Pipeline/StreamPipelineBuilder.cs`), and handlers yield `Either<EncinaError, TItem>`. No package under `src/` ships a stream behavior.

This plan delivers the part of #354 that no other issue owns: bounded parallel processing of stream items, Either-aware aggregation helpers, caching of completed stream results and per-item rate limiting. It does not deliver:

| Part of the issue | Owner |
| --- | --- |
| Backpressure, buffering, `BackpressureStrategy` | #144 (plan on `main`) |
| Authorization, validation, audit and refusal for streams | #4897, #4927, #4928 |
| PII masking of streamed items | #1840 |
| Bidirectional streaming | #257 |
| Streaming documentation page | #903 (plan on `main`) |
| Declaring existing pipeline steps neutral for streams | #5002, #5003 |

Provider category: caching (8) for the stream cache, which sits over `ICacheProvider`. No database, lock, transport or validation provider code. Affected packages: `Encina`, `Encina.Caching`, `Encina.Resilience` (planned by #4380).

---

## Design Choices

<details>
<summary><strong>1. What this issue still owns (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Narrow to caching, rate limiting and parallel behaviors; buffering and backpressure stay in #144** | One issue tracks the stream behaviors; no duplicate design | The issue spans three packages and needs several pull requests |
| **B) Split into one issue per behavior and close this one** | Each behavior ships and is reviewed alone | Three more issues and plans |
| **C) Close it, keeping only what #144, #257, #903 and #4897 cover** | No further work | No parallel, cache or rate-limit behavior for streams |

### Chosen Option: **A — narrow the issue** (recommended, pending the maintainer)

### Rationale

- A wins when one issue should track the stream behaviors; the phases below are already independent pull requests, so B gains little. B wins when each behavior should be planned and closed on its own. C wins when no stream behavior beyond gates is needed for 1.0.
- **Class:** Dilemma

</details>

<details>
<summary><strong>2. Result caching of streams (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Cache the materialized items of a completed stream, with a maximum item count** | Repeated reference queries skip the source | Holds up to the limit in memory per live stream; items must serialize |
| **B) No stream caching** | No memory cost | Every enumeration hits the source |

### Chosen Option: **A — cache completed streams up to a limit** (recommended, pending the maintainer)

### Rationale

- A wins for small, repeated reference queries. B wins when streams are used because results do not fit in memory. Under A a stream is stored only when it completes, has no `Left`, is not cancelled and holds at most `MaxCachedItems` items; otherwise the items flow through and nothing is stored.
- **Class:** Dilemma

</details>

<details>
<summary><strong>3. A typed stream query interface (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) `IStreamQuery<TItem> : IStreamRequest<TItem>` as a marker with query intent, without `IQuery<IAsyncEnumerable<TItem>>`** | Behaviors can target stream queries | A new public type with no consumer until a behavior needs it |
| **B) The original shape inheriting `IQuery<IAsyncEnumerable<TItem>>`** | A stream query can also go through `Send` | One type with two dispatch routes; `Send` would return the enumerable outside the stream pipeline |
| **C) No new interface** | Nothing to maintain; the cache is selected by `[Cache]` | Stream queries and stream commands are not told apart |

### Chosen Option: **C — no new interface** (recommended, pending the maintainer)

### Rationale

- C wins while no behavior needs to tell them apart; the cache of Phase 3 is opt-in per type through `[Cache]`. A wins when a behavior must target stream queries only. B wins when a stream query must also be sent with `Send`.
- **Class:** Dilemma

</details>

<details>
<summary><strong>4. Emission order of parallel processing (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Source order** | Consumers can rely on ordering | A slow item blocks the ones behind it |
| **B) Completion order** | Best throughput | Ordering is lost |
| **C) Per registration, source order as default** | Both consumers served | One more option and two code paths to test |

### Chosen Option: **C — per registration, source order by default** (recommended, pending the maintainer)

### Rationale

- A wins when all consumers depend on order; B wins when items are independent and throughput matters; C wins when both exist in one application.
- **Class:** Dilemma

</details>

<details>
<summary><strong>5. Gates come before behaviors</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) The stream behaviors of this plan run inside the gates: the cache declares `[StreamCounterpart(typeof(QueryCachingPipelineBehavior<,>))]` and runs at `PipelineStage.Caching`, and any gate with no stream twin refuses the stream first** | A cached item is never served past authorization or tenancy | The cache is usable only for streams whose steps have stream twins, are neutral or are opted out |
| **B) Cache outside the gates** | Faster hits | Serves data to a caller the gate would deny |

### Chosen Option: **A — inside the gates**

### Rationale

- Option B breaks the fail-closed rule for security gates. The refusal at dispatch of #4927 (open pull request #5001) is the mechanism that keeps ungated streams from reaching any behavior.
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (compliance and security gates fail closed); #4897 option C (maintainer decisions of 2026-12-08) and #4927

</details>

<details>
<summary><strong>6. Backpressure and buffering</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Not designed here; #144 owns `BackpressureStrategy` and the bounded channel** | One design | A buffering behavior waits for #144 |
| **B) A `StreamBufferingPipelineBehavior` with its own channel** | Self-contained | A second backpressure model in the same library |

### Chosen Option: **A — owned by #144**

### Rationale

- The issue's own text and the merged #144 plan name that issue as the owner of the enum and channel. The parallel behavior uses a bounded `SemaphoreSlim` for its in-flight limit, which is concurrency control, not a buffering policy.
- **Class:** Settled
- **Settled by:** #144 and its plan `docs/plans/backpressure-channel-implementation-plan-144.md`; issue #354 implicit choice 4

</details>

<details>
<summary><strong>7. What the parallel behavior parallelizes</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) A per-item transform `IStreamItemTransformer<TRequest, TItem>` run by `ParallelStreamPipelineBehavior` with a maximum degree of parallelism** | Works inside the pipeline; typed per request | The application writes the transform as a class |
| **B) Read-ahead of the producer** | No new interface | That is buffering, owned by #144; no per-item work is parallelized |
| **C) A `SelectParallelAsync` extension on the returned stream, no behavior** | Smallest | Not part of the pipeline the issue asks for; no registration, no telemetry |

### Chosen Option: **A — per-item transformer** (recommended, pending the maintainer)

### Rationale

- A wins when the same per-item work must run for every caller of a stream; C wins when only some callers want it.
- **Class:** Dilemma

</details>

<details>
<summary><strong>8. Which rate-limiting core the stream limiter uses</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) The partitioned core of `Encina.Resilience` (request type by tenant, fail closed without tenant)** | One limiter in Encina | The behavior waits for #4380 and the core |
| **B) A second limiter in `Encina` over `System.Threading.RateLimiting`** | Ships now | A third hand-written limiter, which #2414 chose to remove |

### Chosen Option: **A — the shared core**

### Rationale

- ADR-055 R1 places the rate-limiting core in `Encina.Resilience` and decision D1 of #2414 chose one partitioned core.
- **Class:** Settled
- **Settled by:** ADR-055 R1; #2414 decision D1 (1a)

</details>

<details>
<summary><strong>9. A permit that is not available</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) Wait for a permit before yielding the next item (pacing)** | The stream slows and finishes; no data lost | A long wait looks like a hang; needs a cancellation and a queue limit |
| **B) Yield `Left` `encina.ratelimit.exceeded` and end the stream** | Visible, fast, ADR-062 `RateLimited` | A large stream is cut and must be resumed by the caller |

### Chosen Option: **A — pace, then end with the `Left` when the queue limit is exceeded** (recommended, pending the maintainer)

### Rationale

- A wins for export-style streams; B wins when callers are untrusted and must not hold a connection open. Under both a rejected permit is a coded `Left`, never a dropped item.
- **Class:** Dilemma

</details>

<details>
<summary><strong>10. How a stream cache key is built</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) A small `IStreamCacheKeyGenerator` (`GenerateStreamKey<TRequest, TItem>`) implemented by `DefaultCacheKeyGenerator`** | `ICacheKeyGenerator` stays constrained to `IRequest<TResponse>`; stream keys carry a `stream` segment | A second interface to register |
| **B) Add a method to `ICacheKeyGenerator`** | One interface | Every custom generator must implement it; the existing constraint does not fit streams |

### Chosen Option: **A — separate interface** (recommended, pending the maintainer)

### Rationale

- A wins while custom generators are written for request types; B wins when one custom generator must serve both.
- **Class:** Dilemma

</details>

<details>
<summary><strong>11. Aggregation helpers</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) None: `System.Linq.AsyncEnumerable` has `ToListAsync`, `Take`, `Skip`** | Nothing to maintain | A caller must unwrap `Either` items by hand |
| **B) One `CollectAsync` returning `Either<EncinaError, IReadOnlyList<TItem>>` where the first `Left` wins** | The one thing the framework cannot do | Stops reading at the first error, which a caller may not want |

### Chosen Option: **B — one Either-aware helper** (recommended, pending the maintainer)

### Rationale

- B wins when callers want all items or the first error; A wins when partial results are the point of the stream. The issue's acceptance criterion asks for aggregation helpers, so B is recommended.
- **Class:** Dilemma

</details>

<details>
<summary><strong>12. A transform that fails</strong></summary>

### Options Considered

| Option | Pros | Cons |
| --- | --- | --- |
| **A) The item is yielded as a `Left` (`encina.stream.transform_failed`, `ErrorCategory.Internal`) and the stream continues** | Matches the stream contract that errors travel as items | A caller that ignores `Left` items loses data silently |
| **B) Drop the item and log** | Clean output | Swallows an error |

### Chosen Option: **A — a Left item**

### Rationale

- The core contract yields failures as `Left` items (`IStreamRequest` remarks) and AGENTS.md forbids swallowing errors. A thrown `OperationCanceledException` from the caller token ends the stream and is not a `Left`.
- **Class:** Settled
- **Settled by:** AGENTS.md section 3 (errors are never swallowed); issue #354 implicit choice 2; `IStreamRequestHandler` contract

</details>

---

## Implementation Phases

### Phase 1: Parallel processing and the aggregation helper (pull requests 1 and 2)

<details>
<summary><strong>Tasks</strong></summary>

Pull request 1 (13 files), namespace `Encina.Streaming`, folder `src/Encina/Streaming/`:

1. `IStreamItemTransformer.cs`: `public interface IStreamItemTransformer<in TRequest, TItem> where TRequest : IStreamRequest<TItem>` with `ValueTask<Either<EncinaError, TItem>> TransformAsync(TItem item, TRequest request, IRequestContext context, CancellationToken cancellationToken)`.
2. `ParallelStreamOptions.cs`: `int MaxDegreeOfParallelism` (default 4, at least 1), `StreamEmissionOrder Order` (`Source` default, `Completion`), setters throw `ArgumentOutOfRangeException`.
3. `ParallelStreamPipelineBehavior.cs`: `sealed class ParallelStreamPipelineBehavior<TRequest, TItem> : IStreamPipelineBehavior<TRequest, TItem>`, constructor `(IStreamItemTransformer<TRequest, TItem> transformer, ParallelStreamOptions options, ILogger<ParallelStreamPipelineBehavior<TRequest, TItem>> logger)`; `[PipelineStage(PipelineStage.HandlerPreparation)]`; in-flight items bounded by a `SemaphoreSlim`; `Left` items pass through untransformed; a thrown transform becomes a `Left`.
4. `StreamingServiceCollectionExtensions.cs`: `AddEncinaParallelStreamProcessing<TRequest, TItem, TTransformer>(this IServiceCollection services, Action<ParallelStreamOptions>? configure = null)`, `TryAddEnumerable` on the stream behavior, `TryAddScoped` on the transformer.
5. `Diagnostics/ParallelStreamLog.cs` (`[LoggerMessage]`): 10090 transform failed (Warning, request type and error code), 10091 stream completed (Debug, count).
6. `src/Encina/Errors/EncinaErrorCodes.cs`: `StreamTransformFailed = "encina.stream.transform_failed"`.
7. `src/Encina/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.json`, `changelog.d/354-parallel-streams.added.md`, `src/Encina/README.md`.
8. Tests: `tests/Encina.UnitTests/Streaming/ParallelStreamPipelineBehaviorTests.cs` (both orders, bound, cancellation, failure, DI with `ValidateOnBuild` and `ValidateScopes`), `tests/Encina.GuardTests/Core/Streaming/ParallelStreamPipelineBehaviorGuardTests.cs` (constructor nulls, option ranges, null `services` in the registration), `tests/Encina.PropertyTests/Streaming/ParallelStreamPropertyTests.cs` (source order preserved for any degree).

Pull request 2 (7 files): `StreamAggregationExtensions.cs` (`public static async ValueTask<Either<EncinaError, IReadOnlyList<TItem>>> CollectAsync<TItem>(this IAsyncEnumerable<Either<EncinaError, TItem>> source, CancellationToken cancellationToken = default)`), PublicAPI line, manifest, changelog, unit, guard (`tests/Encina.GuardTests/Core/Streaming/StreamAggregationExtensionsGuardTests.cs`) and property tests.

Per-file targets: `ParallelStreamPipelineBehavior.cs` unit 95 (every branch is reachable with fake transformers), guard 25 (constructor and argument checks), property 60 (ordering invariant); `ParallelStreamOptions.cs` unit 100 and guard 60 (range checks); `StreamingServiceCollectionExtensions.cs` unit 100 and guard 70 (null services); `StreamAggregationExtensions.cs` unit 100, guard 40 (null source), property 80; interfaces and enums 0 (no executable lines).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina is pre-1.0, .NET 10 / C# 14, nullable, Railway Oriented Programming. Stream behaviors implement
IStreamPipelineBehavior<TRequest, TItem> (src/Encina/Abstractions/IStreamPipelineBehavior.cs); no package ships one.
Pull request #5001 (#4927) refuses a stream with a request pipeline step that has no stream twin, so merge it first.
TASK: Add IStreamItemTransformer, ParallelStreamOptions, ParallelStreamPipelineBehavior, its registration and logs, then
CollectAsync in a second pull request, as listed in Phase 1 of docs/plans/enhanced-streaming-implementation-plan-354.md.
KEY RULES: bounded parallelism; a failed transform is a Left item, never swallowed; the caller token ends the stream;
EventIds 10090-10091 inside EventIdRanges.Core (10086-10089 are claimed by #333); error codes only in logs.
REFERENCE FILES: src/Encina/Pipeline/StreamPipelineBuilder.cs, src/Encina/Core/StreamDispatcher.cs,
src/Encina/Errors/EncinaErrorCodes.cs, tests/Encina.UnitTests/Core
```

</details>

### Phase 2: Stream cache keys (pull request 3a)

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Caching/Abstractions/IStreamCacheKeyGenerator.cs`: `string GenerateStreamKey<TRequest, TItem>(TRequest request, IRequestContext context) where TRequest : IStreamRequest<TItem>`.
2. `src/Encina.Caching/KeyGeneration/DefaultCacheKeyGenerator.cs`: implement it, reusing the tenant and user segments of the request key (`{prefix}[:t:{tenant}][:u:{user}]:stream:{Type}:{hash}`); tenant and user are escaped with `CacheKeyRedactor.EscapeSegment`, so a tenant named `default` never collides with the tenant-less key.
3. PublicAPI, manifest, `changelog.d/354-stream-cache-keys.added.md`, unit, guard (`tests/Encina.GuardTests/Caching/DefaultCacheKeyGeneratorStreamGuardTests.cs`) and property tests (injectivity over tenant, user and request values).
4. Targets: `DefaultCacheKeyGenerator.cs` keeps its current manifest targets or higher; `IStreamCacheKeyGenerator.cs` 0 (interface).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Encina.Caching, issue #354 Phase 2. DefaultCacheKeyGenerator builds {prefix}:t:{tenant}:{Type}:{hash}.
TASK: Add IStreamCacheKeyGenerator and implement it in DefaultCacheKeyGenerator with a "stream" segment.
KEY RULES: tenant and user segments escaped; two tenant/key pairs never map to one key; register with TryAddSingleton.
REFERENCE FILES: src/Encina.Caching/KeyGeneration/DefaultCacheKeyGenerator.cs, src/Encina.Caching/ServiceCollectionExtensions.cs
```

</details>

### Phase 3: Stream result caching (pull requests 3b and 3c)

<details>
<summary><strong>Tasks</strong></summary>

Pull request 3b (13 files):

1. `src/Encina.Caching/Behaviors/StreamCachingPipelineBehavior.cs`: `sealed partial class StreamCachingPipelineBehavior<TRequest, TItem> : IStreamPipelineBehavior<TRequest, TItem>`, constructor `(ICacheProvider, IStreamCacheKeyGenerator, IOptions<CachingOptions>, ILogger<...>, MultiTenancyMarker? = null)`; active only for a type marked `[Cache]`; marked `[StreamCounterpart(typeof(QueryCachingPipelineBehavior<,>))]` and `[PipelineStage(PipelineStage.Caching)]`. Tenant missing with multi-tenancy on and `VaryByTenant`: bypass (no read, no write). `VaryByUser` rules and identity pinning as in `QueryCachingPipelineBehavior`. Stores `List<TItem>` only on a completed, error-free, uncancelled stream of at most `MaxCachedItems` items.
2. `CachingOptions.cs`: `EnableStreamCaching` (default false), `MaxCachedStreamItems` (default 1000, at least 1).
3. `ServiceCollectionExtensions.cs`: register the behavior and generator when `EnableStreamCaching`.
4. `Diagnostics/StreamCacheLog.cs`: 30650 hit (Debug), 30651 miss (Debug), 30652 stored (Debug), 30653 not stored because of limit or error (Debug), 30654 tenant missing bypass (Debug), 30655 provider error (Warning, `ForLogging()`).
5. `src/Encina/Diagnostics/EventIdRanges.cs` (`CachingStreaming = (30650, 30699)`), registry rows, `EncinaEventIdAllocationTests.cs`, both `PublicAPI.Unshipped.txt` files, manifest, changelog, unit and guard (`tests/Encina.GuardTests/Caching/StreamCachingPipelineBehaviorGuardTests.cs`) tests. `AddEncinaCaching` with query caching on registers an open-generic request behavior that applies to streams too, so this counterpart is also what keeps a cached application streaming after #4927.

Pull request 3c (about 8 files): contract test (`ICacheProvider`-based behavior, memory provider), one shared integration scenario in `tests/Encina.IntegrationTests/Caching/` run against `MemoryCacheProvider`, `HybridCacheProvider` and `RedisCacheProvider` (the last serves Redis, Valkey, Dragonfly, Garnet and KeyDB), and `src/Encina.Caching/README.md`. Memcached is not on `main`; #277 adds it and inherits the scenario.

Targets: `StreamCachingPipelineBehavior.cs` unit 95, guard 20, contract 75 (hit, miss, store); `CachingOptions.cs` unit 100, guard 30.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Encina.Caching, issue #354 Phase 3. QueryCachingPipelineBehavior shows the tenant and user bypass rules.
TASK: Add StreamCachingPipelineBehavior with its options, registration, logs, EventId range 30650-30699 and tests.
KEY RULES: never cache a stream with a Left, a cancelled stream or one over the limit; cache errors follow
ThrowOnCacheErrors; register the EventId range and allocation map entry before using ids; no keys in logs (redact).
REFERENCE FILES: src/Encina.Caching/Behaviors/QueryCachingPipelineBehavior.cs, src/Encina.Caching/KeyGeneration/CacheKeyRedactor.cs,
src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md
```

</details>

### Phase 4: Per-item rate limiting (pull request 4, after #4380)

<details>
<summary><strong>Tasks</strong></summary>

1. In `Encina.Resilience`: `StreamRateLimitingPipelineBehavior<TRequest, TItem>`, one permit per item from the partitioned core (request type by tenant, fail closed without tenant), `[PipelineStage(PipelineStage.Admission)]`, `[StreamCounterpart]` of the request admission behavior; `Left` with `encina.ratelimit.exceeded` (`RateLimited`) when the queue limit is exceeded (choice 9).
2. Options and registration beside the request rate limiter, PublicAPI, manifest, changelog, README, unit and guard (`tests/Encina.GuardTests/Resilience/StreamRateLimitingPipelineBehaviorGuardTests.cs`) tests, about 9 files. No new log ids: the core logs rejections.
3. Targets: the behavior unit 95, guard 20.
4. This pull request is not briefed until #4380 and the core exist; the names of the core types are taken from the merged code.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: issue #354 Phase 4. ADR-055 puts the rate-limiting core in Encina.Resilience (#4380 creates the package).
TASK: Add StreamRateLimitingPipelineBehavior taking one permit per item from that core.
KEY RULES: fail closed without a tenant; every rejection is a coded Left; no second limiter; wait or reject per choice 9.
REFERENCE FILES: docs/architecture/adr/055-resilience-family.md, docs/plans/resilience-foundation-implementation-plan-4380.md
```

</details>

---

## Research

### Standards and Specifications

| Standard | Relevance | Where |
| --- | --- | --- |
| ADR-001, ADR-006 | Failures are `Either` items | All behaviors |
| ADR-055 R1 | One rate-limiting core | Phase 4 |
| ADR-062 | Error categories of new codes | `Internal` for transform failure, `RateLimited` for the limit |
| ADR-054 D4 | Tenant tag only with multi-tenancy on | Stream spans |
| ADR-018 | Cross-cutting evaluation | Matrix below |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
| --- | --- | --- |
| `IStreamPipelineBehavior<,>` and `StreamPipelineBuilder` | `src/Encina/` | Behaviors of this plan |
| `PipelineStage` and the order resolver | `src/Encina/Pipeline/Ordering/` | Behavior order |
| `ICacheProvider`, `DefaultCacheKeyGenerator`, `CacheKeyRedactor` | `src/Encina.Caching/` | Phases 2 and 3 |
| `QueryCachingPipelineBehavior` | `src/Encina.Caching/Behaviors/` | Tenant and user rules |
| `EncinaDiagnostics.StartStreamActivity` | `src/Encina/Diagnostics/` | Stream span |
| `StreamCounterpartAttribute` | #5001 (open) | Lifts the refusal for twins |

### Event ID Allocation

| Package | Range | Notes |
| --- | --- | --- |
| `Encina` | 10090-10091 inside `Core` (10000-10099) | 10086-10089 are claimed by the #333 plan; 10092-10099 stay free |
| `Encina.Caching` | 30650-30699 `CachingStreaming`, ids 30650-30655 | First free slot after every claim in `docs/plans` and the open plan heads up to 30649; registry "Free from" is updated in that pull request |
| `Encina.Resilience` | none | The core logs rejections |

### Estimated File Count

| Category | Files | Notes |
| --- | --- | --- |
| Production, new | 11 | Streaming folder, caching behavior, keys, logs |
| Production, modified | 6 | Options, registrations, ids, codes |
| Tests | 14 | Unit, guard, property, contract, integration |
| Docs and metadata | 12 | PublicAPI, manifests, changelog, READMEs, registry |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, Railway Oriented Programming; stream handlers yield
Either<EncinaError, TItem>. No package ships a stream behavior yet.

IMPLEMENTATION OVERVIEW: PR1 parallel processing (Encina), PR2 CollectAsync, PR3a stream cache keys, PR3b stream
caching behavior, PR3c cache contract and integration tests, PR4 per-item rate limiting in Encina.Resilience.
Backpressure belongs to #144; stream gates belong to #4897; documentation page belongs to #903.

KEY PATTERNS: gates fail closed and run before behaviors; failures are Left items; tenant-qualified injective keys;
opt-in registration with TryAdd and a DI test with ValidateOnBuild and ValidateScopes; per-flag coverage targets.

REFERENCE FILES: src/Encina/Pipeline/StreamPipelineBuilder.cs, src/Encina.Caching/Behaviors/QueryCachingPipelineBehavior.cs,
src/Encina/Diagnostics/EventIdRanges.cs, docs/architecture/adr/055-resilience-family.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
| --- | --- | --- | --- |
| 1 | Caching | ✅ | Phase 3 over `ICacheProvider`, on all existing providers |
| 2 | OpenTelemetry | ✅ | The existing stream activity records item count; cache hit tag and tenant tag only with multi-tenancy |
| 3 | Structured Logging | ✅ | `[LoggerMessage]` in Core and `CachingStreaming`; codes and type names only |
| 4 | Health Checks | ❌ | Streams are in-process and hold no dependency of their own; cache health is the provider's |
| 5 | Validation | ❌ | Request validation of streams belongs to #4897 |
| 6 | Resilience | ✅ | Phase 4 rate limiting; stream retry is out of scope because a replay would duplicate yielded items |
| 7 | Distributed Locks | ❌ | No shared mutable state |
| 8 | Transactions | ❌ | Streams are reads |
| 9 | Idempotency | ❌ | Streams have no deduplication key |
| 10 | Multi-Tenancy | ✅ | Cache keys are tenant-qualified, bypass without tenant; rate limit partitions by tenant |
| 11 | Module Isolation | ❌ | Module behaviors for streams are #5003 |
| 12 | Audit Trail | ❌ | Stream audit belongs to #4897 |

## Prerequisites & Dependencies

| Item | Kind | Needed by |
| --- | --- | --- |
| #4927 (open pull request #5001) | Blocks | Phases 1 and 3 (stream counterparts, refusal) |
| #4380 and the rate-limiting core of ADR-055 R1 | Blocks | Phase 4 |
| #144 | Related | Backpressure |
| #277 | Related | Memcached joins the scenario |

## Next Steps

1. The maintainer answers D1 to D4 and the choices marked pending.
2. Merge #5001, then open pull request 1.
