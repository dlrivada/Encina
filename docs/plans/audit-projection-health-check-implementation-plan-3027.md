# Implementation Plan: health check for a paused `Audit.Marten` projection shard

> **Issue**: [#3027](https://github.com/dlrivada/Encina/issues/3027) (parent [#2770](https://github.com/dlrivada/Encina/issues/2770))
> **Type**: Feature
> **Complexity**: Medium-High (4 PRs, one package plus the EventId registration in core)
> **Estimated Scope**: about 2,300 changed lines, 36 files
> **Related**: spike [#3026](https://github.com/dlrivada/Encina/issues/3026), gap issue [#3341](https://github.com/dlrivada/Encina/issues/3341), bug [#3455](https://github.com/dlrivada/Encina/issues/3455)

---

## Summary

An unreadable audit event pauses its Marten projection shard; the audit read model stops and no health endpoint says so. The maintainer decided (2026-10-30, option (d)) that Encina persists its own "paused shard" document (time, error code, event id, failure count) when the pause happens, closes it on resume, and that an `IEncinaHealthCheck` reads that document, so it works from any node and tells a pause from lag.

**What it implements**

- The document `PausedProjectionShardDocument` (proposal), in the audit Marten store.
- A writer that observes the host's projection daemon and a closer that detects the resume.
- A health check `AuditProjectionShardHealthCheck` (proposal): Healthy when no document is open, Degraded with counts by error code otherwise, Unhealthy when the store cannot be reached.
- Correction of the `MartenOperationAuditOptions.AddHealthCheck` documentation, which promises lag detection that no code implements.

**Spike facts used** ([paused-shard spike](../engineering/paused-shard-spike-3026.md), Marten 9.38.0): a hosted daemon retries a paused shard about every 5 to 6 seconds; a standalone daemon (`BuildProjectionDaemonAsync`) does not; a follower node cannot see the pause through the daemon API; a write made inside the projection is rolled back with the failed page. Shard names are `OperationAuditEntryProjection:All` and `ReadAuditEntryProjection:All`.

**Dependencies.** None on the resolver (#3049) to build the check. The shared piece, who owns the document, its writer and closer, is choice 2: #3341 asks the same question (its D34). This plan is written for #3027 owning them; if the maintainer gives them to #3341, phases 1 and 2 move there and this plan shrinks to phases 3 and 4 and is blocked by #3341.

**Provider category**: none of the database matrix; event sourcing (Marten primary). **Affected packages**: `Encina.Audit.Marten`; `Encina` core (`EventIdRanges.cs`).

---

## Design Choices

Choices 1 and 7 are Settled, choice 9 is Trivial; choices 2, 3, 4, 5, 6 and 8 are Dilemmas left to the maintainer.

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

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- The 2026-10-30 decision describes the document as part of this feature. The question is also gate D34 of #3341; one answer serves both.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Where the pause is written</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An observer subscribed to the host daemon's tracker (`IProjectionDaemon.Tracker`, `ShardAction.Paused`), resolved through `Marten.Events.Daemon.Coordination.IProjectionCoordinator.DaemonForMainDatabase()`** | Outside the failed batch; sees `ShardState` and `ShardFailure`; measured in the spike | Nothing is written when the application runs a standalone daemon or registers no coordinator; repeats on every retry |
| B) The projection writes through its own independent session before throwing | Works with any daemon | A projection gets only `IDocumentOperations` and constructor values, and a separate session needs the store, which is not built when the projections are registered |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins for the hosted daemon, the usual deployment; B wins where the daemon is standalone. A write through `IDocumentOperations` itself is rolled back with the page (measured), so it is not an option. The standalone case is documented, never silently claimed as covered. Deduplication: the document id is derived from shard name and failing sequence, so retries increase `FailureCount`.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. How the resume is detected and the document closed</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A periodic reconciliation that compares each open document's failing sequence with the shard progress (`IDocumentStore.Advanced.ProjectionProgressFor`)** | Works after a node is killed and from any node that runs the service; closes only when the event was really passed | One query per open document per interval |
| B) Close when the tracker reports `Started` or `Updated` past the failing sequence | Immediate | A killed node never closes its document; leader only |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A progression greater than or equal to the failing sequence means the event was processed, skipped or resolved. The interval uses the injected `TimeProvider`.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Status when a shard is paused</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Degraded`** | The application keeps serving and auditing still appends events | A readiness probe does not remove the node |
| B) `Unhealthy` | Forces attention where a stale audit read model is unacceptable | Takes the application out of service for a failure that restarting does not fix |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- The issue proposes `Degraded` for a pause and `Unhealthy` when the store cannot be reached. B wins in deployments where reads of the audit trail gate service.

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

- Both options keep the feature opt-in (AGENTS.md section 1). Under HotCold the writer must run on the leader node, so under A every node sets `AddHealthCheck`.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. What the document and the result carry</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Shard name, failing event id and sequence, error code, exception type name, first and last observed times, failure count, closed time. Error code is `EncryptedFieldDecryptionException.Code` for that exception, otherwise `MartenAuditErrors.ProjectionFailedCode`. The health result exposes counts by shard and code only** | No message, stack or payload stored | Less detail than the daemon log |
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
| **A) The observer only enqueues into a bounded channel; a background loop writes, catches per iteration, logs by code and keeps running; a failed write is retried at the next retry notification** | The daemon thread is never blocked or broken | A write failure during an outage delays the document until the next pause notification |
| B) The same, plus the health check reports `Degraded` while the last write failed | The delay is visible | Node-local state, invisible to other nodes |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A paused shard keeps notifying every retry, so a lost write is repeated within seconds when the store returns; a store outage already makes the check `Unhealthy`.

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
**Settled by:** AGENTS.md section 6 (each feature its own `IEncinaHealthCheck`); convention of `src/Encina.Messaging/Health/` (#3027)

</details>

---

## Implementation Phases

All names are proposals; the Marten and JasperFx members cited were found in the Marten 9.38.0 and JasperFx.Events 2.73.2 XML documentation.

### Phase 1: Document and recorder (PR 1)

> **Goal**: Open, count and close a pause in the audit store. **Size**: 9 files, about 700 lines. `Refs #3027`.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Audit.Marten/Health/PausedProjectionShardDocument.cs` (public, like `TemporalKeyDocument`): `Id` (`string`, `{shard}:{sequence}`), `ShardName`, `EventSequence`, `EventId` (`Guid?`), `ErrorCode`, `ExceptionType`, `FirstPausedAtUtc`, `LastPausedAtUtc`, `FailureCount`, `ClosedAtUtc`.
2. `Health/PausedShardRecorder.cs` (`internal sealed`): `RecordPauseAsync`, `CloseAsync`, `GetOpenAsync`, each returning `Either<EncinaError, T>` with a `CancellationToken`; constructor `(IDocumentStore store, TimeProvider timeProvider)`; store failures become `MartenAuditErrors.StoreUnavailable` (or `ProjectionFailed`) by code.
3. `Projections/ConfigureMartenOperationAuditProjections.cs`: `Schema.For<PausedProjectionShardDocument>()` with an index on `ClosedAtUtc`.
4. `PublicAPI.Unshipped.txt`, coverage manifest.
5. Tests: `tests/Encina.UnitTests/AuditMarten/PausedShardRecorderTests.cs`, `ConfigureMartenOperationAuditProjectionsTests.cs` (extended), `tests/Encina.GuardTests/AuditMarten/PausedShardGuardTests.cs`, `tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/PausedShardRecorderIntegrationTests.cs` (`[Collection(MartenCollection.Name)]`: open, increment, close, table exists).

| File | unit | guard | integration | Justification |
|------|------|-------|-------------|---------------|
| `Health/PausedProjectionShardDocument.cs` | 100 | 0 | 100 | Auto-properties; guard tests have no parameters or logic to reach. |
| `Health/PausedShardRecorder.cs` | 90 | 25 | 80 | Unit tests cover each `Left`; guard tests the constructor and arguments; integration drives the real store. |
| `Projections/ConfigureMartenOperationAuditProjections.cs` | 95 | 100 | 100 | The current manifest numbers; the added schema line is run by the existing tests. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Issue #3027, plan docs/plans/audit-projection-health-check-implementation-plan-3027.md. Decision (d): Encina persists its own paused-shard document. Apply the maintainer's answer to choice 2 first; if #3341 owns this phase, stop.
TASK: Add PausedProjectionShardDocument, PausedShardRecorder and the schema registration with unit, guard and integration tests and manifest entries.
KEY RULES: no exception message, PauseReason or payload is stored; TimeProvider only; Either and CancellationToken; PublicAPI lines; CRAP <= 10; max 15 files and 1500 lines; real Marten integration tests, never a .md justification.
REFERENCE FILES: src/Encina.Audit.Marten/Crypto/TemporalKeyDocument.cs, src/Encina.Audit.Marten/Projections/ConfigureMartenOperationAuditProjections.cs, src/Encina.Audit.Marten/MartenAuditErrors.cs, tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/AuditResolutionTableIntegrationTests.cs
```

</details>

### Phase 2: Observer, reconciler, EventIds and metrics (PR 2)

> **Goal**: Pauses are recorded and closed while a daemon runs. **Size**: 12 files, about 800 lines. `Refs #3027`.

<details>
<summary><strong>Tasks</strong></summary>

1. First, a day-1 experiment in the integration test: with `AddMarten(...).AddAsyncDaemon(DaemonMode.Solo)`, subscribe to the tracker of `DaemonForMainDatabase()` and record what `ShardState.Failure` exposes (event id, sequence, exception type) and that `Paused` repeats on each retry. Report in the PR.
2. `src/Encina/Diagnostics/EventIdRanges.cs`: `public static readonly (int Min, int Max) AuditMartenShardState = (12750, 12799);`; `src/Encina/PublicAPI.Unshipped.txt`; `docs/engineering/eventid-block-registry.md` (both tables); `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (map `Encina.Audit.Marten` to the second range).
3. `Diagnostics/AuditShardStateLog.cs`: 12750 pause recorded (Warning), 12751 pause closed (Information), 12752 write failed (Error), 12753 reconcile failed (Warning), 12754 daemon coordinator unavailable (Information).
4. `Diagnostics/MartenAuditMeter.cs`: counters `encina.audit.marten.shard_pauses` and `encina.audit.marten.shard_resumes` (tags `shard`, `error_code`).
5. `Health/PausedShardTracker.cs` (`internal sealed : BackgroundService`): subscribes when an `IProjectionCoordinator` is registered (constructor takes `IEnumerable<Marten.Events.Daemon.Coordination.IProjectionCoordinator>`, so DI validates without one); processes the channel; reconciles on a `PeriodicTimer` built with the `TimeProvider`; handles only the two audit shard names; catches per iteration, lets cancellation propagate. Not registered yet.
6. Coverage manifest; tests `tests/Encina.UnitTests/AuditMarten/PausedShardTrackerTests.cs` (fake clock, no coordinator, write failure logged by code), `tests/Encina.GuardTests/AuditMarten/PausedShardGuardTests.cs` (extended), `tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/PausedShardTrackerIntegrationTests.cs` (pause on a poison event, one document, count grows, resolution by restoring the key, document closes).

| File | unit | guard | integration | Justification |
|------|------|-------|-------------|---------------|
| `Health/PausedShardTracker.cs` | 80 | 20 | 70 | Unit tests drive the processing and reconcile loops; guard tests the constructor; integration covers the real subscription. |
| `Diagnostics/AuditShardStateLog.cs` | 0 | 0 | 0 | Source-generated `[LoggerMessage]` partials with no hand-written lines, as `MartenAuditLog`. |
| `Diagnostics/MartenAuditMeter.cs` | 100 | 0 | 60 | Static initialisers run on first use; no parameter to guard. |
| `Diagnostics/EventIdRanges.cs` (`Encina` manifest) | 95 | 0 | 0 | The current manifest number; constants checked by the architecture tests, no parameters. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Issue #3027, plan Phase 2; Phase 1 is merged. A hosted daemon retries a paused shard every health pass and a follower cannot see it (spike #3026).
TASK: Run the day-1 tracker experiment, register EventIds 12750-12799, add the log class, the two counters and PausedShardTracker (observer plus reconciliation per the maintainer's answers to choices 3, 4 and 8), with tests.
KEY RULES: check docs/engineering/eventid-block-registry.md, docs/plans and src for 12750-12799 first; ids packed sequentially; never read PauseReason or failure messages; never throw out of the observer or timer; log codes and exception types only; FakeTimeProvider in tests, no Thread.Sleep; CRAP <= 10; max 15 files and 1500 lines.
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs, src/Encina.Audit.Marten/Diagnostics/MartenAuditLog.cs, docs/engineering/paused-shard-spike-3026.md, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

### Phase 3: Health check and registration (PR 3)

> **Goal**: The check and the opt-in. **Size**: 12 files, about 600 lines. `Refs #3027`.

<details>
<summary><strong>Tasks</strong></summary>

1. `Health/AuditProjectionShardHealthCheck.cs` (`public sealed : EncinaHealthCheck`): `DefaultName = "encina-audit-marten-projections"`, tags `encina`, `audit`, `marten`, `ready`; constructor `(IDocumentStore store)`; query documents with `ClosedAtUtc == null`; data `paused_shard_count`, `failures_by_code`, `shards`.
2. `MartenOperationAuditOptions.cs`: correct the `AddHealthCheck` remarks (no lag detection); add the property of choice 6 option B only if chosen.
3. `ServiceCollectionExtensions.cs` (`AddOptInServices`): register `PausedShardRecorder`, `AddHostedService<PausedShardTracker>()` and `TryAddEnumerable(ServiceDescriptor.Singleton<IEncinaHealthCheck, AuditProjectionShardHealthCheck>())`. The host exposes it with `AddHealthChecks().AddEncinaHealthChecks()` of `Encina.AspNetCore`.
4. `PublicAPI.Unshipped.txt`, coverage manifest, `changelog.d/3027-audit-paused-shard-health.added.md`.
5. Tests: `tests/Encina.UnitTests/AuditMarten/AuditProjectionShardHealthCheckTests.cs` (status mapping, grouping, result carries no message), `ServiceCollectionExtensionsTests.cs` (extended: `ValidateOnBuild`/`ValidateScopes` with and without a coordinator, nothing registered when off, no duplicates), `MartenOperationAuditOptionsTests.cs` (extended), `tests/Encina.GuardTests/AuditMarten/PausedShardGuardTests.cs` (extended), `tests/Encina.ContractTests/AuditMarten/AuditProjectionShardHealthCheckContractTests.cs` (real check behind `IEncinaHealthCheck`), `tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/AuditProjectionShardHealthCheckIntegrationTests.cs` (Healthy, Degraded after a real pause, Healthy after resume, Unhealthy with an unreachable store).

| File | unit | guard | integration | Justification |
|------|------|-------|-------------|---------------|
| `Health/AuditProjectionShardHealthCheck.cs` | 95 | 25 | 80 | Unit tests cover every status; guard tests the constructor; integration runs against PostgreSQL. |
| `ServiceCollectionExtensions.cs` | 85 | 4 | 75 | The current manifest numbers; the new lines are run by the DI and integration tests. |
| `MartenOperationAuditOptions.cs` | 95 | 0 | 0 | The current manifest number; a property bag with no parameters for guard tests. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Issue #3027, plan Phase 3; Phases 1 and 2 are merged.
TASK: Add AuditProjectionShardHealthCheck, register it with the writer behind the opt-in of choice 6, correct the AddHealthCheck documentation and add the tests and changelog fragment.
KEY RULES: result carries codes and counts only, never messages; status per the maintainer's answer to choice 5; DI test with ValidateOnBuild and ValidateScopes; PublicAPI lines; CRAP <= 10; max 15 files and 1500 lines.
REFERENCE FILES: src/Encina.Messaging/Health/EncinaHealthCheck.cs, src/Encina.Audit.Marten/ServiceCollectionExtensions.cs, src/Encina.Audit.Marten/MartenOperationAuditOptions.cs, src/Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs
```

</details>

### Phase 4: Documentation (PR 4)

> **Goal**: The runbook and README. **Size**: 4 files, about 200 lines. `Fixes #3027`.

<details>
<summary><strong>Tasks</strong></summary>

1. `docs/features/audit-marten.md` (`docs-writer`): the health entry, its statuses and data, the opt-in, the standalone-daemon and database-per-tenant limits, HotCold behaviour.
2. `src/Encina.Audit.Marten/README.md`.
3. `tests/Encina.LoadTests/AuditMarten/PausedShardHealth.md` and `tests/Encina.BenchmarkTests/AuditMarten/PausedShardHealth.md` (headings of AGENTS.md section 9).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Issue #3027, plan Phase 4; code is merged.
TASK: Document the paused-shard health check and its limits, add the two justification files.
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
| `Encina.Audit.Marten` | new `AuditMartenShardState` 12750-12799, ids 12750-12754 used | `AuditMarten` 11300-11349 has only 11349 free after the #3049 claims. 12750-12799 had no claim in `src`, the registry or `docs/plans` on 2026-12-02 (claims end at 12749); unmerged branches were not checked, so re-check at brief time |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production | 12 | Document, recorder, tracker, check, log, meter, registration, options, schema, two PublicAPI, EventId ranges |
| Tests | 15 | Unit, guard, contract, integration, allocation map |
| Manifest, registry, changelog | 4 | |
| Docs and justifications | 5 | |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, pre-1.0. Issue #3027: health check for a paused Audit.Marten shard through an Encina-owned document. Plan docs/plans/audit-projection-health-check-implementation-plan-3027.md.
IMPLEMENTATION OVERVIEW: PR 1 document and recorder; PR 2 daemon observer, reconciliation, EventIds and metrics; PR 3 check and opt-in; PR 4 docs.
KEY PATTERNS: no messages or PauseReason stored or reported; TimeProvider; per-iteration catch in loops; opt-in with ValidateOnBuild test; per-flag manifest targets; CRAP <= 10; max 15 files and 1500 lines per PR.
REFERENCE FILES: docs/engineering/paused-shard-spike-3026.md, src/Encina.Audit.Marten/ServiceCollectionExtensions.cs, src/Encina.Messaging/Health/EncinaHealthCheck.cs, src/Encina/Diagnostics/EventIdRanges.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | The state must be current. |
| 2 | OpenTelemetry | ✅ | Pause and resume counters (phase 2). |
| 3 | Structured Logging | ✅ | EventIds 12750-12754, codes and types only. |
| 4 | Health Checks | ✅ | This feature. |
| 5 | Validation | ❌ | No external input. |
| 6 | Resilience | ❌ | One store; the loop catches and the daemon's own retry repeats the notification. |
| 7 | Distributed Locks | ❌ | One writer per leader; the document id is deterministic, so a repeated write is the same document. |
| 8 | Transactions | ❌ | One document per write. |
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

**Risks**: the tracker API members may differ from the XML documentation (day-1 experiment in phase 2; if `ShardState.Failure` gives no event id, store the sequence only and report); an application with a standalone daemon records nothing and the check stays Healthy, which the runbook states.

---

## Next Steps

1. Review; the orchestrator links the plan from #3027 and updates #3341 with choice 2.
2. The maintainer answers choices 2, 3, 4, 5, 6 and 8 when work starts.
3. PRs 1 to 4 in order.
