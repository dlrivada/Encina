# Implementation Plan: MongoDB transaction pipeline behavior (`UseTransactions`) on the shared transaction lease

> **Issue**: [#2988](https://github.com/dlrivada/Encina/issues/2988)
> **Type**: Feature
> **Complexity**: Medium (3 PRs, two packages)
> **Estimated Scope**: about 1,500 changed lines; 29 file changes across 3 PRs
> **Related**: [#718](https://github.com/dlrivada/Encina/issues/718) (MongoDB slice, source of the gap), [#2987](https://github.com/dlrivada/Encina/issues/2987), [#2382](https://github.com/dlrivada/Encina/issues/2382), [#2184](https://github.com/dlrivada/Encina/issues/2184), [#2826](https://github.com/dlrivada/Encina/issues/2826), [ADR-037](../architecture/adr/037-transactional-outbox.md), [ADR-048](../architecture/adr/048-inbox-record-vs-business-transaction.md), [ADR-050](../architecture/adr/050-modules-may-require-modules.md)

---

## Summary

ADO.NET, Dapper and EF Core have a `UseTransactions` option; MongoDB has none. This plan adds it: with the option on, a request runs in one client-session transaction of its DI scope.

**The shared lease, verified in `src/`**

- The contract is `ITransactionLeaseSource` and `ITransactionLease` (`src/Encina.Messaging/Transactions/`). It is provider neutral: `BeginOrJoinAsync`, `HasActiveTransaction`, `DbSystem`.
- On MongoDB the source is `MongoSessionAccessor` (`IMongoSessionAccessor`, `src/Encina.MongoDB/Transactions/`), registered scoped by both `AddEncinaMongoDB` overloads and `AddEncinaUnitOfWork`; `ITransactionLeaseSource` resolves to the same instance through `TryAddScoped`.
- Who owns: the first participant of a scope that calls `BeginOrJoinAsync` gets the owning lease and is the only one that commits. Later participants (unit of work, `TransactionalOutboxPipelineBehavior<,>`) join; a joiner's rollback makes the owner's commit return `transaction.rollback_only`.
- Who writes in the session: the outbox, inbox, saga and scheduled-message stores, the unit of work, and a handler that passes `CurrentSession` to the driver. Nothing else (#2987).

**What it implements**

- `EncinaMongoDbOptions.UseTransactions` (default `false`).
- The transaction behavior for MongoDB (home: choice 1), registered before the outbox and inbox behaviors.
- `MongoDbHealthCheck` reporting a standalone server when `UseTransactions` is on (today it looks only at `UseOutbox`; the issue's matrix says otherwise).
- Documentation and ADR updates.

**What it does not do**: no store changes (#2987), no startup validator (#2382), no commit retry, no recoverability on MongoDB (#2826), no tenant tags (#2676).

**Provider category**: database; the other 9 providers already have the option, so only MongoDB is added. **Affected packages**: `Encina.Messaging` (under choice 1 option A), `Encina.MongoDB`.

---

## Design Choices

Choices 8 to 12 are Settled or Trivial. Choices 1 to 7 are Dilemmas left to the maintainer; the phases are written for the recommended options.

<details>
<summary><strong>1. Where the behavior lives</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Change `Encina.Messaging.TransactionPipelineBehavior<,>` to take `ITransactionLeaseSource`** | One commit and rollback flow; the body already uses only members of the neutral contract (verified); relational tests keep compiling because `IDbTransactionAccessor` extends it | A public constructor changes; the behavior binds whatever registered `ITransactionLeaseSource` first (choice 4) |
| B) A MongoDB behavior in `Encina.MongoDB` taking `IMongoSessionAccessor` | No change to relational providers; cannot bind another database | Duplicates the flow; #2383 and #2184 must learn a third type |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when one behavior should serve the relational providers and MongoDB, which is why ADR-037 introduced the neutral source. B wins when an application combines MongoDB with a relational provider in one container, or when relational and MongoDB flows are expected to diverge (error labels, choice 7).

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Which requests run in a transaction</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Every request, queries included, as on ADO.NET and Dapper** | The inbox mark is atomic for every request; no marker to forget | Every request starts a session; long handlers meet the server's transaction time limit (60 s by default); on standalone every request fails |
| B) Only `ITransactionalCommand` or `[Transaction]` requests, as on EF Core | Queries pay nothing | A forgotten marker silently has no transaction |
| C) Every command, no queries | Queries pay nothing without a marker | A third rule that no other provider has |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- The issue asks for A. A wins where writes must never run outside a transaction; B wins where only a few operations need one and EF Core habits apply; C wins for read-heavy services. B and C cannot be built inside the shared behavior without changing the relational providers, so they imply choice 1 option B.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Startup enforcement of a deployment without transactions</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Interim of ADR-037: per-request `Left` plus an `Unhealthy` health check, until the validator of #2382 covers this row** | No new check to remove later | The host starts and fails per request |
| B) A MongoDB startup check in this feature that stops the host on a standalone server | Fails early | A server unreachable at startup needs its own rule; migrates to #2382 later |
| C) Wait for #2382 and declare an `IEncinaModuleRequirements` row | The ADR-050 mechanism itself | Blocks this feature; the #2382 plan leaves the Transactions row to a follow-up |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins where orchestrators watch health checks. B wins where a misconfigured host must never accept a request. C wins if the validator lands first. Under every option the per-request refusal of choice 8 stays.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Another provider already holds <code>ITransactionLeaseSource</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A startup check, when `UseTransactions` is on, that the scope's `ITransactionLeaseSource` is the scope's `IMongoSessionAccessor`; otherwise the host fails** | Order independent; no silent writes outside the transaction | One hosted service; an application with its own source is rejected |
| B) Document that one container has one transaction source | No code | With a relational provider registered first, the behavior opens a SQL transaction and MongoDB writes are immediate, with no error |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins for applications that mix providers, where B fails open. B wins where a custom or composite source is a supported use. Under choice 1 option B the problem does not arise and no check is added.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Stores that do not join the session (#2987)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Ship first and state exactly what joins** | Inbox, saga, outbox and scheduling become atomic for every request now | A handler writing through `AddEncinaRepository` still escapes the transaction |
| B) Block this feature on #2987 | The option means "everything" when it ships | Waits for a large debt item |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when handlers use the unit of work or pass `CurrentSession`. B wins when applications rely on the default repositories and would read `UseTransactions` as covering them. Under A the option's XML documentation and the README list what joins and what does not.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. A nested idempotent request inside an open transaction</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Accept and document: the inbox record of the inner message is inserted outside the session; if the transaction snapshot already started, the enlisted mark matches nothing and returns `Left`, so the whole request rolls back; the redelivery succeeds** | No inbox change; fails visibly | The first delivery of such a composition fails |
| B) Refuse an idempotent request when a transaction is already active | Deterministic error from the first run | Forbids a composition that works when no earlier operation took the snapshot |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- `InboxStoreMongoDB.MarkAsProcessedAsync` returns a `Left` when it matches no document (verified), and ADR-048 explains the snapshot. A wins where nested sends are rare and brokers redeliver; B wins where an HTTP caller sends nested idempotent commands and nothing redelivers. Making the mark independent is not an option (ADR-048). This case already exists inside a unit of work; the feature makes it reachable for every request.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Error of a write conflict raised inside the handler</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Keep today's behavior: an exception from the handler rolls back and returns `transaction.failed` with the exception** | Same on every provider | The `TransientTransactionError` label is not exposed as metadata, unlike a commit failure |
| B) Attach the driver's label to that error too | The caller can decide a retry the same way | Needs a provider seam in a neutral behavior |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins where callers inspect the exception; B wins where retry policy keys on error metadata.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Standalone server with <code>UseTransactions</code> on</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Left` `transaction.not_supported` before the handler runs; no opt-out** | Fails closed | Development needs a single-node replica set |
| B) Run without a transaction | Starts anywhere | Silent loss of atomicity |

### Chosen Option: **A**

### Rationale

- `MongoSessionAccessor` already returns this code (category `Internal`) and logs it. B is forbidden.

**Class:** Settled
**Settled by:** ADR-050 Transactions row (MongoDB without a replica set is forbidden); ADR-037 "MongoDB slice" (no development opt-out without an ADR-050 amendment)

</details>

<details>
<summary><strong>9. Commit retry</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) None; `transaction.commit_failed` carries the driver's error label** | Re-running is the application's decision | Transient errors reach the caller |
| B) Retry inside the behavior | Hides transient errors | Re-runs a business transaction without knowing it is safe |

### Chosen Option: **A**

### Rationale

- Already implemented in the accessor.

**Class:** Settled
**Settled by:** ADR-037 "MongoDB slice" (no commit retry) and ADR-029; the maintainer decision of 2026-10-22 on #718

</details>

<details>
<summary><strong>10. Pipeline position</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Registered before the outbox and inbox behaviors (and after recoverability once #2826 registers it)** | Both run inside the transaction; a retry begins a new one | Registration order matters until #2184 |
| B) After them | None | The inbox mark would run outside the transaction |

### Chosen Option: **A**

### Rationale

- `RegisterCommonServices` adds the behavior before `RegisterMessagingPatterns`.

**Class:** Settled
**Settled by:** ADR-048 (the mark joins the business transaction); ADR-050 Recoverability row (retries outside the transaction)

</details>

<details>
<summary><strong>11. Shape of the option</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `bool UseTransactions`, default `false`** | Same name and default as `MessagingConfiguration` | None |
| B) A nested options object | Room for settings | No setting exists to put in it |

### Chosen Option: **A**

### Rationale

- Opt-in, like every messaging pattern.

**Class:** Trivial
**Settled by:** convention of `MessagingConfiguration.UseTransactions` and AGENTS.md section 3 (patterns disabled by default)

</details>

<details>
<summary><strong>12. Health check and telemetry</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The health check treats `UseTransactions` like `UseOutbox`; the existing transaction activity, counter and log methods are reused** | No new instrument or EventId | The message of the health check class names two switches |
| B) New check and instruments | MongoDB-specific detail | Duplicates what exists |

### Chosen Option: **A**

### Rationale

- The same verdicts apply: standalone `Unhealthy`, unknown cluster `Degraded`, reason codes only.

**Class:** Trivial
**Settled by:** convention of `MongoDbHealthCheck.EvaluateTransactionSupport` and ADR-037 "Observability"

</details>

---

## Implementation Phases

Written for the recommended options. Merge order: PR 1, PR 2, PR 3. If #2184 lands first, PR 1 keeps its `[PipelineStage]` attribute; if #2826 lands first, register recoverability before the transaction behavior.

**Error codes**: none new. The existing `transaction.*` codes of `TransactionErrors` and `transaction.failed` are all `Internal` (ADR-062 R4).

### Phase 1: Behavior on the neutral lease source (PR 1)

> **Goal**: The shared behavior works with any lease source. **Size**: 8 files, about 450 lines. `Refs #2988`. Under choice 1 option B this PR is replaced by a MongoDB behavior inside PR 2 and recounted.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Messaging/TransactionPipelineBehavior.cs`: constructor `(ITransactionLeaseSource transactionSource, ILogger<TransactionPipelineBehavior<TRequest, TResponse>> logger)`; XML documentation names both relational and document sources. Body unchanged.
2. `src/Encina.Messaging/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Messaging.json`, `changelog.d/2988-transaction-behavior-lease-source.changed.md`.
3. Tests: `tests/Encina.GuardTests/Messaging/TransactionGuardTests.cs` (constructor nulls, new parameter name), `tests/Encina.ContractTests/Messaging/TransactionPipelineBehaviorContractTests.cs` (same contract over a source that is not an `IDbTransactionAccessor`), `tests/Encina.UnitTests/Messaging/Behaviors/TransactionPipelineBehaviorTests.cs` (a non-relational source: owner, joiner, `Left` from begin), `tests/Encina.PropertyTests/Messaging/Transactions/TransactionPipelineBehaviorPropertyTests.cs` (the real behavior over a recording source: commit if and only if the handler returns `Right` without throwing). The existing relational integration tests, including `ABACDecisionAuditTransactionIsolationTests`, compile unchanged and must stay green; they are the integration flag of this file.

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `TransactionPipelineBehavior.cs` | 95 | 25 | 85 | 70 | 80 | The current manifest numbers kept; guard tests in `TransactionGuardTests`; the new property test runs the real behavior over every outcome. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Issue #2988, plan docs/plans/mongodb-transaction-pipeline-behavior-implementation-plan-2988.md. Apply the maintainer's answer to choice 1 first.
TASK: Make Encina.Messaging.TransactionPipelineBehavior take ITransactionLeaseSource and add unit, guard, contract and property tests with a non-relational source.
KEY RULES: no change of behavior for ADO.NET and Dapper; PublicAPI lines; CRAP <= 10; max 15 files and 1500 lines.
REFERENCE FILES: src/Encina.Messaging/TransactionPipelineBehavior.cs, src/Encina.Messaging/Transactions/ITransactionLeaseSource.cs, src/Encina.Messaging/Outbox/TransactionalOutboxPipelineBehavior.cs
```

</details>

### Phase 2: `UseTransactions` on MongoDB (PR 2)

> **Goal**: The option, registration, startup check, health check and real-server proof. **Size**: 15 files, about 800 lines. `Refs #2988`.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.MongoDB/EncinaMongoDbOptions.cs`: `UseTransactions`, documented with the replica-set requirement and what joins (choice 5).
2. `src/Encina.MongoDB/ServiceCollectionExtensions.cs`: in `RegisterCommonServices`, before `RegisterMessagingPatterns`, register `TransactionPipelineBehavior<,>` as scoped `IPipelineBehavior<,>` and the startup check when the option is on.
3. `src/Encina.MongoDB/Transactions/MongoTransactionSourceStartupCheck.cs` (`internal sealed : IHostedService`, constructor `(IServiceScopeFactory scopes)`): throws `InvalidOperationException` with a fixed message when the scope's `ITransactionLeaseSource` is not its `IMongoSessionAccessor` (choice 4). It opens no connection. Under choice 3 option B the standalone rule goes into this same class, so the file count does not change.
4. `src/Encina.MongoDB/Health/MongoDbHealthCheck.cs`: transaction support is required when `UseOutbox` or `UseTransactions` is on.
5. `src/Encina.MongoDB/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.MongoDB.json`, `changelog.d/2988-mongodb-use-transactions.added.md`.
6. Tests: `tests/Encina.UnitTests/MongoDB/EncinaMongoDbOptionsTests.cs`, `tests/Encina.UnitTests/MongoDB/Transactions/MongoTransactionRegistrationTests.cs` (both overloads; order before outbox and inbox; nothing when off; `ValidateOnBuild` and `ValidateScopes` and a resolved closed behavior; the startup check passes alone and fails when another source was registered first), `tests/Encina.UnitTests/MongoDB/Health/MongoDbHealthCheckTests.cs`, `tests/Encina.GuardTests/MongoDB/ServiceCollectionExtensionsGuardTests.cs` (registration with the option on; null arguments), `tests/Encina.GuardTests/MongoDB/Health/HealthCheckGuardTests.cs` (check with the option on), `tests/Encina.GuardTests/MongoDB/Transactions/MongoTransactionSourceStartupCheckGuardTests.cs`, `tests/Encina.ContractTests/MongoDB/TransactionPipelineBehaviorMongoDBContractTests.cs` (the real accessor over a substituted client: commit, abort, standalone refusal), `tests/Encina.IntegrationTests/Infrastructure/MongoDB/Transactions/TransactionPipelineMongoDBIntegrationTests.cs`.
7. The integration file holds `[Collection("MongoDB-ReplicaSet")]` tests: commit and rollback of a request without notifications; the inbox mark commits and rolls back with the business write; one commit with outbox plus transaction behaviors; a unit of work joins; the nested idempotent case of choice 6. A second class in the same file, `[Collection("MongoDB")]` (standalone), asserts `transaction.not_supported`, that the handler did not run, and the `Unhealthy` check.

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `EncinaMongoDbOptions.cs` | 95 | 65 | 0 | 0 | 85 | The current manifest numbers; the guard registration test sets the new option. |
| `ServiceCollectionExtensions.cs` | 55 | 2 | 0 | 0 | 20 | The current manifest numbers; the new lines are run by unit, guard and integration tests. |
| `Health/MongoDbHealthCheck.cs` | 95 | 12 | 0 | 0 | 55 | The current manifest numbers; guard test in `HealthCheckGuardTests`. |
| `Transactions/MongoTransactionSourceStartupCheck.cs` | 100 | 30 | 0 | 0 | 60 | Unit tests reach both outcomes; guard tests the constructor; internal type with no contract surface; integration starts a real host. |
| `Transactions/MongoSessionAccessor.cs` | 95 | 2 | 55 | 50 | 75 | The current manifest numbers, unchanged file; listed because the behavior now drives it. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Issue #2988, plan Phase 2; PR 1 is merged. Apply the maintainer's answers to choices 2 to 7 first.
TASK: Add EncinaMongoDbOptions.UseTransactions, register the transaction behavior before the messaging patterns, add the source startup check, extend the health check, and prove it on a real replica set and a real standalone server.
KEY RULES: fail closed on standalone; no commit retry; no store changes (#2987); integration through the shared MongoDB-ReplicaSet and MongoDB collections, never a new per-class fixture and never a .md; never log EncinaError.Message; PublicAPI lines; changelog through mechanical-fixer; CRAP <= 10; max 15 files and 1500 lines.
REFERENCE FILES: src/Encina.MongoDB/ServiceCollectionExtensions.cs, src/Encina.MongoDB/Transactions/MongoSessionAccessor.cs, src/Encina.MongoDB/Health/MongoDbHealthCheck.cs, tests/Encina.IntegrationTests/Infrastructure/MongoDB/Outbox/OutboxAtomicityMongoDBTests.cs
```

</details>

### Phase 3: Documentation (PR 3)

> **Goal**: Pages, ADR notes and justifications. **Size**: 6 files, about 250 lines. `Fixes #2988`.

<details>
<summary><strong>Tasks</strong></summary>

1. `docs/features/transactional-outbox.md` and `src/Encina.MongoDB/README.md` (`docs-writer`): replace the "no `UseTransactions`" statements; state what joins the session and what does not (#2987), the replica-set requirement, the time limit and that a session is not used from parallel operations.
2. `docs/architecture/adr/037-transactional-outbox.md` and `048-inbox-record-vs-business-transaction.md`: dated amendments (the MongoDB statements about having no transaction behavior).
3. `tests/Encina.LoadTests/MongoDB/TransactionPipeline.md`, `tests/Encina.BenchmarkTests/MongoDB/TransactionPipeline.md`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Issue #2988, plan Phase 3; code is merged.
TASK: Document UseTransactions on MongoDB, amend ADR-037 and ADR-048 and add the load and benchmark justification files.
KEY RULES: docs through docs-writer; every identifier exists in src/; no claim that writes outside the session roll back.
REFERENCE FILES: docs/features/transactional-outbox.md, src/Encina.MongoDB/README.md, .claude/skills/encina-docs/SKILL.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Section | Requirement used here |
|----------|---------|-----------------------|
| ADR-037 | "MongoDB slice" | Session ownership, standalone refusal, no retry, transaction options |
| ADR-048 | MongoDB row | What the inbox enlists and why its reads are plain |
| ADR-050 | Transactions, Inbox, Recoverability rows | Replica set required; ordering |
| ADR-062 | R4 | Existing codes are `Internal` |
| ADR-054 | D4 | Tenant tags, delivered by #2676 |
| MongoDB manual | Transactions | Replica set or sharded cluster; 60 s default lifetime |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `ITransactionLeaseSource`, `ITransactionLease`, `TransactionErrors` | `src/Encina.Messaging/Transactions/` | The contract |
| `TransactionPipelineBehavior<,>` | `src/Encina.Messaging/TransactionPipelineBehavior.cs` | Commit and rollback flow |
| `MongoSessionAccessor`, `IMongoSessionAccessor` | `src/Encina.MongoDB/Transactions/` | Source and session |
| `AddOutboxInboxSagaSchedulingServices` | `src/Encina.Messaging/MessagingServiceCollectionExtensions.cs` | Registers outbox and inbox after the transaction behavior |
| `TransactionActivitySource`, `MessagingLog` transaction methods | `src/Encina.Messaging/` | Telemetry, unchanged |
| `MongoDbReplicaSetFixture` (`MongoDB-ReplicaSet`) | `tests/Encina.TestInfrastructure/Fixtures/` | Real transactions |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging`, `Encina.MongoDB` | none new | The behavior reuses the existing `MessagingLog` transaction methods and the accessor's existing log ids; the startup check throws and logs nothing. No change to `EventIdRanges.cs` |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production | 5 | Behavior, options, registration, startup check, health check |
| Tests | 12 | Four Messaging files, eight MongoDB files |
| PublicAPI, manifests, changelog | 6 | Two PublicAPI, two manifests, two fragments |
| Docs and justifications | 6 | MongoDB README, outbox page, two ADRs, two justification files |

Changes per PR: 8, 15, 6.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, pre-1.0. Issue #2988: UseTransactions on MongoDB over the shared transaction lease. Plan docs/plans/mongodb-transaction-pipeline-behavior-implementation-plan-2988.md.
IMPLEMENTATION OVERVIEW: PR 1 behavior on ITransactionLeaseSource; PR 2 MongoDB option, registration, startup and health checks, tests; PR 3 docs and ADR amendments.
KEY PATTERNS: fail closed on standalone; first participant owns the lease; no commit retry; transaction before outbox and inbox; real replica-set and standalone tests with shared collections; per-flag manifest targets; CRAP <= 10; max 15 files and 1500 lines per PR.
REFERENCE FILES: src/Encina.Messaging/TransactionPipelineBehavior.cs, src/Encina.MongoDB/Transactions/MongoSessionAccessor.cs, src/Encina.MongoDB/ServiceCollectionExtensions.cs, docs/architecture/adr/037-transactional-outbox.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | The behavior reads nothing. |
| 2 | OpenTelemetry | ✅ | The existing `Encina.Messaging.Transactions` activity (`db.system` is `mongodb`) and counter; tenant tags are #2676. |
| 3 | Structured Logging | ✅ | Existing `MessagingLog` and accessor log methods. |
| 4 | Health Checks | ✅ | `MongoDbHealthCheck` covers `UseTransactions` (Phase 2). |
| 5 | Validation | ❌ | No input. |
| 6 | Resilience | ❌ | No commit retry (choice 9); the application's recoverability policy decides, and MongoDB registers it with #2826. |
| 7 | Distributed Locks | ❌ | One session per scope. |
| 8 | Transactions | ✅ | The feature. |
| 9 | Idempotency | ✅ | The inbox processed mark joins the transaction for every request (ADR-048); limit in choice 6. |
| 10 | Multi-Tenancy | ⏭️ | Tenant database routing is #3676 and #1257; the session comes from the registered client. |
| 11 | Module Isolation | ❌ | Same client; module databases are reached through the same session. |
| 12 | Audit Trail | ❌ | No operator action; audit stores stay outside the session on purpose (#2987). |

---

## Prerequisites & Dependencies

| Item | Status | Effect |
|------|--------|--------|
| #718 MongoDB slice | Merged (the issue stays open) | Provides the accessor and the lease |
| #2987 | Open | Which other stores join (choice 5) |
| #2382 and its remaining rows | Planned | Later home of the startup rules (choice 3) |
| #2184 | Planned | Adds `[PipelineStage]` to the behavior |
| #2826 | Open | Recoverability must be registered outside the transaction |
| #2383 plan | Planned | Forbids this behavior with Marten; unchanged under choice 1 option A, one more type under B |
| #720 plan | Planned | Under its recommended option a saga compensation inside this behavior is refused; the same applies on MongoDB |
| #2559 | Open | Duplicate deliveries still write outbox rows; unchanged here |

**Risks**: every request now opens a session when the option is on; write conflicts surface as transient errors under concurrency; the nested case of choice 6.

---

## Next Steps

1. Review; link the plan from #2988.
2. The maintainer answers choices 1 to 7 when work starts.
3. PRs 1 to 3 in order.
