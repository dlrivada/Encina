# Implementation Plan: Tenant-aware Dapr state stores (Outbox, Inbox, Saga)

> **Issue**: [#4598](https://github.com/dlrivada/Encina/issues/4598)
> **Type**: Feature
> **Verified against**: origin/main `9bfcaedf5` (2026-11-30)
> **Complexity**: Medium (6 phases, 6 pull requests of 10, 8, 12, 8, 7 and 12 files)
> **Estimated Scope**: about 500 lines of production code and about 1,200 lines of tests
> **Family**: Dapr (#387 core and state stores, #242 pub/sub, #4597 follow-ups) and the messaging tenancy family (#737 outbox, #738 saga, #760 inbox, #1257 the shared tenant-scope primitive, #747 and #761 module columns).

---

## Summary

The state-store Outbox, Inbox and Saga stores planned by #387 build their keys as `encina:{store}:{id}` with no tenant, because the Messaging store contracts carry no tenant. The tenancy plans give those contracts one: `IOutboxMessage.TenantId` with a strict by-tenant read (#737), `ISagaState.TenantId` with tenant-aware lookups (#738) and a tenant-qualified inbox message id (#760). This issue makes the Dapr stores use it. State of `origin/main` (`9bfcaedf5`):

- No Dapr code exists: `src/` has no `Encina.Dapr` and no `Encina.Dapr.StateStore` (case-insensitive grep for `dapr` over `src` finds nothing). The stores, the key builder `DaprStateKey`, the start check and the option `AllowSharedTenantKeys` are the plan of #387 (merged, code not on `main`), and the tenant members are the plans of #737, #738 and #760 (merged, code not on `main`; issues open). This plan starts after #387 pull requests 4 to 7 and the three tenancy plans are implemented (Prerequisites).
- Today's contracts have no tenant: `IOutboxStore` (`src/Encina.Messaging/Outbox/IOutboxStore.cs`) addresses rows by id only (`MarkAsProcessedAsync(Guid messageId, ...)`, `MarkAsFailedAsync(Guid ...)`, `MarkAsExhaustedAsync(Guid ...)`, `RequeueExhaustedAsync(int maxRetries, IReadOnlyCollection<Guid>? messageIds, ...)`); `ISagaStore` (`src/Encina.Messaging/Sagas/ISagaStore.cs`) has `GetAsync(Guid sagaId, ...)`; `IInboxStore` (`src/Encina.Messaging/Inbox/IInboxStore.cs`) addresses rows by the string `messageId`. A grep of `src/Encina.Messaging/Outbox`, `Sagas` and `Inbox` for `TenantId` finds no member. This is why #387 fails closed instead: its start check refuses a host where multi-tenancy is registered unless `AllowSharedTenantKeys` is set.
- The tenancy signal is `MultiTenancyMarker` (`src/Encina/Abstractions/MultiTenancyMarker.cs`) and the ambient tenant is `IRequestContext.TenantId` (`src/Encina/Abstractions/IRequestContext.cs` line 125); `ITenantContext` does not exist (grep of `src`) and `ITenantScopeResolver` is the proposal of #1257, not code. The telemetry tag key is `encina.tenant_id` (`src/Encina/Recoverability/RetryMetrics.cs` line 89; ADR-054 D4).
- Convention of the sibling plans: the reserved tenant id `default` is what #1257 Design Choice 2 (pending) returns when tenancy is off and the resolver rejects it as a real tenant; a row with no tenant (an operator or system row, `TenantScope(null, true)`) has no tenant at all. The key builder below is correct under either answer of that Dilemma, because a null tenant and the literal `default` are different segments.

Delivered: a tenant-aware `DaprStateKey`, tenant members on the three Dapr stores (the strict by-tenant reads the contracts gain), the tenant stored in each document, identity-mapped and query-backed lookups for the id-only members, the removal of the shared-keys opt-in of #387, one log message, unit, guard, property (injectivity) and integration tests (two tenants on a queryable component) and documentation. No lock, cache or other provider is added.

**Provider category**: none of the Encina categories; the stores are Dapr state-store backed implementations of the Messaging store interfaces, outside the 10-provider database matrix (#387 Design Choice 2 records why). Provider coherence holds: the stores implement the same interface members as the ten database providers and differ only in storage.

**Shared pieces and order**: #387 owns the packages, the key builder, the start check and the store skeletons; #737, #738 and #760 own the contract members (names here are their recommended shapes and are read from `main` when each pull request starts); #1257 owns the tenant-scope primitive and the fail-closed gate in the orchestrators; this plan owns the Dapr side only. Order: Phase 1, then outbox, saga, inbox, then the opt-in removal.

---

## Design Choices

<details>
<summary><strong>1. Where the tenant of a stored row comes from (Dilemma D1, the issue's D1 and D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The row's own tenant (`IOutboxMessage.TenantId`, `ISagaState.TenantId`) and the explicit tenant argument of the strict members; the store never reads the ambient scope** | Works in background processors, which run in their own scopes with no request tenant; one source of truth, stamped once by the orchestrator through the shared resolver (#737, #738); no scoped dependency in the store | Needs the contract members first (Prerequisites) |
| **B) The ambient `IRequestContext.TenantId` read inside the store** | No contract change | Breaks background processors (no tenant in their scope: every read denies or reads across tenants); a fifth copy of the tenant rule that #1257 removes |

### Chosen Option: **A, the row's own tenant** (recommended, pending the maintainer)

### Rationale

A wins because the processors read pending work across tenants outside any request and the contracts now carry the tenant; B wins only for an application that must use the Dapr stores before the tenancy plans land and accepts that processors need an ambient tenant. The strict by-tenant members reject a null tenant with `ArgumentNullException` and a blank one with `ArgumentException`, as #737 specifies.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Where isolation lives for the Guid-keyed stores (Dilemma D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A tenant segment in the key for all three stores: `encina:{store}:{tenant}:{id}` (each part percent-encoded as `DaprStateKey` of #387 does; a no-tenant row has the empty segment, which no tenant id can equal because tenant ids are never blank); the id-only members (`MarkAsProcessedAsync(Guid)` and siblings, `GetAsync(Guid)`) find the key in a per-scope identity map filled by every read and add of the scope, and fall back to a Dapr query by id for an id the scope has not seen** | Keyed access is tenant-separated: a strict by-tenant member (key built from the tenant and the id) cannot return another tenant's row, and "no two tenant and id pairs map to one key" holds by construction | The id-only members and the system-scope reads still cross tenants by design (they take no tenant), so for them isolation rests on the orchestrator gates of #737, #738 and #1257, which are not implemented yet; a query index on the id field; an identity map in a scoped store |
| **B) The tenant is a document field only for the outbox and saga (their Guid ids are globally unique; keys stay `encina:{store}:{id}`); strict members filter by the field, a create-if-absent write rejects a duplicate id; the tenant goes into the key only where the id is caller-supplied (the inbox, through #760's tenant-qualified message id)** | Smallest change; the same shape as the relational providers (primary key id, tenant column); no id-only lookup problem | Isolation is by filter and check, not by key; a duplicate Guid across tenants is rejected rather than separated |

### Chosen Option: **A, a tenant segment in the key** (recommended, pending the maintainer)

### Rationale

A wins for the stronger property the issue asks for on keyed access (a wrong-tenant lookup through a strict member cannot succeed by key); the rule that follows is that a tenant-scoped caller uses only the strict by-tenant members, and a negative test proves the strict paths never call the id-only fallback. Two tenants may hold the same Guid under A: an id-only member whose id query matches rows of more than one tenant returns `encina.dapr.state_id_ambiguous` (`Conflict`; ADR-062 R2 reads verbatim "Duplicates and "exists" are `AlreadyExists`. A version mismatch, an operation in progress and an invalid transition are `Conflict`. Do not use `FailedPrecondition` before #3420.", and an ambiguous id is none of those cases exactly, so `Conflict` is chosen by analogy to the version-mismatch and invalid-transition cases, not read from the rule; constant message), changes nothing and returns nothing, and a test covers two tenants with one id. B wins when simplicity and the relational shape matter more than structural isolation, in which case Phase 1 is dropped and Phases 2 and 3 only add the field, the strict queries and the create-if-absent write. Both options satisfy "no two tenant and id pairs map to one key" for rows that exist, A by key and B by rejecting the duplicate. The key encoding is injective: each part is percent-encoded for `%`, `:` and `|` and the parts are joined with `:`, so a key parses to exactly one (store, tenant, id) triple, proved by the property test of Phase 1.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. How processors read across tenants (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The existing system-scope members (`GetPendingMessagesAsync`, `GetStuckSagasAsync`, `GetExpiredSagasAsync`, `GetExpiredMessagesAsync`) query without a tenant filter; the strict by-tenant members add an equality filter on the stored tenant** | The processors work unchanged; the same split as #737, #738 and #760; one query per batch | Every tenant shares a batch (no per-tenant fairness) |
| **B) The processors enumerate tenants (`ITenantStore`, `src/Encina.Tenancy/Abstractions/ITenantStore.cs`) and call the by-tenant members once per tenant** | Per-tenant batch limits and fairness | A new dependency of the stores or processors on the tenant store; a new tenant is invisible until listed; one query per tenant per cycle |

### Chosen Option: **A, system-scope reads stay unfiltered** (recommended, pending the maintainer)

### Rationale

A wins because the processors of #737 and #738 already read system-scope and the contracts keep those members; B wins for a deployment where one noisy tenant must not starve the others. A system-scope read deliberately returns rows of every tenant, with their tenant, which the dispatcher restores (#1164, open); it is meant only for the processors, and keeping tenant-scoped callers off it rests on the orchestrator gates of #737, #738 and #1257 (not implemented yet), not on this store.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. One component for all tenants or a component per tenant (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One Dapr state-store component named by `DaprStateStoreOptions.StoreName`; tenants separated by the key and the stored field** | Works with the components a sidecar loads at start; new tenants need no deployment | Tenants share a database; separation is logical |
| **B) A component per tenant, selected by a resolver from the tenant id** | Physical separation, per-tenant credentials and encryption | The sidecar loads components at start, so a new tenant needs a deployment; the number of components grows with tenants |

### Chosen Option: **A, one component** (recommended, pending the maintainer)

### Rationale

A wins for the general case and the available sidecar model; B wins for a regulated deployment that requires physical separation and has a small, known set of tenants. B would add a resolver seam to the stores in a later pull request without changing the key.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. The shared-keys opt-in of #387 is removed</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Remove `DaprStateStoreOptions.AllowSharedTenantKeys`, the code `encina.dapr.state_requires_tenant_optin`, the start-check rule and the `Encina.Tenancy` project reference of `Encina.Dapr.StateStore`, in the last pull request, once every store is tenant-aware** | One behavior; nothing stays for a case that no longer exists | The pull request edits files of #387 |
| **B) Keep the opt-in as a harmless flag** | No edit of #387 files | A setting that does nothing, which is a compatibility layer |

### Chosen Option: **A, remove it completely**

### Rationale

The refusal exists because keys share rows across tenants. Under D2 option A the key carries the tenant; under D2 option B Guid ids are unique and a duplicate is rejected by the create-if-absent write, and inbox ids are tenant-qualified by #760, so under either answer the stores no longer alias two tenants' rows silently and the refusal and its opt-in answer a question that is gone. What the refusal never covered, a write with no tenant while tenancy is on, is enforced by the stores themselves from Phase 2 on (`AllowTenantlessRows`, below), so removing the flag opens no hole. A flag that does nothing is forbidden compatibility code. The removal lands after the three stores are tenant-aware so the refusal protects every intermediate state.

**Class:** Settled
**Settled by:** AGENTS.md section 1 (pre-1.0, no compatibility layers) and section 3 (never add compatibility aliases or layers: change it completely)

</details>

<details>
<summary><strong>6. The tenant tag on the state-store telemetry</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Add `encina.tenant_id` to the spans and counters of the stores only when multi-tenancy is on and the operation has a tenant; omit it otherwise** | Follows the platform rule; cardinality stays bounded for single-tenant hosts | One conditional in the stores' diagnostics |
| **B) Always tag, with `default` for no tenant** | Uniform | A tag for hosts that never enabled tenancy; a high-cardinality tag by default |

### Chosen Option: **A, tagged only with a tenant**

### Rationale

ADR-054 D4 puts the tenant tag on telemetry only when multi-tenancy is on, with the key `encina.tenant_id` (`src/Encina/Recoverability/RetryMetrics.cs` line 89 follows it); the tenant id is never a log or error message value. The rule itself is already stated by #387 Phase 9 (`DaprDiagnostics`: the tenant is a span attribute and a metric tag only when multi-tenancy is on); this plan makes the stores pass the row tenant to it and tests it in each store pull request.

**Class:** Trivial
**Settled by:** ADR-054 D4; `src/Encina/Recoverability/RetryMetrics.cs` line 89

</details>

---

## Implementation Phases

### Phase 1: A tenant-aware key builder (pull request 1)

> **Goal**: `DaprStateKey` takes the tenant and every store passes it. Prerequisite: #387 pull requests 4 to 7. Dropped when D2 option B is chosen.

<details>
<summary>Tasks</summary>

1. `DaprStateKey.Build(string store, string? tenantId, string id)` (internal static, the `Build(store, id)` of #387 pull request 4 is replaced, not overloaded) returns `encina:{store}:{tenant}:{id}`; a null tenant is the empty segment, a blank (non-null) tenant is an `ArgumentException`, each part percent-encodes `%`, `:` and `|`. The three stores pass `null` in this pull request, so every key gets the empty segment and each build stays green; later pull requests pass the row tenant.
2. Tests: `DaprStateKeyTests` edit (parts, empty segment, blank tenant), `DaprStateKeyPropertyTests` edit (FsCheck injectivity over generated (store, tenant, id) triples, with ids and tenants containing `:`, `%`, `|` and the literal `default`, and round trip through a test-only parser), the key assertions of the three store unit tests (`OutboxStoreDaprTests`, `InboxStoreDaprTests`, `SagaStoreDaprTests`), manifest edit.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina.Dapr.StateStore (#387) has DaprStateKey.Build(store, id) and three stores that call it. Isolation by key needs a tenant segment.
TASK: Replace Build(store, id) with Build(store, tenantId, id), pass null from the three stores, and prove injectivity with a property test.
KEY RULES: no overload kept for the old signature; blank tenant is ArgumentException, null is the empty segment; percent-encode %, : and | in every part; the tenant id never appears in a log or error message; targets never go down; CRAP <= 10.
REFERENCE FILES: src/Encina.Dapr.StateStore/DaprStateKey.cs (after #387), docs/plans/dapr-integration-implementation-plan-387.md (phase 4), docs/plans/multitenancy-spec002-implementation-plan-1257.md (design choice 2).
```

</details>

---

### Phase 1b: The tenantless-write gate option (pull request 1b)

> **Goal**: the fail-closed rule the issue asks for ("a missing tenant denies when tenancy is on") exists before any store uses it. Prerequisite: #387 pull requests 4 to 7. Independent of D2.

<details>
<summary>Tasks</summary>

1. `DaprStateStoreOptions.AllowTenantlessRows` (default false): the explicit opt-out for operator or system rows (a row with no tenant, `TenantScope(null, true)` of #1257). The stores of Phases 2 to 4 take an optional `MultiTenancyMarker? tenancy = null` constructor parameter (the precedent is `DeadLetterManager`, `src/Encina.Messaging/DeadLetter/DeadLetterManager.cs` lines 22 to 40 and 78) and, with the marker registered and no tenant on the row, `AddAsync` returns `encina.dapr.state_tenant_required` (`InvalidRequest`, R3: a missing tenant, constant message) unless the option is set; without the marker nothing changes.
2. `DaprStateStoreStartCheck.cs` logs the opt-out once at start when it is set with the marker registered: `DaprStateStoreLog.cs` 80303 (tenantless rows allowed, Warning, no values); the claim row `DaprStateStore | 80303-80304 | #4598` in the registry table "Plan claims inside existing ranges and blocks" (through `docs-writer`); `PublicAPI.Unshipped.txt` and the manifest (through `mechanical-fixer`).
3. Tests: options test edit, start-check test edit (logged when set with the marker, silent otherwise).

</details>

<details>
<summary>Prompt for AI Agents — Phase 1b</summary>

```text
CONTEXT: #387 has DaprStateStoreOptions and DaprStateStoreStartCheck; the stores of Phases 2 to 4 will deny a tenantless write when tenancy is on.
TASK: Add AllowTenantlessRows, log its use once at start (EventId 80303) and add the registry claim row.
KEY RULES: the opt-out is explicit and logged (AGENTS.md section 3); no values in the log; EventIds 80303-80304 only; PublicAPI and manifest through mechanical-fixer, the registry row through docs-writer; targets never go down.
REFERENCE FILES: src/Encina.Dapr.StateStore/DaprStateStoreStartCheck.cs (after #387), src/Encina.Messaging/DeadLetter/DeadLetterManager.cs.
```

</details>

---

### Phase 2: The outbox store (pull request 2)

> **Goal**: `OutboxStoreDapr` stores and reads by tenant. Prerequisite: Phases 1 and 1b and #737 implemented (`IOutboxMessage.TenantId` and the strict by-tenant read).

<details>
<summary>Tasks</summary>

1. The outbox entity gains `TenantId` (the `IOutboxMessage` member #737 adds); `AddAsync` builds the key from the row's tenant, applies the tenantless-write gate of Phase 1b, and writes with an ETag-checked create so a duplicate id is `encina.dapr.state_duplicate_id` (`AlreadyExists`, R2, constant message), never an overwrite.
2. The strict member #737 recommends, `GetPendingByTenantAsync(string tenantId, int batchSize, int maxRetries, ...)`, through the Dapr query API with an equality filter on the stored tenant and the pending predicate of the existing member (the member names and signatures are read from `main` when the pull request starts); a query failure is `encina.dapr.state_tenant_query_failed` (`Internal`, R4), constant message.
3. Id-only members (`MarkAsProcessedAsync`, `MarkAsFailedAsync`, `MarkAsExhaustedAsync`, `RequeueExhaustedAsync`): the scoped store keeps an identity map id to key, filled by `AddAsync`, `GetPendingMessagesAsync` and the by-tenant read; an id not in the map is resolved by a Dapr query on the id field (an internal `DaprStateIdLookup` shared with the saga store); an id that is nowhere is not found, never an error that names the id, and an id that matches rows of more than one tenant is `encina.dapr.state_id_ambiguous` (`Conflict`, R2, constant message): nothing is marked or returned. The id-only members and the system-scope reads cross tenants by design and are for the processors; a tenant-scoped caller uses the strict by-tenant member (Design Choice 2).
4. `Diagnostics/DaprStateStoreLog.cs` gains 80304 (tenant query failed, Error: code, no tenant id) in the range `DaprStateStore` 80300-80349 that #387 registers; the store passes the row tenant to the `DaprDiagnostics` span and metric of #387 Phase 9 (Design Choice 6; if its helper has no tenant parameter, the edit of `DaprDiagnostics.cs` is counted in this pull request); `PublicAPI.Unshipped.txt` (through `mechanical-fixer`).
5. Tests: unit over a fake `DaprClient` (key, duplicate id, identity map hit and miss, query fallback, two tenants with one id, by-tenant filter, blank tenant, tenantless write denied with the marker and allowed with the option, tenant tag present only with tenancy on and a tenant, cancellation propagates), a negative test that the strict by-tenant path never calls the id fallback, guard edit (null and blank tenant on the new public member), integration on the `Dapr` collection with a queryable component: two tenants add rows, tenant A's by-tenant read never returns tenant B's, a system-scope read returns both, id-only marks work after a read and for an unseen id; manifest edit.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Phase 1 is merged and #737 added IOutboxMessage.TenantId and a strict by-tenant read to IOutboxStore. OutboxStoreDapr (#387) stores rows through the Dapr state API with a query for pending rows.
TASK: Make OutboxStoreDapr tenant-aware: row tenant in the key and the document, create-if-absent writes, the by-tenant query, and id-only members through an identity map with a query fallback.
KEY RULES: never read the ambient tenant in the store; a duplicate id is state_duplicate_id (AlreadyExists R2); an id matching two tenants is state_id_ambiguous (Conflict R2); a tenantless write is denied with the marker unless AllowTenantlessRows (InvalidRequest R3); no EncinaError.Message, tenant id or row id in logs or error messages; cancellation propagates, never a Left; the store is scoped and the DaprClient is a singleton; a cross-tenant read is the system-scope member only; EventId 80304 only; CRAP <= 10 (small private methods).
REFERENCE FILES: src/Encina.Dapr.StateStore/OutboxStoreDapr.cs (after #387), docs/plans/outbox-tenant-id-implementation-plan-737.md, src/Encina.Messaging/Outbox/IOutboxStore.cs.
```

</details>

---

### Phase 3: The saga store (pull request 3)

> **Goal**: `SagaStoreDapr` stores and reads by tenant. Prerequisite: Phase 2 and #738 implemented.

<details>
<summary>Tasks</summary>

1. `DaprSagaState` gains `TenantId`; `AddAsync` and `UpdateAsync` key by the state's tenant (an update never changes the key; a state whose tenant differs from the stored one is rejected with `encina.dapr.state_tenant_mismatch`, `Forbidden`, R6 ("identity conflicts (subject-claim, tenant or scope conflicts) are `Forbidden`"), constant message); the tenantless-write gate of Phase 1b, `state_duplicate_id` and `state_id_ambiguous` apply as in Phase 2; ETag handling of #387 is unchanged.
2. The members #738 recommends, `GetForTenantAsync(Guid sagaId, string? tenantId, ...)` (a key lookup with the tenant segment) and `GetActiveByTenantAsync(string tenantId, int batchSize, ...)` (the query with a tenant equality filter); `GetAsync(Guid)` keeps its system-scope meaning through the identity map and the id query of Phase 2; `GetStuckSagasAsync` and `GetExpiredSagasAsync` stay unfiltered (Design Choice 3).
3. Code `encina.dapr.state_tenant_mismatch` added to `DaprStateStoreErrors.cs`; no new log id (the failure is returned and logged by the orchestrator's own messages).
4. Tests: unit (tenant key, mismatch on update, identity map, ambiguous id across two tenants, tenantless write gate, tenant tag only with tenancy on, by-tenant listing, the strict path never calls the id fallback), guard edit, integration (two tenants, same saga type, no cross reads), manifest edit, `PublicAPI.Unshipped.txt`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Phase 2 is merged, including DaprStateIdLookup and the identity map. #738 added ISagaState.TenantId, GetForTenantAsync and GetActiveByTenantAsync.
TASK: Make SagaStoreDapr tenant-aware with the same rules as the outbox store, plus the tenant-mismatch rejection on update.
KEY RULES: tenant from the state, never ambient; ADR-062 named category (Conflict R2) with a constant message; ETag semantics unchanged; strict members reject null and blank tenants; no tenant or saga id in logs; targets never go down.
REFERENCE FILES: src/Encina.Dapr.StateStore/SagaStoreDapr.cs (after #387), docs/plans/saga-tenant-implementation-plan-738.md, src/Encina.Messaging/Sagas/ISagaStore.cs.
```

</details>

---

### Phase 4: The inbox store (pull request 4)

> **Goal**: `InboxStoreDapr` supports the tenant-qualified message id and the by-tenant reads. Prerequisite: Phase 3 and #760 implemented.

<details>
<summary>Tasks</summary>

1. Under the shape #760 recommends (the orchestrator qualifies the message id through its key helper, so `IInboxStore` keeps addressing rows by one string), the store passes `null` as the key tenant: the isolation is in the id, which `DaprStateKey` percent-encodes unchanged, and the first-write-wins create of #387 gives per-tenant idempotency because two tenants' ids differ. The document stores the row's `TenantId` for the queries below.
2. The strict members #760 recommends, `GetByTenantAsync(string tenantId, int skip, int take, ...)` and `GetExpiredByTenantAsync(string tenantId, int batchSize, ...)`, through the query API with an equality filter on the stored tenant; `GetExpiredMessagesAsync` stays system-scope. Should #760 choose its composite-key alternative, the store takes the tenant from the new argument of the keyed members instead and the key gets the tenant segment as in Phase 2.
3. The tenantless-write gate of Phase 1b applies to `AddAsync` of a row with no tenant; the row tenant goes to the `DaprDiagnostics` tag as in Phase 2.
4. Tests: unit (qualified ids of two tenants coexist and a duplicate in one tenant is detected, by-tenant reads, tenantless write gate, tenant tag), guard edit, integration (two tenants deliver the same external id and both process it once), manifest edit, `PublicAPI.Unshipped.txt`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Phase 3 is merged. #760 makes the inbox message id tenant-qualified (InboxMessageKey) and adds strict by-tenant reads.
TASK: Store the tenant in the inbox document, pass the qualified id through the key builder, and implement the by-tenant reads.
KEY RULES: no second qualification of an already qualified id; first-write-wins create stays; tenant from the row; no id or tenant in logs; targets never go down.
REFERENCE FILES: src/Encina.Dapr.StateStore/InboxStoreDapr.cs (after #387), docs/plans/inbox-tenant-id-implementation-plan-760.md, src/Encina.Messaging/Inbox/IInboxStore.cs.
```

</details>

---

### Phase 5: Remove the shared-keys opt-in and finish (pull request 5)

> **Goal**: Design Choice 5, the cross-store integration test and the documentation. Prerequisite: Phases 2 to 4.

<details>
<summary>Tasks</summary>

1. Delete `AllowSharedTenantKeys` from `DaprStateStoreOptions`, the code `encina.dapr.state_requires_tenant_optin` from `DaprStateStoreErrors.cs`, the tenancy rule and its log use in `DaprStateStoreStartCheck.cs`, and the `Encina.Tenancy` `ProjectReference` from `Encina.Dapr.StateStore.csproj`; edit the start-check tests; `PublicAPI.Unshipped.txt` (the removed member leaves its line, through `mechanical-fixer`). Only `state_requires_tenant_optin` is removed here. The merged #387 plan also declares `encina.dapr.state_query_unsupported` as `FailedPrecondition`, which ADR-062 R2 forbids before #3420; that is a defect of the #387 plan, not of this one, and its correction is owned by the orchestrator's correction issue for #387 (this plan neither edits #387 nor reuses that category).
2. An integration test with `MultiTenancyMarker` registered: the three stores run for two tenants on one component and no read crosses tenants; a DI test builds the provider with the marker, with and without, using `ValidateOnBuild` and `ValidateScopes`.
3. Documentation: README of `Encina.Dapr.StateStore` (key layout, the index the component needs on the tenant and id fields, the opt-in removal), XML documentation on the new members, changelog fragment `changelog.d/4598-dapr-tenant-state-stores.changed.md` (through `mechanical-fixer`), Load and Benchmark justification `.md` files (I/O bound to the sidecar), no hand-typed coverage figures.
4. Per-file targets (each set by the pull request that carries its tests; the files are #387's, so no row exists on `main`; the figures below are this plan's own claim for the members it adds, a guard figure is argument checks only (15 to 40 is realistic, as the `Encina.Cdc` guard 15 and `OutboxCdcHandler` 15.3% evidence shows), and if the #387 manifest row is higher it stays, never lowered):

   | File (pull request) | Unit | Guard | Contract | Property | Integration | Justification |
   |------|-----:|------:|---------:|---------:|------------:|---------------|
   | `DaprStateKey.cs` (1) | 100 | 0 | 0 | 90 | 0 | Pure function; the property test proves injectivity, internal static |
   | `OutboxStoreDapr.cs` (2) | 90 | 40 | 0 | 0 | 70 | A fake client drives every branch including the new members; a queryable component covers the real path |
   | `DaprStateIdLookup.cs` (2) | 95 | 0 | 0 | 0 | 60 | Internal helper, unit tested with a fake client; one integration case for the real query |
   | `SagaStoreDapr.cs` (3) | 90 | 40 | 0 | 0 | 70 | Same as the outbox store, for `ISagaStore`; Contract 0 because no behavioral suite for `ISagaStore` exists on `main` |
   | `InboxStoreDapr.cs` (4) | 90 | 40 | 0 | 0 | 70 | Same, for `IInboxStore` |
   | `DaprStateStoreStartCheck.cs` and `DaprStateStoreOptions.cs` (1b, edits) | 92 | 0 | 0 | 0 | 0 | The opt-out branch and its log asserted; integration of the start check is set in 5 |
   | `DaprDiagnostics.cs` (2, edit in `Encina.Dapr`, only if its helper has no tenant parameter) | 90 | 0 | 0 | 0 | 0 | The tenant parameter and its tag asserted by the listener-based tests of the stores; #387's manifest row for the file is kept and not lowered |
   | `DaprStateStoreErrors.cs`, `DaprStateStoreLog.cs` (1b, 2, 3, 5) | 100 | 0 | 0 | 0 | 0 | Constants and generated methods, each called by an emitter of its pull request |
   | `DaprStateStoreStartCheck.cs` (5, edit) | 92 | 0 | 0 | 0 | 60 | The tenancy branch is deleted; the remaining branches keep their tests |

5. Verification: zero warnings; every flag at its target; `coverage-report.cs --check-justifications`; the local CRAP gate on the touched methods.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: All three Dapr stores are tenant-aware. AllowSharedTenantKeys and its start-check rule are obsolete.
TASK: Remove the opt-in, its error code, the start-check rule and the Encina.Tenancy project reference; add the cross-store two-tenant integration test and the DI test; hand documentation to docs-writer.
KEY RULES: change it completely, no leftover flag; every removed public member leaves PublicAPI correctly (through mechanical-fixer); no hand-typed coverage figures in docs; never edit CHANGELOG.md; no private application names.
REFERENCE FILES: src/Encina.Dapr.StateStore (after Phases 1 to 4), .claude/skills/encina-docs/SKILL.md, changelog.d/README.md.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard / Spec | Relevance | Notes |
|-----------------|-----------|-------|
| `AGENTS.md` sections 1, 3, 5, 6, 7, 9 | No compatibility layers, `EncinaError.Message` and fail-closed rules, provider coherence, 12 functions, EventIds, coverage | All phases |
| SPEC-002 REQ-061 and AC-043 | A fixed default tenant when tenancy is off; queries filter by tenant | Design Choices 1 to 3 |
| ADR-054 D4, ADR-062 (R2, R4) | Tenant tag only with tenancy on; `Conflict` and `Internal` categories | Design Choices 5 and 6, Phases 2 and 3 |
| Dapr state management (keys, ETags, transactions, query API) | Keys, optimistic concurrency, queries need an indexed, query-capable component | Phases 1 to 5 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `Encina.Dapr.StateStore` (planned, #387) | `src/Encina.Dapr.StateStore/` (not on `origin/main`) | `DaprStateKey`, the three stores, the start check, the options: all edited |
| `IOutboxStore`, `ISagaStore`, `IInboxStore` | `src/Encina.Messaging/Outbox`, `Sagas`, `Inbox` | The contracts, today without a tenant; #737, #738 and #760 add the members |
| `MultiTenancyMarker`, `IRequestContext.TenantId` | `src/Encina/Abstractions/` | Tenancy signal and ambient tenant (not read by the stores) |
| `ITenantStore` | `src/Encina.Tenancy/Abstractions/ITenantStore.cs` | The enumeration option of Design Choice 3 B |
| The `Dapr` integration collection (planned, #387) | `tests/Encina.IntegrationTests/` | Two-tenant tests on a queryable component |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `DaprStateStore` (#387) | 80303-80304 | The first spare ids of the range 80300-80349 that the #387 plan registers (ids 80300-80302 used there, 80303-80349 spare); 80303 tenantless rows allowed (Phase 1b), 80304 tenant query failed (Phase 2). The registry on `main` has no Dapr row yet (#387 pull request 4b registers the range), so the claim row `| DaprStateStore | 80303-80304 | #4598 |` is added to "Plan claims inside existing ranges and blocks" in Phase 1b. #4597 claims its ids in `DaprCore` 80253-80299, not here |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production code | 2 new, 6 edits | `DaprStateIdLookup`, `DaprStateKey` edit, 3 stores, entities, codes, `Log`, options, start check |
| Tests | 12 | key and property tests, 3 store tests, 3 guard edits, 3 integration tests, start-check and DI tests |
| **Pull request 1** | **10** | `DaprStateKey`, 3 stores, key unit test edit, key property test edit, 3 store unit test edits, manifest edit; about 350 lines |
| **Pull request 1b** | **8** | options edit, start check edit, `Log` edit, options test edit, start-check test edit, `PublicAPI.Unshipped.txt`, manifest edit, registry doc edit; about 250 lines |
| **Pull request 2** | **13** | outbox store, outbox entity, id lookup, codes edit (`state_duplicate_id`, `state_id_ambiguous`, `state_tenant_required`, `state_tenant_query_failed`), `Log` edit, outbox unit test, id lookup test, guard edit, integration test, `PublicAPI.Unshipped.txt`, manifest edit (`Encina.Dapr.StateStore.json`), `DaprDiagnostics.cs` edit and its `Encina.Dapr.json` manifest edit (both only if the helper of #387 Phase 9 has no tenant parameter, otherwise 11); about 900 lines |
| **Pull request 3** | **8** | saga store, saga entity, codes edit (`state_tenant_mismatch`), saga unit test, guard edit, integration test, `PublicAPI.Unshipped.txt`, manifest edit; about 750 lines |
| **Pull request 4** | **7** | inbox store, inbox entity, unit test, guard edit, integration test, `PublicAPI.Unshipped.txt`, manifest edit; about 600 lines |
| **Pull request 5** | **12** | options, codes, start check, csproj, start-check test edit, integration test, DI test, README, changelog fragment, 2 justification files, `PublicAPI.Unshipped.txt`; about 500 lines |

Implementers and callers: `DaprStateKey.Build` is internal with three call sites (the stores), changed together in pull request 1; the Messaging store interfaces change in #737, #738 and #760, whose implementers include the Dapr stores, so each of those plans lists the Dapr stores as implementers when it is implemented after #387 (this plan adds the members, and each pull request here builds against the interface members that are on `main` at that time). Each pull request builds alone in order 1 to 5.

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina is a pre-1.0 .NET 10 / C# 14 library; no backward compatibility, zero warnings, ROP (Either<EncinaError, T>). Encina.Dapr.StateStore (#387) implements the Outbox, Inbox and Saga stores on the Dapr state API; #737, #738 and #760 give the store contracts a tenant.

IMPLEMENTATION OVERVIEW: PR1 tenant-aware key builder with an injectivity property test; PR1b AllowTenantlessRows and EventId 80303; PR2 outbox store (row tenant in key and document, create-if-absent, by-tenant query, identity map and id query for id-only members, ambiguous id denied, EventId 80304); PR3 saga store; PR4 inbox store; PR5 remove AllowSharedTenantKeys and its rule, cross-store test, documentation. Dilemmas D1 to D4 are implemented as the maintainer answers, the recommended options until then.

KEY PATTERNS: tenant from the row or the explicit argument, never ambient; a null tenant is the empty key segment, a blank tenant is rejected; percent-encode %, : and | in every key part; strict members reject null and blank tenants; system-scope reads stay unfiltered; duplicate ids are AlreadyExists; no tenant id, row id or error message in logs; the tenant tag only with tenancy on (ADR-054 D4); cancellation never a Left; targets never go down; CRAP <= 10.

REFERENCE FILES: docs/plans/dapr-integration-implementation-plan-387.md, docs/plans/outbox-tenant-id-implementation-plan-737.md, docs/plans/saga-tenant-implementation-plan-738.md, docs/plans/inbox-tenant-id-implementation-plan-760.md, docs/plans/multitenancy-spec002-implementation-plan-1257.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | The stores are the source of truth for pending work; the identity map is per scope and is not a cache. |
| 2 | OpenTelemetry | ✅ | The tenant tag `encina.tenant_id` on the stores' telemetry only with tenancy on (Design Choice 6, ADR-054 D4). |
| 3 | Structured Logging | ✅ | Two ids, 80303 and 80304, in `DaprStateStore` 80300-80349; error code only. |
| 4 | Health Checks | ❌ | The sidecar and component checks are #387's; this plan only deletes a start-check rule. |
| 5 | Validation | ✅ | Strict members reject null and blank tenants; key parts are encoded, not trusted. |
| 6 | Resilience | ❌ | No new external call; sidecar resilience is #387's and Dapr's own policies. |
| 7 | Distributed Locks | ❌ | Concurrency is ETag-based (#387); the lock set stays closed (AGENTS.md section 5). |
| 8 | Transactions | ❌ | #387's single-component state transaction is unchanged; no atomicity claim with business data. |
| 9 | Idempotency | ✅ | The inbox keeps per-tenant idempotency through #760's qualified id (Phase 4); outbox and saga create-if-absent. |
| 10 | Multi-Tenancy | ✅ | The point of the issue: tenant in key and document, strict by-tenant reads, and a store-level fail-closed gate (a tenantless write is denied with `MultiTenancyMarker` registered unless `AllowTenantlessRows`), on top of the orchestrator gates (#737, #738, #1257). |
| 11 | Module Isolation | ⏭️ | #747 and #761 (open) add the module to the same rows and keys; the Dapr stores follow in a pull request after those land. |
| 12 | Audit Trail | ❌ | Audit belongs to the orchestrators; invocation audit is #4597. |

---

## Prerequisites & Dependencies

- **Blocking**: #387 pull requests 4 to 7 (key builder, stores, start check); #737 for Phase 2, #738 for Phase 3, #760 for Phase 4 (the contract members and the tenant stamping); Phase 5 needs Phases 2 to 4.
- **Related, not blocking**: #1257 (the resolver and the `default` convention; the key builder works under either answer), #747 and #761 (module on the same rows), #1164 (restoring the tenant on dispatch), #2676 (tenant telemetry helper plan), #4597 (Dapr follow-ups, a sibling plan that never edits the stores).
- **Sibling plans**: #4592, #4593 and #4597 do not touch `Encina.Dapr.StateStore`.

---

## Next Steps

1. Ask the maintainer D1 to D4 when work on #4598 starts; record the answers in `## Maintainer Decisions`.
2. Pull requests 1 and 1b: the key builder (10 files) and the tenantless-write option (8), after #387 pull requests 4 to 7.
3. Pull requests 2 to 4: outbox (12), saga (8), inbox (7), each after its tenancy plan is implemented.
4. Pull request 5: the opt-in removal, the cross-store test and documentation (12).
