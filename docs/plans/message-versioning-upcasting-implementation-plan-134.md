# Implementation Plan: `Encina.Messaging` message versioning beyond the stable-names slice (version skew, per-version handlers, cached inbox responses)

> **Issue**: [#134](https://github.com/dlrivada/Encina/issues/134)
> **Type**: Feature
> **Verified against**: origin/main `736681995` (2026-12-08); the repository targets `net11.0` (`Directory.Build.props`)
> **Complexity**: Medium (6 phases, tests on all 10 database providers, 7 pull requests, no schema change under the recommendations)
> **Estimated Scope**: ~300-420 lines of production code + ~900-1,200 lines of tests
> **Prerequisite**: [#1221](https://github.com/dlrivada/Encina/issues/1221) (plan `stable-message-type-names-implementation-plan-1221.md`), not implemented today

---

## Summary

The minimal slice of #134 is owned by the merged #1221 plan and is **not repeated here**: `[MessageType("name.vN")]`, the registry built at start-up, `IMessageTypeNames`, `IMessagePayloadReader`, chained `IMessageUpcaster<TFrom,TTo>`, the assembly-qualified fallback, and the routing of every writer and reader of a persisted type name (including the CDC handler). SPEC-002 REQ-032, AC-032 and P-19 are met by that plan; SPEC-002 records #134 as in 1.0 since SPEC-000 DEC-009.

What `src/` has today: no message registry and no message upcaster. `Encina.Marten` has `IEventUpcaster` and `EventUpcasterRegistry` for events only. `OutboxBatchProcessor` and `SchedulerOrchestrator` call `Type.GetType` and treat an unknown type as a delivery failure that consumes a retry. `InboxOrchestrator` caches the response as JSON (`ResponseEnvelope<T>`) and reads it back into today's `TResponse`, whatever shape wrote it.

What this plan adds on top of #1221:

1. **Version skew**: a reader that meets a version newer than it knows (an old instance reading the shared outbox during a rolling deployment) reports it as such (`message_type.newer_version`), visibly and distinctly from an unknown name (Design Choice 1).
2. **Per-version handlers**: a message type may keep an old version as a live type with its own handler (Design Choice 2).
3. **Cached inbox responses**: the envelope records the response's registry name and an old response is upcast before it is returned to a duplicate (Design Choice 4).
4. The strategy model of the issue (`VersioningStrategy`, `UnknownVersionHandling`) is settled by what is registered, not by a global enum (Design Choice 3).

Estimated scope: about 52 distinct files. Affected packages: `Encina.Messaging`, `Encina.Cdc`, `Encina` (`EventIdRanges.cs`, the attribute). Provider category: Database (10), by test only: the type columns and the inbox `Response` column already exist, so no provider code changes under the recommended options.

## Design Choices

<details>
<summary><strong>1. A stored version newer than this instance knows (zero-downtime deployments)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Distinct error code on the existing failure path; the guide prescribes two-step rollout (first deploy readers that know vN+1, then publish vN+1)** | No store change; the operator sees why a message failed; works with the retry and dead-letter semantics of today | Wrong rollout order consumes outbox and scheduler retries and can dead-letter messages; readers that end a chain at once (delayed retry, dead-letter replay, CDC) are worse hit (Design Choice 8) |
| **B) Defer: reschedule the row without consuming a retry, up to a configured maximum age, then fail** | Safe with any rollout order | A new `DeferAsync` on `IOutboxStore` and `IScheduledMessageStore`: 8 provider stores each, 2 instrumented decorators, 2 fakes, all in one change per interface; a message can wait unnoticed until the age limit |
| **C) Tolerant read into the highest known version** | Nothing waits | Fields of the newer version are dropped silently and the handler acts on partial data |

### Chosen Option: **A — distinct failure and two-step rollout** (recommended, pending the maintainer)

### Rationale

- A wins when deployments are ordered (readers first), which is the usual expand-then-contract rollout. B wins when deployment order cannot be controlled (several teams publishing into one database). C wins only for changes that are additive by construction.
- If B is chosen, this plan gains the pull requests F1 to F5 listed in Phase 2 and the effort roughly doubles.
- The #1221 plan's Design Choice 8 (`RequireRegisteredNames`) is open; the newer-version check runs before any fallback in either answer, because it only applies when the base name is registered.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Keeping an old version alive with its own handler (<code>HandleMultiple</code>)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A version with no upcaster starting from it is a live type: it is delivered as itself to its own handler; a start-up error remains for a broken chain (an upcaster whose target is not registered, or a cycle)** | Per-version handlers need no configuration | A forgotten upcaster is not a start-up error any more; the old type silently keeps its handler |
| **B) An explicit marker on the old type (`[MessageType("x.v1", Retained = true)]`); an unmarked version without a chain stays a start-up error** | Forgetting an upcaster still fails the start | One more attribute property |
| **C) Not supported: every old version must chain to the current one** | One handler per message | The issue's `HandleMultiple` strategy is not delivered |

### Chosen Option: **B — explicit marker** (recommended, pending the maintainer)

### Rationale

- B wins when a gap in a chain should keep failing the start, as the #1221 plan proposes; A wins when the least configuration matters most; C wins if old behavior is never kept. The interaction with the #1221 plan's chain Dilemma (its Design Choice 4) is resolved by that answer first: with direct upcasters instead of chains the marker means the same thing.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Strategy configuration: a global enum or behavior derived from registrations</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No `VersioningStrategy` or `UnknownVersionHandling` enum: an upcaster registered means upcast, a retained version means handle multiple, an unknown or newer version means a failure code** | One source of truth per message type; no setting that contradicts the registrations | Differs from the issue's configuration sketch |
| **B) The issue's global `VersioningStrategy` (`Strict`, `AutoUpcast`, `HandleMultiple`, `Tolerant`) and `UnknownVersionHandling`** | Matches the issue text; one switch | A global switch cannot fit two message types with different needs; `Strict` with registered upcasters is contradictory |

### Chosen Option: **A — derived from registrations** (recommended, pending the maintainer)

### Rationale

- A wins when message types differ in how they evolve. B wins when an organisation wants one policy imposed on every message, including a `Strict` mode that refuses upcasting.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Cached inbox responses written by an older shape</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The envelope stores the response's registry name; on a duplicate, an older version is deserialized into its type and upcast** | A duplicate gets a correct answer in the new shape; no schema change (the name lives inside the `Response` JSON) | Response types need `[MessageType]` and upcasters |
| **B) Store the name and refuse a mismatch with a `Left`** | Never returns a half-filled response | A redelivery after a deployment fails instead of succeeding |
| **C) Leave as today** | No work | A renamed or reshaped response is deserialized leniently: missing members take default values and the caller cannot tell |

### Chosen Option: **A — name and upcast** (recommended, pending the maintainer)

### Rationale

- A wins for commands whose response evolves while the inbox retention (30 days by default) is running. B wins where a wrong answer is worse than a failure and writing upcasters for responses is unwanted. C wins if responses are only additive. An unregistered response type stores no name and behaves as today in A and B.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. A public catalog or registry of versions</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No new public registry type; #1221's internal registry stays the only one** | Smallest public surface | No programmatic list of versions |
| **B) A read-only `IMessageVersionCatalog` (versions and current version per name)** | Useful for diagnostics and tests | A public type with no caller inside Encina |
| **C) The issue's mutable `IMessageUpcasterRegistry.Register<TFrom,TTo>`** | Runtime registration | The registry is no longer immutable after start-up; start-up validation can be bypassed |

### Chosen Option: **A — none** (recommended, pending the maintainer)

### Rationale

- A wins while nothing consumes a catalog. B wins when an operations endpoint or a test needs the list. C wins only for plugins loaded after start-up.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Where the version lives: no <code>MessageVersion</code> column</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The version stays inside the registry name in the existing type columns** | No change on 10 providers | Not queryable without parsing |
| **B) A `MessageVersion` column on outbox, inbox and scheduled tables** | Queryable | Schema change on 10 providers; two fields that must agree |

### Chosen Option: **A — in the name**

### Rationale

- SPEC-002 section 13 describes the store impact of REQ-032 as "registry names and versions in the type columns". The `[MessageVersion(n)]` attribute of the issue is the `.vN` suffix of `[MessageType]`.

**Class:** Settled

**Settled by:** SPEC-002 section 13 (store impact of REQ-032) and AGENTS.md section 3 (every line serves a current purpose; no second attribute or resolver for the same concept)

</details>

<details>
<summary><strong>7. Opt-in</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Everything here acts only when the application configured the #1221 registry** | Nothing changes for others | None |
| **B) On by default** | Less configuration | Violates pay-for-what-you-use |

### Chosen Option: **A — opt-in**

### Rationale

- With no registry there is no version to compare, no retained marker and no response name to store.

**Class:** Settled

**Settled by:** AGENTS.md section 3 (every messaging pattern is optional and disabled by default) and section 1 (pay-for-what-you-use)

</details>

<details>
<summary><strong>8. Readers that end a chain on the first read (delayed retry, dead-letter replay, CDC)</strong></summary>

Today `DelayedRetryProcessor` ends the chain on the first unresolvable type (`FailTerminallyAsync`; the stored name and content go to the dead letter queue only when it is registered). `DeadLetterManager` records a rejected replay as the entry's outcome, so that dead letter cannot be replayed again. `OutboxCdcHandler` returns a `Left`; `CdcProcessor` does not save that event's position, but a later successful event of the same batch saves a later one, so the failed event can be skipped.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) For `newer_version` only: the delayed retry ends the chain under its own reason (`recoverability.newer_message_version`) with a warning; dead-letter replay returns the `Left` without recording an outcome (the claim expires after `ReplayClaimTimeout`, so an upgraded instance can replay); CDC returns the distinct code** | No store change; the dead letter stays recoverable | Without a dead letter queue the delayed retry is still lost; the CDC event can still be skipped |
| **B) As A, but the delayed-retry row is left pending for an upgraded instance** | Nothing is lost without a dead letter queue | `IDelayedRetryStore` has no reschedule member, so the row is read again on every cycle and can fill the batch; needs a maximum age |
| **C) Only the distinct code; keep today's terminal behavior** | Smallest change | An old instance that replays a newer dead letter consumes it |

### Chosen Option: **A — distinct reason, replay not consumed** (recommended, pending the maintainer)

### Rationale

- A wins for hosts with a dead letter queue. B wins for hosts without one. C wins if the rollout order of Design Choice 1 is considered enough protection. The rollout guide states what each reader does under the chosen option.

**Class:** Dilemma

</details>

## Implementation Phases

### Phase 1: Version-aware resolution (PR A)

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Messaging/TypeNames/MessageTypeErrorCodes.cs` (from #1221): add `NewerVersion = "message_type.newer_version"` with `ErrorCategory.Internal` (ADR-062: set where created).
2. `TypeNames/MessageTypeRegistry.cs` (from #1221, internal): index base name to highest registered version; accept retained versions (Design Choice 2) as chain ends.
3. `TypeNames/MessagePayloadReader.cs` (from #1221): a stored `base.vN` whose base is registered with a lower maximum returns `Left(message_type.newer_version)` before any `Type.GetType` fallback; name and error text carry the stored name only, never the payload.
4. `Encina/Abstractions/MessageTypeAttribute.cs`: `bool Retained { get; init; }` (Design Choice 2).
5. Internal `Upcast(object stored, Type target)` on the #1221 upcast chain, used by Phase 3.
6. Tests: unit (newer version, retained version, broken chain still fails start-up, base unknown stays `message_type.unknown`), property (for any set of versions 1..k, reading k+1 is `newer_version`), guard (attribute). PublicAPI of `Encina` and `Encina.Messaging`; manifests.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina pre-1.0, net11.0. Issue #134 builds on the implemented #1221 types (read the #1221 plan and the code).
TASK: Add message_type.newer_version, the Retained marker on MessageTypeAttribute, and the internal upcast-by-type entry.
KEY RULES: Either<EncinaError,T>; EncinaErrors.Create with an ErrorCategory; no payload or message text in errors; the
registry stays immutable after start-up; CRAP <= 10; PublicAPI.Unshipped.txt.
REFERENCE FILES: docs/plans/stable-message-type-names-implementation-plan-1221.md, src/Encina.Messaging/TypeNames/
```

</details>

### Phase 2: Reader outcomes (PR B1 and B2)

<details>
<summary><strong>Tasks</strong></summary>

1. `Outbox/OutboxBatchProcessor.cs` and `Outbox/OutboxOrchestrator.cs` (`OutboxErrorCodes`): map `message_type.newer_version` to `outbox.newer_message_version`; the message keeps the normal retry, exhaustion and dead-letter path (Design Choice 1 A).
2. `Scheduling/SchedulerOrchestrator.cs`: same mapping to `scheduling.newer_message_version`.
3. PR B2: `Recoverability/DelayedRetryProcessor.cs`, `DeadLetter/DeadLetterManager.cs` (`PrepareReplayCore`, `ReplayStoredMessageAsync`) and `Encina.Cdc/Messaging/OutboxCdcHandler.cs`, with the outcomes of Design Choice 8; the delayed retry must not end without saying why. These are all the other readers #1221 routes through `IMessagePayloadReader` (re-check at pick-up).
4. A `Left` from the reader or the store is never reported as success; store only the error code.
5. Unit tests per reader: the stored reason, the recorded counter, and for replay that no outcome is recorded.

**Only if Design Choice 1 is B** (not part of the base estimate): F1 `DeferAsync` as a concrete member of the ADO.NET and Dapper stores, one pull request per database (3 PRs, outbox and scheduled stores, their column lists are unchanged); F2 EF Core and MongoDB; F3 the two interface members with `InstrumentedOutboxStore`, `InstrumentedScheduledMessageStore`, `FakeOutboxStore`, `FakeScheduledMessageStore`; F4 processors and a `MaxDeferralAge` option; F5 integration scenario. No script changes (it updates `NextRetryAtUtc` only).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #134 Phase 2. The outbox, scheduler, delayed-retry, dead-letter and CDC readers already use IMessagePayloadReader (#1221).
TASK: Give the newer-version failure its own error code in each reader and apply the decided answer of Design Choice 8.
KEY RULES: never swallow a Left; record only codes; outbox and scheduler retry semantics unchanged; keep CRAP <= 10.
REFERENCE FILES: src/Encina.Messaging/Outbox/OutboxBatchProcessor.cs, src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs,
src/Encina.Messaging/Recoverability/DelayedRetryProcessor.cs, src/Encina.Messaging/DeadLetter/DeadLetterManager.cs,
src/Encina.Cdc/Messaging/OutboxCdcHandler.cs
```

</details>

### Phase 3: Cached inbox responses (PR C)

<details>
<summary><strong>Tasks</strong></summary>

1. `Inbox/InboxOrchestrator.cs`: `ResponseEnvelope<T>` gains `string? ResponseType`, written from `IMessageTypeNames.GetName(typeof(T))` only when `T` is registered; trailing optional constructor parameters `IMessageTypeNames? typeNames`, `IMessagePayloadReader? reader` if #1221 has not added them.
2. On a cached success with a `ResponseType` other than the current name of `TResponse`: resolve the stored type, deserialize with `IMessageSerializer.Deserialize(json, typeof(ResponseEnvelope<>).MakeGenericType(storedType))`, upcast the value to `TResponse` (Phase 1 entry). Any failure returns `Left(inbox.cached_response_version_unsupported)`; the handler is **not** re-run.
3. A null `ResponseType` (older rows, unregistered types) reads exactly as today. A cached handler `Left` carries no value and is unaffected.
4. Split the new path into private methods so each stays at CRAP 10 or less; unit tests for each branch through the real serializer; guard for the new constructor arguments.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #134 Phase 3. ADR-048: the processed mark and the cached response are written by IInboxStore; no store or
schema change here, the name travels inside the Response JSON.
TASK: Record the response type name and upcast old cached responses.
KEY RULES: a failure is a Left, never a default value and never a re-run; only error codes in logs; no payload in logs.
REFERENCE FILES: src/Encina.Messaging/Inbox/InboxOrchestrator.cs, tests/Encina.UnitTests/Messaging/
```

</details>

### Phase 4: Observability and cross-cutting (PR B1, used by B2 and C)

<details>
<summary><strong>Tasks</strong></summary>

1. Register `MessagingVersioning = (14100, 14149)` in `src/Encina/Diagnostics/EventIdRanges.cs`, with its row in `docs/engineering/eventid-block-registry.md`, the `PublicAPI` line and the `AssemblyRanges` entry of `EncinaEventIdAllocationTests`.
2. `Diagnostics/MessageVersioningLog.cs` (`[LoggerMessage]`): 14100 newer version read (Warning: message id, stored name), 14101 cached response upcast (Debug), 14102 cached response version unsupported (Error: message id, error code).
3. `Diagnostics/MessageVersioningMetrics.cs`: counter `encina.messaging.payload.newer_version` on meter `Encina.Messaging`, tag `message_kind` (closed set outbox, scheduled, inbox, delayed_retry, dead_letter, cdc); tenant tag only when multi-tenancy is on (ADR-054 D4). Cached upcasts use #1221's `upcast` counter.
4. Multi-tenancy: the registry is global; no tenant data is read or written. Test: the row's `TenantId` is unchanged.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: issue #134 Phase 4. Check 14100-14149 is still free (EventIdRanges.cs, registry, docs/plans, open PR diffs).
TASK: Register the range, add the log class and counter, call them from the Phase 2 and 3 paths.
KEY RULES: ids packed; bounded tags; never EncinaError.Message; ADR-054 naming (no _total).
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs, src/Encina.Messaging/Diagnostics/SchedulingProcessorMetrics.cs
```

</details>

### Phase 5: Testing (PR D1 and D2)

<details>
<summary><strong>Tasks</strong></summary>

1. PR D1, integration (shared `[Collection]` fixtures, `ClearAllDataAsync` in `InitializeAsync`): scenario `MessageVersioningScenario` on all 10 providers with its own `MessageVersioningHarnesses` (`InboxPipelineHarnesses` gives inbox access only): a duplicate whose cached response was written as v1 returns v2; an outbox row and a due scheduled row named `x.v3`, read by a registry knowing v2, record `outbox.newer_message_version` and `scheduling.newer_message_version`.
2. PR D2, contract: the reader returns the same codes to every reading path.
3. PR D2, property: any chain of upcasters yields the current type for every cached version.
4. PR D2, load and benchmark: `.md` justifications (one dictionary lookup per read).

Unit and guard targets enter the manifest with the pull request that changes the file; integration targets that need this scenario enter with PR D1.

Per-file targets for `src/` files this plan changes (existing targets never go down):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|-----:|------:|---------:|---------:|------------:|---------------|
| `TypeNames/MessageTypeRegistry.cs` | 95 | 100 | 0 | 90 | 0 | Keeps the #1221 plan's targets; version index and chain rules are added to the same suites |
| `TypeNames/MessageTypeErrorCodes.cs`, `DeadLetter/DeadLetterErrorCodes.cs` | 0 | 0 | 0 | 0 | 0 | Constants only, no executable code |
| `TypeNames/MessagePayloadReader.cs` | 95 | 100 | 100 | 90 | 90 | Keeps the #1221 targets; the newer-version branch is added to the same suites |
| `Abstractions/MessageTypeAttribute.cs` | 100 | 100 | 0 | 0 | 0 | One constructor and one property |
| `Inbox/InboxOrchestrator.cs` | 100 | 34 | 0 | 0 | 75 | Unit and integration stay at today's target; guard raised from 30 to the measured baseline plus the new constructor arguments |
| `Outbox/OutboxBatchProcessor.cs` | 99 | 15 | 0 | 0 | 80 | Existing targets; the mapping branch is unit-tested |
| `Outbox/OutboxOrchestrator.cs` | 95 | 85 | 0 | 0 | 85 | Existing targets; only an error code constant is added |
| `Scheduling/SchedulerOrchestrator.cs` | 90 | 30 | 0 | 0 | 60 | Existing unit and guard stay; integration is new, from the scheduled row of the scenario (confirm against the measured baseline) |
| `Recoverability/DelayedRetryProcessor.cs` | 95 | 5 | 0 | 0 | 0 | Existing targets; the new reason is a unit case |
| `DeadLetter/DeadLetterManager.cs` | 97 | 10 | 0 | 0 | 40 | Existing targets; the not-consumed replay is a unit case |
| `Encina.Cdc/Messaging/OutboxCdcHandler.cs` | 65 | 15 | 0 | 0 | 70 | Existing targets |
| `Recoverability/RecoverabilityPipelineBehavior.cs` | 98 | 5 | 65 | 0 | 0 | Existing targets: `RecoverabilityErrorCodes` lives in this file, beside the behavior's executable code; only a constant is added |
| `Diagnostics/MessageVersioningLog.cs`, `MessageVersioningMetrics.cs` | 90 | 0 | 0 | 0 | 0 | Internal, observed with a fake logger and a `MeterListener` |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: issue #134 Phase 5. Tests execute real package code; Shouldly via Encina.Testing.Shouldly.
TASK: Write the scenario on 10 providers, contract and property tests and the justification files.
KEY RULES: shared [Collection("<Family>-<Database>")] fixtures only; no Thread.Sleep; targets never go down.
REFERENCE FILES: tests/Encina.IntegrationTests/Messaging/InboxPipelineScenario.cs, tests/Encina.IntegrationTests/Messaging/InboxPipelineHarnesses.cs
```

</details>

### Phase 6: Documentation (PR E)

<details>
<summary><strong>Tasks</strong></summary>

1. XML docs; `changelog.d/134-message-versioning.added.md` (via `mechanical-fixer`).
2. Extend the #1221 guide `docs/messaging/message-types.md`: two-step rollout, retained versions, cached response upcasting, and that inbound consumers call `IMessagePayloadReader` themselves (via `docs-writer`).
3. ADR for the decided Dilemmas (number assigned when the ADR pull request opens); `ROADMAP.md`, package README and `docs/INVENTORY.md`.
4. Build with 0 warnings; every flag at its target; CRAP table.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: issue #134 Phase 6; follow the encina-docs skill.
TASK: Finish XML docs, changelog fragment, guide, ADR, INVENTORY and PublicAPI files.
KEY RULES: English only; never claim zero-downtime without the rollout order; coverage figures are cited, not typed.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, changelog.d/README.md
```

</details>

## Research

### Relevant Standards & Specifications

| Standard | Requirement | How this feature meets it |
|----------|-------------|---------------------------|
| SPEC-002 REQ-032, AC-032, P-19 | Stable names, versioning and upcasting | Delivered by #1221; this plan adds the remainder of #134 |
| SPEC-000 DEC-009; SPEC-002 table of issues | #134 in 1.0 | This plan |
| ADR-021 | Registered EventId ranges | 14100-14149 |
| ADR-048 | Inbox record and cached response | Name stored inside `Response`; no new write |
| ADR-062 | Error category where created | `message_type.newer_version`, `inbox.cached_response_version_unsupported` |
| Expand-then-contract deployment | Readers before writers | The rollout guide (Design Choice 1 A) |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| #1221 registry, reader, upcast chain | `src/Encina.Messaging/TypeNames/` (planned) | Extended |
| `InboxOrchestrator.SerializeResponse` / `DeserializeResponse` | `src/Encina.Messaging/Inbox/InboxOrchestrator.cs` | Response name and upcast |
| `OutboxBatchProcessor.ProcessMessageAsync` | `src/Encina.Messaging/Outbox/` | Failure mapping |
| `DelayedRetryProcessor`, `DeadLetterManager`, `OutboxCdcHandler` | `src/Encina.Messaging/Recoverability/`, `DeadLetter/`, `src/Encina.Cdc/Messaging/` | Design Choice 8 |
| `SchedulerOrchestrator.DispatchMessageAsync` | `src/Encina.Messaging/Scheduling/` | Failure mapping |
| `EventUpcasterRegistry` | `src/Encina.Marten/Versioning/` | Reference only; Marten events are not touched |
| Inbox integration harnesses | `tests/Encina.IntegrationTests/Messaging/` | Provider matrix |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | `MessagingVersioning` = **14100-14149** (14100-14102 used) | 14000-14049 is claimed by the #124 plan and 14050-14099 by the #126 plan; no claim of 14100 or above found in `EventIdRanges.cs`, the block registry, `docs/plans` or the open PR diffs on 2026-12-08 |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production source | 16 | registry, reader, 3 error code files, attribute, upcast chain, inbox, outbox orchestrator, 4 readers plus CDC handler, log, metrics |
| Registry and metadata | 10 | `EventIdRanges.cs`, registry page, 2 PublicAPI, 3 manifests, allocation map, changelog, INVENTORY |
| Tests | 23 | unit, guard, contract, property, scenario, harness, 10 provider files, 2 justification files |
| Documentation | 3 | guide, ADR, README |
| **Total** | **~52** | Seven pull requests |

### Pull request split

Each builds alone, at most 15 files and 1,500 lines.

| PR | Content | Files |
|----|---------|------:|
| A | Phase 1: attribute, codes, registry, reader, upcast entry, tests, PublicAPI, manifests | 14 |
| B1 | Phases 2 and 4: `OutboxBatchProcessor`, `OutboxOrchestrator`, `SchedulerOrchestrator`, EventId range, log, counter, registry page, 2 PublicAPI, 2 manifests, allocation map, 3 unit test files | 15 |
| B2 | Phase 2: delayed retry, dead-letter and CDC readers, 2 error code files, PublicAPI, 2 manifests, 3 unit test files | 11 |
| C | Phase 3: inbox envelope and upcast, log call, tests, manifest | 8 |
| D1 | Scenario, harness, 10 provider test files, manifest | 13 |
| D2 | Contract, property, 2 justification files, manifest | 5 |
| E | Phase 6: documentation, ADR, changelog | 6 |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
Encina is pre-1.0, net11.0, C# 14, nullable enabled, no compatibility layers. Issue #134 builds on #1221 (stable
persisted type names, upcasting), which must be merged first; do not duplicate it.

IMPLEMENTATION OVERVIEW:
1. message_type.newer_version, Retained versions, upcast-by-type entry.
2. Distinct failure codes in the outbox, scheduler, delayed-retry, dead-letter and CDC readers (Design Choice 8).
3. Inbox cached response records its type name and is upcast; failure is a Left, never a re-run.
4. EventIds 14100-14102 in MessagingVersioning (14100, 14149), counter encina.messaging.payload.newer_version.
5. Scenario on 10 database providers, contract, property, unit and guard tests; docs and ADR.

KEY PATTERNS:
- Ask the maintainer the open Dilemmas (1 to 5 and 8) before coding; the phases follow the recommended options.
- ROP; never swallow a Left; only error codes and ids in logs and tags; opt-in; no schema change; CRAP <= 10.

REFERENCE FILES:
docs/plans/stable-message-type-names-implementation-plan-1221.md, src/Encina.Messaging/Inbox/InboxOrchestrator.cs,
src/Encina.Messaging/Outbox/OutboxBatchProcessor.cs, src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs,
src/Encina/Diagnostics/EventIdRanges.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | The registry is built once at start-up; nothing to cache |
| 2 | OpenTelemetry | ✅ | Counter for newer-version reads; upcasts counted by #1221 (Phase 4) |
| 3 | Structured Logging | ✅ | EventIds 14100-14102 (Phase 4) |
| 4 | Health Checks | ❌ | No new dependency; outbox health already reports backlog and exhaustion |
| 5 | Validation | ❌ | Scheduled commands go through `IEncina.Send`, so the validation behavior already sees the upcast object; registration rules fail at start-up |
| 6 | Resilience | ❌ | In-process transformation; retries are the processors' existing ones |
| 7 | Distributed Locks | ❌ | Immutable registry, no shared mutable state |
| 8 | Transactions | ❌ | No new write; the cached response is written by the existing inbox calls (ADR-048) |
| 9 | Idempotency | ✅ | A duplicate gets its cached response in the current shape without re-running the handler (Phase 3) |
| 10 | Multi-Tenancy | ✅ | Registry tenant-free; tenant column untouched, with a test (Phase 4) |
| 11 | Module Isolation | ❌ | Message names are global by design (one stored name must resolve in any module that reads the shared tables), so there is no per-module registry |
| 12 | Audit Trail | ❌ | Schema evolution is not an audited operation |

---

## Prerequisites & Dependencies

| Issue | Relation | Notes |
|-------|----------|-------|
| [#1221](https://github.com/dlrivada/Encina/issues/1221) | Blocks every phase | Its open Dilemmas (chain form, fallback, `RequireRegisteredNames`) are answered first |
| [#3441](https://github.com/dlrivada/Encina/issues/3441) | Shares `InboxOrchestrator` | Changes what a handler `Left` caches; the later pull request rebases |
| [#3440](https://github.com/dlrivada/Encina/issues/3440), [#124](https://github.com/dlrivada/Encina/issues/124) | Share `InboxOrchestrator` | Same rebase rule |
| [#1251](https://github.com/dlrivada/Encina/issues/1251) | Shares the processors | Row claiming |
| [#309](https://github.com/dlrivada/Encina/issues/309) | Related | External schema registry, not covered here |

---

## Next Steps

1. At pick-up, confirm #1221 is merged and re-read its shipped types; ask the maintainer Dilemmas 1 to 5 and 8, record the answers in `## Maintainer Decisions`, run `check-plan.ps1` without `-Draft`.
2. Re-check that 14100-14149 are free before PR B1.
3. Measure per-flag coverage and CRAP for each touched file before each pull request.
