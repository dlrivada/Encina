# Implementation Plan: Inbound Webhook Idempotency, the residue after the #731 plan

> **Issue**: [#734](https://github.com/dlrivada/Encina/issues/734) (`[FEATURE] Add idempotency for inbound webhook processing`)
> **Type**: Feature
> **Complexity**: Low to Medium (a replay-guard change and tests on 10 database providers, two pull requests)
> **Estimated Scope**: ~80 lines of production code, ~750 lines of tests
> **Owning plan**: `docs/plans/webhook-payload-validation-implementation-plan-731.md` (#731, open), phase 5 (pull request 6) and phase 6 (pull request 7)
>
> **Amended 2026-12-16** ([#5148](https://github.com/dlrivada/Encina/issues/5148)): Phase 1 states the `INonceStore` exception path, a failed recording after dispatch and the encoding of the event key.

---

## Summary

The maintainer decided on 2026-12-08 that #734 stays open, scoped to phase 5 of the #731 plan, and that its comment scope includes tests on all 10 database providers. The #731 plan places those tests in phase 6. This plan lists who owns each requirement, plans only what is left, and asks one new pair of Dilemmas (D7, D8). Nothing named `Webhook` ingestion exists in `src/` on `main` at `cd2fb315f` (only `Encina.Testing.WireMock/WebhookTestingExtensions.cs`).

### Requirement ownership (evidence)

| Requirement or acceptance criterion of #734 | Owner and evidence | Residue |
|---------------------------------------------|--------------------|---------|
| Inbox key of source, tenant and verified event id | #731 phase 4 item 1 (idempotency key) and phase 5 item 3 (`Ingestion/WebhookInboxKey.cs`); choice 14 (Settled) | none |
| Already processed delivery acknowledged, not re-processed (200 unless D2) | #731 phase 5 items 1 and 2; choice 10; the Inbox replays the cached response | a configured 409 for a re-signed retry depends on D8 |
| AC-036: "a replayed nonce or an event id already seen is refused through `INonceStore`" | Replayed nonce: #731 replay guard (phase 2b, choices 9 and 14). Seen event id: the #731 text does not say the event key is recorded there | **the event-id half** (D8; Phase 1) |
| In-progress duplicate answered 200 or 409, processed once | #731 phase 5 item 1 with the typed outcome of #3440 and the claim of #2401 | none |
| Two tenants with one event id are both processed | #731 phase 5 item 7 (property test), phase 6 scenario item 1 | none |
| New delivery processed and recorded | #731 phase 4 (dispatch of an `IIdempotentRequest` through the Inbox) | none |
| All 10 database providers, integration tests | #731 phase 6 (pull request 7), which also tests signatures and scenario S5 | **placement**: not in phase 5 (D7) |
| Unit tests for duplicate detection; guard and property tests | #731 phase 5 items 6, 7, 10, 13, 14 | none |
| Contract tests for new public API | #731 phase 5 item 8 covers payload validation, not the duplicate answers or the inbox key | contract test of the key in Phase 2 |
| Load and benchmark justification files | #731 phase 6 items 14 and 15 | none |
| Metrics, spans, health check, rejection audit | #731 phases 3, 2b and 5 | none |
| XML docs, README, configuration guide, changelog | #731 phases 5 and 7 | none |
| AC-036 "#731 and #734 closed" | the phase that carries `Fixes #734` | D7 |
| Coverage targets and zero warnings | each phase's manifest | Phase 2 integration targets |

---

## Design Choices

D1 to D6 are the choices of the issue body and keep its numbers; D1 to D5 are answered in the #731 plan, once. D7 and D8 are new.

<details>
<summary><strong>D1. Home of the ingestion core</strong> (#731 plan choice 1, #3388 D1)</summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) New `Encina.Webhooks` package** | One owner; opt-in | A package the v0.14.0 gate must create |
| **B) Inside `Encina.AspNetCore`** | No new package | Every ASP.NET Core user gets the AntiTampering reference |
| **C) Host-neutral core plus an ASP.NET Core adapter** | Serverless receivers can reuse it | Two packages for hosts nobody asked for |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when webhooks are optional; B when the gate must not add a package; C when serverless receivers are a 1.0 need. Under B the paths below move to `src/Encina.AspNetCore/Webhooks/`.

</details>

<details>
<summary><strong>D2. Answer to a duplicate of an already processed event</strong> (#731 plan choice 10)</summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) 200 with no dispatch** | The vendor stops retrying | A replay is not visible to its sender |
| **B) 409** | The replay is visibly refused | Vendors may keep retrying or disable the endpoint |
| **C) Per source, default 200** | Covers both | One more option |

### Chosen Option: **C** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins with vendors that treat non-2xx as failure; B when the sender must see it; C when both exist.

</details>

<details>
<summary><strong>D3. Default answer to an in-progress duplicate</strong> (also #3440; SPEC-002 AC-036)</summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Default 409** | A clear in-flight signal; the vendor retries | Some vendors disable endpoints on non-2xx |
| **B) Default 200** | Safe for those vendors | A crashed first delivery is not retried |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins with vendors that retry on 4xx; B with vendors that disable an endpoint on non-2xx.

</details>

<details>
<summary><strong>D4. When the nonce is recorded</strong> (#731 plan choice 9)</summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Check after verification, record after success** | A failed delivery can be retried byte for byte | Concurrent replays both pass; the Inbox claim stops the second |
| **B) Record right after verification** | One atomic refusal | A failed delivery retried with identical bytes is lost |
| **C) Record and remove on failure** | Both properties | `INonceStore` needs a new member |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins for schemes with identical retries; B for timestamped schemes; C if a new member is acceptable.

</details>

<details>
<summary><strong>D5. How long replay entries live</strong> (#731 plan choice 15)</summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Per source, default the Inbox retention** | One horizon | A larger nonce store than needed |
| **B) Twice the tolerance, or 30 days for schemes without a timestamp** | Small store for high volume | Two defaults |
| **C) About a year for schemes without a timestamp** | Refuses very late replays | Large store |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins for one understandable horizon; B for high-volume sources; C where very late replays matter.

</details>

<details>
<summary><strong>D6. Tracking of this issue</strong> (decided)</summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Close as merged into #731** | One issue | AC-036 ("#731 and #734 closed") true only by reading |
| **B) Keep open, scoped to phase 5** | AC-036 stays literally true | Two issues to track |

### Chosen Option: **B — keep open, scoped to phase 5**

### Rationale

**Class:** Settled. **Settled by:** the maintainer decision on #734 of 2026-12-08 (issue comment, Dilemma D6).

</details>

<details>
<summary><strong>D7. Close as covered by the #731 phases, or deliver the residue under #734</strong></summary>

The decision of 2026-12-08 says both that #734 closes with the phase-5 pull request and that its scope includes tests on the 10 database providers, which the #731 plan puts in phase 6. Phase 5 has 14 files; adding the 10 provider classes there breaks the 15-file limit.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Close as covered: `Fixes #734` moves to the phase-6 pull request** | No new work; the scenario of phase 6 already covers duplicates | Contradicts "closes with the phase-5 pull request" |
| **B) A second phase-5 pull request with the 10-provider duplicate scenario; it carries `Fixes #734`, phase 5 keeps `Refs #734`** | Honors both statements of the decision; #734 closes with its own proof | One more pull request; phase 6 reuses the scenario base instead of writing the duplicate cases |
| **C) Close #734 with phase 5 and let phase 6 test later** | Fastest | The issue closes with its 10-provider criterion unmet |

### Chosen Option: **B — deliver the residue** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when the maintainer reads "phase 5" as the duplicate work wherever it lands. B wins when the criterion must be met by the pull request that closes the issue. C is not recommended.

B overrides one sentence of the maintainer comment of 2026-12-08 ("that pull request must use `Fixes #734`", said of the phase-5 pull request), so it needs the maintainer's explicit answer; without it, `Fixes #734` stays on the phase-5 pull request.

</details>

<details>
<summary><strong>D8. Is a seen event id refused through <code>INonceStore</code> (AC-036)</strong></summary>

SPEC-002 AC-036 requires that "a replayed nonce or an event id already seen is refused through `INonceStore`". In the #731 plan the nonce is a hash of the signed bytes (choice 14), so a timestamped vendor retry carries a new nonce and the same event key. The plan's "values per choice 14" does not say that the event key is recorded in `INonceStore` too. If it is not, such a retry reaches the Inbox, gets the cached success, and cannot be answered 409 because the #3440 plan (its choice 1, option D) returns no replay outcome.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Record the nonce and the event key in `INonceStore` (two namespaced entries), and check both** | Meets the AC-036 clause as written; a re-signed retry gets the source's configured status with no dispatch and no new contract | A second entry per delivery; the guarantee on several instances needs #3432 |
| **B) Record the nonce only; the Inbox answers a re-signed retry with 200 from its cache** | No extra entry | A seen event id is not refused through `INonceStore`, so AC-036 is met only by reading; a configured 409 reaches byte-identical replays only |
| **C) As B, plus the duplicate rejection of #390 (`[Deduplicate(DuplicateOutcome = Reject)]`), whose `AlreadyExists` `Left` travels through `IEncina.Send`** | A configured 409 reaches re-signed retries | The refusal is the Inbox's, not `INonceStore`'s; depends on #124 and #390 (v0.18.0) for a v0.14.0 gate; the application must declare it on the command |

### Chosen Option: **A — record the event key too** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when AC-036 is read as written. B wins when the maintainer reads the Inbox key as the event-id refusal and accepts the limit on 409. C wins when 409 is wanted and the nonce store must hold one entry per delivery.

- Under A the event key `webhook:{source}:{tenant}:event:{value}` (each component encoded, Phase 1) is recorded only after a successful dispatch, whatever D4 answers: recording it earlier would refuse the retry of a failed delivery. An in-progress retry therefore still reaches the Inbox and gets the D3 answer. Its lifetime follows D5.

</details>

---

## Implementation Phases

Phase 1 applies under D8 option A, and only if the #731 pull requests did not already record the event key. Phase 2 applies under D7 option B. Each is one pull request that compiles and passes alone, at most 15 files and 1,500 lines. Both need #731 pull requests 1 to 6 and the gates of its phase 5 (#2401, #3437, #3440, #3432). Order: 5b, then 5c, then #731 pull request 7.

| PR | Content | Files | Est. lines |
|----|---------|-------|-----------|
| 5b | Event key recorded and refused through `INonceStore` (D8 A) | 10 | ~250 |
| 5c | 10-provider duplicate scenario and inbox-key contract | 15 | ~600 |

### Phase 1: Refuse a seen event id through `INonceStore` (pull request 5b)

<details>
<summary><strong>Tasks</strong></summary>

Files (10):

1. `src/Encina.Webhooks/Replay/WebhookReplayGuard.cs`: check the event key `webhook:{source}:{tenant}:event:{value}` next to the nonce; record it with `TryAddAsync` and the `ReplayRetention` of the source. `{source}`, `{tenant}` and `{value}` are each encoded so that a `:` inside one (the event id comes from the vendor payload) cannot shift a boundary, for example URL-safe Base64 without padding or a length prefix
2. `src/Encina.Webhooks/Ingestion/WebhookIngestionProcessor.cs`: a seen event key is the completed-duplicate result, before parsing and dispatch
3. `src/Encina.Webhooks/Hosting/WebhookEndpointExtensions.cs`: record the event key only after `Send` returns `Right`, and before the nonce when both are recorded then (#731 choice 9 A). `INonceStore.ExistsAsync` and `TryAddAsync` return `ValueTask<bool>`, not `Either`, so a store failure is an exception: it is caught (`OperationCanceledException` from cancellation propagates), the delivery is refused and never answered as success, and only the exception type is logged. If recording the event key fails after a successful dispatch, the delivery also fails; the handler has already run, so under choice 9 A the vendor's retry finds neither key, gets the Inbox's cached result without a second run and records the event key again (under choice 9 B the nonce is already recorded, so a byte-identical retry is refused by it, and only a retry with a new nonce records the event key)
4. `src/Encina.Webhooks/PublicAPI.Unshipped.txt`
5. `.github/coverage-manifest/Encina.Webhooks.json`
6. `tests/Encina.UnitTests/Webhooks/WebhookReplayGuardTests.cs` (a re-signed redelivery of a recorded event id is refused; a failed dispatch records nothing; two tenants do not collide; two different (source, tenant, event id) triples that differ only in where a `:` falls give different keys; a store that throws on `ExistsAsync` or on `TryAddAsync`, before and after dispatch, refuses the delivery; cancellation propagates)
7. `tests/Encina.UnitTests/Webhooks/WebhookDuplicateTests.cs` (the configured 200 or 409)
8. `tests/Encina.GuardTests/Webhooks/WebhookSecretsGuardTests.cs` (arguments of the new replay guard members)
9. `src/Encina.Webhooks/README.md`
10. `changelog.d/734-webhook-event-id-replay.added.md`

| File | unit | guard | contract | integration | Justification |
|------|:----:|:-----:|:--------:|:-----------:|---------------|
| `Replay/WebhookReplayGuard.cs` | 95 | 40 | 0 | 0 | #731 targets kept |
| `Ingestion/WebhookIngestionProcessor.cs` | 95 | 35 | 40 | 0 | #731 targets kept; integration arrives with 5c |
| `Hosting/WebhookEndpointExtensions.cs` | 90 | 30 | 0 | 0 | #731 targets kept; integration arrives with 5c |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```
CONTEXT: Encina issue #734, plan docs/plans/webhook-idempotency-implementation-plan-734.md, pull request 5b. Only if Design
Choice D8 is answered A. #731 pull requests 1 to 6 are merged; read WebhookReplayGuard first and stop if the event key is
already recorded.
TASK: Record the event key in INonceStore after a successful dispatch and refuse a seen one with the source's
completed-duplicate status, with unit and guard tests.
KEY RULES: fail closed on a store failure (INonceStore returns ValueTask<bool>, so catch the exception, let cancellation
propagate, refuse the delivery and log only the exception type, also when recording fails after dispatch); encode each event
key component and test two different triples; test a throwing store; the event key comes from verified content only (#731 choice 14; shared-token
sources, choice 16); never record it before the dispatch succeeds; TimeProvider; no payload or secret in logs.
REFERENCE FILES: src/Encina.Webhooks/Replay/WebhookReplayGuard.cs, src/Encina.Security.AntiTampering/Abstractions/INonceStore.cs.
```

</details>

---

### Phase 2: 10-provider duplicate scenario (pull request 5c, `Fixes #734`)

<details>
<summary><strong>Tasks</strong></summary>

Files (15):

1. `tests/Encina.IntegrationTests/Webhooks/WebhookInboxScenarioBase.cs`: through the mapped endpoint on a test host and a fake clock: a new delivery runs the handler once; a byte-identical completed duplicate gets the source's status and no second run; a re-signed redelivery of the same event id runs nothing and gets the status that D8 gives it; an in-flight redelivery gets the configured 409 and, on a second source, 200, and the handler runs once; two tenants with one event id are both processed
2. to 11. `tests/Encina.IntegrationTests/Webhooks/WebhookInbox{AdoSqlServer,AdoPostgreSql,AdoMySql,DapperSqlServer,DapperPostgreSql,DapperMySql,EfSqlServer,EfPostgreSql,EfMySql,MongoDb}Tests.cs` (shared `[Collection]` fixtures, `ClearAllDataAsync` in `InitializeAsync`)
12. `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj` (reference `Encina.Webhooks`)
13. `tests/Encina.ContractTests/Webhooks/WebhookInboxKeyContractTests.cs` (same triple gives the same key, any change of source, tenant or event id gives another, key length within `InboundRequestInfo.MaxIdempotencyKeyLength`)
14. `.github/coverage-manifest/Encina.Webhooks.json`
15. `docs/plans/webhook-payload-validation-implementation-plan-731.md`: rewrite its phase 6 so that the base and the 10 classes already exist and pull request 7 only adds the signature, staleness and S5 cases to the base, with its two justification files; this pull request owns that edit, so the classes are not written twice

| File | integration | contract | Justification |
|------|:-----------:|:--------:|---------------|
| `Hosting/WebhookEndpointExtensions.cs` | 60 | 0 | The #731 phase 6 value; the scenario goes through the endpoint |
| `Ingestion/WebhookIngestionProcessor.cs` | 70 | 40 | The #731 values; if the duplicate cases do not reach 70, add the rejection cases, never lower it |
| `Ingestion/WebhookInboxKey.cs` | 0 | 80 | Pure key composition; the contract test calls it directly |

No production file changes, so no unit, guard or property target moves. Pull request 5c merges before #731 pull request 7.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```
CONTEXT: Encina issue #734, plan docs/plans/webhook-idempotency-implementation-plan-734.md, pull request 5c. #731 pull
requests 1 to 6 and #2401, #3437, #3440, #3432 are merged, and 5b if Design Choice D8 is A. #731 pull request 7 is not
merged. Start only if D7 is answered "deliver the residue".
TASK: Add the duplicate scenario base, the 10 provider classes and the inbox key contract test, and rewrite phase 6 of the
#731 plan so it reuses them.
KEY RULES: shared [Collection] fixtures, never a per-class fixture; [Trait("Category", "Integration")]; assert the handler ran
exactly once; no Thread.Sleep (use a gate to hold the first delivery); a test never swallows an exception; no justification file
instead of a database integration test.
REFERENCE FILES: docs/plans/webhook-payload-validation-implementation-plan-731.md (phase 6), the Collections.cs files of
tests/Encina.IntegrationTests, docs/testing/integration-tests.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Reference | Relevance |
|--------|-----------|-----------|
| SPEC-002 | REQ-036, AC-036, S5 | Configured 200 or 409, processed once, #731 and #734 closed |
| SPEC-002 | REQ-061 | Per-tenant, fail closed |
| ADR-062 | Error categories | Statuses come from the category |
| ADR-048 | Inbox and business transaction | The processed mark is atomic only inside the Transaction pattern |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `InboxPipelineBehavior`, `IIdempotentRequest` | `src/Encina.Messaging/Inbox/` | Idempotent dispatch |
| `INonceStore` | `src/Encina.Security.AntiTampering/Abstractions/INonceStore.cs` | Replay check of the nonce and, under D8 A, of the event key |
| Shared `[Collection]` fixtures | `tests/Encina.IntegrationTests/**/Collections.cs` | 10-provider scenario |
| `Encina.Webhooks` | planned by #731 | Endpoint and key under test |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Webhooks` | `Webhooks` 60650-60699, registered by #731 | This plan adds no EventId |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Replay-guard change (D8 A) | 10 | Pull request 5b |
| Integration tests | 12 | Base, 10 classes, project file |
| Contract tests | 1 | Inbox key |
| Manifest and #731 plan edit | 2 | Pull request 5c |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```
PROJECT CONTEXT:
Encina (.NET 10, ROP, pre-1.0). Issue #734 residue after phase 5 of the #731 plan.

IMPLEMENTATION OVERVIEW:
Pull request 5b: record and refuse the event key through INonceStore (D8 A). Pull request 5c: 10-provider duplicate scenario
and inbox key contract (Fixes #734, D7 B), before #731 pull request 7.

KEY PATTERNS:
Shared collections; handler runs once; status from ErrorCategory; two tenants never share a key; fail closed.

REFERENCE FILES:
docs/plans/webhook-idempotency-implementation-plan-734.md, docs/plans/webhook-payload-validation-implementation-plan-731.md,
src/Encina.Messaging/Inbox/.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Inbound events are not cached |
| 2 | OpenTelemetry | ❌ | Delivery spans and counters belong to #731 phase 3 |
| 3 | Structured Logging | ❌ | #731 phase 3; this plan adds no log message |
| 4 | Health Checks | ❌ | Nonce store check of #731 |
| 5 | Validation | ❌ | Payload validation is #731 |
| 6 | Resilience | ❌ | Inbound only; the vendor retries |
| 7 | Distributed Locks | ❌ | Concurrent duplicates are the Inbox claim of #2401 |
| 8 | Transactions | ✅ | The scenario uses a transactional command so the mark is atomic (ADR-048) |
| 9 | Idempotency | ✅ | The subject: seen event ids refused (D8) and duplicates proven on 10 providers |
| 10 | Multi-Tenancy | ✅ | Two tenants with one event id are asserted |
| 11 | Module Isolation | ❌ | The dispatched command belongs to its module |
| 12 | Audit Trail | ❌ | Rejection audit is #731 phase 5 |

---

## Prerequisites & Dependencies

| Issue | Effect |
|-------|--------|
| #731 (pull requests 1 to 6), #3388 | The package, endpoint and duplicate answers |
| #2401, #3437, #3440, #3432 | Gates of phase 5 (`needs-decision` items are answered there) |
| #3390 | Proves the identity scope keeps the idempotency key |
| #390, #124 | Only under D8 C |

## Next Steps

1. The maintainer answers D7 (and D8) with D1 to D5 when phase 5 of #731 is briefed.
2. D8 is best answered before #731 pull request 3 (the replay guard) is briefed; if that pull request then records the event key, pull request 5b is not needed.
3. Under D7 B, brief pull request 5c after #731 pull request 6 and before #731 pull request 7.
4. Under D7 A, the phase-6 pull request carries `Fixes #734` and Phase 2 is dropped.
5. Under D8 C, the status mapping of the `AlreadyExists` `Left` is a small pull request after #390, briefed from that plan.

## Maintainer Decisions

- **6.** (2026-12-08) Option B: keep #734 open, scoped to phase 5 of the #731 plan, with tests on the 10 database providers; recorded in the issue comment.
