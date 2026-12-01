# Implementation Plan: Eventual Consistency Helpers (`Encina.EventualConsistency`)

> **Issue**: [#393](https://github.com/dlrivada/Encina/issues/393)
> **Type**: Feature
> **Related**: #535 (extended projections; owns projection lag, the lag health check and the lag gauge), #324 (blue-green rebuild), #326 (Marten multi-tenancy), #697 (aggregate cache), #287 (optimistic concurrency abstractions, closed), #2676 (tenant tag helper), #3420 (FailedPrecondition decision), ADR-027, ADR-054, ADR-062
> **Complexity**: High (10 phases, 11 pull requests, one provider)
> **Estimated Scope**: ~1,800 lines of production code + ~5,600 lines of tests, documentation and manifests, in eleven pull requests of at most 15 files and 1,500 lines (recommended answers to the Dilemmas assumed)

---

## Summary

### What exists today (read on 2026-12-01, `origin/main` `e6d03e23d`)

- **Lag already exists in part.** `ProjectionStatus` (`src/Encina.Marten/Projections/ProjectionStatus.cs`) carries `LastProcessedPosition` (an event `Sequence`), `LastProcessedAtUtc`, `EventsProcessed`, `EventLag` and `State`, served by `IProjectionManager.GetStatusAsync<TReadModel>` and `GetAllStatusesAsync` (`MartenProjectionManager` sets `LastProcessedPosition` from `IEvent.Sequence`). The merged plan of #535 (`docs/plans/extended-projections-implementation-plan-535.md`) defines lag in events and in time (its pull request S4), a `ProjectionLagHealthCheck : IEncinaHealthCheck` (S16) and the gauge `encina.projections.lag_seconds`; the plan of #324 defines catch-up lag during a rebuild. This feature wraps them and never recomputes lag.
- **Conflict resolvers exist but nothing invokes them.** `Encina.DomainModeling.Concurrency.IConcurrencyConflictResolver<TEntity>` (`ResolveAsync(current, proposed, database, ct)` returning `Task<Either<EncinaError, TEntity>>`) has `LastWriteWinsResolver`, `FirstWriteWinsResolver` and the abstract `MergeResolver<TEntity>` (whose default `MergeAsync` returns a `Left`); `docs/features/optimistic-concurrency.md` shows an application calling `resolver.ResolveAsync(...)` itself, and a grep of `src/` finds no caller (6 files mention the interface, all in `Encina.DomainModeling`). The issue's `IConflictResolver<TState>`, `LastWriteWinsResolver<TState>` and `MergeResolver<TState>` collide with these names and purpose, so none is created; the one gap confirmed here is a resolver that returns a `Left` carrying the data a human needs.
- **Inline projections are not "in the same transaction", and are not a guarantee either.** `ProjectionOptions.UseInlineProjections` (default `true`) dispatches inline projections right after the commit (`InlineProjectionRelay`, `MartenAggregateRepository.cs` lines 215-220: "the events are durable at this point; projections run after the commit"). With `ProjectionOptions.ThrowOnProjectionError` `false` (the default) a projection failure is logged and the save is still reported as a success (`InlineProjectionRelay.cs` lines 27-28, `result.IsRight || _options.ThrowOnProjectionError` at line 129), so the read model can be stale after `SaveAsync` returns (#2153 tracks it). The relay never writes `ProjectionStatus`: only `MartenProjectionManager` sets `LastProcessedPosition` (lines 270 and 286), so for an inline-only read model a wait on `LastProcessedPosition` would time out although the read model is current. How an inline read model is judged is Design Choice 7. Live async projections are not covered by that writer either: `git grep LastProcessedPosition src` finds only the declaration (`ProjectionStatus.cs` line 31) and the two writers inside a rebuild (`MartenProjectionManager.UpdateRebuildProgress` line 270 and `CompleteRebuild` line 286), `EventLag` (line 61) has no writer, and `LastProcessedAtUtc` is written only at line 158 and in those two rebuild methods. So today nothing advances the position for a live async projection, and until a live writer exists `[EventuallyConsistent]` always times out and `GetLagAsync` reports stale numbers; the #535 worker (its pull request S4) is the planned writer and is a Required prerequisite of E4 and E5 (Prerequisites table).
- **A global position token is feasible.** `CommittedEventCollector` (`src/Encina.Marten/CommittedEventCollector.cs`, internal) shows how a Marten session listener sees `commit.GetEvents()` after each commit; it is one instance per session, attached by `EventPublishingPipelineBehavior` to the scoped `IDocumentSession` (`_session.Listeners.Add`, lines 116-126) and removed after the command (line 79), not a store-level `IConfigureMarten` listener. Each `IEvent` carries a `Sequence` that is directly comparable with `ProjectionStatus.LastProcessedPosition`. `IRequestContext` has an immutable `Metadata` dictionary with `WithMetadata`, a place for the token to travel.
- Nothing named `IEventualConsistencyMonitor`, `IReadYourWritesGuarantee` or `EventuallyConsistentAttribute` exists; the package `Encina.EventualConsistency` does not. `IProjectionManager` is registered only through `AddProjection<,>` (the registration helper is private). `ErrorCategory.FailedPrecondition` exists; ADR-062 R2 on `main` still reads "Do not use `FailedPrecondition` before #3420", and the maintainer decided on #3420 (D4) that a missing prerequisite is `FailedPrecondition` with HTTP 409. `ITenantContext` and `IModuleContext` do not exist (tenant: `IRequestContext.TenantId`, `MultiTenancyMarker`; modules: `IModuleExecutionContext`).

### What this plan delivers

- **A new package `Encina.EventualConsistency`** (references `Encina`, `Encina.Marten`) with `ConsistencyToken` (a global event position, Design Choice 2), `IEventualConsistencyMonitor` (`CheckAsync`, `WaitForConsistencyAsync`, `GetLagAsync` over `ProjectionStatus`), `ConsistencyStatus` and `ConsistencyLag`, the Marten implementation, `AddEncinaEventualConsistency(...)`.
- **`[EventuallyConsistent]`** with a per-type cache and `ConsistencyPipelineBehavior<TRequest, TResponse>`; the sketch's attribute cannot say which read model to check, so it gains a `ReadModel` type property and a request without one is a visible `Left`, not a silent skip.
- **`IReadYourWritesGuarantee`** with an in-process store (Design Choice 3), tenant-qualified, and the **token producer** that connects it to the attribute: a command-side `ConsistencyTokenProducerBehavior` (opted in by `[ProducesConsistencyToken]` on the command) attaches a per-session listener to the scoped `IDocumentSession`, reads the highest committed `Sequence` after the handler succeeds, exposes it through the scoped `IConsistencyTokenAccessor` for the application to return to its client, and records it against the session id the application puts in the request metadata (`encina.consistency.session`); **`IConsistencyReporter`** that reads the existing lag; **`ManualResolutionResolver<TEntity>`** next to the existing resolvers.
- **Not delivered**: a second lag calculation or lag health check (#535 owns them), a new resolver contract, a runner that invokes resolvers on a concurrency conflict (Design Choice 5), a provider-neutral probe interface (Design Choice 1), a shared cache store for read-your-writes (Design Choice 3), a Google or EventStoreDB path (ADR-027).
- Affected packages: new `Encina.EventualConsistency`; `Encina.Marten` (one public registration helper and the manifest); `Encina.DomainModeling` (`ManualResolutionResolver`); `Encina` core for the EventId range (`EventIdRanges.cs`, `PublicAPI.Unshipped.txt`, `Encina.json`); `Encina.OpenTelemetry` for one `AddSource` and one `AddMeter` line. Provider category: event sourcing (Marten, ADR-027); the 10-database rule does not apply, and the caching matrix enters only through Design Choice 3 B.

---

## Design Choices

<details>
<summary><strong>1. Scope of the monitor (Dilemma D1 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Marten projections only: a thin layer over `ProjectionStatus`, the #535 lag and the event store position** | Small; one provider (ADR-027); no abstraction with a single implementation; one package that references `Encina.Marten` | Read models that are not Marten projections are not covered |
| **B) A provider-neutral probe interface (`IConsistencySource`) with a Marten implementation** | Covers non-Marten read models and cross-service lag once #535 destinations (Elasticsearch, Redis) exist | An abstraction with one implementation today; more contract tests; the package splits into abstractions plus a Marten satellite (`Encina.EventualConsistency.Marten`), about 10 more files |

### Chosen Option: **A - Marten projections only** (recommended, pending the maintainer)

### Rationale

- A wins for 1.0, where Marten is the only event-sourcing provider; B wins once the #535 destinations exist. The monitor interface is the same under both options, so A does not close B: the day a second source appears, the Marten implementation moves behind `IConsistencySource` without changing callers.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. What identifies "the write to wait for" (Dilemma D2 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A global event position (`Sequence`) returned by the write and carried by the caller** | Exact; comparable with `ProjectionStatus.LastProcessedPosition` today; no per-aggregate mapping; works for cross-aggregate read models | The client or session must carry the token |
| **B) Aggregate id plus version (the sketch's `IReadYourWritesGuarantee` shape)** | Natural for aggregate reads | Needs a mapping from aggregate version to projection progress; misses cross-aggregate read models |
| **C) Correlation id (the sketch's pipeline sample)** | Present on every request | Works only if the read model stores the correlation id of the event that built it, which projections do not do |

### Chosen Option: **A - Global event position** (recommended, pending the maintainer)

### Rationale

- A wins for API flows where a response can return the token (a header or a field), and it is the only option that needs no new storage in the projections; B wins for single-aggregate read models; C wins where correlation ids already flow into read models. Under A the token has a named producer and a named consumer. Producer: `ConsistencyTokenProducerBehavior` (E5b) reads the committed position after a successful command and exposes it through the scoped `IConsistencyTokenAccessor`; the application returns it to its client (a header or a field). Consumer: the application puts the value it receives into the request context with `WithMetadata("encina.consistency.token", token)` (`IRequestContext.Metadata` is immutable, so only the application's own entry point, such as its HTTP middleware, can add it), and `ConsistencyPipelineBehavior` reads it; when no token is present but the application set the session id (`encina.consistency.session`), the behavior asks the read-your-writes store instead. `IRequestContext` has no session id of its own, so the application supplies it. Under A also `IReadYourWritesGuarantee` is expressed in tokens (`RecordWriteAsync(session, token)`, `EnsureAsync(session, ct)`); under B it keeps the sketch's `(aggregateId, version)` signatures and the capture listener of Phase 5 reads the aggregate version instead of the sequence. The token carries a position only, no tenant data.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Where read-your-writes state lives (Dilemma D3 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) In-process, per session id, with a time-to-live and a size cap** | No dependency; fastest; matches the issue's "session-based" | Correct only on one node or with sticky sessions |
| **B) Shared through `ICacheProvider` (any of the 8 cache providers)** | Correct across nodes | Adds a cache dependency and a per-provider test obligation over the caching category (`AGENTS.md` section 5); `Encina.Caching` brings EF Core and the lock package |

### Chosen Option: **A - In-process** (recommended, pending the maintainer)

### Rationale

- A wins for single-instance applications and for any application whose clients carry the token themselves (Design Choice 2 A makes the token portable, which already covers the scaled-out case without a shared store); B wins when the server must remember the last write of a session across nodes. Expiry uses `TimeProvider`; the store key is `{tenantSegment}/{sessionId}` with the tenant segment percent-encoded, the reserved literal `default` for a single-tenant application, and a tenant literally named `default` or an empty one rejected, so no two tenant and session pairs share a key. The store defaults are row C15 (time-to-live, maximum sessions, eviction order), configured on `EventualConsistencyOptions`; `EnsureAsync` for a session with no entry (never written, evicted or expired) has the outcome of Design Choice 8: `Unknown` and proceed under 8 A, `token_required` under 8 B, so an expired entry never reads as `Consistent`. Under B the whole store moves behind `ICacheProvider` and the category rule applies to all 8 providers.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Outcome when the wait times out (Dilemma D4 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Return `Left` and do not run the query: `Unavailable` (HTTP 503, retry) with the code `eventualconsistency.wait_timeout`** | No stale data is ever returned silently; fails closed | The caller sees an error for what could be tolerable staleness; `FailedPrecondition` (HTTP 409, #3420 D4) is the other valid category for "the read model has not reached the required position" |
| **A2) The same `Left` and code with the category `Timeout` (HTTP 504)** | The closest fit for "the wait timed out" (ADR-062 has a `Timeout` category, `docs/architecture/adr/062-error-category-contract.md`); fails closed like A | ADR-062 R7 uses `Timeout` for outbound timeout codes only, so using it for an inbound wait is a reading of the ADR the maintainer confirms; clients retry a 504 as a gateway timeout rather than a 503 |
| **B) Run the query anyway and report `ConsistencyStatus.Lagging` through `IConsistencyAware`** | Availability; the caller decides | Callers must check the flag; stale reads are possible |

### Chosen Option: **A - Fail with `Unavailable`** (recommended, pending the maintainer)

### Rationale

- A wins when stale data is unacceptable (money, compliance); B wins for UI reads where fresh-enough is acceptable. Hiding a timeout is not an option (`AGENTS.md` section 3), so the choice is only between failing and reporting. Under B the response type implements `IConsistencyAware` (`ConsistencyStatus Status { get; set; }`) and the behavior sets it; the counter `wait_timeouts` is incremented in both cases. `IConsistencyAware` is a public type that only option B uses, so it is not shipped under the recommended A: it is added by the pull request that implements B (a dead public type would break "every line serves a current purpose"). The `wait_timeout` code and its category (`Unavailable` under A, `Timeout` under A2, or `FailedPrecondition`) are the answer to this Dilemma (row C4 lists them as dependent on it).

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Invoking conflict resolution (plan-own Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Add only `ManualResolutionResolver<TEntity>` next to the existing resolvers; applications keep calling `IConcurrencyConflictResolver<TEntity>` themselves, as the optimistic-concurrency guide shows** | Minimal; no new invocation semantics; no duplicate contract | The issue's "retry conflict resolution" and "lock during conflict resolution" cross-cutting rows have nothing to attach to |
| **B) A runner (a repository decorator) that reacts to `marten.concurrency_conflict`, reloads, calls the resolver and retries under a lock and a retry policy** | Conflict resolution happens by itself | A state-based resolver (`current`, `proposed`, `database` entities) does not fit an event stream, where a concurrency conflict means rebasing events; a design problem of its own that deserves its own issue and plan |

### Chosen Option: **A - Resolver gap only** (recommended, pending the maintainer)

### Rationale

- A wins while no caller needs automation and keeps the acceptance criterion "reuses `IConcurrencyConflictResolver<TEntity>`; no duplicate resolver names" true; B wins when applications want automatic resolution, and it would be planned as a separate `[FEATURE]` with its own plan. Under A the issue's Resilience and Distributed Locks rows are not applicable and the `conflicts_resolved` counter and `resolve_conflict` span are dropped, because nothing in this package resolves a conflict; the matrix rows 6, 7, 8, 9 and 12 become applicable only under B, so they are N/A conditional on this answer.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Reuse of the existing lag and resolver types</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `GetLagAsync` and the reporter read `IProjectionManager`/`ProjectionStatus` and the #535 lag; the conflict contract is the existing `IConcurrencyConflictResolver<TEntity>`** | One lag, one resolver contract; no duplicate names | The time-based lag is an estimate until #535's worker lands (events lag now, `now - LastProcessedAtUtc` when `EventLag > 0`) |
| **B) A second lag calculation and `IConflictResolver<TState>` as in the sketch** | Independent of #535 | Duplicates #535 and #287; two contracts for one purpose |

### Chosen Option: **A - Reuse**

### Rationale

- Every line must serve a current purpose, and the issue itself asks for reuse in its acceptance criteria.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (every line serves a current purpose); the issue's acceptance criteria ("reuses `IConcurrencyConflictResolver<TEntity>`; no duplicate resolver names", "reusing #535 lag"); the existing `ProjectionStatus` and `IConcurrencyConflictResolver<TEntity>` types in `src/`. The settled part is only "reuse the existing types, create no duplicate"; what keeps `ProjectionStatus` current for a live projection is Design Choice 7 and the #535 worker prerequisite, not decided by this row

</details>

<details>
<summary><strong>7. How an inline read model is judged (plan-own Dilemma D7)</strong></summary>

### Options Considered

The monitor compares a token with `ProjectionStatus.LastProcessedPosition`. Only `MartenProjectionManager` writes it and only during a rebuild (lines 270 and 286); neither the inline relay nor any live async projection does, so for any read model the monitor is meaningful only once the #535 worker (S4) writes the position for live projections, which is a Required prerequisite (Prerequisites table) and the answer's precondition: until it exists `[EventuallyConsistent]` always times out. The inline relay does not write it either, and with `ThrowOnProjectionError` false an inline failure is still a successful save (Summary, third bullet). Nothing on `origin/main` says per read model whether it is inline or async: `ProjectionStatus` has no mode flag, `IProjectionManager` offers only `GetStatusAsync<T>` and `GetAllStatusesAsync`, `ProjectionRegistration` (`ProjectionRegistry.cs`) carries the projection type, read model type, name and handlers only, and `ProjectionOptions.UseInlineProjections` is one global switch (default `true`, `ProjectionOptions.cs` line 32) read by `InlineProjectionRelay.IsActive`: with it on, every registered projection that handles an event is also dispatched inline. So the signal the monitor can read today is the global option plus a list the application declares.

| Option | Pros | Cons |
|--------|------|------|
| **A) The monitor supports only projections that have a status, and recognises them by this rule: a read model is async when `ProjectionOptions.UseInlineProjections` is `false`, or when its type is listed in `EventualConsistencyOptions.AsyncReadModels` (new, empty by default; the application lists the read models whose async projection the #535 worker keeps current once it lands: a listed model without a live writer times out). Any other read model is `eventualconsistency.read_model_not_async` (`Internal`, configuration, R1). The monitor reads `IOptions<ProjectionOptions>` and the list; no change to `Encina.Marten`** | Honest and fail closed: no false "consistent" and no timeout on a current model; implementable today; no change to `Encina.Marten` | In the default configuration (`UseInlineProjections` true) `[EventuallyConsistent]` works only for read models the application lists in `AsyncReadModels`, and a caller cannot use it on a purely inline read model, which is current in the normal case |
| **B) An inline read model counts as consistent right after a successful commit, but only when `ThrowOnProjectionError` is `true`; with `false` the monitor reports `Unknown`** | Covers the common inline case | The guarantee depends on a different option; with `false` a stale model is still possible and reported only as `Unknown` |
| **C) Make the inline relay write `ProjectionStatus.LastProcessedPosition` (a change in `Encina.Marten`)** | One uniform mechanism for inline and async | Edits the relay and the status contract owned by #535 and #2153; the largest change |

### Chosen Option: **A - Async projections only** (recommended, pending the maintainer)

### Rationale

- A wins while #2153 is open, because nothing here can prove an inline model current; B wins when applications use inline projections with `ThrowOnProjectionError` on; C wins when the status becomes the single source of truth (the owner is #535). The detection under A is owned by E2: `EventualConsistencyOptions.AsyncReadModels` (a set of read model types) and the monitor's read of `IOptions<ProjectionOptions>` are added there, with a unit test per branch. The E4 integration test runs two cases with the default `UseInlineProjections` true: an unlisted read model answers `read_model_not_async`, and a listed one waits behind a lagging projection and returns after catch-up, which needs the #535 worker as the live writer of `ProjectionStatus` (a Required prerequisite; pausing the projection through `IProjectionManager.PauseAsync` is not a stand-in, because no live writer advances the position after the resume). The guide (E10) states the failure semantics, the `AsyncReadModels` list and #2153.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. A request with `[EventuallyConsistent]` and no token (plan-own Dilemma D8)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The request proceeds with status `Unknown`; nothing is waited for** | A client that has not written has nothing to wait for; no failure for first reads | A client that should have a token but lost it reads possibly stale data without any signal beyond the `Unknown` metric |
| **B) With `WaitForConsistency` true and no token (and no session id), the request fails with `eventualconsistency.token_required` (`InvalidRequest`)** | Fail closed: the guarantee is never silently absent | First reads of a new client fail; every caller must carry a token or a session |

### Chosen Option: **A - Proceed as `Unknown`** (recommended, pending the maintainer)

### Rationale

- This is a consistency guarantee, not a compliance gate, so the fail-closed rule of `AGENTS.md` section 3 does not force B; A wins on availability for first reads, B wins where a missing token is always a bug (money, compliance). An `Unknown` outcome is recorded in the outcome tag of the wait span so it stays visible (row C9). The same answer governs the read-your-writes path: a session id with no recorded entry, including one whose entry expired or was evicted (row C15), is `Unknown` and proceeds under A, and `token_required` under B.

**Class:** Dilemma

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | Opt-in: nothing is registered unless `AddEncinaEventualConsistency` is called; `WaitForConsistency` defaults to `false`; `MaxLagMs` defaults to 5000 | Settled | `AGENTS.md` section 1 (pay-for-what-you-use) and section 3 (every feature opt-in); `MaxLagMs = 5000` is the default of the issue's own attribute sketch |
| C2 | Time comes from `TimeProvider` (waits, polling delays through `Task.Delay(delay, timeProvider, ct)`, expiry, lag estimate); timestamps use the `AtUtc` suffix (`MeasuredAtUtc`) | Settled | `AGENTS.md` sections 3 and 4 |
| C3 | Waiting is by polling every `PollInterval` (value in row C12) up to the timeout; push notification is a later optimization, not an open question | Trivial | `AGENTS.md` section 3 (every line serves a current purpose); the issue's Alternatives Considered, item 7 |
| C4 | Errors (class `EventualConsistencyErrorCodes`, prefix `eventualconsistency.`): fixed by the rules: `read_model_missing` (`Internal`: the attribute names no read model, configuration, ADR-062 R1), `projection_not_found` (`Internal`: the read model is not a registered projection, R1), `status_unavailable` (`Internal`: `IProjectionManager` failed, R4), `invalid_request` (`Validation`: negative timeout, empty projection name); the new resolver's `Repository.ManualResolutionRequired` (`Conflict`) belongs to `Encina.DomainModeling` and follows its `Repository.*` code convention. Dependent on a pending Dilemma, so not settled here: `wait_timeout` (`Unavailable` under Design Choice 4 A; `Timeout` (504, option A2) and `FailedPrecondition` are the other valid categories, the latter after #3420 D4 (R2 on `main` still forbids it before the ADR amendment)), `read_model_not_async` (Design Choice 7 A) and `token_required` (Design Choice 8 B) | Settled (the rule-fixed codes) | ADR-062 R1, R3, R4 |
| C5 | Fail closed: a `Left` from the monitor while the behavior waits fails the request; a wait is never skipped or reported as consistent on error; a missing tenant under the gate (`RequireTenantContext ?? marker-registered`, `bool?`) is `eventualconsistency.tenant_required` (`InvalidRequest`); the tenant `default` is never invented. The tenant gate applies to the tenant-qualified read-your-writes store (Design Choice 3 A; under B the store moves to `ICacheProvider` and the same rule applies to its key) | Settled | `AGENTS.md` section 3 (gates fail closed, errors are not swallowed); SPEC-002 DEC-006; the `RequireTenantContext ?? marker` pattern of `src/Encina.Compliance.Consent/Services/DefaultConsentService.cs` |
| C6 | The behavior is pay-for-what-you-use on the hot path: the attribute is read once per request type through a static generic cache (`ConsistencyAttributeCache<TRequest>`), so a request without the attribute costs one static field read | Settled | The issue's own text ("read once per request type and cached"); the existing precedent of a per-request-type attribute cache in `src/Encina.AspNetCore/AuthorizationPipelineBehavior.cs` (`AuthorizeAttributeCache`); `AGENTS.md` section 1 (pay-for-what-you-use, no cost for a request that does not use the feature) |
| C7 | Telemetry: `ActivitySource` and `Meter` named `Encina.EventualConsistency`; span `encina.consistency.wait` (tags `encina.consistency.outcome`); histogram `encina.consistency.wait_duration` in seconds; counter `encina.consistency.wait_timeouts` (no `_total`); the issue's `conflicts_resolved` counter and `resolve_conflict` span are dropped (Design Choice 5 A); lag stays the `encina.projections.lag_seconds` gauge of #535; the projection name tag is a registered type name, never a session id or token; the tenant tag only when multi-tenancy is on and through the #2676 helper once merged | Settled | ADR-054 (decision 4, D4) |
| C8 | Logs carry the projection name, outcome and error code only; never the token value, session id, `EncinaError.Message` or request payload; exceptions go through `ForLogging()` | Settled | `AGENTS.md` section 3 (`EncinaError.Message` rule) |
| C9 | `ConsistencyStatus` is `Consistent`, `Pending` (a token not yet reached, within `MaxLagMs`), `Lagging` (beyond `MaxLagMs`) or `Unknown` (no token or no status); a request with no token has nothing to wait for and its status is `Unknown`, never `Consistent`; whether such a request proceeds or fails is Design Choice 8. Thresholds: `Pending` while the projection position is below the token and the lag is at most `MaxLagMs`; `Lagging` once the lag exceeds `MaxLagMs` (the lag is `now - LastProcessedAtUtc` while `EventLag > 0`, the estimate of Design Choice 6 A); `Consistent` when `LastProcessedPosition` is at least the token position | Trivial | The issue's enum; `AGENTS.md` section 3 (nothing is reported as success without evidence) |
| C10 | Naming: `ConsistencyToken`, `ConsistencyLag`, `ConsistencyMetrics` with `MeasuredAtUtc`; `CurrentAtUtc` replaces the sketch's `CurrentTimestamp` | Trivial | `AGENTS.md` section 4 |
| C11 | Rejected: strong consistency everywhere (2PC), client-side polling only, CDC only | Settled | The issue's alternatives 1 to 3; the outbox and projections of Encina are eventually consistent by design (`AGENTS.md` section 3) |
| C12 | Wait defaults on `EventualConsistencyOptions`: `DefaultWaitTimeout` 5 seconds (validated greater than zero) and `PollInterval` 100 ms (validated greater than zero); the issue gives neither, only `MaxLagMs` 5000 (row C1). These are user-visible values with no rule or precedent behind them, so they are defaults for the maintainer to confirm together with Design Choice 4 (recommended, pending the maintainer); the guide says they are configuration, changed per application | Dilemma default (recommended, pending the maintainer) | None: the issue sketch fixes only `MaxLagMs`; the values are an engineering estimate (a 5 s wait is the same order as `MaxLagMs`, a 100 ms poll adds at most 100 ms of latency) |
| C13 | `ConsistencyModels` and `ConsistencyMetrics` are positional records that carry no validation, so their guard targets are 0 and their unit target covers property access | Trivial | A positional record has no executable null-check code (`AGENTS.md` section 9, guard targets) |
| C14 | `EventualConsistencyOptions.AsyncReadModels`: a set of read model types, empty by default; under Design Choice 7 A a read model is async when `UseInlineProjections` is `false` or its type is listed. Registered here so the default is explicit: with the default `UseInlineProjections` true and an empty list, `[EventuallyConsistent]` answers `read_model_not_async` | Dilemma default (recommended, pending the maintainer) | Follows Design Choice 7: it exists only under option A (under B and C the list is not needed) |
| C15 | Read-your-writes store defaults (Design Choice 3 A), on `EventualConsistencyOptions`: `SessionTimeToLive` 30 minutes of sliding expiry from `TimeProvider` (validated greater than zero), `MaxSessions` 10,000 entries (validated greater than zero), eviction order least recently used first when the cap is reached; an expired or evicted session has no entry and `EnsureAsync` answers per Design Choice 8 (`Unknown` and proceed under A, `token_required` under B), never `Consistent`. A session losing its guarantee after the time-to-live or under cap pressure is the user-visible consequence, so the guide states it | Dilemma default (recommended, pending the maintainer) | Retention numbers with no rule behind them; the maintainer confirms them with Design Choice 3 (recommended: they are configuration, and a client that carries the token of Design Choice 2 A is not affected) |

---

## Implementation Phases

### Delivery order and size

Eleven pull requests (E1 to E10, with E5 split into E5a and E5b); each builds and passes alone with its own tests, and every type a pull request uses is created in it or in an earlier one (E2 carries the options class the monitor reads). Counts include every edited file (csproj, solution, PublicAPI, manifest, test project references, DI tests, registry, allocation test, fragment). The oversized issue is decomposed here; the orchestrator opens one sub-issue per pull request when it writes the briefs.

| PR | Phase | Content | Files | Lines (est.) |
|----|-------|---------|-------|--------------|
| E1 | 1 | Package skeleton | 10 | ~150 |
| E2 | 2 | Token, models, options, monitor contract and the Marten monitor | 13 | ~1,050 |
| E3 | 3 | Registration, public Marten projection-infrastructure helper | 8 | ~500 |
| E4 | 4 | `[EventuallyConsistent]`, `ConsistencyPipelineBehavior` | 11 | ~1,000 |
| E5a | 5 | Read-your-writes guarantee, key and the session-id branch of the behavior | 13 | ~900 |
| E5b | 5 | Token producer: attribute, accessor and its implementation, per-session capture, producer behavior | 13 | ~1,100 |
| E6 | 6 | `IConsistencyReporter` | 9 | ~600 |
| E7 | 7 | Observability: diagnostics, log, EventId range, OpenTelemetry | 14 | ~950 |
| E8 | 8 | `ManualResolutionResolver` | 6 | ~400 |
| E9 | 9 | Load tests and benchmarks | 4 | ~300 |
| E10 | 10 | Guide, README, ADR, INVENTORY, ROADMAP, changelog | 6 | ~450 |

If E4, E5a or E5b measures above 1,500 lines, the integration test file moves to a follow-up pull request.

### Phase 1: Package Skeleton (pull request E1)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.EventualConsistency/Encina.EventualConsistency.csproj` (references `Encina`, `Encina.Marten`; `InternalsVisibleTo` for UnitTests, GuardTests, IntegrationTests, ContractTests and PropertyTests like `Encina.Marten.csproj`), `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` (empty, through `mechanical-fixer`).
2. **Modify** `Encina.slnx`, the five test projects' `.csproj` (one `ProjectReference` each), new manifest `.github/coverage-manifest/Encina.EventualConsistency.json` (through `mechanical-fixer`).
3. Verify the empty package against the repository-wide checks before the PR opens: `dotnet build Encina.slnx` with zero warnings, the architecture tests of `Encina.UnitTests`, and `dotnet run --file .github/scripts/coverage-report.cs -- --check-justifications` (an empty manifest with `totalFiles` 0). E1 stands alone because folding it into E2 would exceed 15 files (the five test project references, the solution entry and the manifest add 9 files before any code); if a check requires a README, a stub README joins E1 (11 files, still within the limit) and E10 completes it.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #393, plan docs/plans/eventual-consistency-helpers-implementation-plan-393.md, phase 1.

TASK:
Create the empty package Encina.EventualConsistency (csproj, PublicAPI files, solution entry, five test-project references, manifest skeleton).

KEY RULES:
- Edit with Edit/Write only; PublicAPI lines and manifests through mechanical-fixer; no production code in this PR; zero warnings.

REFERENCE FILES:
- src/Encina.Audit.Marten/Encina.Audit.Marten.csproj, src/Encina.Marten/Encina.Marten.csproj
```

</details>

### Phase 2: Token, Models and the Marten Monitor (pull request E2)

<details>
<summary>Tasks</summary>

1. **Create** in `src/Encina.EventualConsistency/`: `ConsistencyToken.cs` (`public readonly record struct ConsistencyToken(long Position)` with comparison, `default` meaning "no token"), `ConsistencyModels.cs` (`ConsistencyStatus`, `ConsistencyLag(string ProjectionName, long EventsProcessed, long EventsTotal, TimeSpan EstimatedLag)`), `IEventualConsistencyMonitor.cs` (`CheckAsync(projectionName, token, ct)`, `WaitForConsistencyAsync(projectionName, token, timeout, ct)`, `GetLagAsync(projectionName, ct)`, each `Task<Either<EncinaError, T>>`; the sketch's token-only signatures gain the projection name, because a token alone names no read model), `EventualConsistencyErrorCodes.cs` (row C4), `EventualConsistencyOptions.cs` (`DefaultWaitTimeout`, `PollInterval` (row C12), `RequireTenantContext` (`bool?`), `AsyncReadModels` (row C14), `SessionTimeToLive` and `MaxSessions` (row C15, read by E5a), validation that returns the errors at startup; it moves here from E3 because the monitor reads `PollInterval` and `AsyncReadModels`, so E2 builds alone), `MartenEventualConsistencyMonitor.cs` (`public sealed class`; constructor `(IProjectionManager projections, IOptions<ProjectionOptions> projectionOptions, IOptions<EventualConsistencyOptions> options, ILogger<MartenEventualConsistencyMonitor> logger, TimeProvider? timeProvider = null)`; resolves the projection by registered name, answers `read_model_not_async` for a read model that is not async by the rule of Design Choice 7 A (`ProjectionOptions.UseInlineProjections` and `AsyncReadModels`), compares `LastProcessedPosition` with the token, polls with `Task.Delay(PollInterval, timeProvider, ct)`, estimates lag per row C2 and Design Choice 6 A).
2. **Modify** `PublicAPI.Unshipped.txt` and the manifest (through `mechanical-fixer`).
3. Tests: new `tests/Encina.UnitTests/EventualConsistency/EventualConsistencyOptionsTests.cs` (table-driven defaults and ranges of rows C12, C14 and C15), new `tests/Encina.UnitTests/EventualConsistency/MartenEventualConsistencyMonitorTests.cs` (fake `TimeProvider`; consistent now, consistent after the fake clock advances and a status changes, timeout, unknown projection, an unlisted read model with `UseInlineProjections` true is `read_model_not_async` while a listed one or any read model with it false is checked (Design Choice 7 A), a `Left` from `IProjectionManager` is returned and never read as consistent), new `tests/Encina.PropertyTests/EventualConsistency/ConsistencyTokenPropertyTests.cs` (FsCheck: a larger position never waits less; `default` never waits), new `tests/Encina.GuardTests/EventualConsistency/MartenEventualConsistencyMonitorGuardTests.cs` (null constructor arguments, empty projection name, negative timeout), new `tests/Encina.ContractTests/EventualConsistency/IEventualConsistencyMonitorContractTests.cs` (the contract on the real monitor over a substituted projection manager).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT:
Issue #393 plan docs/plans/eventual-consistency-helpers-implementation-plan-393.md, phase 2. E1 merged; the maintainer answered Design Choices 1, 3, 4 and 7 (the monitor reads the scope, the store defaults of row C15 that E2 puts on EventualConsistencyOptions, the wait_timeout category and the inline rule).

TASK:
1. ConsistencyToken, ConsistencyModels, IEventualConsistencyMonitor, EventualConsistencyErrorCodes and MartenEventualConsistencyMonitor.
2. Unit, property, guard and contract tests; PublicAPI and manifest rows through mechanical-fixer.

KEY RULES:
- Every method returns Task<Either<EncinaError, T>>; a Left while waiting is returned, never read as consistent; a timeout is wait_timeout (Unavailable) unless the maintainer answered Design Choice 4 with B.
- Time only from TimeProvider (Task.Delay(delay, timeProvider, ct)); no DateTime.UtcNow; lag comes from ProjectionStatus, never recomputed.
- Error codes carry the ErrorCategory of plan row C4 (ADR-062); XML docs with examples; zero warnings.

REFERENCE FILES:
- src/Encina.Marten/Projections/IProjectionManager.cs, src/Encina.Marten/Projections/ProjectionStatus.cs, src/Encina.Marten/Projections/MartenProjectionManager.cs
- docs/plans/extended-projections-implementation-plan-535.md
```

</details>

### Phase 3: Options, Registration and the Marten Helper (pull request E3)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.EventualConsistency/ServiceCollectionExtensions.cs` (the options class is created in E2) (`AddEncinaEventualConsistency(Action<EventualConsistencyOptions>?)`: registers the options with validation, the monitor as a singleton with `TryAdd*`, `TimeProvider.System` by `TryAddSingleton`, and calls the new Marten helper so the projection manager it resolves is registered).
2. **Modify** `src/Encina.Marten/ServiceCollectionExtensions.cs` (a public `AddEncinaMartenProjectionInfrastructure()` that calls the existing private `AddProjectionInfrastructure()`, idempotent through `TryAdd*`; `Encina.Marten` has no `PublicAPI.Unshipped.txt`), `.github/coverage-manifest/Encina.Marten.json` and `Encina.EventualConsistency.json`, `PublicAPI.Unshipped.txt` (through `mechanical-fixer`).
3. Tests: new `tests/Encina.GuardTests/EventualConsistency/ServiceCollectionExtensionsGuardTests.cs` (null `services` of both extension methods; a null configure delegate is accepted and gets a valid-result test), new `ServiceCollectionExtensionsTests.cs` (builds the provider with `ValidateOnBuild` and `ValidateScopes`, without any `AddProjection` call, so the monitor resolves; an application-registered monitor wins in either registration order), edit the Marten DI test (the public helper registers the manager once).

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT:
Issue #393 plan docs/plans/eventual-consistency-helpers-implementation-plan-393.md, phase 3. E1 and E2 merged.

TASK:
1. AddEncinaEventualConsistency (EventualConsistencyOptions already exists from E2).
2. A public idempotent AddEncinaMartenProjectionInfrastructure in Encina.Marten that wraps the private helper.
3. DI and options tests.

KEY RULES:
- Registration completeness: the extension registers every option type and dependency it resolves; the DI test builds with ValidateOnBuild and ValidateScopes.
- TryAdd* so the application's own registration wins in any order; never inject a scoped service into a singleton.
- No secret in the options.

REFERENCE FILES:
- src/Encina.Marten/ServiceCollectionExtensions.cs (AddProjectionInfrastructure), tests/Encina.UnitTests/Marten/ServiceCollectionExtensionsTests.cs
```

</details>

### Phase 4: Attribute and Pipeline Behavior (pull request E4)

<details>
<summary>Tasks</summary>

1. **Create** `EventuallyConsistentAttribute.cs` (`[AttributeUsage(AttributeTargets.Class)] public sealed class`; `MaxLagMs` (5000), `WaitForConsistency` (false), `ReadModel` (`Type?`)), `ConsistencyAttributeCache.cs` (internal static generic class: attribute read once per request type), `ConsistencyPipelineBehavior.cs` (`IPipelineBehavior<TRequest, TResponse>`; constructor `(IEventualConsistencyMonitor monitor, IOptions<EventualConsistencyOptions> options, ILogger<ConsistencyPipelineBehavior<TRequest, TResponse>> logger)`; no attribute passes straight through; with the attribute and a token in `context.Metadata["encina.consistency.token"]` it checks, and waits only when `WaitForConsistency`; a missing `ReadModel` is `eventualconsistency.read_model_missing`; the outcome on timeout per Design Choice 4; no token is `Unknown` per Design Choice 8; a read model that is not async (Design Choice 7 A: the monitor of E2 answers `read_model_not_async`, and the behavior returns that `Left`) is not waited on). `IConsistencyAware` is not created here: it belongs to the pull request that implements Design Choice 4 B.
2. **Modify** `ServiceCollectionExtensions.cs` (registers the open-generic behavior), `PublicAPI.Unshipped.txt` and the manifest (through `mechanical-fixer`).
3. Tests: new `ConsistencyPipelineBehaviorTests.cs` (no attribute passes through; no token is `Unknown` and passes; check without wait; wait success; timeout; a `Left` from the monitor fails the request; fake `TimeProvider`), new `EventuallyConsistentAttributeTests.cs` (defaults, the cache reads the attribute once), new `ConsistencyPipelineBehaviorGuardTests.cs` (guard tests for the behavior constructor; E5a edits it), new `tests/Encina.IntegrationTests/EventualConsistency/ConsistencyBehaviorIntegrationTests.cs` (Marten on PostgreSQL in the shared `[Collection(MartenCollection.Name)]`: a query behind a lagging projection waits and returns after catch-up; the phase starts with a probe that the #535 worker (a Required prerequisite) advances `LastProcessedPosition` for a live async projection, and the case runs against that worker; a second case leaves the default `UseInlineProjections` true with the read model not listed in `AsyncReadModels` and asserts `read_model_not_async` (Design Choice 7 A) instead of a timeout; the first case lists the read model), edit the DI test.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
Issue #393 plan docs/plans/eventual-consistency-helpers-implementation-plan-393.md, phase 4. E1-E3 merged; the maintainer answered Design Choices 2, 4, 7 and 8 (the token source, the timeout outcome, the inline rule and the no-token outcome).

TASK:
1. EventuallyConsistentAttribute, ConsistencyAttributeCache and ConsistencyPipelineBehavior (IConsistencyAware only if the maintainer chose Design Choice 4 B).
2. Unit, guard, DI and integration tests.

KEY RULES:
- A request without the attribute costs one static read; never reflect per request.
- A wait that errors or times out is never swallowed or reported as consistent; the result follows Design Choice 4; no token means status Unknown.
- The correlation id is never used as an aggregate id; the token comes from IRequestContext.Metadata.
- Never log the token value or EncinaError.Message.

REFERENCE FILES:
- src/Encina/Pipeline/Behaviors/QueryMetricsPipelineBehavior.cs, src/Encina.Marten/EventPublishingPipelineBehavior.cs
- tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs
```

</details>

### Phase 5: Read-Your-Writes (pull requests E5a and E5b)

E5a is the store and the consumer side; E5b is the token producer and the capture, so each builds and passes alone (E5a needs nothing of E5b; E5b needs E5a's guarantee).

<details>
<summary>Tasks</summary>

E5a:

1. **Create** `IReadYourWritesGuarantee.cs` (`RecordWriteAsync(string sessionId, ConsistencyToken token, ct)` and `EnsureAsync(string sessionId, string projectionName, TimeSpan timeout, ct)`, each `Task<Either<EncinaError, Unit>>`), `InProcessReadYourWritesGuarantee.cs` (singleton; a bounded dictionary with the sliding expiry, size cap and least-recently-used eviction of row C15, expiry read from `TimeProvider`; `EnsureAsync` waits through the monitor, and for a session with no entry (never written, expired or evicted) returns the outcome of Design Choice 8; the key of Design Choice 3), `ReadYourWritesKey.cs` (internal static injective key builder with the reserved `default` segment).
2. **Modify** `ConsistencyPipelineBehavior.cs` (consumer: when `context.Metadata` has no `encina.consistency.token` but has `encina.consistency.session`, it calls `IReadYourWritesGuarantee.EnsureAsync` with the attribute's read model and the wait timeout; with neither, Design Choice 8), `ServiceCollectionExtensions.cs`, `PublicAPI.Unshipped.txt` and the manifest (through `mechanical-fixer`).
3. Tests: new `InProcessReadYourWritesGuaranteeTests.cs` (record then ensure, expiry with a fake clock, size cap evicts the least recently used, an ensure for an expired or never-written session gives the Design Choice 8 outcome and never `Consistent`, missing tenant under the gate is `tenant_required`, two tenants with the same session id never share a token), new `tests/Encina.PropertyTests/EventualConsistency/ReadYourWritesKeyPropertyTests.cs` (distinct tenant and session pairs never build the same key; recorded positions are monotonic per session), new `ReadYourWritesGuardTests.cs`, edit `ConsistencyPipelineBehaviorTests.cs` (the session-id branch), edit E4's `ConsistencyPipelineBehaviorGuardTests.cs` (the constructor gains a parameter: the new `IReadYourWritesGuarantee? guarantee = null` is accepted as null and gets a valid-result test) and the DI test.

E5a constructor and registration rule: `ConsistencyPipelineBehavior` gains the constructor parameter `IReadYourWritesGuarantee? guarantee = null`. The guarantee is optional: `ServiceCollectionExtensions.cs` registers `InProcessReadYourWritesGuarantee` only under the read-your-writes option, so when it is not registered the parameter is null (the container supplies the default) and the session-id branch is inactive: a request carrying only `encina.consistency.session` is then treated as having no token (Design Choice 8). The DI test builds the provider with `ValidateOnBuild` and `ValidateScopes` both with and without the option.

E5b (token producer and capture; the behavior that connects the guarantee to the attribute):

4. **Create** `ProducesConsistencyTokenAttribute.cs` (marks a command whose committed position becomes a token), `IConsistencyTokenAccessor.cs` (scoped; `ConsistencyToken Current`, set by the producer for the application to return to its client), `ConsistencyTokenAccessor.cs` (its scoped implementation, a separate file), `CommittedPositionCapture.cs` (internal `DocumentSessionListenerBase` that reads `commit.GetEvents()` in `AfterCommitAsync` and keeps the highest `Sequence`; it is attached per session, not registered through `IConfigureMarten`, because a store-level listener is shared by every session and so has no per-session token), `ConsistencyTokenProducerBehavior.cs` (`IPipelineBehavior<TRequest, TResponse>`; follows `EventPublishingPipelineBehavior`: it attaches a new capture to the scoped `IDocumentSession` through `_session.Listeners.Add` before the handler and removes it in a `finally`, never throwing into the commit; after a `Right` result it sets `IConsistencyTokenAccessor.Current` and, when the request context carries `encina.consistency.session`, calls `RecordWriteAsync`; a `Left` result produces no token; requests without the attribute pass straight through). Whether a `Sequence` is populated after a quick append is the first assertion of its integration test.
5. **Modify** `ConsistencyAttributeCache.cs` (the same per-request-type static cache also holds the `[ProducesConsistencyToken]` flag, so the producer path reads the attribute once per request type), `ServiceCollectionExtensions.cs` (registers the open-generic producer behavior and the scoped accessor, only under the read-your-writes option), `PublicAPI.Unshipped.txt` and the manifest (through `mechanical-fixer`).
6. Tests: new `ConsistencyTokenProducerBehaviorTests.cs` (no attribute passes through; a `Right` sets the accessor and records against the session; a `Left` produces no token; the listener is removed after a throw), new `ConsistencyProducerGuardTests.cs`, new `ReadYourWritesIntegrationTests.cs` (write through a command with the attribute, the accessor holds the sequence, a lagging projection, a query carrying the token or the session id waits and returns after catch-up), edit the DI test.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
Issue #393 plan docs/plans/eventual-consistency-helpers-implementation-plan-393.md, phase 5 (two pull requests). E1-E4 merged; the maintainer answered Design Choices 2, 3 and 8 (the token, the store and its defaults of row C15, the no-entry outcome).

TASK:
1. E5a: IReadYourWritesGuarantee, InProcessReadYourWritesGuarantee, ReadYourWritesKey and the session-id branch of ConsistencyPipelineBehavior.
2. E5b: ProducesConsistencyTokenAttribute, IConsistencyTokenAccessor and ConsistencyTokenAccessor, CommittedPositionCapture (attached per session to the scoped IDocumentSession, never an IConfigureMarten listener) and ConsistencyTokenProducerBehavior.
3. Unit, property, guard and integration tests.

KEY RULES:
- The token has a named producer (ConsistencyTokenProducerBehavior) and consumer (ConsistencyPipelineBehavior); IRequestContext is immutable, so the application adds the token and session id to the context at its entry point.
- Tenant-qualified injective key; tenant "default" reserved and never invented; a missing tenant under the gate is a Left.
- A singleton never holds a scoped service; the store is bounded and expires through TimeProvider; nothing is called atomic.
- Never log the session id or token; the capture listener must not throw into the commit.

REFERENCE FILES:
- src/Encina.Marten/CommittedEventCollector.cs, src/Encina.Marten/EventPublishingPipelineBehavior.cs (per-session attach and remove)
```

</details>

### Phase 6: Reporter (pull request E6)

<details>
<summary>Tasks</summary>

1. **Create** `IConsistencyReporter.cs` (`ReportAsync(ConsistencyMetrics, ct)`), `ConsistencyMetrics.cs` (`sealed record ConsistencyMetrics(string ProjectionName, long EventsProcessed, long EventsPending, TimeSpan ProcessingLag, DateTimeOffset MeasuredAtUtc)`), `DefaultConsistencyReporter.cs` (reads every projection's status through the monitor's lag, builds the metrics with `TimeProvider`, and logs them by projection name; exporting is the meters and #535's gauge, not a second one).
2. **Modify** `ServiceCollectionExtensions.cs` (`TryAdd` of the reporter), `PublicAPI.Unshipped.txt` and the manifest (through `mechanical-fixer`).
3. Tests: new `DefaultConsistencyReporterTests.cs` (one report per projection, a `Left` from the monitor is returned), new guard tests, edit the DI test.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT:
Issue #393 plan docs/plans/eventual-consistency-helpers-implementation-plan-393.md, phase 6. E1-E5 merged.

TASK:
IConsistencyReporter, ConsistencyMetrics and DefaultConsistencyReporter with registration, unit and guard tests.

KEY RULES:
- Reuse the lag of the monitor and #535; never recompute it; no second health check (the lag health check is #535's S16).
- DateTimeOffset with the AtUtc suffix; time from TimeProvider; errors are Left, never swallowed.

REFERENCE FILES:
- src/Encina.EventualConsistency/MartenEventualConsistencyMonitor.cs (from E2)
```

</details>

### Phase 7: Observability and EventIds (pull request E7)

<details>
<summary>Tasks</summary>

1. **Create** `Diagnostics/ConsistencyDiagnostics.cs` (internal static: `ActivitySource` and `Meter` named `Encina.EventualConsistency`, instruments of row C7) and `ConsistencyLog.cs` (`[LoggerMessage]`, `internal static partial class`, ids 12700-12709 as in the allocation table).
2. **Modify** `src/Encina/Diagnostics/EventIdRanges.cs` (field `EventualConsistency = (12700, 12749)`), `src/Encina/PublicAPI.Unshipped.txt` (one line, through `mechanical-fixer`), `docs/engineering/eventid-block-registry.md` (a `Block | Area | Owner | Status` row and a `Name | Block | Area | Zone` row), `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`Encina.EventualConsistency` maps to `EventualConsistency`), `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs` (`AddSource` and `AddMeter` lines), the monitor, the behavior, the guarantee and the producer behavior (spans, instruments, logs), `.github/coverage-manifest/Encina.json` and `Encina.EventualConsistency.json`.
3. Tests: new `ConsistencyDiagnosticsTests.cs` (a listener sees the span and instruments; the timeout counter increments in both Design Choice 4 outcomes; no tag carries a token or session id); run `EventIdRegistryAgreementTests` and `EncinaEventIdAllocationTests`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT:
Issue #393 plan docs/plans/eventual-consistency-helpers-implementation-plan-393.md, phase 7. E1-E6 merged; the maintainer answered Design Choice 4 (the timeout counter increments in both outcomes).

TASK:
1. ConsistencyDiagnostics and ConsistencyLog; register EventIdRanges.EventualConsistency (12700, 12749) BEFORE using an id; registry rows; allocation map.
2. Wire spans, histogram, counter and logs into the monitor, behavior and guarantee.

KEY RULES:
- ADR-021 and ADR-054: ids packed 12700-12709 without gaps; names lowercase dotted, no _total, durations in seconds.
- Re-read docs/engineering/eventid-block-registry.md first: if 12700-12749 was taken meanwhile, take the next free 50 slot and say so in the PR.
- Never log or tag the token, session id, EncinaError.Message or a payload; exceptions go through ForLogging().

REFERENCE FILES:
- src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md
- src/Encina.Marten/Snapshots/SnapshotLog.cs, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

### Phase 8: Manual Resolution Resolver (pull request E8)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.DomainModeling/Concurrency/Resolvers/ManualResolutionResolver.cs` (`public sealed class ManualResolutionResolver<TEntity> : IConcurrencyConflictResolver<TEntity> where TEntity : class`; `ResolveAsync` null-checks its three entities with `ArgumentNullException.ThrowIfNull` and always returns `Left`; the DomainModeling package must not depend on this package, so the code follows its own convention (`Repository.MergeNotImplemented`, `Repository.ConcurrencyConflict` in `RepositoryErrors.cs`): `Repository.ManualResolutionRequired`, category `Conflict`, and the details dictionary is `ConcurrencyConflictInfo<TEntity>.ToDictionary()` (current, proposed and database entity) so a human can decide; never `Right`).
2. **Modify** `src/Encina.DomainModeling/PublicAPI.Unshipped.txt` and `.github/coverage-manifest/Encina.DomainModeling.json` (through `mechanical-fixer`).
3. Tests: new `tests/Encina.GuardTests/DomainModeling/Concurrency/ManualResolutionResolverGuardTests.cs` (null `current`, `proposed` and `database`; a valid call returns the `Left`), new `tests/Encina.UnitTests/DomainModeling/Concurrency/ManualResolutionResolverTests.cs` (always `Left`, category `Conflict`, the three entities are in the details), new `tests/Encina.PropertyTests/DomainModeling/Concurrency/ConflictResolverPropertyTests.cs` (FsCheck: the manual resolver is never `Right`; last-write-wins is deterministic and first-write-wins returns the database entity, pinning the existing resolvers' algebra the issue lists).

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT:
Issue #393 plan docs/plans/eventual-consistency-helpers-implementation-plan-393.md, phase 8. The maintainer answered Design Choice 5 (resolver gap only).

TASK:
ManualResolutionResolver<TEntity> in Encina.DomainModeling.Concurrency.Resolvers with unit and property tests.

KEY RULES:
- No new contract and no second resolver set: implement the existing IConcurrencyConflictResolver<TEntity>.
- The error carries category Conflict and the entities in its details; EncinaError.Message never reaches a log.
- PublicAPI line and manifest through mechanical-fixer.

REFERENCE FILES:
- src/Encina.DomainModeling/Concurrency/Resolvers/MergeResolver.cs, src/Encina.DomainModeling/Concurrency/ConcurrencyConflictInfo.cs
```

</details>

### Phase 9: Load Tests and Benchmarks (pull request E9)

<details>
<summary>Tasks</summary>

1. New `tests/Encina.LoadTests/EventualConsistency/ReadYourWritesLoadTests.cs` (concurrent `RecordWriteAsync` and `EnsureAsync` over many sessions and tenants; no lost update, the size cap holds) and new `tests/Encina.BenchmarkTests/EventualConsistency/ConsistencyBehaviorBenchmarks.cs` (BenchmarkDotNet through `BenchmarkSwitcher`: the behavior on a request type without the attribute, the hot path, against a bare handler), each project gets a `ProjectReference` to the package (two `.csproj` edits).
2. Run the load test locally with `DOTNET_JitObjectStackAllocationConditionalEscape=0`; results go to `artifacts/performance/`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 9</summary>

```text
CONTEXT:
Issue #393 plan docs/plans/eventual-consistency-helpers-implementation-plan-393.md, phase 9. E1-E5 merged; the maintainer answered Design Choice 3 (the in-process store and the size cap of row C15).

TASK:
Load tests for the read-your-writes store and a benchmark of the behavior's no-attribute path, with the two project references.

KEY RULES:
- BenchmarkSwitcher.FromAssembly(...).Run(args, config), never BenchmarkRunner.Run<T>(); verify the filter with --list flat first.
- Never Thread.Sleep; a load test never swallows an exception thrown by the code it drives; outputs under artifacts/.

REFERENCE FILES:
- tests/Encina.LoadTests, tests/Encina.BenchmarkTests (an existing pipeline-behavior benchmark)
```

</details>

### Phase 10: Documentation and Finalization (pull request E10)

<details>
<summary>Tasks</summary>

1. Through `docs-writer`: `docs/features/eventual-consistency.md` (configuration, the token and where it travels, `[EventuallyConsistent]` and its outcomes, read-your-writes on one node and scaled out, why lag is #535's, single-node versus scaled-out guidance), `src/Encina.EventualConsistency/README.md`, `docs/INVENTORY.md`, `ROADMAP.md` line for #393, and the ADR for Design Choices 1, 2, 3, 4, 7 and 8 (the scope, the token, the read-your-writes store defaults of row C15, the timeout outcome, the inline-read-model rule with `AsyncReadModels` and the no-token outcome; the number is assigned when the ADR pull request opens).
2. `changelog.d/393-eventual-consistency-helpers.added.md` through `mechanical-fixer`.
3. Build with zero warnings; every coverage flag reaches the targets below; the PR reports the measured per-file coverage.

</details>

<details>
<summary>Prompt for AI Agents — Phase 10</summary>

```text
CONTEXT:
Issue #393 plan docs/plans/eventual-consistency-helpers-implementation-plan-393.md, phase 10. All code merged; the answers to Design Choices 1 to 5, 7 and 8 recorded.

TASK:
1. Ask docs-writer for the guide, README, INVENTORY, ROADMAP lines and the ADR; the fragment through mechanical-fixer.
2. Report measured per-file coverage against the plan.

KEY RULES:
- Documentation never types coverage figures by hand (covref markers); public text never names a private client application.
- The guide states that the feature is Marten-only (ADR-027), that inline projections run after the commit and not in the same transaction, that with ThrowOnProjectionError false a failed inline projection leaves a stale read model after a successful save (#2153) how Design Choice 7 judges an inline read model (the `AsyncReadModels` list and `UseInlineProjections`), the retention defaults of row C15 and what happens to an expired session (Design Choice 8), where the token and the session id come from (the producer behavior and the application's entry point), and that conflict resolution is called by the application.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md, docs/features/
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| CAP theorem articles, Microsoft distributed data management, consistency patterns (named in the issue) | Eventual consistency in distributed systems | Motivation and the wait and read-your-writes contract |
| Marten async daemon (`WaitForNonStaleProjectionDataAsync`), Axon subscription query consistency (comparable products) | Wait-for-projection and read-your-writes tokens | Comparable products for the feature set |
| `AGENTS.md` sections 3 and 4 | ROP, fail-closed gates, `TimeProvider`, `AtUtc`, errors never swallowed | Rows C2, C4, C5, C8 |
| ADR-027, ADR-054, ADR-062 | Marten only; telemetry names and tenant tag; error categories | Scope, rows C4 and C7 |
| SPEC-002 DEC-006 | Gates fail closed | Row C5 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `ProjectionStatus`, `IProjectionManager`, `MartenProjectionManager` | `src/Encina.Marten/Projections/` | Source of positions and lag |
| #535 lag, `ProjectionLagHealthCheck`, `encina.projections.lag_seconds` (planned) | `docs/plans/extended-projections-implementation-plan-535.md` | Time lag, health check and gauge; reused, not duplicated |
| `IConcurrencyConflictResolver<T>`, `ConcurrencyConflictInfo<T>`, the three resolvers | `src/Encina.DomainModeling/Concurrency/` | The resolver contract and the home of `ManualResolutionResolver` |
| `CommittedEventCollector` | `src/Encina.Marten/CommittedEventCollector.cs` | Pattern for the committed-position listener |
| `IRequestContext.Metadata` | `src/Encina/Abstractions/IRequestContext.cs` | Carrier of the token |
| `QueryMetricsPipelineBehavior`, `EventPublishingPipelineBehavior` | `src/Encina/Pipeline/Behaviors/`, `src/Encina.Marten/` | Behavior shape |
| `MultiTenancyMarker`, `IRequestContext.TenantId` | `src/Encina/Abstractions/` | Tenant gate |
| `MartenFixture` and `[Collection(MartenCollection.Name)]` | `tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs` | Real Marten on PostgreSQL |
| `EncinaEventIdAllocationTests`, `EventIdRegistryAgreementTests` | `tests/Encina.UnitTests/Testing/Architecture/` | Allocation map and registry |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.EventualConsistency` (new field `EventualConsistency`) | `12700-12749`, ids 12700-12709 used | Area Core and messaging. First free 50-id slot after the plan claims on main through 12599 and the sibling claims of this family (#327 12600-12649, #331 12650-12699); the registry has no reservation above 12199 on `e6d03e23d`. E7 re-reads the registry before registering. Ids: 12700 wait completed, 12701 wait timed out, 12702 projection status unavailable, 12703 write recorded, 12704 ensure satisfied, 12705 entries evicted, 12706 manual resolution required, 12707 consistency operation failed, 12708 report failed, 12709 tenant required |

### Estimated File Count

| PR | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|-------------|-----------|--------------|----------|-------|-------|--------------|
| E1 | 1 (csproj) | 0 | 0 | 5 (test csproj) | 1 | 3 (slnx, two PublicAPI) | 10 | ~150 |
| E2 | 6 | 0 | 5 | 0 | 1 | 1 (PublicAPI.Unshipped) | 13 | ~1,050 |
| E3 | 1 (`ServiceCollectionExtensions.cs`) | 1 (`Encina.Marten/ServiceCollectionExtensions.cs`) | 2 | 1 (Marten DI test) | 2 (`Encina.Marten.json`, package) | 1 | 8 | ~500 |
| E4 | 3 | 1 (`ServiceCollectionExtensions.cs`) | 4 | 1 (DI test) | 1 | 1 | 11 | ~1,000 |
| E5a | 3 | 2 (`ServiceCollectionExtensions.cs`, `ConsistencyPipelineBehavior.cs`) | 3 | 3 (DI test, behavior test, behavior guard test) | 1 | 1 | 13 | ~900 |
| E5b | 5 (`ProducesConsistencyTokenAttribute.cs`, `IConsistencyTokenAccessor.cs`, `ConsistencyTokenAccessor.cs`, `CommittedPositionCapture.cs`, `ConsistencyTokenProducerBehavior.cs`) | 2 (`ServiceCollectionExtensions.cs`, `ConsistencyAttributeCache.cs`) | 3 | 1 | 1 | 1 | 13 | ~1,100 |
| E6 | 3 | 1 | 2 | 1 | 1 | 1 | 9 | ~600 |
| E7 | 2 | 7 (`EventIdRanges.cs`, `PublicAPI.Unshipped.txt` of `Encina`, OpenTelemetry registration, monitor, behavior, guarantee, producer behavior) | 1 | 1 (`EncinaEventIdAllocationTests.cs`) | 2 (`Encina.json`, package) | 1 (registry) | 14 | ~950 |
| E8 | 1 | 0 | 3 | 0 | 1 (`Encina.DomainModeling.json`) | 1 (`PublicAPI.Unshipped.txt` of `Encina.DomainModeling`) | 6 | ~400 |
| E9 | 0 | 0 | 2 | 2 (two test csproj) | 0 | 0 | 4 | ~300 |
| E10 | 0 | 0 | 0 | 0 | 0 | 6 (guide, README, INVENTORY, ROADMAP, ADR, fragment) | 6 | ~450 |
| **Total** | **25** | **14** | **25** | **15** | **11** | **17** | **107** | **~7,400** |

Column check: 25 + 14 + 25 + 15 + 11 + 17 = 107 = 10 + 13 + 8 + 11 + 13 + 13 + 9 + 14 + 6 + 4 + 6. Interface changes: none to existing interfaces (`IProjectionManager`, `IConcurrencyConflictResolver` and `IPipelineBehavior` are only consumed or implemented); `IEventualConsistencyMonitor` has one implementer (this plan) and no fake; `ManualResolutionResolver` is a new implementer of `IConcurrencyConflictResolver` that nothing else needs to know. `new MartenEventualConsistencyMonitor(` sites exist only in the plan's own tests; `Encina.Marten` gains one public method and no changed constructor. The orchestrator recounts with a grep on the branch when it writes each brief.

Per-file coverage targets (percent of coverable lines; the existing-file baseline is read from `.github/coverage-manifest/*.json` on `origin/main` `e6d03e23d` and a target is never lowered; new rows are added in the pull request that creates the file, which reports the measured per-file coverage against these; guard tests reach constructor and argument checks only, so guard targets are 15 to 30, chosen for that reason and not measured):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `IEventualConsistencyMonitor.cs`, `IReadYourWritesGuarantee.cs`, `IConsistencyReporter.cs`, `IConsistencyTokenAccessor.cs` | 0 | 0 | 0 | 0 | 0 | Interfaces with no executable code; behavior is covered through the implementations (`IConsistencyAware` exists only under Design Choice 4 B and gets its row then) |
| `ConsistencyToken.cs` | 90 | 0 | 0 | 85 | 0 | Comparison branches by unit; monotonicity by property; a value type, no reference parameter |
| `ConsistencyModels.cs`, `ConsistencyMetrics.cs` | 80 | 0 | 0 | 0 | 0 | Positional records with no validation (row C13): no executable null-check code for a guard test to reach; property access by unit |
| `EventualConsistencyErrorCodes.cs` | 0 | 0 | 0 | 0 | 0 | Constants only; exercised through every failure test |
| `MartenEventualConsistencyMonitor.cs` | 90 | 20 | 70 | 0 | 70 | Poll, timeout and `Left` branches by unit with a fake clock; contract over a substituted manager; integration against a real lagging projection |
| `EventualConsistencyOptions.cs` | 95 | 0 | 0 | 0 | 0 | Table-driven range and default checks |
| `EventuallyConsistentAttribute.cs`, `ConsistencyAttributeCache.cs` | 95 | 0 | 0 | 0 | 0 | Defaults and the read-once cache by unit |
| `ConsistencyPipelineBehavior.cs` | 90 | 15 | 0 | 0 | 60 | Pass-through, check, wait, timeout and error branches by unit; one real wait by integration |
| `InProcessReadYourWritesGuarantee.cs` | 90 | 20 | 0 | 70 | 60 | Expiry, cap and tenant branches by unit with a fake clock; monotonicity by property; capture and ensure by integration |
| `ReadYourWritesKey.cs` | 95 | 0 | 0 | 90 | 0 | Pure encoding branches (unit) plus injectivity (property) |
| `CommittedPositionCapture.cs` | 40 | 0 | 0 | 0 | 80 | A Marten session listener attached per session: the real commit is the only honest test (integration); unit covers the empty-commit branch |
| `ConsistencyTokenProducerBehavior.cs`, `ProducesConsistencyTokenAttribute.cs` | 90 | 15 | 0 | 0 | 60 | Pass-through, `Right`, `Left` and listener-removal branches by unit; the real capture by the E5b integration test; guard reaches the behavior constructor only |
| `ConsistencyTokenAccessor.cs` | 95 | 0 | 0 | 0 | 0 | A scoped holder of one `ConsistencyToken` (set once per request, `default` before it is set); no reference parameter is validated; the interface `IConsistencyTokenAccessor.cs` has no executable code and target 0 on every flag |
| `DefaultConsistencyReporter.cs` | 90 | 25 | 0 | 0 | 0 | Report and `Left` branches with a substituted monitor |
| `Diagnostics/ConsistencyDiagnostics.cs` | 80 | 0 | 0 | 0 | 0 | Instruments reached by the listener test; internal static, no validated parameter |
| `ConsistencyLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated `[LoggerMessage]` partial class with no hand-written lines to cover |
| `ServiceCollectionExtensions.cs` (new package) | 95 | 40 | 0 | 0 | 0 | Registration branches by the DI test; null-argument checks by `ServiceCollectionExtensionsGuardTests.cs` (E3). The 40 is unmeasured and below the Marten package's own measured target (unit 95, guard 65), because this file has fewer extension methods with validated arguments |
| `Encina.Marten/ServiceCollectionExtensions.cs` (existing) | 95 | 65 | 0 | 0 | 0 | Unchanged from the manifest (unit 95, guard 65); the edited DI test covers the new public helper |
| `DomainModeling/Concurrency/Resolvers/ManualResolutionResolver.cs` | 100 | 25 | 0 | 90 | 0 | One method, always `Left`: unit and property reach every line; `ManualResolutionResolverGuardTests.cs` (E8) asserts that a null `current`, `proposed` or `database` entity is an `ArgumentNullException` (the existing resolvers do not check; the new one does, because it puts the three entities in the error details) |
| `Encina/Diagnostics/EventIdRanges.cs` (existing, `Encina.json`) | 95 | 0 | 0 | 0 | 0 | Unchanged from the manifest (unit 95); constants measured by the allocation and registry agreement tests |
| `Encina.OpenTelemetry/ServiceCollectionExtensions.cs` (existing) | 90 | 35 | 0 | 0 | 0 | Unchanged from the manifest (unit 90, guard 35); the new lines run inside a method its existing tests already execute |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #393 - eventual consistency helpers for Encina.Marten - in eleven small pull requests
(E1 to E10, with E5 split into E5a and E5b), in order. Plan: docs/plans/eventual-consistency-helpers-implementation-plan-393.md.

PROJECT CONTEXT:
- Encina .NET 10 / C# 14, pre-1.0, no [Obsolete], no compatibility layers. Edit with Edit/Write only; PublicAPI lines, manifests and
  changelog through mechanical-fixer; the guide, README and ADR through docs-writer.
- Marten 9.38.0 on PostgreSQL (ADR-027, Marten only). The new package is Encina.EventualConsistency; lag is #535's and the resolver
  contract is IConcurrencyConflictResolver<TEntity>: create neither a second lag calculation nor a second resolver set.
- Do not build a conflict-resolution runner (Design Choice 5), a provider-neutral probe or a shared cache store.

IMPLEMENTATION OVERVIEW:
1. E1 skeleton; E2 token, models, monitor; E3 options, registration, public Marten helper.
2. E4 attribute and pipeline behavior; E5a read-your-writes store and the session branch; E5b token producer and per-session capture; E6 reporter.
3. E7 diagnostics, ConsistencyLog, EventId range 12700-12749 (ids 12700-12709); E8 ManualResolutionResolver.
4. E9 load tests and benchmark; E10 documentation and the changelog fragment.

KEY PATTERNS:
- ROP: every method returns Task<Either<EncinaError, T>>; a Left while waiting is returned, never swallowed or read as consistent; EncinaError.Message never reaches a log or tag.
- Fail closed: missing tenant under the gate, missing read model, timeout (Design Choice 4) all deny; the tenant "default" is reserved and never invented; keys are injective.
- ADR-062 categories per plan row C4; ADR-054: no _total, no tokens or session ids in tags. Time only from TimeProvider.
- A request without the attribute costs one static read; singletons never hold scoped services.
- Guard tests for every public constructor and method parameter; a nullable parameter that accepts null gets a valid-result test.

REFERENCE FILES:
- src/Encina.Marten/Projections/ (ProjectionStatus, IProjectionManager), src/Encina.Marten/CommittedEventCollector.cs
- src/Encina.DomainModeling/Concurrency/, src/Encina/Pipeline/Behaviors/, src/Encina/Diagnostics/EventIdRanges.cs
- docs/plans/extended-projections-implementation-plan-535.md, docs/engineering/eventid-block-registry.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ⏭️ | Caching of consistency checks and the shared read-your-writes store (Design Choice 3 B) are not built; aggregate and read-model caching belongs to #697 (open); no separate issue because #697 is the named owner |
| 2 | OpenTelemetry | ✅ Phase 7 | `Encina.EventualConsistency` source and meter, span and instruments of row C7; lag stays #535's gauge |
| 3 | Structured Logging | ✅ Phase 7 | `ConsistencyLog` ids 12700-12709 of `EventualConsistency`; projection name, outcome and error code only |
| 4 | Health Checks | ⏭️ | The lag health check is #535's `ProjectionLagHealthCheck` (its pull request S16, issue open); the issue itself says to reuse it, so this plan adds none and opens no separate issue |
| 5 | Validation | ✅ Phase 3 | Options and argument validation return `Validation` or fail at startup; there is no user input and no pipeline validation behavior |
| 6 | Resilience | ❌ N/A | Conditional on Design Choice 5 (pending): under A nothing in this package retries a conflict resolution; the wait is a bounded poll of an in-process manager; becomes ✅ only with a resolution runner (B) |
| 7 | Distributed Locks | ❌ N/A | Conditional on Design Choice 5 (pending): no conflict-resolution runner under A, and the read-your-writes store is in-process; becomes ✅ with a runner (B) using ADR-052 outcomes |
| 8 | Transactions | ❌ N/A | The monitor only reads positions; there is no unit of work to join, and transactional conflict resolution needs the runner of Design Choice 5 B |
| 9 | Idempotency | ❌ N/A | Waits and checks are read-only and repeatable; idempotent conflict resolution needs the runner of Design Choice 5 B |
| 10 | Multi-Tenancy | ✅ Phase 5 (E5a) | The read-your-writes key is tenant-qualified and injective and the gate fails closed (Design Choice 3, row C5); per-tenant projections and lag arrive with #326 (open, plan merged) |
| 11 | Module Isolation | ❌ N/A | Projections and streams carry no module identifier in `Encina.Marten` today; the real type is `IModuleExecutionContext`, the issue's `IModuleContext` does not exist |
| 12 | Audit Trail | ❌ N/A | The package records no state change: waits and checks are reads and the manual resolver only returns a `Left`; auditing a resolution decision needs the runner of Design Choice 5 B (`IOperationAuditStore` would then apply) |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| `ProjectionStatus` and `IProjectionManager` | Merged | `src/Encina.Marten/Projections/` |
| `IConcurrencyConflictResolver<TEntity>` and the resolvers | Merged | `src/Encina.DomainModeling/Concurrency/` (#287, closed) |
| Marten integration fixture | Merged | `MartenFixture` |
| A live writer of `ProjectionStatus.LastProcessedPosition` and `EventLag` for async projections: the #535 worker (its pull request S4) | Not merged (today only rebuilds write the position: `MartenProjectionManager.cs` lines 270 and 286) | **Required before E4 and E5**: without it every `WaitForConsistencyAsync` times out and the lag is stale; E1 to E3 and E6 to E10 do not depend on it, E4's and E5's integration tests need it, and E4's first probe asserts it |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| Extended projections (lag in time, lag health check, gauge) beyond the worker above | #535 | The time-based lag, the health check and the gauge |
| Blue-green rebuild | #324 | Catch-up lag during a rebuild is a source for the monitor |
| Per-tenant Marten sessions | #326 | Tenant-scoped monitoring |
| Tenant tag helper | #2676 | E7 adds the tenant tag when it has merged |
| Aggregate cache | #697 | Shared state for Design Choice 3 B would follow it |

---

## Next Steps

1. Link this plan from #393 and ask the maintainer to answer Design Choices 1 to 5, 7 and 8 when work starts (the issue's D1 to D4 are Design Choices 1 to 4; Design Choices 5, 7 and 8 are this plan's own Dilemmas). Before E4 starts, the #535 worker (S4) must have landed (Required prerequisite). Design Choice 6 is settled; it depends on the existing types and #287 (resolvers) only, not on any answer; the live writer of the position is the Required prerequisite on #535's worker (Design Choice 7). The `wait_timeout` category in row C4 follows Design Choice 4; the defaults of rows C12, C14 and C15 are confirmed together with Design Choices 4, 7 and 3.
2. Implement E1 to E8 in order, then E9; E10 last. The orchestrator opens one sub-issue per pull request when it writes the briefs.
3. Maintainer action: amend the acceptance criteria and the Cross-Cutting table of #393 that name `IConflictResolver<TState>`, a Resilience and Distributed Lock integration of conflict resolution, the `conflicts_resolved` counter and `Encina.Caching.*` to the outcome of this plan (this plan never comments on an issue); ADR-027 excludes `Encina.EventStoreDB` from new features.
