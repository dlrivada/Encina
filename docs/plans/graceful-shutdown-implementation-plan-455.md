# Implementation Plan: `Encina.GracefulShutdown` - Kubernetes Graceful Termination

> **Issue**: [#455](https://github.com/dlrivada/Encina/issues/455)
> **Type**: Feature (new package, `status:approved`, `new-package`)
> **Related**: #454 (probes and the readiness contract), #2396 (processor liveness), #272 (cache write-behind drain), #1609, #4392 and #4393 (consumer lifecycle and resilience), #2385 (outbox transport publisher), #622 (health umbrella), ADR-054 D5, ADR-018, ADR-050, ADR-062
> **Complexity**: High (a new package, a hook into every outbox processor, ten providers to prove)
> **Estimated Scope**: ~700 lines of production code + ~1,900 lines of tests, in nine pull requests (G0 to G8, G8 only under Design Choice 4 option B) of at most 15 files

---

## Summary

### What exists today (read on 2026-12-02, main `e396b43cd`)

- There is no `Encina.GracefulShutdown` directory in `src` and no `IInFlightRequestTracker`, `IShutdownOrchestrator` or `InFlightTrackingBehavior`. Nothing coordinates a stop.
- `OutboxProcessorBase` (`src/Encina.Messaging/Outbox/OutboxProcessorBase.cs`) is a `BackgroundService` whose `ExecuteAsync` is `sealed`. It loops `ProcessPendingMessagesAsync(stoppingToken)` (a private method) then `Task.Delay(ProcessingInterval, stoppingToken)`. The `stoppingToken` is also the token of every publish and `MarkAsProcessedAsync` of the batch (`OutboxBatchProcessor` line 123 stops between messages, lines 179 to 197 pass the token to the publish and the mark). A stop therefore cuts the current batch: a message published but not yet marked is delivered again later (the file's own remarks describe the `unsaved` outcome). It has no flush entry point.
- Eight classes derive from `OutboxProcessorBase` and cover the ten database providers: `ADO.SqlServer`, `ADO.PostgreSQL`, `ADO.MySQL`, `Dapper.SqlServer`, `Dapper.PostgreSQL`, `Dapper.MySQL`, `EntityFrameworkCore` (one class for the three EF Core providers) and `MongoDB`. `ScheduledMessageProcessor` (`src/Encina.Messaging/Scheduling`) is a single `BackgroundService` class used by every provider and also loops with `Task.Delay(ProcessingInterval, stoppingToken)`.
- **The stores have no claim or lease concept.** `IOutboxStore` has `GetPendingMessagesAsync`, `MarkAsProcessedAsync`, `MarkAsFailedAsync`, `MarkAsExhaustedAsync`, counts, `RequeueExhaustedAsync` and `SaveChangesAsync`; `IScheduledMessageStore` has `GetDueMessagesAsync`, `MarkAsProcessedAsync`, `MarkAsFailedAsync`, `RescheduleRecurringMessageAsync`, `CancelAsync`, `SaveChangesAsync`. A search of the outbox and scheduling store folders for `SKIP LOCKED`, `UPDLOCK`, `READPAST` and `FOR UPDATE` finds nothing, and no row carries a claimant or lease column. A row a stopped instance has read is simply still pending, and any instance (or the next start) reads it again. The options B and C of the issue's Dilemma D2 ("release the claim", "let claims expire") rest on a premise that does not hold; the options are restated in Design Choice 2. The issue's `ReleaseScheduledMessages` option has nothing to release and is dropped.
- `IHostedLifecycleService` is already used in the repository (`SignalRAllowListStartupCheck`, `OperationAuditMaskingStartupValidator`, `CryptoShreddingStartupValidationHostedService`, `AuditProjectionErrorPolicyStartupGuard`), each a startup check; none uses `StoppingAsync`. `IHostApplicationLifetime` is not used anywhere in `src`.
- `EncinaHealthCheck` (`src/Encina.Messaging/Health`) is the base of the readiness check; `AddEncinaHealthChecks` in `Encina.AspNetCore` adds one registration named `encina`, tagged `encina` and `ready`, that wraps every registered `IEncinaHealthCheck` in `CompositeEncinaHealthCheck` and ignores their individual tags (`HealthCheckBuilderExtensions.cs` lines 69-92), so a tag set on the readiness check cannot be enforced through it (register row C8). `IRequestContext.CorrelationId` is a `string`, so the issue's `TrackRequest(Guid correlationId)` has no value to pass.
- `IPipelineBehavior<TRequest, TResponse>.Handle` returns `ValueTask<Either<EncinaError, TResponse>>`; satellite behaviors register with `TryAddEnumerable(ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), ...))` (`Encina.AspNetCore/ServiceCollectionExtensions.cs` line 207), and their position is governed by the ordering code in `src/Encina/Pipeline/Ordering`.
- Distributed locks: `IDistributedLockProvider.TryAcquireAsync` returns an `IAsyncDisposable?` that releases the lock when disposed on `main` (`src/Encina.DistributedLock`); this describes the current contract, which ADR-052 changes to `Either<EncinaError, Option<ILockHandle>>`, and the release-on-dispose behavior is what this plan relies on. Provider packages on `main`: `InMemory`, `Redis`, `SqlServer`; PostgreSQL, MySQL, Azure Blob and DynamoDB are #207 to #210 and not on `main`, so the issue's "each of the 7 providers" cannot be verified today.
- `IOperationAuditStore` lives in `Encina.Security.Audit` (`src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs`; `RecordAsync` returns `ValueTask<Either<EncinaError, Unit>>`), registered by `AddEncinaAudit` (`ServiceCollectionExtensions.cs` line 79); one package must reference the other for the audit record (Design Choice 4). #272's `ShutdownDrainTimeout` is not in `src` (plan only).
- Per the .NET host documentation (not code of this repository), ASP.NET Core and Kestrel stop accepting connections and wait for in-flight HTTP requests up to `HostOptions.ShutdownTimeout` (30 seconds by default); the generic host calls every `IHostedLifecycleService.StoppingAsync` before any `StopAsync`, and `GenericWebHostService.StopAsync` (which stops Kestrel) is one of the `StopAsync` calls. So work done in `StoppingAsync` happens while the server still accepts connections, and while the processors are still looping, which is why Design Choice 2 needs a gate.

### What this plan delivers

- A new opt-in package `Encina.GracefulShutdown`: `GracefulShutdownOptions` (validated against `HostOptions.ShutdownTimeout`), `ShutdownState`, `IInFlightRequestTracker` and its implementation, `IShutdownHook`, `IShutdownOrchestrator` and its implementation, `GracefulShutdownHostedService` (an `IHostedLifecycleService` that runs the sequence in `StoppingAsync`), `ShutdownReadinessHealthCheck`, `InFlightTrackingBehavior<,>`, `OutboxFlushHook` and `AddEncinaGracefulShutdown`.
- In `Encina.Messaging`: a public `IFlushableProcessor` implemented by `OutboxProcessorBase` and `ScheduledMessageProcessor`, with a gate that serializes the processor loop and the flush (Design Choice 2).
- Telemetry on `Encina.GracefulShutdown`: one `ActivitySource` and one `Meter` (a phase-duration histogram in seconds and an in-flight gauge), logs with EventIds 60500-60505.
- Proof on all ten database providers: the flush lives in the shared processors, so there is no per-provider production code, but the integration tests run on the ten providers.
- Shared pieces and owner: this plan owns the tracker, orchestrator, hook contract and `IFlushableProcessor`; #454 owns the probe endpoints and tags the readiness check plugs into; #2396 owns processor heartbeats; #272 and any other drain implement `IShutdownHook` in their own plans.
- Affected packages: `Encina.GracefulShutdown` (new), `Encina.Messaging`, `Encina` (EventId registration). `Encina.AspNetCore` and `Encina.OpenTelemetry` need no change.

---

## Design Choices

<details>
<summary><strong>1. How in-flight work is tracked (issue Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `InFlightTrackingBehavior<,>` in the Encina pipeline, on by default when the package is registered** (`TrackInFlightRequests` true) | Also covers handlers started by messaging or scheduling, not only HTTP; one count for the drain | An extra behavior on the path of every request and a per-request disposable (two interlocked operations) |
| **B) Rely on the host and Kestrel to drain HTTP requests and track only background processors** (`TrackInFlightRequests` false, the behavior is not registered) | No per-request cost, no new behavior | Handlers started by messaging or scheduling are not waited for |

### Chosen Option: **A - behavior on by default** (recommended, pending the maintainer)

### Rationale

- A wins for services that process messages or scheduled work; B wins for HTTP-only services where Kestrel already drains. Both are reachable by the option, so only the default is open; A is recommended because a silent wrong default (no tracking) loses work while a tracked request costs nanoseconds, and the package is opt-in already. The benchmark of Phase 6 measures the cost.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. What the shutdown does with durable work in progress (issue Dilemma D2, restated)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Flush**: pause the loop, run batches until the pending set is empty or `OutboxFlushTimeout` expires, with a token that is not the stopping token | Messages leave before the pod dies; no message is left half-delivered by a cancelled batch | Needs the broker or consumer to be reachable at shutdown; spends the grace period; needs the new `IFlushableProcessor` and a gate between loop and flush |
| **B) Finish the current batch, then stop**: the batch runs with a token separate from the stopping token and no further batch starts | Bounded; no broker dependency beyond the batch; the cut-off tail of today's batch disappears | The same gate and token change as A; rows not yet read wait for the next start or another instance |
| **C) Do nothing special** (today): the stopping token cancels the batch between messages | No code | A message published but not marked is delivered again, absorbed only if the receiver deduplicates (Inbox); the pending rows wait for the next start |

### Chosen Option: **A - flush** (recommended, pending the maintainer)

### Rationale

- The issue's premise for B and C ("release the claim", "let claims expire") does not hold: there is no claim or lease (see Summary), so a row a dying instance read is pending for every instance at once, and C means "rows wait until some instance next reads them", not "until a lease expires". A wins when downstream latency matters and rolling updates are frequent; B wins when the broker may be draining too or several replicas exist and the maintainer wants no new loop behavior beyond the batch; C wins for low-volume services where a delay and an occasional duplicate are acceptable. The outbox is at-least-once and its rows are durable, so no option loses a message. The same choice applies to `ScheduledMessageProcessor` for due messages; scheduled messages that are not due are never flushed early.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Where the pre-stop delay lives (issue Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) In the application**: `PreStopDelay` inside `StoppingAsync` (the original proposal; `0` disables it) | Works in images without a shell (distroless, chiseled); travels with the library | The delay is spent inside the process and must fit `ShutdownTimeout` and `terminationGracePeriodSeconds` |
| **B) The Kubernetes `preStop` hook** (a `sleep` or the native sleep action) in the pod spec | The application stays free of platform timing; the manifest owns the delay | Depends on the manifest; an image without `sleep` cannot use the exec form |

### Chosen Option: **A - in the application** (recommended, pending the maintainer)

### Rationale

- A wins when images have no shell or the library ships with its defaults; B wins when the platform team owns the manifests and wants one place for timing. A is recommended because setting `PreStopDelay` to zero turns it into B without a code change.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Where the shutdown audit record is written</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.GracefulShutdown` references `Encina.Security.Audit` and writes through `IOperationAuditStore` when one is registered** | The issue's row 12 is delivered by the package itself; no change to `Encina.Security.Audit` | A process-level package gains a dependency on the security audit package and its store contract |
| **B) The hook contract is the integration point**: `Encina.Security.Audit` ships its own `IShutdownHook` that records the initiation before the drain; delivered by Phase 8 (G8) of this plan | `Encina.GracefulShutdown` stays free of the audit package; the same mechanism serves #272 and any other drain | The dependency moves, it does not disappear: `Encina.Security.Audit` gains a project reference to `Encina.GracefulShutdown`, which therefore owns the `IShutdownHook` contract (and must stay a leaf package that never references the audit package); an extra pull request (G8) |

### Chosen Option: **B - hook in the audit package, delivered by G8** (recommended, pending the maintainer)

### Rationale

- A wins when the maintainer wants the audit row inside this package's own pull requests and accepts the dependency on the security audit package; B wins when the shutdown package should stay free of security packages and the audit package may depend on a small contract package. B is recommended because the hook contract is already the integration point for #272 and the consumers. Under B the audit hook is carried by this plan (Phase 8, with files, targets and tests), not by a separate issue; under A, G8 puts the hook in this package (`AuditShutdownHook.cs`, with a project reference to `Encina.Security.Audit`).

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Shape of the sequence: when readiness turns off and whether there is a release phase</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Readiness reports Unhealthy from the start of the pre-stop delay (state `PreStop`); requests are still served until the drain starts; hooks run in one ordered list; resources are released by the host's own disposal after the stop** | A probing load balancer sees the instance leave during the delay, which is what the delay is for; no phase without an implementer | Differs from the issue's literal order (delay, then readiness off) and drops its separate release step |
| **B) The issue's literal sequence**: delay first, then readiness off, drain, flush, an explicit release phase for hooks | Matches the issue text; a release extension point exists | Readiness turns off after the wait it was meant to cover; the release phase has no implementer in this plan (locks release through their handles, connections through the container) |

### Chosen Option: **A - readiness at the start, one hook list** (recommended, pending the maintainer)

### Rationale

- A wins for load balancers that probe readiness; B wins if the maintainer wants literal conformity with the issue or expects hosts to add release-time hooks. Liveness is untouched in both so the pod is not restarted mid-drain.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Tenant tag on the shutdown instruments (ADR-054 D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No tenant tag**: the instruments describe the process (phase durations, in-flight count of the whole instance) and no tenant exists at shutdown; the in-flight tracker is anonymous (C3) | No cardinality growth; no tenant needed when the host stops | ADR-054 D4 (Accepted 2026-10-22) says that when multi-tenancy is enabled the tenant id is a span attribute and a metric tag "in every package", the rule of SPEC-002 AC-044, with the key, the on/off rule and the value owned by #2676. A is an exception to that Accepted ADR and a SPEC criterion and needs an amendment of ADR-054 D4 (or a recorded exception) approved by the maintainer. With multi-tenancy off, A and ADR-054 D4 give the same result |
| **B) A tenant tag on the in-flight gauge and the request spans** when multi-tenancy is on, with the value taken through the helper of #2676 from the request context | Follows ADR-054 D4 and AC-044 literally; shows which tenant holds the drain | The tracker becomes per-tenant (it counts anonymously today); needs the helper of #2676 on `main`; the phase histogram and the `encina.shutdown` spans still have no tenant |

### Chosen Option: **A - no tenant tag** (recommended, pending the maintainer; the price is the ADR-054 D4 amendment above)

### Rationale

- A wins because shutdown is a process event; B wins when the maintainer does not want an exception to ADR-054 D4 and AC-044. The same question is #264 Design Choice 4 for the queue gauges; the two can be answered together. No tenant-qualified id is built in either option, so the reserved `default` tenant segment is not involved.

**Class:** Dilemma

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | A new package `Encina.GracefulShutdown`, opt-in through `AddEncinaGracefulShutdown`, referencing `Encina` and `Encina.Messaging` (for `EncinaHealthCheck` and the flush contract) and not `Encina.AspNetCore` | Settled | The issue is `status:approved` with `new-package`; `AGENTS.md` section 1 (every feature opt-in) |
| C2 | The sequence runs in `IHostedLifecycleService.StoppingAsync`, the generic host contract; no custom signal handling and no `IHostApplicationLifetime` callback | Trivial | `IHostedLifecycleService` precedent in `SignalRAllowListStartupCheck.cs`; the .NET host documentation (every `StoppingAsync` runs before any `StopAsync`) |
| C3 | `TrackRequest()` takes no argument and returns an `IDisposable`; the count is anonymous | Trivial | `IRequestContext.CorrelationId` is a `string`, not a `Guid` |
| C4 | `WaitForDrainAsync(TimeSpan, CancellationToken)` returns `Task<bool>` (drained, or the timeout expired) so the orchestrator can log the remaining count | Trivial | `AGENTS.md` section 3 (a timeout is logged, never reported as success) |
| C5 | When `InFlightTrackingBehavior` is registered (`TrackInFlightRequests` true, Design Choice 1 option A), requests arriving once the drain has started (`ShutdownState` at or past `Draining`, the states of Design Choice 5 option A) get a `Left` with code `GRACEFUL_SHUTDOWN_REFUSED`, ADR-062 category `Unavailable`; during `PreStop` they are served. Under the other options the states and the refusal follow the maintainer's answer | Trivial | ADR-062 category table (`Unavailable` is the transient-refusal row); the behavior and the states are the recommended options, not settled facts |
| C6 | `GracefulShutdownOptions` defaults: `PreStopDelay` 5 s, `DrainTimeout` 10 s, `FlushOutbox` true, `OutboxFlushTimeout` 10 s, `HookTimeout` 5 s, `TrackInFlightRequests` true. They sum to 25 s with the outbox flush and no other hook (5 + 10 + 10), which passes C7 against the 30 s `HostOptions.ShutdownTimeout`, and one additional hook (5 s) brings it to exactly 30 s | Trivial | `HostOptions.ShutdownTimeout` default; the departures from the issue's sample are justified in C20 |
| C7 | Startup validation: every delay is not negative and `PreStopDelay + DrainTimeout + (FlushOutbox ? OutboxFlushTimeout : 0) + HookTimeout x (number of registered hooks other than `OutboxFlushHook`)` is not above `HostOptions.ShutdownTimeout`; the outbox flush hook counts once, with `OutboxFlushTimeout` (C16), never with `HookTimeout`. The default configuration therefore passes (25 s, C6). A violation fails at host start with error code `GRACEFUL_SHUTDOWN_INVALID_OPTIONS` (`Validation`) | Trivial | `EncinaNATSOptionsValidator.cs` is the startup validation precedent (`IValidateOptions` with `ValidateOnStart`) |
| C8 | The readiness check is `ShutdownReadinessHealthCheck`, name `encina-graceful-shutdown`; Healthy while `Running`, Unhealthy from `PreStop` on (the state is Design Choice 5 option A); `Data` holds the state name only. It is an `IEncinaHealthCheck` and, through `AddEncinaHealthChecks`, runs inside the `ready`-tagged `encina` composite; its own tags cannot be enforced there (the composite ignores them). The README states the restriction: do not pass a `live` tag to `AddEncinaHealthChecks`, or the shutdown check enters liveness and the pod is restarted mid-drain; the guarantee that it is never `live` depends on #454 or #203 (per-check tags) or on a separate registration | Trivial | `AGENTS.md` section 6 row 4; `HealthCheckBuilderExtensions.cs` lines 69-92 (the composite); the issue text keeps liveness healthy so the pod is not restarted mid-drain |
| C9 | A failing hook (a `Left`, an exception, a timeout) is logged by error code or exception type, the sequence continues with the next hook and the host exits at the latest at `ShutdownTimeout`; nothing is reported as success | Settled | `AGENTS.md` section 3 (errors never swallowed in background infrastructure; time bounded) |
| C10 | Every delay and timeout uses the injected `TimeProvider` (`Task.Delay(delay, timeProvider, ct)`, `new CancellationTokenSource(timeout, timeProvider)`) | Settled | `AGENTS.md` section 3 |
| C11 | Logging: `[LoggerMessage]` class in the new package with EventIds 60500-60505 of a new range `GracefulShutdown` 60500-60549 (Observability and platform area, next free slot after the 60400-60499 plan claims; verified free in the registry, in every plan on `main` and in #203); codes, phase names and counts only | Settled | `AGENTS.md` section 7 |
| C12 | Telemetry: `ActivitySource` and `Meter` both named `Encina.GracefulShutdown`; histogram `encina.shutdown.phase.duration` (unit `s`, attribute `shutdown.phase`), observable gauge `encina.shutdown.in_flight.requests` (unit `{request}`), span `encina.shutdown` per phase with `shutdown.phase` and `shutdown.outcome`; no `_total`; the tenant tag is Design Choice 6 (recommended: none, process-level, an exception to ADR-054 D4 needing its amendment); no tenant-qualified id is built | Settled | ADR-054 D3 and settled point 4 (names and units; the tenant tag is not part of this row) |
| C13 | New error codes and ADR-062 categories: `GRACEFUL_SHUTDOWN_REFUSED` (`Unavailable`, only when the behavior exists, see C5), `GRACEFUL_SHUTDOWN_INVALID_OPTIONS` (`Validation`), `GRACEFUL_SHUTDOWN_HOOK_TIMEOUT` (`Timeout`, logged only); a hook returns its own codes | Trivial | ADR-062 category table; the refusal code belongs to the recommended options of Design Choices 1 and 5 |
| C14 | The orchestrator never commits, rolls back or calls `SaveChangesAsync`: a request holding a transaction finishes or rolls back through its own pipeline while the drain waits; the flush uses the processors' own cycle method, which owns the batch save | Settled | The pipeline order (`TransactionPipelineBehavior` owns commit and rollback from the ROP result, `AGENTS.md` section 6 row 8); a shutdown component that committed would bypass it |
| C15 | No lock code: a lock held by a request or a processor cycle is released by the `IAsyncDisposable` handle when that work finishes, which the drain and the flush wait for | Trivial | `IDistributedLockProvider.TryAcquireAsync` returns an `IAsyncDisposable?` that releases on dispose |
| C16 | `IShutdownHook` is `string Name` and `Task<Either<EncinaError, Unit>> ExecuteAsync(CancellationToken)`; hooks run in registration order, each bounded by `HookTimeout` (the outbox flush hook by `OutboxFlushTimeout`, counted once in C7) | Trivial | The store contracts of the package return `Either<EncinaError, T>` (`IOutboxStore`) |
| C17 | `IFlushableProcessor` (in `Encina.Messaging`): `Task<Either<EncinaError, FlushResult>> FlushAsync(CancellationToken)`; the processor serializes its loop and the flush with a `SemaphoreSlim`; after a flush the loop skips cycles until the stopping token ends it; `FlushResult` carries counts only | Trivial | Same contract shape as `IOutboxStore`; no provider-specific code (the eight subclasses inherit it) |
| C18 | When the #2396 heartbeat exists, the flush runs the same cycle method that records it, so a flushing processor is not stale | Trivial | The processor cycle method is the only code path |
| C19 | Module isolation, caching and idempotency: not applicable, with the reasons in the matrix; the reserved `default` tenant segment and tenant-qualified ids are not involved (the tenant tag is Design Choice 6) | Trivial | `AGENTS.md` section 6 matrix |
| C20 | Departures from the defaults of the issue's sample: `DrainTimeout` 10 s (the issue says 15 s) and `HookTimeout` 5 s. With 15 s and the 10 s flush the defaults would sum to 30 s before any other hook and leave no room under the 30 s host timeout; the shorter drain is safe because Kestrel also drains HTTP requests up to `ShutdownTimeout`, and every value is an option a host can raise together with `HostOptions.ShutdownTimeout` and `terminationGracePeriodSeconds` | Trivial | `HostOptions.ShutdownTimeout` default (30 s); C7 shows the sum the validator enforces; the sample values are the issue's, and this row records why they changed |
| C21 | `InFlightTrackingBehavior` declares `[PipelineStage(PipelineStage.Admission, Order = 0)]` (`src/Encina/Pipeline/Ordering/PipelineStage.cs`): Admission is the stage of load shedding, outside `Audit` (a refused drain request is not an access attempt) and inside only `Observability`, so the count wraps every inner step; the pipeline builders do not apply stages yet (the phase note of #2184), so the declared stage takes effect when they do and the behavior is registered with `TryAddEnumerable` meanwhile | Trivial | `PipelineStage.cs` (the stage doc comments); the stage validator rejects built-in steps without a stage |

---

## Implementation Phases

### Phase 0: EventId Range (pull request G0)

<details>
<summary>Tasks</summary>

1. **Modify** `src/Encina/Diagnostics/EventIdRanges.cs` (`GracefulShutdown = (60500, 60549)`), `src/Encina/PublicAPI.Unshipped.txt` (the new `EventIdRanges` field; a public type of `Encina`), `docs/engineering/eventid-block-registry.md` (blocks row `reserved`, registered row) and `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (the new assembly `Encina.GracefulShutdown` gains the name in `AssemblyRanges`). Four files, about 40 lines; it merges first so G2 keeps a margin under 15 files.
2. Run the architecture tests (`EncinaEventIdAllocationTests`, `EventIdRegistryAgreementTests`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 0</summary>

```text
CONTEXT: Encina issue #455, pull request G0 of nine. EventIdRanges.cs holds the ranges; the registry agreement and allocation tests keep them in agreement.
TASK: Register GracefulShutdown = (60500, 60549), map it to Encina.GracefulShutdown in AssemblyRanges, add the registry rows and the PublicAPI field.
KEY RULES: Edit/Write only; the PublicAPI line and registry rows through the owners named in the brief; four files; run the architecture tests.
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs.
```

</details>

### Phase 1: Package Scaffold, Options and Tracker (pull request G1)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.GracefulShutdown/Encina.GracefulShutdown.csproj` (references `Encina` and `Encina.Messaging`, `Microsoft.Extensions.Hosting.Abstractions`, `Logging.Abstractions`, `DependencyInjection.Abstractions`; `InternalsVisibleTo` for `Encina.UnitTests` and `Encina.GuardTests`; the PublicApi analyzer like `Encina.Messaging.Encryption`), `PublicAPI.Shipped.txt` (empty) and `PublicAPI.Unshipped.txt`; **modify** `Encina.slnx`. The package `README.md` is created in G3, which has the registration to describe, so G1 stays at 14 files.
2. **Create** `GracefulShutdownOptions.cs` (C6, `HookTimeout`, `TrackInFlightRequests`) and `GracefulShutdownOptionsValidator.cs` (`IValidateOptions<GracefulShutdownOptions>`, takes `IOptions<HostOptions>`; the hook count of register row C7 is added by G2, which therefore edits this file).
3. **Create** `IInFlightRequestTracker.cs` (`IDisposable TrackRequest()`, `int ActiveRequestCount`, `Task<bool> WaitForDrainAsync(TimeSpan timeout, CancellationToken cancellationToken)`) and `InFlightRequestTracker.cs` (`Interlocked` count, a `TaskCompletionSource` completed when the count is zero after the drain was requested, `TimeProvider` for the timeout, an idempotent dispose of the returned handle).
4. **Tests**: `tests/Encina.UnitTests/GracefulShutdown/InFlightRequestTrackerTests.cs` and `GracefulShutdownOptionsTests.cs` (defaults, every validation rule against a `HostOptions`, drain completes at zero, timeout driven by `FakeTimeProvider`, double dispose of a handle counts once), `tests/Encina.GuardTests/GracefulShutdown/GracefulShutdownGuardTests.cs` (null `TimeProvider`, null options, negative timeout); **modify** `tests/Encina.UnitTests/Encina.UnitTests.csproj` and `tests/Encina.GuardTests/Encina.GuardTests.csproj` (project references).
5. **Manifest** `.github/coverage-manifest/Encina.GracefulShutdown.json` (new package manifest, per-file targets).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #455, pull request G1 of nine (G0 registered the EventId range). New opt-in package Encina.GracefulShutdown; no code of it exists. Model the csproj on src/Encina.Messaging.Encryption.
TASK: Create the package scaffold, GracefulShutdownOptions with its validator, IInFlightRequestTracker and InFlightRequestTracker, the unit and guard tests, the two test-project references and the manifest.
KEY RULES: Edit/Write only; PublicAPI, manifest and slnx lines through the owners named in the brief; time from TimeProvider; the count never goes negative; Max 15 files in this PR.
REFERENCE FILES: src/Encina.Messaging.Encryption/Encina.Messaging.Encryption.csproj, src/Encina.NATS/EncinaNATSOptionsValidator.cs, docs/plans/kubernetes-health-probes-implementation-plan-454.md.
```

</details>

### Phase 2: State, Hook Contract and Orchestrator (pull request G2, after G1)

<details>
<summary>Tasks</summary>

1. **Create** `ShutdownState.cs` (`Running`, `PreStop`, `Draining`, `RunningHooks`, `Stopped`), `IShutdownHook.cs`, `IShutdownOrchestrator.cs` (`Task InitiateShutdownAsync(CancellationToken)`, `ShutdownState CurrentState`), `ShutdownOrchestrator.cs` (idempotent; sequence: set `PreStop` and wait `PreStopDelay`, set `Draining` and `WaitForDrainAsync`, set `RunningHooks` and run the hooks with their timeouts, set `Stopped`; every step failure is logged by code or exception type and never stops the sequence), `GracefulShutdownErrors.cs` and `GracefulShutdownLog.cs` (60500 shutdown initiated, 60501 phase completed with duration, 60502 drain timed out with the remaining count, 60503 hook failed with the code or type, 60504 hook timed out, 60505 shutdown completed).
2. **Modify** `GracefulShutdownOptionsValidator.cs` (the registered-hook count of register row C7: the sum counts every `IShutdownHook` except `OutboxFlushHook` with `HookTimeout`) and the package `PublicAPI.Unshipped.txt`. The EventId range is registered by G0.
3. **Tests**: `tests/Encina.UnitTests/GracefulShutdown/ShutdownOrchestratorTests.cs` (order of phases, state transitions observed from a hook, a failing hook does not stop later hooks, a `Left` and a throwing hook are logged by code or type, timeouts on `FakeTimeProvider`, idempotent second call) and `tests/Encina.GuardTests/GracefulShutdown/ShutdownOrchestratorGuardTests.cs`; **manifest** update.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #455, pull request G2; G0 (EventId range 60500-60549) and G1 (options, tracker) merged.
TASK: Add ShutdownState, IShutdownHook, IShutdownOrchestrator, ShutdownOrchestrator, errors and log, with unit and guard tests.
KEY RULES: a failing step is logged by error code or exception type through ForLogging(), never EncinaError.Message, and the sequence continues; nothing throws out of the orchestrator except cancellation; no commit or SaveChangesAsync; Max 15 files.
REFERENCE FILES: src/Encina.Messaging/Outbox/OutboxProcessorBase.cs (error handling), src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md.
```

</details>

### Phase 3: Host Integration, Readiness, Behavior, Telemetry and Registration (pull request G3, after G2)

<details>
<summary>Tasks</summary>

1. **Create** `GracefulShutdownHostedService.cs` (`IHostedLifecycleService`; `StoppingAsync` calls the orchestrator with the host's stopping token; the other lifecycle methods return completed tasks), `ShutdownReadinessHealthCheck.cs` (C8), `InFlightTrackingBehavior.cs` (`IPipelineBehavior<TRequest, TResponse>`: refuses with `GRACEFUL_SHUTDOWN_REFUSED` from `Draining`, else tracks around `next`; registered `TryAddEnumerable` scoped; its stage is `PipelineStage.Admission`, `Order = 0`, so every step is inside the count; register row C21), `GracefulShutdownTelemetry.cs` (C12) and `ServiceCollectionExtensions.cs` (`AddEncinaGracefulShutdown(this IServiceCollection, Action<GracefulShutdownOptions>? configure = null)`: options, validator with `ValidateOnStart`, tracker, orchestrator, hosted service, readiness check as `IEncinaHealthCheck`, the behavior when `TrackInFlightRequests`).
2. **Modify** `PublicAPI.Unshipped.txt`; **create** the package `README.md` (what it is, registration, the probe wiring and the restriction of register row C8: never pass a `live` tag to `AddEncinaHealthChecks`; the Kubernetes YAML arrives in G6).
3. **Tests**: `tests/Encina.UnitTests/GracefulShutdown/GracefulShutdownRegistrationTests.cs` (DI test with `ValidateOnBuild` and `ValidateScopes`: every service resolves, the behavior is absent when tracking is off, the readiness check is registered), `.../InFlightTrackingBehaviorTests.cs` (counted around `next`, refused from `Draining`, an exception in `next` still releases the count) and `.../ShutdownReadinessHealthCheckTests.cs` (the files may share one test class); `tests/Encina.GuardTests/GracefulShutdown/GracefulShutdownRegistrationGuardTests.cs` (null services and configure for `AddEncinaGracefulShutdown`, and the constructor arguments of `GracefulShutdownHostedService`, `ShutdownReadinessHealthCheck` and `InFlightTrackingBehavior`, so each guard target below is reached by a test of this PR); `tests/Encina.ContractTests/GracefulShutdown/GracefulShutdownContractTests.cs` (`IInFlightRequestTracker`, `IShutdownOrchestrator` and `IShutdownHook` keep their contract on the real implementations); `tests/Encina.IntegrationTests/GracefulShutdown/GracefulShutdownHostIntegrationTests.cs` (a real generic host: start, `StopAsync`, assert the order readiness off, drain waits for a held request, hook runs, all inside `ShutdownTimeout`); the two test-project references (`Encina.ContractTests.csproj`, `Encina.IntegrationTests.csproj`).
4. **Manifest** update.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #455, pull request G3; G1 and G2 merged. The host calls every IHostedLifecycleService.StoppingAsync before any StopAsync, so the sequence runs while Kestrel still accepts connections.
TASK: Add the hosted service, readiness check, tracking behavior, telemetry and AddEncinaGracefulShutdown, with unit, guard, contract and real-host integration tests.
KEY RULES: the readiness check declares no live tag and the README states that AddEncinaHealthChecks must not be given one (the composite ignores per-check tags); the behavior never allocates beyond the handle; the Meter and ActivitySource are named Encina.GracefulShutdown; the tenant tag follows Design Choice 6 (recommended: none); Max 15 files.
REFERENCE FILES: src/Encina.SignalR/SignalRAllowListStartupCheck.cs, src/Encina.AspNetCore/ServiceCollectionExtensions.cs line 207, src/Encina/Pipeline/Ordering, src/Encina/Diagnostics/DatabasePoolMetrics.cs.
```

</details>

### Phase 4: Flush Contract in the Processors and the Outbox Hook (pull request G4, after G3)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.Messaging/IFlushableProcessor.cs` and `src/Encina.Messaging/FlushResult.cs` (namespace `Encina.Messaging`, C17); **modify** `OutboxProcessorBase.cs` (a `SemaphoreSlim` around the cycle, a flush flag, `FlushAsync` repeating the private cycle until `Total == 0` or the token ends, then leaving the loop idle) and `ScheduledMessageProcessor.cs` (the same for `ProcessOnceAsync`, due messages only).
2. **Create** `src/Encina.GracefulShutdown/OutboxFlushHook.cs` (`IShutdownHook`: resolves `IEnumerable<IFlushableProcessor>` from the hosted services and flushes each with `OutboxFlushTimeout`); **modify** `ServiceCollectionExtensions.cs` (registers it when `FlushOutbox`) and both `PublicAPI.Unshipped.txt` files.
3. **Tests**: `tests/Encina.UnitTests/Messaging/Outbox/OutboxProcessorFlushTests.cs` (flush drains N pending messages through a substituted store, a `Left` from the store fails the flush visibly, cancellation leaves the rest pending, the loop does not run a cycle concurrently with the flush, the loop is idle after the flush), `tests/Encina.UnitTests/GracefulShutdown/OutboxFlushHookTests.cs`, `tests/Encina.GuardTests/GracefulShutdown/OutboxFlushHookGuardTests.cs` (null processors, null options, null time provider) (`FlushAsync` takes only a `CancellationToken`, so the processors need no new guard test), and the manifest updates of `Encina.Messaging.json` and `Encina.GracefulShutdown.json`.
4. If Design Choice 2 is B, `FlushAsync` becomes "finish the current batch"; if C, this phase is dropped. Design Choice 4 only changes where G8 puts the audit hook (see Phase 8).

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina issue #455, pull request G4; G1 to G3 merged. OutboxProcessorBase.ExecuteAsync is sealed and its cycle method is private; the stores have no claim or lease.
TASK: Add IFlushableProcessor and FlushResult to Encina.Messaging, implement it in OutboxProcessorBase and ScheduledMessageProcessor with a gate, add OutboxFlushHook to the new package, with tests.
KEY RULES: the flush never uses the stopping token as its own token; a Left from a store fails the flush visibly (never reports success); never call SaveChangesAsync outside the processor's own cycle; no provider-specific code; Max 15 files.
REFERENCE FILES: src/Encina.Messaging/Outbox/OutboxProcessorBase.cs, OutboxBatchProcessor.cs, src/Encina.Messaging/Scheduling/ScheduledMessageProcessor.cs, src/Encina.Messaging/Outbox/IOutboxStore.cs.
```

</details>

### Phase 5: Integration Proof on the Ten Database Providers (pull request G5, after G4)

<details>
<summary>Tasks</summary>

1. **Create** `tests/Encina.IntegrationTests/GracefulShutdown/OutboxFlushShutdownTestsBase.cs` (abstract: write N pending outbox rows through the provider's `IOutboxStore`, start a host with the provider's `AddEncina<Provider>` and `AddEncinaGracefulShutdown`, stop it and assert the rows are processed within the timeout; a second test cancels the flush by timeout and asserts the rest are still pending) and ten concrete classes, one per provider, each with `[Collection("<Family>-<Database>")]`, `[Trait("Category", "Integration")]` and `[Trait("Database", "<Db>")]`: `ADO.SqlServer`, `ADO.PostgreSQL`, `ADO.MySQL`, `Dapper.SqlServer`, `Dapper.PostgreSQL`, `Dapper.MySQL`, `EFCore.SqlServer`, `EFCore.PostgreSQL`, `EFCore.MySQL`, `MongoDB`. The shared fixtures and `ClearAllDataAsync` follow `AGENTS.md` section 9; the three EF Core classes run the single `OutboxProcessor` of `Encina.EntityFrameworkCore`.
2. Total 11 files (about 900 lines). A justification file is not allowed for database features.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Encina issue #455, pull request G5; G1 to G4 merged. The flush lives in the shared processors; this PR proves it on every provider.
TASK: Add the abstract flush test base and one concrete class per database provider on the shared Collection fixtures.
KEY RULES: [Collection("<Family>-<Database>")] shared fixtures only, never IClassFixture or a new fixture; ClearAllDataAsync in InitializeAsync; never dispose the fixture; real databases; no Thread.Sleep; Max 15 files.
REFERENCE FILES: tests/Encina.IntegrationTests/Infrastructure/MongoDB/Outbox/OutboxProcessorMongoDBIntegrationTests.cs, the Collections.cs files of each family, AGENTS.md section 9.
```

</details>

### Phase 6: Property and Load Tests, Documentation and Finalization (pull request G6, after G5)

<details>
<summary>Tasks</summary>

1. **Create** `tests/Encina.PropertyTests/GracefulShutdown/InFlightRequestTrackerPropertyTests.cs` (the count never goes negative, drain completes if and only if the count reaches zero, under arbitrary interleavings of begin, end and drain) and a load test (`tests/Encina.LoadTests/GracefulShutdown/InFlightTrackingLoadTests.cs`: concurrent requests while shutdown starts); **modify** `tests/Encina.PropertyTests/Encina.PropertyTests.csproj` and `tests/Encina.LoadTests/Encina.LoadTests.csproj` (project references); manifest raises.
2. **Modify** `src/Encina.GracefulShutdown/README.md` (Kubernetes YAML: `terminationGracePeriodSeconds`, `preStop` alternative, readiness and liveness probes, the grace-period budget `PreStopDelay + DrainTimeout + flush < terminationGracePeriodSeconds`); **create** `docs/guides/graceful-shutdown.md` and the ADR for the shutdown contract (number assigned when the ADR pull request opens; it also records the answer to Design Choice 6) with its row in `docs/architecture/adr/index.md`; **modify** `docs/INVENTORY.md`; **create** the changelog fragment `changelog.d/455-graceful-shutdown.added.md`, all but the README through the docs agent or the mechanical fixer. Files: 2 tests, 2 csproj, 1 manifest, README, guide, ADR, ADR index, inventory, fragment = 11.
3. Build with zero warnings, run the six test projects, run the per-file coverage commands of `AGENTS.md` section 9 and the CRAP check.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Encina issue #455, pull request G6; G1 to G5 merged.
TASK: Add the property and load tests, the README Kubernetes examples, the guide, the ADR with its index row, the inventory line and the changelog fragment.
KEY RULES: documentation through the docs writer, the fragment through the mechanical fixer, never CHANGELOG.md; no hand-typed coverage figures; Max 15 files.
REFERENCE FILES: src/Encina.GracefulShutdown/README.md, changelog.d/README.md, tests/Encina.PropertyTests, docs/architecture/adr.
```

</details>

### Phase 7: Benchmark Project (pull request G7, after G3)

<details>
<summary>Tasks</summary>

1. `tests/Encina.BenchmarkTests` holds one project per package (for example `Encina.Messaging.Encryption.Benchmarks` with its csproj, `Program.cs` and the benchmark file, listed in `Encina.slnx` and in the matrix of `.github/workflows/benchmarks.yml`). **Create** `tests/Encina.BenchmarkTests/Encina.GracefulShutdown.Benchmarks/Encina.GracefulShutdown.Benchmarks.csproj` (an exe referencing `Encina`, `Encina.GracefulShutdown` and BenchmarkDotNet), `Program.cs` (`BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args, config)`, never `BenchmarkRunner.Run<T>()`) and `InFlightTrackingBenchmarks.cs` (the cost per request of `InFlightTrackingBehavior`, results to `artifacts/performance/`); **modify** `Encina.slnx` (the project line).
2. **Modify** `.github/workflows/benchmarks.yml` (one matrix entry `GracefulShutdown`): a shared hot spot, so this one line is applied by the orchestrator, not by the worker, and the PR description names it. Files: 3 new, slnx, workflow = 5.
3. Verify the filter with `--list flat --filter "*InFlightTracking*"` before a full run; `--job short` for validation.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: Encina issue #455, pull request G7; G3 merged (InFlightTrackingBehavior exists).
TASK: Add the Encina.GracefulShutdown.Benchmarks project modeled on tests/Encina.BenchmarkTests/Encina.Messaging.Encryption.Benchmarks, with the benchmark of the tracking behavior and the slnx line.
KEY RULES: BenchmarkSwitcher, never BenchmarkRunner.Run; never return IQueryable; the workflow matrix line is the orchestrator's, report it instead of editing .github/workflows; Max 15 files.
REFERENCE FILES: tests/Encina.BenchmarkTests/Encina.Messaging.Encryption.Benchmarks, Encina.slnx, .github/workflows/benchmarks.yml.
```

</details>

### Phase 8: Shutdown Audit Hook (pull request G8, only if the maintainer confirms Design Choice 4; after G4)

<details>
<summary>Tasks</summary>

This phase carries the follow-up for the issue's audit-trail row (matrix row 12) inside this plan; no separate issue is needed.

1. **Option B (recommended): in `Encina.Security.Audit`.** **Create** `src/Encina.Security.Audit/ShutdownAuditHook.cs` (`public sealed class ShutdownAuditHook : IShutdownHook`, constructor `(IOperationAuditStore store, TimeProvider timeProvider, ILogger<ShutdownAuditHook> logger)`; `ExecuteAsync` records one `OperationAuditEntry` for the shutdown initiation through `RecordAsync` and returns its `Either` unchanged, so a `Left` from the store fails the hook visibly and is logged by error code; it never records a message text); **modify** `src/Encina.Security.Audit/Encina.Security.Audit.csproj` (project reference to `Encina.GracefulShutdown`), `ServiceCollectionExtensions.cs` (`AddEncinaAudit` registers the hook with `TryAddEnumerable` only when `IShutdownOrchestrator` is registered, so hosts without the shutdown package pay nothing) and `PublicAPI.Unshipped.txt`. Dependency direction: `Encina.Security.Audit` references `Encina.GracefulShutdown`; the shutdown package never references the audit package.
2. **Option A: in `Encina.GracefulShutdown`.** The same class named `AuditShutdownHook.cs` in the shutdown package, with a project reference to `Encina.Security.Audit` and registration in `AddEncinaGracefulShutdown` when `IOperationAuditStore` is registered.
3. **Tests**: `tests/Encina.UnitTests/Security/Audit/ShutdownAuditHookTests.cs` (records one entry, a `Left` from the store fails the hook, registration present only with the orchestrator, hook counted by the validator of register row C7), `tests/Encina.GuardTests/Security/Audit/ShutdownAuditHookGuardTests.cs` (null store, time provider, logger); **manifest** `Encina.Security.Audit.json`. About 9 files (hook, csproj, extensions, PublicAPI, 2 tests, manifest, README line, and the test-project reference if absent).
4. Targets: `ShutdownAuditHook.cs` unit 95, guard 25, contract 0, property 0, integration 0 (a unit test over a substituted store drives every path; the guard test reaches the three constructor arguments).

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT: Encina issue #455, pull request G8; G1 to G4 merged. Design Choice 4 is confirmed by the maintainer (option B: the hook lives in Encina.Security.Audit).
TASK: Add ShutdownAuditHook, its registration in AddEncinaAudit, the project reference to Encina.GracefulShutdown, and the unit and guard tests.
KEY RULES: the hook returns the store's Either unchanged (a Left fails visibly); no EncinaError.Message in the entry or logs; time from TimeProvider; the shutdown package never references the audit package; Max 15 files.
REFERENCE FILES: src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs, src/Encina.Security.Audit/ServiceCollectionExtensions.cs, src/Encina.GracefulShutdown/IShutdownHook.cs.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| Kubernetes pod termination | `terminationGracePeriodSeconds`, `preStop`, endpoints removal | The delay budget and the README examples |
| .NET generic host | `IHostedLifecycleService`, `HostOptions.ShutdownTimeout` | Where the sequence runs and the validated ceiling |
| `AGENTS.md` section 3 | Time from `TimeProvider`; background errors not swallowed | Register rows C9, C10 |
| ADR-054 D3 and D5 | Meter and source names; 0.14.0 scope | C12 |
| ADR-062 | Error categories | C13 |
| #454 | Probe tags `live`, `ready`, `startup` | The readiness check |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `EncinaHealthCheck`, `IEncinaHealthCheck` | `src/Encina.Messaging/Health` | The readiness check; exposed by `AddEncinaHealthChecks` |
| `OutboxProcessorBase`, `OutboxBatchProcessor` | `src/Encina.Messaging/Outbox` | The flush entry point |
| `ScheduledMessageProcessor` | `src/Encina.Messaging/Scheduling` | The same for due messages |
| `IPipelineBehavior<,>` and pipeline ordering | `src/Encina/Pipeline` | The tracking behavior |
| `IHostedLifecycleService` precedent | `src/Encina.SignalR/SignalRAllowListStartupCheck.cs` | Hosted service shape |
| Database fixtures and `Collections.cs` | `tests/Encina.TestInfrastructure`, `tests/Encina.IntegrationTests` | Phase 5 |
| `EncinaNATSOptionsValidator` | `src/Encina.NATS/EncinaNATSOptionsValidator.cs` | Options validation precedent |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.GracefulShutdown` (new range `GracefulShutdown`) | 60500-60549 | Observability and platform area, slot after the 60400-60499 plan claims (serilog and prometheus exporters) and the 60350-60399 cache diagnostics claim; used 60500-60505, 60506-60549 free. Verified in `docs/engineering/eventid-block-registry.md`, every plan on `main` and #203 |

### Estimated File Count

| PR | Content | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|:-------:|:-----------:|:---------:|:------------:|:--------:|:-----:|:-----:|:------------:|
| G0 | EventId range | 0 | 1 | 0 | 1 | 0 | 2 (Encina PublicAPI, registry) | 4 | ~40 |
| G1 | Scaffold, options, tracker | 5 (csproj, options, validator, tracker, tracker interface) | 0 | 3 | 2 (two test csproj) | 1 | 3 (2 PublicAPI, slnx) | 14 | ~650 |
| G2 | State, hooks, orchestrator | 6 | 1 (validator) | 2 | 0 | 1 | 1 (package PublicAPI) | 11 | ~750 |
| G3 | Host, readiness, behavior, telemetry, registration | 5 | 0 | 5 (unit, guard, contract, integration; the unit tests share files) | 2 (contract and integration csproj) | 1 | 2 (PublicAPI, README) | 15 | ~1,100 |
| G4 | Flush contract and hook | 3 (interface, result, hook) | 3 (two processors, registration) | 3 | 0 | 2 | 2 (two PublicAPI) | 13 | ~700 |
| G5 | Ten-provider integration | 0 | 0 | 11 | 0 | 0 | 0 | 11 | ~900 |
| G6 | Property, load, docs | 0 | 0 | 2 | 2 (property and load csproj) | 1 | 6 (README, guide, ADR, ADR index, inventory, fragment) | 11 | ~600 |
| G7 | Benchmark project | 0 | 0 | 3 (csproj, Program, benchmark) | 0 | 0 | 2 (slnx, benchmarks.yml entry) | 5 | ~150 |
| G8 | Shutdown audit hook (Design Choice 4) | 1 | 3 (csproj, extensions, PublicAPI) | 2 | 0 | 1 | 2 (README line, test csproj reference if absent) | 9 | ~350 |

G3 is at the limit (15): if the unit tests need another file, the real-host integration test and its csproj reference move to G4 (13 files, so 15 there). Each PR builds and passes alone and no PR leaves a broken interface: G4 adds an interface and implements it in the same PR in the two processors (the eight provider subclasses inherit the base, so no implementer is missed); the substitutes and `new OutboxProcessor(` sites of the tests keep their constructors because no constructor changes.

**Per-file coverage targets** (numeric, never below the manifest; the PR reports the measured values):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|:----:|:-----:|:--------:|:--------:|:-----------:|---------------|
| `InFlightRequestTracker.cs` | 95 | 25 | 60 | 85 | 40 | Count, drain and timeout are pure with `FakeTimeProvider`; guard covers the constructor; contract on the real class; property proves the invariants; the real-host test exercises it |
| `ShutdownOrchestrator.cs` | 92 | 25 | 50 | 0 | 50 | Every phase and failure path is unit tested; property is not needed (sequential logic); the real host runs it |
| `GracefulShutdownOptionsValidator.cs` | 95 | 25 | 0 | 0 | 0 | Pure rules, the default sum of register row C7 and one failing sum; guard covers the constructor |
| `GracefulShutdownHostedService.cs` | 90 | 25 | 0 | 0 | 60 | Thin delegate; the real host test proves the wiring |
| `ShutdownReadinessHealthCheck.cs` | 95 | 25 | 0 | 0 | 40 | One state mapping |
| `InFlightTrackingBehavior.cs` | 95 | 25 | 0 | 0 | 40 | Track, refuse and release paths |
| `ServiceCollectionExtensions.cs` | 90 | 30 | 0 | 0 | 0 | DI test; guard covers null arguments |
| `OutboxFlushHook.cs` | 90 | 25 | 0 | 0 | 60 | The ten-provider tests run it |
| `Outbox/OutboxProcessorBase.cs` (touched, G4) | 88 | 10 | 0 | 0 | 70 | Manifest values kept exactly (unit 88, guard 10, integration 70, `Encina.Messaging.json`); the flush branch is unit tested with a substituted store and run on the ten providers by G5, so the integration number is not lowered |
| `Scheduling/ScheduledMessageProcessor.cs` (touched, G4) | 85 | 10 | 0 | 0 | 0 | The manifest has no per-file targets for it today; G4 sets unit 85 (the flush cycle with a substituted store: due messages flushed, `Left` fails visibly, cancellation) and guard 10 (only the constructor checks are guard-reachable, as for the outbox processor); integration 0 because G5 proves the outbox flush on ten providers and the scheduled flush is the same gate unit tested; no manifest value is lowered |
| `ShutdownAuditHook.cs` (G8, in `Encina.Security.Audit`, or `AuditShutdownHook.cs` under Design Choice 4 option A) | 95 | 25 | 0 | 0 | 0 | A unit test over a substituted store drives every path; guard reaches the three constructor arguments; no integration (a thin store call) |
| `ShutdownState.cs`, `IShutdownHook.cs`, `IShutdownOrchestrator.cs`, `IInFlightRequestTracker.cs`, `IFlushableProcessor.cs`, `GracefulShutdownLog.cs`, `GracefulShutdownErrors.cs` | 0 | 0 | 0 | 0 | 0 | Enums, interfaces, constants and source-generated delegates have no logic |

Each guard target is reached by a guard test of the same PR as its file: `GracefulShutdownGuardTests.cs` (G1: options validator, tracker), `ShutdownOrchestratorGuardTests.cs` (G2), `GracefulShutdownRegistrationGuardTests.cs` (G3: `ServiceCollectionExtensions.cs`, `GracefulShutdownHostedService.cs`, `ShutdownReadinessHealthCheck.cs`, `InFlightTrackingBehavior.cs`), `OutboxFlushHookGuardTests.cs` (G4) and `ShutdownAuditHookGuardTests.cs` (G8). Each PR sets the numbers of its own files in the package manifest: G1 the tracker unit 95 and guard 25 and the options validator; G3 raises the tracker contract to 60 and the orchestrator contract to 50; G6 raises the tracker property target to 85; the integration numbers (tracker 40, orchestrator 50, hosted service 60, check 40, behavior 40) are set by G3 where the real-host test arrives, and `OutboxFlushHook.cs` 60 by G5.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #455 - Encina.GracefulShutdown - in nine pull requests (G0 EventId range, G1 scaffold and tracker, G2 orchestrator, G3 host integration, G4 flush contract, G5 ten-provider proof, G6 property, load and documentation, G7 benchmark project, G8 shutdown audit hook).

PROJECT CONTEXT:
- Encina .NET 10 / C# 14, pre-1.0, no compatibility layers. Edit with Edit/Write only; PublicAPI, manifests and changelog through mechanical-fixer; documentation through docs-writer.
- The stores have no claim or lease: a row a stopping instance read is simply still pending. The host runs every StoppingAsync before any StopAsync, so the flush runs while the processor loops still run (hence the gate).
- Pending Dilemmas (do not decide them): tracking default, what to do with durable work, where the pre-stop delay lives, where the audit record is written (G8 carries the audit hook), the shape of the sequence, the tenant tag on the instruments.

IMPLEMENTATION OVERVIEW:
1. G1 to G3: the package, tracker, orchestrator, hosted service, readiness check, behavior, telemetry, registration. 2. G4: IFlushableProcessor in Messaging and OutboxFlushHook. 3. G5: ten-provider tests. 4. G6: property, load, benchmark, README, guide, ADR, fragment.

KEY PATTERNS:
- Every step is time-bounded with TimeProvider and logged by code or exception type; a Left or timeout never reports success and never stops the sequence.
- The readiness check is Unhealthy from the start of the pre-stop delay and declares no live tag; AddEncinaHealthChecks wraps every check in one ready composite and ignores their tags, so the README forbids passing a live tag.
- Never commit, roll back or call SaveChangesAsync from the orchestrator; no provider-specific code.

REFERENCE FILES:
- src/Encina.Messaging/Outbox/OutboxProcessorBase.cs, src/Encina.Messaging/Scheduling/ScheduledMessageProcessor.cs, src/Encina.SignalR/SignalRAllowListStartupCheck.cs, docs/plans/kubernetes-health-probes-implementation-plan-454.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | The write-behind drain is #272, which registers its own `IShutdownHook` |
| 2 | OpenTelemetry | ✅ Phase 3 | `Encina.GracefulShutdown` source and meter: phase-duration histogram in seconds, in-flight gauge, span per phase; the tenant tag is Design Choice 6 (recommended: none, an exception to ADR-054 D4 and SPEC-002 AC-044 needing its amendment; helper owned by #2676) |
| 3 | Structured Logging | ✅ Phase 2 | `GracefulShutdownLog` 60500-60505, codes, phase names and counts only |
| 4 | Health Checks | ✅ Phase 3 | `ShutdownReadinessHealthCheck`; through `AddEncinaHealthChecks` it runs inside the `ready` composite, whose composite ignores per-check tags, so "never `live`" is a README restriction until #454 or #203 add per-check tags (register row C8) |
| 5 | Validation | ✅ Phase 1 | `GracefulShutdownOptionsValidator` against `HostOptions.ShutdownTimeout`, `ValidateOnStart` |
| 6 | Resilience | ✅ Phases 2 and 4 | Every step is bounded by a timeout; hook failures are isolated |
| 7 | Distributed Locks | ❌ N/A | No lock code; handles release on dispose when the guarded work ends (C15) |
| 8 | Transactions | ❌ N/A | The orchestrator never commits or rolls back and never calls `SaveChangesAsync`; the drain lets a request finish through its own pipeline |
| 9 | Idempotency | ❌ N/A | Shutdown is a one-time event; redelivery after a cut batch is absorbed by the Inbox |
| 10 | Multi-Tenancy | ❌ N/A | Process-level and tenant-agnostic; `ITenantContext` does not exist (`IRequestContext.TenantId`, `ITenantProvider`); no tenant-qualified id |
| 11 | Module Isolation | ❌ N/A | Process-level; `IModuleContext` does not exist (`IModuleExecutionContext`) |
| 12 | Audit Trail | ✅ Phase 8 | Design Choice 4: the shutdown initiation is recorded through `IOperationAuditStore` by a hook delivered in G8 of this plan (option B: in `Encina.Security.Audit`, which references this package; option A: in this package) |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| None blocking | | Everything the plan builds on is on `main` (`EncinaHealthCheck`, `OutboxProcessorBase`, `IHostedLifecycleService` precedent) |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| Probe tags and endpoints | #454 | Maps the `ready` tag to an endpoint; the check works with `AddEncinaHealthChecks` today |
| Processor liveness | #2396 | A flushing processor keeps recording its heartbeat (C18) |
| Cache write-behind drain | #272 | Registers an `IShutdownHook` in its own plan |
| Consumer lifecycle | #1609, #4392, #4393 | Consumers stop receiving through their own hook |
| Outbox transport publisher | #2385 | Publishes through the processors this plan flushes |
| Health umbrella | #622 | Readiness set |
| Lock providers | #207, #208, #209, #210 | The handle-release statement is verified for the three providers on `main` only |

---

## Next Steps

1. Link this plan from #455 and ask the maintainer to answer Design Choices 1 to 6 when work starts (Design Choice 6 together with #264 Design Choice 4); amend the issue's Dilemma D2 text (no claim or lease exists) and drop `ReleaseScheduledMessages`.
2. Implement G0 to G6 in order (G7 after G3, G8 after G4); G5 needs the Docker fixtures of the ten providers; the `benchmarks.yml` matrix line of G7 is applied by the orchestrator.
3. The shutdown audit hook is carried by Phase 8 of this plan; #272 and the consumer plans register their hooks in their own plans.
4. Maintainer action: set `terminationGracePeriodSeconds` above `PreStopDelay + DrainTimeout + flush`; the README of G6 has the arithmetic.

---

## Maintainer Decisions

Dilemmas 1 to 6 above are recommended and pending the maintainer; the dated entries are written when work on #455 starts.
