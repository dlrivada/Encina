# Implementation Plan: resuming a paused `Audit.Marten` shard (daemon-control seam and operator resume)

> **Issue**: [#3341](https://github.com/dlrivada/Encina/issues/3341)
> **Type**: Feature
> **Complexity**: Medium-High (5 PRs, one package)
> **Estimated Scope**: about 3,000 changed lines; 47 file changes across 5 PRs
> **Related**: spike [#3026](https://github.com/dlrivada/Encina/issues/3026) (open), health plan [#3027](https://github.com/dlrivada/Encina/issues/3027), resolver [#3049](https://github.com/dlrivada/Encina/issues/3049), command surfaces [#3025](https://github.com/dlrivada/Encina/issues/3025) and [#3024](https://github.com/dlrivada/Encina/issues/3024), command host [#2983](https://github.com/dlrivada/Encina/issues/2983)

---

## Summary

An unreadable audit event pauses its Marten projection shard. An operator can record a resolution (#3049), but nothing in Encina restarts the shard. This plan adds the piece that does it: a daemon-control seam in `Encina.Audit.Marten` that restarts one audit shard from its stored progression, a gated and audited service over it, and the operator command.

**What it implements**

- An internal seam `IAuditProjectionDaemonControl` (proposal) over the host's `Marten.Events.Daemon.Coordination.IProjectionCoordinator`.
- A service `IAuditProjectionResumer` (proposal) with one operation: resume the shard of one `AuditResolutionTrail`. It returns `Either<EncinaError, AuditShardResumeResult>`.
- Identity and permission gate, write-ahead operation audit, logs, one counter, one span.
- The operator resume command.

**Boundary with the merged plans** (nothing is planned twice):

| Piece | Owner (with the recommended answers) | This plan |
|-------|--------------------------------------|-----------|
| `PausedProjectionShardDocument`, `PausedShardWatchDocument`, recorder, tracker (writer), reconciliation (closer), health check | #3027 plan (choice 2, pending) | Does not create or change them, except one histogram in the closer (Phase 3) |
| `AuditResolution` documents, projections that apply them, `IAuditProjectionResolver`, `ResolutionPermission` | #3049 plan | Reads nothing of the resolutions; reuses `AuditResolutionTrail` (merged) |
| `record`, `show`, `list` commands | #3025 plan; remote declaration #3024 plan | Adds one command beside them (choice 2) |
| Command contract and host | #2983 | Consumes it |

If the maintainer gives the document, writer and closer to this issue (choice 1, option B), phases 1 and 2 of the #3027 plan move here unchanged, including its EventId range, and are delivered before Phase 1 below.

**Spike facts used** ([paused-shard spike](../engineering/paused-shard-spike-3026.md), Marten 9.38.0, JasperFx.Events 2.73.2): a hosted daemon retries a paused shard by itself, a standalone daemon does not; `StartAgentAsync(name)` on a paused agent restarts it from the stored progression; a start on an unresolved event pauses again and skips nothing; a `RewindSubscriptionAsync` floor above the stored progression silently skips events; a follower node does not see the pause, and a start there runs outside the leader election. Shard names are `OperationAuditEntryProjection:All` and `ReadAuditEntryProjection:All`.

**Not verified** (Phase 1 day-1 experiment): `StartAgentAsync` on a `Running` agent or called twice at once; which call reads the local agents without side effects (the spike, section 3.5, warns that `DaemonForDatabase` may start a daemon and names `AllDaemonsAsync()`, the candidate here; whether `DaemonForMainDatabase()`, used by the #3027 plan, does the same is open); the spike says `AddMarten` itself registers the coordinator, so in a host without `AddAsyncDaemon` the "no coordinator" error may be unreachable and the "no agent on this node" error is returned instead. The plan promises no behaviour of these.

**Provider category**: event sourcing (Marten primary); none of the database, caching, transport or lock matrices. **Affected packages**: `Encina.Audit.Marten`.

---

## Design Choices

Choices 15 to 19 are Settled or Trivial. Choices 1 to 14 are Dilemmas left to the maintainer; the phases are written for the recommended options. The spike #3026 questions are cited by their `D` ids.

<details>
<summary><strong>1. Who owns the paused-shard document, its writer and closer, and the seam (issue D34)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) #3027 owns document, writer and closer; this issue owns the seam and the resume command** | Matches the recommendation of the #3027 plan; no part planned twice | Resume lands after or beside the health feature, in two plans |
| B) This issue owns document, writer, closer, seam and command | One lifecycle: detect, record, resume, close | #3027 shrinks to the check and is blocked by this issue |
| C) Each part gets its own issue | Smallest PRs | Three issues to order |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when the health check must be usable before any resume exists. B wins when the record and the resume must be designed as one lifecycle. C wins when each part needs its own review. The question is choice 2 of the #3027 plan; one answer serves both.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Where the operator resume command lives (issue D19)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) Extend the #3025 and #3024 plans with a fourth command | One resolver-plus-resume operator experience | Neither issue mentions resume; both plans are amended |
| **B) This issue delivers the command, following the #3025 conventions** | Tracked where the seam is built | One more command PR; #3024 later adds the remote declaration |
| C) No command: host retry, host restart or the runbook | No new surface | No audited operator step for a standalone daemon |

### Chosen Option: **B (recommended, pending the maintainer)**

### Rationale

- B wins when the resume must be traceable to this issue and ship with its service. A wins when all audit operator commands must be reviewed together. C wins when a hosted daemon with default timers is the only supported topology.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. How the daemon is reached and on which node (D10, D12, D28)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The host's `IProjectionCoordinator`; act only when this node holds the audit shard's agent** | Correct for `Solo` and for the leader; no persisted state | On `HotCold` the operator must run it against the leader; a standalone daemon is not covered |
| B) Build a second daemon (`BuildProjectionDaemonAsync`) | Works where no host daemon exists | Measured: the host agent stays stale and can stop with `ProgressionProgressOutOfOrderException` |
| C) Persist a resume request that the leader consumes | Works from any node, respects leadership | New document, background consumer, crash states and a delayed result |
| D) As A, but a node without the agent answers `Conflict` instead of `Unavailable` | Stays inside the ADR-062 rules (R2, the operation does not fit the current state); no hint to retry the same node | A caller behind a load balancer gets no signal that another node could serve it |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins for single-node and leader-addressable deployments. B wins only for a process with no host daemon. C wins when operators cannot choose the node.
- Under A and D a node without an agent for the shard returns `audit.marten.resume_agent_not_on_node` and never calls `StartAgentAsync` there. The category is the only difference. ADR-062 R1 to R7 name no `Unavailable` case for a topology condition, so A's `Unavailable` (503, retry may reach the leader) is a judgement the maintainer confirms; D wins where a retry against the same node must not be invited. Residual window: leadership can move between the check and the start; Marten's progression check keeps the rows correct (spike section 3.5). Several real nodes are not measured, and the documentation says so. No resume state is persisted, so a crash loses nothing (spike section 3.7, keyed read models only).

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Which recovery operations the seam offers (D4, D8, D16)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Restart the shard only** | Smallest and safest surface; 0.3 s against 9.75 s for a rebuild at 20,000 events | An amendment of an already projected event still needs the documented rebuild |
| B) Also rebuild | One surface for the poison event and for amendments | Long-running, and a rebuild leaves the shard `Stopped` |
| C) Also a rewind with the floor computed by the seam | Targeted replay | The riskiest Marten call; a wrong floor skips events |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins for the poison event, which is what pauses a shard. B wins where amendments are frequent and operators have no code access. C wins where a rebuild is too expensive for amendments.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Call sequence and blast radius (D7, D9)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `StartAgentAsync` on the one shard named by the trail** | Fewest steps; sibling and application shards untouched | No explicit stop before the start |
| B) `StopAgentAsync` then `StartAgentAsync` on that shard | Explicit state reset | Adds the stop and its drain time |
| C) `IProjectionCoordinator.PauseAsync` and `ResumeAsync` | One call for everything | Stops and starts every shard of the application |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins for the measured paused-agent case. B wins if the day-1 experiment shows a paused agent that a start alone does not recover. C wins when several shards of the store are paused and a full restart is acceptable.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Check for a resolution before restarting (D15)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Restart without checking** | A cause repaired outside the resolver (a restored key) is not refused; no dependency on #3049 projections; safe (it pauses again) | A premature resume adds two Error log entries |
| B) Require an effective resolution for the failing event | Quieter logs; the operator learns why nothing would change | Refuses legitimate repairs; needs `agent.Failure` and the #3049 effective-resolution rule |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins where operators repair keys or data as well as record resolutions. B wins where the only supported repair is a recorded resolution.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Marten's own retry (D2, D18)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Document it; change and validate nothing** | No new code; Encina does not own the store-wide settings | An unresolved event logs about 24 Error entries per minute; the retry may resume before the operator |
| B) The startup guard also warns when `AgentPauseTime` is small | Visible choice for the application | A warning most applications will ignore |
| C) The startup guard requires a large `AgentPauseTime` | The resume becomes an explicit, audited operator step | Store-wide: changes the application's own shards |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins where recovery speed matters most. B wins where operators want the trade-off surfaced. C wins where every restart of the audit pipeline must have a named operator. The command works under all three.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Public surface of the seam (D21)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Public gated service `IAuditProjectionResumer`; the daemon seam stays internal** | Applications can build their own operator surface; no ungated call is public | One more public interface to keep |
| B) Everything internal; only the command can resume | Smallest public API | A host without `Encina.Cli` cannot resume |
| C) Public daemon seam and public service | Applications can compose their own gate | A public call with no gate or audit |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when the application has its own admin tooling. B wins when the command is the only supported path. C wins when an application must replace the gate.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Permission (D23)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Reuse `MartenOperationAuditOptions.ResolutionPermission` (default `audit:resolve`)** | One operator role resolves and resumes | Requires #3049 phase 4c merged; no separation of duties |
| B) A new `ResumePermission` (default `audit:resume`) | Separation of duties | A second setting; three more files in PR 2 |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins where the person who resolves also restarts. B wins where infrastructure operators may restart shards but must not declare events unreadable.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. Tenant scoping of a store-global action</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) With `Encina.MultiTenancyMarker` registered, also require the platform-operator permission of #2972 D22 (c) and a mandatory reason per use** | A tenant operator cannot restart a shard shared by all tenants; the reason D22 (c) asks for is recorded | That permission has no delivering issue yet; the operation takes a reason |
| B) The audit permission alone, no reason | Nothing new to wait for; a smaller signature | A tenant-scoped grant acts across tenants |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- Both deny without a permission. A wins while operating the audit pipeline is a platform role; B wins in deployments where every holder of the audit permission is a platform operator. This is choice 7 of the #3025 plan; one answer serves both. Under A, if the permission does not exist when PR 2 starts, the PR stops and reports. Under A the reason follows the #3049 handling of operator reasons: trimmed, non-blank, at most `AuditResolutionLimits.ReasonMaxLength` characters, stored only in the `Metadata` of the encrypted requested entry, never logged or traced; with the marker registered, a missing or oversized reason returns `audit.marten.resume_invalid_reason` (`Validation`) and nothing is started; without the marker the reason is optional.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Which agent states can be resumed</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Paused` only; any other state returns `audit.marten.resume_not_paused` (`Conflict`)** | Never restarts a shard someone stopped on purpose | After a manual rebuild a `Stopped` shard needs the host retry or a restart |
| B) `Paused` or `Stopped` | Covers the shard a rebuild leaves `Stopped` | Can undo a deliberate stop |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins where maintenance stops shards deliberately. B wins where operators run rebuilds and expect the command to finish the job.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. What the result claims</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) "Start requested": shard name, position before the start and status read right after** | Returns at once; claims nothing the call cannot know | The operator checks health (#3027) to learn whether it paused again |
| B) Wait, with a bounded timeout, until the progression moves or the shard pauses again | The answer says whether the resume worked | Needs a timeout setting and a wait on the injected `TimeProvider` |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins with a health check in place; the command output says that "started" is not "caught up". B wins for unattended scripts that must know the outcome.

**Class:** Dilemma

</details>

<details>
<summary><strong>13. Audit entries of one resume</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A requested entry before the start and an outcome entry after it** | The trail says what was asked and what happened | Two entries per resume |
| B) The requested entry only | One write | A failed start looks like a successful action |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins where the trail is evidence of what was done; a failed outcome write returns `audit.marten.resume_audit_failed` with the fact that the start was already requested. B wins where the logs are the record of outcomes. `AuditOutcome` has no pending value, so the two entries use distinct actions (`ResumeAuditShardRequested`, `ResumeAuditShard`).

**Class:** Dilemma

</details>

<details>
<summary><strong>14. Daemon hosting and operator id in telemetry (D13)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Encina hosts no daemon; spans and metrics carry shard and outcome, not the operator id** | The application keeps control of its daemon; no personal data in telemetry | Without `AddAsyncDaemon` the command returns an error; traces do not name the operator |
| B) `AddEncinaAuditMarten` registers a daemon | Resume works out of the box | Overlaps the open store questions of #2930 and changes application startup |
| C) A, plus the operator id as a span attribute (the issue's proposed `operator` attribute) | Traces are searchable by operator | Personal data in the tracing backend; it is already in the audit entry |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins by default. B wins where no application code configures Marten daemons. C wins where the tracing backend is approved to hold operator identifiers.

**Class:** Dilemma

</details>

<details>
<summary><strong>15. Resume never skips and takes no sequence (D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Restart from the stored progression; no sequence or floor parameter exists** | No event is lost | The healthy events of the failing page are applied again (upserts) |
| B) Restart at a caller-supplied or later sequence | Fewer re-applied events | The failing page commits nothing, so this skips audit events (measured) |

### Chosen Option: **A**

### Rationale

- B skips events, which is excluded. A computed rewind for amendments (choice 4, option C) would not change this rule: the caller never supplies a sequence.

**Class:** Settled
**Settled by:** maintainer decision G4 = (d) on #3111 (skipping failing audit events excluded); measurements of spike #3026 section 3.3

</details>

<details>
<summary><strong>16. Gate and write-ahead audit fail closed</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Anonymous or missing context and a missing permission deny; the requested entry is written and awaited before the daemon call; if it fails, nothing is restarted** | No unattributed or unrecorded restart | A broken audit store blocks the resume |
| B) Restart first, audit best effort | Works with a broken audit store | Fails open and can leave no record |

### Chosen Option: **A**

### Rationale

- The requested entry is appended through `IOperationAuditStore.RecordAsync`; it holds user id, tenant when present, shard name and, on failure, an error code, never a message. A paused operation shard does not block the append: the event is stored and projected after the shard resumes.

**Class:** Settled
**Settled by:** AGENTS.md section 3 (gates fail closed); ADR-058 D15 to D17 (written ahead and awaited, an audit failure fails the command)

</details>

<details>
<summary><strong>17. The operation names a trail, not a shard string</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `AuditResolutionTrail` (`Operation`, `Read`), mapped to the two shard names** | No unknown shard name can reach Marten; the caller cannot name an application shard (whether other shards are ever touched is decided by choice 5: under its options A and B they are not, under C all are restarted) | A third audit trail would need an enum value |
| B) A free shard-name string | Flexible | Reaches any projection of the application, and a wrong name may be silently ignored (measured for a rewind) |

### Chosen Option: **A**

### Rationale

- The public enum already means "which audit projection". An undefined value returns `audit.marten.resume_invalid_trail` (`Validation`).

**Class:** Trivial
**Settled by:** convention of `src/Encina.Audit.Marten/Resolution/AuditResolutionTrail.cs` (#3049)

</details>

<details>
<summary><strong>18. Registration and auditing of denials</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `AddEncinaAuditMarten` registers the service with `TryAdd`; a denial writes one `Denied` entry with the code and the actor (or "anonymous"), and stays denied if that write fails** | Same shape as the resolver | A dormant service when nobody calls it |
| B) A separate opt-in switch; denials logged only | Nothing registered unless asked | Two shapes for sibling operator services |

### Chosen Option: **A**

### Rationale

- The resolver is registered and audits denials this way; the gate is what protects the call.

**Class:** Trivial
**Settled by:** convention of the #3049 plan (Phase 4 registration; maintainer decision 15 on denial auditing)

</details>

<details>
<summary><strong>19. Instrument and span names</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Counter `encina.audit.marten.shard_resume_attempts`, histogram `encina.audit.marten.shard_paused_duration` (unit `s`), span `AuditMarten.ResumeShard`, attribute `audit.marten.shard`** | Same shape as the package's existing counters (plural), spans (`AuditMarten.{Operation}`) and tag constants (`audit.marten.*`) | Differs from the names the issue proposed |
| B) The issue's `shard_resume_attempt`, `encina.audit.marten.shard.resume` and `shard.name` | Matches the issue text | A second naming scheme in one package |

### Chosen Option: **A**

### Rationale

- The issue's observability table is illustrative; this row supersedes its names.

**Class:** Trivial
**Settled by:** convention of `MartenAuditMeter` and `MartenAuditActivitySource` in `src/Encina.Audit.Marten/Diagnostics/`; ADR-054 instrument naming

</details>

---

## Implementation Phases

Names are proposals. Merge order: #3049 phase 4a (`AuditResolutionLimits`, choice 10 option A) and 4c (choice 9 option A), the #3027 plan phases 1 and 2 (they register `AuditMartenShardState`), then PR 1, PR 2, PR 3; PR 4 after #2983 and #3025 PR 1; PR 5 last.

**Error codes** (added to `MartenAuditErrors`, ADR-062):

| Code | Category | Rule | Added in |
|------|----------|------|----------|
| `audit.marten.resume_invalid_trail` | `Validation` | R3 | PR 1 |
| `audit.marten.resume_daemon_unavailable` (no coordinator registered) | `Internal` | R1, R4 (host configuration) | PR 1 |
| `audit.marten.resume_agent_not_on_node` | `Unavailable` (recommended) or `Conflict` | choice 3, options A and D | PR 1 |
| `audit.marten.resume_not_paused` | `Conflict` | R2 (invalid transition) | PR 1 |
| `audit.marten.resume_failed` (a Marten call threw) | `Internal` | R4 | PR 1 |
| `audit.marten.resume_principal_required` | `Unauthenticated` | R6 | PR 2 |
| `audit.marten.resume_forbidden` | `Forbidden` | R6 | PR 2 |
| `audit.marten.resume_invalid_reason` (choice 10 option A) | `Validation` | R3 (field rule), as `invalid_resolution_reason` | PR 2 |
| `audit.marten.resume_audit_failed` | `Internal` | R4 | PR 2 |

Cancellation propagates as `OperationCanceledException` (AGENTS.md section 3). Exceptions are logged through `ForLogging()`.

### Phase 1: Daemon-control seam (PR 1)

> **Goal**: Read the local agent of an audit shard and start it. **Size**: 10 files, about 650 lines. `Refs #3341`.

<details>
<summary><strong>Tasks</strong></summary>

1. First, a day-1 experiment in the integration test: the unverified points of the Summary (including whether `AllDaemonsAsync()` and `DaemonForMainDatabase()` can start a daemon, and whether the coordinator is registered without `AddAsyncDaemon`), plus what `CurrentAgents()` exposes for a paused audit shard. Report in the PR; the seam reads through `AllDaemonsAsync()` unless the experiment shows it is unsuitable, and if every read path can start a daemon, stop and report.
2. `src/Encina.Audit.Marten/Resume/IAuditProjectionDaemonControl.cs` (`internal`, namespace `Encina.Audit.Marten.Resume`): `ValueTask<Either<EncinaError, AuditShardAgentState>> GetAsync(AuditResolutionTrail trail, CancellationToken ct)` and `StartAsync(AuditResolutionTrail trail, CancellationToken ct)`; the file also declares `internal sealed record AuditShardAgentState(string ShardName, AgentStatus Status, long Position)`.
3. `Resume/MartenAuditProjectionDaemonControl.cs` (`internal sealed`): constructor `(IEnumerable<Marten.Events.Daemon.Coordination.IProjectionCoordinator> coordinators, ILogger<MartenAuditProjectionDaemonControl> logger)`, so DI validates without a daemon. No coordinator, no local agent, a state other than `Paused` and a thrown call each return their code. Never calls a rewind, rebuild, pause or coordinator-wide method.
4. `MartenAuditErrors.cs`: the five PR 1 codes. `Diagnostics/AuditShardResumeLog.cs` (new, `[LoggerMessage]`) with the seam's ids 12955 to 12958; a thrown call is logged here through `ForLogging()`. `PublicAPI.Unshipped.txt`, coverage manifest.
5. Tests: `tests/Encina.UnitTests/AuditMarten/AuditProjectionDaemonControlTests.cs`, `MartenAuditErrorsTests.cs` (extended: code and category), `tests/Encina.GuardTests/AuditMarten/AuditShardResumeGuardTests.cs` (constructor arguments, undefined trail, each new error factory), `tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/AuditShardResumeIntegrationTests.cs` (`[Collection(MartenCollection.Name)]`: pause with a hosted daemon whose `AgentPauseTime` is large, restore the key, start, every event projected; a start without repair pauses again; the sibling shard never stops; a standalone daemon or no daemon gives the code).

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Resume/IAuditProjectionDaemonControl.cs` | 100 | 0 | 0 | 0 | 100 | A record with generated members; no parameter checks to guard; internal, no contract surface. |
| `Resume/MartenAuditProjectionDaemonControl.cs` | 95 | 25 | 0 | 0 | 80 | Unit tests reach every `Left`; guard tests the constructor and arguments; internal type; integration drives a real daemon. |
| `MartenAuditErrors.cs` | 100 | 100 | 0 | 0 | 20 | The current manifest numbers; the new factories are called by the unit and guard tests. |
| `Diagnostics/AuditShardResumeLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated `[LoggerMessage]` partials with no hand-written lines, as `MartenAuditLog`. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Issue #3341, plan docs/plans/audit-paused-shard-resume-implementation-plan-3341.md. Apply the maintainer's answers to choices 1, 3, 4, 5 and 11 first. Spike: docs/engineering/paused-shard-spike-3026.md.
TASK: Run the day-1 experiment, then add the internal seam IAuditProjectionDaemonControl, its Marten implementation, the log class with EventIds 12955-12958 (re-checked as free) and the five error codes with unit, guard and real-daemon integration tests and manifest entries.
KEY RULES: no sequence or floor parameter; never call RewindSubscriptionAsync, RebuildProjectionAsync or coordinator PauseAsync/ResumeAsync; never start a shard with no local agent; Either and CancellationToken; ADR-062 categories as in the plan; exceptions through ForLogging(); CRAP <= 10; max 15 files and 1500 lines; integration against real PostgreSQL, never a .md.
REFERENCE FILES: src/Encina.Audit.Marten/MartenAuditErrors.cs, src/Encina.Audit.Marten/Resolution/AuditResolutionTrail.cs, tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/AuditProjectionUnreadableEventIntegrationTests.cs
```

</details>

### Phase 2: Gated and audited resume service (PR 2)

> **Goal**: The public operation. **Size**: 12 files, about 800 lines (15 under choice 9 option B). `Refs #3341`.

<details>
<summary><strong>Tasks</strong></summary>

1. `Resume/IAuditProjectionResumer.cs` (public): `ValueTask<Either<EncinaError, AuditShardResumeResult>> ResumeAsync(AuditResolutionTrail trail, string? reason = null, CancellationToken cancellationToken = default)`; the `reason` parameter exists under choice 10 option A only.
2. `Resume/AuditShardResumeResult.cs` (public sealed record): `ShardName`, `PositionBeforeStart`, `StatusAfterStart` (a string, so no Marten type leaks).
3. `Resume/AuditProjectionResumer.cs` (`internal sealed`): constructor `(IAuditProjectionDaemonControl control, IOperationAuditStore auditStore, IRequestContextAccessor requestContext, IOptions<MartenOperationAuditOptions> options, IServiceProvider services, TimeProvider timeProvider, ILogger<AuditProjectionResumer> logger)`; `services` is used only to detect `MultiTenancyMarker`. Order: identity, permission (and choice 10), reason, trail, state, requested entry, start, outcome entry.
4. `Diagnostics/AuditShardResumeLog.cs` (from PR 1): add ids 12959 to 12961 (Research table).
5. `MartenAuditErrors.cs`: the four PR 2 codes (three without choice 10 option A). `PublicAPI.Unshipped.txt`, coverage manifest. Under choice 9 option B: `MartenOperationAuditOptions.cs`, its validator and `MartenOperationAuditOptionsTests.cs`.
6. Tests: `tests/Encina.UnitTests/AuditMarten/AuditProjectionResumerTests.cs` (every denial, a missing or oversized reason with the marker, a null reason accepted without it, no start when the requested entry fails, outcome entry failure, no message stored, the reason only in the entry metadata), `MartenAuditErrorsTests.cs` (extended), `tests/Encina.GuardTests/AuditMarten/AuditShardResumeGuardTests.cs` (extended: constructor, error factories and the valid result of a null reason without the marker), `tests/Encina.ContractTests/AuditMarten/AuditProjectionResumerContractTests.cs` (real resumer behind the interface: never `Right` without identity and permission), `tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/AuditShardResumeIntegrationTests.cs` (extended: entries persisted around a real resume).

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Resume/IAuditProjectionResumer.cs` | 0 | 0 | 0 | 0 | 0 | Interface declaration: no coverable lines. |
| `Resume/AuditShardResumeResult.cs` | 100 | 0 | 100 | 0 | 100 | A record with no parameter checks for guard tests. |
| `Resume/AuditProjectionResumer.cs` | 95 | 25 | 40 | 0 | 70 | Unit tests reach every branch; guard tests the constructor; contract tests the denial and success paths; integration the real path. |
| `Diagnostics/AuditShardResumeLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated `[LoggerMessage]` partials with no hand-written lines, as `MartenAuditLog`. |
| `MartenAuditErrors.cs` | 100 | 100 | 0 | 0 | 20 | The current manifest numbers. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Issue #3341, plan Phase 2; PR 1 and the #3027 PR that registers AuditMartenShardState are merged. Apply the maintainer's answers to choices 6, 8, 9, 10, 12 and 13. If the permission needed by choice 9 or 10 does not exist, stop and report.
TASK: Add IAuditProjectionResumer, its result, implementation, the log ids 12959-12961 in the PR 1 log class and the PR 2 error codes (with the reason of choice 10 option A), with unit, guard, contract and integration tests.
KEY RULES: fail closed; requested entry written and awaited before the daemon call; entries and logs carry codes and exception types only; TimeProvider; PublicAPI lines; CRAP <= 10; max 15 files and 1500 lines.
REFERENCE FILES: src/Encina.Audit.Marten/MartenOperationAuditStore.cs, src/Encina.Security.Audit/OperationAuditEntry.cs, src/Encina/Abstractions/IRequestContextAccessor.cs, src/Encina.Audit.Marten/Diagnostics/MartenAuditLog.cs
```

</details>

### Phase 3: Registration and telemetry (PR 3)

> **Goal**: The service resolves from DI and is observable. **Size**: 11 files, about 550 lines. `Refs #3341`.

<details>
<summary><strong>Tasks</strong></summary>

1. `ServiceCollectionExtensions.cs`: `TryAddSingleton<IAuditProjectionDaemonControl, MartenAuditProjectionDaemonControl>()`, `TryAddScoped<IAuditProjectionResumer, AuditProjectionResumer>()` and `TryAddSingleton<IRequestContextAccessor, RequestContextAccessor>()` (registration completeness: `AddEncinaAuditMarten` does not register the accessor today, and the #3049 phase that adds it, 4d, is not a dependency here).
2. `Diagnostics/MartenAuditMeter.cs`: counter `encina.audit.marten.shard_resume_attempts` (tags `shard`, `outcome`, `error_code`) and histogram `encina.audit.marten.shard_paused_duration` (unit `s`, tag `shard`), ADR-054.
3. `Diagnostics/MartenAuditActivitySource.cs`: span `AuditMarten.ResumeShard`. With multi-tenancy on and an ambient tenant, the tenant id is a span attribute and a tag of the attempts counter (ADR-054 D4); otherwise no tenant tag.
4. `Resume/AuditProjectionResumer.cs`: emit them. `Health/PausedShardTracker.cs` (from #3027): record the histogram when a pause closes; no tenant tag there, because the shard is global and no request is ambient.
5. Coverage manifest, `changelog.d/3341-audit-shard-resume.added.md`.
6. Tests: `tests/Encina.UnitTests/AuditMarten/ServiceCollectionExtensionsTests.cs` (extended: `ValidateOnBuild` and `ValidateScopes`, with and without a daemon and without any prior request-identity registration, no duplicates), `AuditShardResumeTelemetryTests.cs`, `PausedShardTrackerTests.cs` (extended), `tests/Encina.IntegrationTests/Infrastructure/Marten/Audit/AuditShardResumeIntegrationTests.cs` (extended: resolved from the container).

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `ServiceCollectionExtensions.cs` | 85 | 4 | 0 | 0 | 75 | The current manifest numbers; the existing guard test of the method's null check holds the guard figure. |
| `Diagnostics/MartenAuditMeter.cs` | 100 | 0 | 0 | 0 | 60 | The #3027 plan numbers; static initialisers, no parameters. |
| `Diagnostics/MartenAuditActivitySource.cs` | 75 | 0 | 0 | 0 | 0 | The current manifest number; the starter has no argument checks. |
| `Health/PausedShardTracker.cs` | 80 | 20 | 0 | 0 | 70 | The #3027 plan numbers, kept; its guard test stays in `PausedShardGuardTests`. |
| `Resume/AuditProjectionResumer.cs` | 95 | 25 | 40 | 0 | 70 | Unchanged from PR 2; the telemetry lines are run by the telemetry unit and integration tests. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Issue #3341, plan Phase 3; PR 2 is merged. Apply the maintainer's answer to choice 14.
TASK: Register the seam and the service, add the counter, histogram and span, record the paused duration in the #3027 closer, and add DI and telemetry tests and the changelog fragment.
KEY RULES: tenant tags only when multi-tenancy is on; no operator id unless choice 14 says so; durations in seconds; DI test with ValidateOnBuild and ValidateScopes; changelog through mechanical-fixer; CRAP <= 10.
REFERENCE FILES: src/Encina.Audit.Marten/ServiceCollectionExtensions.cs, src/Encina.Audit.Marten/Diagnostics/MartenAuditMeter.cs, docs/architecture/adr/054-observability-conventions-and-trace-propagation.md
```

</details>

### Phase 4: Operator command (PR 4)

> **Goal**: The command, under choice 2 option B. **Size**: 7 files, about 600 lines. `Refs #3341`. Blocked by #2983 and #3025 PR 1.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Audit.Marten/Commands/AuditShardResumeCommand.cs` (`internal sealed`, implements the #2983 contract): arguments `trail` and, under choice 10 option A, `--reason`; mutating, so dry run by default (reads the local agent state and writes nothing but what the contract requires for dry runs) and executes only on confirmation; prints shard, position and status, never a message; its dry run uses the same gate as `ResumeAsync` through an internal `PreviewAsync` added to the resumer.
2. `ServiceCollectionExtensions.cs`: register it as the #3025 commands are. `Resume/AuditProjectionResumer.cs`: the internal preview.
3. Coverage manifest; tests `tests/Encina.UnitTests/AuditMarten/AuditShardResumeCommandTests.cs`, `tests/Encina.GuardTests/AuditMarten/AuditShardResumeGuardTests.cs` (extended: command constructor and null input), `tests/Encina.ContractTests/AuditMarten/AuditShardResumeCommandContractTests.cs` (metadata: mutating, declared permission).

The DI assertion goes into the new unit test file and the end-to-end run into the PR 3 integration tests through the service; if the #2983 contract needs a host to run a command, add that case to `AuditShardResumeIntegrationTests.cs`.

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Commands/AuditShardResumeCommand.cs` | 90 | 25 | 10 | 0 | 0 | Unit tests cover dry run, execute and each `Left`; guard tests the constructor; contract tests read the metadata; the real path is proven through the service. |
| `Resume/AuditProjectionResumer.cs` | 95 | 25 | 40 | 0 | 70 | Unchanged from PR 2. |
| `ServiceCollectionExtensions.cs` | 85 | 4 | 0 | 0 | 75 | The current manifest numbers; the command registration is asserted by the new unit tests and the existing guard test of the method's null check holds the guard figure. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Issue #3341, plan Phase 4; #2983 and #3025 PR 1 are merged. Apply the maintainer's answer to choice 2: under option A move this phase into the #3025 and #3024 plans; under C skip it.
TASK: Add the resume command (dry run by default, explicit confirmation), register it and test it.
KEY RULES: follow the #2983 contract; the identity comes from the host, never from an argument; no message in output; if the contract cannot declare a mutating command or the permission, stop and report.
REFERENCE FILES: docs/plans/audit-projection-resolver-cli-implementation-plan-3025.md, docs/architecture/adr/058-encina-cli-command-architecture.md
```

</details>

### Phase 5: Documentation (PR 5)

> **Goal**: Runbook, ADR and justifications. **Size**: 7 files, about 450 lines. `Fixes #3341`.

<details>
<summary><strong>Tasks</strong></summary>

1. `docs/features/audit-marten.md` (`docs-writer`): resume after a resolution; hosted against standalone daemon; leader requirement on `HotCold`; what "start requested" means; several real nodes unverified.
2. `src/Encina.Audit.Marten/README.md`.
3. `docs/architecture/adr/` new ADR for resuming a paused audit shard (ADR number assigned when the ADR pull request opens) and its row in `docs/architecture/adr/index.md`. If #3026 produces that ADR first, update it instead.
4. `tests/Encina.LoadTests/AuditMarten/AuditShardResume.md`, `tests/Encina.BenchmarkTests/AuditMarten/AuditShardResume.md`, `tests/Encina.PropertyTests/AuditMarten/AuditShardResume.md`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: Issue #3341, plan Phase 5; code is merged.
TASK: Document the resume, write or update the ADR and add the three justification files.
KEY RULES: docs through docs-writer; identifiers must exist in src/; state the unverified topologies; no hand-typed coverage figures.
REFERENCE FILES: docs/features/audit-marten.md, docs/engineering/paused-shard-spike-3026.md, .claude/skills/encina-docs/SKILL.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Section | Requirement used here |
|----------|---------|-----------------------|
| AGENTS.md | sections 3, 6, 7 | Fail closed, no messages in logs or storage, EventIds |
| ADR-058 | D10, D15 to D17 | Dry run by default; write-ahead audit |
| ADR-062 | R1 to R6 | Error categories |
| ADR-054 | D4, instrument names | Tenant tags, units |
| GDPR | Art. 5(2) | A recorded operator action on the audit pipeline |
| Marten 9.38.0, JasperFx.Events 2.73.2 | `IProjectionCoordinator`, `IProjectionDaemon` | Seam |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `AuditResolutionTrail` | `src/Encina.Audit.Marten/Resolution/` | Operation argument |
| `MartenAuditErrors` | `src/Encina.Audit.Marten/MartenAuditErrors.cs` | New codes |
| `IOperationAuditStore`, `OperationAuditEntry`, `AuditOutcome` | `src/Encina.Security.Audit/` | Audit entries |
| `IRequestContextAccessor`, `IRequestContextScopeFactory.RunAsServiceAsync` | `src/Encina/` | Operator identity |
| `AddEncinaAuditMarten` | `src/Encina.Audit.Marten/ServiceCollectionExtensions.cs` | Registration |
| `MartenAuditMeter`, `MartenAuditActivitySource` | `src/Encina.Audit.Marten/Diagnostics/` | Telemetry |
| `MartenCollection` / `MartenFixture` | `tests/Encina.IntegrationTests/Infrastructure/Marten/` | Real PostgreSQL |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Audit.Marten` | `AuditMartenShardState` 12950-12999 (claimed by the #3027 plan, ids 12950-12954), ids 12955-12961 here | PR 1: 12955 daemon unavailable, 12956 no agent on this node, 12957 not paused, 12958 start failed. PR 2: 12959 start requested, 12960 denied, 12961 audit write failed. `AuditMarten` (11300-11349) has only 11349 free. No claim of 12955-12999 outside that range was found in `docs/plans` on `main` or on the `origin/docs/plan-*` heads on 2026-12-07. No new block; re-check before registering |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production | 12 | Seam (2), resumer (3), log, command, errors, meter, activity source, registration, tracker |
| Tests | 11 | Unit, guard, contract and integration files |
| PublicAPI, manifest, changelog | 3 | One of each |
| Docs and justifications | 7 | Runbook, README, ADR, index, three justification files |

Changes per PR: 10, 12, 11, 7, 7.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, pre-1.0. Issue #3341: resume a paused Audit.Marten projection shard. Plan docs/plans/audit-paused-shard-resume-implementation-plan-3341.md. The paused-shard document, writer, closer and health check belong to #3027; the resolver to #3049.
IMPLEMENTATION OVERVIEW: PR 1 internal daemon seam; PR 2 gated and audited service; PR 3 DI and telemetry; PR 4 operator command; PR 5 docs and ADR.
KEY PATTERNS: Either and CancellationToken; never skip an event, no sequence parameter; act only on a local paused agent; fail closed; write-ahead audit; codes only; per-flag manifest targets; CRAP <= 10; max 15 files and 1500 lines per PR.
REFERENCE FILES: docs/engineering/paused-shard-spike-3026.md, src/Encina.Audit.Marten/ServiceCollectionExtensions.cs, src/Encina.Audit.Marten/MartenAuditErrors.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | The agent state must be current. |
| 2 | OpenTelemetry | ✅ | Span, attempts counter, paused-duration histogram (Phase 3). |
| 3 | Structured Logging | ✅ | EventIds 12955-12961. |
| 4 | Health Checks | ❌ | The paused-shard check is #3027; this operation adds no dependency to probe. |
| 5 | Validation | ✅ | The trail value is checked; the reason of choice 10 option A is the only free text and is bounded. |
| 6 | Resilience | ❌ | One operator action; an automatic retry would hide the outcome, and Marten has its own retry. This supersedes the "Deferred" of the issue's matrix: nothing is left to defer. |
| 7 | Distributed Locks | ❌ | Marten's leader election and progression check cover concurrent starts (choice 3). |
| 8 | Transactions | ❌ | A daemon call cannot join a database transaction; the write-ahead entry covers it. |
| 9 | Idempotency | ✅ | A repeated resume is harmless: a start on an unrepaired event pauses again and skips nothing; under choice 11 option A a running shard returns `resume_not_paused`. |
| 10 | Multi-Tenancy | ✅ | Platform-scope gate (choice 10) and ADR-054 D4 tags; the shard itself is global. |
| 11 | Module Isolation | ❌ | Audit projections carry no `ModuleId`. |
| 12 | Audit Trail | ✅ | Requested and outcome entries, denials. |

---

## Prerequisites & Dependencies

| Item | Status | Effect |
|------|--------|--------|
| Spike #3026 | Open; report merged | Its questions are choices 1 to 14 here; one answer serves both |
| #3027 phases 1 and 2 | Planned | Register the EventId range and add the tracker (Phase 3) |
| #3049 phases 4a and 4c | Planned | `AuditResolutionLimits` (choice 10 option A) and `ResolutionPermission` (choice 9 option A) |
| #2983, #3025 PR 1 | Open | Command contract (Phase 4) |
| Platform-operator permission (#2972 D22) | No delivering issue | Needed under choice 10 option A; the orchestrator assigns it, as the #3025 plan already asks |
| #2930 | Open | A separate audit store changes which coordinator supplies the daemon; repeat the topology steps if decided |

**Risks**: the daemon API may behave differently from the spike with the real encrypting projections (day-1 experiment); several real nodes are unmeasured; with Marten's default timers the host may restart the shard before the operator, who then gets `resume_not_paused`.

---

## Next Steps

1. Review; link the plan from #3341 and note choice 1 on #3027.
2. The maintainer answers choices 1 to 14 when work starts.
3. PRs 1 to 5 in the merge order above.
