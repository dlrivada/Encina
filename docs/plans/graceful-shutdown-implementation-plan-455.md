# Implementation Plan: `Encina.GracefulShutdown` - Kubernetes Graceful Termination

> **Issue**: [#455](https://github.com/dlrivada/Encina/issues/455)
> **Type**: Feature (new package, `status:approved`, `new-package`)
> **Related**: #454 (probes and the readiness contract), #2396 (processor liveness), #272 (cache write-behind drain), #1609, #4392 and #4393 (consumer lifecycle and resilience), #2385 (outbox transport publisher), #622 (health umbrella), ADR-054 D5, ADR-018, ADR-050, ADR-062
> **Complexity**: High (a new package, a hook into every outbox processor, ten providers to prove)
> **Estimated Scope**: ~700 lines of production code + ~1,900 lines of tests, in six pull requests of at most 15 files

---

## Summary

### What exists today (read on 2026-12-02, main `e396b43cd`)

- There is no `Encina.GracefulShutdown` directory in `src` and no `IInFlightRequestTracker`, `IShutdownOrchestrator` or `InFlightTrackingBehavior`. Nothing coordinates a stop.
- `OutboxProcessorBase` (`src/Encina.Messaging/Outbox/OutboxProcessorBase.cs`) is a `BackgroundService` whose `ExecuteAsync` is `sealed`. It loops `ProcessPendingMessagesAsync(stoppingToken)` (a private method) then `Task.Delay(ProcessingInterval, stoppingToken)`. The `stoppingToken` is also the token of every publish and `MarkAsProcessedAsync` of the batch (`OutboxBatchProcessor` line 123 stops between messages, lines 179 to 197 pass the token to the publish and the mark). A stop therefore cuts the current batch: a message published but not yet marked is delivered again later (the file's own remarks describe the `unsaved` outcome). It has no flush entry point.
- Eight classes derive from `OutboxProcessorBase` and cover the ten database providers: `ADO.SqlServer`, `ADO.PostgreSQL`, `ADO.MySQL`, `Dapper.SqlServer`, `Dapper.PostgreSQL`, `Dapper.MySQL`, `EntityFrameworkCore` (one class for the three EF Core providers) and `MongoDB`. `ScheduledMessageProcessor` (`src/Encina.Messaging/Scheduling`) is a single `BackgroundService` class used by every provider and also loops with `Task.Delay(ProcessingInterval, stoppingToken)`.
- **The stores have no claim or lease concept.** `IOutboxStore` has `GetPendingMessagesAsync`, `MarkAsProcessedAsync`, `MarkAsFailedAsync`, `MarkAsExhaustedAsync`, counts, `RequeueExhaustedAsync` and `SaveChangesAsync`; `IScheduledMessageStore` has `GetDueMessagesAsync`, `MarkAsProcessedAsync`, `MarkAsFailedAsync`, `RescheduleRecurringMessageAsync`, `CancelAsync`, `SaveChangesAsync`. A search of the outbox and scheduling store folders for `SKIP LOCKED`, `UPDLOCK`, `READPAST` and `FOR UPDATE` finds nothing, and no row carries a claimant or lease column. A row a stopped instance has read is simply still pending, and any instance (or the next start) reads it again. The options B and C of the issue's Dilemma D2 ("release the claim", "let claims expire") rest on a premise that does not hold; the options are restated in Design Choice 2. The issue's `ReleaseScheduledMessages` option has nothing to release and is dropped.
- `IHostedLifecycleService` is already used in the repository (`SignalRAllowListStartupCheck`, `OperationAuditMaskingStartupValidator`, `CryptoShreddingStartupValidationHostedService`, `AuditProjectionErrorPolicyStartupGuard`), each a startup check; none uses `StoppingAsync`. `IHostApplicationLifetime` is not used anywhere in `src`.
- `EncinaHealthCheck` (`src/Encina.Messaging/Health`) is the base of the readiness check; `AddEncinaHealthChecks` in `Encina.AspNetCore` resolves every registered `IEncinaHealthCheck`. `IRequestContext.CorrelationId` is a `string`, so the issue's `TrackRequest(Guid correlationId)` has no value to pass.
- `IPipelineBehavior<TRequest, TResponse>.Handle` returns `ValueTask<Either<EncinaError, TResponse>>`; satellite behaviors register with `TryAddEnumerable(ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), ...))` (`Encina.AspNetCore/ServiceCollectionExtensions.cs` line 207), and their position is governed by the ordering code in `src/Encina/Pipeline/Ordering`.
- Distributed locks: `IDistributedLockProvider.TryAcquireAsync` returns an `IAsyncDisposable?` that releases the lock when disposed (`src/Encina.DistributedLock`). Provider packages on `main`: `InMemory`, `Redis`, `SqlServer`; PostgreSQL, MySQL, Azure Blob and DynamoDB are #207 to #210 and not on `main`, so the issue's "each of the 7 providers" cannot be verified today.
- `IOperationAuditStore` lives in `Encina.Security.Audit` (`src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs`), a package this one would otherwise have to reference (Design Choice 4). #272's `ShutdownDrainTimeout` is not in `src` (plan only).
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
| **A) `Encina.GracefulShutdown` references `Encina.Security.Audit` and writes through `IOperationAuditStore` when one is registered** | The issue's row 12 is delivered here | A process-level package gains a dependency on the security audit package and its store contract |
| **B) The hook contract is the integration point**: `Encina.Security.Audit` ships its own `IShutdownHook` (follow-up issue) that records the initiation before the drain | No new dependency; the same mechanism serves #272 and any other drain | The audit record is not delivered by this issue; a follow-up issue exists |

### Chosen Option: **B - hook in the audit package** (recommended, pending the maintainer)

### Rationale

- A wins when the maintainer wants the audit row inside this issue's acceptance; B wins when package dependencies must stay minimal. The follow-up issue file is written with this plan (`artifacts/issues/shutdown-audit-hook.md`).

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

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | A new package `Encina.GracefulShutdown`, opt-in through `AddEncinaGracefulShutdown`, referencing `Encina` and `Encina.Messaging` (for `EncinaHealthCheck` and the flush contract) and not `Encina.AspNetCore` | Settled | The issue is `status:approved` with `new-package`; `AGENTS.md` section 1 (every feature opt-in) |
| C2 | The sequence runs in `IHostedLifecycleService.StoppingAsync`, the generic host contract; no custom signal handling and no `IHostApplicationLifetime` callback | Trivial | `IHostedLifecycleService` precedent in `SignalRAllowListStartupCheck.cs`; the .NET host documentation (every `StoppingAsync` runs before any `StopAsync`) |
| C3 | `TrackRequest()` takes no argument and returns an `IDisposable`; the count is anonymous | Trivial | `IRequestContext.CorrelationId` is a `string`, not a `Guid` |
| C4 | `WaitForDrainAsync(TimeSpan, CancellationToken)` returns `Task<bool>` (drained, or the timeout expired) so the orchestrator can log the remaining count | Trivial | `AGENTS.md` section 3 (a timeout is logged, never reported as success) |
| C5 | Requests arriving once the drain has started (`ShutdownState` at or past `Draining`) get a `Left` with code `GRACEFUL_SHUTDOWN_REFUSED`, ADR-062 category `Unavailable`; during `PreStop` they are served | Settled | ADR-062 (category contract: a transient refusal is `Unavailable`) |
| C6 | `GracefulShutdownOptions`: `PreStopDelay` 5 s, `DrainTimeout` 10 s, `FlushOutbox` true, `OutboxFlushTimeout` 10 s, `HookTimeout` 10 s, `TrackInFlightRequests` true; the issue's `DrainTimeout` 15 s default would make the defaults add up to exactly the 30 s host timeout, so 10 s leaves headroom | Trivial | The issue's sample; `HostOptions.ShutdownTimeout` default |
| C7 | Startup validation: every delay is not negative and `PreStopDelay + DrainTimeout + OutboxFlushTimeout (when FlushOutbox) + HookTimeout x registered hooks` is not above `HostOptions.ShutdownTimeout`; a violation fails at host start with error code `GRACEFUL_SHUTDOWN_INVALID_OPTIONS` (`Validation`) | Trivial | `EncinaNATSOptionsValidator.cs` is the startup validation precedent (`IValidateOptions` with `ValidateOnStart`) |
| C8 | The readiness check is `ShutdownReadinessHealthCheck`, name `encina-graceful-shutdown`, tags `encina` and `ready`, never `live`; Healthy while `Running`, Unhealthy from `PreStop` on; `Data` holds the state name only | Trivial | `AGENTS.md` section 6 row 4; the tag convention of `HealthCheckBuilderExtensions.cs` (`ready` for checks that gate traffic); the issue text keeps liveness healthy so the pod is not restarted mid-drain |
| C9 | A failing hook (a `Left`, an exception, a timeout) is logged by error code or exception type, the sequence continues with the next hook and the host exits at the latest at `ShutdownTimeout`; nothing is reported as success | Settled | `AGENTS.md` section 3 (errors never swallowed in background infrastructure; time bounded) |
| C10 | Every delay and timeout uses the injected `TimeProvider` (`Task.Delay(delay, timeProvider, ct)`, `new CancellationTokenSource(timeout, timeProvider)`) | Settled | `AGENTS.md` section 3 |
| C11 | Logging: `[LoggerMessage]` class in the new package with EventIds 60500-60505 of a new range `GracefulShutdown` 60500-60549 (Observability and platform area, next free slot after the 60400-60499 plan claims; verified free in the registry, in every plan on `main` and in #203); codes, phase names and counts only | Settled | `AGENTS.md` section 7 |
| C12 | Telemetry: `ActivitySource` and `Meter` both named `Encina.GracefulShutdown`; histogram `encina.shutdown.phase.duration` (unit `s`, attribute `shutdown.phase`), observable gauge `encina.shutdown.in_flight.requests` (unit `{request}`), span `encina.shutdown` per phase with `shutdown.phase` and `shutdown.outcome`; no `_total`; no tenant tag because shutdown is process-level (ADR-054 D4 concerns tenant operations) and no tenant-qualified id is built | Settled | ADR-054 D3 and settled point 4 |
| C13 | New error codes and ADR-062 categories: `GRACEFUL_SHUTDOWN_REFUSED` (`Unavailable`), `GRACEFUL_SHUTDOWN_INVALID_OPTIONS` (`Validation`), `GRACEFUL_SHUTDOWN_HOOK_TIMEOUT` (`Timeout`, logged only); a hook returns its own codes | Settled | ADR-062 |
| C14 | The orchestrator never commits, rolls back or calls `SaveChangesAsync`: a request holding a transaction finishes or rolls back through its own pipeline while the drain waits; the flush uses the processors' own cycle method, which owns the batch save | Settled | `AGENTS.md` section 3 (Transactions guarantees come from the ROP result in the pipeline) |
| C15 | No lock code: a lock held by a request or a processor cycle is released by the `IAsyncDisposable` handle when that work finishes, which the drain and the flush wait for | Trivial | `IDistributedLockProvider.TryAcquireAsync` returns an `IAsyncDisposable?` that releases on dispose |
| C16 | `IShutdownHook` is `string Name` and `Task<Either<EncinaError, Unit>> ExecuteAsync(CancellationToken)`; hooks run in registration order, each bounded by `HookTimeout` (the outbox flush hook by `OutboxFlushTimeout`) | Trivial | The store contracts of the package return `Either<EncinaError, T>` (`IOutboxStore`) |
| C17 | `IFlushableProcessor` (in `Encina.Messaging`): `Task<Either<EncinaError, FlushResult>> FlushAsync(CancellationToken)`; the processor serializes its loop and the flush with a `SemaphoreSlim`; after a flush the loop skips cycles until the stopping token ends it; `FlushResult` carries counts only | Trivial | Same contract shape as `IOutboxStore`; no provider-specific code (the eight subclasses inherit it) |
| C18 | When the #2396 heartbeat exists, the flush runs the same cycle method that records it, so a flushing processor is not stale | Trivial | The processor cycle method is the only code path |
| C19 | Multi-tenancy, module isolation, caching and idempotency: not applicable, with the reasons in the matrix; the reserved `default` tenant segment and tenant-qualified ids are not involved | Trivial | `AGENTS.md` section 6 matrix |

---

## Implementation Phases

### Phase 1: Package Scaffold, Options and Tracker (pull request G1)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.GracefulShutdown/Encina.GracefulShutdown.csproj` (references `Encina` and `Encina.Messaging`, `Microsoft.Extensions.Hosting.Abstractions`, `Logging.Abstractions`, `DependencyInjection.Abstractions`; `InternalsVisibleTo` for `Encina.UnitTests` and `Encina.GuardTests`; the PublicApi analyzer like `Encina.Messaging.Encryption`), `README.md` (short: what and how to register; the Kubernetes YAML arrives in G6), `PublicAPI.Shipped.txt` (empty) and `PublicAPI.Unshipped.txt`; **modify** `Encina.slnx`.
2. **Create** `GracefulShutdownOptions.cs` (C6, `HookTimeout`, `TrackInFlightRequests`) and `GracefulShutdownOptionsValidator.cs` (`IValidateOptions<GracefulShutdownOptions>`, takes `IOptions<HostOptions>`, `IEnumerable<IShutdownHook>` count is added in G2).
3. **Create** `IInFlightRequestTracker.cs` (`IDisposable TrackRequest()`, `int ActiveRequestCount`, `Task<bool> WaitForDrainAsync(TimeSpan timeout, CancellationToken cancellationToken)`) and `InFlightRequestTracker.cs` (`Interlocked` count, a `TaskCompletionSource` completed when the count is zero after the drain was requested, `TimeProvider` for the timeout, an idempotent dispose of the returned handle).
4. **Tests**: `tests/Encina.UnitTests/GracefulShutdown/InFlightRequestTrackerTests.cs` and `GracefulShutdownOptionsTests.cs` (defaults, every validation rule against a `HostOptions`, drain completes at zero, timeout driven by `FakeTimeProvider`, double dispose of a handle counts once), `tests/Encina.GuardTests/GracefulShutdown/GracefulShutdownGuardTests.cs` (null `TimeProvider`, null options, negative timeout); **modify** `tests/Encina.UnitTests/Encina.UnitTests.csproj` and `tests/Encina.GuardTests/Encina.GuardTests.csproj` (project references).
5. **Manifest** `.github/coverage-manifest/Encina.GracefulShutdown.json` (new package manifest, per-file targets).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #455, pull request G1 of six. New opt-in package Encina.GracefulShutdown; no code of it exists. Model the csproj on src/Encina.Messaging.Encryption.
TASK: Create the package scaffold, GracefulShutdownOptions with its validator, IInFlightRequestTracker and InFlightRequestTracker, the unit and guard tests, the two test-project references and the manifest.
KEY RULES: Edit/Write only; PublicAPI, manifest and slnx lines through the owners named in the brief; time from TimeProvider; the count never goes negative; Max 15 files in this PR.
REFERENCE FILES: src/Encina.Messaging.Encryption/Encina.Messaging.Encryption.csproj, src/Encina.NATS/EncinaNATSOptionsValidator.cs, docs/plans/kubernetes-health-probes-implementation-plan-454.md.
```

</details>

### Phase 2: State, Hook Contract and Orchestrator (pull request G2, after G1)

<details>
<summary>Tasks</summary>

1. **Create** `ShutdownState.cs` (`Running`, `PreStop`, `Draining`, `RunningHooks`, `Stopped`), `IShutdownHook.cs`, `IShutdownOrchestrator.cs` (`Task InitiateShutdownAsync(CancellationToken)`, `ShutdownState CurrentState`), `ShutdownOrchestrator.cs` (idempotent; sequence: set `PreStop` and wait `PreStopDelay`, set `Draining` and `WaitForDrainAsync`, set `RunningHooks` and run the hooks with their timeouts, set `Stopped`; every step failure is logged by code or exception type and never stops the sequence), `GracefulShutdownErrors.cs` and `GracefulShutdownLog.cs` (60500 shutdown initiated, 60501 phase completed with duration, 60502 drain timed out with the remaining count, 60503 hook failed with the code or type, 60504 hook timed out, 60505 shutdown completed).
2. **Modify** `src/Encina/Diagnostics/EventIdRanges.cs` (`GracefulShutdown = (60500, 60549)`), `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`, `docs/engineering/eventid-block-registry.md` and `PublicAPI.Unshipped.txt`.
3. **Tests**: `tests/Encina.UnitTests/GracefulShutdown/ShutdownOrchestratorTests.cs` (order of phases, state transitions observed from a hook, a failing hook does not stop later hooks, a `Left` and a throwing hook are logged by code or type, timeouts on `FakeTimeProvider`, idempotent second call) and `tests/Encina.GuardTests/GracefulShutdown/ShutdownOrchestratorGuardTests.cs`; **manifest** update.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #455, pull request G2; G1 merged (options, tracker). Register the EventId range 60500-60549 in EventIdRanges.cs first.
TASK: Add ShutdownState, IShutdownHook, IShutdownOrchestrator, ShutdownOrchestrator, errors and log, with unit and guard tests.
KEY RULES: a failing step is logged by error code or exception type through ForLogging(), never EncinaError.Message, and the sequence continues; nothing throws out of the orchestrator except cancellation; no commit or SaveChangesAsync; Max 15 files.
REFERENCE FILES: src/Encina.Messaging/Outbox/OutboxProcessorBase.cs (error handling), src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md.
```

</details>

### Phase 3: Host Integration, Readiness, Behavior, Telemetry and Registration (pull request G3, after G2)

<details>
<summary>Tasks</summary>

1. **Create** `GracefulShutdownHostedService.cs` (`IHostedLifecycleService`; `StoppingAsync` calls the orchestrator with the host's stopping token; the other lifecycle methods return completed tasks), `ShutdownReadinessHealthCheck.cs` (C8), `InFlightTrackingBehavior.cs` (`IPipelineBehavior<TRequest, TResponse>`: refuses with `GRACEFUL_SHUTDOWN_REFUSED` from `Draining`, else tracks around `next`; registered `TryAddEnumerable` scoped; its position in the pipeline follows the ordering attributes of `src/Encina/Pipeline/Ordering`, declared outermost so every step is inside the count), `GracefulShutdownTelemetry.cs` (C12) and `ServiceCollectionExtensions.cs` (`AddEncinaGracefulShutdown(this IServiceCollection, Action<GracefulShutdownOptions>? configure = null)`: options, validator with `ValidateOnStart`, tracker, orchestrator, hosted service, readiness check as `IEncinaHealthCheck`, the behavior when `TrackInFlightRequests`).
2. **Modify** `PublicAPI.Unshipped.txt` and the README (registration and the probe wiring).
3. **Tests**: `tests/Encina.UnitTests/GracefulShutdown/GracefulShutdownRegistrationTests.cs` (DI test with `ValidateOnBuild` and `ValidateScopes`: every service resolves, the behavior is absent when tracking is off, the readiness check is registered), `.../InFlightTrackingBehaviorTests.cs` (counted around `next`, refused from `Draining`, an exception in `next` still releases the count) and `.../ShutdownReadinessHealthCheckTests.cs` (the files may share one test class); guard tests for the extension and the behavior; `tests/Encina.ContractTests/GracefulShutdown/GracefulShutdownContractTests.cs` (`IInFlightRequestTracker`, `IShutdownOrchestrator` and `IShutdownHook` keep their contract on the real implementations); `tests/Encina.IntegrationTests/GracefulShutdown/GracefulShutdownHostIntegrationTests.cs` (a real generic host: start, `StopAsync`, assert the order readiness off, drain waits for a held request, hook runs, all inside `ShutdownTimeout`); the three test-project references (`ContractTests`, `IntegrationTests`).
4. **Manifest** update.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #455, pull request G3; G1 and G2 merged. The host calls every IHostedLifecycleService.StoppingAsync before any StopAsync, so the sequence runs while Kestrel still accepts connections.
TASK: Add the hosted service, readiness check, tracking behavior, telemetry and AddEncinaGracefulShutdown, with unit, guard, contract and real-host integration tests.
KEY RULES: the readiness check is never tagged live; the behavior never allocates beyond the handle; the Meter and ActivitySource are named Encina.GracefulShutdown; no tenant tag; Max 15 files.
REFERENCE FILES: src/Encina.SignalR/SignalRAllowListStartupCheck.cs, src/Encina.AspNetCore/ServiceCollectionExtensions.cs line 207, src/Encina/Pipeline/Ordering, src/Encina/Diagnostics/DatabasePoolMetrics.cs.
```

</details>

### Phase 4: Flush Contract in the Processors and the Outbox Hook (pull request G4, after G3)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.Messaging/IFlushableProcessor.cs` and `src/Encina.Messaging/FlushResult.cs` (namespace `Encina.Messaging`, C17); **modify** `OutboxProcessorBase.cs` (a `SemaphoreSlim` around the cycle, a flush flag, `FlushAsync` repeating the private cycle until `Total == 0` or the token ends, then leaving the loop idle) and `ScheduledMessageProcessor.cs` (the same for `ProcessOnceAsync`, due messages only).
2. **Create** `src/Encina.GracefulShutdown/OutboxFlushHook.cs` (`IShutdownHook`: resolves `IEnumerable<IFlushableProcessor>` from the hosted services and flushes each with `OutboxFlushTimeout`); **modify** `ServiceCollectionExtensions.cs` (registers it when `FlushOutbox`) and both `PublicAPI.Unshipped.txt` files.
3. **Tests**: `tests/Encina.UnitTests/Messaging/Outbox/OutboxProcessorFlushTests.cs` (flush drains N pending messages through a substituted store, a `Left` from the store fails the flush visibly, cancellation leaves the rest pending, the loop does not run a cycle concurrently with the flush, the loop is idle after the flush), `tests/Encina.UnitTests/GracefulShutdown/OutboxFlushHookTests.cs`, guard tests, and the manifest updates of `Encina.Messaging.json` and `Encina.GracefulShutdown.json`.
4. If Design Choice 2 is B, `FlushAsync` becomes "finish the current batch"; if C, this phase is dropped.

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

### Phase 6: Property, Load and Benchmark Tests, Documentation and Finalization (pull request G6, after G5)

<details>
<summary>Tasks</summary>

1. **Create** `tests/Encina.PropertyTests/GracefulShutdown/InFlightRequestTrackerPropertyTests.cs` (the count never goes negative, drain completes if and only if the count reaches zero, under arbitrary interleavings of begin, end and drain), a load test (`tests/Encina.LoadTests/GracefulShutdown/InFlightTrackingLoadTests.cs`: concurrent requests while shutdown starts) and a benchmark (`tests/Encina.BenchmarkTests/GracefulShutdown/InFlightTrackingBenchmarks.cs`, `BenchmarkSwitcher`, the cost per request of the behavior); the three test-project references; manifest raises.
2. **Modify** `src/Encina.GracefulShutdown/README.md` (Kubernetes YAML: `terminationGracePeriodSeconds`, `preStop` alternative, readiness and liveness probes, the grace-period budget `PreStopDelay + DrainTimeout + flush < terminationGracePeriodSeconds`); **create** `docs/guides/graceful-shutdown.md` and the ADR for the shutdown contract (number assigned when the ADR pull request opens); **modify** `docs/INVENTORY.md`; **create** the changelog fragment `changelog.d/455-graceful-shutdown.added.md`, all but the README through the docs agent or the mechanical fixer.
3. Build with zero warnings, run the six test projects, run the per-file coverage commands of `AGENTS.md` section 9 and the CRAP check.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Encina issue #455, pull request G6; G1 to G5 merged.
TASK: Add the property, load and benchmark tests, the README Kubernetes examples, the guide, the ADR, the inventory line and the changelog fragment.
KEY RULES: documentation through the docs writer, the fragment through the mechanical fixer, never CHANGELOG.md; no hand-typed coverage figures; BenchmarkSwitcher, never BenchmarkRunner.Run; Max 15 files.
REFERENCE FILES: src/Encina.GracefulShutdown/README.md, changelog.d/README.md, tests/Encina.PropertyTests, docs/architecture/adr.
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
| G1 | Scaffold, options, tracker | 5 (csproj, options, validator, tracker, tracker interface) | 0 | 3 | 2 (two test csproj) | 1 | 4 (README, 2 PublicAPI, slnx) | 15 | ~700 |
| G2 | State, hooks, orchestrator, EventIds | 6 | 1 | 2 | 1 | 1 | 2 (PublicAPI, registry) | 13 | ~800 |
| G3 | Host, readiness, behavior, telemetry, registration | 5 | 0 | 5 (unit x2, guard, contract, integration) | 2 (contract and integration csproj) | 1 | 2 (PublicAPI, README) | 15 | ~1,100 |
| G4 | Flush contract and hook | 3 (interface, result, hook) | 3 (two processors, registration) | 3 | 0 | 2 | 2 (two PublicAPI) | 13 | ~700 |
| G5 | Ten-provider integration | 0 | 0 | 11 | 0 | 0 | 0 | 11 | ~900 |
| G6 | Property, load, benchmark, docs | 0 | 0 | 3 | 3 (three test csproj) | 1 | 5 (README, guide, ADR, inventory, fragment) | 12 | ~700 |

Each PR builds and passes alone and no PR leaves a broken interface: G4 adds an interface and implements it in the same PR in the two processors (the eight provider subclasses inherit the base, so no implementer is missed); the substitutes and `new OutboxProcessor(` sites of the tests keep their constructors because no constructor changes.

**Per-file coverage targets** (numeric, never below the manifest; the PR reports the measured values):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|:----:|:-----:|:--------:|:--------:|:-----------:|---------------|
| `InFlightRequestTracker.cs` | 95 | 25 | 60 | 85 | 40 | Count, drain and timeout are pure with `FakeTimeProvider`; guard covers the constructor; contract on the real class; property proves the invariants; the real-host test exercises it |
| `ShutdownOrchestrator.cs` | 92 | 25 | 50 | 0 | 50 | Every phase and failure path is unit tested; property is not needed (sequential logic); the real host runs it |
| `GracefulShutdownOptionsValidator.cs` | 95 | 25 | 0 | 0 | 0 | Pure rules; guard covers the constructor |
| `GracefulShutdownHostedService.cs` | 90 | 25 | 0 | 0 | 60 | Thin delegate; the real host test proves the wiring |
| `ShutdownReadinessHealthCheck.cs` | 95 | 25 | 0 | 0 | 40 | One state mapping |
| `InFlightTrackingBehavior.cs` | 95 | 25 | 0 | 0 | 40 | Track, refuse and release paths |
| `ServiceCollectionExtensions.cs` | 90 | 30 | 0 | 0 | 0 | DI test; guard covers null arguments |
| `OutboxFlushHook.cs` | 90 | 25 | 0 | 0 | 60 | The ten-provider tests run it |
| `OutboxProcessorBase.cs`, `ScheduledMessageProcessor.cs` (touched) | at least the manifest value | at least the manifest value | 0 | 0 | 60 | The flush branch is unit tested with a substituted store and run on ten providers |
| `ShutdownState.cs`, `IShutdownHook.cs`, `IShutdownOrchestrator.cs`, `IInFlightRequestTracker.cs`, `IFlushableProcessor.cs`, `GracefulShutdownLog.cs`, `GracefulShutdownErrors.cs` | 0 | 0 | 0 | 0 | 0 | Enums, interfaces, constants and source-generated delegates have no logic |

Each guard target names `GracefulShutdownGuardTests.cs` (G1), `ShutdownOrchestratorGuardTests.cs` (G2) or the guard tests of G3 and G4 in the same PR as its file.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #455 - Encina.GracefulShutdown - in six pull requests (G1 scaffold and tracker, G2 orchestrator, G3 host integration, G4 flush contract, G5 ten-provider proof, G6 property, load, benchmark and documentation).

PROJECT CONTEXT:
- Encina .NET 10 / C# 14, pre-1.0, no compatibility layers. Edit with Edit/Write only; PublicAPI, manifests and changelog through mechanical-fixer; documentation through docs-writer.
- The stores have no claim or lease: a row a stopping instance read is simply still pending. The host runs every StoppingAsync before any StopAsync, so the flush runs while the processor loops still run (hence the gate).
- Pending Dilemmas (do not decide them): tracking default, what to do with durable work, where the pre-stop delay lives, where the audit record is written, the shape of the sequence.

IMPLEMENTATION OVERVIEW:
1. G1 to G3: the package, tracker, orchestrator, hosted service, readiness check, behavior, telemetry, registration. 2. G4: IFlushableProcessor in Messaging and OutboxFlushHook. 3. G5: ten-provider tests. 4. G6: property, load, benchmark, README, guide, ADR, fragment.

KEY PATTERNS:
- Every step is time-bounded with TimeProvider and logged by code or exception type; a Left or timeout never reports success and never stops the sequence.
- The readiness check is Unhealthy from the start of the pre-stop delay and is never tagged live.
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
| 2 | OpenTelemetry | ✅ Phase 3 | `Encina.GracefulShutdown` source and meter: phase-duration histogram in seconds, in-flight gauge, span per phase; no tenant tag (process-level) |
| 3 | Structured Logging | ✅ Phase 2 | `GracefulShutdownLog` 60500-60505, codes, phase names and counts only |
| 4 | Health Checks | ✅ Phase 3 | `ShutdownReadinessHealthCheck`, tagged `ready`, never `live` (#454 contract) |
| 5 | Validation | ✅ Phase 1 | `GracefulShutdownOptionsValidator` against `HostOptions.ShutdownTimeout`, `ValidateOnStart` |
| 6 | Resilience | ✅ Phases 2 and 4 | Every step is bounded by a timeout; hook failures are isolated |
| 7 | Distributed Locks | ❌ N/A | No lock code; handles release on dispose when the guarded work ends (C15) |
| 8 | Transactions | ❌ N/A | The orchestrator never commits or rolls back and never calls `SaveChangesAsync`; the drain lets a request finish through its own pipeline |
| 9 | Idempotency | ❌ N/A | Shutdown is a one-time event; redelivery after a cut batch is absorbed by the Inbox |
| 10 | Multi-Tenancy | ❌ N/A | Process-level and tenant-agnostic; `ITenantContext` does not exist (`IRequestContext.TenantId`, `ITenantProvider`); no tenant-qualified id |
| 11 | Module Isolation | ❌ N/A | Process-level; `IModuleContext` does not exist (`IModuleExecutionContext`) |
| 12 | Audit Trail | ⏭️ Defer | Design Choice 4: the audit package ships its own hook; follow-up issue file `shutdown-audit-hook` written with this plan |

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

1. Link this plan from #455 and ask the maintainer to answer Design Choices 1 to 5 when work starts; amend the issue's Dilemma D2 text (no claim or lease exists) and drop `ReleaseScheduledMessages`.
2. Implement G1 to G6 in order; G5 needs the Docker fixtures of the ten providers.
3. Follow-up: open the issue file `shutdown-audit-hook` together with its plan (Design Choice 4, a `[FEATURE]`); #272 and the consumer plans register their hooks in their own plans.
4. Maintainer action: set `terminationGracePeriodSeconds` above `PreStopDelay + DrainTimeout + flush`; the README of G6 has the arithmetic.

---

## Maintainer Decisions

Dilemmas 1 to 5 above are recommended and pending the maintainer; the dated entries are written when work on #455 starts.
