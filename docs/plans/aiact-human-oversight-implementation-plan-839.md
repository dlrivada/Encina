# Implementation Plan: `Encina.Compliance.AIAct.HumanOversight` — AI Act Human Oversight & Decision Records (Art. 14)

> **Issue**: [#839](https://github.com/dlrivada/Encina/issues/839) (child of [#881](https://github.com/dlrivada/Encina/issues/881), milestone v0.16.0 — AI Act, `p0-mandatory`)
> **Type**: Feature
> **Complexity**: Very high (10 phases, nine pull requests, 1 new package, a core gate hook, Marten event sourcing, ~62 files)
> **Estimated Scope**: ~1,900-2,300 lines of production code + ~2,200-2,700 lines of tests
> **Prerequisites**: [#847](https://github.com/dlrivada/Encina/issues/847) (the oversight aggregate and `IHumanOversightService`), open and not implemented; [#836](https://github.com/dlrivada/Encina/issues/836) PR-4 for `AIActTenantScope`

---

## Summary

Make the Art. 14 human oversight of high-risk AI systems real in Encina. Today a request marked for human oversight is only logged and then runs (the pipeline logs it and continues, `AIActCompliancePipelineBehavior.cs:269-272`); nothing opens a review, nobody assigns it, and an approval is not bound to the request it allows. #847 persists the oversight session (request, decision, escalation, override) as a Marten aggregate; this plan adds what #847 leaves to it: the workflow (assignment, deadline, escalation), the review queue, the gate that denies a request until an approved review exists and consumes that approval once, tamper-evident output hashes for Art. 14(4)(b) interpretability, and the optional external attestation of each decision (#803). State stays event sourced on Marten (ADR-019, ADR-027); the issue's 13-provider store is dropped.

### What is in the code today (verified on `origin/main` `e6d03e23d`, 2026-12-01)

| Item | Location | State |
|---|---|---|
| Package `Encina.Compliance.AIAct.HumanOversight`, `IHumanOversightWorkflow`, review queue, gate | none | `src/` holds only `Encina.Compliance.AIAct` |
| Oversight is logged, not enforced | `AIActCompliancePipelineBehavior.cs:269-272` (`LogObligations` calls `HumanOversightRequired` and continues), `Attributes/RequireHumanOversightAttribute.cs` (`Reason`, `SystemId`), `Notifications/HumanOversightRequiredNotification.cs` | A Block-mode request that requires oversight still runs |
| Volatile oversight store | `DefaultHumanOversightEnforcer.cs:31` (`ConcurrentDictionary<Guid, HumanDecisionRecord>`), `Abstractions/IHumanOversightEnforcer.cs`, `Model/HumanDecisionRecord.cs` (free-text `Decision`) | `HasHumanApprovalAsync` is true for any decision, a rejection included (#847 plan, Summary); #847 replaces all of it |
| Persisted oversight session, `IHumanOversightService`, typed decision | the plan of #847 (Phases 1-3), not built | Prerequisite |
| Attestation | `src/Encina.Compliance.Attestation/Abstractions/IAuditAttestationProvider.cs` (`AttestAsync(AuditRecord, ct)`), `Model/AuditRecord.cs` (`RecordId`, `RecordType`, `OccurredAtUtc`, `SerializedContent`, `CorrelationId`, `ActorId`, `TenantId`, `ModuleId`, `Metadata`) | Done; #803 is closed |
| Caller identity | `src/Encina/Identity/RequestContextIdentityExtensions.cs:25` (`UserId`), `IRequestContextAccessor` | Done |
| Marten building blocks, tenant signal, reference module | see the #836 plan (`IAggregateRepository.cs:19`, `ServiceCollectionExtensions.cs:138` and `:214`, `MultiTenancyMarker`, `src/Encina.Compliance.Consent/`) | Done |
| EventIds | `ComplianceAIAct` 9500-9599 fully claimed; the new block `ComplianceAIActExtended` (53050-53149) is the orchestrator's decision | See Research |

### Deviations from the issue text (each is a choice below or follows a binding rule)

- **The 13-provider store is dropped** (choice 3): the issue's own strategy update (March 2026) moves persistence to Marten; `AGENTS.md` section 5 excludes event sourcing from the database matrix.
- **`IHumanDecisionStore` and `IOverrideTracker` are not created** (choice 2): their writes duplicate `IHumanOversightService` of #847; their reads become one queue interface.
- **Raw outputs are not stored** (choice 6): `AIOutputOverride.OriginalOutput` and `OverriddenOutput` become hashes and an optional reference.
- **The attestation integration is built, not deferred** (choice 9): #803 is closed and `IAuditAttestationProvider` is on `main`.
- **Review state is bound to the request and the requester** (choice 4): the issue says nothing about how an approval reaches the request it allows; the session the gate opens gets a reviewer and the output evidence (choice 12); attestation has one record id per fact and a retry path (choice 10); consumption, deadline, self-review and concurrency are registered (choice 13).
- **The first of the issue's example numbers is corrected.** The issue cites "Art. 14.4a-d" for the abilities of the person assigned; in Regulation (EU) 2024/1689 they are Art. 14(4)(a)-(e) (understand capacities and limits, awareness of automation bias, interpret the output, decide not to use or override, intervene or stop); the XML docs use the Regulation's letters, re-read against the consolidated text when each worker is briefed. Art. 14(5) (two natural persons verify an identification of Annex III point 1(a)) is out of scope and gets no placeholder.
- **Dates.** Annex III high-risk obligations apply from 2 Dec 2027 and Annex I from 2 Aug 2028 (Reg. (EU) 2026/1744, SPEC-002 section 3.2). The package carries no date logic; XML docs and the feature page state the dates.

### Scope per pull request (one worker issue = one PR, `AGENTS.md` section 11)

About 62 files and 5,900 lines, so nine sequential pull requests; counts include tests, `PublicAPI`, manifests and test-project references.

| PR | Phases | Content | Files | Lines (est.) |
|---|---|---|---|---|
| 1 | 1 | Core: `IHumanOversightGate`, `HumanOversightGateContext`, `IHumanReviewedRequest`, `AiOutputEvidence`, the gate call in the pipeline behavior, core errors, `PublicAPI`, manifest, behavior and guard tests | 10 | ~750 |
| 2 | 2 | New package skeleton (csproj, 2 `PublicAPI`, `Encina.slnx`, manifest), request, decision and status records, `OutputHasher`, errors, unit tests, test-project reference (`AiOutputEvidence` is in PR-1, so PR-2 follows PR-1 and, through it, #847; 15 by name: 5 skeleton, 4 records and enums, hasher, errors, 3 unit test files, the `UnitTests.csproj` reference, at the limit) | 15 | ~750 |
| 3 | 3 | Core: events, aggregate and read model extended with assignment, deadline, output hash and approval consumption, projection, tests, `PublicAPI`, manifest | 10 | ~1,100 |
| 4 | 4 | `IHumanOversightWorkflow`, `IHumanReviewQueue`, `IReviewerAssignment`, `IHumanReviewHealthProbe`, their services (the queue implements the probe), options and validator, unit and guard tests, `PublicAPI`, manifest (15 by name, at the limit: 4 interfaces, workflow and queue services, options, validator, 3 unit test files, 2 guard test files, `PublicAPI`, manifest; the internal probe is reachable by the health test through the `InternalsVisibleTo` entries PR-2's csproj already grants to the five test projects, so no extra file) | 15 | ~1,400 |
| 5 | 5, 7, 8 | `HumanOversightGate`, registration, health check, diagnostics, log messages, gate unit and guard tests, DI and health tests, architecture map, registry claims row, `PublicAPI`, manifest (13; 15 when it also registers the range) | 13 | ~1,300 |
| 6 | 6 | `AttestingHumanOversightWorkflow` and its unit and guard tests, the registration edit that adds the decorator (`ServiceCollectionExtensions.cs` modified), `HumanOversightOptions.cs` modified (`RequireAttestedApproval`), `HumanOversightGate.cs` modified (the attested-approval rule) and its test modified, the DI test modified (both provider orders), `PublicAPI`, project reference, manifest (11 by name: decorator, its unit and guard tests, registration, options, gate, gate test, DI test, `PublicAPI`, csproj, manifest) | 11 | ~900 |
| 7 | 9 | Marten integration suite, contract class, property tests, two justification files, test-project references, manifest targets | 11 | ~1,200 |
| 8 | 6 | Evidence adapters for the ports of #844 and #840 (conditional), tests, `PublicAPI`, reference, manifest | 8 | ~500 |
| 9 | 10 | Documentation (`docs-writer`), changelog fragment | 5 | ~500 |

**Affected packages**: `Encina.Compliance.AIAct.HumanOversight` (new), `Encina.Compliance.AIAct` (PR-1 and PR-3: the gate hook, the marker interface, the extended oversight events, aggregate, read model and projection of #847).

**Provider category**: event sourcing (Marten on PostgreSQL), ADR-019 and ADR-027. The 10-provider database rule does not apply; no caching, transport, lock or validation matrix applies.

**Family coordination (AI Act modules #836, #837, #839, #844, #1965).** The ownership table and the order are in the plan of #836 and apply here: #847 first; #836 owns `AIActTenantScope`; #844 PR-1 owns `IConformityEvidenceSource`; this plan owns the review workflow, the queue, the gate and the output-evidence types; #842 consumes oversight events for its Art. 12 log; #764 and #1965 own the resilience of the Marten calls. EventIds: this plan takes 53078-53091 of the new block `ComplianceAIActExtended` (53050-53149), assigned by the orchestrator (Research).

---

## Design Choices

<details>
<summary><strong>1. Package placement and the core hook</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — New package `Encina.Compliance.AIAct.HumanOversight`; the core keeps two small pieces (the gate interface `IHumanOversightGate` that the pipeline calls, and the marker `IHumanReviewedRequest`) and the oversight events, aggregate and read model of #847** | Matches the issue title and `new-package` label; the workflow, queue, hashing and attestation are opt-in; the pipeline needs no reference to the package | The oversight events of #847 are amended in the core (PR-3) |
| **B — A `HumanOversight/` folder in the core package (as #842 recommends for its pipeline hook)** | One assembly; the aggregate and the workflow sit together | The core grows by ~25 files for an opt-in feature |

### Chosen Option: **A — New package with a core hook** (recommended, pending the maintainer)

### Rationale

A wins because enforcing Art. 14 must be opt-in (`AGENTS.md` section 1) and the core only needs the hook; B wins if the maintainer wants all oversight code beside its aggregate. With no gate registered and a request that requires oversight in `Block` mode, the core denies (choice 5), so the hook has a fail-closed default.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Relation to `IHumanOversightService` of #847: no second API for the same state</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Writes go through the workflow (`IHumanOversightWorkflow`, over the aggregate of #847); reads go through one `IHumanReviewQueue` (pending, by reviewer, by system, decisions, overrides); the issue's `IHumanDecisionStore` and `IOverrideTracker` are not created** | One write path and one read path; no duplicate of `RecordDecisionAsync` and `OverrideAsync` | The issue's three interface names change |
| **B — Create the issue's three interfaces as facades over the service** | Matches the issue text | Two APIs for the same state; the facade `StoreDecisionAsync` would bypass the workflow's reviewer binding |

### Chosen Option: **A — Workflow plus one queue interface** (recommended, pending the maintainer)

### Rationale

A wins because a store method that accepts a finished `HumanDecisionRecord` is a way around the identity and deadline checks of the workflow. B wins if downstream code already codes against the issue's names.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Persistence: Marten event sourcing, no relational stores</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Extend the `HumanOversightAggregate` and read model of #847; no new store** | Durable evidence for Art. 14 and Art. 43; no provider code | Requires PostgreSQL |
| **B — The issue's original 13 database stores** | Matches the issue body | Contradicts the issue's own strategy update, `AGENTS.md` section 3 and ADR-019 |

### Chosen Option: **A — Marten aggregate**

### Rationale

The issue's "Persistence Strategy Update (March 2026)" says the interfaces stay valid and the implementation becomes event sourced.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (event-sourced compliance modules have no InMemory stores) and section 5 (event sourcing is outside the database matrix); ADR-019; the issue's strategy update

</details>

<details>
<summary><strong>4. How an approval reaches the request it allows</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — The request implements `IHumanReviewedRequest` (`Guid? HumanReviewSessionId`, `string SubjectKey`: the application's stable key of the thing decided, such as a loan application id). When the gate opens a session it stores a request fingerprint, the SHA-256 of `{requestTypeName}`, `{systemId}` and `{SubjectKey}` joined by U+001F (parts containing U+001F are rejected, so the join is injective), and the requesting principal (`RequestContext.UserId`) in `HumanOversightRequested`. The consume step recomputes the fingerprint from the request at hand and compares both with the session; a different request or a different principal is `Forbidden` (`aiact.human_review_binding_mismatch`, R6) and the approval stays unspent; a match appends `HumanApprovalConsumed` with the same fingerprint before `nextStep()`** | One approval allows one action on one subject by the person who asked (Art. 14: oversight of each use); no bait and switch inside a request type; no spending by another user who learned the session id | The application names the subject key |
| **B — The fingerprint is a SHA-256 of a canonical serialization of the whole request, no subject key** | No application work | Any non-semantic change of the request (a timestamp, a field order, a serializer version) breaks a valid approval; a canonical form must be maintained |
| **C — Bind to the request type only (the first draft)** | Smallest | Approval A can be spent on request B of the same type, and any user of the tenant who knows the session id can spend it |

### Chosen Option: **A — Subject key fingerprint and principal, single use** (recommended, pending the maintainer)

### Rationale

A wins when the request names a business subject; B wins when requests have no natural key and are stable under serialization. C is excluded under both because it fails Art. 14's oversight of each use. A first denial opens the session (choice 12) and returns `aiact.human_review_pending` with the session id; the property and integration tests of PR-7 add "approval A on request B" and "approval spent by another user" as denied cases.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. What the gate does when oversight is required</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — `Block`: deny unless an approved, unconsumed review is bound to the request; a store failure or a missing gate denies (a missing gate is a deployment fault, `aiact.human_oversight_not_configured`, `Internal`, ADR-062 R4); `Warn`: log and proceed (the explicit, logged opt-out of the enforcement mode); `Disabled`: no check** | Fail closed; the modes keep their meaning | Applications that relied on the log-only behavior start denying in `Block` |
| **B — Open a review and let the request run** | Non-blocking | Oversight after the fact is not "human oversight during use"; the approval gates nothing |

### Chosen Option: **A — Deny in Block mode**

### Rationale

The core's own text says oversight is review before execution (`IHumanOversightEnforcer.RequiresHumanReviewAsync` and `HasHumanApprovalAsync`: "before allowing a high-risk AI operation to proceed"); compliance gates deny when context is missing or a lookup fails.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (compliance and security gates fail closed); SPEC-002 DEC-006; `src/Encina.Compliance.AIAct/Abstractions/IHumanOversightEnforcer.cs` (review before execution); Regulation (EU) 2024/1689 Art. 14(1)

</details>

<details>
<summary><strong>6. What is stored about the AI output</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Only `OriginalAiOutputHash` and `OverriddenOutputHash` (SHA-256) and an optional `OutputReference` (a pointer the application resolves); the payload is hashed and discarded** | Data minimization (GDPR Art. 5(1)(c)); no personal data or large payload in the immutable stream; the hash proves what was shown | An auditor needs the application to produce the payload |
| **B — Store the raw outputs, crypto-shredded with `Encina.Marten.GDPR` (the pattern of #842)** | The text is readable by an authorized auditor | A key lifecycle per output, payload size in the stream |
| **C — Store raw outputs as the issue's `AIOutputOverride` shows** | Simplest | Personal data in an immutable store with no erasure path |

### Chosen Option: **A — Hashes and a reference** (recommended, pending the maintainer)

### Rationale

A wins for most systems; B wins when auditors must read the recommendation after the fact and the application cannot keep it. C is excluded under both because the stream cannot be edited.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. The hash input</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Keep the documented text `{modelId}:{pipelineVersion}:{outputPayload}`, SHA-256 over UTF-8, with `modelId` and `pipelineVersion` percent-encoded first (`%` becomes `%25`, `:` becomes `%3A`) so the three parts never share a hash input; the payload is last and needs no encoding** | Keeps the documented, auditor-reproducible shape; accepts real ids such as `llama3:8b`; injective | An auditor must apply the encoding to ids with a colon |
| **B — Reject a colon in `modelId` or `pipelineVersion` (validation)** | Simplest rule | Real model ids contain colons (`llama3:8b`, `anthropic.claude-v2:1`), so the caller must rename them |
| **C — Length-prefix each part** | Injective, no escaping | Departs from the documented visible format |

### Chosen Option: **A — The documented format with percent-encoded parts** (recommended, pending the maintainer)

### Rationale

The maintainer's reply on the issue fixes the three parts and SHA-256; how to keep them injective is a choice with user impact. A wins for readability and compatibility; B wins if model ids are always under the application's control; C wins if the format is not meant to be reproduced by hand.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Who may submit a review</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — The reviewer id must equal the authenticated caller (`RequestContext.UserId`) and the assigned reviewer (or the person escalated to); no identity is `Unauthenticated`, a different person is `Forbidden`** | A reviewer cannot be impersonated by a parameter; the record is evidence of who decided | A clerk entering a paper decision needs another route |
| **B — Trust the reviewer id parameter; the application authorizes before the call** | Simple | A caller can record a decision in someone else's name |

### Chosen Option: **A — Bind to the authenticated identity** (recommended, pending the maintainer)

### Rationale

A wins for online review; B wins for offline recording, where an explicit `RecordedOnBehalfOf` field would be added. Art. 14(4) asks for natural persons with the competence and authority to oversee.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Deadlines and expiry</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Derived: a pending review past `DeadlineAtUtc` reads as `Expired` (`TimeProvider`), the gate denies it, no event is appended** | No background loop, timer or lock; nothing to fail silently | "Expired at" is not an event; an escalation on expiry is not automatic |
| **B — A `PeriodicTimer` hosted service appends `ReviewExpired` events under a distributed lock** | The expiry is auditable and can trigger an escalation | A background loop with per-iteration failure handling, a lock, and logging for the issue's "lock on review assignment" |

### Chosen Option: **A — Derived expiry** (recommended, pending the maintainer)

### Rationale

A wins until an automatic escalation is wanted; B wins then (a follow-up that uses the scheduling module, not a loop of this package).

**Class:** Dilemma

</details>

<details>
<summary><strong>10. Attestation of decisions (#803)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — A decorator on the workflow that is always registered (`IHumanOversightWorkflow` is the scoped `AttestingHumanOversightWorkflow` over the concrete `DefaultHumanOversightWorkflow`) and resolves the optional `IAuditAttestationProvider` at call time with `GetService`, so registration order does not matter and a missing provider passes straight through: after `RecordDecision`, `Override` or `Consume` is saved it calls `AttestAsync` with an `AuditRecord` whose `RecordId` is unique per attested fact (a name-based UUID of the session id and the stream version of that event, joined with a fixed separator), record type `aiact.human_decision`, `ActorId` the opaque `UserId`, tenant, the decision with the output hashes and the SHA-256 of the rationale (never its text); the receipt id is stored with `HumanDecisionAttested(SessionId, EventVersion, ReceiptId)`. A failure returns the provider's `Left` while the decision stays saved; `IHumanOversightWorkflow.AttestPendingAsync(sessionId)` re-attests every fact with no receipt, idempotent because each fact has its own record id. With a provider registered the gate (`RequireAttestedApproval`, default true) denies an approval whose decision has no receipt (`aiact.human_review_unattested`, `FailedPrecondition`, HTTP 409)** | Tamper evidence for every fact, an override included (`HashChainAttestationProvider` and `InMemoryAttestationProvider` return the stored receipt for a repeated `RecordId`, so one id per session would never attest the override); a failed attestation has a retry path; the gate never trusts an unattested approval where attestation is configured | The caller sees an error although the decision is saved and must call the retry; one more event type |
| **B — An `INotification` handler of `HumanDecisionRecorded` attests asynchronously** | The decision call stays fast | A failure is far from the caller and needs its own retry or dead letter; easy to swallow; the gate cannot know the state |

### Chosen Option: **A — Per-fact decorator with a retry path and a gate rule** (recommended, pending the maintainer)

### Rationale

A wins when the attestation is part of the evidence the caller reports; B wins for a high-volume system that accepts eventual attestation and has a dead letter queue (then the gate rule is off). `RequireAttestedApproval = false` is the explicit, logged opt-out. `ActorId` goes to the external provider (the HTTP one), so it is the opaque user id and the documentation says so (GDPR Art. 5(1)(c)).

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Tenant scope</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — Every new event and read-model field carries `TenantId`; every read and write is scoped by the ambient tenant through `AIActTenantScope` of #836; a multi-tenant application with no tenant is denied with the existing code `aiact.tenant_context_required` (#847, `AIActErrors`) and the existing option `AIActOptions.RequireTenantContext` (#845), no second code or option here; the gate runs the same check** | No cross-tenant read; no review of one tenant approves a request of another; no duplicate vocabulary | Waits for #836 PR-4 |
| **B — An internal copy of the logic** | Independent | A third copy of the same 30 lines |
| **C — No tenant scope** | Smallest | A multi-tenant host shares one queue |

### Chosen Option: **A — Stamp, scope and fail closed** (recommended, pending the maintainer)

### Rationale

The same question as #836 choice 9, answered once for the family. Session ids are random GUIDs and nothing is keyed by tenant, so no tenant-qualified id exists and the reserved `default` segment does not apply; another tenant's review id reads as not found.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. Who reviews, and which output, when the gate opens the session</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — The gated request is the action that follows the AI step, so the output exists: `IHumanReviewedRequest` also exposes `AiOutputEvidence? AiOutput`; the gate opens the session through `IHumanOversightWorkflow.RequestReviewAsync` (not the bare `RequestOversightAsync` of #847, which takes no reviewer), with the reviewer from a registered `IReviewerAssignment` port (`AssignAsync(context)` returns the person or a queue owner, or a `Left`) and the deadline from options; with no assignment port registered the gate does not open sessions and denies with `aiact.human_oversight_not_configured` (`Internal`)** | The reviewer exists, the hash of what was shown exists, and choice 8 can match | The application writes the assignment adapter and splits "AI step" from "gated action" |
| **B — The application calls `RequestReviewAsync` itself, with reviewer and output, and passes the session id; the gate only validates** | No assignment port | The first denial opens nothing; every caller must remember the call |

### Chosen Option: **A — Assignment port, output carried by the request** (recommended, pending the maintainer)

### Rationale

A wins when most requests are gated actions of one workflow; B wins when assignment is a business process outside the pipeline. Both need #847's request event extended with reviewer, deadline and output hash (PR-3).

**Class:** Dilemma

</details>

<details>
<summary><strong>13. Consumption, deadline, self-review and concurrency rules</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A — (a) The approval is consumed before `nextStep()` and a handler failure burns it (the caller opens a new review); (b) `DeadlineAtUtc` is the deadline to decide a pending review, and an approval stays valid for `ApprovalValidity` from options (default 24 hours) after the decision; (c) the requesting principal may not review their own request (`aiact.human_review_self_review`, `Forbidden`); (d) two concurrent consumes are decided by the expected-version append of the session stream: one wins, the other gets `aiact.human_review_consumed`** | Fail closed: no path executes twice; a stale approval cannot be used months later; separation of duties; no lock | A failed handler costs a review; a small organization cannot self-review |
| **B — (a) consume after success; (b) one deadline for both; (c) self-review allowed; (d) as A** | A failed handler costs nothing; fewer rules | A crash between execution and consume lets one approval run twice; an approval never ages; one person approves their own action |

### Chosen Option: **A — The strict rules** (recommended, pending the maintainer)

### Rationale

A wins for high-risk systems; B wins for a one-person practice with low-impact actions, where (c) is an option `AllowSelfReview`. Item (d) is not in question under either option: the expected-version append is how every aggregate of the family decides a race, and PR-7 adds a concurrency test for it.

**Class:** Dilemma

</details>

---

## Implementation Phases

Nine pull requests (table in the Summary). Phase 7 is delivered inside PR-5 with the registration, Phase 8 inside PR-5, and Phase 6 inside PR-6 and PR-8.

### Phase 1: The core gate hook, the marker and the errors (PR-1)

<details>
<summary>Tasks</summary>

1. `Encina.Compliance.AIAct/Abstractions/IHumanOversightGate.cs` (public): `ValueTask<Either<EncinaError, Unit>> EnsureApprovedAsync(HumanOversightGateContext context, CancellationToken ct)`; `HumanOversightGateContext` (record: system id, request type name, `Guid? ReviewSessionId`, `string SubjectKey`, `AiOutputEvidence? AiOutput`, correlation id, reason; the pipeline behavior fills `SubjectKey`, `AiOutput` and the session id from `IHumanReviewedRequest`, so the gate can build the fingerprint of choice 4 and the output hash of choice 12). A request that requires oversight but does not implement the marker is denied in `Block` mode (`aiact.human_oversight_not_configured`, `Internal`, a deployment fault: the request type was declared oversight-bound without the means to bind a review); in `Warn` it logs and proceeds.
2. `Abstractions/IHumanReviewedRequest.cs` (public marker: `Guid? HumanReviewSessionId`, `string SubjectKey`, `AiOutputEvidence? AiOutput`, choices 4 and 12; the evidence record is created in PR-1 with the marker because the marker names it).
3. `AIActCompliancePipelineBehavior.cs` (modified, `LogObligations` at `:269`): in `Block` mode, when `compliance.RequiresHumanOversight` the behavior calls the gate (resolved from the container); no registered gate denies with the new `aiact.human_oversight_not_configured` (`Internal`, a deployment fault, ADR-062 R4); `Warn` logs and proceeds; `Disabled` returns before any check.
4. `AIActErrors.cs` (modified): factories for the gate outcomes with ADR-062 categories (choices 5, 10, 13): `aiact.human_review_pending` (`FailedPrecondition`, HTTP 409 per #3420 D4), `aiact.human_review_expired` (`FailedPrecondition`), `aiact.human_review_unattested` (`FailedPrecondition`), `aiact.human_review_rejected` (`Forbidden`, R6), `aiact.human_review_consumed` (`Forbidden`), `aiact.human_review_binding_mismatch` (`Forbidden`), `aiact.human_review_self_review` (`Forbidden`); the existing `HumanOversightRequiredCode` keeps its meaning (required and not satisfied) and its category follows #3420.
5. Tests: pipeline behavior (Block with no gate, with approved, pending, rejected; Warn; Disabled), errors, guard tests for the new public types; `PublicAPI`, core manifest rows.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #839, plan docs/plans/aiact-human-oversight-implementation-plan-839.md, Phase 1 (choices 1, 4, 5). #847 is merged (the pipeline behavior is already rewired to the validator).
TASK: Add the gate interface, the marker, the pipeline call and the error factories with tests.
KEY RULES: fail closed in Block mode (no gate is Internal aiact.human_oversight_not_configured, a Left from the gate, a missing context all deny); Warn is the explicit, logged opt-out; cancellation is rethrown, never a Left; no EncinaError.Message or exception message in logs; every error carries an ADR-062 category; CRAP <= 10 on the changed behavior methods (extract the gate call into a private method).
REFERENCE FILES: src/Encina.Compliance.AIAct/AIActCompliancePipelineBehavior.cs, src/Encina.Compliance.AIAct/AIActErrors.cs, src/Encina.Compliance.AIAct/Abstractions/IAIActComplianceValidator.cs
```

</details>

### Phase 2: Package skeleton and vocabulary (PR-2)

<details>
<summary>Tasks</summary>

1. `src/Encina.Compliance.AIAct.HumanOversight/Encina.Compliance.AIAct.HumanOversight.csproj` (new; references `Encina`, `Encina.Marten`, `Encina.Compliance.AIAct`, `Encina.Compliance.Attestation` is added only in PR-6; `InternalsVisibleTo` entries for the five test projects, as `src/Encina.Compliance.AIAct/Encina.Compliance.AIAct.csproj` has them, so the internal probe and hasher are reachable by tests), two `PublicAPI` files, `Encina.slnx` entry, manifest generated with `.github/scripts/generate-coverage-manifest.cs`, `Encina.UnitTests.csproj` reference.
2. `Model/ReviewRequest.cs` (system id, request type name, reason, assigned reviewer, correlation id, `DeadlineAtUtc`, `AiOutputEvidence?`), `Model/ReviewDecision.cs` (decision enum, mandatory rationale), `Model/HumanReviewStatus.cs` (`Pending`, `InReview` (reached by `StartReviewAsync`, Phase 4), `Approved`, `Rejected`, `Overridden`, `Escalated`, `Expired`, `Consumed`), `Model/OutputHashes.cs`; `AiOutputEvidence` is in PR-1.
3. `OutputHasher.cs` (internal static, SHA-256 over the UTF-8 text with the percent-encoded parts of choice 7).
4. `HumanOversightErrors.cs`: `aiact.human_review_not_found` (`NotFound`), `aiact.human_review_invalid_transition` (`Conflict`), `aiact.human_review_invalid_input` (`Validation`), `aiact.human_review_unauthenticated` (`Unauthenticated`), `aiact.human_review_reviewer_mismatch` (`Forbidden`); the missing-tenant case reuses `AIActErrors` `aiact.tenant_context_required` of #847; every store `Left` is returned unchanged (`marten.*`, `Internal`, R4).
5. Tests: hasher (known vectors, `:` and `%` encoding, injectivity), errors, records.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina issue #839, plan docs/plans/aiact-human-oversight-implementation-plan-839.md, Phase 2 (choices 6 and 7).
TASK: Create the package skeleton, the records, OutputHasher and the errors with unit tests.
KEY RULES: the payload is hashed and never stored or logged; use System.Security.Cryptography.SHA256.HashData over UTF-8 bytes; rationale is mandatory (Art. 14 explainability); XML docs cite the Art. 14 paragraph letters; PublicAPI.Unshipped.txt for every public symbol; Edit/Write only.
REFERENCE FILES: src/Encina.Compliance.Consent/Encina.Compliance.Consent.csproj, src/Encina.Compliance.AIAct/Model/HumanDecisionRecord.cs, .github/scripts/generate-coverage-manifest.cs
```

</details>

### Phase 3: Extended oversight events, aggregate and read model (PR-3)

<details>
<summary>Tasks</summary>

1. `Events/HumanOversightEvents.cs` (core, from #847, modified): `HumanOversightRequested` gains `AssignedReviewerId`, `DeadlineAtUtc`, `OriginalAiOutputHash`, `OutputReference`, `RequestFingerprint`, `RequestedByUserId`; `HumanDecisionOverridden` gains `OverriddenOutputHash`; new `HumanReviewStarted`, `HumanApprovalConsumed(SessionId, ConsumedBy, RequestFingerprint, OccurredAtUtc)` and `HumanDecisionAttested(SessionId, EventVersion, ReceiptId)`. Pre-1.0 and #847 is not persisted anywhere, so no upcaster is needed.
2. `Aggregates/HumanOversightAggregate.cs` (modified): the assignment, deadline, fingerprint and requesting principal are state; per ADR-053 every command returns `Either<EncinaError, Unit>` and the rule code is decided before `RaiseEvent` (no exception on the rule-violation path): `StartReview` from `Requested` or `Escalated`; `Consume(fingerprint, consumedBy)` allowed only from `Decided` or `Overridden` with an approved decision, a matching fingerprint and requester, within `ApprovalValidity`, and not yet consumed (`aiact.human_review_binding_mismatch`, `aiact.human_review_consumed`, `aiact.human_review_expired`, `aiact.human_review_invalid_transition`); `IsApproved` is false once consumed; `RecordDecision` takes an `allowSelfReview` argument (from `HumanOversightOptions.AllowSelfReview`, default false) and a reviewer equal to the requester with it false is `aiact.human_review_self_review`, so the flag reaches the rule instead of being fixed in the aggregate. The services stop catching `InvalidOperationException` and compose with `Bind` and `Match`.
3. `ReadModels/HumanOversightReadModel.cs` and `HumanOversightProjection.cs` (modified): new fields, `IsConsumed`, derived `IsExpired(now)`, and the attestation receipt per fact (`DecisionReceiptId`, `ConsumeReceiptId`, filled by `HumanDecisionAttested`; the gate's `RequireAttestedApproval` rule of PR-6 reads it).
4. Tests: every new transition, the consume rule, replay equals state; `PublicAPI`, core manifest rows.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Encina issue #839, plan docs/plans/aiact-human-oversight-implementation-plan-839.md, Phase 3 (choices 4, 6, 9). The #847 aggregate, events and read model are merged.
TASK: Extend the events, aggregate, read model and projection and their tests.
KEY RULES: no DateTime.UtcNow (the deadline is compared with a TimeProvider time passed in); ADR-053: aggregate commands return Either<EncinaError, Unit> and decide the rule code before RaiseEvent, no exception on the rule path, aiact.human_review_invalid_transition is a Left; two concurrent consumes are decided by the expected-version append (add the test); rationale stays mandatory; projections never take IServiceProvider; CRAP <= 10.
REFERENCE FILES: src/Encina.Compliance.AIAct/Aggregates/HumanOversightAggregate.cs (after #847), src/Encina.Compliance.Consent/Aggregates/ConsentAggregate.cs
```

</details>

### Phase 4: The workflow and the review queue (PR-4)

<details>
<summary>Tasks</summary>

1. `Abstractions/IHumanOversightWorkflow.cs` (`RequestReviewAsync(ReviewRequest, ct)` returning the session id, `StartReviewAsync(Guid, ct)`, `SubmitReviewAsync(Guid, ReviewDecision, ct)`, `EscalateReviewAsync(Guid, string escalatedTo, string reason, ct)`, `OverrideAsync(Guid, ...)`, `ConsumeApprovalAsync(Guid sessionId, string fingerprint, ct)` (the one path that appends `HumanApprovalConsumed`, so the attestation decorator sees the consume), `AttestPendingAsync(Guid, ct)` (choice 10), and the port `IReviewerAssignment` of choice 12) and `Abstractions/IHumanReviewQueue.cs` (`GetReviewAsync`, `GetPendingReviewsAsync(string? systemId, ct)`, `GetReviewsByReviewerAsync`, `GetReviewsBySystemAsync`, `GetOverridesBySystemAsync`; derived expiry from `TimeProvider`).
2. `Services/DefaultHumanOversightWorkflow.cs` (over `IHumanOversightService` of #847, `IRequestContextAccessor`, `AIActTenantScope`, `TimeProvider`, `ILogger`): the reviewer binding of choice 8, the hash computation of choice 7, the system check through `IAISystemService`; a store `Left` is returned unchanged; cancellation is rethrown.
3. `Services/MartenHumanReviewQueue.cs` (over `IReadModelRepository<HumanOversightReadModel>`, tenant scoped, paged).
4. `HumanOversightOptions.cs` (default deadline, `ApprovalValidity`, page size, `AllowSelfReview`; no tenant option: `AIActOptions.RequireTenantContext` of #845 is reused; `RequireAttestedApproval` is added in PR-6 together with the gate rule it controls, so no option exists that the code ignores and no approval passes unattested through an option that does nothing) and `HumanOversightOptionsValidator.cs`; its guard target is 15 (the constructor and `Validate` checks). `IHumanReviewHealthProbe` (internal, `CountOverdueAsync(ct)`) and its implementation in `MartenHumanReviewQueue.cs` also land here, so PR-5 only consumes it (PR-4 is 15 files by name, as the Summary table says: 4 interfaces including `IReviewerAssignment`, the workflow and queue services, options, validator, 3 unit test files, 2 guard test files, `PublicAPI`, manifest).
5. Unit and guard tests; `PublicAPI`, manifest rows.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Encina issue #839, plan docs/plans/aiact-human-oversight-implementation-plan-839.md, Phase 4 (choices 2, 7, 8, 9).
TASK: Implement the workflow and the queue with their interfaces, options and tests.
KEY RULES: the reviewer must equal the authenticated caller and the assigned person (no identity is Unauthenticated, a mismatch Forbidden); a missing tenant in a multi-tenant host denies; the raw output is hashed and dropped; public constructors take public types and guard arguments; IOptions<T>; time through TimeProvider; unit tests mock IHumanOversightService and IReadModelRepository.
REFERENCE FILES: src/Encina.Compliance.Consent/Services/DefaultConsentService.cs, src/Encina/Identity/RequestContextIdentityExtensions.cs, docs/plans/aiact-marten-event-sourcing-implementation-plan-847.md
```

</details>

### Phase 5: The gate, registration and health check (PR-5)

<details>
<summary>Tasks</summary>

1. `Gate/HumanOversightGate.cs` (`IHumanOversightGate`): with no authenticated identity (`RequestContext.UserId` null or blank) it denies first with `aiact.human_review_unauthenticated` (`Unauthenticated`, R6) before it opens or consumes a session, so a null principal never equals a null principal; then, with no session id, asks `IReviewerAssignment` for the reviewer (none registered: `aiact.human_oversight_not_configured`), opens a review through `IHumanOversightWorkflow.RequestReviewAsync` with the fingerprint, the requesting principal and the output hash (choices 4 and 12) and returns `aiact.human_review_pending` with the session id in the error details; with an id, loads the session (tenant scoped) and returns pending, rejected, expired, binding mismatch or consumed as the matching code, or consumes the approval through `IHumanOversightWorkflow.ConsumeApprovalAsync` (append with the expected version before the request proceeds; a failed append denies) and returns `Unit`. The unattested rule needs the receipt of PR-3's read model field and the decorator of PR-6, so PR-5 returns a gate without the unattested outcome and PR-6 adds it (the outcome `aiact.human_review_unattested`, when a provider is registered and `RequireAttestedApproval` is true). Between PR-5 and PR-6 a registered attestation provider is not consulted by the gate; nothing is released between the two (the family is unreleased pre-1.0 and PR-5 and PR-6 ship in the same release), which is stated in the PR-5 brief.
2. `ServiceCollectionExtensions.cs` (`AddEncinaAIActHumanOversight(this IServiceCollection, Action<HumanOversightOptions>? configure = null)`): options, validator, workflow, queue, gate, `TimeProvider`, `AIActTenantScope` (`TryAdd`); the Marten registrations of the aggregate and read model come from `AddEncinaAIAct` of #847 (one call there registers them), so this method requires and checks `IHumanOversightService` at build time with a DI test.
3. `Health/HumanOversightHealthCheck.cs` (queue readable; reports the number of overdue pending reviews as `Degraded`). The probe has no ambient tenant, so it uses a cross-tenant count path, `IHumanReviewHealthProbe.CountOverdueAsync(ct)` (created in PR-4), an internal interface implemented by the queue service and resolved only by the health check (not on the public, tenant-scoped `IHumanReviewQueue`); an operational aggregate that returns one number and no row; it is the only unscoped read, documented and tested.
4. Observability (Phase 8) and the DI test with `ValidateOnBuild` and `ValidateScopes` in both registration orders.
5. Files of PR-5 (13): `HumanOversightGate.cs`, `ServiceCollectionExtensions.cs`, `HumanOversightHealthCheck.cs`, `HumanOversightDiagnostics.cs`, `HumanOversightLogMessages.cs`, four test files (gate unit, gate guard, DI, health), `EncinaEventIdAllocationTests.cs` (modified), `docs/engineering/eventid-block-registry.md` (the claims row of the 53078-53091 slice), `PublicAPI.Unshipped.txt` of the package, the manifest (13 by name; the probe interface and the queue change are PR-4's); the range `ComplianceAIActExtended` (53050-53149) is registered in `EventIdRanges.cs` and the core `PublicAPI.Unshipped.txt` by whichever plan of the family lands first (two more files in that PR, 15 at most).

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Encina issue #839, plan docs/plans/aiact-human-oversight-implementation-plan-839.md, Phase 5 (choices 4 and 5). Phases 1 to 4 are merged.
TASK: Implement the gate, the registration and the health check with tests.
KEY RULES: the approval is consumed before nextStep and a failed consume denies; a missing session service or a store failure denies in Block mode; IOptions<T>; TimeProvider; distinct service type per TryAddEnumerable; the DI test uses ValidateOnBuild and ValidateScopes; cancellation is rethrown, never a Left.
REFERENCE FILES: src/Encina.Compliance.AIAct/ServiceCollectionExtensions.cs, src/Encina.Compliance.AIAct/Health/AIActHealthCheck.cs, src/Encina.Compliance.AIAct/AIActCompliancePipelineBehavior.cs
```

</details>

### Phase 6: Cross-cutting integration (inside PR-5 to PR-8)

<details>
<summary>Tasks</summary>

1. Attestation (PR-6, choice 10): `Attestation/AttestingHumanOversightWorkflow.cs` wraps `IHumanOversightWorkflow` without a decorator library (Microsoft DI has none) and without caring about registration order: `AddEncinaAIActHumanOversight` registers `DefaultHumanOversightWorkflow` as itself and `IHumanOversightWorkflow` as the scoped `AttestingHumanOversightWorkflow`, which takes the concrete inner workflow and `IServiceProvider` and resolves the optional `IAuditAttestationProvider` at call time with `GetService` (null passes straight through), so a provider registered before or after the extension is found; the DI test of PR-5 is extended in PR-6 to build the provider in both orders and with no provider (`ValidateOnBuild`, `ValidateScopes`); one record id per attested fact (the session id and the event stream version), the `AuditRecord` carries the decision, the output hashes, the SHA-256 of the rationale, the opaque actor id and the tenant, never the rationale text or the raw output; `AttestPendingAsync` re-attests facts without a receipt; the gate rule `RequireAttestedApproval`; add the project reference to `Encina.Compliance.Attestation`.
2. Evidence adapters (PR-8): `Evidence/HumanOversightEvidenceSource.cs` for the port of #844 (Art. 14: `Met` when the system has recorded reviews and none is overdue; a failed read is a `Left`, never `Met`) and the adapter for #840's port (Annex IV point 2(e), human oversight measures).
3. Record-keeping (#842): the oversight events are `INotification`s, so #842's recorder can log them; nothing is built here.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Encina issue #839, plan docs/plans/aiact-human-oversight-implementation-plan-839.md, Phase 6. PR-8 needs the ports of #844 and #840 on main; if missing, stop and report.
TASK: Write the attestation decorator and the evidence adapters with tests.
KEY RULES: a failed attestation returns the provider's Left and the decision stays recorded; one record id per attested fact (providers return the stored receipt for a repeated id whatever the content, so a shared id would skip the override); no rationale text or raw output in the AuditRecord; a failed read is never "met"; distinct service type per TryAddEnumerable.
REFERENCE FILES: src/Encina.Compliance.Attestation/Abstractions/IAuditAttestationProvider.cs, src/Encina.Compliance.Attestation/Model/AuditRecord.cs
```

</details>

### Phase 7: Configuration and DI details

<details>
<summary>Tasks</summary>

1. The registration of Phase 5, extended by PR-6 (decorator and `RequireAttestedApproval`), is the whole of the configuration surface; the options are `HumanOversightOptions` (default deadline, `ApprovalValidity`, page size, `AllowSelfReview`, and from PR-6 `RequireAttestedApproval`), validated at start; the tenant option is `AIActOptions.RequireTenantContext` (#845).
2. `AIActOptions.EnforcementMode` stays the one switch of the gate; no second enable flag is added (pay-for-what-you-use is the registration call).

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: Encina issue #839, plan docs/plans/aiact-human-oversight-implementation-plan-839.md, Phase 7.
TASK: Verify that the registration of Phase 5 resolves every dependency it adds and that options validation fails at start for a bad deadline or page size; add what is missing to the PR that owns it.
KEY RULES: no new public method name next to AddEncinaAIActHumanOversight; registration completeness proven by the DI test.
REFERENCE FILES: src/Encina.Compliance.AIAct/AIActOptionsValidator.cs
```

</details>

### Phase 8: Observability (PR-5)

<details>
<summary>Tasks</summary>

1. `Diagnostics/HumanOversightDiagnostics.cs`: `ActivitySource` and `Meter` named `Encina.Compliance.AIAct.HumanOversight`; counters `aiact.human_review.requested`, `aiact.human_review.decisions` (by decision), `aiact.human_review.gate_denied` (by reason); tenant tag only with multi-tenancy (ADR-054 D4); no reviewer id, system name or hash in a tag.
2. `Diagnostics/HumanOversightLogMessages.cs` (`[LoggerMessage]`): 14 events packed without gaps: review requested, decision recorded, escalated, overridden, approval consumed, gate allowed, gate denied pending, rejected, expired, consumed, gate warned (Warn mode), attestation failed, tenant required, store failure. EventIds: 53078-53091 (14 ids) of the new block `ComplianceAIActExtended` (53050-53149, Security and compliance area), assigned by the orchestrator and checked free; this PR adds its claims row to `docs/engineering/eventid-block-registry.md` and the architecture-test map row (the block itself is registered by the first plan of the family to land).

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT: Encina issue #839, plan docs/plans/aiact-human-oversight-implementation-plan-839.md, Phase 8. The ids are 53078-53091 of ComplianceAIActExtended (53050-53149); never use another id.
TASK: Add the diagnostics, the log messages and the architecture-test map entry.
KEY RULES: ADR-021 (registered range, packed ids, XML line naming the range); ADR-054; error code or exception type only, exceptions through ForLogging(); no reviewer identifier in a tag or a message; run the EventId architecture tests.
REFERENCE FILES: src/Encina.Compliance.AIAct/Diagnostics/AIActDiagnostics.cs, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

### Phase 9: Testing (PR-7)

<details>
<summary>Tasks</summary>

1. Integration (`tests/Encina.IntegrationTests/Compliance/AIAct/HumanOversight/`, `[Collection(MartenCollection.Name)]`): request, assign, approve, gate allows once and denies the second use, reject, escalate, override, expired review denied, two tenants isolated, a missing tenant denied, replay equals the projection.
2. Contract (`tests/Encina.ContractTests/Compliance/AIAct/HumanOversight/`): the gate over each outcome returns the documented code and category; the workflow binds the reviewer; the queue distinguishes not found from a store failure.
3. Property (`tests/Encina.PropertyTests/Compliance/AIAct/HumanOversight/`): the output hash is deterministic and differs for any change of model id, version or payload; no sequence of workflow commands approves a rejected review or consumes an approval twice.
4. Two justification `.md` files (load and benchmark: human-rate operation, no hot path); test-project references and manifest targets.

</details>

<details>
<summary>Prompt for AI Agents — Phase 9</summary>

```text
CONTEXT: Encina issue #839, plan docs/plans/aiact-human-oversight-implementation-plan-839.md, Phase 9.
TASK: Write the integration, contract and property tests and the justification files.
KEY RULES: collection fixtures only; tests execute real package code; FakeTimeProvider, never Thread.Sleep; Shouldly through Encina.Testing.Shouldly; assert codes and categories, never messages.
REFERENCE FILES: tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs, tests/Encina.IntegrationTests/Compliance/Consent/, tests/Encina.ContractTests/Compliance/
```

</details>

### Phase 10: Documentation and finalization (PR-9)

<details>
<summary>Tasks</summary>

1. XML docs with examples; `docs-writer`: package `README.md`, `docs/features/aiact-human-oversight.md` (how the gate, the session id and the single-use approval work), `docs/INVENTORY.md` rows (the family ADR number is assigned when its pull request opens, owned by the #838 plan).
2. `changelog.d/839-aiact-human-oversight.added.md` through `mechanical-fixer`.
3. Verification: `dotnet build --configuration Release` with zero warnings, the five test flags, per-flag measurement, `coverage-report.cs --check-justifications`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 10</summary>

```text
CONTEXT: Encina issue #839, plan docs/plans/aiact-human-oversight-implementation-plan-839.md, Phase 10.
TASK: XML docs, hand pages to docs-writer and the fragment to mechanical-fixer, run the verification commands.
KEY RULES: documentation never types coverage figures by hand (covref markers); no client application is named; English only; state the Annex III and Annex I dates.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, docs/features/, changelog.d/README.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Relevance |
|--------|-----------|
| Regulation (EU) 2024/1689 Art. 14(1)-(5) | Design for effective oversight (1), measures (3), the abilities of the assigned persons (4)(a)-(e) |
| Art. 26(2), Art. 12, Art. 43 | Deployer assigns competent persons, per-use logs, conformity evidence |
| Reg. (EU) 2026/1744, SPEC-002 section 3.2 | Annex III obligations from 2 Dec 2027, Annex I from 2 Aug 2028 |
| GDPR Art. 5(1)(c) | Hashes instead of outputs (choice 6) |
| ADR-019, ADR-027, ADR-021, ADR-054, ADR-062 | Marten, EventIds, telemetry, error categories (`FailedPrecondition` with HTTP 409 per #3420 D4) |
| SPEC-002 DEC-006 | Gates fail closed |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `AIActCompliancePipelineBehavior`, `AIActErrors`, `RequireHumanOversightAttribute` | `src/Encina.Compliance.AIAct/` | The call site and the vocabulary of the gate |
| `HumanOversightAggregate`, `IHumanOversightService`, `IAISystemService` (#847) | core | The persisted session this plan extends |
| `IAuditAttestationProvider`, `AuditRecord` | `src/Encina.Compliance.Attestation/` | Optional tamper evidence |
| `RequestContextIdentityExtensions.UserId`, `IRequestContextAccessor` | `src/Encina/Identity/`, `src/Encina/Abstractions/` | The authenticated reviewer |
| `AIActTenantScope` (#836), `MultiTenancyMarker` | core | Tenant gate |
| `AggregateBase`, `AddAggregateRepository<T>`, `AddProjection<,>`, `MartenCollection` | `src/Encina.DomainModeling/`, `src/Encina.Marten/`, `tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs:112` | Aggregate, registration, integration collection |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Compliance.AIAct.HumanOversight` | 53078-53091 (14 ids) | New block `ComplianceAIActExtended` = (53050, 53149) in the Security and compliance zone, decided by the orchestrator and grep-verified free; #836 holds 53050-53063, #837 53064-53077, #844 53092-53103, #1965 53104-53109. `ComplianceAIAct` 9500-9599 is fully claimed and nothing below 10000 is assignable. This plan's PR-5 adds its claims row to `docs/engineering/eventid-block-registry.md` |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production, package | 25 | csproj, 2 `PublicAPI`, 5 records and enums, hasher, errors, 4 interfaces (workflow, queue, assignment, health probe), 2 services, options, validator, gate, registration, health check, diagnostics, log messages, attestation decorator, evidence source |
| Production, core | 8 | gate interface, marker, pipeline behavior, errors, events, aggregate, read model, projection |
| Tests | 24 | unit (10), guard (4), contract (1), property (2), integration (2), 2 justification `.md`, DI test, health test, architecture map |
| Manifests, solution, csproj edits | 9 | package manifest, core manifest rows, `Encina.slnx`, five test-project references, attestation reference |
| Documentation and changelog | 4 | README, feature page, INVENTORY rows, fragment |

Per-file coverage targets (new files; no row exists on `origin/main` for new files; for the modified core files the targets are the existing rows of `Encina.Compliance.AIAct.json` after #847 and are not lowered: the PR reads the row it finds and states it; each target is set by the PR that adds its tests):

| File | Unit | Guard | Contract | Integration | Justification |
|------|------|-------|----------|-------------|---------------|
| `OutputHasher.cs` (PR-2) | 100 | 0 | 0 | 0 | Known vectors and rejection cases; internal static with no reference-type argument check beyond the string checks the unit tests assert |
| `Gate/HumanOversightGate.cs` (PR-5 unit and guard sets unit 85, PR-6 adds the unattested cases and raises unit to 90; PR-7 contract and integration) | 90 | 30 | 45 | 55 | Mocks drive pending, rejected, expired, unattested (PR-6), consumed, binding mismatch, store failure and tenant denial; the contract class asserts each code and category; integration proves single use, approval A on request B and spending by another user denied, and a concurrent consume on PostgreSQL |
| `Services/DefaultHumanOversightWorkflow.cs` (PR-4, PR-7) | 90 | 40 | 45 | 55 | Reviewer binding, hash, system check, `Left` pass-through by mocks; contract and integration as for the gate |
| `Services/MartenHumanReviewQueue.cs` (PR-4, PR-7) | 85 | 40 | 40 | 50 | Paging, tenant scope, derived expiry with a fake clock; integration reads real rows |
| `Attestation/AttestingHumanOversightWorkflow.cs` (PR-6 unit and guard, PR-7 contract) | 90 | 40 | 40 | 0 | Decorator over a fake provider (success, failure, repeat); the contract class of PR-7 runs the workflow contract over the decorated workflow (it implements an Encina-owned interface, so a 0 would be rejected by `--check-zeros`) |
| `Aggregates/HumanOversightAggregate.cs` (PR-3, modified) | 95 | 40 | 40 | 55 | New consume and assignment transitions, one test per row; integration replays real streams |
| `HumanOversightOptionsValidator.cs` (PR-4) | 100 | 15 | 0 | 0 | Table of bounds; the guard test reaches the constructor and `Validate` null checks |
| `ServiceCollectionExtensions.cs` (PR-5) | 90 | 20 | 0 | 0 | DI test in both orders; guard reaches the null check and the valid-services case |
| `Health/HumanOversightHealthCheck.cs` (PR-5) | 95 | 20 | 0 | 0 | Healthy, degraded and unhealthy paths with mocks |

Implementers of changed interfaces: `IHumanOversightGate` and `IHumanReviewedRequest` are new (no implementer today); the changed events, aggregate and read model have no implementer outside #847's own tests, which PR-3 updates. `new HumanOversightAggregate` sites are the services and tests. The CRAP of each added method is at most 10: the gate is one small method per outcome.

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina (pre-1.0, .NET 10, C# 14). Issue #839: Encina.Compliance.AIAct.HumanOversight enforces EU AI Act Art. 14 on top of the oversight aggregate and IHumanOversightService of #847: a core gate hook and marker, a new package with the review workflow, the queue, the gate, output hashes and optional attestation (#803). Marten event sourcing, no in-memory store (AGENTS.md section 3).

IMPLEMENTATION OVERVIEW: (1) core gate hook, marker, errors, pipeline call; (2) package skeleton, records, hasher, errors; (3) extended events, aggregate, read model; (4) workflow and queue; (5) gate, registration, health check, diagnostics; (6) attestation decorator and evidence adapters; (7) integration, contract and property tests; (8) documentation.

KEY PATTERNS: fail closed in Block mode (no gate, store failure, missing tenant, missing identity all deny); one approval allows one execution; the reviewer equals the authenticated caller; only hashes of AI outputs are stored; ADR-062 category on every code; store Left passes through unchanged; cancellation rethrown, never a Left; random GUID session ids; no EncinaError.Message in logs; unit tests mock IHumanOversightService, integration tests use MartenCollection; documentation to docs-writer, fragments, manifests and PublicAPI lines to mechanical-fixer.

REFERENCE FILES: docs/plans/aiact-marten-event-sourcing-implementation-plan-847.md, docs/plans/aiact-record-keeping-implementation-plan-842.md, src/Encina.Compliance.AIAct/AIActCompliancePipelineBehavior.cs, src/Encina.Compliance.Attestation/Abstractions/IAuditAttestationProvider.cs, docs/architecture/adr/062-error-category-contract.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | The gate reads the live session; a cached "approved" would let a consumed or expired approval pass; the issue's pending-count cache is not built |
| 2 | OpenTelemetry | ✅ | Phase 8: counters by decision and denial reason; tenant tag only with multi-tenancy (ADR-054 D4) |
| 3 | Structured Logging | ✅ | Phase 8: 14 `[LoggerMessage]` events, ids 53078-53091 |
| 4 | Health Checks | ✅ | Phase 5: queue readable, overdue pending reviews reported as `Degraded` |
| 5 | Validation | ✅ | Guards, options validator, `aiact.human_review_invalid_input`, mandatory rationale, percent-encoded model id and version (choice 7) |
| 6 | Resilience | ⏭️ | The Marten calls are decorated opt-in by `AddEncinaMartenResilience()` (#764) because the aggregate and read model use the closed registrations; the attestation call has the provider's own policy |
| 7 | Distributed Locks | ❌ | Optimistic concurrency on the session stream decides two reviewers racing on one review; the lock the issue deferred is only needed by choice 9 option B |
| 8 | Transactions | ❌ | One aggregate save per state change; the consume is appended before the request proceeds and is not part of a cross-aggregate transaction |
| 9 | Idempotency | ✅ | An approval is single use (`HumanApprovalConsumed`, bound to a fingerprint and the requester); attestation has one record id per fact; a retried create reuses the id chosen before the call |
| 10 | Multi-Tenancy | ✅ | Choice 11; no tenant-qualified id is built, so the reserved `default` segment does not apply |
| 11 | Module Isolation | ⏭️ | `ModuleId` is stamped by #847; module-scoped review queues are #846 (open, to be confirmed when briefed) |
| 12 | Audit Trail | ✅ | The event stream is the audit trail and the decisions are attestable (choice 10); no `OperationAuditEntry` is written |

---

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|--------------|-------|--------|
| #847 AIAct on Marten | Open, plan on `main` | PR-1, PR-2 (through PR-1's `AiOutputEvidence`), PR-3, PR-4 and PR-5 need its pipeline rewiring, aggregate and service |
| #836 PR-4 (`AIActTenantScope`) | Plan in open PR #4678, not on `main` | PR-4 and later |
| #803 attestation | Closed, on `main` | PR-6 |
| #844 PR-1, #840 | #844's plan is open PR #4681 (not on `main`); #840's plan is on `main`, issue open | PR-8 only |
| #764 and the resilience foundation | Plans on `main` | Opt-in; nothing waits |
| #846 module scoping | Open | Not needed by this plan |
| Event ids 53078-53091 | Assigned by the orchestrator; the block is registered by the first plan of the family to land | PR-5 |
| Amendment of the #847 plan | Its Phase 3 still says aggregate commands throw `InvalidOperationException`, against ADR-053 (accepted 2026-10-22) | Amendment posted on #847 (open): https://github.com/dlrivada/Encina/issues/847#issuecomment-7318600691; this plan follows ADR-053 |

---

## Next Steps

1. Commit this plan, open its pull request and link it from #839.
2. When #839 is picked up, re-check the choices against today's code and #847's state, then ask the maintainer the Dilemmas (choices 1, 2, 4, 6, 7, 8, 9, 10, 11, 12 and 13; choice 11 is asked once for the family).
3. Brief PR-1 after #847 (its pipeline rewiring and the oversight aggregate), then PR-2 (it uses PR-1's `AiOutputEvidence` and so depends on #847 through it), then PR-3 to PR-5 after #836 PR-4, then PR-6 to PR-9.
