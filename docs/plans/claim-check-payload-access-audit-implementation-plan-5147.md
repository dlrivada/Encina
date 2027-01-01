# Implementation Plan: Claim Check Audit — Opt-In Record of Payload Store, Retrieve and Delete

> **Issue**: [#5147](https://github.com/dlrivada/Encina/issues/5147) (`[FEATURE] Claim check: opt-in audit of payload store, retrieve and delete`)
> **Type**: Feature
> **Complexity**: Medium (one decorator over the existing audit stores; 4 pull requests)
> **Estimated Scope**: ~650 lines of production code, ~1,800 lines of tests
> **Related plans**: #599 (contract), #122 (cleanup, tenant mismatch), #5146 (cache decorator and composition seam), #4997 (tenant-boundary denials)

---

## Summary

`AddEncinaClaimCheckAudit()` wraps every claim check store so that each store, retrieve and delete leaves a record: who, which claim id, which tenant, when and with what outcome, never the payload and never an `EncinaError.Message`. Reads go to `IReadAuditStore` (ADR-036), writes and deletes to `IOperationAuditStore`. The feature is off unless registered, and by default an operation whose record cannot be written fails (recommended, pending the maintainer).

- **Affected packages**: `Encina.Security.Audit` (recommended, pending the maintainer, choice 7), which already references `Encina.Messaging`.
- **Provider category**: none. The records go through the existing audit store abstractions, which already have ADO.NET, Dapper, EF Core and MongoDB implementations, so no provider-specific code is added.
- **Out of scope**: payload caching (#5146), the audit stores themselves, denials raised above the store (choice 10).

### Boundary: what this plan does not own

| Piece | Owner | This plan |
|-------|-------|-----------|
| `IClaimCheckStore`, claim id, tenant segment, `ClaimCheckService`, `ClaimCheckStoreContract` | #599 | consumes them |
| `IExpiringClaimCheckStore`, `ClaimCheckCleanupProcessor`, `claimcheck.tenant_mismatch` | #122 | decorates the store, keeps the expiring capability |
| `IClaimCheckStoreDecorator`, `IClaimCheckStoreResolver`, `ClaimCheckTenantSegment` and the purge rule | #5146 Phase 1 | consumes them; if this issue is implemented first, that phase (14 files) is a separate pull request merged before pull request 1 here |
| `ITenantBoundaryAuditSink` | #4997 | not used here (choice 10) |

### Composition order (same as the #5146 plan)

```text
ClaimCheckService
  -> audit decorator (this plan)   order 100: outermost, so a cache hit is recorded
    -> cache decorator (#5146)     order 200
      -> ResilientClaimCheckStore (#122, Redis only)
        -> backend store
```

The order comes from the `Order` number of each decorator, never from the registration order. Compression (#122) and serializer encryption happen above the store, so the audit sees only ids and sizes. A store called by application code through direct keyed injection is not audited (#5146 choice 10).

A purge leaves a record only when it goes through the composed store. This plan therefore depends on the purge rule of #5146 Phase 1 task 7: a processor of the single-store shape (#122) resolves through `IClaimCheckStoreResolver`, and in the enumerable shape (#601) every per-key `IExpiringClaimCheckStore` registration, including the one #600 registers, is a forwarder that resolves through it. A registration that hands a raw store to the processor purges with no record.

### What the code does today (`origin/main` at `d4756d757`)

- No `ClaimCheck` type exists in `src/`.
- `IOperationAuditStore.RecordAsync` and `IReadAuditStore.LogReadAsync` return `Either` (`src/Encina.Security.Audit/Abstractions/`).
- `AuditPipelineBehavior` writes under a suppressed `TransactionScope`, with `CancellationToken.None`, through a new DI scope, and fails closed by default (`OperationAuditFailureMode.FailClosed`).
- `ReadAuditEntry` has no outcome field; `AuditedRepository` writes reads fire-and-forget style (the gap of #1193).
- `Encina.Security.Audit` already has a `ProjectReference` to `Encina.Messaging`.
- `IExpiringClaimCheckStore.PurgeExpiredAsync` (planned by #122) returns a count, not ids; Redis native expiry raises no call at all.

---

## Design Choices

Choices 1 to 7 are the choices of the issue and keep its numbers. Choices 8 to 10 were found while planning.

<details>
<summary><strong>1. Default — off until registered</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Registered explicitly with `AddEncinaClaimCheckAudit`** | Pay for what you use | One more call |
| **B) On whenever audit stores are registered** | No extra call | Every application with auditing starts paying for payload records |

### Chosen Option: **A — explicit registration**

### Rationale

**Class:** Settled. **Settled by:** AGENTS.md §1 and §3 (opt-in features).

</details>

<details>
<summary><strong>2. What is recorded — identifiers and codes only</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Claim id, tenant, operation, outcome, error code, store key, size** | No personal data copied into the audit store | An investigator cannot see what was read |
| **B) Also a payload hash or content** | Stronger evidence of which bytes | Payload or a derivative lands in the audit store |

### Chosen Option: **A — identifiers and codes only**

### Rationale

**Class:** Settled. **Settled by:** AGENTS.md §3 (`EncinaError.Message` never reaches logs or plaintext storage) and #5147 "Alternatives Considered" 2.

</details>

<details>
<summary><strong>3. Which store — reads to the read audit, writes and deletes to the operation audit</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Retrieve to `IReadAuditStore`, store and delete to `IOperationAuditStore`** | Follows the existing split | `ReadAuditEntry` has no outcome field, so the outcome goes in `Metadata` |
| **B) Everything to `IOperationAuditStore`** | One place with an outcome field | A read is not queryable with the read-audit access history |

### Chosen Option: **A — split by kind**

### Rationale

**Class:** Trivial. **Settled by:** ADR-036 and AGENTS.md §6 function 12.

- `Retrieve` and `RetrieveStream` write a `ReadAuditEntry`: `EntityType = "ClaimCheckPayload"`, `EntityId` the claim id, `AccessMethod = ReadAccessMethod.Custom`, `EntityCount` 1 (0 when the read failed), `Purpose` from `ClaimCheckAuditOptions.Purpose`, `Metadata` `outcome`, `errorCode`, `storeKey`, `source`, `size` (payload bytes, when known: a byte retrieve; a stream retrieve has none).
- `Store`, `Delete` and purge write an `OperationAuditEntry` with `Action` `Store`, `Delete` or `Purge`, the same entity fields, `Outcome` (`Success`, `Failure`, `Denied` for `claimcheck.tenant_mismatch`, `Error` for an exception), `ErrorMessage` holding the error **code** only, and the ambient correlation id (a new one when there is none).
- A `Store` entry's `Metadata` holds `size` from `ClaimCheckReference.SizeBytes`; a delete has no size.
- A delete whose cache eviction failed (#5146 choice 9 A, pending) returns `Left(claimcheck.cache_invalidation_failed)` to this outer decorator: the record says `Failure` with that code although the payload is gone, and the guide says how to read it.
- `TenantId` is the ambient tenant, or the tenant decoded from the id segment with `ClaimCheckTenantSegment.TryRead` (public in `Encina.Messaging`, added by #5146 Phase 1); `null` with tenancy off. `ExistsAsync` is not recorded (it discloses no content and the health probe calls it).

</details>

<details>
<summary><strong>4. Audit write failure — fail the operation, or log and continue</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Fail the operation: `Left(claimcheck.audit_failed)`** | No payload is read, written or deleted without evidence | Delivery depends on the audit database |
| **B) Log by code, count and continue** | Delivery never stops for the audit | Accesses can go unrecorded |

### Chosen Option: **A — fail the operation** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins for evidential audit of special category data (#1193). B wins when message delivery must not depend on the audit database. The option reuses `OperationAuditFailureMode` (`FailClosed` default, `BestEffort`), so B is available to an application that asks for it.

Under `FailClosed`: a **retrieve** returns no bytes (a stream is disposed); a **store** tries to delete the payload it just wrote and returns `Left` (a failed delete is logged and left to the #122 cleanup); a **delete** has already removed the payload and returns `Left`, and a retry is safe because `DeleteAsync` is idempotent. The failure is always logged by code and counted.

</details>

<details>
<summary><strong>5. Purge of expired payloads — one record per payload, or one per sweep</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One record per purged payload** | Each deletion can be proven | `PurgeExpiredAsync` returns only a count, so the contract must return ids and every expiring store (in-memory, storage adapter, cloud, 10 database) changes; Redis native expiry still records nothing |
| **B) One summary record per sweep that removed something** | No contract change; small volume | A single payload's deletion cannot be proven from the audit |

### Chosen Option: **B — one summary per sweep** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. Under either option the record exists only for purges that go through the composed store (the purge rule of #5146 Phase 1 task 7). A wins when each deletion must be proven. B wins with high volume and needs no change to #122. Under B the record has `EntityId = null`, `TenantId = null` (a sweep spans tenants) and `Metadata` `storeKey` and `purgedCount`; a sweep that removed nothing records nothing. Neither option records deletions done by the backend itself (Redis expiry, object store lifecycle rules); the guide says so.

</details>

<details>
<summary><strong>6. Actor when there is no request context</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A configured system identity in `UserId`** | Every record has a named actor; `GetByUserAsync` finds them | A synthetic identity can be read as a person |
| **B) `UserId = null`; `Metadata["source"]` says `processor`, `sweeper` or `request`** | Honest: no person acted | Queries by user do not find these records |

### Chosen Option: **B — no actor, operation source** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when every record needs a named actor. B wins when a synthetic identity would be read as a person. With a request context the actor is `IRequestContextAccessor.RequestContext.UserId`.

</details>

<details>
<summary><strong>7. Package of the decorator</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `ClaimCheck/` folder of `Encina.Security.Audit`** | No new package and no new reference: it already references `Encina.Messaging` | The audit package carries claim check types an application may never use |
| **B) A satellite package** | Neither package gains types of the other | One more package, README, manifest and PublicAPI set |

### Chosen Option: **A — folder of `Encina.Security.Audit`** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. The issue describes A as adding a reference; that reference already exists, so A adds none. B still wins if claim check types must not ship with the audit package.

</details>

<details>
<summary><strong>8. When the record is written</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One record after the operation, with its outcome** | One row per operation; matches `AuditPipelineBehavior` | A crash between the operation and the write leaves no row |
| **B) An intent record before and an outcome record after** | No action can happen with no trace; a failing audit store is detected before the data moves | Two writes per operation; the audit stores are append-only, so queries must pair rows |

### Chosen Option: **A — after the operation** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when volume and query simplicity matter. B wins where the audit must show attempts even across a process crash. No atomicity between the store and the audit store is offered by either.

</details>

<details>
<summary><strong>9. Audit stores missing</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The start-up check fails when `IReadAuditStore` or `IOperationAuditStore` is not registered** | A missing registration is visible | `AddEncinaAudit` and `AddEncinaReadAuditing` register `InMemoryOperationAuditStore` and `InMemoryReadAuditStore` with `TryAddSingleton`, so an application that calls only them passes the check and its evidence stays in memory |
| **B) `AddEncinaClaimCheckAudit` registers the in-memory stores with `TryAdd`** | One call | Evidence is lost on restart without anyone noticing |
| **C) As A, and the check also fails when a resolved store is one of the in-memory types, unless `AllowInMemoryStores` is set (logged at start-up)** | No record is written to memory unless the application says so; catches a database registration that did not replace the in-memory default | One more option; development and tests must set it |

### Chosen Option: **C — reject missing and in-memory stores** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. C wins for evidential use, with ADR-050 (a missing requirement is a start-up error) and an explicit, logged opt-out (AGENTS.md §3). A wins when the application is trusted to choose its stores. B wins in development, where one call should be enough.

</details>

<details>
<summary><strong>10. Refusals raised above the store</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The decorator records only calls that reach a store; refusals of `ClaimCheckService` are left to the tenant-boundary sink of #4997** | One owner for denials; no second mechanism | Until #5233 wires the sink, a mismatch refused by the service is logged and counted but not audited |
| **B) The service records the refusal itself through this plan's recorder** | Denials audited at once | Couples `Encina.Messaging` to the audit or adds another seam; duplicates #4997 |

### Chosen Option: **A — leave to #4997** (recommended, pending the maintainer)

### Rationale

**Class:** Dilemma. A wins when denials should be recorded in one format across Encina. B wins when this feature must show denied payload access on its own. [#5233](https://github.com/dlrivada/Encina/issues/5233) records the gap.

</details>

---

## Implementation Phases

Every pull request builds and passes alone, stays within 15 files and 1,500 changed lines, and carries its own tests and manifest targets. All new production files are under `src/Encina.Security.Audit/ClaimCheck/` (namespace `Encina.Security.Audit.ClaimCheck`).

New types: `IClaimCheckStore`, `ClaimCheckReference`, `ClaimCheckErrors`, `IClaimCheckService`, `ClaimCheckService`, `IExpiringClaimCheckStore`, `ClaimCheckCleanupProcessor`, `ResilientClaimCheckStore`, `InMemoryClaimCheckStore`, `ClaimCheckStoreContract`, `IClaimCheckStoreDecorator`, `IClaimCheckStoreResolver`, `ClaimCheckTenantSegment`, `ClaimCheckAuditOptions`, `ClaimCheckAuditErrors`, `ClaimCheckAuditLog`, `ClaimCheckAuditMeter`, `ClaimCheckAuditRecorder`, `AuditedClaimCheckStore`, `ExpiringAuditedClaimCheckStore`, `ClaimCheckAuditDecorator`, `ClaimCheckAuditServiceCollectionExtensions`, `ClaimCheckAuditStartupCheck`

New files: `src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditOptions.cs`, `src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditErrors.cs`, `src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditLog.cs`, `src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditMeter.cs`, `src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditRecorder.cs`, `src/Encina.Security.Audit/ClaimCheck/AuditedClaimCheckStore.cs`, `src/Encina.Security.Audit/ClaimCheck/ExpiringAuditedClaimCheckStore.cs`, `src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditDecorator.cs`, `src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditServiceCollectionExtensions.cs`, `src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditStartupCheck.cs`

| PR | Content | Files | Lines |
|----|---------|-------|-------|
| 1 | Options, errors, diagnostics | `src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditOptions.cs`, `src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditErrors.cs`, `src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditLog.cs`, `src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditMeter.cs`, `src/Encina/Diagnostics/EventIdRanges.cs`, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`, `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md`, `src/Encina.Security.Audit/PublicAPI.Unshipped.txt`, `tests/Encina.UnitTests/Security/Audit/ClaimCheck/ClaimCheckAuditOptionsTests.cs`, `.github/coverage-manifest/Encina.Security.Audit.json`, `.github/coverage-manifest/Encina.json` | 700 |
| 2 | Recorder and decorator stores | `src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditRecorder.cs`, `src/Encina.Security.Audit/ClaimCheck/AuditedClaimCheckStore.cs`, `src/Encina.Security.Audit/ClaimCheck/ExpiringAuditedClaimCheckStore.cs`, `tests/Encina.UnitTests/Security/Audit/ClaimCheck/ClaimCheckAuditRecorderTests.cs`, `tests/Encina.UnitTests/Security/Audit/ClaimCheck/AuditedClaimCheckStoreTests.cs`, `tests/Encina.GuardTests/Security/Audit/ClaimCheck/ClaimCheckAuditRecorderGuardTests.cs`, `tests/Encina.GuardTests/Security/Audit/ClaimCheck/AuditedClaimCheckStoreGuardTests.cs`, `tests/Encina.ContractTests/Security/Audit/ClaimCheck/AuditedClaimCheckStoreContractTests.cs`, `.github/coverage-manifest/Encina.Security.Audit.json` | 1450 |
| 3 | Registration | `src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditDecorator.cs`, `src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditServiceCollectionExtensions.cs`, `src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditStartupCheck.cs`, `src/Encina.Security.Audit/PublicAPI.Unshipped.txt`, `tests/Encina.UnitTests/Security/Audit/ClaimCheck/ClaimCheckAuditRegistrationTests.cs`, `tests/Encina.GuardTests/Security/Audit/ClaimCheck/ClaimCheckAuditRegistrationGuardTests.cs`, `.github/coverage-manifest/Encina.Security.Audit.json`, `changelog.d/5147-claim-check-audit.added.md` | 650 |
| 4 | Integration and documentation | `tests/Encina.IntegrationTests/Security/Audit/ClaimCheck/ClaimCheckAuditStoreTests.cs`, `tests/Encina.PropertyTests/Security/Audit/ClaimCheckAudit.md`, `tests/Encina.LoadTests/Security/ClaimCheckAudit.md`, `tests/Encina.BenchmarkTests/Security/ClaimCheckAudit.md`, `src/Encina.Security.Audit/README.md`, `docs/features/claim-check.md`, `docs/INVENTORY.md` | 550 |

Depends on: #599 pull requests 1 to 5, the #122 cleanup processor, and the #5146 seam (its Phase 1, with the purge rule of its task 7 applied to every merged expiring registration).

### Phase 1: Options, errors and diagnostics

> **Goal**: The values the decorator needs, without the decorator.

<details>
<summary><strong>Tasks</strong></summary>

1. `ClaimCheckAuditOptions`: `OperationAuditFailureMode FailureMode` (`FailClosed`), `string? Purpose`, `bool AllowInMemoryStores` (`false`, choice 9 C).
2. `ClaimCheckAuditErrors`: `claimcheck.audit_failed`, `ErrorCategory.Internal` (ADR-062 R4, a store failure).
3. EventIds: register `SecurityAuditClaimCheck = (53350, 53399)` first. The registry's current Security block (52000-52999) is fully claimed by `docs/plans`, whose claims reach 53349, so 53350 is the first free slot. Add it to the `Encina.Security.Audit` entry of `AssemblyRanges`, add the registry row and move "Current block" and "Free from" as `EventIdRegistryAgreementTests` requires.
4. `ClaimCheckAuditLog`, packed: 53350 operation record not written, 53351 read record not written, 53352 audit store threw, 53353 compensating delete failed, 53354 in-memory audit stores allowed (the logged opt-out of choice 9). Codes and exception types only (`ForLogging()`).
5. `ClaimCheckAuditMeter`: `Meter("Encina.ClaimCheck.Audit")`, counter `encina.claimcheck.audit_failures` (tags `operation`, `failure_mode`, and `encina.tenant_id` when multi-tenancy is on, ADR-054 D4).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```
CONTEXT: Encina issue #5147, pull request 1. Audit types live in src/Encina.Security.Audit/.
TASK: Add ClaimCheckAuditOptions, ClaimCheckAuditErrors, ClaimCheckAuditLog and ClaimCheckAuditMeter in
src/Encina.Security.Audit/ClaimCheck/ as Phase 1 of docs/plans/claim-check-payload-access-audit-implementation-plan-5147.md,
with the EventId range 53350-53399.
KEY RULES: register the range before any [LoggerMessage] (ADR-021); search docs/plans on origin/main and the open
origin/docs/plan-* branches for 533 ids first and stop if taken; categorised errors; no EncinaError.Message anywhere.
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md,
tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs.
```

</details>

### Phase 2: Recorder and decorator stores

> **Goal**: Every operation produces the right record.

<details>
<summary><strong>Tasks</strong></summary>

1. `ClaimCheckAuditRecorder` (internal sealed): constructor `(IServiceScopeFactory, IRequestContextAccessor, IOptions<ClaimCheckAuditOptions>, TimeProvider, ILogger, MultiTenancyMarker?)`. Methods `RecordReadAsync` and `RecordOperationAsync` returning `ValueTask<Either<EncinaError, Unit>>`. Each builds the entry of choice 3, opens a new scope, suppresses any ambient `TransactionScope`, writes with `CancellationToken.None`, turns a `Left` or an exception into `claimcheck.audit_failed`, logs and counts. Under `BestEffort` it returns `Right` after logging.
2. `AuditedClaimCheckStore : IClaimCheckStore` (internal sealed): wraps the inner store; `StoreAsync`, `RetrieveAsync`, `RetrieveStreamAsync`, `DeleteAsync` record after the inner call (choice 8) with the behaviour of choice 4; `ExistsAsync` passes through. An exception of the inner store is recorded as `Error` and rethrown, cancellation included.
3. `ExpiringAuditedClaimCheckStore` adds `IExpiringClaimCheckStore` and writes the purge summary of choice 5.
4. Actor and source per choice 6: `request` with a request context, `sweeper` for `PurgeExpiredAsync`, otherwise `processor`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```
CONTEXT: Encina issue #5147, pull request 2; pull request 1 is merged. The model for writing is
AuditPipelineBehavior.WriteEntryAsync (new scope, suppressed TransactionScope, CancellationToken.None).
TASK: Implement ClaimCheckAuditRecorder, AuditedClaimCheckStore and ExpiringAuditedClaimCheckStore as in Phase 2,
with unit, guard and contract tests.
KEY RULES: never record payload bytes or EncinaError.Message; FailClosed withholds bytes on retrieve; stores are scoped, so use
IServiceScopeFactory; TimeProvider; a Left from an audit store is never swallowed.
REFERENCE FILES: src/Encina.Security.Audit/AuditPipelineBehavior.cs, ReadAuditEntry.cs, OperationAuditEntry.cs,
src/Encina.Messaging/ClaimCheck/.
```

</details>

### Phase 3: Registration

> **Goal**: Opt-in wiring that fails at start-up when incomplete.

<details>
<summary><strong>Tasks</strong></summary>

1. `ClaimCheckAuditDecorator : IClaimCheckStoreDecorator`, `Order = 100`, choosing the expiring class when the inner store is expiring.
2. `AddEncinaClaimCheckAudit(Action<ClaimCheckAuditOptions>?)`: options, `TryAddSingleton(TimeProvider.System)`, recorder, `TryAddEnumerable` of the decorator, `ClaimCheckAuditStartupCheck` (choice 9 C: resolves both stores in a new scope, fails on a missing or in-memory one unless `AllowInMemoryStores`, which it logs).
3. DI tests with `ValidateOnBuild` and `ValidateScopes`; both registration orders of the cache and audit decorators give the same chain.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```
CONTEXT: Encina issue #5147, pull request 3.
TASK: Add the decorator, AddEncinaClaimCheckAudit and the start-up check of Phase 3, with DI tests.
KEY RULES: TryAdd; registration order never changes behaviour; a missing audit store, or an in-memory one without the opt-out, is
a start-up error that names the fix.
REFERENCE FILES: src/Encina.Security.Audit/ServiceCollectionExtensions.cs, src/Encina.Messaging/ClaimCheck/.
```

</details>

### Phase 6: Cross-cutting integration

> **Goal**: The functions marked included in the matrix.

<details>
<summary><strong>Tasks</strong></summary>

Delivered in pull requests 1 to 3: validation (start-up check), multi-tenancy (`TenantId` on every record), telemetry and logging.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```
CONTEXT: Encina issue #5147. The matrix marks OpenTelemetry, logging, validation, multi-tenancy and audit as included.
TASK: Verify each is implemented and tested; add nothing else.
KEY RULES: no new health check (the audit stores have their own).
REFERENCE FILES: docs/plans/claim-check-payload-access-audit-implementation-plan-5147.md.
```

</details>

### Phase 7: Observability

> **Goal**: A failing audit is visible.

<details>
<summary><strong>Tasks</strong></summary>

Counter and EventIds of Phase 1 emitted by the recorder; tests assert them with a `MeterListener` and check that no payload or message reaches a record, log or tag. The `encina.claimcheck.retrieve` spans of #599 are reused.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```
CONTEXT: Encina issue #5147. Diagnostics exist since pull request 1.
TASK: Emit and test them.
KEY RULES: bounded tags; exception types through ForLogging().
REFERENCE FILES: src/Encina.Security.Audit/ClaimCheck/ClaimCheckAuditMeter.cs.
```

</details>

### Phase 8: Testing

> **Goal**: Each flag reaches its own target; tests execute real code.

<details>
<summary><strong>Tasks</strong></summary>

| File | unit | guard | contract | property | integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `ClaimCheckAuditOptions.cs`, `ClaimCheckAuditErrors.cs` | 90 | 0 | 0 | 0 | 0 | no public method or constructor takes an argument, so guard tests have no check to reach |
| `ClaimCheckAuditRecorder.cs` | 90 | 30 | 0 | 0 | 60 | every branch reachable with substitutes; real store test covers both writes; guard tests reach only the argument checks |
| `AuditedClaimCheckStore.cs` | 90 | 25 | 70 | 0 | 40 | contract base drives the public methods; guard tests reach constructor and method argument checks |
| `ExpiringAuditedClaimCheckStore.cs` | 90 | 40 | 70 | 0 | 40 | a small class: the constructor checks are a large part of it |
| `ClaimCheckAuditDecorator.cs`, `ClaimCheckAuditServiceCollectionExtensions.cs`, `ClaimCheckAuditStartupCheck.cs` | 90 | 30 | 0 | 0 | 0 | registration only; guard tests reach only the argument checks |
| `ClaimCheckAuditLog.cs`, `ClaimCheckAuditMeter.cs` | 80 | 0 | 0 | 0 | 0 | no argument checks that guard tests can reach |
| `EventIdRanges.cs` (modified) | 95 | 0 | 0 | 0 | 0 | the manifest target, unchanged: the allocation tests read every range |

Guard tests named: `ClaimCheckAuditRecorderGuardTests`, `AuditedClaimCheckStoreGuardTests`, `ClaimCheckAuditRegistrationGuardTests`. Unit cases: each operation and outcome, audit `Left` and exception under both failure modes, compensating delete, stream disposal, tenant from ambient and from the id, actor and source, no content in entries, purge of zero entries, start-up check with a missing store, an in-memory store with and without the opt-out, delete returning `claimcheck.cache_invalidation_failed`, cancellation. Contract: `ClaimCheckStoreContract` through the decorator. Integration: a `[Collection("EFCore-PostgreSQL")]` test with the real EF audit stores and the in-memory claim store. Property (thin mapping), load and benchmark: `.md` justifications.

Never lower a target in `.github/coverage-manifest/Encina.Security.Audit.json`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 8</strong></summary>

```
CONTEXT: Encina issue #5147 tests, delivered inside each pull request.
TASK: Write the tests of the table, set those numbers as manifest targets, report measured per-flag coverage and CRAP.
KEY RULES: Shouldly through Encina.Testing.Shouldly, FakeTimeProvider, shared [Collection] fixtures, justification files per AGENTS.md §9.
REFERENCE FILES: .github/coverage-manifest/Encina.Security.Audit.json.
```

</details>

### Phase 9: Documentation and finalization

> **Goal**: Documented and tracked.

<details>
<summary><strong>Tasks</strong></summary>

1. XML docs with `<example>` on every public member.
2. `changelog.d/5147-claim-check-audit.added.md`.
3. Package README and a section in `docs/features/claim-check.md`: what is recorded, what is not (backend expiry, direct store injection, service refusals), and the failure mode.
4. `docs/INVENTORY.md`. `ROADMAP.md`: no change.
5. No new ADR: the composition order goes into the claim check ADR of #122; an ADR number is assigned when the ADR pull request opens if that one is already merged.
6. `PublicAPI.Unshipped.txt`, Release build with no warnings, `dotnet test`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 9</strong></summary>

```
CONTEXT: Encina issue #5147, pull request 4.
TASK: Produce the documentation of Phase 9 and verify every identifier exists in src/.
KEY RULES: never edit CHANGELOG.md; no emojis; no client names; do not claim legal compliance.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, changelog.d/README.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Reference | Relevance |
|--------|-----------|-----------|
| GDPR Art. 5(2), Art. 30 | Accountability, records of processing | Motivation only; no claim of compliance |
| Azure Storage logging, Amazon S3 server access logging | As described by #5147, not verified here | They know no Encina tenant or actor; in-memory and Redis have no equivalent |
| ADR-036 | Three audit stores | Which store takes what |
| ADR-050, ADR-054 D4, ADR-062 | Start-up requirement, tenant tag, error categories | Choices 9, diagnostics |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IOperationAuditStore`, `OperationAuditEntry` | `src/Encina.Security.Audit/` | Store, delete, purge |
| `IReadAuditStore`, `ReadAuditEntry` | `src/Encina.Security.Audit/` | Retrieve |
| Database audit stores | `Encina.ADO.*`, `Encina.Dapper.*`, `Encina.EntityFrameworkCore`, `Encina.MongoDB` | Durable records, no change |
| `AuditPipelineBehavior` | `src/Encina.Security.Audit/AuditPipelineBehavior.cs` | Write pattern and failure mode |
| `IClaimCheckStoreDecorator` | planned by #5146 | Composition |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Security.Audit` | `SecurityAuditClaimCheck` 53350-53399 (new, proposed) | Security and compliance area; `docs/plans` claims on `origin/main` and the `origin/docs/plan-*` heads reach 53349 (checked before claiming); 53350-53354 used |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| New production files | 10 | all in `Encina.Security.Audit/ClaimCheck/` |
| Modified production and registry files | 4 | EventId ranges, two PublicAPI files, registry |
| Tests | 9 | unit, guard, contract, integration, architecture map |
| Manifests | 2 | Security.Audit, Encina |
| Documentation | 7 | README, feature page, inventory, changelog, three justifications |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt</strong></summary>

```
PROJECT CONTEXT:
Encina (.NET 10, C# 14, nullable, pre-1.0). Issue #5147: opt-in audit of claim check payload store, retrieve and delete.
Contract from #599, cleanup from #122, composition seam from #5146. Rules: AGENTS.md.

IMPLEMENTATION OVERVIEW:
1. Options, error, log (53350-53354) and counter in Encina.Security.Audit/ClaimCheck.
2. ClaimCheckAuditRecorder and the two decorator stores.
3. ClaimCheckAuditDecorator (Order 100), AddEncinaClaimCheckAudit, start-up check.
4. Integration test and documentation.

KEY PATTERNS:
Either results; identifiers and codes only; fail closed by default; new DI scope and suppressed TransactionScope for writes;
TenantId on every record; no actor without a request context; TryAdd; per-flag targets; CRAP at most 10.

REFERENCE FILES:
src/Encina.Security.Audit/, src/Encina.Messaging/ClaimCheck/, src/Encina/Diagnostics/EventIdRanges.cs,
docs/plans/claim-check-payload-access-audit-implementation-plan-5147.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | #5146 caches; the chain order keeps this audit outside it |
| 2 | OpenTelemetry | ✅ | Audit failure counter; existing spans reused |
| 3 | Structured Logging | ✅ | EventIds 53350-53354 |
| 4 | Health Checks | ❌ | The audit stores have their own checks |
| 5 | Validation | ✅ | Start-up check of the required stores |
| 6 | Resilience | ❌ | The audit store providers own their retries; choice 4 defines failure |
| 7 | Distributed Locks | ❌ | Append-only records |
| 8 | Transactions | ❌ | Two systems; no atomicity offered |
| 9 | Idempotency | ❌ | A repeated operation is a real access and is recorded again |
| 10 | Multi-Tenancy | ✅ | Tenant on every record except the sweep summary |
| 11 | Module Isolation | ❌ | Claim check has no module scoping (#747) |
| 12 | Audit Trail | ✅ | This feature |

---

## Prerequisites & Dependencies

- Hard: #599, the #122 cleanup processor, the #5146 seam (or bring it here).
- Related: #1193 (evidential read audit), #1135 (read audit store exceptions on query and purge), #4997 (denial sink).

---

## Next Steps

1. The maintainer answers choices 4 to 10 when work starts; record them in a Maintainer Decisions section.
2. The follow-up that records claim check tenant mismatch refusals through the tenant-boundary sink is [#5233](https://github.com/dlrivada/Encina/issues/5233).
3. Implement pull requests 1 to 4 in order.
