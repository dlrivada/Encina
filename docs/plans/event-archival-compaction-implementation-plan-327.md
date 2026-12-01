# Implementation Plan: Event Archival and Stream Compaction (`Encina.Marten.Archival`)

> **Issue**: [#327](https://github.com/dlrivada/Encina/issues/327)
> **Type**: Feature
> **Related**: #323 (snapshot strategies), #324 (blue-green projection rebuild), #326 (Marten multi-tenancy), #322 (crypto-shredding), #697 (aggregate cache), #1239 (`Encina.Storage`, `IBlobStore`), #2667 (distributed lock `Either` contract), #3420 (FailedPrecondition decision), ADR-027, ADR-052, ADR-054, ADR-062
> **Complexity**: High (8 phases, 8 pull requests, one provider)
> **Estimated Scope**: ~1,800 lines of production code + ~5,400 lines of tests, documentation and manifests, in eight pull requests of at most 15 files and 1,500 lines (recommended answers to the Dilemmas assumed)

---

## Summary

### What exists today (read on 2026-12-01, `origin/main` `e6d03e23d`)

- `Encina.Marten` (`src/Encina.Marten`) has no archival, compaction or stream-splitting code. `IAggregateRepository<TAggregate>` loads by id and by version and appends with the expected version (`MartenAggregateRepository.SaveAsync` commits the session itself through `SaveChangesOrEjectAsync`). `SnapshotAwareAggregateRepository` loads the latest snapshot and replays only the events after it (`FetchStreamAsync(..., fromVersion: snapshot.Version + 1)`); `MartenAggregateRepository` always replays from version 1. `SnapshotOptions` (`Enabled`, `SnapshotEvery`, `KeepSnapshots`, `AsyncSnapshotCreation`) and `ISnapshotStore<T>` (`GetLatestAsync`, `GetAtVersionAsync`, `SaveAsync`, `PruneAsync`, ...) are the base of compaction.
- Marten 9.38.0 is pinned (`Directory.Packages.props`). Its documentation file (`Marten.xml`, checked in the local NuGet cache) shows what the store already offers: `IEventStorage.ArchiveStream` (soft-delete flag), `UseArchivedStreamPartitioning` (PostgreSQL list partitioning "if you are also aggressively using event stream archiving"), and a native stream compaction, `CompactStreamAsync<T>(id, configure)` (`StreamCompactingExecution`): it writes a `Compacted<T>` snapshot event, deletes the folded events, stamps the watermark `mt_streams.compacted_version`, and calls an optional `IEventsArchiver<TOperations>` hook "to intercept stream-compaction events before they are permanently deleted". Encina aggregates fold events through `IAggregate.LoadFromHistory` and an `Apply(object)` switch, not through Marten's aggregation conventions (`MartenAggregateRepository` remarks); whether Marten's compaction can fold such an aggregate is the first thing Phase 1 probes (Design Choice 6).
- `Encina.EventStoreDB` is not in `src/` and is excluded from every new feature by ADR-027. The packages `Encina.Archival.Azure` and `Encina.Archival.AWS` named by the issue do not exist. `Encina.Storage` (`IBlobStore`, with file system, S3 and Azure Blob providers) is planned in `docs/plans/storage-implementation-plan-1239.md` (merged plan, issue open, no code on main): it is the single blob primitive of the project, so cold storage is a design question (Design Choice 4).
- `Encina.DistributedLock` has `IDistributedLockProvider` (`TryAcquireAsync` returns `IAsyncDisposable?` today; ADR-052 changes it to `Either<EncinaError, Option<ILockHandle>>`, implemented by open issue #2667). A hosted-service precedent for a periodic loop exists in `src/Encina.Audit.Marten/MartenOperationAuditRetentionService.cs` (`BackgroundService`, `PeriodicTimer`, a per-iteration catch that lets only the stopping token end the loop). `IOperationAuditStore.RecordAsync` (`src/Encina.Security.Audit`) records audit entries. `MartenHealthCheck : EncinaHealthCheck` is the health precedent.
- `ErrorCategory.FailedPrecondition` exists. ADR-062 rule R2 on `main` still reads "Do not use `FailedPrecondition` before #3420"; the maintainer decided on #3420 (D4, comment of 2026-11) that a missing prerequisite is `FailedPrecondition` with final HTTP status 409, and this plan uses it for exactly one case (a load of an archived stream, Design Choice 2) until the ADR text catches up.

### What this plan delivers

- **A new package `Encina.Marten.Archival`** (recommended, Design Choice 5) with: `ArchivalOptions` and `CompactionOptions`; `IArchivalProvider` and the package-owned `ArchivedEvent` record (stream id, version, timestamp, type name, serialized data, tenant segment; no Marten types); `FileSystemArchivalProvider`; `IArchivalManager` (`ArchiveOlderThanAsync`, `ArchiveStreamAsync`, `RestoreStreamAsync`, `GetStatisticsAsync`); `ArchivalBackgroundService`; stream compaction; observability; and the cold backends for Azure Blob and S3 (Design Choice 4).
- **Archive then truncate** (Design Choice 1, recommended A): events are written to the cold tier and read back and verified before they leave the primary store; a failed write or verification is a `Left` and deletes nothing.
- **Compliance streams are never archived or compacted** unless the stream type is explicitly opted in (logged), and a multi-tenant application fails closed (Design Choices 8 and 9).
- **Not delivered here**: stream splitting (`StreamSplitting.*`; it changes stream identity, Design Choice 7 keeps it for the maintainer to schedule), a Google Cloud Storage tier (post-1.0, SPEC-000 section 6.1), an EventStoreDB path (ADR-027), caching of hot events (#697 owns it).
- Affected packages: new `Encina.Marten.Archival`; `Encina` core only for the EventId range (`EventIdRanges.cs`, `PublicAPI.Unshipped.txt`, `Encina.json`); `Encina.OpenTelemetry` for one `AddSource` and one `AddMeter` line; `Encina.Marten` is read, not changed. Provider category: event sourcing (Marten, ADR-027) with cloud storage as the cold-tier matrix (AWS and Azure; GCS post-1.0); the 10-database rule does not apply (`AGENTS.md` section 5).

---

## Design Choices

<details>
<summary><strong>1. What compaction may delete (Dilemma D1 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Archive then truncate: events are written to the cold tier and verified before they are removed from the primary store** | Reversible; rebuilds (#324) and audits can still read everything; fits the compliance rule that the event is the audit trail | Needs a configured cold provider; more I/O; slower compaction |
| **B) Snapshot then truncate with no copy (the issue's sketch)** | Simplest and cheapest; no cold provider | Irreversible; history is lost; rebuilds start from the snapshot |
| **C) Both, selectable per aggregate type, A as the default** | Covers both kinds of aggregate in one application | Two code paths and a larger configuration surface to test |

### Chosen Option: **A - Archive then truncate** (recommended, pending the maintainer)

### Rationale

- A wins when history has legal, audit or rebuild value (the stated use cases: audit, legal request, projection rebuild); B wins when old events of operational data have no value; C wins when one application has both kinds. A never loses data, so it is the safe first delivery and C can be added later without breaking A. Compaction refuses to run (a startup validation error and a `Left` at run time) without a registered cold provider.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. How archived events are read back (Dilemma D2 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Explicit restore only: `RestoreStreamAsync` moves the events back; a load of an archived stream fails with a clear error** | Predictable latency; `IAggregateRepository` is unchanged; no cold-tier dependency on the read path | A caller must restore before loading; the not-found path pays one archive-index lookup |
| **B) Transparent read-through: the repository falls back to the cold tier** | Callers see no difference | Unpredictable latency; cold-tier dependency, resilience and health obligations on every load; changes both repositories |

### Chosen Option: **A - Explicit restore** (recommended, pending the maintainer)

### Rationale

- A wins when archived data is rarely read (the point of archiving); B wins when archived streams are still read routinely. Under A the archived-stream guard (Phase 5) answers a load that finds no events as `marten.archival.stream_archived` (`FailedPrecondition`, HTTP 409: the prerequisite "restore first" is missing) instead of `marten.aggregate_not_found`, so a caller never receives a stale or partial aggregate. B would also require the health check and resilience rows of the matrix on the read path.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. What the "warm" tier is (Dilemma D3 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) PostgreSQL-level warm tier: Marten `UseArchivedStreamPartitioning` (archived streams in their own partition)** | Stays inside the database; restore is cheap; Marten ships the partitioning | Ties the feature to PostgreSQL storage features; still costs database storage; changes the Marten schema |
| **B) Two tiers only (hot and cold); `WarmRetention` is dropped** | Smallest surface; no storage mechanism to adopt | No middle ground between fast and blob |

### Chosen Option: **B - Hot and cold only** (recommended, pending the maintainer)

### Rationale

- B wins when the saving comes from blob storage; A wins when warm data must stay queryable in SQL. A can be added later as an option of the manager (the partitioning is a Marten `StoreOptions` switch, `IEventStoreOptions.UseArchivedStreamPartitioning`, verified in `Marten.xml`), so choosing B does not close A.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. Cold-tier backends: the issue's two packages or an adapter over `IBlobStore` (plan-own Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One `BlobStoreArchivalProvider` over `IBlobStore` of #1239; no `Encina.Archival.Azure` or `.AWS` package** | One storage primitive for the project; tenant partitioning, envelope encryption, audit, resilience and telemetry decorators of #1239 come for free; Azure Blob and S3 are tested once in #1239 and reached here through the adapter | Blocked on #1239 landing the contract and the providers (11 pull requests, none merged); the issue's two package names disappear |
| **B) The issue's packages `Encina.Archival.Azure` and `Encina.Archival.AWS`, each with its own provider** | No dependency on #1239; matches the issue text | Duplicates what #1239 builds (blob client, tenant keys, retries, emulator fixtures); two more packages, READMEs and manifests; `AWSSDK.S3` pinned twice |

### Chosen Option: **A - Adapter over `IBlobStore`** (recommended, pending the maintainer)

### Rationale

- A wins when #1239 lands before cold-tier archival is needed (it is priority P0 for the regulatory scope); B wins when archival must ship before the storage package. The first six pull requests (contracts, the file-system provider, manager, compaction) do not depend on this choice. Under B, PR A7 becomes two pull requests (one package each) and adds `AWSSDK.S3` to `Directory.Packages.props`.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. Package placement: inside `Encina.Marten` or a new package (plan-own Dilemma D5)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Inside `Encina.Marten` (`options.Archival` on `EncinaMartenOptions`, as the issue's sample)** | One registration, the issue's API shape | Every Marten user takes references to `Encina.DistributedLock`, `Encina.Security.Audit`, hosting and (with A7) `Encina.Storage`; a pay-for-what-you-use violation |
| **B) New package `Encina.Marten.Archival` with `AddEncinaMartenArchival(o => ...)`** | Only archival users take the dependencies; the abstractions and options live next to their only user | The sample's `options.Archival.*` becomes `AddEncinaMartenArchival` options; one more package to document |

### Chosen Option: **B - New package** (recommended, pending the maintainer)

### Rationale

- B wins on dependency weight (`AGENTS.md` section 1, pay-for-what-you-use); A wins when the maintainer prefers the issue's exact registration shape. The new package follows `Encina.Audit.Marten` (a Marten satellite that references the audit package). The PR split below assumes B; under A the skeleton PR (A1) disappears and `Encina.Marten.csproj` gains the references in A4.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Compaction mechanism (plan-own Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Marten-native `CompactStreamAsync<T>` with an Encina `IEventsArchiver` that hands the folded events to the cold writer first** | Marten owns the schema, the `Compacted<T>` snapshot event and the `compacted_version` watermark; the archiver hook is the documented point before permanent deletion | Needs a Marten aggregator for the aggregate type, which Encina's `Apply(object)` aggregates do not provide today; the hook runs inside the database unit of work, so the cold write must be finished and verified before it is queued |
| **B) Encina-owned: take a snapshot through `ISnapshotStore<T>` (#323), archive, then delete the earlier events with a SQL command on the Marten events table** | Works with Encina's aggregates and its snapshot-aware repository; no Marten aggregator needed | Raw SQL against Marten's internal schema (version-fragile); only valid for aggregates loaded through `SnapshotAwareAggregateRepository`, because the plain repository replays from version 1 |
| **C) Soft archive only: `ArchiveStream` plus optional partitioning; no physical delete** | Marten native and reversible | Reduces the hot partition and replay set, not total storage; a whole stream only, no per-event compaction |

### Chosen Option: **A, if the Phase 1 probe shows that an Encina aggregate can be folded by Marten's compaction; otherwise B** (recommended, pending the maintainer)

### Rationale

- A wins when Marten's compaction accepts the aggregate shape (no raw SQL, the watermark is Marten's); B wins when it does not, and then compaction is limited to aggregates with a snapshot store, enforced by a startup validation error so the plain repository can never replay a truncated stream; C wins when the maintainer wants no deletion at all. Phase 1 ends with a written probe result (a test that compacts a stream of a real Encina aggregate on PostgreSQL and loads it again); the maintainer answers this Dilemma with that evidence in hand.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. Stream splitting (plan-own Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Include as a last pull request (A9) behind its own opt-in (`StreamSplitting.Enabled`)** | Delivers the whole issue | It changes stream identity: `IAggregateRepository` loads by `Guid`, so a continuation stream needs a deterministic id and a link event, and the load path of both repositories changes; at least three more pull requests |
| **B) Keep it out of this plan's pull requests; the issue itself names it a separate sub-issue of the decomposition** | Compaction and archival already bound storage growth; no identity change before the maintainer sees them work | The issue's split-stream task stays open |

### Chosen Option: **B - Out of these pull requests** (recommended, pending the maintainer)

### Rationale

- B wins while compaction plus archival solve the growth problem; A wins when streams must stay small for loading speed even with snapshots. No new issue is opened: the issue body already declares stream splitting a separate deliverable inside the decomposition, and the maintainer's answer decides whether Phase 9 is added to this plan.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Tenant isolation and the cold-tier key</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Key `{tenantSegment}/{streamId:N}/{version:D12}`; the segment is the tenant id percent-encoded, the reserved literal `default` for a single-tenant application; a tenant literally named `default` and an empty tenant are rejected; the manual API compares the caller's tenant with the stream's `TenantId` header and answers `NotFound` for a foreign stream** | Injective (no two tenant and stream pairs map to one key); fails closed; reuses the header `EventMetadataEnrichmentService` already writes | A stream with no tenant header in a multi-tenant application cannot be archived |
| **B) No tenant segment: a flat `{streamId}` key** | Simplest | Two tenants that pick the same `Guid` collide in the cold tier; no isolation |

### Chosen Option: **A - Tenant-qualified injective key, fail closed**

### Rationale

- A applies the fail-closed gate rule (a missing tenant under the gate is a `Left`, never invented) with the same condition as the temporal reads of #314: `RequireTenantContext ?? marker-registered` (`bool?`, `null` follows `MultiTenancyMarker`; an explicit `true` runs the gate without the marker; `false` is logged once at startup). The background service has no request context, so it takes each stream's tenant from its own header and skips (counts, logs by code) a stream without one in a multi-tenant application.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (compliance and security gates fail closed); SPEC-002 DEC-006; the `RequireTenantContext ?? marker` pattern of `DefaultConsentService.cs` and the #314 plan (Design Choice 3)

</details>

<details>
<summary><strong>9. Protected streams</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Streams of the event-sourced compliance modules and the audit store are never selected; a stream type is opted in explicitly through `ArchivalOptions.AllowStreamType<T>()`, logged at startup** | Fails closed; the event is the audit trail | An operator must opt each type in |
| **B) Everything is archivable unless an operator excludes it** | Less configuration | A mistake destroys evidence |

### Chosen Option: **A - Protected by default**

### Rationale

- A fails closed: an operator opts a stream type in knowingly and the opt-in is logged (id 12610), while B turns one configuration mistake into destroyed audit evidence. The event-sourced compliance modules store their audit trail as events (ADR-019), so deleting them would delete the evidence.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (compliance gates fail closed, the only opt-out is explicit and logged); ADR-019; the issue's acceptance criterion "compliance and audit streams are never archived or compacted unless explicitly opted in"

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | Opt-in: archival, compaction and splitting are each off by default; nothing is registered unless `AddEncinaMartenArchival` is called | Settled | `AGENTS.md` section 1 (pay-for-what-you-use) and section 3 (opt-in) |
| C2 | Time comes from `TimeProvider` (cutoffs, intervals, durations); the options take an optional `TimeProvider` through DI, defaulting to `TimeProvider.System`; no `DateTime.UtcNow` | Settled | `AGENTS.md` section 3 (time) |
| C3 | The cold-storage credentials are secrets: the options class marks the connection string `[JsonIgnore]` and overrides `ToString()`; under Design Choice 4 A the secret lives in #1239's options and `ArchivalOptions` holds none | Settled | `AGENTS.md` section 3 (#851) |
| C4 | Error codes (class `ArchivalErrorCodes`, prefix `marten.archival.` and `marten.compaction.`): `invalid_request` (`Validation`: future cutoff, `default(Guid)`, batch size out of range), `tenant_required` (`InvalidRequest`: gate on, no tenant), `stream_protected` (`Forbidden`: stream type not opted in, R6), `stream_archived` (`FailedPrecondition`: load of an archived stream, Design Choice 2), `not_found` (`NotFound`: restore of a stream with no archived events, the id is supplied by the caller), `provider_not_configured` and `snapshot_required` (`Internal`: configuration, R1), `archive_failed`, `restore_failed`, `verification_failed`, `compaction_failed` (`Internal`: store or provider failure, R4), `lock_failed` (`Unavailable`: the lock provider reported a fault) | Settled | ADR-062 R1, R3, R4, R6 and the #3420 D4 decision for `FailedPrecondition` |
| C5 | Background loop: a `BackgroundService` with a `PeriodicTimer`, a per-iteration catch (a `Left` or an exception fails that iteration visibly, is logged by error code or `ForLogging()`, and the batch is retried next tick); only the stopping token ends the loop | Settled | `AGENTS.md` section 3 (background loops, #2774); precedent `MartenOperationAuditRetentionService` |
| C6 | One archival or compaction run at a time per resource name `marten-archival:{tenantSegment}`: `Right(None)` (contention) skips the run, a `Left` fails it, a missing provider denies; never runs unlocked. Written against the ADR-052 shape of #2667 | Settled | ADR-052; `AGENTS.md` section 3 |
| C7 | Ordering, not atomicity: write to the cold tier, read back and compare, then delete. A crash between the steps leaves the copy in cold and the events in hot, and the retry is safe because the cold key is `(tenant, stream, version)`. Nothing here is "atomic" or "in the same transaction" with the database; the delete is its own `SaveChangesAsync` of the archival session | Trivial | `AGENTS.md` section 3 (railway and error rules); the orchestrator never calls `SaveChangesAsync` (the archival session owns its own) |
| C8 | Telemetry: `ActivitySource` and `Meter` named `Encina.Marten`; spans `encina.marten.archival.run` and `encina.marten.compaction.run`; counters `encina.marten.archival.events_archived`, `encina.marten.archival.events_restored`, `encina.marten.compaction.events_removed` (no `_total`); histogram `encina.marten.archival.duration` in seconds; the tenant tag only when multi-tenancy is on and through the #2676 helper once it has merged; never a stream id | Settled | ADR-054 (decision 4 and D4) |
| C9 | Log: error code and exception type through `ForLogging()` only; `EncinaError.Message` and event payloads never reach a log, a tag or the cold-tier object name | Settled | `AGENTS.md` section 3 |
| C10 | Audit: every archive, restore and compaction is recorded through `IOperationAuditStore`; because compaction is destructive, a failed audit write stops the operation (a `Left`, nothing deleted) | Settled | `AGENTS.md` section 6 row 12; ADR-036 |
| C11 | Crypto-shredding: archived events are copied as stored (encrypted fields stay encrypted); the cold tier never decrypts, and a shredded key makes the archived copies unreadable too | Settled | #322 plan; `src/Encina.Marten.GDPR` serializer is applied by Marten on every read |
| C12 | Naming: `ArchivedEvent`, `ArchivalResult`, `RestoreResult`, `ArchivalStatistics`; timestamps with the `AtUtc` suffix (`ArchivedAtUtc`, `OldestEventAtUtc`) | Trivial | `AGENTS.md` section 4 |
| C13 | Rejected: external CDC to a data lake as the mechanism; time-based partitioning without compaction as the default | Trivial | Neither restores events into the store (`Encina.Cdc` stays an analytics option) |

---

## Implementation Phases

### Delivery order and size

Eight pull requests; each builds and passes alone with its own tests. Counts include every edited file (csproj, solution, PublicAPI, manifest, test project references, DI test, registry, allocation test, fragment). Every count is a grep on `origin/main` `e6d03e23d`.

| PR | Phase | Content | Files | Lines (est.) |
|----|-------|---------|-------|--------------|
| A1 | 1 | Package skeleton and the Marten compaction probe | 10 | ~150 |
| A2 | 2 | Contracts, options, error codes, tenant-qualified key | 13 | ~900 |
| A3 | 3 | `FileSystemArchivalProvider`, registration, contract test | 10 | ~1,100 |
| A4 | 4 | `IArchivalManager`, `ArchivalBackgroundService`, lock, audit | 13 | ~1,400 |
| A5 | 5 | Compaction (Design Choice 6) and the archived-stream guard | 12 | ~1,300 |
| A6 | 6 | Observability: diagnostics, log, EventId range, OpenTelemetry | 13 | ~900 |
| A7 | 7 | Cold backends (Design Choice 4) and the health check | 12 | ~1,000 |
| A8 | 8 | Guide, README, ADR, INVENTORY, ROADMAP, changelog | 6 | ~500 |

If A4 measures above 1,500 lines the audit recording moves to a follow-up pull request before the lock is added; A7 is blocked until the `IBlobStore` contract and the Azure Blob and S3 providers of #1239 are merged (A1 to A6 are not).

### Phase 1: Package Skeleton and Compaction Probe (pull request A1)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.Marten.Archival/Encina.Marten.Archival.csproj` (references `Encina.Marten`, `Encina.Messaging`; `InternalsVisibleTo` for UnitTests, GuardTests, IntegrationTests, ContractTests and PropertyTests like `Encina.Marten.csproj`), `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` (empty, through `mechanical-fixer`).
2. **Modify** `Encina.slnx` (add the project), the five test projects' `.csproj` (`Encina.UnitTests`, `Encina.GuardTests`, `Encina.IntegrationTests`, `Encina.ContractTests`, `Encina.PropertyTests`: one `ProjectReference` each), new manifest `.github/coverage-manifest/Encina.Marten.Archival.json` (through `mechanical-fixer`, `totalFiles` 0 until A2).
3. The probe is a throwaway run on a scratch branch, not committed code: compact one stream of a real Encina aggregate with `CompactStreamAsync<T>` on `MartenFixture`, then load it through both repositories. A1 carries its result in the PR body, attached to Design Choice 6 for the maintainer; the executable test of the chosen mechanism lands in A5.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #327, plan docs/plans/event-archival-compaction-implementation-plan-327.md, phase 1.

TASK:
1. Create the empty package Encina.Marten.Archival (csproj, PublicAPI files, solution entry, five test-project references, manifest skeleton).
2. On a scratch branch, probe Marten 9.38.0: does CompactStreamAsync<T> fold an Encina aggregate (IAggregate.LoadFromHistory, Apply(object))? Record the result in the PR body.

KEY RULES:
- Edit with Edit/Write only; PublicAPI lines and manifests through mechanical-fixer.
- No production code in this PR; the build has zero warnings.

REFERENCE FILES:
- src/Encina.Audit.Marten/Encina.Audit.Marten.csproj, src/Encina.Marten/Encina.Marten.csproj
- tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs
```

</details>

### Phase 2: Contracts, Options, Error Codes and Keys (pull request A2)

<details>
<summary>Tasks</summary>

1. **Create** in `src/Encina.Marten.Archival/`: `IArchivalProvider.cs` (`ArchiveEventsAsync(IReadOnlyList<ArchivedEvent>, ct)`, `RestoreEventsAsync(string tenantSegment, Guid streamId, ct)` returning `IAsyncEnumerable<Either<EncinaError, ArchivedEvent>>`, `HasArchivedEventsAsync(tenantSegment, streamId, ct)`, `CheckHealthAsync(ct)`, all `Either<EncinaError, T>` as the issue's sketch plus the tenant segment), `ArchivalModels.cs` (`ArchivedEvent`, `ArchivalResult`, `RestoreResult`, `ArchivalStatistics` as sealed records with `AtUtc` timestamps), `ArchivalOptions.cs` (`Enabled`, `HotRetention`, `ArchivalInterval`, `ArchivalBatchSize` (1 to 10,000), `RequireTenantContext` (`bool?`), `AllowStreamType<T>()`, validation that returns a `Left` list at startup), `CompactionOptions.cs` (`Enabled`, `ThresholdEvents`, `KeepEventsAfterSnapshot`, the strategy per Design Choice 1), `ArchivalErrorCodes.cs` (register row C4), `ArchivalKeyBuilder.cs` (internal static: `Build(tenantSegment, streamId, version)` and `Parse`, with the encoding and the reserved `default` segment of Design Choice 8).
2. **Modify** `.github/coverage-manifest/Encina.Marten.Archival.json` (rows of the coverage table, through `mechanical-fixer`), `PublicAPI.Unshipped.txt` (through `mechanical-fixer`).
3. Tests: new `tests/Encina.UnitTests/Marten/Archival/ArchivalOptionsTests.cs` and `CompactionOptionsTests.cs` (defaults off, every range, `null` tenant requirement follows the marker, secret-free `ToString()`), `ArchivalKeyBuilderTests.cs` (round trip, `/` and `%` in a tenant id, empty and `default` tenant rejected), new `tests/Encina.GuardTests/Marten/Archival/ArchivedEventGuardTests.cs` (null stream type, data and tenant segment; valid construction), new `tests/Encina.PropertyTests/Marten/Archival/ArchivalKeyInjectivityPropertyTests.cs` (FsCheck: distinct (tenant, stream, version) triples never build the same key and `Parse(Build(x)) == x`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT:
Issue #327 plan docs/plans/event-archival-compaction-implementation-plan-327.md, phase 2. A1 merged.

TASK:
1. IArchivalProvider, ArchivalModels, ArchivalOptions, CompactionOptions, ArchivalErrorCodes, ArchivalKeyBuilder in src/Encina.Marten.Archival/.
2. Unit, guard and property tests; PublicAPI and manifest rows through mechanical-fixer.

KEY RULES:
- Every provider method returns Either<EncinaError, T>; no Marten type in the abstraction; timestamps are DateTimeOffset with the AtUtc suffix.
- Error codes carry the ErrorCategory of plan row C4 (ADR-062); stream_archived is the only FailedPrecondition.
- The tenant segment key is injective; a tenant literally named "default" and an empty tenant are rejected; never invent a tenant.
- No secret in the options; ToString() never prints one; XML docs with an example on every public member.

REFERENCE FILES:
- src/Encina.Marten/MartenErrorCodes.cs, src/Encina.Marten/IEventMetadataQuery.cs, src/Encina.Marten/Snapshots/SnapshotOptions.cs
- src/Encina.Compliance.Consent/ConsentOptions.cs (RequireTenantContext precedent)
```

</details>

### Phase 3: File-System Provider and Registration (pull request A3)

<details>
<summary>Tasks</summary>

1. **Create** `FileSystemArchivalProvider.cs` (`public sealed class : IArchivalProvider`; constructor `(IOptions<FileSystemArchivalOptions> options, TimeProvider? timeProvider = null)`; one file per `(tenant segment, stream)` written to a temporary name and renamed, so a half write is never seen; restore streams the events in version order; `HasArchivedEventsAsync` checks the directory), `FileSystemArchivalOptions.cs` (`RootPath`), and `ServiceCollectionExtensions.cs` (`AddEncinaMartenArchival(Action<ArchivalOptions>)` registering options validation, `TimeProvider`, and `AddFileSystemArchival(Action<FileSystemArchivalOptions>)` with `TryAdd*`; a provider registered by the application wins).
2. Tests: new `tests/Encina.UnitTests/Marten/Archival/FileSystemArchivalProviderTests.cs` (temp directory, restore in order, corrupt file is `restore_failed`, tenant isolation), new `tests/Encina.GuardTests/Marten/Archival/FileSystemArchivalProviderGuardTests.cs`, new `tests/Encina.ContractTests/Marten/Archival/IArchivalProviderContractTests.cs` (an abstract base asserting the contract on a real provider; the file-system provider now, the blob provider in A7), new `tests/Encina.PropertyTests/Marten/Archival/ArchivalRoundTripPropertyTests.cs` (archive then restore returns the same events, FsCheck), new `tests/Encina.UnitTests/Marten/Archival/ArchivalServiceCollectionExtensionsTests.cs` (builds the provider with `ValidateOnBuild` and `ValidateScopes`, application-registered provider wins).
3. **Modify** `PublicAPI.Unshipped.txt` and the manifest (through `mechanical-fixer`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT:
Issue #327 plan docs/plans/event-archival-compaction-implementation-plan-327.md, phase 3. A1 and A2 merged.

TASK:
1. FileSystemArchivalProvider, its options and AddEncinaMartenArchival / AddFileSystemArchival.
2. Unit, guard, contract, property and DI tests.

KEY RULES:
- Database-free and cloud-free; write to a temporary file and rename; never read or write outside RootPath (reject path traversal).
- TryAdd* registration so the application's own provider wins in any registration order; the DI test builds with ValidateOnBuild and ValidateScopes.
- Tests instantiate the real provider; no reflection-only tests.

REFERENCE FILES:
- src/Encina.Marten/ServiceCollectionExtensions.cs, tests/Encina.ContractTests/Marten/Core/IAggregateRepositoryContractTests.cs
```

</details>

### Phase 4: Manager, Background Service, Lock and Audit (pull request A4)

<details>
<summary>Tasks</summary>

1. **Create** `IArchivalManager.cs` (the four methods of the issue, each `Task<Either<EncinaError, T>>`), `MartenArchivalManager.cs` (constructor `(IDocumentStore store, IArchivalProvider provider, IDistributedLockProvider locks, IOperationAuditStore audit, IRequestContext requestContext, IOptions<ArchivalOptions> options, ILogger<MartenArchivalManager> logger, TimeProvider? timeProvider = null)`; `ArchiveStreamAsync` reads the stream, writes the batch to the provider, reads it back and compares, deletes the events with `IEventStorage.ArchiveStream` or per Design Choice 6, records the audit entry first for destructive steps; the tenant gate of Design Choice 8), `ArchivalBackgroundService.cs` (`BackgroundService`, `PeriodicTimer(ArchivalInterval, timeProvider)`, scope per iteration through `IServiceScopeFactory`, per-iteration catch, lock outcome per row C6), `ArchivalCandidateQuery.cs` (internal: streams whose newest event is older than `HotRetention` and whose type is not protected).
2. **Modify** `ServiceCollectionExtensions.cs` (registers the manager scoped and the service as a hosted service, only when `Enabled`), `Encina.Marten.Archival.csproj` (`ProjectReference` to `Encina.DistributedLock` and `Encina.Security.Audit`, `PackageReference` `Microsoft.Extensions.Hosting.Abstractions`).
3. Tests: new `MartenArchivalManagerTests.cs` and `ArchivalBackgroundServiceTests.cs` (fake `TimeProvider`; a `Left` from the lock, the provider or the audit store fails the run and deletes nothing; contention skips; the test never swallows an exception thrown by the code), new `tests/Encina.GuardTests/Marten/Archival/MartenArchivalManagerGuardTests.cs`, new `tests/Encina.IntegrationTests/Marten/Archival/MartenArchivalIntegrationTests.cs` (Marten on PostgreSQL in the shared `[Collection(MartenCollection.Name)]`, file-system provider: archive, restore equals the original, protected stream refused, two tenants and a colliding `Guid`), edit the DI test of A3.
4. **Modify** `PublicAPI.Unshipped.txt` and the manifest (through `mechanical-fixer`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
Issue #327 plan docs/plans/event-archival-compaction-implementation-plan-327.md, phase 4. A1-A3 merged; #2667 (lock Either contract) merged or the PR targets the shape on main.

TASK:
1. IArchivalManager, MartenArchivalManager, ArchivalBackgroundService, ArchivalCandidateQuery and their registration.
2. Unit, guard and integration tests.

KEY RULES:
- Order is write, read back and compare, audit, delete; never claim atomicity with the database; a Left from the provider, lock or audit store fails the operation and deletes nothing.
- The service never lets an exception escape an iteration; only the stopping token ends the loop; scoped services come from IServiceScopeFactory, never injected into the singleton service.
- Missing tenant in a multi-tenant application is a Left (manual API) or a counted skip (background); never invent the tenant default.
- Time only from TimeProvider.

REFERENCE FILES:
- src/Encina.Audit.Marten/MartenOperationAuditRetentionService.cs, src/Encina.DistributedLock/IDistributedLockProvider.cs
- docs/architecture/adr/052-distributed-lock-failure-contract.md
```

</details>

### Phase 5: Compaction and the Archived-Stream Guard (pull request A5)

<details>
<summary>Tasks</summary>

1. **Create** `StreamCompactor.cs` (internal; the mechanism of Design Choice 6; archive-then-truncate per Design Choice 1; runs under the lock of row C6; refuses a stream type that is protected or, under mechanism B, has no `ISnapshotStore<T>`), `CompactionStartupValidator.cs` (`IValidateOptions<CompactionOptions>` plus a hosted check that every compacted aggregate type has what its mechanism needs: a cold provider, and a snapshot store under B), `ArchivedStreamGuard.cs` (decorator of `IAggregateRepository<T>` registered only when archival is enabled: when the inner load returns `marten.aggregate_not_found`, it asks `HasArchivedEventsAsync` and answers `marten.archival.stream_archived`; any other result passes through unchanged).
2. **Modify** `ServiceCollectionExtensions.cs` (compaction registration and the decorator), the manifest and `PublicAPI.Unshipped.txt` (through `mechanical-fixer`).
3. Tests: new `StreamCompactorTests.cs`, `ArchivedStreamGuardTests.cs` (unit, substituted repository: pass-through of success, of non-not-found errors, conversion of not-found only when an archive exists, a `Left` from the provider is returned, not hidden), new `tests/Encina.GuardTests/Marten/Archival/StreamCompactorGuardTests.cs`, new `tests/Encina.IntegrationTests/Marten/Archival/CompactionIntegrationTests.cs` (aggregate state equals before and after, restore returns the original events, a failing cold write deletes nothing, protected stream refused), new `tests/Encina.PropertyTests/Marten/Archival/CompactionStatePropertyTests.cs` (for random event sequences the folded state before compaction equals the state after), edit the DI test.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
Issue #327 plan docs/plans/event-archival-compaction-implementation-plan-327.md, phase 5. A1-A4 merged and the maintainer's answer to Design Choice 6 recorded.

TASK:
1. StreamCompactor (mechanism per Design Choice 6), CompactionStartupValidator, ArchivedStreamGuard decorator.
2. Unit, guard, integration and property tests proving state before equals state after.

KEY RULES:
- Compaction never runs without a cold provider (Design Choice 1 A) and never on a protected stream type.
- A load of an archived stream is marten.archival.stream_archived (FailedPrecondition); never return a partial aggregate; the decorator only reads on the not-found path.
- Never describe the cold write plus the delete as atomic; never log event payloads or EncinaError.Message.

REFERENCE FILES:
- src/Encina.Marten/Snapshots/SnapshotAwareAggregateRepository.cs, src/Encina.Marten/MartenAggregateRepository.cs
- Marten.xml entries StreamCompactingExecution and RecordCompactionWatermarkOperation
```

</details>

### Phase 6: Observability and EventIds (pull request A6)

<details>
<summary>Tasks</summary>

1. **Create** `Diagnostics/ArchivalDiagnostics.cs` (internal static: `ActivitySource` and `Meter` named `Encina.Marten`, instruments of row C8) and `ArchivalLog.cs` (`[LoggerMessage]`, `internal static partial class`, ids 12600-12611 as in the allocation table).
2. **Modify** `src/Encina/Diagnostics/EventIdRanges.cs` (field `MartenArchival = (12600, 12649)`), `src/Encina/PublicAPI.Unshipped.txt` (one line, through `mechanical-fixer`), `docs/engineering/eventid-block-registry.md` (a `Block | Area | Owner | Status` row and a `Name | Block | Area | Zone` row), `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`Encina.Marten.Archival` maps to `MartenArchival`), `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs` (`AddSource` and `AddMeter` lines, only if the #314 pull request has not already added `Encina.Marten`), the manager, the service and the compactor (spans, counters, logs), `.github/coverage-manifest/Encina.json` and `Encina.Marten.Archival.json`.
3. Tests: new `tests/Encina.UnitTests/Marten/Archival/ArchivalDiagnosticsTests.cs` (a listener sees the span and instruments; no tag carries a stream id or tenant id unless multi-tenancy is on); run `EventIdRegistryAgreementTests` and `EncinaEventIdAllocationTests`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT:
Issue #327 plan docs/plans/event-archival-compaction-implementation-plan-327.md, phase 6. A1-A5 merged.

TASK:
1. ArchivalDiagnostics and ArchivalLog; register EventIdRanges.MartenArchival (12600, 12649) BEFORE using an id; registry rows; allocation map.
2. Wire spans, counters, histogram and logs into the manager, service and compactor.

KEY RULES:
- ADR-021 and ADR-054: ids packed 12600-12611 without gaps; instrument names lowercase dotted, no _total, durations in seconds.
- Re-read docs/engineering/eventid-block-registry.md first: if 12600-12649 was taken meanwhile, take the next free 50 slot and say so in the PR.
- Never log or tag a stream id, payload or EncinaError.Message; exceptions go through ForLogging().

REFERENCE FILES:
- src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md
- src/Encina.Marten/Snapshots/SnapshotLog.cs, tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs
```

</details>

### Phase 7: Cold Backends and Health Check (pull request A7)

<details>
<summary>Tasks</summary>

1. **Create** `BlobStoreArchivalProvider.cs` (`public sealed class : IArchivalProvider` over `IBlobStore` of #1239: object name from `ArchivalKeyBuilder`, the tenant partition and encryption decorators of #1239 apply, `CheckHealthAsync` delegates to the store) and `ArchivalHealthCheck.cs` (`EncinaHealthCheck` with `DefaultName` and static `Tags`, scoped resolution through `IServiceProvider.CreateScope()`, calls `CheckHealthAsync`).
2. **Modify** `ServiceCollectionExtensions.cs` (`AddBlobStoreArchival()` and the health check registration), `Encina.Marten.Archival.csproj` (`ProjectReference` to `Encina.Storage`), the manifest and `PublicAPI.Unshipped.txt` (through `mechanical-fixer`).
3. Tests: new `BlobStoreArchivalProviderTests.cs` (unit, with `FakeBlobStore` of `Encina.Testing.Fakes`), new `tests/Encina.IntegrationTests/Marten/Archival/BlobStoreArchivalProviderIntegrationTests.cs` (`[Collection("Cloud-Azurite")]` and `[Collection("Cloud-LocalStack")]` through the Azure Blob and S3 providers of #1239 on `AzuriteFixture` and `LocalStackFixture`), new `ArchivalHealthCheckTests.cs`, new guard tests; edit the contract test (adds the blob provider) and the DI test.
4. Under Design Choice 4 B this phase becomes two pull requests: `Encina.Archival.Azure` (`Azure.Storage.Blobs` 12.30.1, already pinned) and `Encina.Archival.AWS` (adds `AWSSDK.S3` to `Directory.Packages.props`), each with its own csproj, PublicAPI files, manifest, README, provider, options, registration and emulator tests.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT:
Issue #327 plan docs/plans/event-archival-compaction-implementation-plan-327.md, phase 7. A1-A6 merged; the IBlobStore contract and the Azure Blob and S3 providers of #1239 merged.

TASK:
1. BlobStoreArchivalProvider and ArchivalHealthCheck with registration.
2. Contract test on the blob provider; emulator integration tests on Azurite and LocalStack.

KEY RULES:
- The cold tier is reached only through IBlobStore; credentials live in the #1239 options, never in ArchivalOptions.
- Health check: DefaultName const, static Tags, scoped resolution; a Left from the store is Unhealthy, never Healthy.
- Integration tests use the shared Cloud-Azurite and Cloud-LocalStack collections; never a per-class container.

REFERENCE FILES:
- docs/plans/storage-implementation-plan-1239.md, src/Encina.Marten/Health/MartenHealthCheck.cs
- tests/Encina.TestInfrastructure/Fixtures/AzuriteFixture.cs, tests/Encina.TestInfrastructure/Fixtures/LocalStackFixture.cs
```

</details>

### Phase 8: Documentation and Finalization (pull request A8)

<details>
<summary>Tasks</summary>

1. Through `docs-writer`: `docs/features/event-archival-compaction.md` (when to archive, when to compact, the restore procedure, the cold-tier key, protected streams, what is not atomic), `src/Encina.Marten.Archival/README.md`, `docs/INVENTORY.md`, `ROADMAP.md` line for #327, and the ADR for Design Choices 1, 2 and 6 in `docs/architecture/adr/` (the number is assigned when the ADR pull request opens).
2. `changelog.d/327-event-archival-stream-compaction.added.md` through `mechanical-fixer`.
3. Build with zero warnings; every coverage flag reaches the targets below; the PR reports the measured per-file coverage.

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT:
Issue #327 plan docs/plans/event-archival-compaction-implementation-plan-327.md, phase 8. All code merged.

TASK:
1. Ask docs-writer for the guide, README, INVENTORY, ROADMAP lines and the ADR; the fragment through mechanical-fixer.
2. Report measured per-file coverage against the plan.

KEY RULES:
- Documentation never types coverage figures by hand (covref markers); public text never names a private client application.
- The guide states that archival is Marten-only (ADR-027), that cold writes and deletes are ordered, not atomic, and that GCS is post-1.0.

REFERENCE FILES:
- .claude/skills/encina-docs/SKILL.md, docs/features/
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| Marten 9.38.0 documentation (`Marten.xml`) | `ArchiveStream`, `UseArchivedStreamPartitioning`, `CompactStreamAsync<T>`, `IEventsArchiver<TOperations>`, `compacted_version` | Mechanism of Design Choices 3 and 6 |
| Kafka log compaction; EventStoreDB `$maxAge`, `$maxCount`, truncate-before (named in the issue) | Compaction references | Comparable products for the feature set |
| `AGENTS.md` section 3 | ROP, fail-closed gates, background loops, `TimeProvider`, secrets in options, errors never swallowed | Rows C2 to C6 |
| ADR-027, ADR-052, ADR-054, ADR-062 | Marten only; lock failure contract; telemetry names and tenant tag; error categories | Scope, rows C4, C6, C8 |
| SPEC-000 DEC-009 and section 6.1; SPEC-002 DEC-006 | Cloud with a free emulator in 1.0; GCS post-1.0; gates fail closed | Cold-tier matrix, Design Choices 8 and 9 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `MartenAggregateRepository<T>`, `SnapshotAwareAggregateRepository<T>` | `src/Encina.Marten/` | Load and fold; decorated by the archived-stream guard |
| `ISnapshotStore<T>`, `SnapshotOptions` | `src/Encina.Marten/Snapshots/` | Snapshot before truncation under mechanism B |
| `EventQueryResult`, `EventWithMetadata` | `src/Encina.Marten/IEventMetadataQuery.cs` | Source of `ArchivedEvent` |
| `EventMetadataEnrichmentService` (`TenantId` header) | `src/Encina.Marten/EventMetadataEnrichmentService.cs` | Tenant of a stream |
| `MartenOperationAuditRetentionService` | `src/Encina.Audit.Marten/` | Hosted loop precedent |
| `IDistributedLockProvider` | `src/Encina.DistributedLock/` | One run at a time (ADR-052) |
| `IOperationAuditStore` | `src/Encina.Security.Audit/` | Audit of archive, restore, compaction |
| `MartenHealthCheck : EncinaHealthCheck` | `src/Encina.Marten/Health/` | Health check shape |
| `IBlobStore` and its providers (planned) | #1239 plan | Cold backends (Design Choice 4 A) |
| `MartenFixture`, `AzuriteFixture`, `LocalStackFixture` | `tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/`, `tests/Encina.TestInfrastructure/Fixtures/` | Real Marten, Azurite, LocalStack |
| `EncinaEventIdAllocationTests`, `EventIdRegistryAgreementTests` | `tests/Encina.UnitTests/Testing/Architecture/` | Allocation map and registry |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Marten.Archival` (new field `MartenArchival`) | `12600-12649`, ids 12600-12611 used | Area Core and messaging (where the Marten ranges are mapped). First free 50-id slot after the plan claims on main through 12599 (`MartenTemporal` 12450-12499 of #314, #315 12500-12549, #330 12550-12599); the registry has no reservation above 12199 on `e6d03e23d`. Ids: 12600 run started, 12601 run completed, 12602 batch archived, 12603 verification failed, 12604 run skipped (lock contention), 12605 lock failed, 12606 stream restored, 12607 compaction completed, 12608 compaction skipped (protected stream), 12609 compaction failed, 12610 protected stream type opted in (Warning, at startup), 12611 archival iteration failed (error code and `ForLogging()`). Sibling plans of this family: #331 takes 12650-12699 and #393 takes 12700-12749, while #328 and #332 allocate ids inside #314's `MartenTemporal` range and need no slot; A6 re-reads the registry before registering |

### Estimated File Count

| PR | New src | Changed src | New tests | Edited tests | Manifest | Other | Files | Lines (est.) |
|----|---------|-------------|-----------|--------------|----------|-------|-------|--------------|
| A1 | 1 (csproj) | 0 | 0 | 5 (test csproj) | 1 | 3 (slnx, two PublicAPI) | 10 | ~150 |
| A2 | 6 | 0 | 5 | 0 | 1 | 1 (PublicAPI.Unshipped) | 13 | ~900 |
| A3 | 3 | 0 | 5 | 0 | 1 | 1 | 10 | ~1,100 |
| A4 | 4 | 2 (`ServiceCollectionExtensions.cs`, csproj) | 4 | 1 (DI test) | 1 | 1 | 13 | ~1,400 |
| A5 | 3 | 1 | 5 | 1 | 1 | 1 | 12 | ~1,300 |
| A6 | 2 | 6 (`EventIdRanges.cs`, `PublicAPI.Unshipped.txt` of `Encina`, OpenTelemetry registration, manager, service, compactor) | 1 | 1 (`EncinaEventIdAllocationTests.cs`) | 2 (`Encina.json`, `Encina.Marten.Archival.json`) | 1 (registry) | 13 | ~900 |
| A7 | 2 | 2 | 4 | 2 (contract, DI) | 1 | 1 | 12 | ~1,000 |
| A8 | 0 | 0 | 0 | 0 | 0 | 6 (guide, README, INVENTORY, ROADMAP, ADR, fragment) | 6 | ~500 |
| **Total** | **21** | **11** | **24** | **10** | **8** | **15** | **89** | **~7,250** |

Column check: 21 + 11 + 24 + 10 + 8 + 15 = 89 = 10 + 13 + 10 + 13 + 12 + 13 + 12 + 6. Interface changes: none to existing interfaces (`IAggregateRepository` is decorated, not changed), so there are no implementers or test doubles to update; `IArchivalProvider` has two implementers in this plan (file system, blob store) and no fake of its own; `new FileSystemArchivalProvider(` and `new MartenArchivalManager(` sites exist only in the plan's own tests. `Encina.Marten` is not edited, so no existing constructor changes. The orchestrator recounts with a grep on the branch when it writes each brief.

Per-file coverage targets (percent of coverable lines; the baseline of existing files is read from `.github/coverage-manifest/*.json` on `origin/main` `e6d03e23d` and a target is never lowered; the new rows are added in the pull request that creates the file and the PR reports the measured per-file coverage against these; guard tests reach constructor and argument checks only, so guard targets are 15 to 30, chosen for that reason and not measured):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Archival/IArchivalProvider.cs`, `IArchivalManager.cs` | 0 | 0 | 0 | 0 | 0 | Interfaces with no executable code; behavior is covered through the implementations |
| `Archival/ArchivalModels.cs` | 80 | 90 | 0 | 0 | 0 | Records: constructor null checks by guard tests, property access by unit |
| `Archival/ArchivalOptions.cs`, `CompactionOptions.cs` | 95 | 0 | 0 | 0 | 0 | Table-driven range and default checks; no reference-type parameter validated |
| `Archival/ArchivalErrorCodes.cs` | 0 | 0 | 0 | 0 | 0 | Constants only; exercised through every failure test |
| `Archival/ArchivalKeyBuilder.cs` | 95 | 0 | 0 | 90 | 0 | Pure encoding branches (unit) plus the injectivity and round-trip invariants (property) |
| `Archival/FileSystemArchivalProvider.cs` | 90 | 20 | 70 | 60 | 0 | Real temporary directory in unit tests; guard covers constructor and argument checks; contract runs the shared assertions; property runs the round trip |
| `Archival/MartenArchivalManager.cs` | 85 | 20 | 0 | 0 | 75 | Failure ordering and gate branches by unit with a substituted store; integration drives archive and restore on real Marten |
| `Archival/ArchivalBackgroundService.cs` | 90 | 10 | 0 | 0 | 40 | Loop, lock outcomes and the per-iteration catch with a fake clock; integration reaches one real tick |
| `Archival/ArchivalCandidateQuery.cs` | 50 | 0 | 0 | 0 | 80 | The Marten LINQ runs only against a real store (integration); unit covers the protected-type filter |
| `Archival/StreamCompactor.cs` | 85 | 20 | 0 | 70 | 75 | Branches by unit; the state-equality invariant by property; the real delete by integration |
| `Archival/ArchivedStreamGuard.cs` | 95 | 25 | 0 | 0 | 60 | Small decorator, every branch by unit; one integration case on a real archived stream |
| `Archival/CompactionStartupValidator.cs` | 90 | 0 | 0 | 0 | 0 | Validation branches by unit |
| `Archival/BlobStoreArchivalProvider.cs` | 85 | 20 | 70 | 0 | 80 | Unit with `FakeBlobStore`; contract and emulator integration on the real providers |
| `Archival/ArchivalHealthCheck.cs` | 90 | 25 | 0 | 0 | 0 | Healthy, unhealthy and `Left` branches with a substituted provider |
| `Archival/Diagnostics/ArchivalDiagnostics.cs` | 80 | 0 | 0 | 0 | 0 | Instruments reached by the listener test; internal static, no validated parameter |
| `Archival/ArchivalLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated `[LoggerMessage]` partial class; the bodies are exercised through the integration tests' logger |
| `Archival/ServiceCollectionExtensions.cs` | 95 | 65 | 0 | 0 | 0 | Registration branches by the DI test; the null-argument checks of every extension by guard tests (the Marten package's own target is unit 95, guard 65) |
| `Encina/Diagnostics/EventIdRanges.cs` (existing, `Encina.json`) | 95 | 0 | 0 | 0 | 0 | Unchanged from the manifest (unit 95); constants measured by the allocation and registry agreement tests |
| `Encina.OpenTelemetry/ServiceCollectionExtensions.cs` (existing) | 90 | 35 | 0 | 0 | 0 | Unchanged from the manifest (unit 90, guard 35); the new lines run inside a method its existing tests already execute |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #327 - event archival and stream compaction for Encina.Marten - in eight small pull requests
(A1 to A8), in order. Plan: docs/plans/event-archival-compaction-implementation-plan-327.md.

PROJECT CONTEXT:
- Encina .NET 10 / C# 14, pre-1.0, no [Obsolete], no compatibility layers. Edit with Edit/Write only; PublicAPI lines, manifests and
  changelog through mechanical-fixer; the guide, README and ADR through docs-writer.
- Marten 9.38.0 on PostgreSQL (ADR-027, Marten only). The new package is Encina.Marten.Archival; Encina.Marten itself is not edited.
- Do not implement stream splitting or a Google Cloud Storage tier (see the plan's Design Choice 7 and Summary).

IMPLEMENTATION OVERVIEW:
1. A1 package skeleton and the compaction probe; A2 contracts, options, error codes, tenant-qualified key.
2. A3 FileSystemArchivalProvider and registration; A4 IArchivalManager, ArchivalBackgroundService, lock, audit.
3. A5 compaction and the ArchivedStreamGuard; A6 diagnostics, ArchivalLog, EventId range 12600-12649 (ids 12600-12611).
4. A7 cold backends over IBlobStore and the health check; A8 documentation and the changelog fragment.

KEY PATTERNS:
- ROP: every method returns Either<EncinaError, T>; a Left from the provider, the lock or the audit store fails the operation and deletes nothing.
- Order, not atomicity: write to cold, read back and compare, audit, then delete; never say atomic or same transaction.
- Fail closed: protected stream types, missing tenant and a missing cold provider deny; the tenant segment key is injective and "default" is reserved.
- ADR-062 categories per plan row C4; FailedPrecondition only for stream_archived. ADR-054: no _total, no ids in tags.
- Background loop catches per iteration; scoped services through IServiceScopeFactory; time only from TimeProvider.
- Guard tests for every public constructor and method parameter; a nullable parameter that accepts null gets a valid-result test.

REFERENCE FILES:
- src/Encina.Marten/MartenAggregateRepository.cs, src/Encina.Marten/Snapshots/SnapshotAwareAggregateRepository.cs
- src/Encina.Audit.Marten/MartenOperationAuditRetentionService.cs, src/Encina.DistributedLock/IDistributedLockProvider.cs
- src/Encina/Diagnostics/EventIdRanges.cs, docs/engineering/eventid-block-registry.md, docs/plans/storage-implementation-plan-1239.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ⏭️ | Hot-tier event caching and cache invalidation after compaction belong to the aggregate cache plan (#697, open); no separate issue because #697 is the named owner |
| 2 | OpenTelemetry | ✅ Phase 6 | `Encina.Marten` source and meter, spans and instruments of row C8; never stream ids |
| 3 | Structured Logging | ✅ Phase 6 | `ArchivalLog` ids 12600-12611 of `MartenArchival`; error code and exception type only |
| 4 | Health Checks | ✅ Phase 7 | `ArchivalHealthCheck` for the cold provider (the issue marked it deferred; the cold tier is an external dependency, `AGENTS.md` section 6) |
| 5 | Validation | ✅ Phases 2 and 5 | Options and request validation return `Validation`; startup validation of the compaction prerequisites; no pipeline behavior (no request input) |
| 6 | Resilience | ⏭️ | Batch retry by the background service is included (Phase 4); SDK-level retry, circuit breaker and timeout are the resilience decorator of #1239 (open), reached through the blob adapter; no separate issue |
| 7 | Distributed Locks | ✅ Phases 4 and 5 | One run per resource name under `IDistributedLockProvider`, outcomes per ADR-052 (row C6) |
| 8 | Transactions | ❌ N/A | There is no atomic unit across the cold tier and the database; the issue's "atomic archive then compact" is replaced by ordering plus verification plus idempotent retry (row C7); the delete uses the archival session's own commit |
| 9 | Idempotency | ✅ Phases 2 and 4 | The cold key is `(tenant, stream, version)`, so a repeated archive writes identical objects and a restart after a crash is safe |
| 10 | Multi-Tenancy | ✅ Phases 2 and 4 | Tenant-qualified injective key and fail-closed gate (Design Choice 8); per-tenant policies and per-tenant stores arrive with #326 (open, plan merged) |
| 11 | Module Isolation | ❌ N/A | Streams and events carry no module identifier in `Encina.Marten` today, so there is nothing to scope by; the issue marked it deferred and `IModuleContext` does not exist |
| 12 | Audit Trail | ✅ Phase 4 | Archive, restore and compaction through `IOperationAuditStore`, fail closed for destructive steps (row C10) |

---

## Prerequisites & Dependencies

### Required Prerequisites

| Prerequisite | Status | Notes |
|-------------|--------|-------|
| `ISnapshotStore<T>`, `SnapshotAwareAggregateRepository` | Merged | `src/Encina.Marten/Snapshots/` |
| `IDistributedLockProvider` with the ADR-052 `Either` shape | #2667 open | A4 targets the shape on main when it starts and follows #2667 |
| `IBlobStore` contract and the Azure Blob and S3 providers | #1239 open | Required only by A7 under Design Choice 4 A |
| Marten integration fixture, Azurite and LocalStack fixtures | Merged | `MartenFixture`, `AzuriteFixture`, `LocalStackFixture` |

### Recommended (Not Blocking)

| Dependency | Issue | Notes |
|-----------|-------|-------|
| Per-tenant Marten sessions | #326 | The header gate stays as defence in depth |
| Tenant tag helper | #2676 | A6 adds the tenant tag when it has merged |
| Aggregate cache | #697 | Cache invalidation after compaction |
| Blue-green rebuild | #324 | Rebuilds replay full history, which compaction changes (Design Choice 1) |

---

## Next Steps

1. Link this plan from #327 and ask the maintainer to answer Design Choices 1 to 7 when work starts; the issue's D1 to D3 are Design Choices 1 to 3, and Design Choices 4 to 7 are this plan's own Dilemmas.
2. Implement A1 to A6 in order (A7 after #1239's storage pull requests, A8 last).
3. Maintainer action: amend the issue's package list (`Encina.Archival.Azure` and `Encina.Archival.AWS`, `options.Archival.*` on `AddEncinaMarten`) to the outcome of Design Choices 4 and 5 and drop the `Encina.EventStoreDB` entry (ADR-027); this plan never comments on an issue.
