# Implementation Plan: Audit events for denied tenant-boundary checks (tenant gate, validation, ownership and the messaging dispatch guard)

> **Issue**: [#4997](https://github.com/dlrivada/Encina/issues/4997)
> **Type**: Feature (follow-up of the multi-tenancy family: the plans of #346, #338, #304, #125 and #385 defer their "Audit Trail" row to this issue)
> **Complexity**: Medium (3 phases of code, 1 wiring phase, 1 testing and documentation phase, 6 worker pull requests)
> **Estimated Scope**: 7 new production files, ~14 edited production files, ~23 test files, ~12 metadata and documentation files (see the Estimated File Count table)
> **Related plans** (cited by issue number): #346 (the tenant gate), #338 (existence and status of the tenant), #304 (ownership validation), #125 (messaging dispatch guard), #385 (EF filter and the security guide), #798 (audit and ABAC tenant scoping), #1257 (shared tenant-scope primitive), #3748 (audited platform-operator path), #2676 (tenant telemetry helper)

---

## Summary

#4997 asks for one audit event each time a tenant-boundary control refuses an operation: the tenant gate (#346), the tenant existence and status validation (#338), the ownership validation (#304) and the messaging dispatch guard (#125). The four plans are merged and each one counts and logs its denial and defers the audit event here, because `Encina.Tenancy` and `Encina.Messaging` do not depend on `Encina.Security.Audit` (`IOperationAuditStore`). This plan adds **one small contract in the core assembly, a shared failure-handling helper, an adapter over the existing `IOperationAuditStore`, and the calls from the four controls**, so no control depends on a storage package.

**State of the code on `84323ad86` (current `origin/main`; the cited files were read on it).**

| Piece | State | Evidence |
|-------|-------|----------|
| The four controls (`TenantGatePipelineBehavior`, `TenantValidationPipelineBehavior`, `TenantOwnershipPipelineBehavior`, `TenantDispatchGuard`) | **Planned, not in `src/`**: a grep of `src/` for the four class names and for `ITenantScopeResolver` finds nothing | `docs/plans/tenant-pipeline-gate-implementation-plan-346.md`, `tenant-validation-behavior-implementation-plan-338.md`, `tenant-ownership-validation-implementation-plan-304.md`, `tenant-dispatch-guard-implementation-plan-125.md` |
| `IOperationAuditStore.RecordAsync(OperationAuditEntry, CancellationToken)` returning `ValueTask<Either<EncinaError, Unit>>` | Done; 3 ADO.NET, 3 Dapper, 3 EF Core, MongoDB, Marten and in-memory implementations | `src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs`; `Auditing/OperationAuditStoreADO.cs` (3 packages), `OperationAuditStoreDapper.cs` (3), `OperationAuditStoreEF.cs`, `OperationAuditStoreMongoDB.cs`, `src/Encina.Audit.Marten/MartenOperationAuditStore.cs`, `InMemoryOperationAuditStore.cs` |
| `AuditOutcome.Denied` | Done | `src/Encina.Security.Audit/AuditOutcome.cs` |
| An audit contract that `Encina.Tenancy` and `Encina.Messaging` can call | **Missing: this plan** | `Encina.Tenancy.csproj` references `Encina` and `Encina.Messaging`; `Encina.Messaging.csproj` references `Encina`; `Encina.Security.Audit.csproj` references `Encina`, `Encina.DomainModeling` and `Encina.Messaging`, and neither Tenancy nor Messaging references it |
| Audit of denied requests today | Only `AuditPipelineBehavior<,>` writes a generic entry for a command that returns `Left` (outcome `Failure`, the error code in `ErrorMessage`); queries are audited only when included, and `Publish` and the messaging processors run no pipeline | `src/Encina.Security.Audit/AuditPipelineBehavior.cs:127-138`, `:158-195`, `:209-232` |
| Tenant stored on every audit row | Done (`OperationAuditEntry.TenantId`, filtered in every store's `QueryAsync`); the write and read gate is #798 | `src/Encina.Security.Audit/OperationAuditEntry.cs`, `docs/plans/audit-abac-multitenancy-implementation-plan-798.md` |

**What is missing, by reading the code.** A refused request leaves a counter increment and a log line, both without actor, time or correlation, and neither queryable by an auditor ("which requests were refused for crossing a tenant boundary, for which actor and when"). GDPR Art. 5(2) accountability and SPEC-002 REQ-061 / AC-043 (no operation of tenant A reaches a record of tenant B) are served by recording each refused crossing; the specification does not itself require a denial event, and the issue says so.

**Scope.** `ITenantBoundaryAuditSink`, `TenantBoundaryDenial` and `TenantBoundaryControl` in the core assembly; the failure-handling helper `TenantBoundaryAuditExtensions.TryRecordDeniedAsync`; one counter and two log messages in a new EventId range; the adapter `OperationAuditTenantBoundarySink` over `IOperationAuditStore` and its registration; the calls from the three Tenancy behaviors (and their stream twins) and the dispatch guard; tests of every type the issue lists; documentation. **Out of scope**: the four controls themselves (their plans), the audit store gate of #798, the audited platform-operator path (#3748), durable retry of a failed audit write (follow-up issue #5009), a per-tenant retention of audit rows (#798's follow-up).

**Dilemma D15:** the adapter bounds its audit write so a hung store cannot hold a refusal; the default (1 second recommended), the option names `TenantBoundaryAuditTimeout` and `TenantBoundaryAuditMaxOutstandingWrites` (the limit on abandoned writes, 64 recommended), whether expiry cancels the store, the distinct codes `audit.write_limit_reached` and `audit.write_timed_out` and the fact that a timed-out write may still persist are the maintainer's decision (Design Choice 15). The other open Dilemmas are Design Choices 1 to 5, 13 and 14.

**Affected packages**: `Encina` (core contract, helper, counter, log, EventId range), `Encina.Security.Audit` (adapter and registration, subject to Design Choices 1 and 3), `Encina.Tenancy` (the three behaviors and their stream twins call the helper), `Encina.Messaging` (the dispatch guard calls the helper). **Provider category**: Database (10), through the existing `IOperationAuditStore`; no new store and no provider-specific code, so the adapter is proven on all 10 providers by integration tests rather than re-implemented (see the Provider Matrix in Phase 4).

---

## Design Choices

<details>
<summary><strong>1. Where the adapter lives (Dilemma D1 of the issue)</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) In `Encina.Security.Audit`, which references only the core assembly that defines the sink interface (no reference to `Encina.Tenancy`)** | The sink works with whichever audit store the host registered; tenancy users take no audit dependency (pay-for-what-you-use); the core gains one public interface; `Encina.Messaging` is not touched by a package it does not reference | The adapter is a tenancy concept inside the audit package (the package learns the word "tenant boundary") |
| **B) In `Encina.Tenancy`, which would reference `Encina.Security.Audit`** | One place for the tenancy audit logic | Every tenancy user takes an audit dependency; `Encina.Security.Audit` references `Encina.Messaging`, as `Encina.Tenancy` does, so there is no cycle, but the dispatch guard in `Encina.Messaging` still needs the interface from the core, so B gains nothing for it |

### Chosen Option: **A — The adapter lives in `Encina.Security.Audit`** (recommended, pending the maintainer)

### Rationale

- A wins on the issue's own principle (a host that uses tenancy without audit must not take an audit dependency); B wins if the maintainer wants tenancy and audit always installed together, in which case the same adapter class moves to `Encina.Tenancy` and `Encina.Tenancy.csproj` gains one `ProjectReference`; no other file in this plan changes, because the controls depend only on the core interface.

</details>

<details>
<summary><strong>2. What the record holds about the tenant (Dilemma D2 of the issue)</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The tenant id of the request context on every record, verified or not** | The audit is queryable per tenant for every control; a suspended tenant's own auditor sees the attempts made under its id | It writes a client-supplied value: a probe with random tenant ids creates audit rows under attacker-chosen partitions (unbounded cardinality in the tenant index `IX_OperationAuditEntries_TenantId`); the audit row of a refused id is stored under a partition no real tenant owns |
| **B) The tenant id only when a previous control verified it: `null` for the gate, the validation and the dispatch guard, the context tenant for the ownership check only (the issue's recommendation, with the dispatch guard added on the evidence below)** | Nothing client-supplied is recorded; the ownership check runs after the gate (Order 5) and the validation (Order 6), so its tenant is verified | A refused unknown or suspended tenant leaves a row with no tenant (readable only through the operator path under #798); an auditor cannot query "attempts against tenant X" |
| **C) Never record a tenant** | Simplest; no partition question at all | The rows cannot be filtered per tenant even where the tenant is verified; a tenant cannot see the refusals of its own users |

### Chosen Option: **B — Only a tenant a previous control verified** (recommended, pending the maintainer)

### Rationale

- The field is `TenantBoundaryDenial.TenantId`; each control states in its call which value it passes (Phase 5), so the decision lives in the four call sites and the contract is unchanged by the answer. A wins for deployments where per-tenant audit of probes against a known suspended tenant matters more than partition hygiene; C wins where the audit store has no tenant index and the host wants nothing client-supplied in storage at all.
- The dispatch guard records no tenant under B because no code in `Encina.Messaging` checks the restored tenant: the guard compares it with the row tenant only, tenant validation is opt-in (`TenancyOptions.ValidateTenantOnRequest` defaults to `false`, `src/Encina.Tenancy/Configuration/TenancyOptions.cs:118`), and an outbox row takes the ambient tenant at save time when `AutoAssignTenantId` is set (default `true`, `src/Encina.Messaging/Tenancy/TenancyMessagingOptions.cs:31`), so a row can carry an unchecked tenant into dispatch. The message type, `Pattern` and correlation id identify the refused message; under option A the guard would record the restored tenant.
- B depends on #798. Its write gate resolves the tenant with `ResolveWrite(entry.TenantId, allowTenantless: true)` and stamps the ambient tenant on the entry, so the ambient tenant wins over the `null` this plan passes. For the gate (no ambient tenant) the row stays tenantless, but for `tenant_not_found` and `tenant_suspended` the ambient tenant is the client-supplied id being refused, and the stamp would write it back, defeating B. The dispatch guard has the same problem: the restored ambient tenant exists in the processor (and flows into the sink's pool thread), so once #798 lands its `null` is overwritten by exactly the unchecked tenant Design Choice 2 B keeps out of the record. Under #798 option A of its Design Choice 6 every tenantless gate row also increments its untenanted-writes counter and logs its warning, and under its option B the write fails `tenant_required` and goes through the audit-failure path of Design Choice 8. Making B hold for the validation control therefore needs one of: the sink writing through the audited operator or system path of #3748 and #3271, an explicit caller-asserted "no tenant" opt-out in #798's gate, or restating B as achievable only for the gate. The maintainer's answers to #798 Design Choice 6 and to this choice are read together when work starts.

</details>

<details>
<summary><strong>3. How the adapter is switched on (Dilemma)</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `AddEncinaAudit` registers the adapter with `TryAddSingleton<ITenantBoundaryAuditSink, ...>()`** | A host that registered operation audit gets denial audit with no extra call to forget; nothing is audited that the host did not already choose to audit; the controls resolve it as an optional dependency | A host that audits commands but does not want a denial stream gets one when it also uses tenancy; the opt-out is to register its own sink first (TryAdd) |
| **B) A separate `AddEncinaTenantBoundaryAudit()` extension** | Explicit; one extra opt-in per host | Compliance-relevant evidence silently missing when the call is forgotten; one more registration to document and test |

### Chosen Option: **A — Registered by `AddEncinaAudit`** (recommended, pending the maintainer)

### Rationale

- A wins on fail-closed defaults for a compliance control (the evidence is on whenever the audit module is); B wins where denial volume must stay out of the audit store unless asked for. The sink stays optional per host in both: without `AddEncinaAudit` and without a custom sink no sink resolves and the controls deny exactly as before (Design Choice 6).

</details>

<details>
<summary><strong>4. Relation to the generic entry of `AuditPipelineBehavior`</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Both entries: the generic one that `AuditPipelineBehavior` writes for an audited command that returned `Left` (its outcome comes from `MapErrorToOutcome`, which reads the error message text, so it may be `Denied` or `Failure`; the code goes in `ErrorMessage`) and the boundary entry (action `TenantBoundaryDenied`, outcome `Denied`), sharing the correlation id** | Covers the cases the behavior does not (queries not included, `Publish`, the messaging processors); a query by action `TenantBoundaryDenied` finds only boundary refusals; no coupling between the two packages | A denied audited command produces two rows |
| **B) Suppress the boundary entry for a request the audit behavior already records** | One row per denied command | The sink must learn the behavior's private `ShouldAudit` cache and options; the saved row is the less specific one; queries and messaging stay covered only by the boundary entry, so the two paths diverge |
| **C) Drop the generic entry for tenancy codes and keep only the boundary entry** | One specific row | Changes `AuditPipelineBehavior` for one family of codes; its outcome mapping reads `error.Message` text today (`MapErrorToOutcome`), a separate defect this plan does not fix |

### Chosen Option: **A — Two distinct entries** (recommended, pending the maintainer)

### Rationale

- A wins on independence: the two rows answer two questions ("what did this command do" and "which boundary refused it") and join on `CorrelationId`; B or C win if the maintainer counts audit volume per denied command as the cost to avoid. Admission control (`PipelineStage.Admission`, outside `Audit` in `PipelineStage.cs`) is where a flood is stopped before it reaches either writer.

</details>

<details>
<summary><strong>5. How the messaging dispatch guard records, given that its `Check` is synchronous</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ITenantDispatchGuard.Check` stays a synchronous decision; each of the five call sites (outbox, scheduling, retry, inbox, saga) awaits `TryRecordDeniedAsync` when it gets a `Left`** | The guard keeps no logger-and-sink dependency and stays a pure function | Five call sites repeat the same three lines, and a sixth caller can forget them (the guard of #125 already holds a logger and a counter, so the dependency count is not the difference) |
| **B) The guard method becomes `ValueTask<Either<EncinaError, Unit>> CheckAsync(...)` and records the denial itself, reading correlation, actor and tenant from `IRequestContextAccessor`** | One place; the call sites only `await` the check; a database-style synchronous call of the audit store is impossible (`AGENTS.md` section 3: asynchronous with a `CancellationToken`) | Changes the public interface and the constructor planned by #125 (its code is not written; pre-1.0 allows it); the guard now needs the request-context accessor |
| **C) Keep `Check` and add a second method `RecordDeniedAsync` the callers invoke** | Both pure and async paths | The same forgetting risk as A, plus a larger interface |

### Chosen Option: **B — The guard gains `CheckAsync`, which records, and replaces `Check` through a three-step series (D2a to D2c)** (recommended, pending the maintainer)

### Rationale

- A synchronous `Check` cannot call the sink without blocking on a store call, which is forbidden, so the options differ only in who awaits. B wins on one place for the rule (the plan of #125 already puts the guard in one class so five patterns share it); A wins if the maintainer wants the guard to stay a pure synchronous decision reused where awaiting is unwanted. The change touches #125's `ITenantDispatchGuard` before its code exists, so it is one edit of an interface not yet written, listed in Prerequisites.

</details>

<details>
<summary><strong>6. The sink is optional per host and the denial never depends on it</strong></summary>

**Class:** Settled
**Settled by:** `AGENTS.md` section 1 (pay-for-what-you-use: every feature opt-in) and section 3 (compliance and security gates fail closed); the carried "Settled" entry of the issue's Alternatives Considered.
**Verified:** adversarial-reviewer 2026-12-09

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Controls take an optional `ITenantBoundaryAuditSink?` (default `null`); a denial is decided first, and recording is a step after it** | A host without audit pays nothing; the denial cannot be turned into a pass by an audit problem | `null` means no audit event; the host learns it only from the documentation |
| **B) A required sink, with a no-op default registered by `AddEncina`** | Controls never see `null` | A registered no-op hides the missing audit; code with no purpose beyond avoiding a null check (`AGENTS.md` section 3: every line serves a purpose) |

### Chosen Option: **A — Optional dependency, decide first, then record**

### Rationale

- Only A keeps both rules: nothing is added for hosts that do not audit, and the denial is decided before the sink is touched. The optional constructor parameter resolves in the container with the default when the type is unregistered, so a DI test with `ValidateOnBuild` and `ValidateScopes` covers both states (Phase 4).

</details>

<details>
<summary><strong>7. No message text and no tenant or resource value in a log or a counter</strong></summary>

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (`EncinaError.Message` never reaches logs, activity tags, health-check results or plaintext storage; record only the error code or the exception type); the carried "Settled" entry of the issue.
**Verified:** adversarial-reviewer 2026-12-09

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Logs and the counter carry the control and the error code or the exception type only (the request type name is on the audit row, not in the log messages); the audit row carries the error code in `ErrorMessage` (as `AuditPipelineBehavior` does) and never `EncinaError.Message`** | Complies; no tenant or resource value can leak through diagnostics | The row says which code, not why in words |
| **B) Record `EncinaError.Message` for a readable row** | Readable | A message can carry a tenant id or a resource id; forbidden by the rule above |

### Chosen Option: **A — Codes and type names only**

### Rationale

- Only A complies. The counter tag `control` takes one of four constants of `TenantBoundaryControl`, so its cardinality is bounded.

</details>

<details>
<summary><strong>8. The sink contract, the shared helper and what a failed audit write does</strong></summary>

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (Railway Oriented Programming: operations return `Either<EncinaError, T>`; errors are never swallowed in background infrastructure; a `Left` from a store fails or is visibly handled, never reports success; an exception passed to a logger goes through `ForLogging()`), [ADR-001](../architecture/adr/001-railway-oriented-programming.md) and [ADR-006](../architecture/adr/006-pure-rop-exception-handling.md), and the issue ("a failure to write the audit entry fails the denied operation visibly (it stays denied) and is logged by code; it is never swallowed and never turns a denial into a pass"); precedent `IOperationAuditStore.RecordAsync` returns `ValueTask<Either<EncinaError, Unit>>`; the write ignores the caller's cancellation and a failed write is only logged, following `src/Encina.Security.Audit/AuditPipelineBehavior.cs:236-241` and `:309` ("a cancelled request is still audited", the write runs with `CancellationToken.None`). The bound on the sink's own write (default, option name, what an expired write counts as) is Design Choice 15, not part of this entry.
**Verified:** adversarial-reviewer 2026-12-09

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ValueTask<Either<EncinaError, Unit>> RecordDeniedAsync(TenantBoundaryDenial, CancellationToken)`, and one extension `TryRecordDeniedAsync(this ITenantBoundaryAuditSink?, TenantBoundaryDenial, ILogger)` in the core that every control calls: it returns when the sink is `null`; on a `Left` it increments `encina.tenancy.boundary_audit.failed` (tag `control`) and logs the code (EventId 53300); on any exception it increments the same counter and logs the exception type through `ForLogging()` (53301); the write uses `CancellationToken.None`, as `AuditPipelineBehavior` does ("a cancelled request is still audited"), so an aborted probe is still recorded and the helper never throws; the control then returns its own denial unchanged** | The failure is visible, the denial stays a denial, four controls share one rule, the write is awaited (no fire-and-forget that would swallow the failure), and a client that aborts the connection cannot erase its own refusal | The helper does not cancel the write, so the bound is a duty of the sink: the adapter bounds its write with `OperationAuditOptions.TenantBoundaryAuditTimeout` (Phase 4 task 1, Design Choice 15) and a custom sink must do the same |
| **B) `ValueTask RecordDeniedAsync(...)` as in the issue's sketch; a failure is an exception each control must catch** | Matches the sketch | Exceptions as the failure channel contradicts ROP; four controls repeat a `try`/`catch` |
| **C) Fire and forget the write** | The denial path is not delayed | The failure is lost; forbidden by the rule above |

### Chosen Option: **A — Either-returning sink and one shared helper**

### Rationale

- The issue's sketch returns `ValueTask`; the plan changes it to `Either` because the rule and the store precedent require it, and says so here so the maintainer sees the difference. The helper holds all branching (null sink, `Left`, exception) so each control stays at one extra line and CRAP stays low. A denied operation never becomes a pass: the helper has no return value that a control could read as permission.

</details>

<details>
<summary><strong>9. One audit entry per denial</strong></summary>

**Class:** Settled
**Settled by:** acceptance criterion 1 of #4997 ("a denied gate, validation, ownership check and dispatch guard each produce one audit event when a sink is registered").
**Verified:** adversarial-reviewer 2026-12-09

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One entry per denial, per attempt (a message that #125 retries is refused and audited once per attempt)** | Each refused attempt has its actor, time and correlation id; matches the criterion | The number of rows follows the number of refusals; whether that volume needs a bound is Design Choice 13 |
| **B) One entry per denied message however many times it is retried** | Fewer rows for retried messages | Needs a dedup key and shared state; the criterion says each denial |

### Chosen Option: **A — One entry per denial**

### Rationale

- Only A matches the acceptance criterion. Today nothing built bounds the number of denial rows: the stage vocabulary (`Admission` outside `Audit`) is declared but not applied by the pipeline builders (#2184), and rate limiting (#740) and load shedding (#4395) are open features. Design Choice 13 asks the maintainer about that bound.

</details>

<details>
<summary><strong>10. Placement and shape of the contract</strong></summary>

**Class:** Trivial
**Settled by:** the placement precedent of `MultiTenancyMarker` and of the `[TenantAgnostic]` attribute of the #346 plan, both in the core assembly because `Encina.Tenancy` and `Encina.Messaging` must read them and the messaging package cannot reference tenancy (`src/Encina.Tenancy/Encina.Tenancy.csproj` references `Encina.Messaging`); `OperationAuditEntry` requires `CorrelationId` (`src/Encina.Security.Audit/OperationAuditEntry.cs`).
**Verified:** adversarial-reviewer 2026-12-09

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ITenantBoundaryAuditSink` and `readonly record struct TenantBoundaryDenial(string Control, string ErrorCode, string RequestTypeName, string CorrelationId, string? ActorId, string? TenantId, string? Pattern = null)` in `Encina` (namespace `Encina`)** | Both Tenancy and Messaging reference it; carries the one required audit field the issue's sketch lacks (`CorrelationId`); `Pattern` is set only by the dispatch guard (`outbox`, `inbox`, `scheduling`, `retry`, `saga`) | Seven members on a struct; it is built only on the denial path |
| **B) The interface in `Encina.Messaging`** | Also visible to Tenancy and Audit | Messaging is not the owner of a tenancy-wide contract |

### Chosen Option: **A — Core assembly, the issue's record extended with `CorrelationId` and `Pattern`**

### Rationale

- The additions are needed to build a valid entry (the correlation id is a required member) and to tell the five messaging patterns apart; they hold no tenant data, resource id or message text. A single static class `TenantBoundaryControl` holds the four control names (`tenant_gate`, `tenant_validation`, `tenant_ownership`, `tenant_dispatch_guard`) as constants.

</details>

<details>
<summary><strong>11. The fixed members of the audit entry</strong></summary>

**Class:** Trivial
**Settled by:** the precedent of `AuditPipelineBehavior` and `DefaultOperationAuditEntryFactory` (`src/Encina.Security.Audit/AuditPipelineBehavior.cs:138` puts the error code in the error field, `DefaultOperationAuditEntryFactory.cs:113-114` takes `UserId` and `TenantId` from the context, `AuditOutcome.Denied` exists for refusals) and `AGENTS.md` section 3 (time from `TimeProvider`, `EncinaError.Message` never stored).
**Verified:** adversarial-reviewer 2026-12-09

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Outcome = Denied`, `ErrorMessage = ErrorCode`, `UserId = ActorId`, `TenantId` as the control passes it (Design Choice 2), `EntityId = null`, no payload and no payload hash, the three time members from the adapter's `TimeProvider` (optional, default `TimeProvider.System`)** | No payload means no masking step and no data to leak; same fields as the precedent | The row has no request body (by design) |
| **B) Reuse `DefaultOperationAuditEntryFactory.Create`** | Same builder | It needs the request, the response and the masker, and may write payload; a denial has none of them |

### Chosen Option: **A — A purpose-built entry without payload**

### Rationale

- The action name, `EntityType`, the metadata keys and the personal-data fields `IpAddress` and `UserAgent` have no convention to cite and are Design Choice 14.

</details>

<details>
<summary><strong>12. Which results a control audits</strong></summary>

**Class:** Settled
**Settled by:** acceptance criterion 1 of #4997 (each of the four controls produces one audit event when it denies) and the issue's definition ("each time a tenant-boundary control refuses an operation"); the `ownership_validator_missing` exclusion rests on [ADR-062](../architecture/adr/062-error-category-contract.md) R4 (a missing handler, store or provider failure is `Internal`, a server-side fault), so a `Left` of category `Internal` is not a refusal, while `Forbidden`, `InvalidRequest` and `NotFound` (`tenant_not_found`) refusals are audited.
**Verified:** adversarial-reviewer 2026-12-09

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Audit whatever `Left` the control returns for its own refusal, with the code read from the error it returns: `tenancy.tenant_required` (gate, and the ownership behavior for a marked request with a blank tenant), `tenancy.tenant_not_found` and `tenancy.tenant_suspended` (validation), `tenancy.ownership_denied` (ownership), `encina.tenancy.tenant_required` and `encina.tenancy.tenant_mismatch` (dispatch guard); a code prefix that a sibling plan's pending Dilemma changes needs no edit here; `tenancy.ownership_validator_missing` is not audited** | Records exactly what the caller receives; no code list to keep in step with the sibling plans | A misconfigured validator is not in the audit stream (it is an error log and a counter) |
| **B) Audit every `Left` of the four controls** | Complete | Mixes a deployment defect with a boundary crossing |

### Chosen Option: **A — The control's own refusals, code read from the error**

### Rationale

- Whether anonymous or tenantless refusals should be audited at all is a volume question, not a classification one, and is Design Choice 13. The code is read with `error.GetCode().IfNone("encina.unknown")`, the fallback `AuditPipelineBehavior.cs:138` uses, because `GetCode` returns an `Option<string>` (`src/Encina/Results/EncinaErrors.cs:195`).

</details>

<details>
<summary><strong>13. Bounding the volume of denial rows</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Record every denial, as acceptance criterion 1 reads; the counter of each control shows the volume; a bound on volume is left to rate limiting (#740) and load shedding (#4395) once they exist** | Complete per-attempt evidence; no shared state; nothing to configure | Denial rows are attacker-triggerable (anonymous or random-tenant requests) and nothing built bounds them today: each probe writes a row to a shared audit table, a storage amplification and an audit-noise risk |
| **B) Bound the volume now: a rate limit, or an aggregated, counted row per control and actor and time window; either one departs from one row per attempt, so choosing it means the maintainer amends acceptance criterion 1 of #4997 and Design Choice 9** | A flood cannot grow the audit table without limit | Per-attempt time and correlation are lost for aggregated rows; shared mutable state and a flush timer in a singleton (the timer rules of `AGENTS.md` section 3 apply); the window and retention are new questions |

### Chosen Option: **A — Every denial** (recommended, pending the maintainer)

### Rationale

- A wins where requests reach the application only through a gateway that already limits them and the evidence of each attempt matters more than table growth; B wins for an application exposed directly to anonymous traffic, where one client can write millions of rows. B is also the better answer once the maintainer wants a volume figure for the audit store; a separate issue tracks it if B is chosen. Choosing B changes Design Choice 9: the unit would no longer be one row per attempt, and the acceptance criterion would be amended first.

</details>

<details>
<summary><strong>14. What the entry says beyond the denial: action name, entity type, metadata keys, IP address and user agent</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Action = "TenantBoundaryDenied"`, `EntityType = RequestTypeName`, `Metadata = { control, pattern }`, no `IpAddress` and no `UserAgent`** | One stable action name an auditor filters on; the fewest personal data (data minimisation, GDPR Art. 5(1)(c)); the sink needs only the denial record | A probe investigation cannot see the client address from the row |
| **B) The same, plus `IpAddress` and `UserAgent` copied from the context metadata with the keys `DefaultOperationAuditEntryFactory` reads (`DefaultOperationAuditEntryFactory.cs:123-124`)** | The most useful fields for investigating a probe, consistent with the generic entry | Two more personal data fields on every denial row; the record and the four controls carry them |
| **C) The action name derived from the request type by the factory's naming convention (`RequestMetadataExtractor.ExtractFromTypeName`)** | Same convention as the generic entries | A denial then has a different action per request type, so an auditor cannot filter all boundary refusals by one name |

### Chosen Option: **A — A fixed action name and no network identity** (recommended, pending the maintainer)

### Rationale

- A wins where the audit store is also read by people who must not see client addresses; B wins for an operator who investigates probes from the audit table alone, with the addresses covered by the retention and masking rules of the audit module; C wins only if a convention of generated action names is wanted across the whole audit trail.

</details>

<details>
<summary><strong>15. The bound on the adapter's audit write: default, name and what an expired write counts as</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Bound the write at 1 second by default (option `OperationAuditOptions.TenantBoundaryAuditTimeout`), start it on the pool so a store that blocks before its first await is bounded too, cancel the store's token at expiry, and allow at most 64 outstanding writes (option `TenantBoundaryAuditMaxOutstandingWrites`, a slot held until the write really ends; when none is free the sink returns `Left` with its own code `audit.write_limit_reached`, so operators can tell saturation from a slow store); both options validated at start-up; expiry returns `Left` with the distinct code `audit.write_timed_out`; the helper counts both as failed writes although a timed-out row may still persist** | A store outage delays a refusal by at most one second per request and cannot pile up more than 64 abandoned writes and scopes, so an anonymous probe gains little latency, thread or memory amplification; the distinct code separates a timeout from a store error | A slow but healthy shared audit database can lose rows to the bound or the limit; a timed-out write is counted as failed and may still be stored (no retry, #5009); the pool thread of a blocking store is held until it returns |
| **B) The same as A with a 5 second default timeout (it keeps the limit of 64, the cancellation at expiry and the pool start)** | Fewer lost rows on a slow store | Every refusal waits up to 5 seconds during an outage, an amplification an attacker can trigger |
| **C) No bound in the adapter: the store's own timeout applies, as `AuditPipelineBehavior` does today** | Nothing to configure; no abandoned writes | A hung store holds every denial; the plan cannot say how long; the control does not return its refusal while the write hangs |
| **D) The same as A without the outstanding-writes limit and without cancelling the store (the bound on the caller only)** | One option fewer; no refused write while a store is merely slow | Writes of a store that never completes accumulate without limit (each holds a scope), and a store that blocks before its first await cannot be bounded unless it is started on the pool |

### Chosen Option: **A — One second, `TenantBoundaryAuditTimeout`, distinct timeout code** (recommended, pending the maintainer)

### Rationale

- A wins where refusing quickly matters more than the last audit row, which is the reading of a gate that must not hold requests; B wins where the audit store is known to be slow and every row must be kept; C wins if the maintainer wants the generic audit behavior's unbounded wait reproduced exactly. The bound lives in the adapter, so a host with its own sink bears the same duty (interface documentation). D wins for a deployment whose audit store always honors cancellation and answers within the bound, where a counter of failed writes is enough and the second option is noise. The option names, the limit of 64, the cancellation at expiry and the codes `audit.write_timed_out` and `audit.write_limit_reached` are part of the choice.

</details>

---

## Implementation Phases

### Phase 1: Core Abstractions & Models (PR 4997-A)

> **Goal**: the contract that the controls call and that an adapter implements.

<details>
<summary><strong>Tasks</strong></summary>

1. **Create `src/Encina/Abstractions/ITenantBoundaryAuditSink.cs`** (namespace `Encina`): `public interface ITenantBoundaryAuditSink { ValueTask<Either<EncinaError, Unit>> RecordDeniedAsync(TenantBoundaryDenial denial, CancellationToken cancellationToken); }`. XML docs state the contract of Design Choice 8: the implementation never throws for a store failure (it returns `Left`), never writes `EncinaError.Message` or a tenant or resource value into a log, must bound its own write (a denial must not wait on a hung store; Phase 4 task 1), and may be called from any control, including from a background processor.
2. **Create `src/Encina/Abstractions/TenantBoundaryDenial.cs`**: `public readonly record struct TenantBoundaryDenial(string Control, string ErrorCode, string RequestTypeName, string CorrelationId, string? ActorId, string? TenantId, string? Pattern = null);` with `<param>` docs: `TenantId` is a tenant a previous control verified or `null` (Design Choice 2; "verified" means "passed whichever tenancy controls are registered", so on a host without the validation behavior it is only gate-checked), `ActorId` is `IRequestContext.UserId` or `null`. `RequestTypeName` is a string holding a type name, so it does not follow the `RequestType` property naming of `AGENTS.md` section 4, which names the entity property for a stored request type.
3. **Create `src/Encina/Abstractions/TenantBoundaryControl.cs`**: `public static class TenantBoundaryControl` with the four `public const string` names of Design Choice 10.
4. `PublicAPI.Unshipped.txt` lines of `Encina` for the three types (mechanical-fixer).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
- Issue #4997, plan tenant-boundary-audit-implementation-plan-4997.md. Encina.Tenancy and Encina.Messaging cannot reference Encina.Security.Audit, so the controls call a contract defined in the core assembly (namespace Encina, folder src/Encina/Abstractions/). Read Design Choices 6, 8 and 10 first.

TASK:
Create ITenantBoundaryAuditSink, the readonly record struct TenantBoundaryDenial and the constants class TenantBoundaryControl. No existing file is changed in this phase.

KEY RULES:
- ROP: the sink returns ValueTask<Either<EncinaError, Unit>> (LanguageExt), never throws for a store failure.
- The record holds no EncinaError.Message, no resource value and no payload (AGENTS.md section 3).
- XML docs on every public member with an <example>; zero warnings.

REFERENCE FILES:
- src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs (return type precedent)
- src/Encina/Abstractions/MultiTenancyMarker.cs and src/Encina/Abstractions/IRequestContextAccessor.cs (namespace and folder)
- src/Encina.Security.Audit/OperationAuditEntry.cs (what the adapter must fill)
```

</details>

### Phase 2: Default Implementation, the shared helper (PR 4997-A)

> **Goal**: one place that handles a missing sink, a `Left` and an exception from a sink.

<details>
<summary><strong>Tasks</strong></summary>

1. **Create `src/Encina/Diagnostics/TenantBoundaryAuditExtensions.cs`** (public static class, namespace `Encina`): `public static ValueTask TryRecordDeniedAsync(this ITenantBoundaryAuditSink? sink, TenantBoundaryDenial denial, ILogger logger)`. `ArgumentNullException.ThrowIfNull(logger)`. A `null` sink returns a completed task. Otherwise `try { var result = await sink.RecordDeniedAsync(denial, CancellationToken.None); result.IfLeft(error => OnLeft(...)); } catch (Exception ex) when (ex is not OutOfMemoryException) { OnException(...); }` (the caller's token is deliberately not passed, Design Choice 8; the public signature therefore has no token parameter). The method is a non-async wrapper around a private async method, so the `ThrowIfNull(logger)` surfaces at the call. Two private static methods hold the branches (`OnLeft` counts and logs the code, `OnException` counts and logs the exception type and `ex.ForLogging()`), so `TryRecordDeniedAsync` stays at complexity 4 or less and each private method at 2 (CRAP gate).
2. The helper returns no value: a control cannot read it as permission (Design Choice 8). It does not retry (durable retry is the follow-up issue file).
3. `PublicAPI.Unshipped.txt` line for the helper (mechanical-fixer).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT:
- Phase 1 created the contract. Four controls will call one helper so that a missing sink, a Left and an exception are handled in one place (Design Choice 8).

TASK:
Create TenantBoundaryAuditExtensions.TryRecordDeniedAsync in src/Encina/Diagnostics/ as specified in the plan.

KEY RULES:
- Never swallow: a Left and an exception are counted (encina.tenancy.boundary_audit.failed, tag control) and logged by code or exception type; the method returns nothing, so it cannot turn a denial into a pass.
- The write uses CancellationToken.None (a cancelled request is still audited, as AuditPipelineBehavior does); every exception is handled and the helper never throws. An exception goes to the logger through ForLogging(), never its message.
- Static counter and log class from Phase 3; no allocation on the null-sink path.
- XML docs; zero warnings; every method at complexity <= 4.

REFERENCE FILES:
- src/Encina.Security.Audit/AuditPipelineBehavior.cs (write result handling, Reconcile)
- src/Encina/Diagnostics/RedactedException.cs (ForLogging)
- src/Encina.Security.Audit/OperationAuditErrors.cs (error code precedent)
```

</details>

### Phase 3: Observability (PR 4997-A)

> **Goal**: the EventId range registered first, one counter, two log messages.

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify `src/Encina/Diagnostics/EventIdRanges.cs`**: `public static readonly (int Min, int Max) TenantBoundaryAudit = (53300, 53349);` with an XML comment naming this plan (53300-53301 used; 53302-53349 spare). The slot 53300-53349 is the first free 50-id slot of the Security and compliance zone's tail on `origin/main` (the highest claim there is 53265); the worker re-reads `docs/engineering/eventid-block-registry.md` and every open plan branch on the day the PR starts and moves to the next free slot if it was claimed meanwhile (see Event ID Allocation). The range is owned by the core `Encina` assembly but sits in the Security and compliance zone because the events are security audit events of a compliance control; the Core and messaging zone (next free 12200) holds the core's own operations.
2. **Modify `docs/engineering/eventid-block-registry.md`**, three places: a row in "Registered ranges" (`| TenantBoundaryAudit | 53300-53349 | Security and compliance | zone |`, rule 1 of `EventIdRegistryAgreementTests`), a row in the "Blocks" table (`53300-53349 | Security and compliance | tenant-boundary-audit #4997 | registered`), and the "Current block of each area" row (Free from becomes the extent plus one, as the test requires); `EventIdRegistryAgreementTests` must pass (mechanical-fixer).
3. **Modify `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`**: add `nameof(EventIdRanges.TenantBoundaryAudit)` to the `Encina` entry of `AssemblyRanges` (currently `Core` and `ModuleIsolation`, line 41).
4. **Create `src/Encina/Diagnostics/TenantBoundaryAuditLog.cs`** (`internal static partial class`, `[LoggerMessage]`): 53300 `TenantBoundaryAuditWriteFailed(ILogger, string control, string errorCode)` (Error), 53301 `TenantBoundaryAuditSinkThrew(ILogger, string control, string exceptionType, Exception exception)` (Error; the call site passes `ex.ForLogging()`). XML docs name the range. Packed from 53300, no gaps.
5. **Create `src/Encina/Diagnostics/TenantBoundaryAuditMetrics.cs`** (`internal static`): counter `encina.tenancy.boundary_audit.failed` (`Counter<long>`) on the shared `Meter("Encina", "1.0")` (the same meter `TenancyMetrics` uses), tag `control`; `RecordFailed(string control)`. A static instrument because the helper has no instance to inject into. No tenant tag (ADR-054 D4: the tag helper is #2676) and no span: the write is one store call that the store traces.
6. `PublicAPI.Unshipped.txt` line of `Encina` for the new range field (mechanical-fixer).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT:
- ADR-021: a range is registered in EventIdRanges.cs before any [LoggerMessage] uses it. This plan owns 53300-53349 (Security and compliance zone); confirm it is free in docs/engineering/eventid-block-registry.md first.

TASK:
Register TenantBoundaryAudit, map the Encina assembly in EncinaEventIdAllocationTests, write TenantBoundaryAuditLog (53300-53301) and TenantBoundaryAuditMetrics, add the three registry rows (Registered ranges, Blocks, Current block), run the architecture tests (EncinaEventIdAllocationTests, EventIdRegistryAgreementTests).

KEY RULES:
- Pack EventIds sequentially from 53300; no id outside the range; XML docs name the range.
- Codes, control names and exception type names only in messages: never EncinaError.Message, never a tenant or resource value.
- Counter naming per ADR-054: lowercase dot-separated, no _total; one tag, control, from the four constants.

REFERENCE FILES:
- src/Encina/Diagnostics/EventIdRanges.cs
- docs/engineering/eventid-block-registry.md
- tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
- src/Encina.Tenancy/Diagnostics/TenancyMetrics.cs (meter name and version)
- src/Encina.Security.Audit/Log.cs (LoggerMessage style)
```

</details>

### Phase 4: Adapter over `IOperationAuditStore` and registration (PR 4997-B0 options and error code, PR 4997-B sink, PR 4997-C integration tests)

> **Goal**: the sink that writes one entry through whichever audit store the host registered, proven on the 10 database providers.

<details>
<summary><strong>Tasks</strong></summary>

1. **Create `src/Encina.Security.Audit/TenantBoundary/OperationAuditTenantBoundarySink.cs`** (`internal sealed`, implements `ITenantBoundaryAuditSink`; Design Choice 1 A): constructor `(IServiceScopeFactory scopeFactory, IOptions<OperationAuditOptions> options, TimeProvider? timeProvider = null)` (null checks; `TimeProvider.System` default; the timeout is read once from `options.Value.TenantBoundaryAuditTimeout`). `RecordDeniedAsync(denial, cancellationToken)` builds the entry of Design Choice 11 (`Id = Guid.NewGuid()`, the three time members from `timeProvider.GetUtcNow()`) and then runs one private async method, `WriteAsync(entry, storeToken)`, that owns everything the write needs for as long as the write runs: inside one `try`, it opens `new TransactionScope(TransactionScopeOption.Suppress, TransactionScopeAsyncFlowOption.Enabled)` and `await using var scope = scopeFactory.CreateAsyncScope()` (the `try` encloses the disposal of both, so a throwing `DisposeAsync` is also caught; the same way `AuditPipelineBehavior` does, `AuditPipelineBehavior.cs:306-309`, so an ambient transaction of the denied request cannot roll the entry back; a database store is scoped while the in-memory default is a singleton), resolves `IOperationAuditStore` from the scope and awaits `store.RecordAsync(entry, storeToken)`. `WriteAsync` catches every exception except `OutOfMemoryException` and returns it as `Left(OperationAuditErrors.StoreError("TenantBoundaryDenied", ex))` (`OperationAuditErrors.StoreError(string operation, Exception exception)` exists with the code `audit.store_error`), so it never faults, a write that finishes after the bound has nothing to throw and no task exception can go unobserved, and the sink keeps the contract of Design Choice 8 on its own and not only through the helper. The scope, the store and the suppressed transaction are disposed by `WriteAsync` when the write really ends, never by the caller's early return. The write is bounded by exactly one timer, and the bound also covers a store that blocks before its first await. `RecordDeniedAsync` first tries to take one slot of a `SemaphoreSlim` with `Wait(0)` (no blocking); the semaphore is one field of the singleton sink, sized once from `OperationAuditOptions.TenantBoundaryAuditMaxOutstandingWrites`, so there is one limiter per host (a host-supplied scoped sink would bound nothing, and the singleton registration plus a DI case that two resolutions return the same instance prove it). When no slot is free it returns `Left(OperationAuditErrors.WriteLimitReached("TenantBoundaryDenied"))` at once and starts no write, so timed-out writes of a store that never completes cannot accumulate without limit. With a slot, inside one `try` it creates the `CancellationTokenSource` linked to the caller's token that supplies `storeToken` and starts the write with `Task.Run(() => WriteAsync(entry, storeToken))` (the `catch` of that `try` releases the slot, disposes the source and returns `Left(OperationAuditErrors.StoreError("TenantBoundaryDenied", ex))`, so a failure to start never leaks a slot), so the synchronous part of `store.RecordAsync` runs on a pool thread and never on the caller, and then awaits that task with `.WaitAsync(timeout, timeProvider, cancellationToken)`. `WriteAsync` is the only owner of the source and of the slot: it releases the slot and disposes the source in its `finally`, that is, when the write really ends and not when the caller gave up. The sink never calls `Cancel()` directly: it cancels through a private `TryCancel` that catches `ObjectDisposedException`, so a write that finishes in the same instant as the timeout cannot make the sink throw. A late write runs with the `ExecutionContext` captured at the call (the pool thread inherits the request's `AsyncLocal` values and `Activity.Current`; the inner `TransactionScope(Suppress)` clears any transaction); the plan keeps that flow so the store's span parents under the request, and says that a late write may see a request-scoped accessor whose request has ended. It maps the outcomes explicitly: a `TimeoutException` returns `Left(OperationAuditErrors.WriteTimedOut("TenantBoundaryDenied"))` (a new factory with the distinct code `audit.write_timed_out`, so operators tell a timeout from a store error, and the entry is not re-sent), and an `OperationCanceledException` raised because the caller's token was cancelled is rethrown (cancellation is not an error and propagates, `AGENTS.md` section 3). `storeToken` is a `CancellationTokenSource` linked to the caller's token that the sink itself cancels through `TryCancel` when it handles the `TimeoutException` (no second timer, so the outcome stays deterministic); a store that honors the token stops, and a store that ignores it can still complete and persist the row after the sink returned `Left`, with its late result discarded and its slot held until it ends. Whether the expiry cancels the store, the capacity limit and its default are Design Choice 15. A timed-out write is therefore counted as failed by the helper although its row may exist; nothing retries it. The caller's token reaches the store through `storeToken`, so a token that is already cancelled makes the in-memory store return its `Left` without writing; the "still audited when the request is aborted" guarantee belongs to the helper, which passes `CancellationToken.None`. The timeout default, its name and the expiry semantics are Design Choice 15. A custom `ITenantBoundaryAuditSink` must bound its own write the same way, which the interface documentation states. It logs nothing (the helper logs).
2. **Modify `src/Encina.Security.Audit/ServiceCollectionExtensions.cs`** (`AddEncinaAudit`): `services.TryAddSingleton<ITenantBoundaryAuditSink, OperationAuditTenantBoundarySink>();` (Design Choice 3 A). The sink holds only the singleton scope factory and the time provider, so there is no scoped service in a singleton; a database store still wins over the in-memory default in any registration order because the sink resolves `IOperationAuditStore` at call time (`OperationAuditStoreRegistration`).
3. **DI test** in `tests/Encina.UnitTests/Security/Audit/` (the existing `AddEncinaAudit` test class): build the provider with `ValidateOnBuild` and `ValidateScopes`; `ITenantBoundaryAuditSink` resolves; a host-registered sink registered before `AddEncinaAudit` wins; with a database store registered after `AddEncinaAudit` the sink writes to it.
4. **Integration tests (PR 4997-C), one class per provider through the existing collections** under `tests/Encina.IntegrationTests/Security/Audit/` (the folder of the store tests): `[Trait("Category", "Integration")]`, `[Trait("Database", "<Db>")]`, `[Collection("ADO-SqlServer")]` and siblings, fixture injected through the constructor, `ClearAllDataAsync` in `InitializeAsync`: the test builds a service provider with the real store of that provider, writes a denial for each of the four controls, reads the rows back through `GetByCorrelationIdAsync`, and asserts action, outcome `Denied`, `ErrorMessage` equal to the code, the actor, the tenant per Design Choice 2, the metadata keys and the absence of any message text. One shared static scenario class (`TenantBoundaryAuditScenarios`) holds the arrange and assert steps so the ten classes stay small.
5. **PR 4997-B0 (merges before PR 4997-B; it holds the option, its validator and the error code with their tests)**: **Modify `src/Encina.Security.Audit/OperationAuditOptions.cs`**: `public TimeSpan TenantBoundaryAuditTimeout { get; set; } = TimeSpan.FromSeconds(1);` and `public int TenantBoundaryAuditMaxOutstandingWrites { get; set; } = 64;` (XML docs; both defaults are the recommended option of Design Choice 15, pending the maintainer). **Create `src/Encina.Security.Audit/OperationAuditOptionsValidator.cs`** (`internal sealed`, `IValidateOptions<OperationAuditOptions>`): it fails the options when `TenantBoundaryAuditMaxOutstandingWrites` is below 1, or when `TenantBoundaryAuditTimeout` is zero or negative (which includes `Timeout.InfiniteTimeSpan`, -1 ms, that `WaitAsync` would read as "no bound") or greater than `TimeSpan.FromMilliseconds(uint.MaxValue - 1)` (about 49.7 days, the largest value the timer APIs accept), with a message naming the property. **Modify `AddEncinaAudit`**, following `MartenOperationAuditOptionsValidator` and its registration in `src/Encina.Audit.Marten/ServiceCollectionExtensions.cs`: `services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<OperationAuditOptions>, OperationAuditOptionsValidator>());` (so a second `AddEncinaAudit` call does not duplicate the validator) and `services.AddOptions<OperationAuditOptions>().ValidateOnStart();`, so a bad value stops the host at start-up and not on the first request. The eager check that the Marten registration also runs (validating the configured instance when `AddEncinaAudit` is called, so a plain `BuildServiceProvider` is protected too) is wanted here for the same reason: the option is read on the denial path, where a late failure would turn every refusal into an error; `AddEncinaAudit` already builds the options instance for its other checks (`configure?.Invoke(optionsInstance)`), and the same instance is validated. **Modify `src/Encina.Security.Audit/OperationAuditErrors.cs`**: `WriteTimedOutCode = "audit.write_timed_out"` with `WriteTimedOut(string operation)` and `WriteLimitReachedCode = "audit.write_limit_reached"` with `WriteLimitReached(string operation)` (both category `Internal` per [ADR-062](../architecture/adr/062-error-category-contract.md) R4: a store or provider failure is a server-side fault, and a store that does not answer is one; fixed message with no tenant or resource value). `PublicAPI.Unshipped.txt` of `Encina.Security.Audit` gains the lines for the two properties, the two error codes and the two factories (mechanical-fixer); the sink and the validator are internal and the registration is inside an existing method. Follow-up note for #5009: the entry `Id` is created per call and is not returned by the sink, so a durable retry must carry the entry itself and reuse its `Id` to avoid duplicates.

**Provider matrix (the feature adds no store; the adapter is proven on every existing one):**

| Family | Provider | Store | Integration test collection |
|--------|----------|-------|-----------------------------|
| ADO.NET | SqlServer, PostgreSQL, MySQL | `OperationAuditStoreADO` (3 packages) | `ADO-SqlServer`, `ADO-PostgreSQL`, `ADO-MySQL` |
| Dapper | SqlServer, PostgreSQL, MySQL | `OperationAuditStoreDapper` (3 packages) | `Dapper-SqlServer`, `Dapper-PostgreSQL`, `Dapper-MySQL` |
| EF Core | SqlServer, PostgreSQL, MySQL | `OperationAuditStoreEF` | `EFCore-SqlServer`, `EFCore-PostgreSQL`, `EFCore-MySQL` |
| MongoDB | MongoDB | `OperationAuditStoreMongoDB` | the MongoDB collection of `tests/Encina.IntegrationTests/Security/Audit/MongoDB/` |

Marten (`MartenOperationAuditStore`) and the in-memory store follow the same interface; the in-memory store is exercised in the unit and contract tests, and Marten is outside the database rule (`AGENTS.md` section 5).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT:
- Phases 1-3 are merged. Design Choices 1, 3 and 11 define the adapter. Encina.Security.Audit references Encina, Encina.DomainModeling and Encina.Messaging, not Encina.Tenancy. If the maintainer chose option B of Design Choice 1, the same class goes to Encina.Tenancy (add one ProjectReference) and the registration to AddEncinaTenancy.

TASK:
Create OperationAuditTenantBoundarySink, register it with TryAddSingleton in AddEncinaAudit, write the DI test, then (PR 4997-C) the ten integration test classes and the shared scenario class.

KEY RULES:
- Resolve IOperationAuditStore from a new scope per write; return the store's Either unchanged; never read DateTime.UtcNow (TimeProvider).
- The entry holds the error code in ErrorMessage and never EncinaError.Message; no payload, hash or IP.
- Registration completeness: build the provider with ValidateOnBuild and ValidateScopes in both registration orders. Integration tests use [Collection("<Family>-<Db>")] shared fixtures, never IClassFixture or a per-class container.
- Shouldly through Encina.Testing.Shouldly; no Thread.Sleep; no reflection-only tests.

REFERENCE FILES:
- src/Encina.Security.Audit/AuditPipelineBehavior.cs (scope factory use)
- src/Encina.Security.Audit/ServiceCollectionExtensions.cs, OperationAuditStoreRegistration.cs
- tests/Encina.IntegrationTests/Security/Audit/OperationAuditStoreADOSqlServerIntegrationTests.cs (collection, traits, fixture use)
- tests/Encina.ContractTests/Security/Audit/OperationAuditStoreContractTests.cs
```

</details>

### Phase 5: Cross-Cutting Integration, the four controls call the helper (PR 4997-D1 Tenancy, PR 4997-D2 Messaging)

> **Goal**: each control records its denial after deciding it, with the value of Design Choice 2.

<details>
<summary><strong>Tasks</strong></summary>

Each PR starts with a grep on `origin/main` that confirms the control exists (they are planned, not built); a control that has not landed is left to a later pull request.

1. **PR 4997-D1, the Tenancy behaviors** (the files created by the plans of #346, #338, #304, all under `src/Encina.Tenancy/`: `Gate/TenantGatePipelineBehavior.cs`, `Validation/TenantValidationPipelineBehavior.cs`, `Ownership/TenantOwnershipPipelineBehavior.cs` and the three stream twins): each constructor gains the trailing optional parameter `ITenantBoundaryAuditSink? auditSink = null`; each denial branch becomes `await _auditSink.TryRecordDeniedAsync(new TenantBoundaryDenial(control, code, typeof(TRequest).Name, context.CorrelationId, context.UserId, tenant, null), _logger)` followed by the existing `return Left(...)`. The code is read from the error the control returns with `error.GetCode().IfNone("encina.unknown")` (`GetCode` returns an `Option<string>`; the fallback is the one `AuditPipelineBehavior.cs:138` uses), never a literal. Values per Design Choice 2 B: the gate passes `TenantBoundaryControl.Gate`, tenant `null`; the validation passes `Validation` (codes `tenant_not_found` or `tenant_suspended`), tenant `null`; the ownership check passes `Ownership`, tenant `context.TenantId` for `ownership_denied`, and tenant `null` for the `tenant_required` it returns for a marked request with a blank tenant. The `validator_missing` outcome is not audited (Design Choice 12). A stream twin records once, before it yields its single `Left`. The code constants are the `TenancyErrors` constants, not string literals.
2. **PR 4997-D2, the dispatch guard** (`src/Encina.Messaging/Tenancy/ITenantDispatchGuard.cs` and `TenantDispatchGuard.cs`, planned by #125): under Design Choice 5 B, `Check` becomes `ValueTask<Either<EncinaError, Unit>> CheckAsync(string? rowTenantId, Type messageType, string pattern, CancellationToken cancellationToken)`; the constructor gains `IRequestContextAccessor` (registered by core) and the optional `ITenantBoundaryAuditSink? auditSink = null`; on a `Left` it records `TenantBoundaryControl.DispatchGuard`, the error code (`encina.tenancy.tenant_required` or `encina.tenancy.tenant_mismatch`, the codes of the #125 plan), the message type name, the correlation id and actor of the restored context, `TenantId = null` (Design Choice 2 B: no Messaging code checks the restored tenant, so the guard records none) and `Pattern = pattern`. Every call site of #125 (`OutboxProcessorBase`, `ScheduledMessageProcessor`, `DelayedRetryProcessor.DispatchRequestAsync`, `InboxOrchestrator`, `SagaOrchestrator`) changes `Check(...)` to `await CheckAsync(..., ct)`. To keep each pull request buildable, D2a adds `CheckAsync` next to `Check` (it calls `Check` for the decision and then records), D2a and D2b migrate their call sites, and D2c migrates the last ones and deletes `Check`, so no pull request leaves a caller on a removed method and no unused `Check` survives the series; the `PublicAPI.Unshipped.txt` lines change in D2a (add) and D2c (remove) (mechanical-fixer). Under Design Choice 5 A the guard keeps `Check`, and the five call sites call `TryRecordDeniedAsync` themselves.
3. **Unit tests per control**: a fake sink records the calls; a denial calls it exactly once with the expected `Control`, `ErrorCode`, `RequestTypeName`, `CorrelationId`, `ActorId`, `TenantId` and `Pattern` (the dispatch guard case runs with an ambient tenant present and asserts `TenantId` is `null`; the gate and validation cases assert `null`, the ownership case the context tenant); an allowed request and a `[TenantAgnostic]` request never call it; a sink that returns `Left` leaves the control's `Left` unchanged and increments the failure counter; a sink that throws does the same and logs the exception type; no sink registered leaves the behavior unchanged.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT:
- Phases 1-4 are merged; the controls of #346, #338, #304 and #125 are merged and exist in src/ (verify by grep before editing; stop and report if one does not). Design Choices 2, 5, 8 and 12 define what is recorded and how.

TASK:
Add the optional ITenantBoundaryAuditSink? constructor parameter to each Tenancy behavior and stream twin, call TryRecordDeniedAsync on each refusal with the values of Design Choice 2 B, then the dispatch guard change of Design Choice 5. Extend each control's unit tests.

KEY RULES:
- Decide the denial first, record second, return the same Left; a failure of the sink never changes the result (AGENTS.md section 3).
- Pass error codes from TenancyErrors constants and control names from TenantBoundaryControl; never EncinaError.Message, never a tenant or resource value in a log.
- The tenant of a record is null for the gate, the validation and the dispatch guard, and the context tenant for the ownership check only.
- Optional parameter last; registration completeness: a DI test builds the provider with ValidateOnBuild and ValidateScopes with and without a registered sink.
- CRAP <= 10 on changed methods: keep Handle small and delegate to private methods.

REFERENCE FILES:
- docs/plans/tenant-pipeline-gate-implementation-plan-346.md, tenant-validation-behavior-implementation-plan-338.md, tenant-ownership-validation-implementation-plan-304.md, tenant-dispatch-guard-implementation-plan-125.md
- src/Encina/Diagnostics/TenantBoundaryAuditExtensions.cs (Phase 2)
- src/Encina/Abstractions/IRequestContext.cs, src/Encina/Identity/RequestContextIdentityExtensions.cs (UserId)
```

</details>

### Phase 6: Testing, Documentation & Finalization (tests in each PR; documentation PR 4997-E)

> **Goal**: every flag at its target; the guide says what the code does.

<details>
<summary><strong>Tasks</strong></summary>

1. **Unit tests** `tests/Encina.UnitTests/Diagnostics/TenantBoundaryAuditExtensionsTests.cs`: a `null` sink returns without effect; a sink that returns `Right` leaves the counter unchanged; a `Left` increments `encina.tenancy.boundary_audit.failed` once with tag `control` (in-memory meter listener) and logs EventId 53300 with the code; an exception increments it and logs 53301 with the exception type and no message text; the helper passes `CancellationToken.None` to the sink (asserted by a recording fake sink that stores the token it received), so an aborted request is still audited, and nothing is thrown. `tests/Encina.UnitTests/Security/Audit/OperationAuditTenantBoundarySinkTests.cs`: entry fields per Design Choice 11 using `FakeTimeProvider` and the in-memory store; a store that returns `Left` is returned unchanged; a store that throws becomes `Left` with code `audit.store_error`; a store that never completes yields `Left` with code `audit.write_timed_out` after `TenantBoundaryAuditTimeout` on a `FakeTimeProvider` (one timer, so the result is deterministic), the scope and the store stay alive until the late write ends, and a late fault never surfaces as an unobserved task exception; the caller's cancelled token is rethrown as `OperationCanceledException`; when the outstanding-writes limit is reached the sink returns `Left` with `audit.write_limit_reached` at once and the store is not called, a write that completes in the same instant as the timeout makes the sink return a `Left` (or the late result) without throwing `ObjectDisposedException`, a failure to start the write (the linked source or `Task.Run` throws) returns the slot to the limit, two resolutions of the sink from the provider are the same instance, and the slot is released only when the write really ends (a store that completes late); a store that blocks synchronously before its first await is still bounded by the timeout (a fake store blocking on an event); expiry cancels the store token; `OperationAuditOptionsValidator` rejects 0, -1 ms (`Timeout.InfiniteTimeSpan`) and the timer maximum plus 1 ms, accepts the maximum, and rejects a limit of 0 or -1, and a DI test with `ValidateOnStart` fails the host start for each rejected value; each control name maps to one entry; no `Message` text appears in the entry.
2. **Guard tests** (`tests/Encina.GuardTests/Diagnostics/TenantBoundaryAuditExtensionsGuardTests.cs`, `tests/Encina.GuardTests/Security/Audit/OperationAuditTenantBoundarySinkGuardTests.cs`): the helper rejects a null `logger`; the sink constructor rejects a null scope factory; each wired control's constructor tests (existing guard files of the four controls) accept a null sink and still reject their other null arguments (the nullable-accepts-null case is a valid-result test, not an exception test). The record has no checked parameters.
3. **Contract tests** (`tests/Encina.ContractTests/Security/Audit/TenantBoundaryAuditSinkContractTests.cs`): the real `OperationAuditTenantBoundarySink` and a recording fake both honor the contract: `Right` when written, `Left` carrying the store's error when the store fails or throws, no exception for a store failure, and `Left` (no row) when the write exceeds the timeout (fake time provider). The cancelled-token guarantee is tested on the helper, not the sink (`TenantBoundaryAuditExtensionsTests`: the sink receives `CancellationToken.None`); the sink test asserts that a cancelled token yields the store's `Left` and no row.
4. **Property tests**: not required, as in the issue: the helper has three fixed branches, all covered by example tests. Per-file property targets are 0 with that reason.
5. **Integration tests**: the ten classes of Phase 4 task 4 on the real databases, with no `.md` justification (database feature, `AGENTS.md` section 9).
6. **Load and benchmark**: justification files `tests/Encina.LoadTests/Tenancy/TenantBoundaryAudit.md` (one write per denial; the sink holds no shared mutable state) and `tests/Encina.BenchmarkTests/Tenancy/TenantBoundaryAudit.md` (off the hot path: it runs only after a refusal; the worker checks the layout first, because `tests/Encina.BenchmarkTests/Tenancy.md` exists beside the folder), both with the sections of `AGENTS.md` section 9 (mechanical-fixer drafts them from the template, the worker fills them).
7. **Documentation (PR 4997-E, docs-writer)**: `docs/features/multi-tenancy.md` gains an "Audit of refused requests" section (what is recorded, what never is, how to register a custom sink, the answers to Design Choices 1 to 3); a short section in the `Encina.Security.Audit` README for the adapter; the configuration guide entry the issue lists; XML docs on every public member (Phases 1 and 2); `docs/INVENTORY.md` is updated by the docs-writer if it lists these files. No ADR: the decisions are recorded in this plan's `## Maintainer Decisions` and the guide; an ADR is opened only if the maintainer asks.
8. **Changelog fragment** `changelog.d/4997-tenant-boundary-audit.added.md` (mechanical-fixer, in PR 4997-E); coverage manifest entries (`Encina.json`, `Encina.Security.Audit.json`, and `Encina.Tenancy.json` and `Encina.Messaging.json` for the touched files) through mechanical-fixer with the targets below.
9. Build with 0 warnings; every flag at its target (measure per flag from the repository root as `AGENTS.md` section 9 describes).

**Per-file targets** (proposed; measured values replace them and never go down; "new" means no manifest entry yet; the package targets are Encina unit 70 / guard 20 / contract 15 / property 80 / integration 85, Encina.Security.Audit unit 70 / guard 20 / contract 15 / property 8 / integration 52):

| File | Baseline | Flags | Justification |
|------|----------|-------|---------------|
| `Encina/Diagnostics/TenantBoundaryAuditExtensions.cs` (new) | new | unit 100, guard 25, property 0 | every branch (null sink, `Right`, `Left`, exception, cancelled caller token) is a unit case; guard reaches only the logger null check and a valid null-sink call, a small share of the lines (to be replaced by the measured value); three fixed branches need no generated inputs. |
| `Encina/Diagnostics/TenantBoundaryAuditMetrics.cs` (new) | new | unit 100 | one counter read through an in-memory meter listener. |
| `Encina/Diagnostics/TenantBoundaryAuditLog.cs` (new) | new | unit 0, guard 0 | source-generated `[LoggerMessage]` partials are not measured as hand-written lines (the `Log.cs` precedent of `Encina.Security.Audit`); the two call sites are asserted with a fake logger. |
| `Encina/Abstractions/ITenantBoundaryAuditSink.cs` (new) | new | unit 0 | an interface has no executable line; the contract test pins it through two implementations. |
| `Encina/Abstractions/TenantBoundaryDenial.cs`, `TenantBoundaryControl.cs` (new) | new | unit 0 | a positional record and constants with no authored executable line; they are exercised through every control and sink test. |
| `Encina/Diagnostics/EventIdRanges.cs` | unit 95 | unchanged (95) | the EventId allocation architecture tests read every registered range, including the one new field; the target is never lowered. |
| `Encina.Security.Audit/TenantBoundary/OperationAuditTenantBoundarySink.cs` (new) | new | unit 100, guard 30, contract 90, integration 85 | unit and contract drive entry mapping and the `Left` path with the in-memory store; guard reaches only the constructor checks (to be replaced by the measured value); integration runs the write on every database provider (a failing store is reachable only in unit). The unit, guard and contract targets are set in PR 4997-B; the integration target is set in PR 4997-C, together with the tests that reach it. |
| `Encina.Security.Audit/OperationAuditOptions.cs` | unit 100 | unchanged (100) | one more property with a default, asserted by the options unit test and by the sink's timeout test. |
| `Encina.Security.Audit/OperationAuditOptionsValidator.cs` (new) | new | unit 100, guard 30 | the four boundary values (0, -1 ms, maximum, maximum plus 1 ms) and a valid value are unit cases; guard reaches only the null options check (to be replaced by the measured value). |
| `Encina.Security.Audit/OperationAuditErrors.cs` | unit 100, guard 20, contract 100 | unchanged | one more factory and code, asserted by the sink's timeout unit case and the contract test of the error code. |
| `Encina.Security.Audit/ServiceCollectionExtensions.cs` | unit 92, guard 82 | unchanged | one more registration in an already covered method; the DI test proves it. |
| the four controls (`TenantGate...`, `TenantValidation...`, `TenantOwnership...`, `TenantDispatchGuard`) | per their plans | each flag unchanged | one trailing optional parameter and one awaited call per denial branch, asserted by the unit cases of Phase 5; targets never go down. |

CRAP gate: `TryRecordDeniedAsync` delegates to two small private methods; each control's `Handle` gains one statement per denial branch and stays at the complexity its own plan sets.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT:
- Code phases of the pull request at hand are written. Per-flag coverage is measured separately (AGENTS.md section 9); tests execute real code.

TASK:
Write the tests of the list for this pull request, delegate manifest entries, PublicAPI lines, justification drafts and the changelog fragment to mechanical-fixer, the pages to docs-writer, then measure per-flag coverage of the files this pull request adds or changes.

KEY RULES:
- Shared [Collection] fixtures for the database tests; Shouldly through Encina.Testing.Shouldly; no Thread.Sleep; FakeTimeProvider for time; no reflection-only tests.
- A .md justification only for load and benchmark; unit, guard, contract and integration are never justified away.
- Never edit CHANGELOG.md; coverage figures in documentation are cited by marker, never typed.

REFERENCE FILES:
- .github/coverage-manifest/Encina.json, Encina.Security.Audit.json, Encina.Tenancy.json, Encina.Messaging.json
- tests/Encina.ContractTests/Security/Audit/OperationAuditStoreContractTests.cs
- tests/Encina.IntegrationTests/Security/Audit/
- changelog.d/README.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Requirement | Use in this feature |
|--------|-------------|---------------------|
| GDPR Art. 5(2) (accountability) and Art. 32 (security of processing) | the controller can demonstrate that processing respected its rules | a refused cross-tenant attempt is evidence of the control working |
| [SPEC-002](../specifications/SPEC-002-eu-regulatory-readiness.md) REQ-061, AC-043, INV-008 | every capability is tenant-aware; no operation of tenant A reaches a record of tenant B; fail closed | the four controls whose refusals are recorded; the specification does not require the denial event itself |
| `AGENTS.md` section 3 | `EncinaError.Message` never reaches logs or plaintext storage; errors are never swallowed; gates fail closed; time from `TimeProvider` | Design Choices 7, 8, 11 |
| `AGENTS.md` section 1 | pay-for-what-you-use | Design Choices 3 and 6 |
| [ADR-018](../architecture/adr/018-cross-cutting-integration-principle.md) (12 functions), [ADR-021](../architecture/adr/021-eventid-uniqueness-enforcement.md) (EventIds) | cross-cutting evaluation; range registered first | matrix, Phase 3 |
| [ADR-036](../architecture/adr/036-three-audit-stores.md) (the three audit stores) | the operation audit store contract | the adapter writes through it |
| [ADR-054](../architecture/adr/054-observability-conventions-and-trace-propagation.md) (telemetry naming and tenant tag rule), [ADR-062](../architecture/adr/062-error-category-contract.md) (error categories R3, R6) | counter naming; `InvalidRequest` for a missing tenant, `Forbidden` for a denial | counter name, audited outcomes (Design Choice 12) |
| `AuditPipelineBehavior` precedent (`AuditPipelineBehavior.cs:236-241, 306-309`) | a cancelled request is still audited; the write runs under `TransactionScope(Suppress)` | the sink and the helper write with `CancellationToken.None` and suppress the ambient transaction |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
| :--- | :--- | :--- |
| `IOperationAuditStore` | `src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs` | `RecordAsync` returns `Either<EncinaError, Unit>`; the adapter writes through it, implemented by 3 ADO.NET, 3 Dapper, 3 EF Core stores, MongoDB, Marten and in-memory |
| `OperationAuditEntry`, `AuditOutcome` | `src/Encina.Security.Audit/OperationAuditEntry.cs`, `AuditOutcome.cs` | the row the adapter fills; `Denied` is the outcome of a refusal |
| `OperationAuditOptions.FailureMode` | `src/Encina.Security.Audit/OperationAuditOptions.cs` | `FailClosed` by default; not read by the sink, because a denial is already refused |
| `AuditPipelineBehavior<,>` | `src/Encina.Security.Audit/AuditPipelineBehavior.cs` | pattern for resolving the store from a scope and for recording an error code; the generic entry it writes for a denied command coexists with the boundary entry (Design Choice 4) |
| `DefaultOperationAuditEntryFactory` | `src/Encina.Security.Audit/DefaultOperationAuditEntryFactory.cs` | shows how `UserId` and `TenantId` come from the request context |
| `AddEncinaAudit`, `OperationAuditStoreRegistration` | `src/Encina.Security.Audit/ServiceCollectionExtensions.cs`, `OperationAuditStoreRegistration.cs` | registration point; a database store replaces the in-memory default in any order |
| `IRequestContext`, `IRequestContextAccessor`, `RequestContextIdentityExtensions` | `src/Encina/Abstractions/IRequestContext.cs`, `IRequestContextAccessor.cs`, `src/Encina/Identity/RequestContextIdentityExtensions.cs` | correlation id, tenant and actor (`UserId`) of the denial |
| `ForLogging` | `src/Encina/Diagnostics/RedactedException.cs` | exceptions reach the logger as type and stack trace only |
| `TenancyMetrics`, `OperationAuditMeter` | `src/Encina.Tenancy/Diagnostics/TenancyMetrics.cs`, `src/Encina.Security.Audit/Diagnostics/OperationAuditMeter.cs` | meter and instrument naming references; the counter uses the shared `Encina` meter |
| `PipelineStage` | `src/Encina/Pipeline/Ordering/PipelineStage.cs` | `Admission` outside `Audit`, `Audit` outside the gates (declared; the pipeline builders do not apply it yet, #2184) |
| `EventIdRanges`, `EncinaEventIdAllocationTests` | `src/Encina/Diagnostics/EventIdRanges.cs`, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` | range registration and assembly map |
| The four controls (planned) | `docs/plans/tenant-pipeline-gate-implementation-plan-346.md`, `tenant-validation-behavior-implementation-plan-338.md`, `tenant-ownership-validation-implementation-plan-304.md`, `tenant-dispatch-guard-implementation-plan-125.md` | not in `src/` yet; Phase 5 edits them once they land |
| Audit store tenant gate (planned) | `docs/plans/audit-abac-multitenancy-implementation-plan-798.md` | decides what happens to a tenantless or mismatched audit write (Design Choice 2) |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina` (new `TenantBoundaryAudit`) | 53300-53349 (Security and compliance zone) | the first free 50-id slot after the highest claim of the zone on `origin/main` (53265); used 53300 (audit write returned `Left`) and 53301 (sink threw); 53302-53349 spare. Checked free on `origin/main` (no `533xx` in `src`, `tests`, `docs` or `.github`) and in `docs/plans/` of every `origin/docs/*` branch. PR 4997-A re-reads the registry on its start day and registers the slot in its three registry places. |
| `Encina.Security.Audit` | none | the adapter logs nothing (the helper logs); existing ranges `SecurityAudit` and `SecurityAuditRead` unchanged |
| `Encina.Tenancy`, `Encina.Messaging` | none | the controls add no log message for the audit; the helper owns both |

### Estimated File Count

| Category | Files | Notes |
| :--- | :--- | :--- |
| Production, new (interface, record, constants, helper, metrics, log, validator, adapter) | 8 | PR 4997-A: 6; PR 4997-B0: 1; PR 4997-B: 1 |
| Production, edited (`EventIdRanges.cs`, `AddEncinaAudit`, 3 Tenancy behaviors, 3 stream twins, dispatch guard interface and class, 5 messaging call sites) | 14 | PR 4997-A: 1; B: 1; D1: 6; D2: up to 7 (counted by grep when it starts; the five call sites may be one base class and four edits) |
| Tests (unit, guard, contract, DI, allocation test edit, per-control unit edits), each file counted | ~25 | A: 3; B0: 6; B: 4; D1a-c and D2a-c: about 12 |
| Integration tests (ten provider classes, the shared scenario class) and the manifest edit | 12 | PR 4997-C |
| Metadata (manifests, PublicAPI lines, registry row, changelog fragment, justification files) | ~9 | spread across the pull requests |
| Documentation (`multi-tenancy.md`, Audit README, configuration guide entry) | 3 | PR 4997-E |
| Total | ~60 | worker pull requests A (13 files), B0 (12), B (7), C (12), D1a-c, D2a-c and E (6), each at most 15 files and 1500 lines |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Combined prompt — all phases</strong></summary>

```text
PROJECT CONTEXT:
- Encina, .NET 10 / C# 14, pre-1.0, ROP (Either<EncinaError, T>). Issue #4997: record one audit event each time a tenant-boundary control refuses an operation (the tenant gate #346, the tenant existence and status validation #338, the ownership validation #304, the messaging dispatch guard #125). The four controls are planned and merge before the wiring pull requests of this plan. Encina.Tenancy and Encina.Messaging cannot depend on Encina.Security.Audit, so they call a contract in the core assembly.
- Provider category: Database (10), through the existing IOperationAuditStore; no new store.

IMPLEMENTATION OVERVIEW:
1. Core (PR 4997-A): ITenantBoundaryAuditSink, TenantBoundaryDenial, TenantBoundaryControl, the helper TenantBoundaryAuditExtensions.TryRecordDeniedAsync, counter encina.tenancy.boundary_audit.failed, EventIds 53300-53301 (range TenantBoundaryAudit registered first).
2. Audit option, validator and error code (PR 4997-B0); adapter (PR 4997-B): OperationAuditTenantBoundarySink in Encina.Security.Audit over IOperationAuditStore, registered with TryAddSingleton in AddEncinaAudit; integration tests on the 10 database providers (PR 4997-C).
3. Wiring (PR 4997-D1, D2): optional ITenantBoundaryAuditSink? parameter on the Tenancy behaviors and stream twins; the dispatch guard becomes CheckAsync and records (subject to the maintainer's answers to Design Choices 1, 2, 3 and 5).
4. Tests of unit, guard, contract and integration types; load and benchmark justifications; manifests and PublicAPI via mechanical-fixer; documentation via docs-writer (PR 4997-E).

KEY PATTERNS:
- Decide the denial first, record second, return the same Left; a failure of the sink (Left or exception) is counted and logged by code or exception type and never changes the result; the write ignores the caller's cancellation.
- Never EncinaError.Message, tenant value or resource value in a log or counter; the audit row holds the error code in ErrorMessage; no payload.
- The record's tenant is null for the gate, the validation and the dispatch guard, and the context tenant for the ownership check only (Design Choice 2 B).
- TimeProvider for time; optional constructor parameters last; registration completeness proven with ValidateOnBuild and ValidateScopes in both registration orders; shared [Collection] fixtures for database tests.

REFERENCE FILES:
- src/Encina.Security.Audit/AuditPipelineBehavior.cs, Abstractions/IOperationAuditStore.cs, OperationAuditEntry.cs, ServiceCollectionExtensions.cs
- src/Encina/Diagnostics/EventIdRanges.cs, RedactedException.cs
- docs/plans/tenant-pipeline-gate-implementation-plan-346.md, tenant-validation-behavior-implementation-plan-338.md, tenant-ownership-validation-implementation-plan-304.md, tenant-dispatch-guard-implementation-plan-125.md, audit-abac-multitenancy-implementation-plan-798.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | The feature only writes; the denial path reads no cacheable data. |
| 2 | OpenTelemetry | ✅ | Counter `encina.tenancy.boundary_audit.failed` (tag `control`) on the shared `Encina` meter; the controls keep their own denial counters; no span, the store traces its own write, and there is no tenant tag (ADR-054 D4, #2676). |
| 3 | Structured Logging | ✅ | `TenantBoundaryAuditLog`, EventIds 53300-53301 in the new `TenantBoundaryAudit` range, codes and exception types only. |
| 4 | Health Checks | ❌ | The audit store has its own health check (`OperationAuditStoreHealthCheck`); the sink adds no dependency of its own. |
| 5 | Validation | ❌ | The record is built by trusted internal controls from constants and the request context, not from external input. |
| 6 | Resilience | ⏭️ | A failed write is counted and logged but not retried; durable retry of a lost boundary audit is the follow-up issue #5009. The store applies its own policy meanwhile. |
| 7 | Distributed Locks | ❌ | No shared state is updated: one append per denial. |
| 8 | Transactions | ❌ | A denied operation opens no transaction; the audit write is the store's own atomic call. |
| 9 | Idempotency | ❌ | A refused attempt is an event, not a unit of work: a replay produces a second entry by design (Design Choice 9). |
| 10 | Multi-Tenancy | ✅ | The subject of the feature; the tenant recorded is only a verified one (Design Choice 2) and the audit store's tenant gate is #798. |
| 11 | Module Isolation | ❌ | `OperationAuditEntry` has no module member and the four controls are not module scoped (`ModuleId` is #1636). |
| 12 | Audit Trail | ✅ | The feature: one `IOperationAuditStore` entry per denial. |

---

## Prerequisites & Dependencies

| Prerequisite | State | Effect on this plan |
|--------------|-------|---------------------|
| #346, #338, #304, #125 (the four controls) | plans merged, code not started | PRs 4997-A, B and C do not need them; PRs 4997-D1 and D2 do, and each wires only the controls already merged |
| #125 `ITenantDispatchGuard` shape | planned with a synchronous `Check` | Design Choice 5 B edits that interface. The maintainer answers Design Choice 5 before PR 125-A starts and the #125 plan is amended in the same step; otherwise PR 125-A is built with `Check` and every call site is rewritten later |
| #798 write gate (stamping of the ambient tenant, untenanted-writes counter and log) | plan merged, code not started | Design Choice 2: the stamp overwrites a `null` tenant for `tenant_not_found`, `tenant_suspended` and every dispatch guard denial, and each tenantless gate row would be counted as an untenanted write |
| Audit write failure retry | not built | follow-up issue #5009 |
| #798 Design Choice 6 (tenantless audit write) | plan merged, answer pending | decides whether the null-tenant rows of the gate and validation are stored or fail through the audit-failure path (Design Choice 2) |
| #1257 (`ITenantScopeResolver`) | plan merged, code not started | the controls depend on it, not this plan |
| #3748 (platform-operator path) | open, `needs-decision` | not a dependency; it will write its own entries through `IOperationAuditStore` |
| #2184 (stage vocabulary applied by the pipeline builders) | phase note in `PipelineStage.cs` | until applied, the relative order of `AuditPipelineBehavior` and the gates is registration order; this plan does not depend on it |

**Sequencing**: PR 4997-A (contract, helper, range) first; PR 4997-B0 (option, validator, error code), then PR 4997-B (adapter) and PR 4997-C (integration tests) next; PR 4997-D1 and D2 after the respective controls merge; PR 4997-E (documentation and fragment) last.

---

## Next Steps

1. Maintainer answers Design Choices 1, 2, 3, 4, 5, 13, 14 and 15 when work on the issue starts (recorded in `## Maintainer Decisions`); the answer to Design Choice 2 is read together with #798 Design Choice 6.
2. Worker pull requests (counts include tests, manifests, PublicAPI lines and fragments; recount by grep when the worker starts):
   - **PR 4997-A** (contract, helper, metrics, log, range): `ITenantBoundaryAuditSink.cs`, `TenantBoundaryDenial.cs`, `TenantBoundaryControl.cs`, `TenantBoundaryAuditExtensions.cs`, `TenantBoundaryAuditMetrics.cs`, `TenantBoundaryAuditLog.cs`, `EventIdRanges.cs` (7); `TenantBoundaryAuditExtensionsTests.cs`, `TenantBoundaryAuditExtensionsGuardTests.cs`, `EncinaEventIdAllocationTests.cs` (3); `Encina.json`, `PublicAPI.Unshipped.txt` of `Encina`, `eventid-block-registry.md` (3): 13 files.
   - **PR 4997-B0** (audit option, validator and timeout error code; before B): source (4): `OperationAuditOptions.cs`, `OperationAuditOptionsValidator.cs` (new), `OperationAuditErrors.cs`, `ServiceCollectionExtensions.cs`; tests (6): `OperationAuditOptionsTests.cs`, `OperationAuditOptionsValidatorTests.cs`, `OperationAuditOptionsValidatorGuardTests.cs`, `OperationAuditErrorsGuardTests.cs`, `OperationAuditErrorsContractTests.cs` and the DI test edit (`ValidateOnStart`, the validator registered once); metadata (2): `Encina.Security.Audit.json`, `PublicAPI.Unshipped.txt`: 12 files.
   - **PR 4997-B** (adapter sink; after B0): source (2): `OperationAuditTenantBoundarySink.cs` (new) and `ServiceCollectionExtensions.cs` (the sink registration); tests (4): sink unit, sink guard, sink contract and the DI test edit; metadata (1): `Encina.Security.Audit.json` (the sink's `PublicAPI` needs no line, it is internal): 7 files.
   - **PR 4997-C** (integration tests): ten provider classes, `TenantBoundaryAuditScenarios.cs` and the `Encina.Security.Audit.json` edit that sets the integration target of the sink: 12 files.
   - **PR 4997-D1a, D1b, D1c** (Tenancy wiring, one pull request per control, each after its control lands: gate, validation, ownership): each is the behavior and its stream twin, their two unit test files, the guard test file and, for the first one, the DI test edit: 5 to 6 files.
   - **PR 4997-D2a, D2b, D2c** (dispatch guard, after #125 lands): D2a adds `CheckAsync` beside `Check` on the interface and the guard (unit and guard tests, PublicAPI line) and migrates the outbox call site; D2b migrates the scheduling and retry call sites with tests; D2c migrates the inbox and saga call sites with their tests and fakes and deletes `Check` (and its PublicAPI line), so every pull request builds on its own. Until D2c lands, the patterns still on `Check` record no denial. Changing `Check` to `CheckAsync` touches every #125 test and fake guard, so the worker brief for each D2 pull request carries the file count measured by grep on that day, and the pull request is split further when it would pass 15 files.
   - **PR 4997-E** (documentation and the load and benchmark justifications): `multi-tenancy.md`, the Audit README, the configuration guide entry, `TenantBoundaryAudit.md` for load and for benchmark, `4997-tenant-boundary-audit.added.md`: 6 files.
3. The follow-up issue on durable retry is #5009.
4. Link this plan from #4997.
