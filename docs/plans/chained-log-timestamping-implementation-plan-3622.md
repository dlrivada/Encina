# Implementation Plan: Automatic RFC 3161 time-stamping of chained-log entries on the 10 database providers

> **Issue**: [#3622](https://github.com/dlrivada/Encina/issues/3622)
> **Type**: Feature
> **Complexity**: High (8 phases, 10 database providers, one new package, about 170 files, 16 pull requests)
> **Estimated Scope**: ~1,400-1,900 lines of production code + ~2,200-2,800 lines of tests
> **Milestone**: v0.17.0 — Compliance Lifecycle
> **Parent EPIC**: [#1186](https://github.com/dlrivada/Encina/issues/1186) (SPEC-002)

---

## Summary

Entries of an opted-in chained-log partition get an RFC 3161 token after they commit, with no application code. The token is stored with the chain on the 10 database providers and can be verified later.

Facts read from `origin/main` (`736681995`, 2026-12-08):

- Neither prerequisite exists in `src/` yet: there is no `Encina.ChainedLog` and no `Encina.Compliance.Evidence`. Everything this plan names from them comes from the merged plans of [#1240](chained-log-implementation-plan-1240.md) and [#1241](trusted-timestamp-signature-implementation-plan-1241.md); each pull request re-reads the shipped code first.
- `IRequestContextScopeFactory.RunAsServiceAsync` (`src/Encina/Identity/IRequestContextScopeFactory.cs`) runs background work as a declared service identity with a given tenant.
- The #1241 plan keeps automatic stamping out of its scope under its Design Choice 4, option A, which is itself a pending Dilemma. If the maintainer chooses option B there, this plan is the work that option describes; nothing below treats that choice as settled.

**Standards**: RFC 3161; Ley 41/2002 art. 14; LOPDGDD art. 32.4; SPEC-002 REQ-047, REQ-061 (AC-043), REQ-062 (AC-044).

**Affected packages**: `Encina.ChainedLog` (storage contract), `Encina.ADO.{SqlServer,PostgreSQL,MySQL}`, `Encina.Dapper.{SqlServer,PostgreSQL,MySQL}`, `Encina.EntityFrameworkCore`, `Encina.MongoDB`, a new package for the service (Design Choice 2), `Encina` (one EventId range).

**Provider category**: Database (10), AGENTS.md section 5.

**Pull request split** (written for the recommended options; each pull request builds and passes alone and stays within 15 files and 1,500 lines):

| PR | Content | Files |
|----|---------|------:|
| 1 | `IChainedLogTimeStampStore`, two model files, `ChainedLogErrors`, in-memory chain store (modify), `AddEncinaChainedLog` registration (modify), PublicAPI, manifest; unit, property, guard, contract-suite and DI tests | 13 |
| 2-4 | ADO.NET on SQL Server, PostgreSQL, MySQL: store, registration, script, `000_CreateAllTables.sql`, PublicAPI, manifest; unit, guard, contract, DI and integration tests | 11 each |
| 5-7 | Dapper on SQL Server, PostgreSQL, MySQL: same set | 11 each |
| 8 | EF Core: store, entity, configuration, model builder extension, registration, PublicAPI, manifest; unit, guard, contract, DI and three integration classes | 14 |
| 9 | MongoDB: store, document, index creation, registration, PublicAPI, manifest; unit, guard, contract, DI and integration tests | 11 |
| 10 | Package skeleton: csproj, `Encina.slnx`, two PublicAPI files, README, manifest, options, validator, errors; unit and guard tests; `ProjectReference` in the unit and guard test projects | 13 |
| 11 | Verifier, notification, PublicAPI, manifest; unit, guard, contract and integration tests; `ProjectReference` in the contract and integration test projects | 10 |
| 12 | Service, diagnostics, log messages, `EventIdRanges.cs`, core `PublicAPI.Unshipped.txt`, `EncinaEventIdAllocationTests`, `eventid-block-registry.md`, package PublicAPI, manifest; unit, telemetry (in-memory exporter), guard, property and integration tests; `ProjectReference` in the property test project | 15 |
| 13 | Registration extension, start-up check, health check, PublicAPI, manifest; DI, health, guard and integration tests | 9 |
| 14 | End-to-end integration with a fake authority: one base class and one class per provider | 11 |
| 15 | Load and benchmark justification files | 2 |
| 16 | Documentation: feature page, package READMEs, `docs/INVENTORY.md`, release notes, changelog fragment | 6 |

Merge order: PR 1 after the pull requests of #1240 that create the chain stores; PRs 2 to 9 after PR 1 and the matching #1240 provider pull request; PR 10 after PR 1 and the #1241 pull requests that ship `ITimeStampAuthority` and its chained-log hook; then 11, 12, 13; PR 14 after PRs 2 to 9 and 13. A change the #1241 hook turns out to need is its own pull request before PR 12.

**Dependence on the pending Dilemmas of the #1241 plan** (nothing here decides them):

- Its Design Choice 6 option A (hooks in `Encina.Compliance.Evidence`, which then references `Encina.ChainedLog`): the independence argument for option A of this plan's Design Choice 2 does not hold, and option B there costs no new dependency. Its option B (satellite `Encina.Compliance.Evidence.ChainedLog`, the very name proposed here): the service goes into that satellite, PR 10 modifies it instead of creating a package, and PR 10 waits for it. Its option C (hooks inside the primitives): the service package references the hook in `Encina.ChainedLog`.
- Its Design Choice 4 option B (automatic stamping inside #1241): this plan replaces that work and the explicit hook may not exist; PR 12 then calls `ITimeStampAuthority.RequestAsync` with the digest of Design Choice 9 and PR 10 waits only for the authority.

---

## Design Choices

<details>
<summary><strong>1. Where the token is stored (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Nullable columns on the entry row** | One read; no new table | Needs the only update the log would ever allow; `REVOKE UPDATE` on the entries table is lost; contradicts the "entry rows are never updated" rule of the #1240 plan, which would have to change |
| **B) A companion table `ChainedLogTimeStamps (TenantId, PartitionKey, Sequence, Token, GenerationTimeUtc, AttachedAtUtc)`, primary key on the first three** | Entries stay insert-only; the primary key makes attaching idempotent | One more table and a join per provider |

### Chosen Option: **B — companion table** (recommended, pending the maintainer)

### Rationale

- A wins when one read of the entry with its token matters most. B wins when the "no update or delete on entries" guarantee must hold at database level.
- The issue lists this as an open Dilemma. Under A, PRs 2 to 9 alter `ChainedLogEntries` and add an update statement instead of a table.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Which package holds the stamping service (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) New package `Encina.Compliance.Evidence.ChainedLog`** | The RFC 3161 client and the chained log stay independent of each other's extras; opt-in by reference | One more package |
| **B) Inside `Encina.Compliance.Evidence`** | One package for time-stamping | Every user of the client pulls the chained log and the hosting abstractions |
| **C) Inside `Encina.ChainedLog`** | Found next to the log | The neutral primitive would depend on an evidence package |

### Chosen Option: **A — new package** (recommended, pending the maintainer)

### Rationale

- A wins for pay-for-what-you-use. B wins when every user of time-stamping also uses the chain. C wins only if stamping is to be a feature of the log itself.
- The comparison depends on Design Choices 4 and 6 of the #1241 plan, both pending; the Summary states how each answer changes this one.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Shape of the storage contract (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A separate `IChainedLogTimeStampStore` in `Encina.ChainedLog` (attach, list pending, get, pending summary); the token is opaque bytes** | The #1240 contract and its implementers are untouched; an application-written chain store keeps compiling | A second interface per provider |
| **B) New members on `IChainedLogStore` (the issue's wording)** | One interface per provider | Every implementer must implement stamping; all providers and the in-memory store change in one pull request, which exceeds the size limit |

### Chosen Option: **A — separate interface** (recommended, pending the maintainer)

### Rationale

- A wins when chain stores exist that never stamp. B wins when stamping is considered part of every chain store.
- Under B, PR 1 would add default interface members and each provider pull request would override them.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. How the service learns which tenants have pending entries (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The store lists pending chains `(tenant, partition)` across all tenants for the configured partitions, only for a caller running as this feature's declared service identity with no tenant; each chain is then processed in its own tenant scope** | No tenant list to maintain; no chain is forgotten | A public member reads partition keys of every tenant, and a partition key can identify a subject |
| **B) The application supplies the tenant ids (an option or a callback)** | No query crosses tenants | A tenant missing from the list is silently never stamped |

### Chosen Option: **A — the store lists pending chains** (recommended, pending the maintainer)

### Rationale

- A wins when tenants are created at runtime. B wins when isolation rules forbid any cross-tenant statement, even over keys only.
- Under A the listing returns keys, counts and the oldest append time, never digests, references or attributes. It fails closed: no identity is `Left(chainedlog.timestamp_listing_unauthenticated)` (`Unauthenticated`), any other identity or an ambient tenant is `Left(chainedlog.timestamp_listing_forbidden)` (`Forbidden`, ADR-062 R6). The service and the health check call it inside that service scope. A two-tenant test shows that a caller of tenant A cannot list.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Several hosts running the service (Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Take an `IDistributedLockProvider` lock per chain when one is registered; attach is idempotent in any case** | Avoids paying twice for a token in the usual multi-host setup; works without a lock provider | Behaviour differs with the registration |
| **B) Require a lock provider when stamping is enabled** | One behaviour | A single-host application must register one |
| **C) Idempotent attach only** | Simplest | Hosts request duplicate tokens, which may be billed |

### Chosen Option: **A — lock when registered** (recommended, pending the maintainer)

### Rationale

- A wins for mixed deployments. B wins when tokens come from a paid qualified authority and a duplicate must not happen by configuration mistake. C wins when the authority is free.
- The issue marks this Settled, but its text names two alternatives, so it is recorded as open. In every option a second token for an entry is discarded.
- A lock fault (an exception from `TryAcquireAsync` or `ExtendAsync`; a null handle only means contention) never leads to unlocked work: the chain is skipped, logged and counted. The lease is extended after each entry, so a batch of 100 cannot outlive it; a failed extension stops the chain.
- The lock resource is `encina:chainedlog-timestamp:{tenant}/{partition}` with each segment percent-encoded; the tenancy-off tenant is the empty segment, which no real tenant can produce (#1240 Design Choice 2), so no two chains share a key.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. What a failed stamp does to the rest of the chain (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Stop that chain for the cycle; continue with other chains** | Tokens are obtained in sequence order; a failing authority is not called once per entry | One entry that always fails blocks its chain until fixed |
| **B) Continue with the next entries of the chain** | One bad entry does not delay the others | Many failing calls while the authority is down; gaps in stamped sequence |

### Chosen Option: **A — stop the chain for the cycle** (recommended, pending the maintainer)

### Rationale

- A wins when failures are the authority or the configuration, which fail every entry alike. B wins when failures are specific to one entry.
- In both, the entry stays pending, the failure is logged by code and counted, and nothing is marked stamped.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Default pending age after which the health check is Degraded (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) 15 minutes** | Notices an outage quickly | Noisy with a slow or rate-limited authority |
| **B) 24 hours** | Quiet | An outage is seen late |
| **C) No default: the application sets it, start-up fails otherwise** | Forces a conscious choice | One more mandatory option |

### Chosen Option: **A — 15 minutes** (recommended, pending the maintainer)

### Rationale

- A wins when evidential time must be close to the append. B wins for batch-oriented chains. C wins when no default is defensible for evidence.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Which partitions and entries are stamped</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) None by default; every entry without a token of each configured partition, including entries appended before opting in, oldest first** | Opt-in; complete evidence for an opted-in partition | A large backlog is stamped after opting in |
| **B) Every partition by default** | No configuration | Calls a possibly paid service without being asked |

### Chosen Option: **A — configured partitions only**

### Rationale

The issue asks for it, and every feature is opt-in. The backlog size is documented.

**Class:** Settled
**Settled by:** AGENTS.md section 1 (every feature opt-in); issue #3622 "Alternatives Considered" 2 and "Proposed Solution" (stamps entries that have no token, oldest first).

</details>

<details>
<summary><strong>9. The digest sent to the authority</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `SHA-256(entry-hash bytes)`, produced by the chained-log hook of #1241** | Valid for any `IChainHasher`, including a keyed or application-supplied one; one derivation for explicit and automatic stamping | One extra hash |
| **B) The entry hash itself (the issue's wording)** | No extra hash | The imprint must name its algorithm and match its length; a custom or keyed hasher gives no valid algorithm |

### Chosen Option: **A — SHA-256 over the entry hash**

### Rationale

The #1240 plan lets an application supply its own hasher, so only A always yields a valid message imprint. The service calls the #1241 hook rather than deriving the digest again. The hook compares the entry tenant with the ambient one: the pull request that adds the service verifies that the chain's empty tenant key matches "no tenant", and fixes the hook there if it does not.

**Class:** Settled
**Settled by:** RFC 3161 section 2.4.1 (`messageImprint` names the hash algorithm of `hashedMessage`); #1240 plan Design Choice 3 (pluggable hasher).

</details>

<details>
<summary><strong>10. Tenant context of the background work</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One `RunAsServiceAsync` scope per chain, with the chain's tenant, under a service identity declared by the registration** | The authority resolves that tenant's endpoint and credential; the identity is gone when the work ends | A service identity to declare |
| **B) Set the ambient context directly** | Fewer calls | Not the sanctioned way to run background work; the scope would outlive the work |

### Chosen Option: **A — a service scope per chain**

### Rationale

A chain with the empty tenant key opens a scope without tenant. With tenancy required and an empty key, the authority refuses (`evidence.tenant_required`) and the entry stays pending (fail closed). A refused scope is a failure of that chain, logged by code.

**Class:** Settled
**Settled by:** `src/Encina/Identity/IRequestContextScopeFactory.cs` ("the only way to run code as a declared service"); SPEC-002 REQ-061 and AC-043; AGENTS.md section 3 (fail closed).

</details>

<details>
<summary><strong>11. Timing and failure semantics</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A hosted service stamps committed entries; the append never waits and never fails because of stamping; the network call is outside any transaction** | No network call under the chain's head-row lock; survives a crash because pending is derived from stored state | Evidence time is later than append time |
| **B) Stamp inside the append** | Time closer to the append | Holds a database lock during a network call; an authority outage stops appends |

### Chosen Option: **A — after commit, in the background**

### Rationale

The loop is a `PeriodicTimer` that catches per iteration; cancellation ends it. A `Left` from the authority, the store or the publisher is never reported as success. Reads use the provider's default committed isolation, never dirty reads.

**Class:** Settled
**Settled by:** AGENTS.md section 3 (background loops and timers; errors are never swallowed in background infrastructure); issue #3622 "Motivation" and "Alternatives Considered" 3.

</details>

<details>
<summary><strong>12. Cycle interval and batch size</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) 30 seconds and 100 entries, both configurable and validated** | Same as the outbox processor | May need tuning for a rate-limited authority |
| **B) Values specific to stamping** | Tunable from the start | No basis for other numbers |

### Chosen Option: **A — outbox defaults**

### Rationale

`BatchSize` below 1 and a non-positive interval fail validation at start-up.

**Class:** Trivial
**Settled by:** `src/Encina.Messaging/Outbox/OutboxOptions.cs` (`ProcessingInterval` 30 s, `BatchSize` 100).

</details>

<details>
<summary><strong>13. Reading and verifying a stored token, and the notification</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A verifier that loads the entry and token, recomputes the digest and calls `ITimeStampAuthority.VerifyAsync`; a bad token is `Right(IsValid = false)`; no token is `Left` `NotFound`; `ChainedLogEntryStampedNotification` is published after the attach succeeds** | Matches how the sibling plans report bad evidence; the notification never claims a token that was not stored | A second notification next to the one of the #1241 hook |
| **B) A bad token is a `Left`** | One failure path | "The check ran and failed" and "the check could not run" become the same |

### Chosen Option: **A — Right for a bad token**

### Rationale

The verifier does not verify the chain; `IChainedLog.VerifyAsync` does. A `Left` from `Publish` is logged by code and counted; the stored token stays.

**Class:** Trivial
**Settled by:** `IAuditAttestationProvider.VerifyAsync` (returns a verification result for a bad receipt); #1240 plan Design Choice 7; AGENTS.md section 3 (errors never swallowed).

</details>

<details>
<summary><strong>14. Name of the service identity the registration declares (Dilemma D8)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Fixed name `chainedlog-timestamping`** | One name in audit records and documentation | Can collide with an application's own service identity |
| **B) An option with that default** | The application can avoid a collision or follow its naming | The name in audit records differs between applications |

### Chosen Option: **A — fixed name** (recommended, pending the maintainer)

### Rationale

- A wins when records must be recognisable across applications; B wins when an application governs its identity names. The name is written to records as `service:<name>`; the `encina.` prefix is reserved and not used.

**Class:** Dilemma

</details>

---

## Implementation Phases

### Phase 1: Storage contract and in-memory implementation (PR 1)

<details>
<summary>Tasks</summary>

1. `src/Encina.ChainedLog/Abstractions/IChainedLogTimeStampStore.cs`, all `ValueTask<Either<EncinaError, T>>` with a `CancellationToken`: `AttachAsync(StoredTimeStamp)` returning `AttachOutcome` (`Attached`, `AlreadyAttached`); `GetAsync(tenantId, partitionKey, sequence)`; `ListPendingAsync(tenantId, partitionKey, take)` in sequence order; `ListPendingChainsAsync(partitions)` (Design Choice 4) returning tenant, partition, pending count and oldest `AppendedAtUtc`.
2. `Model/StoredTimeStamp.cs` (`TenantId`, `PartitionKey`, `Sequence`, `Token` bytes, `GenerationTimeUtc`, `AttachedAtUtc`), `Model/PendingChain.cs`.
3. `ChainedLogErrors` gains, with ADR-062 categories: `chainedlog.timestamp_attach_failed` and `chainedlog.timestamp_read_failed` (`Internal`, R4); `chainedlog.timestamp_entry_not_found` (`NotFound`, R1: attach to a sequence that does not exist); `chainedlog.timestamp_not_found` (`NotFound`, R1). Provider exceptions become `Left` with the exception type only; `OperationCanceledException` propagates.
4. The in-memory chain store implements the interface; `AddEncinaChainedLog` registers it with `TryAdd` as the same instance as the chain store, with the start-up rule of #1240 (the in-memory store fails the host outside development) and a DI test with `ValidateOnBuild` and `ValidateScopes`.
5. Listing gate of Design Choice 4 with its two error codes and a two-tenant test; contract suite base class; property test (any interleaving of attaches keeps one token per entry); PublicAPI and manifest rows.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT
Encina is pre-1.0, .NET 10, nullable enabled. Encina.ChainedLog (plan #1240) must already be on main; read its shipped types first.
TASK
Add IChainedLogTimeStampStore, its models and error codes, the in-memory implementation and the store contract suite (Phase 1 of the plan for #3622).
KEY RULES
Either<EncinaError, T> everywhere; every error through EncinaErrors.Create with an ErrorCategory (ADR-062); tenancy off is the empty tenant key; attach is idempotent; no regulation-named type; TimeProvider for AttachedAtUtc; guard tests for every public member with parameters.
REFERENCE FILES
src/Encina.ChainedLog, docs/plans/chained-log-implementation-plan-1240.md, docs/plans/chained-log-timestamping-implementation-plan-3622.md
```

</details>

### Phase 2: Schema (PRs 2 to 9)

<details>
<summary>Tasks</summary>

1. Table `ChainedLogTimeStamps` (Design Choice 1) with the key types, lengths and binary collations of `ChainedLogEntries` (#1240 Phase 4); `Token` as `VARBINARY(MAX)`, `BYTEA`, `LONGBLOB`; timestamps with millisecond precision. The token itself is authoritative for the generation time.
2. EF Core entity and configuration; MongoDB document and unique index on tenant, partition, sequence.
3. Script numbers are the next free ones when the pull request opens; the Dapper scripts equal the ADO.NET ones.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT
The chain tables of #1240 exist. Each provider pull request adds one companion table.
TASK
Write the ChainedLogTimeStamps schema for the provider of the pull request.
KEY RULES
Insert-only table; same key collation as ChainedLogEntries; parameters only; next free script number; no update or delete statement on ChainedLogEntries.
REFERENCE FILES
the ChainedLog scripts, entities and documents shipped by #1240
```

</details>

### Phase 3: The 10 provider stores (PRs 2 to 9)

<details>
<summary>Tasks</summary>

1. `ChainedLogTimeStampStoreADO`, `ChainedLogTimeStampStoreDapper`, `ChainedLogTimeStampStoreEF`, `ChainedLogTimeStampStoreMongoDB` in each provider's `ChainedLog/` folder.
2. Attach: insert that ignores only the duplicate key (`IF NOT EXISTS` under `UPDLOCK, HOLDLOCK`; `ON CONFLICT DO NOTHING`; `ON DUPLICATE KEY UPDATE` no-op, never `INSERT IGNORE`; MongoDB duplicate-key on the unique index) and reports `AlreadyAttached`; it first checks that the entry exists. EF Core uses SQL on the context connection and never `SaveChangesAsync`.
3. Pending: left anti-join of entries and tokens, filtered by the configured partitions, ordered by sequence with provider paging; MongoDB uses `$lookup`.
4. Registered by the same provider registration that registers the chain store; a database store wins over the in-memory default in any order; DI test with `ValidateOnBuild` and `ValidateScopes`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT
IChainedLogTimeStampStore exists (Phase 1). Copy structure and connection handling from the chain store of the same provider.
TASK
Implement the store of one provider with its registration and tests.
KEY RULES
Async calls with CancellationToken only; idempotent attach; never touch ChainedLogEntries rows; tenant and partition compared byte-wise; provider exceptions become Left with the exception type; shared [Collection] fixtures.
REFERENCE FILES
the ChainedLogStore of the same provider, tests of the same collection
```

</details>

### Phase 4: Service package: options, verifier, notification (PRs 10 and 11)

<details>
<summary>Tasks</summary>

1. New package of Design Choice 2: `ChainedLogTimeStampingOptions` (`Partitions` empty by default, `Interval`, `BatchSize`, `DegradedAfter`, `AddHealthCheck`) with validator: at least one non-blank partition, positive values.
2. `ChainedLogTimeStampVerifier.VerifyAsync(partitionKey, sequence)` for the ambient tenant (`chainedlog.tenant_required`, `InvalidRequest`, when required and absent).
3. `Notifications/ChainedLogEntryStampedNotification` (tenant, partition, sequence, generation time; no digest, no token).

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT
Encina.Compliance.Evidence (plan #1241) and IChainedLogTimeStampStore are on main.
TASK
Create the package with options, validator, verifier and notification.
KEY RULES
Bad token is Right(IsValid=false); missing token is Left NotFound; the tenant comes from the ambient context only; no digest or token in errors, logs or notifications; guard tests in the same pull request.
REFERENCE FILES
src/Encina.Compliance.Evidence, src/Encina.ChainedLog
```

</details>

### Phase 5: Service, registration and cross-cutting integration (PRs 12 and 13)

<details>
<summary>Tasks</summary>

1. `ChainedLogTimeStampService : BackgroundService` with constructor `(IServiceScopeFactory, IRequestContextScopeFactory, IOptions<ChainedLogTimeStampingOptions>, TimeProvider, ILogger<ChainedLogTimeStampService>)`; scoped stores and publisher are resolved per cycle from a new scope, never injected into the singleton.
2. Per cycle: list pending chains; per chain take the lock (Design Choice 5), open the tenant scope, list a batch, call the #1241 hook per entry, attach, publish; failure handling per Design Choice 6.
3. `AddEncinaChainedLogTimeStamping(Action<ChainedLogTimeStampingOptions>)`: options and validator, the service identity of Design Choice 14 (`AddEncinaServiceIdentity`), hosted service, verifier; a start-up check fails when no `ITimeStampAuthority` or no `IChainedLogTimeStampStore` is registered.
4. `ChainedLogTimeStampingHealthCheck`: `Degraded` when the oldest pending entry is older than `DegradedAfter`; `Unhealthy` when the pending listing fails; description carries codes and counts only.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT
The package of Phase 4 exists. IRequestContextScopeFactory runs background work as a declared service with a tenant.
TASK
Implement the hosted service, registration, start-up check and health check.
KEY RULES
PeriodicTimer loop catching per iteration; cancellation propagates; network calls outside transactions; every Left fails the operation and is logged by code; ForLogging() for exceptions; FakeTimeProvider in tests; DI test with ValidateOnBuild and ValidateScopes.
REFERENCE FILES
src/Encina/Identity/IRequestContextScopeFactory.cs, src/Encina.DistributedLock/IDistributedLockProvider.cs
```

</details>

### Phase 6: Observability (PR 12)

<details>
<summary>Tasks</summary>

1. `ActivitySource` and `Meter` named after the package: activity `ChainedLog.TimeStampCycle`; gauge `chainedlog.timestamps.pending`; counter `chainedlog.timestamps.attached.total` (outcome `attached`, `already_attached`, `failed`, `notification_failed`). The tenant is `chainedlog.tenant_id` on spans and metrics when multi-tenancy is on and absent when off (ADR-054 D4); no partition, hash, digest or token.
2. New range `ChainedLogTimeStamping = (53150, 53199)` in `EventIdRanges.cs`, registry rows, allocation-test map and core PublicAPI line.
3. `[LoggerMessage]` ids packed from 53150: 53150 cycle failed, 53151 stamp failed (code), 53152 attach failed (code), 53153 scope refused (code), 53154 notification failed (code), 53155 token attached (Debug), 53156 chain skipped because it is locked (Debug), 53157 lock provider fault (exception type).
4. A test with an in-memory exporter shows the cycle activity and both instruments carrying the tenant when multi-tenancy is on and none when off, with no digest, token or partition (SPEC-002 REQ-062, AC-044).

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT
EventIds are registered before use (ADR-021, AGENTS.md section 7).
TASK
Add diagnostics, log messages and the EventId range 53150-53199 after checking it is still unclaimed in docs/plans and open plan branches.
KEY RULES
Packed ids; error codes and exception types only; update the block registry and run the allocation and registry agreement tests.
REFERENCE FILES
src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md
```

</details>

### Phase 7: Testing (every pull request, plus PRs 14 and 15)

<details>
<summary>Tasks</summary>

Each pull request ships the tests and manifest rows of its files. Per-file targets (percent of coverable lines):

| File | Unit | Guard | Contract | Property | Integration | Justification and guard test |
|------|-----:|------:|---------:|---------:|------------:|------------------------------|
| Models and errors (`Encina.ChainedLog`) | 100 | 0 | 0 | 0 | 0 | Every factory asserted; no argument checks (errors guard 0 as in #1240) |
| In-memory store (PR 1; the #1240 values of that file are kept) | 95 | 60 | 90 | 60 | 0 | Contract suite and property test of PR 1; `InMemoryChainedLogTimeStampStoreGuardTests` |
| Chained-log `ServiceCollectionExtensions.cs` (PR 1) | 100 | 100 | 0 | 0 | 0 | #1240 values kept; DI test of PR 1 and its guard test |
| Provider stores (10; PRs 2 to 9) | 20 | 15 | 80 | 0 | 85 | Unit test: constructor and argument paths without a server; `ChainedLogTimeStampStore<Provider>GuardTests`; SQL paths need the integration test of the same pull request |
| `ServiceCollectionExtensions.cs`, ADO.NET (SQL Server; PostgreSQL; MySQL) | 55; 60; 60 | 55 | 0 | 0 | 40 | Manifest values kept; DI test of the same pull request |
| Same, Dapper (SQL Server; PostgreSQL; MySQL) | 52; 60; 60 | 5 | 0 | 0 | 0 | Manifest values kept (no integration target in the row) |
| Same, EF Core | 64 | 60 | 0 | 0 | 40 | Manifest values kept |
| Same, MongoDB | 55 | 2 | 0 | 0 | 20 | Manifest values kept |
| Options and validator (PR 10) | 100 | 100 | 0 | 0 | 0 | Pure; `ChainedLogTimeStampingOptionsGuardTests` |
| Verifier and notification (PR 11) | 95 | 30 | 70 | 0 | 60 | Guard reaches constructor and argument checks (`ChainedLogTimeStampVerifierGuardTests`); integration test of PR 11 verifies a stored token over the in-memory store |
| Service (PR 12) | 95 | 15 | 0 | 60 | 70 | `ChainedLogTimeStampServiceGuardTests` (constructor only); property and integration tests of PR 12 |
| Registration, start-up and health checks (PR 13) | 100 | 60 | 0 | 0 | 40 | `ChainedLogTimeStampingRegistrationGuardTests`; integration test of PR 13 builds a real host |
| Diagnostics | 100 | 0 | 0 | 0 | 0 | No parameters to guard |
| Log messages | 0 | 0 | 0 | 0 | 0 | Source-generated, no executable lines |

- Integration (10 providers, fake authority hosted with `Encina.Testing.WireMock`): append then stamp then verify; restart; rollback leaves nothing pending; two hosts attach once; authority down leaves pending and recovers; two tenants never use each other's endpoint or read each other's token.
- Property (PR 12): for any interleaving of appends and failing cycles, every entry ends with at most one token, and all with one once the authority answers.
- Load and benchmark: `.md` justifications (background path bounded by the authority's latency).

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT
Coverage is per flag (AGENTS.md section 9). Shared [Collection] fixtures; Shouldly through Encina.Testing.Shouldly.
TASK
Write the tests and manifest rows of the pull request.
KEY RULES
Execute real code; no Thread.Sleep; FakeTimeProvider; every non-zero guard target has its guard test in the same pull request.
REFERENCE FILES
.github/coverage-manifest, tests/Encina.IntegrationTests
```

</details>

### Phase 8: Documentation and finalization (PR 16)

<details>
<summary>Tasks</summary>

1. Feature page and README: opt-in, backlog behaviour, cost warning, failure and health semantics, what a token does and does not prove (no claim of legal qualification).
2. `docs/INVENTORY.md`, release notes under `docs/releases/`, `changelog.d/3622-chained-log-timestamping.added.md`; `ROADMAP.md` only if it lists the item.
3. No ADR; XML documentation and PublicAPI lines land with each pull request.
4. `dotnet build --configuration Release` with 0 warnings; per-flag measurement.

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT
Pages follow .claude/skills/encina-docs/SKILL.md.
TASK
Document the feature through docs-writer and add the changelog fragment.
KEY RULES
English; real API names only; no hand-typed figures; state the 10 providers.
REFERENCE FILES
docs/features, changelog.d/README.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard or specification | Relevance | Where it applies |
|---------------------------|-----------|------------------|
| RFC 3161 | Time-stamp protocol and message imprint | Digest, verification |
| Ley 41/2002 art. 14; LOPDGDD art. 32.4 | Authenticity and evidence | Motivation |
| SPEC-002 REQ-047, REQ-061, REQ-062 | Chained log, tenancy, instrumentation | Whole feature |
| ADR-054, ADR-062 | Telemetry tenant tags, error categories | Phases 1 and 6 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IRequestContextScopeFactory` | `src/Encina/Identity/` | Tenant scope of the background work |
| `IDistributedLockProvider` | `src/Encina.DistributedLock/` | Per-chain claim |
| `OutboxOptions` | `src/Encina.Messaging/Outbox/` | Default interval and batch size |
| `Encina.ChainedLog`, `Encina.Compliance.Evidence` | planned (#1240, #1241) | Entries, authority and hook |
| `Encina.Testing.WireMock` | `src/Encina.Testing.WireMock/` | Fake authority |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| Service package | 53150-53199 (`ChainedLogTimeStamping`, new) | First free slot of the Security and compliance zone after the claims up to 53149 in `docs/plans` and the open plan branches; 53150-53157 used. The ranges of #1240 (6580-6589) and #1241 (6590-6599) have at most one free id |
| `Encina.ChainedLog` and providers | none | Stores return errors and do not log |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Storage contract and in-memory | 13 | PR 1 |
| Provider pull requests | 91 | PRs 2 to 9 |
| Service package | 47 | PRs 10 to 13 |
| Tests and documentation | 19 | PRs 14 to 16 |

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt — all phases</summary>

```text
PROJECT CONTEXT
Encina is pre-1.0, .NET 10 / C# 14, ROP, 10 database providers, per-flag coverage, no compatibility layers. Issue #3622. Prerequisites: #1240 and #1241 shipped.
IMPLEMENTATION OVERVIEW
Follow the pull request split of docs/plans/chained-log-timestamping-implementation-plan-3622.md and the maintainer's answers to Design Choices 1 to 7 and 14 in its Maintainer Decisions section; do not start without them.
KEY PATTERNS
Companion store with idempotent attach; background service with a tenant service scope per chain; network outside transactions; fail closed; ADR-062 categories; EventIds 53150-53199; ADR-054 tenant tags.
REFERENCE FILES
The plan, AGENTS.md, the #1240 and #1241 plans, src/Encina/Identity, src/Encina.DistributedLock
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | A token is evidence read rarely; nothing to cache |
| 2 | OpenTelemetry | ✅ | Phase 6 |
| 3 | Structured Logging | ✅ | Phase 6, ids 53150-53157 |
| 4 | Health Checks | ✅ | Pending age, Phase 5 |
| 5 | Validation | ✅ | Options and start-up check, Phases 4 and 5 |
| 6 | Resilience | ✅ | HTTP retries belong to the named client of #1233; the next cycle retries pending entries |
| 7 | Distributed Locks | ✅ | Design Choice 5 |
| 8 | Transactions | ✅ | Attach is a single insert; no transaction spans the network call |
| 9 | Idempotency | ✅ | One token per entry |
| 10 | Multi-Tenancy | ✅ | Key columns, tenant scope, two-tenant tests |
| 11 | Module Isolation | ❌ | SPEC-002 requires no module scoping (issue matrix) |
| 12 | Audit Trail | ✅ | `ChainedLogEntryStampedNotification` |

---

## Prerequisites & Dependencies

- [#1240](https://github.com/dlrivada/Encina/issues/1240): chain package and the 10 chain stores (open).
- [#1241](https://github.com/dlrivada/Encina/issues/1241): `ITimeStampAuthority` and the chained-log hook (open); it depends on #1233 for per-tenant transport credentials.
- [#1705](https://github.com/dlrivada/Encina/issues/1705): the scope factory used here is already on `main`.

---

## Next Steps

1. Link this plan from #3622 (already labelled `needs-decision`).
2. The orchestrator updates the issue body: it says the digest sent is the entry hash (Design Choice 9 hashes it), proposes members on `IChainedLogStore` (Design Choice 3 is open) and marks the concurrent-hosts line Settled (Design Choice 5 is open).
3. When work starts, re-check the shipped shapes of #1240 and #1241 and ask the maintainer about Design Choices 1 to 7 and 14.
4. Brief the pull requests in the order of the split table.
