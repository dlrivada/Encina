# Implementation Plan: health check for a paused `Audit.Marten` projection shard

> **Issue**: [#3027](https://github.com/dlrivada/Encina/issues/3027) (parent [#2770](https://github.com/dlrivada/Encina/issues/2770))
> **Type**: Feature
> **Complexity**: Medium-High (4 PRs, one package plus the EventId registration in core)
> **Estimated Scope**: about 2,450 changed lines; 41 file changes across 4 PRs (34 distinct files)
> **Related**: spike [#3026](https://github.com/dlrivada/Encina/issues/3026), gap issue [#3341](https://github.com/dlrivada/Encina/issues/3341), bug [#3455](https://github.com/dlrivada/Encina/issues/3455)

---

## Summary

An unreadable audit event pauses its Marten projection shard; the audit read model stops and no health endpoint says so. The maintainer decided (2026-10-30, option (d)) that Encina persists its own "paused shard" document (time, error code, event id, failure count) when the pause happens, closes it on resume, and that an `IEncinaHealthCheck` reads that document, so it works from any node and tells a pause from lag.

**What it implements**

- The document `PausedProjectionShardDocument` (proposal), in the audit Marten store, and a `PausedShardWatchDocument` (proposal) that records, per audit shard, what the watching node last saw and when.
- A writer that observes the host's projection daemon, both by notification and by a periodic poll, and a closer that detects the resume.
- A health check `AuditProjectionShardHealthCheck` (proposal) that fails closed. Healthy only when, for both audit shards, a fresh watch record says `Running` and no pause document is open. A paused shard or an unknown state (no watch record, a stale one, a stopped agent) is never Healthy. Unhealthy when the store cannot be reached. The issue asks for a result type: the plan uses the `HealthCheckResult` data of the existing check interface, with no new type.
- Correction of the `MartenOperationAuditOptions.AddHealthCheck` documentation, which promises lag detection that no code implements.

**Spike facts used** ([paused-shard spike](../engineering/paused-shard-spike-3026.md), Marten 9.38.0): a hosted daemon retries a paused shard about every 5 to 6 seconds; a standalone daemon (`BuildProjectionDaemonAsync`) does not; a follower node cannot see the pause through the daemon API; a write made inside the projection is rolled back with the failed page. Shard names are `OperationAuditEntryProjection:All` and `ReadAuditEntryProjection:All`.

**Dependencies.** None on the resolver (#3049) to build the check. The shared piece, who owns the document, its writer and closer, is choice 2: #3341 asks the same question (its D34). This plan is written for #3027 owning them; if the maintainer gives them to #3341, phases 1 and 2 move there and this plan shrinks to phases 3 and 4 and is blocked by #3341.

**Provider category**: none of the database matrix; event sourcing (Marten primary). **Affected packages**: `Encina.Audit.Marten`; `Encina` core (`EventIdRanges.cs`).

---

## Design Choices

Choices 1, 7 and 11 are Settled, choices 9 and 10 are Trivial; choices 2, 3, 4, 5, 6 and 8 are Dilemmas left to the maintainer.

**How the check fails closed.** A pause notification can be missed: no retry happens with a large `AgentPauseTime` or on a standalone daemon, a shard may have paused before the observer subscribed, and a write can fail while reads still work. So the check never infers health from the absence of a document alone (choice 11).

Under every answer to the Dilemmas:

- A watcher on the node polls `IProjectionDaemon.CurrentAgents()` every watch interval and refreshes the watch record of each audit shard that has an agent on this node.
- A node with no agent for a shard (a follower, or no coordinator at all) writes no watch record for it. So with a standalone daemon there is never a `Running` record and the check is never Healthy.
- A watch record is fresh only when its time is within three watch intervals of the reader's clock, in the past or in the future. A record older than that, or dated further in the future than that, is unknown.
- Residual window: after the writer's last write, a `Running` record can be read as fresh for at most three intervals plus the clock skew between writer and reader.
- A new pause reopens a closed document (`ClosedAtUtc` cleared). Documents use Marten optimistic concurrency.

What writes the pause document depends on choice 3:

- Option A (the watcher): the same poll, in the same Marten session as the watch record, opens or reopens the document of a paused shard. The poll is level-triggered, so a lost notification, a failed write or a concurrency conflict is repaired by the next poll. A pause with no attributable event (`ShardFailure.Event` is null for categories `Other` and `ProgressionOutOfOrder`) gets the document key `{shard}:unattributed`, with no sequence and the shard progress at the time of the pause; it closes when the agent is `Running` and the progress is beyond that value. With a standalone daemon nothing is written and the check reports the shard as unknown.
- Option B (the projection): the projection writes the document before it throws. With a standalone daemon the check reports a recorded pause as paused, and otherwise unknown. No node has an agent for the shard there, so nothing closes the document and it stays reported as paused after a resume. A write that fails or conflicts is not repeated unless the projection fails again. A pause that the projection does not throw has no document; the watch record still keeps the check from reporting Healthy.

<details>
<summary><strong>1. Source of the state and interface of the check</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) Read the in-process daemon's status | Marten's own state | Invisible to other nodes, so a follower reports healthy (fails open) |
| B) Read Marten's progression tables | Any node | Cannot tell a pause from lag |
| **C) An Encina-owned paused-shard document, read by an `IEncinaHealthCheck`** | Any node; carries error code, event id and failure count | Needs a writer and a closer |

### Chosen Option: **C**

### Rationale

- Decided; the spike found it workable with a node-local observer. The check implements `IEncinaHealthCheck` through the `EncinaHealthCheck` base class of `Encina.Messaging`, which already converts exceptions to `Unhealthy` with the exception type only. `Encina.Marten` references `Encina.Messaging`, so `Encina.Audit.Marten` reaches it transitively.

**Class:** Settled
**Settled by:** maintainer decision (d) of 2026-10-30 on #3027; AGENTS.md section 6 (health checks use `IEncinaHealthCheck`)

</details>

<details>
<summary><strong>2. Who owns the document, its writer and its closer</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) #3027 (this plan) owns them; #3341 keeps the daemon-control seam and the resume command** | The feature is usable end to end; a check without a writer would always report healthy | Four PRs instead of two |
| B) #3341 owns them; #3027 only reads | One owner of the whole pause lifecycle | #3027 is blocked by #3341, which waits on its own decisions |
| C) Each part (seam, document with writer and closer, resume command) gets its own issue | Small PRs under the size rule | Three more issues to order; #3027 waits for the document issue |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- The 2026-10-30 decision describes the document as part of this feature. The question is also gate D34 of #3341, which has these three options; one answer serves both. A wins when the health feature must be usable end to end by itself; B wins when detect, record, resume and close should be designed as one lifecycle together with the resume command; C wins when each part must land as a small PR with its own review.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Where the pause is written</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A node-local watcher of the host daemon: tracker notifications (`IProjectionDaemon.Tracker`, `ShardAction.Paused`) plus a periodic poll of `CurrentAgents()`, resolved through `Marten.Events.Daemon.Coordination.IProjectionCoordinator.DaemonForMainDatabase()`** | Outside the failed batch; sees `ShardState` and `ShardFailure`; the poll repairs missed notifications | Nothing is written when the application runs a standalone daemon or registers no coordinator (the check then reports unknown) |
| B) The projection writes through its own independent session before throwing | Records the pause with any daemon, so a standalone daemon shows as paused instead of only unknown | A standalone daemon is still never Healthy and its document is never closed; a projection gets only `IDocumentOperations` and constructor values, and a separate session needs the store, which is not built when the projections are registered; changes both projections, so the phase file lists are recounted |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins for the hosted daemon, the usual deployment: the watcher repairs lost writes and closes documents. B wins where the daemon is standalone (register D30 of #3341) and the operator needs the check to name the pause and its error code, accepting that the check never turns Healthy there. A write through `IDocumentOperations` itself is rolled back with the page (measured), so it is not an option. Deduplication: the document id is derived from shard name and failing sequence (or `unattributed`); `FailureCount` increases on each `Paused` notification under A and on each projection write under B, not on each poll.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. How the resume is detected and the document closed</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A periodic reconciliation, on the node that has the agent, that compares each open document with the shard progress (`IDocumentStore.Advanced.ProjectionProgressFor`)** | Works after a node is killed (the next leader reconciles); closes only when the event was really passed | One query per open document per interval |
| B) Close when the tracker reports `Started` or `Updated` past the failing sequence | Immediate | A killed node never closes its document |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A progression greater than or equal to the failing sequence means the event was processed, skipped or resolved; for an unattributed pause the rule above applies. The interval uses the injected `TimeProvider`. A wins where leadership moves between nodes; B wins in a single-node (`Solo`) deployment where a document must close the moment the shard moves, without queries per interval (register D31 of #3341).

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Status when a shard is paused or its state is unknown</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Degraded`** | The application keeps serving and auditing still appends events | A readiness probe does not remove the node |
| B) `Unhealthy` | Forces attention where a stale audit read model is unacceptable | Takes the application out of service for a failure that restarting does not fix |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- The issue proposes `Degraded` for a pause and `Unhealthy` when the store cannot be reached. The same answer applies to an unknown state; neither option reports it as Healthy. A wins where the application must keep serving while the read model is behind; B wins in deployments where reads of the audit trail gate service.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Opt-in switch</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The existing `AddHealthCheck` registers the new check, its writer and its closer too** | One switch; matches the option's name and documentation | A node that wants the writer without the check cannot |
| B) A new option `TrackPausedProjectionShards` registering writer and check | The existing check is unaffected | Two health switches to explain |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- Both options keep the feature opt-in (AGENTS.md section 1). Under HotCold the writer must run on the leader node, so under A every node sets `AddHealthCheck`. A wins when one health switch should cover the whole audit store; B wins when a deployment must keep today's temporal-key check unchanged in its readiness probe while shard tracking is rolled out separately (for example with a standalone daemon, which would never report Healthy).

**Class:** Dilemma

</details>

<details>
<summary><strong>7. What the document and the result carry</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Shard name, failing event id and sequence, error code, exception type name (`ShardFailure.RootExceptionType`, not the `ApplyEventException` wrapper), first and last observed times, failure count, closed time. Error code is `EncryptedFieldDecryptionException.Code` when the root type is that exception, otherwise `MartenAuditErrors.ProjectionFailedCode`. The health result exposes shard names, states and counts by code only; `failures_by_code` counts open documents, not `FailureCount`** | No message, stack or payload stored | Less detail than the daemon log |
| B) Also store `ShardState.PauseReason` or `ShardFailure.Detail` | Full context | Full exception text in plaintext storage (#3455) |

### Chosen Option: **A**

### Rationale

- `ShardState.PauseReason`, `ShardFailure.Message` and `ShardFailure.Detail` are never read. The shard is global across tenants, so no tenant is stored. Logs carry shard name, sequence, code and exception type.

**Class:** Settled
**Settled by:** AGENTS.md section 3; maintainer decision (d) on #3027 (the listed fields); issue #3455

</details>

<details>
<summary><strong>8. Errors of the writer and closer</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The observer only enqueues into a bounded channel; a background loop writes, catches per iteration, logs by code and keeps running; a failed write is repeated by the next poll, and a write that keeps failing lets the watch record go stale, which the check reports as unknown** | The daemon thread is never blocked or broken; every node sees the failure through the stale record | The failure shows only after the staleness window plus clock skew |
| B) A, plus a node-local flag that makes the check on the writing node not Healthy as soon as a write fails | Visible at once on that node | Node-local state, invisible to other nodes |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A write can fail while reads work (schema, permissions), and not every paused shard notifies again, so the persisted staleness rule, not a retry notification, is what keeps the check from reporting Healthy. A wins where the probe may run on any node; B wins where the probe runs on the daemon node and waiting three intervals plus clock skew is too long. Under choice 3 option B the write is made by the projection, with no channel or background loop: this choice then covers the watcher's writes, and a failed pause write is logged by code without replacing the projection's exception.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. One class per concern</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A new check class beside `MartenOperationAuditHealthCheck`** | The existing check stays an `IHealthCheck`; one check per concern | Two health entries |
| B) Merge into the existing check, rewritten | One entry | Changes an unrelated check and mixes two failure causes |

### Chosen Option: **A**

### Rationale

- The packages register one class per concern (for example the outbox and dead-letter checks of `src/Encina.Messaging/Health/`).

**Class:** Trivial
**Settled by:** convention of `OutboxHealthCheck` and `DeadLetterHealthCheck` in `src/Encina.Messaging/Health/` (#3027)

</details>

<details>
<summary><strong>10. Watch interval and notification channel settings</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Properties `ShardWatchIntervalSeconds` (proposal: default 10, about two daemon health passes) and `ShardNotificationCapacity` (proposal: default 100) on `MartenOperationAuditOptions`, with public default constants and validator rules for positive values; a full channel drops the oldest notification; the staleness window is three intervals. The interval exists under every Dilemma answer; the capacity is added only if the watcher consumes tracker notifications (choice 3 option A or choice 4 option B)** | Follows the shape of `PurgeIntervalHours`; the operator sees and tunes each setting | Up to two more public properties |
| B) Internal constants | No new surface | The delay before a closed pause or a stale record shows cannot be changed |

### Chosen Option: **A**

### Rationale

- The interval changes what operators see (how long a closed pause stays reported, and how soon a record goes stale). Where the channel exists, dropping a notification never makes the check Healthy, because Healthy needs a fresh `Running` watch record written by the poll.

**Class:** Trivial
**Settled by:** convention of `MartenOperationAuditOptions.PurgeIntervalHours` with `DefaultPurgeIntervalHours` and `MartenOperationAuditOptionsValidator` (#3027)

</details>

<details>
<summary><strong>11. Evidence the check needs to report Healthy</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A persisted watch record: Healthy only with a fresh `Running` record for both audit shards and no open pause document. Unknown (no record, stale or future-dated record, stopped agent) is never Healthy, so a standalone daemon is permanently not Healthy** | Missing information is never reported as health; works from any node | A second document and a poll; a standalone daemon can never be Healthy |
| B) Healthy when no pause document is open | No watch record | A missed notification, a failed write, a standalone daemon or no daemon reads as Healthy (fails open) |

### Chosen Option: **A**

### Rationale

- B reports health when the lookup found nothing to judge by. A holds under every answer to the Dilemmas: choice 3 decides only who writes the pause document, and choice 5 only which non-Healthy status is reported.

**Class:** Settled
**Settled by:** AGENTS.md section 3 (gates fail closed: when context is missing or a lookup fails, the gate denies)

</details>

---

## Implementation Phases

The tasks are written for the recommended options. All names are proposals; the Marten and JasperFx members cited were found in the Marten 9.38.0 and JasperFx.Events 2.73.2 XML documentation.

### Phase 1: Documents, recorder and settings (PR 1)

> **Goal**: Open, count, reopen and close a pause and refresh the watch records in the audit store. **Size**: 13 files, about 850 lines. `Refs #3027`.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Audit.Marten/Health/PausedProjectionShardDocument.cs` (public, like `TemporalKeyDocument`): `Id` (`string`, `{shard}:{sequence}` or `{shard}:unattributed`), `ShardName`, `EventSequence` (`long?`), `ProgressAtPause`, `EventId` (`Guid?`), `ErrorCode`, `ExceptionType`, `FirstPausedAtUtc`, `LastPausedAtUtc`, `FailureCount`, `ClosedAtUtc`.
2. `Health/PausedShardWatchDocument.cs` (public): `Id` (shard name), `Status`, `ObservedAtUtc`.
3. `Health/PausedShardRecorder.cs` (`internal sealed`): `RecordPauseAsync` (opens, or reopens a closed document), `RecordWatchAsync` (the watch record and any pause document in one session), `CloseAsync`, `GetStateAsync`, each returning `Either<EncinaError, T>` with a `CancellationToken`; constructor `(IDocumentStore store, TimeProvider timeProvider)`; store failures become `MartenAuditErrors.StoreUnavailable` (or `ProjectionFailed`) by code.
4. `Projections/ConfigureMartenOperationAuditProjections.cs`: `Schema.For<>` for both documents, optimistic concurrency, an index on `ClosedAtUtc`.
5. `MartenOperationAuditOptions.cs` and `MartenOperationAuditOptionsValidator.cs`: the properties of choice 10 (the capacity only under the answers named there).
6. `PublicAPI.Unshipped.txt`, coverage manifest.
7. Tests: `tests/Encina.UnitTests/AuditMarten/PausedShardRecorderTests.cs`, `ConfigureMartenOperationAuditProjectionsTests.cs` (extended), `MartenOperationAuditOptionsTests.cs` (extended: defaults and rejected non-positive values), `tests/Encina.GuardTests/AuditMarten/PausedShardGuardTests.cs`, `tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/PausedShardRecorderIntegrationTests.cs` (`[Collection(MartenCollection.Name)]`: open, increment, close, reopen after close, concurrent write conflict, tables exist).

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Health/PausedProjectionShardDocument.cs` | 100 | 0 | 0 | 0 | 100 | Auto-properties; nothing for guard tests to check, no contract or invariant. |
| `Health/PausedShardWatchDocument.cs` | 100 | 0 | 0 | 0 | 100 | Same reason. |
| `Health/PausedShardRecorder.cs` | 90 | 25 | 0 | 0 | 80 | Unit tests cover each `Left`; guard tests the constructor and arguments; internal type with no contract surface; integration drives the real store. |
| `Projections/ConfigureMartenOperationAuditProjections.cs` | 95 | 100 | 0 | 0 | 100 | The current manifest numbers; the added schema lines are run by the existing tests. |
| `MartenOperationAuditOptions.cs` | 95 | 0 | 0 | 0 | 0 | The current manifest number; a property bag. |
| `MartenOperationAuditOptionsValidator.cs` | 100 | 100 | 0 | 0 | 100 | The current manifest numbers; each new rule gets unit and guard cases. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Issue #3027, plan docs/plans/audit-projection-health-check-implementation-plan-3027.md. Decision (d): Encina persists its own paused-shard document. Apply the maintainer's answer to choice 2 first; if #3341 owns this phase, stop.
TASK: Add PausedProjectionShardDocument, PausedShardWatchDocument, PausedShardRecorder, the schema registration and the settings of choice 10 with unit, guard and integration tests and manifest entries.
KEY RULES: no exception message, PauseReason or payload is stored; TimeProvider only; Either and CancellationToken; PublicAPI lines; CRAP <= 10; max 15 files and 1500 lines; real Marten integration tests, never a .md justification.
REFERENCE FILES: src/Encina.Audit.Marten/Crypto/TemporalKeyDocument.cs, src/Encina.Audit.Marten/Projections/ConfigureMartenOperationAuditProjections.cs, src/Encina.Audit.Marten/MartenAuditErrors.cs, tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/AuditResolutionTableIntegrationTests.cs
```

</details>

### Phase 2: Observer, reconciler, EventIds and metrics (PR 2)

> **Goal**: Pauses and watch records are written and pauses closed while a daemon runs. **Size**: 11 files, about 800 lines. `Refs #3027`.

<details>
<summary><strong>Tasks</strong></summary>

1. First, a day-1 experiment in the integration test: with `AddMarten(...).AddAsyncDaemon(DaemonMode.Solo)`, subscribe to the tracker of `DaemonForMainDatabase()` (try `SubscribeAndCaptureCurrentStates`) and record what `ShardState.Failure` and `CurrentAgents()` expose (event id, sequence, root exception type, category) for an attributed and an unattributed pause, and that `Paused` repeats on each retry. Report in the PR.
2. `src/Encina/Diagnostics/EventIdRanges.cs`: `public static readonly (int Min, int Max) AuditMartenShardState = (12950, 12999);`; `src/Encina/PublicAPI.Unshipped.txt`; `docs/engineering/eventid-block-registry.md` (both tables); `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (map `Encina.Audit.Marten` to the second range).
3. `Diagnostics/AuditShardStateLog.cs`: 12950 pause recorded (Warning), 12951 pause closed (Information), 12952 write failed (Error), 12953 reconcile failed (Warning), 12954 daemon coordinator unavailable (Warning).
4. `Diagnostics/MartenAuditMeter.cs`: counters `encina.audit.marten.shard_pauses` and `encina.audit.marten.shard_resumes` (tags `shard`, `error_code`).
5. `Health/PausedShardTracker.cs` (`internal sealed : BackgroundService`): subscribes when an `IProjectionCoordinator` is registered (constructor takes `IEnumerable<Marten.Events.Daemon.Coordination.IProjectionCoordinator>`, so DI validates without one); processes the bounded channel (capacity and drop-oldest of choice 10); polls the agents, refreshes the watch records and reconciles on a `PeriodicTimer` built with the `TimeProvider` at the configured interval; handles only the two audit shard names; catches per iteration, lets cancellation propagate. Not registered yet.
6. Coverage manifest; tests `tests/Encina.UnitTests/AuditMarten/PausedShardTrackerTests.cs` (fake clock, no coordinator writes no watch record, write failure logged by code and repaired by the next poll, a full channel, a shard paused before subscription found by the poll, a pause with no event, a pause after close reopens), `tests/Encina.GuardTests/AuditMarten/PausedShardGuardTests.cs` (extended), `tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/PausedShardTrackerIntegrationTests.cs` (pause on a poison event, one document, count grows, a large `AgentPauseTime` still recorded, resolution by restoring the key, document closes).

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Health/PausedShardTracker.cs` | 80 | 20 | 0 | 0 | 70 | Unit tests drive the processing, poll and reconcile loops; guard tests the constructor; internal type with no contract surface; integration covers the real subscription. |
| `Diagnostics/AuditShardStateLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated `[LoggerMessage]` partials with no hand-written lines, as `MartenAuditLog`. |
| `Diagnostics/MartenAuditMeter.cs` | 100 | 0 | 0 | 0 | 60 | Static initialisers run on first use; no parameter to guard. |
| `Diagnostics/EventIdRanges.cs` (`Encina` manifest) | 95 | 0 | 0 | 0 | 0 | The current manifest number; constants checked by the architecture tests, no parameters. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Issue #3027, plan Phase 2; Phase 1 is merged. A hosted daemon retries a paused shard every health pass and a follower cannot see it (spike #3026).
TASK: Run the day-1 tracker experiment, register EventIds 12950-12999, add the log class, the two counters and PausedShardTracker (observer, poll and reconciliation per the maintainer's answers to choices 3, 4 and 8), with tests. Never leave a path where the check can read a stale Running state as fresh beyond three intervals plus clock skew.
KEY RULES: check docs/engineering/eventid-block-registry.md, docs/plans, src and the diffs of open plan PRs for 12950-12999 first; ids packed sequentially; never read PauseReason or failure messages; never throw out of the observer or timer; log codes and exception types only; FakeTimeProvider in tests, no Thread.Sleep; CRAP <= 10; max 15 files and 1500 lines.
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs, src/Encina.Audit.Marten/Diagnostics/MartenAuditLog.cs, docs/engineering/paused-shard-spike-3026.md, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

### Phase 3: Health check and registration (PR 3)

> **Goal**: The check and the opt-in. **Size**: 12 files, about 600 lines. `Refs #3027`.

<details>
<summary><strong>Tasks</strong></summary>

1. `Health/AuditProjectionShardHealthCheck.cs` (`public sealed : EncinaHealthCheck`): `DefaultName = "encina-audit-marten-projections"`, tags `encina`, `audit`, `marten`, `ready`; constructor `(IDocumentStore store, TimeProvider timeProvider, IOptions<MartenOperationAuditOptions> options)`; reads the open pause documents and the watch record of both audit shards; Healthy only when both records are fresh (within three intervals of the injected clock, past or future) and `Running` and no document is open; data `paused_shard_count`, `unknown_shard_count`, `failures_by_code`, `shards`.
2. `MartenOperationAuditOptions.cs`: correct the `AddHealthCheck` remarks (no lag detection); add the property of choice 6 option B only if chosen.
3. `ServiceCollectionExtensions.cs` (`AddOptInServices`): register `PausedShardRecorder`, `AddHostedService<PausedShardTracker>()` and `TryAddEnumerable(ServiceDescriptor.Singleton<IEncinaHealthCheck, AuditProjectionShardHealthCheck>())`. The host exposes it with `AddHealthChecks().AddEncinaHealthChecks()` of `Encina.AspNetCore`.
4. `PublicAPI.Unshipped.txt`, coverage manifest, `changelog.d/3027-audit-paused-shard-health.added.md`.
5. Tests: `tests/Encina.UnitTests/AuditMarten/AuditProjectionShardHealthCheckTests.cs` (status mapping, grouping, no watch record is not Healthy, stale record is not Healthy, a record dated more than three intervals in the future is unknown, stopped agent is not Healthy, one shard missing is not Healthy, result carries no message), `ServiceCollectionExtensionsTests.cs` (extended: `ValidateOnBuild`/`ValidateScopes` with and without a coordinator, nothing registered when off, no duplicates), `MartenOperationAuditOptionsTests.cs` (extended), `tests/Encina.GuardTests/AuditMarten/PausedShardGuardTests.cs` (extended), `tests/Encina.ContractTests/AuditMarten/AuditProjectionShardHealthCheckContractTests.cs` (real check behind `IEncinaHealthCheck`), `tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/AuditProjectionShardHealthCheckIntegrationTests.cs` (Healthy only with a running daemon, not Healthy after a real pause, Healthy after resume, not Healthy with a standalone daemon and with no daemon, Unhealthy with an unreachable store).

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Health/AuditProjectionShardHealthCheck.cs` | 95 | 25 | 40 | 0 | 80 | Unit tests cover every status; guard tests the constructor; the contract test runs the real check behind `IEncinaHealthCheck`; integration runs against PostgreSQL. |
| `ServiceCollectionExtensions.cs` | 85 | 4 | 0 | 0 | 75 | The current manifest numbers; the new lines are run by the DI and integration tests. |
| `MartenOperationAuditOptions.cs` | 95 | 0 | 0 | 0 | 0 | The current manifest number; a property bag with no parameters for guard tests. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Issue #3027, plan Phase 3; Phases 1 and 2 are merged.
TASK: Add AuditProjectionShardHealthCheck (fail closed: unknown state is never Healthy), register it with the writer behind the opt-in of choice 6, correct the AddHealthCheck documentation and add the tests and changelog fragment.
KEY RULES: result carries codes and counts only, never messages; status per the maintainer's answer to choice 5; DI test with ValidateOnBuild and ValidateScopes; PublicAPI lines; CRAP <= 10; max 15 files and 1500 lines.
REFERENCE FILES: src/Encina.Messaging/Health/EncinaHealthCheck.cs, src/Encina.Audit.Marten/ServiceCollectionExtensions.cs, src/Encina.Audit.Marten/MartenOperationAuditOptions.cs, src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs
```

</details>

### Phase 4: Documentation (PR 4)

> **Goal**: The runbook, README and justifications. **Size**: 5 files, about 250 lines. `Fixes #3027`.

<details>
<summary><strong>Tasks</strong></summary>

1. `docs/features/audit-marten.md` (`docs-writer`): the health entry, its statuses and data, the opt-in, the unknown state (standalone daemon, no daemon, stale record), the residual window, the database-per-tenant limit, HotCold behaviour.
2. `src/Encina.Audit.Marten/README.md`.
3. `tests/Encina.LoadTests/AuditMarten/PausedShardHealth.md`, `tests/Encina.BenchmarkTests/AuditMarten/PausedShardHealth.md` and `tests/Encina.PropertyTests/AuditMarten/PausedShardHealth.md` (headings of AGENTS.md section 9; property tests are "Not applicable" in the issue's test matrix).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Issue #3027, plan Phase 4; code is merged.
TASK: Document the paused-shard health check and its limits, add the three justification files.
KEY RULES: docs through docs-writer; identifiers must exist in src/; state which daemon setups are not covered; no hand-typed coverage figures.
REFERENCE FILES: docs/features/audit-marten.md, src/Encina.Audit.Marten/README.md, .claude/skills/encina-docs/SKILL.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Section | Requirement used here |
|----------|---------|-----------------------|
| AGENTS.md | sections 3, 6, 7 | No messages in storage or results; health check interface; EventId rules |
| ADR-021 | 10000+ zone | New range in the Core and messaging area |
| ADR-054 | metric naming | Counter names |
| Marten 9.38.0 / JasperFx.Events 2.73.2 | daemon tracker, progress | Choices 3 and 4 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `EncinaHealthCheck`, `IEncinaHealthCheck` | `src/Encina.Messaging/Health/` | Base class of the check |
| `CompositeEncinaHealthCheck` | `src/Encina.AspNetCore/Health/CompositeEncinaHealthCheck.cs` | Exposes every `IEncinaHealthCheck` |
| `MartenOperationAuditHealthCheck` | `src/Encina.Audit.Marten/Health/` | Unchanged sibling |
| `EncryptedFieldDecryptionException.Code`, `MartenAuditErrors.ProjectionFailedCode` | `src/Encina.Audit.Marten/` | Error codes stored |
| `MartenAuditMeter` | `src/Encina.Audit.Marten/Diagnostics/MartenAuditMeter.cs` | Counters |
| Pause integration test | `tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/AuditProjectionUnreadableEventIntegrationTests.cs` | Poison-event setup |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Audit.Marten` | new `AuditMartenShardState` 12950-12999, ids 12950-12954 used | `AuditMarten` 11300-11349 has only 11349 free after the #3049 claims. Skipped, claimed by open plan PRs on 2026-12-02: 12750-12799 (#4751, #4752, #4753 and their sibling claims), 12800-12949 (#4747, #4748, #4749). No claim of 12950-12999 was found in `src`, `docs` or `tests` on `main` or in the diffs of the open PRs; unmerged branches without a PR were not fully checked, so re-check at brief time |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production | 14 | Two documents, recorder, tracker, check, log, meter, registration, options, validator, schema, two PublicAPI, EventId ranges |
| Tests | 12 | Recorder, projections, options, tracker, check, registration and allocation-map tests; one guard file; one contract file; three integration files |
| Manifest, registry, changelog | 3 | One manifest, the EventId registry, one fragment |
| Docs and justifications | 5 | Runbook, README, three justification files |

Distinct files: 34. Counted per PR they are 41 changes (13, 11, 12, 5), because several files change in more than one PR.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, pre-1.0. Issue #3027: health check for a paused Audit.Marten shard through an Encina-owned document. Plan docs/plans/audit-projection-health-check-implementation-plan-3027.md.
IMPLEMENTATION OVERVIEW: PR 1 documents, recorder and settings; PR 2 daemon observer, poll, reconciliation, EventIds and metrics; PR 3 check and opt-in; PR 4 docs.
KEY PATTERNS: fail closed, an unknown state is never Healthy; no messages or PauseReason stored or reported; TimeProvider; per-iteration catch in loops; opt-in with ValidateOnBuild test; per-flag manifest targets; CRAP <= 10; max 15 files and 1500 lines per PR.
REFERENCE FILES: docs/engineering/paused-shard-spike-3026.md, src/Encina.Audit.Marten/ServiceCollectionExtensions.cs, src/Encina.Messaging/Health/EncinaHealthCheck.cs, src/Encina/Diagnostics/EventIdRanges.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | The state must be current. |
| 2 | OpenTelemetry | ✅ | Pause and resume counters (phase 2). |
| 3 | Structured Logging | ✅ | EventIds 12950-12954, codes and types only. |
| 4 | Health Checks | ✅ | This feature. |
| 5 | Validation | ❌ | No external input. |
| 6 | Resilience | ❌ | One store; the loop catches and the daemon's own retry repeats the notification. |
| 7 | Distributed Locks | ❌ | One writer per leader; deterministic ids and optimistic concurrency cover a leadership overlap. |
| 8 | Transactions | ✅ | The watch record and the pause document of a shard are saved in one Marten session. |
| 9 | Idempotency | ✅ | Deterministic id; repeated notifications increase the count. |
| 10 | Multi-Tenancy | ❌ | The shard is global across tenants and the document stores no tenant; database-per-tenant daemons are not covered and are documented. |
| 11 | Module Isolation | ❌ | Audit events carry no `ModuleId`. |
| 12 | Audit Trail | ❌ | A health signal and operational state, not an operator action. |

---

## Prerequisites & Dependencies

| Item | Status | Effect |
|------|--------|--------|
| PR 2a of #2770 and #3083 | Merged | The typed pause exists |
| #3341 | Open, `needs-decision` | Same question as choice 2 |
| #3455 | Open | This design never enables extended progression tracking |
| #3049 | Open | No code dependency; shared files (`ServiceCollectionExtensions.cs`, PublicAPI, manifest) may conflict |

**Risks**: the tracker and agent API members may differ from the XML documentation (day-1 experiment in phase 2; a pause with no event id or sequence uses the `unattributed` key; if `CurrentAgents()` does not expose the status, stop and report). An application with a standalone daemon never gets a watch record, so the check is never Healthy there: it reports unknown, or under choice 3 option B a recorded pause as paused; the runbook states this. Staleness compares a time written by one node with the clock of another. A writer clock behind the reader's makes records look older (beyond the window, a live writer shows as unknown). A writer clock ahead keeps the last record of a dead node fresh longer, up to three intervals plus the skew; a record dated further in the future than the window is unknown while it stays so, but it enters the window later if the writer wrote nothing newer, still within that bound.

---

## Next Steps

1. Review; the orchestrator links the plan from #3027 and updates #3341 with choice 2.
2. The maintainer answers choices 2, 3, 4, 5, 6 and 8 when work starts.
3. PRs 1 to 4 in order.
