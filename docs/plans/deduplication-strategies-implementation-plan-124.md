# Implementation Plan: `Encina.Messaging` Inbox deduplication strategies (content-hash key, custom key, time window)

> **Issue**: [#124](https://github.com/dlrivada/Encina/issues/124)
> **Type**: Feature
> **Verified against**: origin/main `123625a56` (2026-12-07); the repository targets `net11.0` (`Directory.Build.props`)
> **Complexity**: Medium (6 phases, 10 database providers, 14 pull requests)
> **Estimated Scope**: ~500-650 lines of production code + ~1,300-1,600 lines of tests

---

## Summary

Today the Inbox deduplicates one way: `InboxPipelineBehavior` takes requests marked `IIdempotentRequest`, uses `IRequestContext.IdempotencyKey` as `InboxMessage.MessageId`, and keeps the row for `InboxOptions.MessageRetentionPeriod` (30 days). Two facts in today's code shape this plan:

- No key can be derived from the message itself: a producer that sends no key gets `inbox.missing_message_id`.
- Expiry bounds retention only. `InboxOrchestrator.HandleExistingMessageAsync` never reads `ExpiresAtUtc`, so a row past its expiry still deduplicates until `MessagePurgeService` deletes it (daily by default). A short "time window" is therefore not honoured today.

This plan adds, opt-in per request type: a `[Deduplicate]` attribute selecting the key source (context key, content hash, or an application resolver) and a window; a deterministic content hasher with `[DeduplicateIgnore]`; and honest window semantics through one conditional reclaim operation on `IInboxStore` on all 10 database providers.

**Not planned here (no duplication)**:

- [#334](https://github.com/dlrivada/Encina/issues/334) (plan `idempotency-store-implementation-plan-334.md`): the cache-side `IIdempotencyStore` under `DistributedIdempotencyPipelineBehavior`.
- [#355](https://github.com/dlrivada/Encina/issues/355) (plan `idempotency-http-api-implementation-plan-355.md`): HTTP header policy and replay marker.
- [#319](https://github.com/dlrivada/Encina/issues/319): keys composed from named request properties and key formats.
- [#3438](https://github.com/dlrivada/Encina/issues/3438): payload fingerprint of the distributed behaviour; [#2401](https://github.com/dlrivada/Encina/issues/2401): atomic claim for concurrent deliveries; [#3440](https://github.com/dlrivada/Encina/issues/3440): the answer for an in-progress duplicate.

Provider category: Database (10). Affected packages: `Encina.Messaging`, the six ADO.NET and Dapper packages, `Encina.EntityFrameworkCore`, `Encina.MongoDB`, `Encina.Testing.Fakes`, `Encina.OpenTelemetry`, `Encina` (EventId registry). No schema change: the derived key fits the existing `MessageId` column (255 characters on SQL Server and MySQL).

---

## Design Choices

<details>
<summary><strong>1. Where the strategies live (relation to the two existing behaviours)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Extend the Inbox only** | One durable record; works inside the business transaction (ADR-048); no overlap with #334 | A cache-only application gets no content-hash deduplication |
| **B) A strategy layer shared by the Inbox and the cache behaviour** | One vocabulary for both | Edits the behaviour that #334, #3438 and #3439 are about to change; larger and ordered after them |

### Chosen Option: **A — Inbox only** (recommended, pending the maintainer)

### Rationale

A wins for database applications, which already have the Inbox. B wins for a team that uses both behaviours and wants one attribute for both. The types of Phase 1 carry no Inbox-specific dependency, so B stays reachable later.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Deduplication store selection</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The database Inbox store; cache-backed deduplication stays `IDistributedIdempotentRequest`** | No second path to the cache; the choice is visible on the request type | The issue's `DeduplicationStore = Redis` option is not delivered as written |
| **B) A `DeduplicationStore` option (Database or Cache) on the Inbox** | One switch, as the issue shows | The Inbox would need a cache-backed `IInboxStore` or a second code path; a cache write is not atomic with the business transaction, so the guarantee changes silently with a setting |

### Chosen Option: **A — database store only** (recommended, pending the maintainer)

### Rationale

A wins when durability and atomicity with business data matter. B wins for high-volume short windows where occasional re-execution is acceptable and the application wants to change backend without touching request types.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Public model of a strategy</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Two independent settings: `DeduplicationKeySource` (`ContextKey`, `ContentHash`, `Custom`) and an optional window** | Any source combines with any window; `MessageId` and `IdempotencyKey` of the issue are the same thing today (`context.IdempotencyKey`) | Differs from the issue's six-value enum |
| **B) The issue's enum `MessageId`, `ContentHash`, `TimeWindow`, `IdempotencyKey`, `Composite`, `Custom`** | Matches the issue text | `TimeWindow` is not a key source (window of which key?); two values mean the same; `Composite` needs a second configuration to say what it composes |

### Chosen Option: **A — source plus window** (recommended, pending the maintainer)

### Rationale

A composite key is what a custom resolver returns, so no `Composite` value is needed. B wins if the maintainer wants parity with the wording of the issue and of comparable catalogues.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Extension seam: a provider interface or a key resolver over <code>IInboxStore</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IContentHasher` and `IDeduplicationKeyResolver<TRequest>`; records stay in `IInboxStore`; statistics are metrics** | No second persistence contract; 10 providers need one method, not a new store | No `IDeduplicationProvider` type or `GetStatsAsync` |
| **B) The issue's `IDeduplicationProvider` (`IsDuplicateAsync`, `MarkAsProcessedAsync`, `GetStatsAsync`)** | Matches the issue | Duplicates `IInboxStore`; check-then-mark is not atomic; statistics need new queries on 10 providers; cannot return the cached response |

### Chosen Option: **A — resolver seam** (recommended, pending the maintainer)

### Rationale

A wins while the Inbox is the only record. B wins if the maintainer wants a deduplication API usable outside the request pipeline (for example by a transport consumer that handles no `IRequest`).

**Class:** Dilemma

</details>

<details>
<summary><strong>5. What the content hash is computed over</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A dedicated canonical JSON writer: runtime type, properties in ordinal name order (recursively), `[DeduplicateIgnore]` members removed, UTF-8** | Stable across serializer settings, property declaration order and dictionary insertion order | New code to maintain and property-test |
| **B) Plain `System.Text.Json` with fixed options and a modifier that drops ignored members** | Less code | Dictionary and set order leaks into the hash |
| **C) The application's `IMessageSerializer`** | Reuses configuration | Not deterministic with `EncryptingMessageSerializer`, whose payload carries a nonce (`EncryptedPayloadFormatter`): identical messages would never match |

### Chosen Option: **A — canonical writer** (recommended, pending the maintainer)

### Rationale

C is not viable and is rejected on that ground. A wins for messages with dictionaries; B wins if message contracts are flat records and the smaller code is preferred. A serialization failure returns `Left` and the handler does not run (AGENTS.md section 3).

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Isolation of derived keys</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Every derived key (content hash or custom resolver output) is hashed with the request type name and the tenant and carries a reserved `dedup-sha256:` prefix; with tenancy on and no tenant the request is refused; a context key with that prefix is refused on every inbox path that uses the context key, with or without an attribute** | Identical payloads or resolver keys of two tenants or two types never share a row; a caller cannot pre-compute a derived key and send it as its own | One more refusal case; a resolver cannot share a row across types or tenants |
| **B) Hash the payload only, or store resolver output raw** | Shortest | Tenant B receives tenant A's cached response for an identical payload or business key |

### Chosen Option: **A — scoped, prefixed keys**

### Rationale

`MessageId` is the table's only key today and carries no tenant ([#760](https://github.com/dlrivada/Encina/issues/760) adds it), so isolation must be inside the key. Segments are length-prefixed so that no two tuples concatenate to the same input. Tenancy "on" means `MultiTenancyMarker` is registered. Raw context keys keep today's unscoped behaviour (#760); `InboxOrchestrator.ProcessAsync` stays callable by application code with any id.

**Class:** Settled

**Settled by:** AGENTS.md section 3 (compliance and security gates fail closed when the tenant is missing); B discloses one tenant's response to another

</details>

<details>
<summary><strong>7. Is the user part of the content-hash scope</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Include `IRequestContext.UserId` by default; `[Deduplicate(AcrossUsers = true)]` removes it** | Two users sending the same command both execute | A webhook delivered under changing service identities would not match without the flag |
| **B) Exclude the user; opt in** | Matches transport deduplication, which ignores the sender | Two users sending identical content: the second receives the first's response |

### Chosen Option: **A — user included by default** (recommended, pending the maintainer)

### Rationale

A wins for user-facing commands; B wins for system-to-system messages. A missing user hashes as an explicit empty segment.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Hash function</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) SHA-256** | No key to manage; same function as `DefaultCacheKeyGenerator` | A low-entropy payload (an identity number) can be recovered by guessing from the stored key |
| **B) HMAC-SHA-256 with an application secret** | Stored keys reveal nothing | A secret to configure, protect and rotate; rotation breaks matching inside the window |

### Chosen Option: **A — SHA-256** (recommended, pending the maintainer)

### Rationale

A wins when payloads are not guessable or the database is trusted with the payload anyway; B wins for special-category data (health) where the inbox table is more widely readable than the business tables.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Window anchor</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Fixed window from first receipt (`ExpiresAtUtc = ReceivedAtUtc + window`)** | Same as today's retention stamp and as Amazon SQS FIFO and Azure Service Bus duplicate detection | A steady stream of duplicates executes once per window |
| **B) Sliding window, renewed on each duplicate** | A noisy producer never re-triggers | A write per duplicate; a periodic legitimate message may never execute |

### Chosen Option: **A — fixed** (recommended, pending the maintainer)

### Rationale

A wins for redelivery protection; B wins to suppress a flapping alert source.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. How an expired, not yet purged row is replaced</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) New `IInboxStore.ReclaimExpiredAsync`: one conditional update (`ProcessedAtUtc IS NOT NULL AND ExpiresAtUtc <= now`) that resets the row and returns whether this caller won; a loser that finds the row unprocessed returns a `Left` without running the handler; only for types that declare a window** | Atomic: one of two racing reclaims wins; in-flight rows are untouched | A new method on 8 stores, one fake, one decorator and two test doubles |
| **B) `RemoveExpiredMessagesAsync` then `AddAsync`** | No contract change | `Remove` deletes by id without re-checking expiry in the six ADO.NET and Dapper stores and the fake (EF Core and MongoDB re-check), so a second instance can delete the fresh row and both execute |
| **C) A, applied to every inbox request** | One expiry rule | Changes behaviour of existing idempotent requests: a very late redelivery would execute again |

### Chosen Option: **A — conditional reclaim for windowed types** (recommended, pending the maintainer)

### Rationale

A wins on concurrency. B wins only if a single consumer instance is guaranteed. C wins if the maintainer wants "expired means absent" everywhere. Under A and C the purge must also stop deleting a just-reclaimed row: the six ADO.NET and Dapper stores and `FakeInboxStore` gain the processed-and-expired predicate in `RemoveExpiredMessagesAsync` (Phase 2). A delivery that reads the row after another one reset it follows the normal unprocessed path, the same concurrency gap as for a new message today (#2401).

**Class:** Dilemma

</details>

<details>
<summary><strong>11. Whether <code>[Deduplicate]</code> alone enables deduplication, and nested dispatch</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IIdempotentRequest` stays the gate; the attribute only refines it. A content-hash request is also deduplicated when sent from inside another dispatch** | One opt-in; nested content deduplication does what the attribute says | Attribute without marker does nothing unless it is detected and refused |
| **B) The attribute alone enables** | Less ceremony | Two ways to opt in |
| **C) A, but nested dispatch skips deduplication as it does today for a missing context key** | Consistent with the current remark on `InboxPipelineBehavior` | The declared content check silently does not run for nested sends |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

With A, `[Deduplicate]` on a type without the marker is refused with a `Left` on first use (fail loudly instead of silently ignoring; `RegisterInbox` receives no assemblies, so there is no type list to check at startup). C wins when the outer entry already covers all nested work.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. Failure semantics</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Every hasher, resolver or store failure is a `Left` and the handler does not run** | Predictable, no silent re-execution | A broken resolver blocks its request type |
| **B) Run the handler when deduplication fails** | Availability | Duplicates exactly when the protection is needed |

### Chosen Option: **A**

### Rationale

Exceptions thrown by an application resolver are turned into `Left` with the code `inbox.deduplication_key_failed`; only the exception type is recorded.

**Class:** Settled

**Settled by:** AGENTS.md section 3 (errors are never swallowed; `Either<EncinaError, T>`)

</details>

---

## Implementation Phases

### Phase 1: Core models and the content hasher (PR A)

<details>
<summary><strong>Tasks</strong></summary>

All under `src/Encina.Messaging/Inbox/`, namespace `Encina.Messaging.Inbox`:

1. `DeduplicationKeySource.cs`: enum `ContextKey`, `ContentHash`, `Custom`.
2. `DeduplicateAttribute.cs`: class attribute with `Source` (default `ContextKey`), `WindowSeconds` (0 means `InboxOptions.MessageRetentionPeriod`; negative throws `ArgumentOutOfRangeException`), `AcrossUsers`.
3. `DeduplicateIgnoreAttribute.cs`: property attribute.
4. `IContentHasher.cs`: `Either<EncinaError, string> ComputeKey(object message, ContentHashScope scope)`, and `public sealed record ContentHashScope(string RequestType, string? TenantId, string? UserId)` in the same file.
5. `Sha256ContentHasher.cs`: canonical writer (Design Choice 5), returns `dedup-sha256:` plus 64 hex characters (77 characters).
6. `IDeduplicationKeyResolver.cs`: `IDeduplicationKeyResolver<in TRequest>` with `Either<EncinaError, string> Resolve(TRequest request, IRequestContext context)`.
7. `PublicAPI.Unshipped.txt`, manifest `Encina.Messaging.json`; tests: unit, guard, contract (`IContentHasher`), property (same content gives same key; one changed non-ignored member changes it; ignored members and dictionary order do not).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: issue #124, plan docs/plans/deduplication-strategies-implementation-plan-124.md. Encina pre-1.0, net11.0.
TASK: Add the Phase 1 types and Sha256ContentHasher with unit, guard, contract and property tests. Nothing consumes them yet.
KEY RULES: deterministic output (ordinal property order, invariant formatting); ROP, never throw for a serialization
failure; no exception message in any error or log; XML docs; PublicAPI lines; at most 15 files.
REFERENCE FILES: src/Encina.Messaging/Inbox/InboxPipelineBehavior.cs,
src/Encina.Caching/KeyGeneration/DefaultCacheKeyGenerator.cs, src/Encina.Messaging/Serialization/IMessageSerializer.cs
```

</details>

### Phase 2: Conditional reclaim on the stores (PRs B1-B8, then C)

<details>
<summary><strong>Tasks</strong></summary>

Signature: `Task<Either<EncinaError, bool>> ReclaimExpiredAsync(IInboxMessage replacement, CancellationToken cancellationToken = default)`. It updates the row of `replacement.MessageId` only while it is processed and `ExpiresAtUtc <= now` (`TimeProvider`), setting `RequestType`, `ReceivedAtUtc`, `ExpiresAtUtc` and the metadata columns the factory fills, clearing `ProcessedAtUtc`, `Response`, `ErrorMessage`, `NextRetryAtUtc` and `RetryCount`; `Right(true)` when one row changed. It is committed on its own, as `AddAsync` is (ADR-048).

1. **B1-B8, one package each** (public method added to the concrete class first, so every PR builds): `InboxStoreADO` ×3, `InboxStoreDapper` ×3 (PostgreSQL columns are lower case and listed explicitly), `InboxStoreEF` (`ExecuteUpdateAsync` in an independent unit of work), `InboxStoreMongoDB` (`UpdateOneAsync` with the same filter). Each PR: store, `PublicAPI.Unshipped.txt`, manifest, one integration test file in the shared `[Collection]` fixture (EF Core: three database classes in one PR). **B1-B6 also** change `RemoveExpiredMessagesAsync` to delete only rows that are processed and expired (`TimeProvider` now), as EF Core and MongoDB already do, with a test that a reclaimed row survives a removal by its id.
2. **PR C, the contract**: `IInboxStore.cs` gains the member; same PR for every other implementer: `src/Encina.Testing.Fakes/Stores/FakeInboxStore.cs` (copies each field by name; its `RemoveExpiredMessagesAsync` gains the same predicate), `src/Encina.OpenTelemetry/MessagingStores/InstrumentedInboxStore.cs`, `SabotagingInboxStore` in `tests/Encina.IntegrationTests/Messaging/InboxPipelineScenario.cs`, `StatefulInboxStore` in `tests/Encina.UnitTests/Messaging/Inbox/InboxOrchestratorRetryTests.cs`; PublicAPI and manifests; contract test.
3. No script, EF configuration, entity or factory change: no column is added, so `000_CreateAllTables.sql` stays as is.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #124 Phase 2. MessageId is the primary key; expiry today only drives the purge.
TASK: Add ReclaimExpiredAsync to one store package per PR (B1-B8); then add it to IInboxStore and every remaining
implementer in one PR (C).
KEY RULES: one conditional UPDATE, no read-then-write; parameters only; CancellationToken; TimeProvider;
independent connection or unit of work like AddAsync; integration tests include two concurrent callers
(exactly one Right(true)), a not-yet-expired row and an unprocessed row (both Right(false)), and a reclaimed row that
survives RemoveExpiredMessagesAsync (ADO.NET, Dapper and the fake need the processed-and-expired predicate).
REFERENCE FILES: src/Encina.Dapper.PostgreSQL/Inbox/InboxStoreDapper.cs, src/Encina.EntityFrameworkCore/Inbox/InboxStoreEF.cs,
src/Encina.MongoDB/Inbox/InboxStoreMongoDB.cs, src/Encina.Messaging/Inbox/IInboxStore.cs
```

</details>

### Phase 3: Orchestrator, behaviour, configuration and DI (PRs D1 and D2)

<details>
<summary><strong>Tasks</strong></summary>

1. `Inbox/DeduplicationPolicy.cs` (new, internal): static per-generic-type cache of the attribute; computes the key from the source.
2. `Inbox/InboxPipelineBehavior.cs`: on every path that uses the context key (with or without an attribute) refuse a key with the reserved prefix. Without an attribute nothing else changes (under choice 10 option A). With `ContentHash` or `Custom`, derive the key (the resolver output is passed through `IContentHasher` with the same scope) and pass the window in `InboxMetadata`. A `[Deduplicate]` type without the marker, or `Custom` without a registered resolver, returns a `Left` on first use. Optional constructor dependencies `IContentHasher`, `IDeduplicationKeyResolver<TRequest>` and `MultiTenancyMarker`.
3. `Inbox/InboxOrchestrator.cs`: `InboxMetadata` gains `TimeSpan? Window`; new rows use `Window ?? MessageRetentionPeriod`; an existing processed row with `ExpiresAtUtc <= now` and a window calls `ReclaimExpiredAsync`. `Right(true)` runs the handler as a new message. `Right(false)` re-reads: a processed row returns its cached response; an unprocessed row (the winner's) returns `Left` `inbox.message_in_progress` (`ErrorCategory.Conflict`) **without running the handler**, never falling into `HandleExistingMessageAsync`'s retry path; the HTTP answer follows #3440. An absent row is added as new. A `Left` is returned.
4. `MessagingServiceCollectionExtensions.cs`: `TryAddSingleton<IContentHasher, Sha256ContentHasher>()` inside the `UseInbox` registration.
5. **D1 tests**: unit (including two concurrent deliveries of an expired key through the orchestrator with forced interleaving: the handler runs once), guard, DI test with `ValidateOnBuild` and `ValidateScopes`.
6. **D2, integration only**: a window and content-hash scenario with a fake clock in `tests/Encina.IntegrationTests/Messaging/InboxPipelineScenario.cs`, called from the 10 provider inbox test classes (11 files).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #124 Phase 3, after PRs A and C. InboxPipelineBehavior and InboxOrchestrator as on main.
TASK: D1: wire key resolution, the window, the first-use refusals and registrations. D2: the 10-provider scenario.
KEY RULES: without the attribute the only change is the refusal of a reserved-prefix context key; a reclaim loser never
runs the handler; every store Left fails the operation; fail closed on a missing tenant when MultiTenancyMarker is
registered; CRAP <= 10 on changed methods (extract methods from HandleExistingMessageAsync).
REFERENCE FILES: src/Encina.Messaging/Inbox/InboxOrchestrator.cs, src/Encina.Messaging/MessagingServiceCollectionExtensions.cs
```

</details>

### Phase 4: Cross-cutting integration (inside PR D1)

<details>
<summary><strong>Tasks</strong></summary>

1. Multi-tenancy: the tenant segment of Design Choice 6, with a two-tenant test.
2. Transactions: reclaim is independent; the processed mark stays atomic with the business effect (ADR-048).
3. Validation: attribute values and resolver output (non-empty; it is hashed, so its length does not reach the column) are checked; failures are `Left` with `ErrorCategory.InvalidRequest`.
4. Idempotency of the dead letter capture is unchanged: it stays keyed by the inbox message id.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: issue #124 Phase 4, part of PR D1.
TASK: Apply the tenancy, transaction and validation items with tests.
KEY RULES: no key value, payload or EncinaError.Message in logs, tags or errors.
REFERENCE FILES: docs/architecture/adr/048-inbox-record-vs-business-transaction.md
```

</details>

### Phase 5: Observability (PR E)

<details>
<summary><strong>Tasks</strong></summary>

1. Register `MessagingDeduplication = (14000, 14049)` in `src/Encina/Diagnostics/EventIdRanges.cs`, add its registry row, `PublicAPI` line and `AssemblyRanges` entry.
2. `Diagnostics/DeduplicationLog.cs` (`[LoggerMessage]`): 14000 duplicate suppressed (Debug), 14001 expired record reclaimed (Debug), 14002 key resolution failed (Warning, error code only), 14003 reclaim lost to another delivery (Debug).
3. `Diagnostics/DeduplicationMetrics.cs`: counter `encina.inbox.deduplication.checks` on the `Encina.Messaging` meter with tags `source` and `outcome` (`new`, `duplicate`, `reclaimed`, `failed`), tenant tag only when tenancy is on (ADR-054 D3, D4). The duplicate rate of the issue is `duplicate` over the total.
4. Activity tags `encina.inbox.deduplication.source` and `.outcome` on the existing inbox activity.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: issue #124 Phase 5. Check 14000-14049 is still free (registry, EventIdRanges.cs, docs/plans, open PR diffs).
TASK: Register the range, add the log class, counter and tags. If #3440 has merged its outcome counter, add the source
tag to it instead of a second counter for the same event.
KEY RULES: ADR-021; [LoggerMessage] only; no key values.
REFERENCE FILES: src/Encina.Messaging/Diagnostics/MessagePurgeMetrics.cs, src/Encina.Messaging/Diagnostics/InboxActivitySource.cs
```

</details>

### Phase 6: Testing closure and documentation (PR F)

<details>
<summary><strong>Tasks</strong></summary>

1. Benchmark `ContentHashBenchmarks` (`BenchmarkSwitcher`, results under `artifacts/performance/`): hashing is on the request path.
2. Load test justification `.md` (concurrency is covered by the two-caller integration test of each store; no new shared state).
3. Documentation: XML docs, `Encina.Messaging` README, `docs/features/deduplication.md` (states that concurrent first deliveries remain open until #2401), `docs/INVENTORY.md`, `ROADMAP.md` if listed, release notes, changelog fragment `changelog.d/124-deduplication-strategies.added.md`. An ADR is written if the maintainer chooses B in choice 1 (number assigned when the ADR pull request opens).
4. Verify: `dotnet build --configuration Release` with 0 warnings; per-flag measurement and the CRAP table.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: issue #124 Phase 6, after PR E.
TASK: Benchmark, justification file, documentation and changelog fragment.
KEY RULES: no hand-typed coverage figures; docs through docs-writer; English only.
REFERENCE FILES: AGENTS.md sections 9 and 11, changelog.d/README.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Requirement | How this feature meets it |
|----------|-------------|---------------------------|
| Idempotent Consumer (EIP) | Record processed identities and skip repeats | The Inbox, extended with derived identities |
| Amazon SQS FIFO | Content-based deduplication by SHA-256, fixed 5-minute interval | Choices 8 and 9 |
| Azure Service Bus duplicate detection | Fixed history window by message id | Choice 9 |
| ADR-048 | Inbox writes versus the business transaction | Reclaim is independent, like `AddAsync` |
| ADR-054, ADR-021 | Meter naming, tenant tag; EventId ranges | Phase 5 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `InboxPipelineBehavior`, `IIdempotentRequest` | `src/Encina.Messaging/Inbox/InboxPipelineBehavior.cs` | Entry point and opt-in gate |
| `InboxOrchestrator`, `InboxMetadata` | `src/Encina.Messaging/Inbox/InboxOrchestrator.cs` | Window and reclaim path |
| `IInboxStore` and 8 stores | provider `Inbox/` folders | New conditional operation |
| `MessagePurgeService` | `src/Encina.Messaging/Purge/` | Unchanged; the stores it calls re-check processed and expired when removing (Phase 2) |
| `DefaultCacheKeyGenerator` | `src/Encina.Caching/KeyGeneration/` | SHA-256 precedent |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | `MessagingDeduplication` = **14000-14049** (14000-14003 used) | Core and messaging zone, 13000-13999 full; no claim of 14000-14999 found in `EventIdRanges.cs`, the block registry, `docs/plans` or open PR diffs on 2026-12-07. The #126 plan takes 14050-14099 |

### Per-file coverage targets

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|-----:|------:|---------:|---------:|------------:|---------------|
| `Sha256ContentHasher.cs` | 95 | 40 | 60 | 80 | 0 | Pure code; guard reaches the null checks; no infrastructure |
| `DeduplicateAttribute.cs` | 100 | 80 | 0 | 0 | 0 | One validated property |
| `DeduplicateIgnoreAttribute.cs`, enum, interfaces, `ContentHashScope` | 0 | 0 | 0 | 0 | 0 | No executable code |
| `DeduplicationPolicy.cs` | 95 | 0 | 0 | 0 | 70 | Internal; `Encina.GuardTests` cannot reach it unless visible; raise if it can |
| `InboxPipelineBehavior.cs` | 95 | 5 | 5 | 0 | 85 | Current targets kept |
| `InboxOrchestrator.cs` | 100 | 30 | 0 | 0 | 75 | Current targets kept |
| `InboxStoreADO.cs` ×3 | 0 | 7 | 0 | 0 | 95 | Current targets; SQL needs a real database |
| `InboxStoreDapper.cs` ×3 | 17 | 13 | 0 | 0 | 95 | Current targets |
| `InboxStoreEF.cs` | 92 | 80 | 75 | 0 | 84 | Current targets |
| `InboxStoreMongoDB.cs` | 92 | 10 | 0 | 0 | 95 | Current targets |
| `FakeInboxStore.cs` | 80 | 40 | 0 | 0 | 0 | Current targets; test double |
| `MessagingServiceCollectionExtensions.cs` | 95 | 60 | 0 | 0 | 70 | Current targets |
| `InboxActivitySource.cs` | 85 | 0 | 0 | 0 | 0 | Current target; span wrapper |
| `EventIdRanges.cs` (`Encina`) | 95 | 0 | 0 | 0 | 0 | Current target; read by the allocation tests |
| `InstrumentedInboxStore.cs` | 88 | 74 | 0 | 0 | 0 | Current targets |
| `DeduplicationMetrics.cs` | 90 | 0 | 0 | 0 | 0 | Internal counter wrapper asserted with a meter listener |
| `DeduplicationLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated partials |

Guard tests (`tests/Encina.GuardTests` only): `Sha256ContentHasher.ComputeKey` null message and scope, `DeduplicateAttribute.WindowSeconds` negative, `ReclaimExpiredAsync` null replacement on each store, new behaviour constructor parameters (a null optional dependency is accepted).

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Production, new | 9 | 6 files of Phase 1, `DeduplicationPolicy.cs`, log and metrics |
| Production, modified | 16 | 8 stores, interface, fake, decorator, behaviour, orchestrator, DI, `EventIdRanges.cs`, activity source |
| Tests | ~28 | includes 8 store integration files and 2 test doubles |
| Metadata and docs | ~30 | PublicAPI, manifests, README, guide, changelog |

### Pull request split

| PR | Content | Files (max) |
|----|---------|-------------|
| A | Phase 1 | 13 |
| B1-B8 | One store package each | 6 |
| C | Contract and remaining implementers | 14 |
| D1 | Phases 3 and 4: 4 production files, PublicAPI, manifest, 3 unit, 1 guard, 1 DI test | 11 |
| D2 | Integration scenario: 1 shared file and 10 provider classes | 11 |
| E | Phase 5 | 9 |
| F | Phase 6 | 9 |

Each stays under 15 files and 1500 lines; B1-B8 add a public method nobody calls yet, so `main` builds after every merge.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
Encina pre-1.0, net11.0, C# 14, nullable, no backward compatibility. Issue #124 adds deduplication strategies to the
Inbox. The cache behaviour (#334), HTTP layer (#355), property-based keys (#319) and the concurrent claim (#2401) are
other issues.

IMPLEMENTATION OVERVIEW:
A: attributes, key source enum, IContentHasher, Sha256ContentHasher, resolver interface.
B1-B8: ReclaimExpiredAsync per store package. C: IInboxStore member and all other implementers.
D1: behaviour, orchestrator, DI and first-use checks. D2: 10-provider scenario. E: EventIds 14000-14049, log,
counter, tags. F: benchmark and docs.

KEY PATTERNS:
Opt-in by [Deduplicate] on an IIdempotentRequest; every derived key (content or custom) prefixed dedup-sha256: and
scoped by type, tenant and user; a reserved-prefix context key is refused on every inbox path; fixed window; one
conditional update to reclaim, whose loser never runs the handler; purge removes only processed expired rows; every
failure is a Left; no key or payload in telemetry.

REFERENCE FILES:
docs/plans/deduplication-strategies-implementation-plan-124.md, src/Encina.Messaging/Inbox/,
src/Encina.Dapper.PostgreSQL/Inbox/InboxStoreDapper.cs, src/Encina.Testing.Fakes/Stores/FakeInboxStore.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ⏭️ | Inbox lookup caching is [#695](https://github.com/dlrivada/Encina/issues/695); with it, reclaim must invalidate the cached row (note on that plan) |
| 2 | OpenTelemetry | ✅ | Counter and activity tags, Phase 5 |
| 3 | Structured Logging | ✅ | EventIds 14000-14003 |
| 4 | Health Checks | ❌ | No new dependency; `InboxHealthCheck` already covers the store |
| 5 | Validation | ✅ | Attribute values, resolver output, first-use refusals |
| 6 | Resilience | ❌ | No new external call |
| 7 | Distributed Locks | ⏭️ | Concurrent first delivery is [#2401](https://github.com/dlrivada/Encina/issues/2401) and [#714](https://github.com/dlrivada/Encina/issues/714); reclaim is atomic and its loser does not run the handler |
| 8 | Transactions | ✅ | ADR-048 contract kept |
| 9 | Idempotency | ✅ | This is the idempotency feature |
| 10 | Multi-Tenancy | ✅ | Tenant in the hash scope; the column is [#760](https://github.com/dlrivada/Encina/issues/760) |
| 11 | Module Isolation | ⏭️ | Module column is [#761](https://github.com/dlrivada/Encina/issues/761); the request type already separates modules' derived keys |
| 12 | Audit Trail | ❌ | Suppressing a duplicate changes no business state; telemetry records it |

---

## Prerequisites & Dependencies

| Issue | Relation | Notes |
|-------|----------|-------|
| [#2401](https://github.com/dlrivada/Encina/issues/2401) | Advisable first | Without a claim, two first deliveries can both execute; with it, reclaim should take the same claim |
| [#3440](https://github.com/dlrivada/Encina/issues/3440) | Shares telemetry and the in-progress path | Whichever merges second rebases `InboxOrchestrator` |
| [#1221](https://github.com/dlrivada/Encina/issues/1221) | Advisable first | The hash scope should use the stable type name; otherwise a type rename or assembly version changes every derived key. Until then the scope uses `Type.FullName`, not the assembly-qualified name |
| [#319](https://github.com/dlrivada/Encina/issues/319) | Related | Its generator can be offered as an `IDeduplicationKeyResolver<T>` |
| [#760](https://github.com/dlrivada/Encina/issues/760) | Related | Tenant column |
| [#3438](https://github.com/dlrivada/Encina/issues/3438) | Related | Its fingerprint could reuse the canonical writer |
| [#148](https://github.com/dlrivada/Encina/issues/148) | Related | Keys of scheduled messages, not covered here |

---

## Next Steps

1. At pick-up, re-check the choices against today's code and ask the maintainer Dilemmas 1 to 5 and 7 to 11; record the answers in `## Maintainer Decisions`, then run `check-plan.ps1` without `-Draft`.
2. Decide the order against #2401, #3440 and #1221.
3. Start PR A (it depends only on choices 3, 5, 7 and 8).
4. Re-check the 14000-14049 claim before PR E.
