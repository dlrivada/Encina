# Implementation Plan: audit of BFF aggregations in the operation audit store

> **Issue**: [#3619](https://github.com/dlrivada/Encina/issues/3619) - [FEATURE] Audit gateway requests of the BFF through the operation audit store (deferred from #383)
> **Type**: Feature
> **Complexity**: Medium (3 pull requests after #383, no database provider code)
> **Estimated Scope**: ~250-350 lines of production code, ~700-900 lines of tests

---

## Summary

Record each `Encina.BFF` aggregation (who asked for which route, which backend steps ran, with what outcome) in `IOperationAuditStore`, so a reviewer can answer "which backends did this request touch" without reading logs. Opt-in.

`Encina.BFF` is created by [the #383 plan](bff-api-gateway-implementation-plan-383.md); nothing here starts before its sub-issues are merged.

Facts checked on `origin/main` (`736681995`):

- `IOperationAuditStore.RecordAsync(OperationAuditEntry, CancellationToken)` returns `Either<EncinaError, Unit>`; database stores exist for the 10 providers and Marten, and `AddEncinaAudit` registers `InMemoryOperationAuditStore` with `TryAdd`.
- `AuditPipelineBehavior` already audits pipeline requests (commands by default; queries with `[Auditable]` or `AuditAllQueries`). Its entry has no list of backend steps.
- `OperationAuditOptions.FailureMode` defaults to `FailClosed`: a successful request returns `audit.write_failed` (`Internal`) when its write fails. The issue asks that a failing store never changes the response. The two differ (choice 3).
- The EF Core and ADO.NET stores serialize `OperationAuditEntry.Metadata` to JSON and read it back as `Dictionary<string, object?>`, so a nested value returns as `JsonElement`, not as the type written.
- `Encina.Security.Audit` references `Encina`, `Encina.DomainModeling` and `Encina.Messaging`.

**Standards**: ADR-036 (audit stores), ADR-062, ADR-054; GDPR Art. 5(2) and Art. 30 as context, no new legal claim.

**Affected packages**: `Encina.BFF` (modified); `Encina.Security.Audit` consumed.

**Provider category**: none of its own. Persistence is the existing operation audit store of each database provider.

---

## Design Choices

<details>
<summary><strong>1. Who writes the entry (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.BFF` writes its own entry with the step outcomes** | Answers the issue's question in one row | With `[Auditable]` on the composed query there are two rows for one request |
| **B) Rely on `AuditPipelineBehavior` on the composed query and on commands** | No code | No step list; a skipped or never-sent step leaves no trace |

### Chosen Option: **A - a BFF entry** (recommended, pending the maintainer)

### Rationale

A wins when a reviewer needs the fan-out of one request. B wins if per-request rows without steps are enough. Under B only documentation is delivered. Under A, the guide says to mark the composed query `[Auditable(Skip = true)]` if one row is wanted.

- Class: Dilemma

</details>

<details>
<summary><strong>2. One entry per aggregation or per step (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One entry per aggregation** | "What did this request touch" is one row; low volume | A backend's access is not queryable on its own |
| **B) One entry per step, sharing the correlation id** | Each backend access is its own record | Rows multiply by the fan-out |

### Chosen Option: **A - one per aggregation** (recommended, pending the maintainer)

### Rationale

The issue's own Dilemma. A wins for review; B wins when access to one backend must be reported alone.

- Class: Dilemma

</details>

<details>
<summary><strong>3. When the audit write fails (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Follow `OperationAuditOptions.FailureMode` (default `FailClosed`: a successful aggregation returns `audit.write_failed`)** | Same rule as every other operation audit; no data leaves without evidence; opt-out is explicit and logged | Contradicts the issue's acceptance line; a store outage stops reads |
| **B) Always keep the response and log the error code, as the issue says** | Availability of the gateway | A second failure rule; evidence is silently incomplete for the reader of the response |
| **C) A BFF option, defaulting to best effort** | Both behaviors offered | A third setting for one concept, with a weaker default than the store's |

### Chosen Option: **A - follow `FailureMode`** (recommended, pending the maintainer)

### Rationale

A wins where the audit is a compliance control. B wins for gateways whose audit is operational only. Under every option the aggregation's own `Left` is never replaced, and with a write route (#3620) a fail-closed answer arrives after the side effect, so the client retries with its idempotency key.

- Class: Dilemma

</details>

<details>
<summary><strong>4. Which requests are recorded (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Aggregations that reach the BFF aggregator** | Records what touched backends | Refusals before it (401, missing tenant, validation, pipeline authorization) are not in this trail |
| **B) Also refused attempts** | Denied access is evidence too | Needs hooks in endpoint mapping and authorization; anonymous noise |

### Chosen Option: **A - executed aggregations** (recommended, pending the maintainer)

### Rationale

A wins for "which backends were touched". B wins when denied attempts must be reported.

- Class: Dilemma

</details>

<details>
<summary><strong>5. Option on, but only the in-memory store registered (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Accept it and leave rejection of test-only implementations to #2382** | One owner of the rule | Until #2382 lands an in-memory audit trail can reach production |
| **B) Fail startup outside Development when `OperationAuditStoreRegistration.IsInMemoryDefault` matches** | Closed now | A second implementation of the #2382 rule |

### Chosen Option: **A - #2382 owns it** (recommended, pending the maintainer)

### Rationale

A wins if #2382 is delivered before 1.0. B wins if the gateway audit ships first.

- Class: Dilemma

</details>

<details>
<summary><strong>6. How it is enabled (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `BffOptions.AuditAggregations`, all routes** | One switch, as in the issue | Public catalog routes are recorded too |
| **B) The switch plus a per-route exclusion** | Less volume | One more concept; an exclusion can hide an access |

### Chosen Option: **A - one switch** (recommended, pending the maintainer)

### Rationale

A wins while volume is not a problem; B wins for high-traffic anonymous routes.

- Class: Dilemma

</details>

<details>
<summary><strong>7. How <code>Encina.BFF</code> reaches the store (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.BFF` references `Encina.Security.Audit`** | The issue's `options.AuditAggregations` works; one package | Every BFF user also takes `Security.Audit`, `DomainModeling` and `Messaging` |
| **B) A bridge package `Encina.BFF.Audit` over a recorder interface in `Encina.BFF`** | Pay for what you use | A package for two classes and a public interface |

### Chosen Option: **A - direct reference** (recommended, pending the maintainer)

### Rationale

A wins while BFF hosts normally run operation auditing. B wins if the gateway must stay thin. #383's package split (its D3) is also pending.

- Class: Dilemma

</details>

<details>
<summary><strong>8. Fields of the entry (Dilemma D8)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Action` = `Aggregate`, `EntityType` = route template, `EntityId` null, user, tenant, correlation id, times, the client type in `Metadata["bff.client_type"]` and the steps; no IP, user agent or payload** | Minimal personal data; every field the issue lists; matches "no header values" | No client address for investigations |
| **B) The fields of A plus IP address and user agent, as pipeline entries have** | Investigation value | More personal data in a second row |

### Chosen Option: **A - minimal** (recommended, pending the maintainer)

### Rationale

A wins under data minimisation. B wins when this row is the only audit of the request.

- Class: Dilemma

</details>

<details>
<summary><strong>9. How the step list is stored (Dilemma D9)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One string, `Metadata["bff.steps"]` = `order:ok;stock:skipped`; step names may not contain `:` or `;`** | Reads back identically from every store | Must be parsed to query one step |
| **B) A nested array of objects** | Structured | Returns as `JsonElement` from the JSON-backed stores, so readers differ from writers |

### Chosen Option: **A - flat string** (recommended, pending the maintainer)

### Rationale

A wins for round-trip fidelity across providers. B wins if reports query the JSON in the database. Step outcomes are `ok`, `failed`, `skipped`, `timed_out` and `cancelled` (a sibling cancelled by the first failure).

- Class: Dilemma

</details>

<details>
<summary><strong>10. Mapping the result to <code>AuditOutcome</code> (Dilemma D10)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) By ADR-062 category: `Forbidden`, `Unauthenticated` give `Denied`; `Internal`, `Unavailable`, `Timeout`, `UpstreamFailure`, `RateLimited`, `Cancelled` give `Error`; other categories `Failure`; the code goes in `ErrorMessage`** | Structured and testable | Differs from the pipeline behavior, which searches the message text |
| **B) Same text search as `AuditPipelineBehavior`** | Identical outcomes in both rows | Depends on message wording and never yields `Error` |

### Chosen Option: **A - by category** (recommended, pending the maintainer)

### Rationale

A wins for correctness. B wins if the two rows of one request must never disagree.

- Class: Dilemma

</details>

<details>
<summary><strong>11. A success with a skipped optional step (Dilemma D11)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Success`, with the skip visible in the step list and `encina.bff.partial` in `ErrorMessage`** | The response did succeed; partial answers are filterable | A reason code on a success row |
| **B) `Failure`** | Easy to find | Reports a delivered response as failed |

### Chosen Option: **A - success with reason code** (recommended, pending the maintainer)

### Rationale

The entry's contract allows a reason code on a success row. B wins if any missing backend must count as failure.

- Class: Dilemma

</details>

<details>
<summary><strong>12. A composed response answered from the cache (Dilemma D12)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Record only executed aggregations** | The trail means "backends were called" | A `[Cache]` hit gives data to a caller with no gateway entry, because the aggregator never runs |
| **B) With the option on, a startup failure for a composed query that is also `[Cache]`** | No unrecorded answer | The two features cannot be combined |
| **C) A BFF pipeline behavior outside the cache that records hits with no steps** | Every answer is recorded | Depends on behavior registration order, which must be proven; a second write path |

### Chosen Option: **A - executed aggregations** (recommended, pending the maintainer)

### Rationale

A wins for "which backends were touched", the issue's question. B wins where every access to the data must have evidence and caching is dispensable. C wins where both are required.

- Class: Dilemma

</details>

<details>
<summary><strong>13. Metric names (Dilemma D13)</strong></summary>

The issue names `encina.bff.aggregations_audited_total` and `encina.bff.audit_failures_total`; ADR-054 decision 4 forbids the `_total` suffix under every option. The issue's span `encina.bff.audit` with the attribute `bff.outcome` is planned as written.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Two counters, the issue's names without the suffix: `encina.bff.aggregations_audited` and `encina.bff.audit_failures`** | Matches the issue; a failure alert is one metric | Two instruments for one operation |
| **B) One counter `encina.bff.audits` with the tag `outcome`** | One instrument; ratio from one series | Differs from the names the issue asks for |

### Chosen Option: **A - two counters** (recommended, pending the maintainer)

### Rationale

A wins when dashboards follow the issue. B wins when the meter should stay small.

- Class: Dilemma

</details>

<details>
<summary><strong>14. Which store, and what never enters it</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The operation audit store; error codes only, never `EncinaError.Message`, payloads of backends or header values** | Complies; one queryable trail | No error detail in the trail |
| **B) A new gateway store, or storing messages** | More detail | A fourth audit store, or plaintext error messages |

### Chosen Option: **A**

### Rationale

The issue defines the feature as a record in the operation store, ADR-036 fixes the stores at three, and messages never reach plaintext storage.

- Class: Settled
- Settled by: AGENTS.md section 3 (`EncinaError.Message` never reaches plaintext storage); ADR-036; #3619

</details>

<details>
<summary><strong>15. Missing store and the clock</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An enabled gateway audit with no `IOperationAuditStore` fails at startup; times come from `TimeProvider`** | Complies | A host must register a store to use the option |
| **B) Skip silently when no store; read the system clock** | Simpler | Missing evidence; untestable time |

### Chosen Option: **A**

### Rationale

Registration completeness and the injected clock are binding rules.

- Class: Settled
- Settled by: AGENTS.md section 3 (registration completeness, `TimeProvider`)

</details>

<details>
<summary><strong>16. Scope, cancellation and transaction of the write</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) As `AuditPipelineBehavior` does: the store is resolved in a new scope per write, the write passes `CancellationToken.None`, and an ambient `System.Transactions` transaction is suppressed** | A cancelled or rolled-back request is still recorded | The store owns its own timeout |
| **B) Inject the store, pass the request token and enlist** | Simpler | Captive scoped dependency; the row is lost with the request |

### Chosen Option: **A**

### Rationale

It is the convention of the existing operation audit writer (`AuditPipelineBehavior.RecordAuditEntryAsync` and `WriteEntryAsync`).

- Class: Trivial
- Settled by: ADR-036 (the operation audit writers); `src/Encina.Security.Audit/AuditPipelineBehavior.cs` (`WriteEntryAsync`)

</details>

---

## Implementation Phases

Written for the recommended options. A different answer to D1, D2 or D7 changes the file list: re-plan. One pull request per phase, merged in order.

### Phase 1: Entry builder and recorder (PR 1, 11 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.BFF/Encina.BFF.csproj`: reference `Encina.Security.Audit`.
2. `Audit/BffAuditEntryBuilder.cs`: `internal static class`; `OperationAuditEntry Build(BffAuditSnapshot snapshot)`; `Audit/BffAuditSnapshot.cs`: record of client type, route template, steps (name, outcome), error (code and category), user, tenant, correlation id, start and end.
3. `Audit/BffAuditRecorder.cs`: `internal sealed class (IServiceScopeFactory, IOptions<OperationAuditOptions>, ILogger<BffAuditRecorder>, MultiTenancyMarker? multiTenancy = null)`; `Task<Either<EncinaError, Unit>> RecordAsync(BffAuditSnapshot)`; writes inside `TransactionScope(TransactionScopeOption.Suppress, TransactionScopeAsyncFlowOption.Enabled)`, in a new scope, with `CancellationToken.None`; a `Left` or exception from the store becomes `OperationAuditErrors.WriteFailed` under `FailClosed` and a logged success under `BestEffort`.
4. `Diagnostics/BffLog.cs`: 6865 write failed (error code), 6866 write threw (`ForLogging()`). `Diagnostics/BffDiagnostics.cs`: the counters of choice 13 and the span `encina.bff.audit` (attribute `bff.outcome`), emitted by the recorder; the tenant tag and attribute only when the marker says tenancy is on.
5. Manifest.
6. Tests: `BffAuditEntryBuilderTests.cs` (unit, asserts `bff.client_type`), `BffAuditRecorderTests.cs` (unit; a fake store returning `Left` and throwing, both failure modes; an ambient transaction that rolls back does not take the entry with it; counters and span through listeners), `BffAuditGuardTests.cs`, `tests/Encina.ContractTests/BFF/BffAuditEntryContractTests.cs` (the real builder and recorder against the real `InMemoryOperationAuditStore`: the entry read back holds every field, including client type and steps).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Issue #3619 on Encina.BFF (#383). Dilemmas D1-D13 must be answered first.
TASK: Execute the Phase 1 "Tasks" list.
KEY RULES: no message, payload or header value in the entry or logs; resolve the store in a new scope; TimeProvider; guard tests in Encina.GuardTests; CRAP <= 10; at most 15 files and 1500 lines.
REFERENCE FILES: src/Encina.Security.Audit/AuditPipelineBehavior.cs, src/Encina.Security.Audit/OperationAuditEntry.cs, src/Encina.Security.Audit/OperationAuditErrors.cs
```

</details>

### Phase 2: Wiring and opt-in (PR 2, 11 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `BffOptions.cs`: `bool AuditAggregations`; `BffOptionsValidator.cs`: with the option on, reject step names containing `:` or `;`.
2. `ServiceCollectionExtensions.cs`: register the recorder; a startup check fails when the option is on and no `IOperationAuditStore` is registered, in either registration order with `AddEncinaAudit` or a database store.
3. `Aggregation/ParallelAggregationExecutor.cs`: report every step's outcome, including cancelled siblings. `Aggregation/BffAggregator.cs`: build the snapshot after composition (success, `Left`, exception or cancellation) and call the recorder through the executor, so subclass constructors do not change; under `FailClosed` replace only a `Right`.
4. `PublicAPI.Unshipped.txt`, manifest, changelog fragment `3619-bff-gateway-audit.added.md`.
5. Tests: `BffAuditWiringTests.cs` (unit, with a `ValidateOnBuild` and `ValidateScopes` registration and the missing-store startup failure), an addition to the guard tests if a public signature changes, `BffAuditIntegrationTests.cs` (TestServer, stub backends, `InMemoryOperationAuditStore`: success, partial, mandatory failure, `FailClosed` and `BestEffort`).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Builder and recorder exist (Phase 1).
TASK: Execute the Phase 2 "Tasks" list.
KEY RULES: opt-in; the aggregation's own Left or exception is never replaced; one entry per aggregation; the write is outside step timeouts.
REFERENCE FILES: docs/plans/bff-api-gateway-implementation-plan-383.md, src/Encina.Security.Audit/ServiceCollectionExtensions.cs
```

</details>

### Phase 3: Documentation (PR 3, up to 8 files)

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.BFF/README.md` and the BFF guide (`docs-writer`): setup, the entry's fields, failure modes, the two-row note, that refusals before the aggregator are not recorded.
2. Justification files: `tests/Encina.LoadTests/BFF/BffAudit.md`, `tests/Encina.BenchmarkTests/BFF/BffAudit.md`, `tests/Encina.PropertyTests/BFF/BffAudit.md`. Contract tests are never justified away (AGENTS.md section 9); Phase 1 adds one.
3. `docs/INVENTORY.md` row.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: The feature works.
TASK: Execute the Phase 3 "Tasks" list.
KEY RULES: English, no hand-typed figures, justification file format of AGENTS.md section 9.
REFERENCE FILES: src/Encina.BFF/README.md, docs/features/read-auditing.md
```

</details>

### Per-file coverage targets

Modified files keep the #383 targets. New files (`-` = not applicable):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|:----:|:-----:|:--------:|:--------:|:-----------:|---------------|
| `Audit/BffAuditSnapshot.cs` | 90 | 0 | - | - | - | A positional record with no argument checks |
| `Audit/BffAuditEntryBuilder.cs` | 100 | 10 | 80 | - | - | A throw-only guard test reaches the null check, not the mapping body; unit and contract tests cover the mapping |
| `Audit/BffAuditRecorder.cs` | 95 | 20 | 60 | - | 70 | A throw-only guard test reaches constructor and argument checks only; the contract test drives the success path; the integration row lands in PR 2 |

---

## Research

### Relevant Standards & Specifications

| Standard | Reference | Relevance |
|----------|-----------|-----------|
| ADR-036 | `docs/architecture/adr/036-three-audit-stores.md` | Which store |
| ADR-062 | `docs/architecture/adr/062-error-category-contract.md` | Outcome mapping |
| GDPR Art. 5(2) | Accountability | Why access across systems is recorded |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `IOperationAuditStore`, `OperationAuditEntry`, `AuditOutcome` | `src/Encina.Security.Audit` | The record |
| `OperationAuditOptions.FailureMode`, `OperationAuditErrors` | `src/Encina.Security.Audit` | Failure rule and error |
| `OperationAuditStoreRegistration.IsInMemoryDefault` | `src/Encina.Security.Audit` | D5 option B |
| `AuditPipelineBehavior` | `src/Encina.Security.Audit` | Write semantics to copy |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.BFF` | `EventIdRanges.BFF` (6850-6879, to be registered by #383) | 6865-6866. 6850-6858 #383, 6859-6860 #199, 6861-6864 #3620. No new range; if #3620 has not merged, keep these ids reserved for it or renumber to the next free ids when it will not ship |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production | 11 | 3 new, 8 modified |
| Tests | 9 | unit, guard, contract, integration, 3 justifications |
| PublicAPI, manifest, changelog, docs | 6 | |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, Either<EncinaError,T>, rules in AGENTS.md. Encina.BFF comes from #383.
IMPLEMENTATION OVERVIEW: (1) snapshot, entry builder, recorder; (2) option, startup check, wiring; (3) documentation.
KEY PATTERNS: Dilemmas D1-D13 pending the maintainer; error codes only; FailureMode of the operation audit; EventIds 6865-6866; guard tests in Encina.GuardTests.
REFERENCE FILES: docs/plans/bff-api-gateway-implementation-plan-383.md, src/Encina.Security.Audit/AuditPipelineBehavior.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | An entry is never cached; cache hits of composed queries are design choice 12 |
| 2 | OpenTelemetry | ✅ | Counters of choice 13 and span `encina.bff.audit` |
| 3 | Structured Logging | ✅ | EventIds 6865-6866 |
| 4 | Health Checks | ❌ | `OperationAuditStoreHealthCheck` covers the store |
| 5 | Validation | ✅ | Startup check of option, store and step names |
| 6 | Resilience | ❌ | The store owns its retries and timeout |
| 7 | Distributed Locks | ❌ | No shared state |
| 8 | Transactions | ❌ | The write suppresses any ambient transaction (choice 16), so it is never part of one |
| 9 | Idempotency | ❌ | A replayed client request is a new access and is recorded |
| 10 | Multi-Tenancy | ✅ | `TenantId` from the request context; #383 denies a missing tenant |
| 11 | Module Isolation | ❌ | The BFF aggregates across modules |
| 12 | Audit Trail | ✅ | The feature |

---

## Prerequisites & Dependencies

| Prerequisite | State | Effect |
|--------------|-------|--------|
| #383 and its D1, D2, D3, D6 | Not started, pending the maintainer | Hard prerequisite; step outcomes depend on them |
| #2382 | Open, planned | Rejects the in-memory store outside Development (D5 A) |
| #3620 | Planned | Only for the EventId order and the retry note of choice 3 |

---

## Next Steps

1. The maintainer answers D1-D13 when work starts, including that choice 3 A changes the issue's acceptance line; record them in `## Maintainer Decisions`.
2. Open the three sub-issues after #383 merges.
