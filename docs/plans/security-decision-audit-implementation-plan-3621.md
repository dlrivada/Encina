# Implementation Plan: Audit the authorization decisions of `SecurityPipelineBehavior`

> **Issue**: [#3621](https://github.com/dlrivada/Encina/issues/3621)
> **Type**: Feature
> **Complexity**: Medium (4 phases, no database provider code, about 37 files, 3 pull requests)
> **Estimated Scope**: ~350-500 lines of production code + ~900-1,200 lines of tests
> **Milestone**: v0.18.0 — Integration & Platform Capabilities

---

## Summary

`SecurityPipelineBehavior<TRequest,TResponse>` decides access and leaves only logs, an activity and counters. This plan records each denial, and optionally each allowance, in the operation audit store (`IOperationAuditStore`, ADR-036). It is off by default.

Facts read from `origin/main` (2026-12-08):

- `Encina.Security` references only core `Encina`. `IOperationAuditStore` lives in `Encina.Security.Audit`, which references `Encina.DomainModeling` and `Encina.Messaging`.
- Roles, claims and anonymous checks are private methods of the behavior; only permission and ownership go through evaluator interfaces.
- The behavior still reads `ISecurityContextAccessor`. [#1705](https://github.com/dlrivada/Encina/issues/1705) (plan [security-context-population](security-context-population-implementation-plan-1705.md)) moves it to `IRequestContext.Identity` in its phase 5, which has not shipped (its phase 4, the ABAC enforcement and administration points, is merged).
- The ABAC decision audit ([#751](https://github.com/dlrivada/Encina/issues/751)) is shipped in `src/Encina.Security.ABAC/DecisionAudit/` and is the precedent for writing a decision record: isolated scope, suppressed transaction scope, bounded write, fail closed by default.
- `IOperationAuditStore` already has ADO.NET, Dapper, EF Core, MongoDB, Marten and in-memory implementations.
- `AuditPipelineBehavior` classifies outcomes from message text ([#1642](https://github.com/dlrivada/Encina/issues/1642)); this feature does not depend on it.

**Standards**: ADR-036, ADR-054, ADR-062; GDPR Art. 5(2) and Art. 32; SPEC-002.

**Affected packages**: `Encina.Security`, `Encina.Security.Audit`.

**Provider category**: none. The feature consumes `IOperationAuditStore` and adds no provider code.

**Pull request split** (for the recommended options; each builds and passes alone, at most 15 files and 1,500 lines):

| PR | Content | Files |
|----|---------|------:|
| 1 | `ISecurityDecisionAuditor.cs`, `SecurityDecisionRecord.cs`, `SecurityErrors.cs`, PublicAPI, manifest, record unit test, `SecurityCoreGuardTests` (modify), contract test of the error factory only | 8 |
| 2 | `SecurityOptions.cs`, `SecurityDecisionAuditFailureMode.cs`, `SecurityPipelineBehavior.cs`, `SecurityDiagnostics.cs`, `SecurityLogMessages.cs`, PublicAPI, manifest, EventId registry row, behavior unit test, `SecurityCoreGuardTests`, behavior contract test | 11 |
| 3 | `SecurityOptionsValidator.cs`, `SecurityDecisionAuditStartupCheck.cs`, `ServiceCollectionExtensions.cs`, `SecurityLogMessages.cs`, PublicAPI, manifest, validator unit test, DI unit test, `SecurityDecisionAuditStartupCheckGuardTests.cs`, `SecurityCoreGuardTests` | 10 |
| 4 | `Encina.Security.Audit`: csproj, `OperationAuditSecurityDecisionAuditor.cs`, `SecurityDecisionAuditStoreStartupCheck.cs`, `ServiceCollectionExtensions.cs`, `Log.cs`, PublicAPI, manifest, registry row, unit, guard, contract (of `ISecurityDecisionAuditor`) and integration tests | 12 |
| 5 | `Encina.Security` README, `docs/features/audit-tracking.md`, `docs/INVENTORY.md`, release notes, changelog fragment | 5 |

Merge order: PR 1 to PR 5 in order, all after #1705 phase 5. Between PR 2 and PR 3 a switched-on option with no auditor counts as a failed write, never as audited. A pull request that needs a test project reference counts that `.csproj` and still stays within 15 files.

---

## Design Choices

<details>
<summary><strong>1. Where the entry is written (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) In the behavior** | One place; covers every attribute, the default-authentication denial and later attributes | The behavior grows |
| **B) A decorator over the evaluators** | The behavior is unchanged | Only permission and ownership decisions have an evaluator; role, claim and anonymous denials are never recorded |

### Chosen Option: **A — in the behavior** (recommended, pending the maintainer)

### Rationale

- A wins when every denial must be recorded. B wins when only permission and ownership decisions matter.
- Under B the acceptance criterion "a denial produces exactly one audit entry" holds only for those two kinds.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Package arrangement (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Contract in `Encina.Security`; implementation over `IOperationAuditStore` in `Encina.Security.Audit`, which references `Encina.Security`** | `Encina.Security` keeps depending on core only; applications without auditing pull nothing | `Encina.Security.Audit` users get `Encina.Security`; one extra registration call |
| **B) `Encina.Security` references `Encina.Security.Audit`** (the issue's wording, and what ABAC does) | One package and one option to enable | Every `Encina.Security` user pulls the audit, domain modeling and messaging packages |
| **C) A bridge package** | Neither side changes its dependencies | One more package for two classes |

### Chosen Option: **A — contract here, implementation in Security.Audit** (recommended, pending the maintainer)

### Rationale

- A wins for pay-for-what-you-use. B wins when most security users also audit and one switch matters. C wins when neither package may gain a reference.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. An allowance whose record cannot be written (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Deny the request (`FailClosed`, default), with an explicit logged `BestEffort` opt-out** | No allowed access without its record; same default as the operation audit and the ABAC decision audit | An audit store outage stops requests when allowances are audited |
| **B) The allowance stands and the failure is logged (the issue's "Alternatives Considered" 5)** | Availability does not depend on the audit store | An access happens with no record although the application asked for one |

### Chosen Option: **A — fail closed with opt-out** (recommended, pending the maintainer)

### Rationale

- A wins for regulated resources. B wins when the trail is diagnostic and availability matters more.
- The issue marks this Settled, but AGENTS.md section 3 (gates fail closed) and the two existing audit defaults point the other way, so the maintainer decides. A denial is not affected by this choice (Design Choice 7).
- Under A the denial carries the error code of Design Choice 12, category `Internal` (ADR-062 R4). Under B neither that code nor `SecurityDecisionAuditFailureMode` is added.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Whether the entry names the resource (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No `EntityId`: only the fields the issue lists** | No value read from the request, so nothing personal can leak | "Refused which record" is answered only through the correlation id |
| **B) `EntityId` from `RequestMetadataExtractor.TryExtractEntityId`, as the operation audit does** | Names the resource | Reads the request payload; an id can be personal data |

### Chosen Option: **A — no resource id** (recommended, pending the maintainer)

### Rationale

- A wins for data minimisation. B wins when reviews need the resource and ids are opaque.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. An evaluator that throws (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No entry: the gate made no decision; the exception propagates as today** | The trail holds decisions only | A failed access attempt leaves no durable record |
| **B) An entry with outcome `Error` and the exception type, then rethrow** | The attempt is visible | Mixes faults into the decision trail |

### Chosen Option: **A — decisions only** (recommended, pending the maintainer)

### Rationale

- A wins when the trail answers "who was refused". B wins when it must show every attempt.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. A write that fails ambiguously (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A timeout, exception or `Left` is a failed write** | Simple and predictable | A late commit leaves a `Success` entry for a request that was then denied |
| **B) Confirm by looking the entry up by correlation id, as the ABAC recorder does** | Fewer false failures | An extra query on the failure path and more code |

### Chosen Option: **A — treat as failed** (recommended, pending the maintainer)

### Rationale

- A wins when store failures are rare. B wins when a false failure would deny allowed requests often.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Options, default and a denial whose record fails</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `AuditDecisions` (denials) off by default; `AuditAllowances` off and valid only with `AuditDecisions`; a denial stays denied with its original error when the record fails, and the failure is logged by code and counted** | Pay-for-what-you-use; a failed write never grants access | A denial can lack its record during an outage |
| **B) Audit on by default** | Nothing to enable | Needs a store in every application |

### Chosen Option: **A — opt-in; a denial never changes**

### Rationale

`AuditAllowances` without `AuditDecisions` fails options validation, because the issue offers allowances as an addition to denials.

**Class:** Settled
**Settled by:** AGENTS.md section 1 (opt-in) and section 3 (gates fail closed; errors never swallowed); issue #3621 "Summary" and "Proposed Solution".

</details>

<details>
<summary><strong>8. Missing auditor or store with the option on</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The host does not start; the in-memory store starts with a warning** | Misconfiguration is found at deployment | A start-up check per package |
| **B) Log and continue** | Never blocks start-up | Audit silently absent |

### Chosen Option: **A — fail at start-up**

### Rationale

`Encina.Security` checks that an `ISecurityDecisionAuditor` is registered; the implementation checks that an `IOperationAuditStore` resolves.

**Class:** Settled
**Settled by:** issue #3621 ("options validation fails at startup otherwise"); AGENTS.md section 3 (registration completeness); `ABACDecisionAuditStartupCheck`.

</details>

<details>
<summary><strong>9. Which identity the entry records</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `context.Identity` and `context.TenantId` of the request, after #1705 phase 5** | The entry names the identity the gate decided on | Waits for that phase |
| **B) `ISecurityContext` now** | No waiting | Written against a type that is being deleted; two identity channels can disagree today |

### Chosen Option: **A — the request identity (after phase 5)**

### Rationale

An anonymous or missing identity records a null user id. With tenancy off the tenant is null.

**Class:** Settled
**Settled by:** #1705 plan Design Choice 1 (one request context carries the identity; `ISecurityContext` is deleted); AGENTS.md section 1 (no legacy code).

</details>

<details>
<summary><strong>10. Which events produce an entry</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Every outcome the gate counts today: denials (attribute, default authentication, missing identity) and, if enabled, allowances; `[AllowAnonymous]` and ungated requests produce none** | Matches the existing authorization counters | A bypass is only in the logs |
| **B) Also record bypasses** | Fuller trail | Records requests on which nothing was decided |

### Chosen Option: **A — the gate's decisions**

### Rationale

The outcome recorded is the enforced one; a later feature that turns a denial into an allowance (break-the-glass, #1244) records what is enforced.

**Class:** Trivial
**Settled by:** `src/Encina.Security/SecurityPipelineBehavior.cs` (bypass returns before any decision, activity or counter); `ABACDecisionRecord.EnforcedOutcome`.

</details>

<details>
<summary><strong>11. Entry shape and write discipline</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The ABAC decision mapping and write rules** | One convention for decision entries | None |
| **B) A new shape** | Free design | Two conventions in one store |

### Chosen Option: **A — follow ABAC**

### Rationale

`Action = "SecurityDecision"`, `EntityType` = request type name, `Outcome` = `Denied` or `Success`, `ErrorMessage` = the stable error code (empty for an allowance), metadata `security.attribute` and `security.stage`. Over-length identifiers are hashed, not truncated. The write is awaited before the handler runs or the denial returns, in its own scope, with any ambient `TransactionScope` suppressed, not linked to the client's cancellation and bounded by a 5 second timeout. No message, claim value or payload is recorded. This entry is separate from the `AuditPipelineBehavior` entry of the same request, told apart by `Action`.

**Class:** Trivial
**Settled by:** `ABACDecisionAuditEntryMapper`, `AuditStoreABACDecisionRecorder`, `ABACDecisionAuditOptions.WriteTimeout`; AGENTS.md section 3 (`EncinaError.Message` never stored).

</details>

<details>
<summary><strong>12. Name of the error code for a denied unrecorded allowance (Dilemma D12)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A code in the `encina.authorization.*` family, such as `encina.authorization.decision_audit_failed`** | Keeps the package's documented family (`SecurityErrors`, `src/Encina.Security/README.md`: only `encina.authorization.*`); adapters and recoverability rules that key on the prefix treat it like other refusals | A store fault sits among authorization codes |
| **B) An own code outside the family, as ABAC's `abac.decision_audit_failed`** | Reads as an infrastructure fault | Brings back the second family that #1918 removed from this package |

### Chosen Option: **A — the authorization family** (recommended, pending the maintainer)

### Rationale

- A wins when callers must treat it as a refusal; B wins when operators must tell store faults apart by prefix. The category is `Internal` in both (ADR-062 R4), so hosts answer 500. The choice applies only under Design Choice 3 option A.

**Class:** Dilemma

</details>

---

## Implementation Phases

### Phase 1: Contract (PR 1)

<details>
<summary>Tasks</summary>

1. `src/Encina.Security/Abstractions/ISecurityDecisionAuditor.cs`: `ValueTask<Either<EncinaError, Unit>> RecordAsync(SecurityDecisionRecord record, CancellationToken cancellationToken = default)`; singleton-safe, never puts a message in its error.
2. `src/Encina.Security/SecurityDecisionRecord.cs`: `DecisionId`, `RequestType`, `Outcome` (`SecurityDecisionOutcome`: `Denied`, `Allowed`), `ReasonCode?`, `AttributeName?`, `UserId?`, `TenantId?`, `CorrelationId`, `StartedAtUtc`, `CompletedAtUtc`.
3. Under Design Choice 3 option A: `SecurityErrors.DecisionAuditFailed(Type requestType)` with the code of Design Choice 12 and `ErrorCategory.Internal`.
4. PublicAPI lines and manifest rows. The contract test of this pull request covers the error factory only; the interface contract test ships with its first implementation (PR 4).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT
Encina is pre-1.0, .NET 10. Issue #3621. #1705 phase 5 is merged. Read the maintainer's answers to Design Choices 1 to 6 and 12 first.
TASK
Add the auditor contract, the record and the error factory to Encina.Security with their tests.
KEY RULES
ADR-062 category on the new error; no reference to Encina.Security.Audit under option A of Design Choice 2; XML docs; guard tests in the same pull request.
REFERENCE FILES
src/Encina.Security.ABAC/DecisionAudit/IABACDecisionRecorder.cs, src/Encina.Security/SecurityErrors.cs
```

</details>

### Phase 2: Behavior, options, start-up check and observability (PRs 2 and 3)

<details>
<summary>Tasks</summary>

1. `SecurityOptions`: `AuditDecisions`, `AuditAllowances`, `AuditFailureMode` (new `SecurityDecisionAuditFailureMode`: `FailClosed`, `BestEffort`), `AuditWriteTimeout` (5 s, positive).
2. `SecurityPipelineBehavior`: optional constructor parameters `ISecurityDecisionAuditor? auditor = null` and `TimeProvider? timeProvider = null`; small private methods build and write the record so no changed method exceeds CRAP 10. A null auditor with the option on counts as a failed write.
   Authorization telemetry (counters, activity outcome, allowed or denied log) is emitted after the write and follows the enforced outcome, so a request denied for a failed record is never reported as allowed.
3. PR 3: `SecurityOptionsValidator : IValidateOptions<SecurityOptions>` (`AuditAllowances` requires `AuditDecisions`; positive timeout) and `SecurityDecisionAuditStartupCheck : IHostedService`, both registered by `AddEncinaSecurity`; the check also logs the `BestEffort` opt-out.
4. Counters `security.authorization.audited` (tag `security.outcome`) and `security.authorization.audit_failed` (tag error code), with the tenant tag when a tenant exists (ADR-054 D4); child activity `Security.DecisionAudit`. No user id or request value in tags.
5. `[LoggerMessage]` in the `Security` range: 8008 decision audit write failed (request type, outcome, error code), 8009 audit failure mode is `BestEffort`. If #4007 has moved the range, use the same offsets in the new one. Add the claims row to `docs/engineering/eventid-block-registry.md`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT
PR 1 is merged and #1705 phase 5 has moved the behavior to IRequestContext.Identity. #204 may also have changed the behavior's constructor: rebase on what main has.
TASK
Wire the auditor into SecurityPipelineBehavior with options, start-up check, diagnostics and logs.
KEY RULES
A denial keeps its original error whatever happens to the write; an allowance follows the failure mode; OperationCanceledException from the request still propagates, the write itself uses its own bounded token; ForLogging() for exceptions; DI test with ValidateOnBuild and ValidateScopes; TimeProvider only.
REFERENCE FILES
src/Encina.Security/SecurityPipelineBehavior.cs, src/Encina.Security.ABAC/DecisionAudit
```

</details>

### Phase 3: Implementation over the operation audit store (PR 4)

<details>
<summary>Tasks</summary>

1. `src/Encina.Security.Audit/OperationAuditSecurityDecisionAuditor.cs` (singleton): `(IServiceScopeFactory, IOptions<SecurityOptions>, TimeProvider, ILogger<>)`; maps and writes as in Design Choice 11; resolves the scoped store per write.
2. `AddEncinaSecurityDecisionAuditing()` registers it with `TryAdd` plus `SecurityDecisionAuditStoreStartupCheck`; `[LoggerMessage]` 5024 in-memory store in use, 5025 no store registered (`SecurityAudit` range; 5019-5023 are claimed by the #4384 plan; re-check before the pull request).
3. Project reference to `Encina.Security`.
4. The contract test of `ISecurityDecisionAuditor` against this class.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT
Encina.Security exposes ISecurityDecisionAuditor and calls it.
TASK
Implement it in Encina.Security.Audit over IOperationAuditStore with registration, tests and documentation.
KEY RULES
Never inject the scoped store into the singleton; a Left from the store returns a Left carrying only its code; both registration orders with a database store keep the database store; no payload, claim value or message stored.
REFERENCE FILES
src/Encina.Security.ABAC/DecisionAudit/AuditStoreABACDecisionRecorder.cs, src/Encina.Security.Audit/ServiceCollectionExtensions.cs
```

</details>

### Phase 4: Testing and verification (with every pull request)

<details>
<summary>Tasks</summary>

| File | Unit | Guard | Contract | Integration | Justification and guard test |
|------|-----:|------:|---------:|------------:|------------------------------|
| `SecurityPipelineBehavior.cs` | 90 | 70 | 60 | 0 | Manifest values kept; `tests/Encina.GuardTests/Security/Core/SecurityCoreGuardTests.cs` extended |
| `SecurityErrors.cs` | 95 | 80 | 95 | 0 | Manifest values kept; `SecurityCoreGuardTests` calls the new factory |
| `ServiceCollectionExtensions.cs` (Security) | 90 | 80 | 95 | 0 | Manifest guard and contract values kept; `SecurityCoreGuardTests` |
| `SecurityOptions.cs` | 100 | 0 | 0 | 0 | Properties only, no guarded parameters |
| `SecurityDecisionRecord.cs`, failure mode, interface | 100 | 0 | 0 | 0 | No executable guard code |
| `SecurityDecisionAuditStartupCheck.cs` | 100 | 80 | 0 | 0 | Unit and guard cases reach every branch; `SecurityDecisionAuditStartupCheckGuardTests` |
| `SecurityOptionsValidator.cs` | 100 | 80 | 0 | 0 | Pure rules; `SecurityCoreGuardTests` |
| `SecurityDecisionAuditStoreStartupCheck.cs` | 100 | 80 | 0 | 40 | Integration test of PR 4 starts a real host; guard test of PR 4 |
| `Diagnostics/SecurityDiagnostics.cs` | 90 | 0 | 0 | 0 | No per-file row today; behavior tests reach it; no argument checks to guard |
| `Diagnostics/SecurityLogMessages.cs` | 90 | 0 | 0 | 0 | No per-file row today; reached through the behavior and check tests; no argument checks to guard |
| `OperationAuditSecurityDecisionAuditor.cs` | 95 | 80 | 80 | 60 | `OperationAuditSecurityDecisionAuditorGuardTests`; contract tests run the real class |
| `ServiceCollectionExtensions.cs` (Security.Audit) | 92 | 82 | 0 | 40 | Manifest values kept; guard test of the new method |
| `Log.cs` (Security.Audit) | 0 | 0 | 0 | 0 | Manifest unit 0 kept: source-generated delegates without executable lines |

- Unit: one entry per denial for every attribute, default authentication and missing identity; none for bypass; allowance on and off; failing, throwing and timing-out store; denial unchanged; allowance per failure mode; options validation; telemetry with tenancy on and off.
- Integration: a real pipeline with the in-memory store, plus one database provider through the shared fixture; store coverage per provider belongs to the store's own tests.
- Property, load and benchmark: `.md` justification (no complex logic; opt-in path).

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT
Coverage is per flag and targets never go down.
TASK
Write the tests and manifest rows of the pull request and measure each flag.
KEY RULES
Real code; FakeTimeProvider; no Thread.Sleep; every non-zero guard target has its guard test in the same pull request; 0 warnings.
REFERENCE FILES
.github/coverage-manifest/Encina.Security.json, .github/coverage-manifest/Encina.Security.Audit.json, tests/Encina.UnitTests/Security
```

</details>

### Phase 5: Documentation and finalization (PR 5)

<details>
<summary>Tasks</summary>

1. `Encina.Security` README and `docs/features/audit-tracking.md` (through `docs-writer`): enabling, failure behaviour, what is recorded.
2. `docs/INVENTORY.md`, release notes under `docs/releases/`, `changelog.d/3621-security-decision-audit.added.md`; `ROADMAP.md` only if it lists the item. No ADR (follows ADR-036). XML docs and PublicAPI land with each pull request.
3. `dotnet build --configuration Release` with 0 errors and 0 warnings; all tests pass; per-flag targets measured.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT
PRs 1 to 4 of the plan for #3621 are merged.
TASK
Write the documentation, inventory, release note and changelog fragment, and verify the build.
KEY RULES
English; real API names only; never edit CHANGELOG.md; documentation through docs-writer.
REFERENCE FILES
.claude/skills/encina-docs/SKILL.md, docs/features/audit-tracking.md, changelog.d/README.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard or specification | Relevance | Where it applies |
|---------------------------|-----------|------------------|
| ADR-036 | Operation audit store purpose | Where the entry goes |
| ADR-062 | Error categories | The new error |
| ADR-054 D4 | Tenant on telemetry | Counters and activity |
| GDPR Art. 5(2), Art. 32 | Accountability and security | Motivation |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `SecurityPipelineBehavior` | `src/Encina.Security/` | Decision points |
| `IOperationAuditStore`, `OperationAuditEntry` | `src/Encina.Security.Audit/` | Storage |
| ABAC decision audit | `src/Encina.Security.ABAC/DecisionAudit/` | Mapping, write rules, start-up check |
| `SecurityDiagnostics` | `src/Encina.Security/Diagnostics/` | Meter and activity source |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Security` | `Security` 8000-8009: 8008, 8009 | Free: 8005-8007 are claimed by the #204 plan and 8004 is removed by #1705 |
| `Encina.Security.Audit` | `SecurityAudit` 5000-5099: 5024, 5025 | 5000-5012 used; 5013-5023 claimed by other plans; no new range |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| PR 1 | 8 | Contract |
| PR 2 | 11 | Behavior |
| PR 3 | 10 | Validation, start-up check, registration |
| PR 4 | 12 | Implementation |
| PR 5 | 5 | Documentation |

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt — all phases</summary>

```text
PROJECT CONTEXT
Encina is pre-1.0, .NET 10, ROP, fail-closed security gates, per-flag coverage. Issue #3621. Prerequisite: #1705 phase 5.
IMPLEMENTATION OVERVIEW
Five pull requests as in docs/plans/security-decision-audit-implementation-plan-3621.md. Do not start without the maintainer's answers to Design Choices 1 to 6 and 12.
KEY PATTERNS
Opt-in; a denial never changes; own scope and bounded write; no message, claim value or payload stored; startup fails without auditor or store; EventIds 8008-8009 and 5024-5025.
REFERENCE FILES
The plan, src/Encina.Security, src/Encina.Security.Audit, src/Encina.Security.ABAC/DecisionAudit
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | A decision is per request |
| 2 | OpenTelemetry | ✅ | Two counters and a child activity |
| 3 | Structured Logging | ✅ | 8008-8009 and 5024-5025 |
| 4 | Health Checks | ❌ | The audit store has its own health check |
| 5 | Validation | ✅ | Options validation and start-up checks |
| 6 | Resilience | ❌ | One bounded write; retries belong to the store |
| 7 | Distributed Locks | ❌ | No shared state |
| 8 | Transactions | ✅ | The audit write is kept out of the request's transaction |
| 9 | Idempotency | ❌ | One entry per decision; a redelivered request is a new decision |
| 10 | Multi-Tenancy | ✅ | The entry and telemetry carry the tenant |
| 11 | Module Isolation | ❌ | The decision is cross-module |
| 12 | Audit Trail | ✅ | This is the feature |

---

## Prerequisites & Dependencies

- [#1705](https://github.com/dlrivada/Encina/issues/1705) phase 5 (`Encina.Security` on the request identity; the second channel is deleted): prerequisite (Design Choice 9).
- [#204](https://github.com/dlrivada/Encina/issues/204): adds an attribute and a constructor dependency to the same behavior; whichever lands second rebases. The auditor needs no change for a new attribute.
- [#1244](https://github.com/dlrivada/Encina/issues/1244): its elevation hook is at the denial point; record the enforced outcome.
- [#2184](https://github.com/dlrivada/Encina/issues/2184): behavior order decides whether other behaviors see the denial; not required here.
- [#1642](https://github.com/dlrivada/Encina/issues/1642): outcome classification of the other audit behavior; independent.

---

## Next Steps

1. Link this plan from #3621 and label it `needs-decision` (Design Choices 1 to 6 and 12).
2. The orchestrator updates the issue body: it names the span `Encina.Security.Audit` (this plan uses `Security.DecisionAudit` on the `Encina.Security` source), and under Design Choice 2 option A its one-call snippet also needs `AddEncinaSecurityDecisionAuditing()`.
3. After #1705 phase 5, re-check the behavior and brief PR 1.
