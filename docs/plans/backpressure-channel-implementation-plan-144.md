# Implementation Plan: Backpressure and flow control for streaming (`IBackpressureChannel<T>`)

> **Issue**: [#144](https://github.com/dlrivada/Encina/issues/144)
> **Type**: Feature (flow control, in-process; the issue is `status:approved` with `needs-decision`)
> **Complexity**: Medium-High (no provider code; 8 pull requests of 3 to 14 files, `Throttle` after #4380; the adopters are follow-up issues)
> **Estimated Scope**: ~600 lines of production code + ~1,300 lines of tests, manifests and documentation; about 70 file touches
> **Family**: msg-backpressure. Siblings are cited by issue number only: #131 (general backpressure controller, open, no plan on main), #153 (scheduler backpressure), #154 (scheduler rate limiting), #341 (notification fanout), #342 (query composition), #138 and #139 (load shedding and adaptive concurrency, plans on main), #4380 (`Encina.Resilience` foundation), #2414 (rate-limiting core decisions), #4392 (consumer-side flow control for transports), #903 (streaming documentation)

---

## Summary

### What exists today (read on 2026-12-02, `origin/main` `c95c29853`)

- `AddEncinaStreaming`, `IBackpressureChannel<T>`, `BackpressureStrategy` and `BoundedBackpressureChannel<T>` do not exist: `git grep -n "AddEncinaStreaming\|IBackpressure" -- src` finds nothing.
- Three places hand-roll a channel, each with its own full-buffer behavior and no metric:
  - `Encina.Cdc.Debezium`: `services.TryAddSingleton(sp => Channel.CreateBounded<JsonElement>(...))` with `FullMode = BoundedChannelFullMode.Wait` (`src/Encina.Cdc.Debezium/ServiceCollectionExtensions.cs:68-74`); the HTTP listener calls `TryWrite` and answers 503 when it fails (`DebeziumHttpListener.cs:196-199`).
  - `Encina.InMemory`: `InMemoryMessageBus` builds an unbounded channel when `UseUnboundedChannel` is set and otherwise a bounded one (`InMemoryMessageBus.cs:40-62`) from `EncinaInMemoryOptions.BoundedCapacity = 1000` and `FullMode` (`InMemoryFullMode` of `Wait`, `DropOldest`, `DropNewest`, `EncinaInMemoryOptions.cs:11,21,37`). `EnqueueAsync` calls `WriteAsync` and reports a drop as success.
  - `Encina.Cdc` sharding: `ShardedCdcConnector` creates `Channel.CreateUnbounded<Either<EncinaError, ShardedChangeEvent>>` (`src/Encina.Cdc/Sharding/ShardedCdcConnector.cs:89`): a third site the issue does not list, and the only one with no bound at all.
- Core streaming (`IStreamRequest<out TItem>`, `IStreamPipelineBehavior<TRequest, TItem>`, `src/Encina/Abstractions/`) is pull-based: a consumer that awaits each item already paces the producer, as the plan of #903 states. Backpressure matters only where a producer and a consumer are decoupled by a buffer.
- The health-check base class `EncinaHealthCheck` and `IEncinaHealthCheck` live in `Encina.Messaging` (`src/Encina.Messaging/Health/`); the ASP.NET Core registration extensions are in `src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs`. Core `Encina` has one `ActivitySource` named `Encina` (`src/Encina/Diagnostics/EncinaDiagnostics.cs`) and its EventIds are `Core = (10000, 10099)`.
- There is no rate-limiting core: ADR-055 R1 puts it in `Encina.Resilience`, which does not exist (#4380), and the plan of #740 states the partitioned core has no implementation issue. The `Throttle` strategy therefore cannot be built on it today.

### Corrections to the issue text

- **`Buffer` is not a strategy.** A bounded channel always buffers; "buffer up to a capacity, then apply the strategy named by the options" names the capacity plus a second strategy. The enum drops `Buffer` and mirrors what the BCL offers (Design Choice 6).
- **`Drop` hides two behaviors.** `BoundedChannelFullMode.DropNewest` evicts the newest item already buffered and accepts the write; `DropWrite` rejects the incoming item. `InMemoryFullMode.DropNewest` maps to the first. Both are listed so no adopter changes meaning.
- **`WriteAsync` returning `Unit` cannot say what happened** to a write under a drop strategy (Dilemma 3), and the interface has no `Complete`, so `ReadAllAsync` never ends.
- **`Throttle` consumes a core that does not exist**; it ships last (Dilemma 5).
- `ITenantContext` and `IModuleContext` do not exist (the real names are `ITenantProvider` and `IModuleExecutionContext`, and a request carries `IRequestContext.TenantId`).

### What this plan delivers

- In core `Encina` (`src/Encina/Streaming/`, namespace `Encina.Streaming`; package home is Dilemma 4): `BackpressureStrategy` (`Block`, `DropOldest`, `DropNewest`, `DropWrite`; `Throttle` in Phase 7, per Dilemma 5), `WriteOutcome`, `IBackpressureChannel<T>`, `BoundedBackpressureChannel<T>` with high and low watermarks and hysteresis, `BackpressureEventArgs`, a factory and a registry of live channels, `StreamingOptions` with a validator and `AddEncinaStreaming`.
- A saturation health check (`BackpressureChannelHealthCheck`, in `Encina.Messaging`, registered through `Encina.AspNetCore`), four instruments, one span on the slow path and `[LoggerMessage]` events in the new range `StreamingBackpressure` (12750-12759).
- Not delivered in code: the adopters (`Encina.InMemory`, `Encina.Cdc.Debezium` and `ShardedCdcConnector`). The issue names them as follow-up adopters with no code here, so Phase 6 only opens their issues.
- Not delivered: consumer-side flow control for message transports (#4392); per-tenant limits (#740); adaptive concurrency and load shedding (#139, #138); a controller over several channels (the part of #131 that Dilemma 2 leaves to that issue).
- Affected packages: `Encina`, `Encina.Messaging`, `Encina.AspNetCore`. Provider category: none (the database, cache, lock and validation matrices do not apply; `Encina.InMemory` is the one transport with a bounded buffer and is the first follow-up adopter).

---

## Design Choices

<details>
<summary><strong>1. Own abstraction or helpers over `Channel<T>` (Dilemma 1)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IBackpressureChannel<T>` and `BoundedBackpressureChannel<T>` as the issue proposes** | One tested hysteresis and one instrumented type for CDC, InMemory and applications; a seam for tests; the registry gives the health check something to read | Wraps a BCL type, a second public surface to maintain |
| **B) Extension methods and an options mapper over `Channel<T>`, only the watermark and metric layer added** | Smaller surface, callers keep BCL types | `Throttle`, the write outcome and watermark events need a wrapper anyway; no registry for the health check |

### Chosen Option: **A — own abstraction** (recommended, pending the maintainer)

### Rationale

- A wins when several packages need the same watermark and metric behavior (three adopters exist today); B wins when callers only need a bounded channel and one metric. The write outcome of Dilemma 3 and the registry the health check reads already need a wrapper, which is why A is recommended.

</details>

<details>
<summary><strong>2. Who owns the shared backpressure vocabulary (Dilemma 2)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One shared set of types in core, owned by the first issue implemented (#131 names `BackpressureLevel` and `BackpressureStrategy` with `DropNewest`, `DropOldest`, `Block`, `Throttle`, `Adaptive`; #153 names a state enum)** | One monitor and one dashboard for every producer | Forces channel fill, a controller's level and a backlog age into one enum; couples three packages |
| **B) Each feature keeps its own types in its own namespace** (`Encina.Streaming.BackpressureStrategy` here, `SchedulingBackpressureState` in #153) | Each type fits its domain; no cross-issue dependency; no name clash because the namespaces differ | Near-synonyms to document |

### Chosen Option: **B — own types per feature** (recommended, pending the maintainer)

### Rationale

- The domains differ (what to do when a buffer is full versus how old a backlog is), so a shared enum would carry members that mean nothing to one of the two. A wins when an application wants one backpressure signal across streaming and scheduling; if the maintainer chooses A, #131 owns the vocabulary and Phase 2 renames at one place (`BackpressureStrategy.cs`). An ADR is written only if A is chosen (ADR number assigned when the ADR pull request opens).

</details>

<details>
<summary><strong>3. What `WriteAsync` returns when an item is dropped (Dilemma 3)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Left` with a coded error for any drop** (adds a third code, `encina.backpressure.item_dropped`, whose ADR-062 category is chosen with this Dilemma; the closest rows are `Unavailable` and `RateLimited`) | The producer always knows an item was not accepted | `DropOldest` and `DropNewest` accept the write and evict another item, so a `Left` would be false for the item written; a policy drop reads as an error and adds noise for lossy feeds |
| **B) `Right` carrying `WriteOutcome` (`Written`, `WrittenDisplacingItem`, `Dropped`); `Left` only for a completed channel or cancellation** | Reports what happened to each write; a deliberate drop is not an error; cheap on the hot path | A caller that ignores the outcome loses items silently (the counter, the log and the event still record each drop) |

### Chosen Option: **B — `Either<EncinaError, WriteOutcome>`** (recommended, pending the maintainer)

### Rationale

- B wins when the stream is lossy by design (metrics, progress feeds) and when the strategy is `Block`, where nothing is dropped. A wins when a producer must be told about every loss, in which case the caller uses `Block`. This changes the interface of the issue from `Unit` to `WriteOutcome`.

</details>

<details>
<summary><strong>4. Package home of the channel and its registration (Dilemma 4)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Core `Encina`, namespace `Encina.Streaming`** | `Encina.InMemory`, `Encina.Cdc` and `Encina.Cdc.Debezium` already reference core, so no new dependency; the work can start now | Core grows a flow-control feature that not every application uses |
| **B) `Encina.Resilience` (ADR-055 R1, #4380; #138 and #139 land there)** | One home for admission, shedding and flow control; `Throttle` sits beside the rate-limiting core | Three adopters take a dependency on a package that does not exist yet; nothing can start before #4380 |

### Chosen Option: **A — core `Encina`** (recommended, pending the maintainer)

### Rationale

- A wins while the adopters are in-process packages and the work should not wait; B wins if backpressure is treated as one resilience capability with shedding and adaptive concurrency. Under B the range `StreamingBackpressure` moves to the `Encina.Resilience` assembly mapping and Phases 2 to 5 land in that package after #4380.

</details>

<details>
<summary><strong>5. Source of the `Throttle` strategy (Dilemma 5)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Wait for the rate-limiting core of ADR-055 R1 and #2414 D1, and add `Throttle` in Phase 7** | One limiter in Encina, as the maintainer decided on #2414 | `Throttle` ships after #4380 and the core's own implementation issue |
| **B) Build `Throttle` now on a `System.Threading.RateLimiting` limiter injected as a delegate** | Ships with the rest | A second limiter integration to migrate later, against the consolidation decision of #2414 |

### Chosen Option: **A — wait for the core** (recommended, pending the maintainer)

### Rationale

- A wins because three limiters already exist and #2414 chose to consolidate them; B wins if applications need throttling before the core lands. The enum member is added in Phase 7 together with its behavior, so no member exists without an implementation.

</details>

<details>
<summary><strong>6. Strategy members: mirror the BCL, drop `Buffer`</strong></summary>

**Class:** Trivial
**Settled by:** comparable products: `System.Threading.Channels` `BoundedChannelFullMode` (`Wait`, `DropNewest`, `DropOldest`, `DropWrite`) and the issue text of #144, whose `Buffer` member is the capacity plus a second strategy.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Block`, `DropOldest`, `DropNewest`, `DropWrite`, one member per BCL mode** (whether and when a `Throttle` member is added is Dilemma 5, not settled here) | No adopter changes meaning; `InMemoryFullMode` maps one to one | `DropNewest` evicts a buffered item, which surprises readers who expect "drop the new one"; the XML docs say so and point to `DropWrite` |
| **B) The issue's `Block`, `Drop`, `Buffer`, `Throttle` with the drop side as an option** | Matches the issue | `Buffer` is not a behavior; one member hides two |

### Chosen Option: **A — mirror the BCL**

### Rationale

- The adopters already use these exact semantics, so mirroring them makes the migration a rename.

</details>

<details>
<summary><strong>7. Telemetry names and the tenant tag</strong></summary>

**Class:** Settled
**Settled by:** ADR-054 D3 (meter name per package, instrument rules) and D4 (when multi-tenancy is on the tenant is a span attribute and a metric tag in every package, none when it is off or unresolved), with the shared helper owned by #2676 ("every package calls it instead of writing its own tag").

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Instruments on the core meter named `Encina`; no tenant tag written by this plan; the write-path instruments and the span call the helper of #2676 once it exists** | One rule and one tag key for all of Encina; no tag when there is no tenant | The tag arrives with #2676 if that has not landed |
| **B) This plan writes its own tenant tag now** | Tag from day one | A second tag implementation, which #2676 rules out |

### Chosen Option: **A — ADR-054 D4 through the helper of #2676**

### Rationale

- The helper tags only when a tenant is resolved, so a system write is never tagged or rejected. If the helper is merged before PR-3, PR-3 calls it on the counters, the histogram and the span; otherwise those call sites are part of the #2676 sweep. The depth gauge is observed outside any request and has no tenant. The instruments are four: the three of the issue, `encina.streaming.backpressure.events` (counter, tag `encina.streaming.backpressure.strategy`), `encina.streaming.channel.dropped` (counter, tag `encina.streaming.channel`) and `encina.streaming.channel.depth` (observable gauge, tag `encina.streaming.channel`), plus the wait duration histogram `encina.streaming.write.wait` in seconds; none ends in `_total`.

</details>

<details>
<summary><strong>8. Error codes and categories</strong></summary>

**Class:** Settled
**Settled by:** ADR-062 choice rules R2 (an invalid transition is `Conflict`; "Do not use `FailedPrecondition` before #3420") and R5 (a cancellation is `Cancelled`). This covers the two codes that exist under every option of Dilemma 3.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `encina.backpressure.channel_completed` is `Conflict` (a write or `Complete` on a completed channel is an invalid transition); `encina.backpressure.write_cancelled` is `Cancelled`** | Follows R2 and R5; no dependency on #3420 | `Conflict` shares its 409 with version conflicts |
| **B) Both `Internal`** | Nothing to choose | A completed channel is a caller sequencing fault, not a server fault; a cancellation counted as 500 breaks R5 |

### Chosen Option: **A — `Conflict` and `Cancelled`**

### Rationale

- A third code, `encina.backpressure.item_dropped`, exists only under Dilemma 3 option A, and its category belongs to that Dilemma. `encina.backpressure.throttle_unavailable` (`Unavailable`) exists only with the `Throttle` strategy (Dilemma 5). Options validation failures are not `EncinaError`: they surface at startup as `OptionsValidationException` (Phase 4), so they have no category.

</details>

<details>
<summary><strong>9. Hysteresis, events and registration</strong></summary>

**Class:** Trivial
**Settled by:** #144 (the "Configuration" section defines a high and a low watermark and an `OnBackpressure` event), AGENTS.md section 3 (a subscriber exception never escapes a producer or a background loop; registration completeness with `ValidateOnBuild` and `ValidateScopes`; `TimeProvider` by injection).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Backpressure engages when the fill ratio reaches `HighWaterMark` on a write and releases when it falls to `LowWaterMark` on a read; one event per transition; subscriber exceptions caught, logged by exception type, never rethrown; `AddEncinaStreaming` registers what it resolves, proven by a DI test (the registered set follows Dilemma 1: under its option A the open generic `IBackpressureChannel<>`, `IBackpressureChannelFactory` and the registry as singletons; under B the options, their validator and the mapper only)** | One event per crossing, no flapping; DI proven by a test | Per-write ratio check (an integer compare) |
| **B) Event on every write above the mark** | Simpler | Floods subscribers and the log under sustained load |

### Chosen Option: **A — one event per transition**

### Rationale

- The fill ratio is `reader.Count / capacity` (`Count` is available on a bounded channel). `TimeProvider` is used only for the wait duration histogram and, in Phase 7, the throttle delay.

</details>

---

## Implementation Phases

### Phase 1: EventId range (PR-1, 4 files)

> **Goal**: Register the block first (ADR-021); nothing else lands before it.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina/Diagnostics/EventIdRanges.cs`: `public static readonly (int Min, int Max) StreamingBackpressure = (12750, 12759);`.
2. `src/Encina/PublicAPI.Unshipped.txt`: the field line (through `mechanical-fixer`).
3. `docs/engineering/eventid-block-registry.md`: one row in "Registered ranges" (`StreamingBackpressure | 12750-12759 | Core and messaging | zone`) and one in "Blocks" (status `registered`, owner `msg-backpressure #144`), through `docs-writer`.
4. `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`: add `nameof(EventIdRanges.StreamingBackpressure)` to the `["Encina"]` entry. Run `EventIdRegistryAgreementTests` and `EncinaEventIdAllocationTests`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```
CONTEXT:
- Issue #144, plan docs/plans/backpressure-channel-implementation-plan-144.md. Block 12750-12799 belongs to the msg-backpressure family: #144 12750-12759, #153 and #154 12760-12779, #341 12780-12789, #342 12790-12799. Re-read docs/engineering/eventid-block-registry.md first; if the slot was taken meanwhile, take the next free 50 slot and say so in the PR.

TASK:
Register EventIdRanges.StreamingBackpressure = (12750, 12759) and map it to the Encina assembly. No LoggerMessage is added in this PR.

KEY RULES:
- Range first, ids later; ids are packed from 12750 without gaps.
- PublicAPI.Unshipped.txt and the registry page are edited by their specialists.

REFERENCE FILES:
- src/Encina/Diagnostics/EventIdRanges.cs
- tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
- docs/engineering/eventid-block-registry.md
```

</details>

### Phase 2: Contract and engine (PR-2, 13 files)

> **Goal**: The channel with `Block`, `DropOldest`, `DropNewest` and `DropWrite`, no telemetry yet.

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** in `src/Encina/Streaming/`: `BackpressureStrategy.cs` (enum), `WriteOutcome.cs` (enum), `BackpressureEventArgs.cs` (`sealed record BackpressureEventArgs(int CurrentCount, int Capacity, BackpressureStrategy AppliedStrategy, bool Engaged)`), `IBackpressureChannel.cs` (`ValueTask<Either<EncinaError, WriteOutcome>> WriteAsync(T item, CancellationToken cancellationToken = default)`, `IAsyncEnumerable<T> ReadAllAsync(CancellationToken)`, `Either<EncinaError, Unit> Complete()`, `CurrentCount`, `Capacity`, `Strategy`, `event Action<BackpressureEventArgs>? OnBackpressure`), `BackpressureChannelOptions.cs` (`Name`, `Capacity`, `Strategy`, `HighWaterMark`, `LowWaterMark`), `BackpressureErrorCodes.cs` (the codes of Design Choice 8: `Conflict` for a completed channel, `Cancelled` for a cancelled wait; created with `EncinaErrors.Create(code, category, message)` and constant messages), `BoundedBackpressureChannel.cs`.
2. `BoundedBackpressureChannel<T>(BackpressureChannelOptions options, ILogger? logger = null, TimeProvider? timeProvider = null)`: builds `Channel.CreateBounded<T>` with `itemDropped`; `WriteAsync` tries `TryWrite` first (the `itemDropped` callback runs synchronously there, which gives the per-write outcome) and awaits `Writer.WriteAsync` only under `Block`; a completed writer returns `Left(encina.backpressure.channel_completed)`, a cancelled wait `Left(encina.backpressure.write_cancelled)`; watermark hysteresis on write and read; subscriber exceptions caught and counted.
3. `src/Encina/PublicAPI.Unshipped.txt` (through `mechanical-fixer`), `.github/coverage-manifest/Encina.json` entries (through `mechanical-fixer`).
4. Tests (new), so every target of the channel lands with it: `tests/Encina.UnitTests/Streaming/BoundedBackpressureChannelTests.cs` (each strategy and outcome, hysteresis once per crossing, completion, cancellation, subscriber throws and the producer is unaffected), `tests/Encina.GuardTests/Streaming/BoundedBackpressureChannelGuardTests.cs` (constructor null and range checks, `WriteAsync(null)` for reference types), `tests/Encina.PropertyTests/Streaming/BackpressureChannelProperties.cs` (count never exceeds capacity; `Block` loses nothing; FIFO under `Block`; `DropWrite` loses exactly the overflow) and `tests/Encina.ContractTests/Streaming/BackpressureChannelContractTests.cs` (the real channel per strategy keeps the interface contract).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```
CONTEXT:
- Issue #144, plan docs/plans/backpressure-channel-implementation-plan-144.md. Dilemmas 1 to 5 are recommended, pending the maintainer: build the recommended option and keep the type names in one file each so a change is local.
- Encina is pre-1.0: no compatibility shims, no [Obsolete].

TASK:
Create the types listed in Phase 2 and the unit, guard, property and contract tests.

KEY RULES:
- Either<EncinaError, T> on WriteAsync and Complete; no exception for business outcomes; OperationCanceledException from the token becomes Left(write_cancelled).
- A subscriber exception never escapes WriteAsync or ReadAllAsync; log by exception type with ForLogging(), never by message.
- No DateTime.UtcNow; no EncinaError.Message in logs or tags.

REFERENCE FILES:
- src/Encina.InMemory/InMemoryMessageBus.cs
- src/Encina.Cdc.Debezium/DebeziumHttpListener.cs
- src/Encina/Errors/ErrorCategory.cs
- tests/Encina.GuardTests/Messaging/Scheduling/ScheduledMessageProcessorGuardTests.cs
```

</details>

### Phase 3: Registry and observability (PR-3, 10 files)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** the registry first, because the depth gauge reads it: `IBackpressureChannelRegistry.cs` (`IReadOnlyCollection<BackpressureChannelStatus> GetStatuses()`), `BackpressureChannelRegistry.cs` (live channels; channels add and remove themselves through an internal method; it owns one `Meter("Encina")` with one `ObservableGauge` `encina.streaming.channel.depth`, whose callback reads the statuses and sums channels that share a name, and it disposes that meter) and `BackpressureChannelStatus.cs` (record: name, count, capacity, engaged). No instrument is created per channel: an instrument cannot be removed from a live `Meter`.
2. **Create** `src/Encina/Streaming/BackpressureDiagnostics.cs` (internal: the two counters and the histogram of Design Choice 7 on a static `Meter("Encina")`, the slow-path span `encina.streaming.write` on the `Encina` source, started only when `HasListeners()` and only when a write waited), `src/Encina/Streaming/BackpressureLog.cs` (`[LoggerMessage]`, ids 12750 backpressure engaged, 12751 released, 12752 item dropped, 12753 subscriber failed, 12754 write waited, 12755 channel completed; by strategy, channel name and count only).
3. **Modify** `BoundedBackpressureChannel.cs` to call both; its constructor gains an optional `BackpressureChannelRegistry? registry = null` (a channel built without one has no depth measurement). Instrument names without `_total`.
4. Tests (new): `tests/Encina.UnitTests/Streaming/BackpressureDiagnosticsTests.cs` (a `MeterListener` asserts the counters, the single gauge and the tags, no item content in any tag), `tests/Encina.UnitTests/Streaming/BackpressureChannelRegistryTests.cs` (add, remove on completion, same-name sum).
5. `.github/coverage-manifest/Encina.json` and `src/Encina/PublicAPI.Unshipped.txt` (through `mechanical-fixer`).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```
CONTEXT:
- Issue #144, plan docs/plans/backpressure-channel-implementation-plan-144.md, Phase 3. Range StreamingBackpressure (12750-12759) is registered by Phase 1.

TASK:
Add the registry (with the one depth gauge), BackpressureDiagnostics and BackpressureLog, wire them into the channel, and add the unit tests.

KEY RULES:
- Ids 12750-12755 only, packed; ADR-054: lowercase dotted names, no _total, durations in seconds with unit s.
- One gauge per registry, never one per channel.
- No own tenant tag (Design Choice 7); call the helper of #2676 if it is merged; never tag with item content.
- Tests instantiate the real channel and registry.

REFERENCE FILES:
- src/Encina.Messaging/Diagnostics/SchedulingProcessorMetrics.cs
- src/Encina.Messaging/Diagnostics/SchedulingProcessorLog.cs
- tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

### Phase 4: Options, factory and registration (PR-4, 14 files)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `StreamingOptions.cs` (`DefaultStrategy = Block`, `DefaultCapacity = 1000`, `HighWaterMark = 0.8`, `LowWaterMark = 0.5`; the values are the issue's and the capacity equals the `EncinaInMemoryOptions.BoundedCapacity` default), `StreamingOptionsValidator.cs` (`IValidateOptions<StreamingOptions>`: capacity above 0, both marks in (0, 1], `LowWaterMark < HighWaterMark`), `IBackpressureChannelFactory.cs` and `BackpressureChannelFactory.cs` (`Create<T>(string name, Action<BackpressureChannelOptions>? configure = null)`, registers the channel in the registry and removes it on `Complete`), `DefaultBackpressureChannel.cs` (internal sealed `DefaultBackpressureChannel<T>`, the open-generic implementation built from `IOptions<StreamingOptions>` and the registry), `StreamingServiceCollectionExtensions.cs` (`AddEncinaStreaming(this IServiceCollection, Action<StreamingOptions>? configure = null)`: `AddOptions<StreamingOptions>().ValidateOnStart()`, the validator through `TryAddEnumerable`, `TryAddSingleton` of the factory and of the Phase 3 registry (also as `IBackpressureChannelRegistry`), `TryAddSingleton(typeof(IBackpressureChannel<>), typeof(DefaultBackpressureChannel<>))`).
2. Tests (new): `tests/Encina.UnitTests/Streaming/StreamingRegistrationTests.cs` (builds the provider with `ValidateOnBuild` and `ValidateScopes`, resolves the open generic and the factory; an invalid option fails `ValidateOnStart`), `tests/Encina.UnitTests/Streaming/StreamingOptionsValidatorTests.cs`, `tests/Encina.UnitTests/Streaming/BackpressureChannelFactoryTests.cs`, `tests/Encina.GuardTests/Streaming/StreamingRegistrationGuardTests.cs`, `tests/Encina.GuardTests/Streaming/StreamingOptionsValidatorGuardTests.cs` (`Validate` with null options), `tests/Encina.GuardTests/Streaming/BackpressureChannelFactoryGuardTests.cs` (factory and `DefaultBackpressureChannel<T>` constructor and `Create` argument checks).
3. `PublicAPI.Unshipped.txt` and `Encina.json` through `mechanical-fixer`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```
CONTEXT:
- Issue #144, plan Phase 4. Nothing is registered unless AddEncinaStreaming is called.

TASK:
Create the options, validator, factory, default channel and AddEncinaStreaming, with the registration, validator, factory and guard tests.

KEY RULES:
- Registration completeness: every option type and dependency the services resolve is registered; prove it with ValidateOnBuild and ValidateScopes.
- The registry and factory are singletons and never hold a scoped service; channel names are caller-supplied constants, never tenant or user data.
- TryAdd* so an application's own registration wins.

REFERENCE FILES:
- src/Encina.Cdc.Debezium/ServiceCollectionExtensions.cs
- src/Encina.Cdc.Debezium/DebeziumCdcOptionsValidator.cs
- tests/Encina.UnitTests (any existing registration test that uses ValidateOnBuild)
```

</details>

### Phase 5: Saturation health check (PR-5, 11 files)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Messaging/Health/BackpressureChannelHealthCheck.cs` (`EncinaHealthCheck`, name `encina-streaming`, constructor `(IBackpressureChannelRegistry registry, BackpressureChannelHealthCheckOptions? options = null)`; degraded when any channel is engaged, never unhealthy; data lists channel names and counts only) and `src/Encina.Messaging/Health/BackpressureChannelHealthCheckOptions.cs` (name and tags, the shape of the other health check options).
2. **Modify** `src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs`: `AddEncinaStreaming(this IHealthChecksBuilder, ...)`, the same shape as `AddEncinaScheduling`.
3. `PublicAPI.Unshipped.txt` of `Encina.Messaging` and `Encina.AspNetCore`, `Encina.Messaging.json` and `Encina.AspNetCore.json`, through `mechanical-fixer`.
4. Tests (new): `tests/Encina.UnitTests/Messaging/Health/BackpressureChannelHealthCheckTests.cs`, `tests/Encina.GuardTests/Messaging/Health/BackpressureChannelHealthCheckGuardTests.cs`, one case in `tests/Encina.UnitTests/AspNetCore/Health/HealthCheckBuilderExtensionsTests.cs` and one null-builder case in `tests/Encina.GuardTests/AspNetCore/AspNetCoreGuardTests.cs`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```
CONTEXT:
- Issue #144, plan Phase 5. The check reads the singleton registry; it takes no scoped service.

TASK:
Add the health check and its registration extension.

KEY RULES:
- DefaultName const and static Tags array; the check never reports an item or an error message.
- An application that never calls AddEncinaStreaming gets no check (opt-in).

REFERENCE FILES:
- src/Encina.Messaging/Health/SchedulingHealthCheck.cs
- src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs
- tests/Encina.UnitTests/Messaging/Health/SchedulingHealthCheckTests.cs
```

</details>

### Phase 6: Adopter follow-up issues (no code, no pull request)

<details>
<summary><strong>Tasks</strong></summary>

The issue names the adopters as follow-ups with no code here, and its criterion is that the first adopter issues are opened. After PR-4 merges, the orchestrator opens one issue per package with the `open-issue` skill and links them from #144; #144 is not closed before that. Each issue carries these facts, read on `origin/main` `c95c29853`:

| Follow-up | Facts the issue must carry |
|-----------|----------------------------|
| `Encina.InMemory` | `InMemoryFullMode` maps one to one to `BackpressureStrategy`. `EnqueueAsync` reports a drop as success, and changing its result also changes `IInMemoryMessageBus.cs`. `tests/Encina.NBomber` sets `UseUnboundedChannel`, which a bounded-only channel cannot express: removing it or keeping an unbounded path is a choice for that issue. |
| `Encina.Cdc.Debezium` | `DebeziumCdcConnector` takes `Channel<JsonElement>` in its constructor and reads it, so it changes together with `DebeziumHttpListener` and the registration. The listener keeps answering 503 when the buffer is full. |
| `Encina.Cdc` | `ShardedCdcConnector` uses `Channel.CreateUnbounded`; a bounded `Block` channel needs a capacity option and an `AddEncinaStreaming` call in the Cdc registration. It changes behavior: a producer starts to wait. This site is not in the issue's list. |

Each follow-up owns its file list, per-file targets, integration tests and registration test.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```
CONTEXT:
- Issue #144, plan Phase 6. No code and no pull request in this phase; AddEncinaStreaming exists (PR-4 merged).

TASK:
Write one follow-up issue file per adopter (Encina.InMemory, Encina.Cdc.Debezium, Encina.Cdc) with the facts of the Phase 6 table, for the orchestrator to open.

KEY RULES:
- Use the issue template headers verbatim; verify every file and line on origin/main again.
- A choice between alternatives (the unbounded option of InMemory) stays a Dilemma in the issue.

REFERENCE FILES:
- src/Encina.InMemory/InMemoryMessageBus.cs
- src/Encina.Cdc.Debezium/DebeziumCdcConnector.cs
- src/Encina.Cdc/Sharding/ShardedCdcConnector.cs
```

</details>

### Phase 7: `Throttle` strategy (PR-6, 10 files, after #4380 and the rate-limiting core)

<details>
<summary><strong>Tasks</strong></summary>

1. Add `Throttle` to `BackpressureStrategy.cs`; add `BackpressureThrottle.cs` consuming the limiter contract of the core in `Encina.Resilience` (the contract name is fixed by the core's issue); the delay is awaited with `Task.Delay(delay, timeProvider, ct)`; ids 12756 write throttled and 12757 limiter unavailable (a failing limiter returns `Left(encina.backpressure.throttle_unavailable)`, category `Unavailable`, never admits unthrottled).
2. `Encina.Resilience` becomes a reference of core only through the optional seam: the throttle limiter is an optional constructor argument of `BoundedBackpressureChannel<T>`, so core takes no package dependency (the seam lives in core, the adapter in `Encina.Resilience`).
3. Tests: `tests/Encina.UnitTests/Streaming/BackpressureThrottleTests.cs` (`FakeTimeProvider`), `tests/Encina.GuardTests/Streaming/BackpressureThrottleGuardTests.cs`, `tests/Encina.PropertyTests/Streaming/BackpressureThrottleProperties.cs` (throttled writes never exceed the rate); manifest and `PublicAPI` edits.
4. The 10 files: `BackpressureStrategy.cs`, `BackpressureThrottle.cs`, `BoundedBackpressureChannel.cs`, `BackpressureLog.cs`, `BackpressureErrorCodes.cs`, the three test files, `Encina.json`, `PublicAPI.Unshipped.txt`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```
CONTEXT:
- Issue #144, plan Phase 7. Start only when the rate-limiting core exists (#4380 and the core issue).

TASK:
Add the Throttle strategy over the limiter contract of the core.

KEY RULES:
- No second limiter implementation in this repository; fail closed when the limiter is unavailable.
- Time comes from the injected TimeProvider.

REFERENCE FILES:
- docs/architecture/adr/055-resilience-family.md
- docs/plans/resilience-foundation-implementation-plan-4380.md
```

</details>

### Phase 8: Load, benchmark, integration justification and documentation (PR-7 tests, 3 files; PR-8 documentation, 4 files)

<details>
<summary><strong>Tasks</strong></summary>

1. **PR-7**: `tests/Encina.LoadTests/Streaming/BackpressureChannelLoadTests.cs` (many producers, one slow consumer; the count never exceeds capacity; run locally with `DOTNET_JitObjectStackAllocationConditionalEscape=0`), `tests/Encina.BenchmarkTests/Encina.Benchmarks/Streaming/BackpressureChannelBenchmarks.cs` (write and read against a raw `Channel<T>`, `BenchmarkSwitcher`), `tests/Encina.IntegrationTests/Streaming/BackpressureChannel.md` (justification: in-process, no database or external service; the follow-up adopters carry their own integration tests).
2. **PR-8** (through `docs-writer` and `mechanical-fixer`): `docs/features/streaming-backpressure.md` (choosing a strategy and a capacity; coordinate with #903), the `Encina` README, `docs/INVENTORY.md`, `changelog.d/144-streaming-backpressure-channel.added.md`, `ROADMAP.md` if the milestone changes; an ADR only if Dilemma 2 option A or Dilemma 4 option B is chosen (ADR number assigned when the ADR pull request opens).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 8</strong></summary>

```
CONTEXT:
- Issue #144, plan Phase 8. Load tests are excluded from standard CI; benchmarks use BenchmarkSwitcher, never BenchmarkRunner.Run.

TASK:
Add the load test, the benchmark, the justification file and the documentation listed in Phase 8.

KEY RULES:
- The justification file follows the AGENTS.md section 9 template (Status, Justification, Adequate Coverage, Recommended Alternative, Related Files, Date, Issue).
- No coverage figure is typed by hand in documentation; cite covref markers.

REFERENCE FILES:
- tests/Encina.LoadTests (an existing messaging load test)
- docs/plans/streaming-docs-implementation-plan-903.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Requirement | Key Details |
|----------|-------------|-------------|
| `System.Threading.Channels` (`BoundedChannelFullMode`, `Channel.CreateBounded` with `itemDropped`) | The engine and the strategy vocabulary | `Wait`, `DropNewest`, `DropOldest`, `DropWrite`; `Reader.Count` on bounded channels |
| Reactive Streams, Akka Streams backpressure | Industry comparison | Demand signalling; a bounded buffer with a stated overflow rule |
| ADR-001, ADR-006, ADR-064 | Either-based errors | `Either<EncinaError, WriteOutcome>`; no exception for business outcomes |
| ADR-062 | Error categories | `Conflict` (R2), `Cancelled` (R5) (Design Choice 8) |
| ADR-054 D3, D4 | Names, tenant tag | Meter `Encina`; tenant tag through the helper of #2676 (Design Choice 7) |
| ADR-055 R1 | Rate-limiting core | `Throttle` waits for it (Dilemma 5) |
| ADR-021 | EventId ranges | Range `StreamingBackpressure` registered first |
| AGENTS.md section 3 | Background loops, `TimeProvider`, registration completeness | Subscriber exceptions contained; DI test |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|----------------------|
| `InMemoryMessageBus`, `EncinaInMemoryOptions` | `src/Encina.InMemory/` | Follow-up adopter (Phase 6); the strategy vocabulary mirrors `InMemoryFullMode` |
| Debezium channel and `DebeziumHttpListener` | `src/Encina.Cdc.Debezium/` | Follow-up adopter; keeps the 503 |
| `ShardedCdcConnector` | `src/Encina.Cdc/Sharding/` | Follow-up adopter; the unbounded channel |
| `EncinaHealthCheck`, `HealthCheckBuilderExtensions` | `src/Encina.Messaging/Health/`, `src/Encina.AspNetCore/Health/` | Saturation check and its registration |
| `EncinaErrors.Create`, `ErrorCategory` | `src/Encina/Errors/` | The error codes of Design Choice 8 |
| `EventIdRanges`, `EncinaEventIdAllocationTests` | `src/Encina/Diagnostics/`, `tests/Encina.UnitTests/Testing/Architecture/` | Range and mapping |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina` (`StreamingBackpressure`, new) | 12750-12759 | Ids 12750-12755 in Phase 3, 12756-12757 in Phase 7, 12758-12759 spare. The block 12750-12799 is the first free slot after the claims of the plans on main through 12749 (the temporal, durable-execution, actor and consistency families); 12800-12899 belongs to the schema-registry family. Sibling claims in the block: #153 and #154 12760-12779, #341 12780-12789, #342 12790-12799 |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production, new | 22 | 20 in `src/Encina/Streaming/` (the files of Phases 2 to 4 and 7), the health check and `BackpressureChannelHealthCheckOptions` in `Encina.Messaging` |
| Production, edited | 2 | `EventIdRanges.cs`, `HealthCheckBuilderExtensions.cs` |
| Tests | 24 | Unit, guard, property, contract, load, benchmark and the integration justification, as listed per phase |
| Manifests and PublicAPI | 15 | `Encina.json`, `Encina.Messaging.json`, `Encina.AspNetCore.json` and the matching PublicAPI files, over several PRs |
| Documentation and changelog | 5 | Feature page, README, INVENTORY, fragment, registry page |
| **Total** | **about 70 touches** | 8 pull requests of 4, 13, 10, 14, 11, 10, 3 and 4 files, each at most 15 files and 1500 lines |

### Per-file coverage targets

Every target lands in the pull request that carries the file's tests. A non-zero guard target names its guard test.

| File | PR | Unit | Guard | Property | Contract | Integration | Justification |
|------|----|-----:|------:|---------:|---------:|------------:|---------------|
| `Diagnostics/EventIdRanges.cs` (edited) | 1 | 95 | 0 | 0 | 0 | 0 | Keeps the manifest value; constants read by the allocation tests, no method for a guard test. |
| `Streaming/BackpressureStrategy.cs`, `WriteOutcome.cs`, `IBackpressureChannel.cs` | 2 | 0 | 0 | 0 | 0 | 0 | Enums and an interface: no executable code. |
| `Streaming/IBackpressureChannelRegistry.cs`, `IBackpressureChannelFactory.cs` | 3, 4 | 0 | 0 | 0 | 0 | 0 | Interfaces: no executable code. |
| `Streaming/BackpressureEventArgs.cs`, `BackpressureChannelOptions.cs` | 2 | 90 | 0 | 0 | 0 | 0 | Data types built by the unit tests; no argument checks of their own (the channel validates). |
| `Streaming/BoundedBackpressureChannel.cs` | 2 | 90 | 25 | 80 | 60 | 0 | Unit tests drive every strategy and transition; `BoundedBackpressureChannelGuardTests.cs` reaches the argument checks; property and contract tests instantiate the real channel; no database or external service (justification file). |
| `Streaming/BackpressureErrorCodes.cs` | 2 | 100 | 0 | 0 | 0 | 0 | Parameterless factories run by the unit tests; nothing for a guard test to assert. |
| `Streaming/BackpressureChannelRegistry.cs`, `BackpressureChannelStatus.cs` | 3 | 90 | 0 | 0 | 0 | 0 | Unit tests add, list, sum and remove channels; no public member takes a parameter. |
| `Streaming/BackpressureDiagnostics.cs`, `BackpressureLog.cs` | 3 | 80 | 0 | 0 | 0 | 0 | Exercised through `MeterListener` and a fake logger; no argument checks to assert. |
| `Streaming/StreamingOptions.cs` | 4 | 95 | 0 | 0 | 0 | 0 | Auto-properties and defaults, asserted by unit tests; no checks in the type. |
| `Streaming/StreamingOptionsValidator.cs` | 4 | 95 | 25 | 0 | 0 | 0 | One unit case per rule; `StreamingOptionsValidatorGuardTests.cs` covers the null options check. |
| `Streaming/BackpressureChannelFactory.cs`, `DefaultBackpressureChannel.cs` | 4 | 90 | 25 | 0 | 0 | 0 | Unit tests create, use and complete channels; `BackpressureChannelFactoryGuardTests.cs` covers the constructors and `Create`. |
| `Streaming/StreamingServiceCollectionExtensions.cs` | 4 | 95 | 60 | 0 | 0 | 0 | The registration test builds the provider; `StreamingRegistrationGuardTests.cs` covers the argument checks. |
| `Messaging/Health/BackpressureChannelHealthCheck.cs` | 5 | 90 | 25 | 0 | 0 | 0 | Unit tests drive every status; `BackpressureChannelHealthCheckGuardTests.cs` covers the constructor. |
| `Messaging/Health/BackpressureChannelHealthCheckOptions.cs` | 5 | 90 | 0 | 0 | 0 | 0 | Auto-properties read by the unit tests; no checks. |
| `AspNetCore/Health/HealthCheckBuilderExtensions.cs` (edited) | 5 | 70 | 20 | 0 | 0 | 0 | Unit and the `AspNetCoreGuardTests.cs` case cover the new registration. The file has no per-file numbers today, so these are not below the package ones; the PR raises them to the measured level. |
| `Streaming/BackpressureThrottle.cs` | 6 | 90 | 25 | 60 | 0 | 0 | Unit and property tests with `FakeTimeProvider`; `BackpressureThrottleGuardTests.cs` covers the argument checks. |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Combined prompt for all phases</strong></summary>

```
PROJECT CONTEXT:
Encina is a pre-1.0 .NET 10 / C# 14 library; no backward compatibility, no [Obsolete]. Issue #144 adds an opt-in bounded channel with backpressure strategies to core. Dilemmas 1 to 5 are recommended, pending the maintainer: implement the recommended option and keep each in one place.

IMPLEMENTATION OVERVIEW:
PR-1 register EventIdRanges.StreamingBackpressure (12750-12759); PR-2 contract, engine (Block, DropOldest, DropNewest, DropWrite) with unit, guard, property and contract tests; PR-3 registry, telemetry and logs; PR-4 options, validator, factory, AddEncinaStreaming and the DI test; PR-5 health check and its AspNetCore registration; then open the three adopter follow-up issues (no adopter code here); PR-6 Throttle after #4380; PR-7 load, benchmark and justification; PR-8 documentation.

KEY PATTERNS:
- Either<EncinaError, WriteOutcome> on writes; coded errors with ADR-062 categories (Conflict for a completed channel, Cancelled).
- Subscriber exceptions never escape; logs carry strategy, channel name and counts only.
- TimeProvider by injection; no DateTime.UtcNow. TryAdd* registration, singletons only.
- Meter Encina, instruments without _total, durations in seconds, one depth gauge per registry; the tenant tag only through the helper of #2676.
- Every public API has XML docs; PublicAPI, coverage manifests and changelog fragments go through mechanical-fixer; documentation through docs-writer.

REFERENCE FILES:
- docs/plans/backpressure-channel-implementation-plan-144.md
- src/Encina.InMemory/InMemoryMessageBus.cs
- src/Encina.Cdc.Debezium/DebeziumHttpListener.cs
- src/Encina.Messaging/Health/SchedulingHealthCheck.cs
- src/Encina/Diagnostics/EventIdRanges.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Flow state is runtime data, not data read again. |
| 2 | OpenTelemetry | ✅ | Phase 3: four instruments and a slow-path span on the core `Encina` meter and source. |
| 3 | Structured Logging | ✅ | Phase 3: `BackpressureLog`, ids 12750-12755, range registered first in Phase 1; strategy, name and counts only. |
| 4 | Health Checks | ✅ | Phase 5: saturation check, degraded above the high watermark, opt-in. |
| 5 | Validation | ❌ | No user input; options are validated at startup by `StreamingOptionsValidator`, not through `IValidationProvider`. |
| 6 | Resilience | ✅ | `Throttle` consumes the rate-limiting core (Phase 7, after #4380); the channel itself is the protection against unbounded growth. |
| 7 | Distributed Locks | ❌ | Per-process state. |
| 8 | Transactions | ❌ | Control plane, not data plane; the channel never commits anything. |
| 9 | Idempotency | ❌ | Flow control creates no duplicates; a dropped item is reported through `WriteOutcome`. |
| 10 | Multi-Tenancy | ⏭️ | Per-tenant limits are #740 (plan on main); a channel is per consumer, so tenant partitioning is the caller's composition (a channel per tenant). The tenant tag follows ADR-054 D4 through the helper of #2676 (Design Choice 7). |
| 11 | Module Isolation | ❌ | A channel belongs to the component that creates it. |
| 12 | Audit Trail | ❌ | Operational metric, not an audit event. |

---

## Prerequisites & Dependencies

| Item | Needed by | State |
|------|-----------|-------|
| Registry block 12750-12799 | PR-1 | Free on `origin/main`; re-read the registry before PR-1 |
| `Encina.Resilience` (#4380) and the rate-limiting core | PR-6 only | Open; Phases 1 to 5 and 8 do not need it |
| #131 vocabulary decision | Dilemma 2 | Open, no plan on main; option B makes this plan independent of it |
| #903 streaming documentation | PR-8 | Plan on main; the page links this feature |
| #2676 tenant tag helper | Not blocking | Open; PR-3 calls it only if it is merged |

### Merge order for shared files

The plans of #152, #144, #153 and #154 touch common files. Merge order: #152 (its pull requests that do not wait for #739), then #144, then #153, then #154. A later pull request merges `main` first and keeps both sides' entries.

| Shared file | Plans |
|-------------|-------|
| `EventIdRanges.cs`, the EventId registry page, `EncinaEventIdAllocationTests.cs`, core `PublicAPI.Unshipped.txt` | #144 (PR-1) before #153 |
| `HealthCheckBuilderExtensions.cs`, `Encina.AspNetCore.json` | #144 (PR-5) before #153 |
| `Encina.Messaging.json`, `Encina.Messaging` `PublicAPI.Unshipped.txt` | #152, #144, #153, #154, in that order |

---

## Next Steps

1. The maintainer answers Dilemmas 1 to 5 when work on #144 starts; the answers go in `## Maintainer Decisions` and the Chosen Option lines lose "recommended, pending the maintainer".
2. Brief PR-1 and PR-2 (the first two pull requests have no open dependency), then PR-3 to PR-5, then open the three adopter follow-up issues.
3. PR-6 waits for #4380 and the core; do not brief it earlier.
