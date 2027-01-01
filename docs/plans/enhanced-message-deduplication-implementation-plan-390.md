# Implementation Plan: Enhanced Message Deduplication, the residue after the #124 plan

> **Issue**: [#390](https://github.com/dlrivada/Encina/issues/390) (`[FEATURE] Enhanced Message Deduplication`)
> **Type**: Feature
> **Complexity**: Low (one outcome setting; two pull requests)
> **Estimated Scope**: ~100 lines of production code, ~450 lines of tests
> **Owning plan**: `docs/plans/deduplication-strategies-implementation-plan-124.md` (#124, open)
>
> **Amended 2026-12-16** ([#5148](https://github.com/dlrivada/Encina/issues/5148)): the combined prompt states the D5 replay of a cached `Left` under `Reject`.

---

## Summary

Most of #390 is already planned by #124 or exists today. The one requirement nobody owns is a configurable outcome for a duplicate (`DeduplicationStrategy`). **The phases below apply only if Dilemma D1 is answered with option B or C.** With option A, #390 is closed as a duplicate of #124 and nothing is built. Checked on `main` at `cd2fb315f` (2026-12-14): `src/Encina.Messaging/Inbox/` has no `[Deduplicate]`, content hasher or duplicate outcome.

### Requirement ownership (evidence)

| Requirement or acceptance criterion of #390 | Owner and evidence | Residue |
|---------------------------------------------|--------------------|---------|
| `IDeduplicationKeyGenerator<T>` | #124 Phase 1 task 6: `IDeduplicationKeyResolver<TRequest>`, registered through DI (its choice 4) | None; a different name |
| Built-in key generators: ID, hash, custom | #124 Phase 1: `DeduplicationKeySource` (`ContextKey`, `ContentHash`, `Custom`), `Sha256ContentHasher` | None |
| `SlidingWindowDeduplicationOptions.Window` | #124 `[Deduplicate(WindowSeconds)]`, default `InboxOptions.MessageRetentionPeriod` | None for a time-bounded window |
| "Sliding" renewal on each duplicate | #124 choice 9 recommends a fixed window; its option B is the sliding one | Delivered only if #124 choice 9 is B |
| `SlidingWindowDeduplicationOptions.Strategy` and `DeduplicationStrategy` | **Nobody**: #124 has no outcome setting | **This plan** (D1, D2) |
| `CleanupInterval`, automatic cleanup of expired entries | Exists: `InboxOptions.PurgeInterval`, `EnableAutomaticPurge`, `MessagePurgeService`; #124 Phase 2 makes removal re-check expiry | None |
| `IEnhancedInboxStore` (`ExistsByKeyAsync`, `GetCachedResultAsync`, `StoreCachedResultAsync`, `CleanupExpiredAsync`) | Exists: `IInboxStore` plus `InboxOrchestrator` store the response; #124 Phase 2 adds `ReclaimExpiredAsync`. #124 choice 4 rejects check-then-mark as not atomic | A second interface is not built; recorded here so AC4 is not silently dropped |
| `EnhancedDeduplicationPipelineBehavior` | Exists: `InboxPipelineBehavior`, extended by #124 Phase 3 | A second behaviour is not built (AC5) |
| `[Deduplicate]` with `KeyGeneratorType`, `Window`, `Strategy` | #124 Phase 1 task 2: `Source`, `WindowSeconds`, `AcrossUsers`; the generator is resolved from DI, not named on the attribute | `Strategy` only (this plan) |
| Cached results for duplicates | Exists: `InboxOrchestrator.HandleExistingMessageAsync` returns the cached response | None |
| Cache-backed store (`Encina.Caching.*` box) | #124 choice 2 recommends database only | Decided in #124 |
| 10 database providers | #124 Phase 2 and Phase 3 D2 | The D2 scenario of this plan |
| Contract tests for new public interfaces | #124 Phase 1 (`IContentHasher`) | None; this plan adds no interface |
| Property tests (hash and window) | #124 Phase 1 and Phase 3 | None |
| Load and benchmark tests | #124 Phase 6 | None |
| Health check, resilience, distributed locks, audit of rejected duplicates | Deferred by the issue; concurrency is #2401 | Unchanged |
| Caching of deduplication results, module id | #695, #761 | Unchanged |
| Documentation, changelog, coverage, zero warnings | #124 Phase 6; this plan for its own files | This plan |

---

## Design Choices

D1 and D2 are the Dilemmas of the issue and keep its numbers. D3 to D5 apply to the residue.

<details>
<summary><strong>D1. Close as covered by #124, or deliver the residue</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Close #390 as a duplicate of #124** | Nothing new to build or test | A duplicate is always answered with the cached response; `DeduplicationStrategy` is dropped by the maintainer's decision |
| **B) Close as duplicate and add the outcome to the #124 pull requests** | The outcome lands on `[Deduplicate]` in the same change | #124 grows past its planned pull request sizes |
| **C) Narrow #390 to the outcome and do it after #124** | #124 keeps its size; a small, separate change | A second pass over the orchestrator and the 10-provider scenario |

### Chosen Option: **C — narrow to the outcome, after #124** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when replaying the cached response is the only duplicate outcome wanted. B wins when the outcome belongs on `[Deduplicate]` in the same change. C wins when #124 should stay at its planned size; the webhook plan of #734 uses the rejection only under its D8 option C, which it does not recommend.

</details>

<details>
<summary><strong>D2. What a duplicate returns</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Replay the cached response only (today)** | Callers cannot tell a retry from the first call | A producer defect stays invisible |
| **B) A per-type choice: replay, or an error `Left`** | A producer that must not send twice sees it | One more setting |
| **C) B plus a "log a warning" variant** | Per-type visibility in logs | Metrics already count duplicates; a third value for a logging preference |

### Chosen Option: **B — replay or reject** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when retries must be invisible. B wins when a duplicate signals a defect. C wins when operations needs per-type warnings that the counter of #124 does not give. "Silently ignore" of the sketch is not an option: a duplicate never returns a `default` success value (AGENTS.md §3, real outcomes), so it means replay.

</details>

<details>
<summary><strong>D3. Where the outcome is declared</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A property of `[Deduplicate]` (`DuplicateOutcome`)** | Per type, next to the key source and window | Requires the attribute to change the default |
| **B) A global `InboxOptions` default with a per-type override** | One switch for a whole application | Changes existing idempotent requests from configuration; two places to read |

### Chosen Option: **A — on the attribute** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when the outcome is a property of the message contract. B wins when an operator wants every duplicate rejected in one environment.

</details>

<details>
<summary><strong>D4. Error of a rejected duplicate</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Left(inbox.duplicate_rejected)` with `ErrorCategory.AlreadyExists`** | ADR-062 maps it to 409; a host tells it apart from the in-progress `Conflict` without reading the code | None found |
| **B) The same code with `ErrorCategory.Conflict`** | One category for every duplicate | A host cannot tell a finished duplicate from one in progress by category |

### Chosen Option: **A — `AlreadyExists`**

### Rationale

**Class:** Settled. **Settled by:** ADR-062 R2 ("Duplicates and "exists" are `AlreadyExists`").

This settles only the category, and only applies if the pending D2 is answered B or C; under D2 A there is no rejection error.

</details>

<details>
<summary><strong>D5. Under <code>Reject</code>, what a duplicate of a failed business outcome returns</strong></summary>

The Inbox caches a handler `Left` as the processed result (ADR-001). A duplicate of such a delivery gets that `Left` back today.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Reject every processed duplicate, whatever was cached** | One rule; the cached response is not deserialized | The caller loses the original business error and sees only `inbox.duplicate_rejected` |
| **B) Reject only duplicates of a successful result; a cached `Left` is replayed** | The caller keeps the business error of the first delivery | The cached response must be read to know which case it is; a duplicate of a failed delivery is not visible as a rejection |

### Chosen Option: **B — reject successful duplicates, replay a cached `Left`** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when the producer must learn that it sent twice, whatever happened first. B wins when the caller acts on the business error (a retried order that was refused should still say why). Phase 1 describes B; under A the cached response is not read.

</details>

---

## Implementation Phases

Each phase is one pull request that compiles and passes alone, at most 15 files and 1,500 changed lines. Both need #124 pull requests A, C, D1 and E merged: E (its Phase 5) creates `DeduplicationLog.cs`, the `MessagingDeduplication` range and the duplicate counter that PR 1 extends. PR 2 also needs #124 D2, which creates the scenario it extends. PR 1 says `Refs #390`; PR 2 says `Fixes #390` after the criteria rewrite of Next Steps.

| PR | Content | Files | Est. lines |
|----|---------|-------|-----------|
| 1 | `DuplicateOutcome`, orchestrator branch, telemetry, tests | 14 | ~400 |
| 2 | 10-provider integration scenario | 11 | ~250 |

### Phase 1: Outcome setting and orchestrator branch (PR 1)

<details>
<summary><strong>Tasks</strong></summary>

Files (14):

1. `src/Encina.Messaging/Inbox/DuplicateOutcome.cs`: enum `ReplayCachedResponse` (default), `Reject`
2. `src/Encina.Messaging/Inbox/DeduplicateAttribute.cs`: `DuplicateOutcome DuplicateOutcome { get; set; }`; an undefined value throws `ArgumentOutOfRangeException`
3. `src/Encina.Messaging/Inbox/DeduplicationPolicy.cs`: carry the outcome
4. `src/Encina.Messaging/Inbox/InboxPipelineBehavior.cs`: pass it in `InboxMetadata`
5. `src/Encina.Messaging/Inbox/InboxOrchestrator.cs`: `InboxMetadata` gains `DuplicateOutcome`; on a processed record, `Reject` reads the cached response and returns `Left(inbox.duplicate_rejected)` when it is a success and the cached `Left` when it is a failure (D5 B; a response that cannot be deserialized keeps today's `Left`); `InboxErrorCodes.DuplicateRejected`. An in-progress record, a reclaimed expired record and a failed store call are unchanged
6. `src/Encina.Messaging/Diagnostics/DeduplicationLog.cs`: 14004 duplicate rejected (message id omitted when derived from content)
7. `src/Encina.Messaging/PublicAPI.Unshipped.txt`
8. `.github/coverage-manifest/Encina.Messaging.json`
9. `tests/Encina.UnitTests/Messaging/Inbox/InboxDuplicateOutcomeTests.cs` (both outcomes, direct `ProcessAsync` callers keep the replay default, a cached handler `Left` is replayed under `Reject` as D5 answers)
10. `tests/Encina.GuardTests/Messaging/Inbox/DeduplicateAttributeOutcomeGuardTests.cs`
11. `docs/features/deduplication.md` (created by #124 Phase 6; if #124 has not reached it, this PR waits)
12. `src/Encina.Messaging/README.md`
13. `docs/INVENTORY.md`
14. `changelog.d/390-duplicate-outcome.added.md`

The duplicate counter of #124 gains the `outcome` value `rejected`; it is a tag value in `InboxOrchestrator`, so no new file.

| File | unit | guard | contract | integration | Justification |
|------|:----:|:-----:|:--------:|:-----------:|---------------|
| `DuplicateOutcome.cs` | 0 | 0 | 0 | 0 | Enum, no executable code |
| `DeduplicateAttribute.cs` | 100 | 80 | 0 | 0 | #124 target kept; guard reaches the validation |
| `DeduplicationPolicy.cs` | 95 | 0 | 0 | 70 | #124 targets kept; internal |
| `InboxPipelineBehavior.cs` | 95 | 5 | 5 | 85 | Manifest targets kept |
| `InboxOrchestrator.cs` | 100 | 30 | 0 | 75 | Manifest targets kept |
| `DeduplicationLog.cs` | 0 | 0 | 0 | 0 | Source-generated |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```
CONTEXT: Encina issue #390, plan docs/plans/enhanced-message-deduplication-implementation-plan-390.md. Build only if Dilemma D1
is answered B or C. #124 pull requests A, C, D1 and E are merged.
TASK: Add DuplicateOutcome to [Deduplicate] and the Reject branch in InboxOrchestrator with unit and guard tests.
KEY RULES: the default replays as today; a Reject of a successful result returns Left(inbox.duplicate_rejected) with
ErrorCategory.AlreadyExists; a cached Left is replayed (Design Choice D5, as the maintainer answers it); a store Left still fails; no payload, key derived from content or EncinaError.Message in logs; EventId 14004 inside
MessagingDeduplication (re-check it is free); CRAP <= 10 (extract a method if HandleExistingMessageAsync grows).
REFERENCE FILES: src/Encina.Messaging/Inbox/InboxOrchestrator.cs, docs/plans/deduplication-strategies-implementation-plan-124.md.
```

</details>

---

### Phase 2: 10-provider scenario (PR 2)

<details>
<summary><strong>Tasks</strong></summary>

Files (11): `tests/Encina.IntegrationTests/Messaging/InboxPipelineScenario.cs` (a `Reject` type: first delivery succeeds and the handler runs once; a second delivery returns the rejection and the handler does not run) and the 10 provider inbox test classes that #124 Phase 3 D2 extends (ADO.NET, Dapper and EF Core on SQL Server, PostgreSQL and MySQL, and MongoDB), in their shared `[Collection]` fixtures.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```
CONTEXT: Encina issue #390, PR 2. PR 1 and #124 pull request D2 are merged; D2 added the window scenario to InboxPipelineScenario.
TASK: Add the Reject scenario and call it from the 10 provider inbox test classes.
KEY RULES: shared [Collection] fixtures, ClearAllDataAsync, assert the handler ran exactly once, no Thread.Sleep.
REFERENCE FILES: tests/Encina.IntegrationTests/Messaging/InboxPipelineScenario.cs, docs/testing/integration-tests.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Reference | Relevance |
|--------|-----------|-----------|
| Idempotent Consumer | microservices.io pattern | Skip repeats; the outcome is what the caller sees |
| AGENTS.md §3 | ROP, errors never swallowed | A rejection is a `Left`, never a `default` success |
| ADR-062 | Error categories | `AlreadyExists` for a rejected duplicate |
| ADR-048 | Inbox writes and the business transaction | Unchanged |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `InboxOrchestrator`, `InboxMetadata`, `InboxErrorCodes` | `src/Encina.Messaging/Inbox/InboxOrchestrator.cs` | The branch for a processed record |
| `InboxPipelineBehavior`, `IIdempotentRequest` | `src/Encina.Messaging/Inbox/InboxPipelineBehavior.cs` | Passes the outcome |
| `InboxOptions.PurgeInterval`, `MessagePurgeService` | `src/Encina.Messaging/Inbox/InboxOptions.cs`, `Purge/` | Existing cleanup |
| `[Deduplicate]`, `DeduplicationPolicy`, `DeduplicationLog` | planned by #124 | Extended |
| `InboxPipelineScenario` | `tests/Encina.IntegrationTests/Messaging/InboxPipelineScenario.cs` | 10-provider proof |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | `MessagingDeduplication` 14000-14049 (registered by #124) | This plan uses 14004; no claim of 14004 in `docs/plans` on 2026-12-14 (#124 uses 14000-14003) |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production | 6 | One new enum, five modified |
| Tests | 13 | Unit, guard, scenario and 10 provider classes |
| Metadata and docs | 6 | PublicAPI, manifest, changelog, README, feature page, inventory |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```
PROJECT CONTEXT:
Encina (.NET 10, pre-1.0, ROP). Issue #390 residue after #124: a duplicate outcome. Build only if D1 is B or C.

IMPLEMENTATION OVERVIEW:
PR 1: DuplicateOutcome on [Deduplicate], Reject branch in InboxOrchestrator, log 14004, tests. PR 2: 10-provider scenario.

KEY PATTERNS:
Default replays; Reject of a successful result is Left(inbox.duplicate_rejected, AlreadyExists); under Reject a cached Left is
replayed (Design Choice D5, as the maintainer answers it); no new store member or behaviour; shared collections.

REFERENCE FILES:
docs/plans/enhanced-message-deduplication-implementation-plan-390.md,
docs/plans/deduplication-strategies-implementation-plan-124.md, src/Encina.Messaging/Inbox/.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ⏭️ | Caching of deduplication results is #695 |
| 2 | OpenTelemetry | ✅ | `outcome=rejected` on the counter of #124 |
| 3 | Structured Logging | ✅ | EventId 14004 |
| 4 | Health Checks | ❌ | No new dependency; `InboxHealthCheck` covers the store |
| 5 | Validation | ✅ | Attribute value validated |
| 6 | Resilience | ❌ | No new external call |
| 7 | Distributed Locks | ⏭️ | Concurrent first delivery is #2401 |
| 8 | Transactions | ✅ | As the issue marks it: the duplicate check stays under the ADR-048 contract of the Inbox; a rejection adds no write |
| 9 | Idempotency | ✅ | This is the feature |
| 10 | Multi-Tenancy | ✅ | Keys are tenant-scoped by #124 (and #760 for the column) |
| 11 | Module Isolation | ⏭️ | #761 |
| 12 | Audit Trail | ❌ | A rejection changes no business state; telemetry records it |

---

## Prerequisites & Dependencies

- #124 pull requests A, C, D1 and E (PR 1); D2 (PR 2); F for the feature page PR 1 edits.
- #2401 for concurrent first deliveries; #3440 for the in-progress outcome (the rejection applies only to processed records).

## Next Steps

1. The maintainer answers D1; with A, close #390 as a duplicate of #124 and add nothing.
2. With B or C, answer D2, D3 and D5, implement after #124, and note on the #124 issue that `[Deduplicate]` gains the property.
3. With B or C, before any pull request says `Fixes #390`, the maintainer rewrites on #390 the acceptance criteria that name types this plan never builds: `IDeduplicationKeyGenerator<T>` (becomes `IDeduplicationKeyResolver<TRequest>`), `IEnhancedInboxStore` (becomes `IInboxStore`) and `EnhancedDeduplicationPipelineBehavior` (becomes `InboxPipelineBehavior`).
