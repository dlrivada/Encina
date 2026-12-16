# Implementation Plan: Event Archival and Stream Compaction (`Encina.Marten.Archival`)

> **Issue**: [#327](https://github.com/dlrivada/Encina/issues/327)
> **Type**: Feature
> **Related**: #323 (snapshot strategies), #324 (blue-green projection rebuild), #326 (Marten multi-tenancy), #322 (crypto-shredding), #697 (aggregate cache), #1239 (`Encina.Storage`, `IBlobStore`), #2667 (distributed lock `Either` contract), #3420 (FailedPrecondition decision), ADR-027, ADR-052, ADR-054, ADR-062
> **Complexity**: High (8 phases, 11 pull requests, one provider)
> **Estimated Scope**: ~2,100 lines of production code + ~6,750 lines of tests, documentation and manifests, in eleven pull requests of at most 15 files and 1,500 lines (recommended answers to the Dilemmas assumed)

---

## Summary

### What exists today (read on 2026-12-01, `origin/main` `e6d03e23d`)

- `Encina.Marten` (`src/Encina.Marten`) has no archival, compaction or stream-splitting code. `IAggregateRepository<TAggregate>` loads by id and by version and appends with the expected version (`MartenAggregateRepository.SaveAsync` commits the session itself through `SaveChangesOrEjectAsync`). `SnapshotAwareAggregateRepository` loads the latest snapshot and replays only the events after it (`FetchStreamAsync(..., fromVersion: snapshot.Version + 1)`); `MartenAggregateRepository` always replays from version 1. `SnapshotOptions` (`Enabled`, `SnapshotEvery`, `KeepSnapshots`, `AsyncSnapshotCreation`) and `ISnapshotStore<T>` (`GetLatestAsync`, `GetAtVersionAsync`, `SaveAsync`, `PruneAsync`, ...) are the base of compaction.
- Marten 9.38.0 is pinned (`Directory.Packages.props`). Its documentation file (`Marten.xml`, checked in the local NuGet cache) shows what the store already offers: `IEventStorage.ArchiveStream` (soft-delete flag), `UseArchivedStreamPartitioning` (PostgreSQL list partitioning "if you are also aggressively using event stream archiving"), and a native stream compaction, `CompactStreamAsync<T>(id, configure)` (`StreamCompactingExecution`): it writes a `Compacted<T>` snapshot event, deletes the folded events, stamps the watermark `mt_streams.compacted_version`, and calls an optional `IEventsArchiver<TOperations>` hook "to intercept stream-compaction events before they are permanently deleted". Encina aggregates fold events through `IAggregate.LoadFromHistory` and an `Apply(object)` switch, not through Marten's aggregation conventions (`MartenAggregateRepository` remarks); whether Marten's compaction can fold such an aggregate is the first thing Phase 1 probes (Design Choice 6).
- `Encina.EventStoreDB` is not in `src/` and is excluded from every new feature by ADR-027. The packages `Encina.Archival.Azure` and `Encina.Archival.AWS` named by the issue do not exist. `Encina.Storage` (`IBlobStore`, with file system, S3 and Azure Blob providers) is planned in `docs/plans/storage-implementation-plan-1239.md` (merged plan, issue open, no code on main): it is the single blob primitive of the project, so cold storage is a design question (Design Choice 4).
- `Encina.DistributedLock` has `IDistributedLockProvider` (`TryAcquireAsync` returns `IAsyncDisposable?` today; ADR-052 changes it to `Either<EncinaError, Option<ILockHandle>>`, implemented by open issue #2667). A hosted-service precedent for a periodic loop exists in `src/Encina.Audit.Marten/MartenOperationAuditRetentionService.cs` (`BackgroundService`, `PeriodicTimer`, a per-iteration catch that lets only the stopping token end the loop). `IOperationAuditStore.RecordAsync` (`src/Encina.Security.Audit`) records audit entries. `MartenHealthCheck : EncinaHealthCheck` is the health precedent.
- `ErrorCategory.FailedPrecondition` exists. ADR-062 rule R2 on `main` still reads "Do not use `FailedPrecondition` before #3420"; the maintainer decided on #3420 (D4, comment of 2026-11) that a missing prerequisite is `FailedPrecondition` with final HTTP status 409, and this plan uses it for exactly one case (a load of an archived stream, Design Choice 2) until the ADR text catches up.

### What this plan delivers

- **A new package `Encina.Marten.Archival`** (recommended, Design Choice 5) with: `ArchivalOptions` and `CompactionOptions`; `IArchivalProvider` and the package-owned `ArchivedEvent` record (event id, stream id, version, global sequence, timestamp, type name, serialized data, correlation id, causation id, the custom headers including `TenantId`, tenant segment; the fields of `EventWithMetadata` that restore needs, no Marten types); `FileSystemArchivalProvider`; `IArchivalManager` (`ArchiveOlderThanAsync`, `ArchiveStreamAsync`, `RestoreStreamAsync`, `GetStatisticsAsync`); `ArchivalBackgroundService`; stream compaction; observability; and the cold backends for Azure Blob and S3 (Design Choice 4).
- **Archive then truncate** (Design Choice 1, recommended A): events are written to the cold tier and read back and verified before they leave the primary store; a failed write or verification is a `Left` and deletes nothing.
- **Compliance streams are never archived or compacted** unless the stream type is explicitly opted in (logged), and a multi-tenant application fails closed (Design Choices 8 and 9).
- **Not delivered here**: stream splitting (`StreamSplitting.*`; it changes stream identity, Design Choice 7 keeps it for the maintainer to schedule), a Google Cloud Storage tier (post-1.0, SPEC-000 section 6.1), an EventStoreDB path (ADR-027), caching of hot events (#697 owns it).
- Affected packages: new `Encina.Marten.Archival`; `Encina` core only for the EventId range (`EventIdRanges.cs`, `PublicAPI.Unshipped.txt`, `Encina.json`); `Encina.OpenTelemetry` for one `AddSource` and one `AddMeter` line; `Encina.Marten` is read, and changed by one new file only under Design Choice 11 A (`IAggregateRepositoryDecorator<T>`). Provider category: event sourcing (Marten, ADR-027) with cloud storage as the cold-tier matrix (AWS and Azure; GCS post-1.0); the 10-database rule does not apply (`AGENTS.md` section 5).

---

## Design Choices

<details>
<summary><strong>1. What compaction may delete (Dilemma D1 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Archive then truncate: events are written to the cold tier and verified before they are physically removed from the primary store (the removal mechanism is Design Choice 10; Marten's `ArchiveStream` is only a soft flag and frees no storage)** | Reversible; rebuilds (#324) and audits can still read everything; fits the compliance rule that the event is the audit trail | Needs a configured cold provider; more I/O; slower compaction |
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
| **A) Explicit restore only: `RestoreStreamAsync` re-creates the events in the primary store from the cold copy (mechanism and fidelity of timestamps, sequence and headers: Design Choice 10); a load of an archived stream fails with a clear error** | Predictable latency; `IAggregateRepository` is unchanged; no cold-tier dependency on the read path | A caller must restore before loading; every load pays one archive-status lookup (a snapshot-backed load can succeed on a stale snapshot, so the not-found path alone is not authoritative) |
| **B) Transparent read-through: the repository falls back to the cold tier** | Callers see no difference | Unpredictable latency; cold-tier dependency, resilience and health obligations on every load; changes both repositories |

### Chosen Option: **A - Explicit restore** (recommended, pending the maintainer)

### Rationale

- A wins when archived data is rarely read (the point of archiving); B wins when archived streams are still read routinely. Under A the archived-stream guard (Phase 5) asks the provider for the authoritative whole-stream archive status before it accepts either `LoadAsync` overload (a snapshot-aware load returns success from an old snapshot when no later events remain, so a not-found-only check would hand out a stale aggregate), and answers a load of a wholly archived stream as `marten.archival.stream_archived` (`FailedPrecondition`, HTTP 409: the prerequisite "restore first" is missing) instead of `marten.aggregate_not_found`, so a caller never receives a stale or partial aggregate. B would also require the health check and resilience rows of the matrix on the read path.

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

- A wins when #1239 lands before cold-tier archival is needed (it is priority P0 for the regulatory scope); B wins when archival must ship before the storage package. A1 to A6 do not depend on this choice. Under B, PR A7 becomes two pull requests (one package each) and adds `AWSSDK.S3` to `Directory.Packages.props`.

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

- B wins on dependency weight (`AGENTS.md` section 1, pay-for-what-you-use); A wins when the maintainer prefers the issue's exact registration shape. The new package follows `Encina.Audit.Marten` (a Marten satellite that references the audit package). The PR split below assumes B; under A the skeleton PR (A1) disappears and `Encina.Marten.csproj` gains the references in A4a.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Compaction mechanism (plan-own Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Marten-native `CompactStreamAsync<T>` with an Encina `IEventsArchiver` that hands the folded events to the cold writer first** | Marten owns the schema, the `Compacted<T>` snapshot event and the `compacted_version` watermark; the archiver hook is the documented point before permanent deletion | Needs a Marten aggregator for the aggregate type, which Encina's `Apply(object)` aggregates do not provide today; the hook runs inside the database unit of work, so the cold write must be finished and verified before it is queued |
| **B) Encina-owned: take a snapshot through `ISnapshotStore<T>` (#323), archive, then delete the earlier events with a SQL command on the Marten events table** | Works with Encina's aggregates and its snapshot-aware repository; no Marten aggregator needed | Raw SQL against Marten's internal schema (version-fragile); only valid for aggregates loaded through `SnapshotAwareAggregateRepository` (registered by `AddSnapshotableAggregate<T>`; a registered `ISnapshotStore<T>` alone is not enough), because the plain repository replays from version 1 |
| **C) Soft archive only: `ArchiveStream` plus optional partitioning; no physical delete** | Marten native and reversible | Reduces the hot partition and replay set, not total storage; a whole stream only, no per-event compaction |

### Chosen Option: **A, if the Phase 1 probe shows that an Encina aggregate can be folded by Marten's compaction; otherwise B** (recommended, pending the maintainer)

### Rationale

- A wins when Marten's compaction accepts the aggregate shape (no raw SQL, the watermark is Marten's); B wins when it does not, and then compaction is limited to aggregates that have both a snapshot store and snapshot-aware loading (`AddSnapshotableAggregate<T>`, which replaces the plain repository; `AddSnapshots` alone registers only the store), enforced by a startup validation error so the plain repository can never replay a truncated stream; C wins when the maintainer wants no deletion at all. Phase 1 ends with a written probe result (a test that compacts a stream of a real Encina aggregate on PostgreSQL and loads it again); the maintainer answers this Dilemma with that evidence in hand.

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
| **A) Key `{tenantSegment}/{streamId:N}/{version:D12}`; the segment is the tenant id percent-encoded, the reserved literal `default` for a single-tenant application (compared case-insensitively, so `Default` is also rejected); the file-system provider additionally writes every segment through an injective, case-insensitive-safe encoding, so tenants `Acme` and `acme` never share a directory on a case-insensitive volume (NTFS, APFS); the exact escape is the one #1239 selects in its Design Choice 2a (a pending Dilemma there), and if #1239 picks otherwise this provider follows it; S3 and Azure Blob keys are case-sensitive and use the key verbatim; a tenant literally named `default` and an empty tenant are rejected; the manual API compares the caller's tenant with the stream's `TenantId` header and answers `NotFound` for a foreign stream** | Injective (no two tenant and stream pairs map to one key); fails closed; reuses the header `EventMetadataEnrichmentService` already writes | A stream with no tenant header in a multi-tenant application cannot be archived |
| **B) No tenant segment: a flat `{streamId}` key** | Simplest | Two tenants that pick the same `Guid` collide in the cold tier; no isolation |

### Chosen Option: **A - Tenant-qualified injective key, fail closed**

### Rationale

- A applies the fail-closed gate rule (a missing tenant under the gate is a `Left`, never invented) with the condition `RequireTenantContext ?? marker-registered` (`bool?`, `null` follows `MultiTenancyMarker`; an explicit `true` runs the gate without the marker; `false` is logged once at startup), the pattern `DefaultConsentService.cs` already uses. B does not satisfy the rule: it has no tenant boundary in the cold tier, so two tenants share one namespace. The background service has no request context, so it takes each stream's tenant from its own `TenantId` header and skips (counts, logs by code) a stream without one in a multi-tenant application. That header exists only while event metadata capture is registered with `EventMetadataOptions.CaptureTenantId` (default true), so a startup validation fails an application with the gate on when `AddEncinaMartenArchival` is registered without that capture. The exact key layout is a naming detail of an internal helper, row C14.

**Class:** Settled (the principle: tenant-qualified, injective, fail closed, `default` reserved); the file-system case-escape mechanism is pending and follows #1239's Design Choice 2a (recommended, pending the maintainer there), not decided here
**Settled by:** `AGENTS.md` section 3 (compliance and security gates fail closed); SPEC-002 DEC-006; the `RequireTenantContext ?? marker` pattern of `src/Encina.Compliance.Consent/Services/DefaultConsentService.cs`

</details>

<details>
<summary><strong>9. Protected streams</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Default-deny allow-list: only the aggregate types passed to `ArchivalOptions.AllowStreamType<T>()` are ever selected; every other stream type, including the streams of the event-sourced compliance modules and the audit store and any compliance type added later, is protected without being named; each opt-in is logged at startup** | Fails closed for types that do not exist yet; the event is the audit trail | An operator must opt each type in |
| **B) A deny-list: everything is archivable unless a marker or an operator excludes it** | Less configuration | Fails open for any compliance stream type added later; a mistake destroys evidence |

### Chosen Option: **A - Protected by default (allow-list)**

### Rationale

- `ArchivalCandidateQuery` selects only streams whose aggregate type is in the allow-list, and the manager and compactor re-check the same list before any delete. A fails closed: an operator opts a stream type in knowingly and the opt-in is logged (id 12610), while B turns one configuration mistake into destroyed audit evidence. The event-sourced compliance modules store their audit trail as events (ADR-019), so deleting them would delete the evidence.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (compliance gates fail closed, the only opt-out is explicit and logged); ADR-019; the issue's acceptance criterion "compliance and audit streams are never archived or compacted unless explicitly opted in"

</details>

<details>
<summary><strong>10. Archive-delete and restore mechanism (plan-own Dilemma D10)</strong></summary>

### Options Considered

`Marten.xml` 9.38.0 documents `IEventStorage.ArchiveStream(id, tenant)` as a soft flag (`mt_streams.is_archived`; the flag is only maintained under `UseArchivedStreamPartitioning`) and offers no un-archive, restore or stream-delete call for events (a search of the file for `ArchiveStream`, `Unarchive`, `Restore`, `Tombstone`, `DeleteStream` finds only `ArchiveStream`, and the tombstone entry describes an establishing operation, not a hard delete). So archive alone does not free storage, and "move the events back" has no documented API.

| Option | Pros | Cons |
|--------|------|------|
| **A) Physical delete of a verified stream by an Encina-owned SQL command on Marten's `mt_events` and `mt_streams`, and restore by re-inserting rows with the original `seq_id`, version, timestamp, type and headers** | Frees storage; restore reproduces the stream exactly, so projections and `FetchStream` see it again | Raw SQL on Marten's internal schema (version-fragile, PostgreSQL only); re-inserted `seq_id` values can collide with the sequence and projection progress (the high-water mark) so restore needs its own correctness proof; the most work |
| **B) Archive-only: copy to cold, then `ArchiveStream` (soft flag), no physical delete; restore is clearing the flag by SQL** | Marten-native flag; restore is cheap and exact; no event is ever destroyed | Does not bound primary storage (only the hot partition with `UseArchivedStreamPartitioning`); restore still needs SQL to clear the flag; the "bound storage growth" purpose then rests on Design Choice 6 compaction alone |
| **C) Compaction as the only deletion (Design Choice 6 A or B), archive-by-copy keeps the stream; restore re-appends the copied events to a new stream id and links them** | No raw SQL for archive; compaction owns deletion | Restore no longer returns the original stream id and timestamps, which breaks the exact-restore criterion of the issue |

### Chosen Option: **A, if the Phase 1 probe proves a restore that keeps order, `seq_id` and headers and a projection high-water mark that stays correct; otherwise B** (recommended, pending the maintainer)

### Rationale

- A wins when storage growth is the goal and the probe shows an exact restore; B wins when the maintainer prefers a flag Marten owns to a hand-written delete. The Phase 1 probe (A1) must report: (1) the SQL that removes a stream and what else references it (`mt_streams`, `mt_events`, async daemon progress), (2) the insert that restores it with original `seq_id`, version, timestamp and headers, (3) whether the async daemon and projections stay consistent after a restore. The maintainer answers this Dilemma together with Design Choice 6, with that evidence in hand. A4c (the retirement step and the restore method) is blocked on the answer.

**Class:** Dilemma

</details>

<details>
<summary><strong>11. One rule for decorators of `IAggregateRepository<T>` (plan-own Dilemma D11)</strong></summary>

### Options Considered

Three open plans decorate `IAggregateRepository<T>` by removing its closed descriptor and registering a wrapping factory: this plan's `ArchivedStreamGuard<T>`, #328's `BiTemporalWriteGuard<T>` and #697's cache decorator. On one aggregate each plan's startup check "the resolved instance is my guard" fails as soon as another decorator is outermost, and a descriptor that is a factory or an instance (an application registration) has no implementation type to build the inner repository from.

| Option | Pros | Cons |
|--------|------|------|
| **A) A shared public `IAggregateRepositoryDecorator<T>` (one property, `IAggregateRepository<T> Inner`) in `Encina.Marten`; every decorator implements it; the startup check is "the resolved instance is the guard or wraps it" by walking `Inner`; a factory or instance descriptor cannot be classified at registration time (it exposes no type), so the rule is: every decorator registers through one shared helper in `Encina.Marten` (next to the interface, so #328, which lives in `Encina.Marten`, and #697 can call it; an internal helper of `Encina.Marten.Archival` would not be reachable from #328), the helper records the aggregate in a marker registry, and a closed factory or instance descriptor that was not registered through the helper (an application registration) fails startup naming the aggregate (a `Left`, fail closed) because the inner repository cannot be built from it; the first of #327, #328 and #697 to merge adds the interface and the helper, the other two reuse them** | One rule for every decorator, any order, decidable at startup; no silent bypass; two new files in `Encina.Marten` (interface and helper; A5a stays at 13 files because the helper moves out of `Encina.Marten.Archival`) | Cross-plan ordering; two new public types in `Encina.Marten` (which has no `PublicAPI` files today); if A is picked the merged #328 plan text (`BiTemporalWriteGuard<T>`, "fails startup when the instance is not the guard") and #697's startup-check Dilemma need a matching edit in those plans, a note for the maintainer's answer |
| **B) Each plan keeps its own check ("the instance is my guard") and documents that it must be the outermost decorator** | No shared type | Two guards on one aggregate cannot both pass; a factory descriptor is still unsolved; order bugs surface only at startup |
| **C) A registration-time conflict: the second decorator helper detects an earlier decorator registered by another plan and throws at registration** | Early failure | Needs a shared registry type anyway; throws during registration instead of returning a `Left` |

### Chosen Option: **A** (recommended, pending the maintainer)

### Rationale

- A is the only option under which the three guards compose; its cost is one interface and one helper. A5a creates them under this recommendation and states that #328 and #697 reuse them (and need a matching edit in their own startup-check text). If the maintainer picks B, #327's guard must be the outermost decorator and the A5a check says so.

**Class:** Dilemma

</details>

### Register of defaults and semantics

| Id | Choice | Class | Basis |
|----|--------|-------|-------|
| C1 | Opt-in: archival, compaction and splitting are each off by default; nothing is registered unless `AddEncinaMartenArchival` is called | Settled | `AGENTS.md` section 1 (pay-for-what-you-use) and section 3 (opt-in) |
| C2 | Time comes from `TimeProvider` (cutoffs, intervals, durations); the options take an optional `TimeProvider` through DI, defaulting to `TimeProvider.System`; no `DateTime.UtcNow` | Settled | `AGENTS.md` section 3 (time) |
| C3 | The cold-storage credentials are secrets: the options class marks the connection string `[JsonIgnore]` and overrides `ToString()`; under Design Choice 4 A the secret lives in #1239's options and `ArchivalOptions` holds none | Settled | `AGENTS.md` section 3 (#851) |
| C4 | Error codes (class `ArchivalErrorCodes`, prefix `marten.archival.` and `marten.compaction.`): `invalid_request` (`Validation`: future cutoff, `default(Guid)`, batch size out of range), `tenant_required` (`InvalidRequest`: gate on, no tenant), `stream_protected` (`Forbidden`: stream type not opted in, R6), `stream_archived` (`FailedPrecondition`: load of an archived stream; exists only under Design Choice 2 A), `not_found` (`NotFound`: restore of a stream with no archived events, the id is supplied by the caller), `provider_not_configured` and `snapshot_required` (`Internal`: configuration, R1; `snapshot_required` exists only under Design Choice 6 B), `archive_failed`, `restore_failed`, `verification_failed`, `compaction_failed` (`Internal`: store or provider failure, R4), `lock_failed` (`Internal`: the lock provider reported a fault, a store or provider failure, R4; R7's `Unavailable` is for outbound rate-limit and network errors only). The HTTP status of `stream_archived` (409 by the #3420 D4 decision; the ADR-062 table still shows a provisional 400) is owned by #3420, so the A5a test asserts the category, not the status. What is Settled is the category of each code (ADR-062); a code marked "only under" an option is added only if the maintainer picks that option | Settled | ADR-062 R1, R3, R4, R6 and the #3420 D4 decision for `FailedPrecondition` |
| C5 | Background loop: a `BackgroundService` with a `PeriodicTimer`, a per-iteration catch (a `Left` or an exception fails that iteration visibly, is logged by error code or `ForLogging()`, and the batch is retried next tick); only the stopping token ends the loop | Settled | `AGENTS.md` section 3 (background loops, #2774); precedent `MartenOperationAuditRetentionService` |
| C6 | One archival or compaction run at a time per resource name `marten-archival:{tenantSegment}`: `Right(None)` (contention) skips the run, a `Left` fails it, a missing provider denies; never runs unlocked, so a deployment with no `IDistributedLockProvider` registered cannot archive or compact (a startup validation error, consistent with `provider_not_configured`). Written against the ADR-052 shape of #2667 | Settled | ADR-052; `AGENTS.md` section 3 (gates fail closed) |
| C7 | Ordering, not atomicity: write to the cold tier, read back and compare, then delete. A crash between the steps leaves the copy in cold and the events in hot, and the retry is safe because the cold key is `(tenant, stream, version)`. Nothing here is "atomic" or "in the same transaction" with the database; the delete is its own `SaveChangesAsync` of the archival session. Any step that returns a `Left` stops the run with nothing deleted (an audit failure included, row C10). The archival lock does not stop an ordinary `MartenAggregateRepository.SaveAsync`, so whichever mechanism Design Choice 10 selects retires the events in one database transaction that re-checks the stream version against the version that was verified (a mismatch is a `Left`, nothing is retired) and touches only the exact verified events, never "the whole stream" by id (under 10 A the transaction removes those rows, under 10 B it sets the flag only if the version still matches, under 10 C compaction's own delete is the retirement); a forced-interleaving integration test appends between verification and retirement and asserts the new event survives and the run fails. The write-verify-retire order and the version re-check are Settled; the retirement mechanism and its SQL are Design Choice 10, not this row | Settled | `AGENTS.md` section 3 (errors are never swallowed, a `Left` fails the operation); ADR-052 (a failed lock or store outcome is a `Left`, never success); only the write-verify-delete order satisfies "never deletes data that is not verified in cold", so no other option complies |
| C8 | Telemetry: `ActivitySource` and `Meter` named `Encina.Marten`; spans `encina.marten.archival.run` and `encina.marten.compaction.run`; counters `encina.marten.archival.events_archived`, `encina.marten.archival.events_restored`, `encina.marten.compaction.events_removed` (no `_total`); histogram `encina.marten.archival.duration` in seconds; the tenant tag only when multi-tenancy is on and through the #2676 helper once it has merged; never a stream id | Settled | ADR-054 (decision 4 and D4) |
| C9 | Log: error code and exception type through `ForLogging()` only; `EncinaError.Message` and event payloads never reach a log, a tag or the cold-tier object name | Settled | `AGENTS.md` section 3 |
| C10 | Audit: every archive, restore and compaction is recorded through `IOperationAuditStore`; because compaction is destructive, a failed audit write stops the operation (a `Left`, nothing deleted) | Settled | `AGENTS.md` section 3 (errors are never swallowed: a failed audit write stops the destructive step); section 6 row 12; ADR-036 |
| C11 | Crypto-shredding: archived events are copied as stored (encrypted fields stay encrypted); the cold tier never decrypts, and a shredded key makes the archived copies unreadable too. Ordinary stream reads decrypt through `CryptoShredderSerializer` and `EventWithMetadata.Data` holds undecrypted token objects that must not be stored again, so neither path preserves ciphertext: the manager therefore copies with a dedicated raw export that reads the stored payload column (the archive side, true under every Design Choice 10 option, part of the A1 probe); the raw import that re-inserts it exists only under Design Choice 10 A (10 C re-appends), and the integration tests restore a stream both before and after the subject key is shredded and compare the stored payloads byte for byte | Settled (the copy-as-stored property) | `src/Encina.Marten.GDPR/Serialization/CryptoShredderSerializer.cs`, applied by Marten on every read |
| C12 | Naming: `ArchivedEvent`, `ArchivalResult`, `RestoreResult`, `ArchivalStatistics`; timestamps with the `AtUtc` suffix (`ArchivedAtUtc`, `OldestEventAtUtc`) | Trivial | `AGENTS.md` section 4 |
| C13 | Rejected: external CDC to a data lake as the mechanism; time-based partitioning without compaction as the default | Trivial | Neither restores events into the store (`Encina.Cdc` stays an analytics option) |
| C14 | Cold-tier key layout `{tenantSegment}/{streamId:N}/{version:D12}` (segment percent-encoded, reserved literal `default`; the file-system provider adds the case-insensitive-safe encoding that #1239's Design Choice 2a selects, tested with `Acme` and `acme`): an internal naming detail behind `ArchivalKeyBuilder`; any injective layout satisfies Design Choice 8, and the layout can change without a public API change. Object names carry the stream id and tenant id and are visible in cloud access logs; the guide (A8) says so | Trivial | Internal helper, not part of the public contract |

---

## Implementation Phases

### Delivery order and size

Eleven pull requests (A4 and A5 are split into A4a to A4c and A5a and A5b, every part recounted below); each builds and passes alone with its own tests. Counts include every edited file (csproj, solution, PublicAPI, manifest, test project references, DI test, registry, allocation test, fragment). Every count is a grep on `origin/main` `e6d03e23d`.

| PR | Phase | Content | Files | Lines (est.) |
|----|-------|---------|-------|--------------|
| A1 | 1 | Package skeleton and the Marten compaction probe | 10 | ~150 |
| A2 | 2 | Contracts, options, error codes, tenant-qualified key | 13 | ~900 |
| A3 | 3 | `FileSystemArchivalProvider`, registration, contract test | 11 | ~1,250 |
| A4a | 4 | `IArchivalManager` (copy and verify methods), `MartenArchivalManager` (copy to cold, read back and compare, lock, audit, tenant gate; no deletion, no restore), `ArchivalStartupValidator` | 12 | ~900 |
| A4b | 4 | `ArchivalBackgroundService` and `ArchivalCandidateQuery` | 10 | ~700 |
| A5a | 5 | `ArchivedStreamGuard<T>`, its startup check, the decoration helper and `IAggregateRepositoryDecorator<T>` (Design Choice 11 A) | 13 | ~800 |
| A4c | 4 | Retirement of verified events, the whole-stream marker, restore and the raw export and import (`StreamRetirementSql.cs`, Design Choice 10) | 8 | ~800 |
| A5b | 5 | Compaction (Design Choice 6): `StreamCompactor`, `CompactionStartupValidator` | 11 | ~900 |
| A6 | 6 | Observability: diagnostics, log, EventId range, OpenTelemetry | 12 | ~900 |
| A7 | 7 | Cold backends (Design Choice 4) and the health check | 12 | ~1,000 |
| A8 | 8 | Guide, README, ADR and its index entry, INVENTORY, ROADMAP, changelog | 7 | ~550 |

Delivery order is A1, A2, A3, A4a, A4b, A5a, A4c, A5b, A6, A7, A8. The guard comes before any retirement: A4a and A4b only copy to the cold tier and delete nothing, A5a delivers `ArchivedStreamGuard<T>` with the startup check that `AllowStreamType<T>()` requires the guard, and only then does A4c retire events, so there is no window in which a stream is retired and a snapshot-backed load can still succeed on a stale snapshot. A4c also refuses to retire a stream of a type whose repository is not guarded (a `Left`, nothing is retired). Every part is at most 15 files and 1,500 lines by the counts below (the largest is A3 at ~1,250 lines, the most files is A5a at 13). Blocking: A4c waits for the maintainer's answers to Design Choices 6, 10 and 11 (A1's probe result) and for A5a; A5a waits for Design Choice 11 (under B its guard must be the outermost decorator); A5b waits for Design Choice 6; A7 is blocked until the `IBlobStore` contract and the Azure Blob and S3 providers of #1239 are merged (A1 to A3 are not blocked).

Sibling dependencies (no sibling plan's Dilemma is cited as settled here): the tenant gate condition of Design Choice 8 is written independently of #314's temporal-read gate; if the maintainer's answer to the #314 plan's tenant Dilemma differs, only the `RequireTenantContext` wording of Design Choice 8 and row C8's tenant tag change. Design Choice 11 is the one shared rule for decorators of `IAggregateRepository<T>` and is also relevant to #328 and #697: it is this plan's own Dilemma, and those plans do not rest on its answer being settled. #331 and #393 (siblings of this family) take their own EventId ranges and add no dependency on the answers here.

### Phase 1: Package Skeleton and Compaction Probe (pull request A1)

<details>
<summary>Tasks</summary>

1. **Create** `src/Encina.Marten.Archival/Encina.Marten.Archival.csproj` (references `Encina.Marten`, `Encina.Messaging`; `InternalsVisibleTo` for UnitTests, GuardTests, IntegrationTests, ContractTests and PropertyTests like `Encina.Marten.csproj`), `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` (empty, through `mechanical-fixer`).
2. **Modify** `Encina.slnx` (add the project), the five test projects' `.csproj` (`Encina.UnitTests`, `Encina.GuardTests`, `Encina.IntegrationTests`, `Encina.ContractTests`, `Encina.PropertyTests`: one `ProjectReference` each), new manifest `.github/coverage-manifest/Encina.Marten.Archival.json` (through `mechanical-fixer`, `totalFiles` 0 until A2).
3. The probe is a throwaway run on a scratch branch, not committed code: compact one stream of a real Encina aggregate with `CompactStreamAsync<T>` on `MartenFixture`, then load it through both repositories; and prove the delete and restore of Design Choice 10 (the SQL that physically removes a stream, the insert that restores it with original `seq_id`, version, timestamp and headers, and whether the async daemon and projections stay consistent). A1 carries its result in the PR body, attached to Design Choices 6 and 10 for the maintainer; the executable tests of the chosen mechanisms land in A4c and A5b.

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

1. **Create** in `src/Encina.Marten.Archival/`: `IArchivalProvider.cs` (`ArchiveEventsAsync(IReadOnlyList<ArchivedEvent>, ct)`, `RestoreEventsAsync(string tenantSegment, Guid streamId, ct)` returning `IAsyncEnumerable<Either<EncinaError, ArchivedEvent>>`, `GetArchiveStatusAsync(tenantSegment, streamId, ct)` (returns `ArchiveStatus`: `None`, `Prefix` for a stream whose older events were compacted away and which still loads, or `WholeStream` for a stream retired by `ArchiveStreamAsync`; the status is a marker the manager writes after verification, so it is authoritative and not inferred from stored events), `CheckHealthAsync(ct)`, all `Either<EncinaError, T>` as the issue's sketch plus the tenant segment), `ArchivalModels.cs` (`ArchiveStatus` enum, `ArchivedEvent` as a sealed record with a compact constructor that null-checks its reference members and that carries the metadata `EventWithMetadata` exposes (`EventId`, `StreamId`, `Version`, `Sequence`, `EventTypeName`, the stored payload as the raw serialized string, `Timestamp`, `CorrelationId`, `CausationId`, `Headers` as a read-only dictionary that includes `TenantId`), so that after physical truncation event-id lookups, causal-chain queries and the tenant gate still work on the restored stream, and `ArchivalResult`, `RestoreResult`, `ArchivalStatistics` as sealed positional records, all with `AtUtc` timestamps), `ArchivalOptions.cs` (`Enabled`, `HotRetention`, `ArchivalInterval`, `ArchivalBatchSize` (1 to 10,000), `RequireTenantContext` (`bool?`), `AllowStreamType<T>()`, validation that returns a `Left` list at startup), `CompactionOptions.cs` (`Enabled`, `ThresholdEvents`, `KeepEventsAfterSnapshot`, the strategy per Design Choice 1), `ArchivalErrorCodes.cs` (register row C4), `ArchivalKeyBuilder.cs` (internal static: `Build(tenantSegment, streamId, version)` returns `Either<EncinaError, string>` with `invalid_request` for an empty or reserved tenant segment, so a rejected tenant is a unit case and never an exception, which is why its guard target is 0; `Parse` likewise; the encoding and the reserved `default` segment of Design Choice 8).
2. **Modify** `.github/coverage-manifest/Encina.Marten.Archival.json` (rows of the coverage table, through `mechanical-fixer`), `PublicAPI.Unshipped.txt` (through `mechanical-fixer`).
3. Tests: new `tests/Encina.UnitTests/Marten/Archival/ArchivalOptionsTests.cs` and `CompactionOptionsTests.cs` (defaults off, every range, `null` tenant requirement follows the marker, secret-free `ToString()`), `ArchivalKeyBuilderTests.cs` (round trip, `/` and `%` in a tenant id, empty and `default` tenant rejected), new `tests/Encina.GuardTests/Marten/Archival/ArchivedEventGuardTests.cs` (null event type name, payload, headers and tenant segment; valid construction; null correlation and causation ids accepted and given a valid-result test), new `tests/Encina.PropertyTests/Marten/Archival/ArchivalKeyInjectivityPropertyTests.cs` (FsCheck: distinct (tenant, stream, version) triples never build the same key and `Parse(Build(x)) == x`; the physical path encoding of Design Choice 8 never maps two accepted tenant segments to one path when compared case-insensitively, `Acme` and `acme` included).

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

1. **Create** `FileSystemArchivalProvider.cs` (`public sealed class : IArchivalProvider`; constructor `(IOptions<FileSystemArchivalOptions> options, TimeProvider? timeProvider = null)`; one immutable file per `(tenant segment, stream, version)` (row C7 and C14), each written to a temporary name and renamed, so a half write is never seen and a later batch never replaces the file of an earlier one; a retry that writes an existing version compares and keeps it; the path goes through the case escape of Design Choice 8; restore streams the files in version order; `GetArchiveStatusAsync` reads the whole-stream marker file the manager writes after verification and reports `Prefix` when version files exist without that marker), `FileSystemArchivalOptions.cs` (`RootPath`), and `ServiceCollectionExtensions.cs` (`AddEncinaMartenArchival(Action<ArchivalOptions>)` registering options validation, `TimeProvider`, and `AddFileSystemArchival(Action<FileSystemArchivalOptions>)` with `TryAdd*`; a provider registered by the application wins).
2. Tests: new `tests/Encina.UnitTests/Marten/Archival/FileSystemArchivalProviderTests.cs` (temp directory, restore in order, corrupt file is `restore_failed`, tenant isolation including `Acme` and `acme` landing in two directories, two successive batches of one stream both restorable, a retry of a subset of an earlier batch changes nothing, the three archive statuses), new `tests/Encina.GuardTests/Marten/Archival/FileSystemArchivalProviderGuardTests.cs`, new `tests/Encina.ContractTests/Marten/Archival/IArchivalProviderContractTests.cs` (an abstract base asserting the contract on a real provider; the file-system provider now, the blob provider in A7), new `tests/Encina.PropertyTests/Marten/Archival/ArchivalRoundTripPropertyTests.cs` (archive then restore returns the same events, FsCheck), new `tests/Encina.UnitTests/Marten/Archival/ArchivalServiceCollectionExtensionsTests.cs` (builds the provider with `ValidateOnBuild` and `ValidateScopes`, application-registered provider wins), new `tests/Encina.GuardTests/Marten/Archival/ArchivalServiceCollectionExtensionsGuardTests.cs` (null `services` and null configure delegate of `AddEncinaMartenArchival` and `AddFileSystemArchival`; the guard target of `Archival/ServiceCollectionExtensions.cs` is reached by this file).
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

### Phase 4: Manager, Background Service, Lock, Audit and Retirement (pull requests A4a, A4b and A4c)

<details>
<summary>Tasks</summary>

**A4a (copy to cold and verify; nothing is deleted)**

1. **Create** `IArchivalManager.cs` (the methods that copy and verify and report statistics, each `Task<Either<EncinaError, T>>`; the method that restores or retires a stream arrives in A4c), `MartenArchivalManager.cs` (constructor `(IDocumentStore store, IArchivalProvider provider, IDistributedLockProvider locks, IOperationAuditStore audit, IOptions<ArchivalOptions> options, ILogger<MartenArchivalManager> logger, TimeProvider? timeProvider = null)`; the archive method reads the stream, writes the batch to the provider, reads it back and compares, and records the audit entry; the tenant gate of Design Choice 8; it never removes an event in A4a; the manager takes no request context as a constructor dependency, because core registers no `IRequestContext` in DI (only `IRequestContextAccessor`, and only through `AddEncinaRequestIdentity`, `src/Encina/Identity/RequestIdentityServiceCollectionExtensions.cs` line 49) and the background service has none: the manual API receives the caller's tenant as a parameter and the background service passes the stream's own `TenantId` header, so the DI test with `ValidateOnBuild` and `ValidateScopes` resolves the manager from only registered services), `ArchivalStartupValidator.cs` (`IValidateOptions<ArchivalOptions>`: fails startup when no `IDistributedLockProvider` is registered (row C6) and when the tenant gate is on while `EventMetadataOptions.CaptureTenantId` is off or event metadata is not registered (Design Choice 8)).
2. **Modify** `ServiceCollectionExtensions.cs` (registers the manager scoped), `Encina.Marten.Archival.csproj` (`ProjectReference` to `Encina.DistributedLock` and `Encina.Security.Audit`).
3. Tests: new `MartenArchivalManagerTests.cs` (fake `TimeProvider`; a `Left` from the lock, the provider or the audit store fails the run; contention skips; the test never swallows an exception thrown by the code), new `ArchivalStartupValidatorTests.cs` (no lock provider, capture off, gate on and off), new `tests/Encina.GuardTests/Marten/Archival/ArchivalGuardTests.cs` (constructor and argument checks of `MartenArchivalManager`, which reach its guard target; a null `TimeProvider` is accepted and gets a valid-result test), new `tests/Encina.IntegrationTests/Marten/Archival/MartenArchivalIntegrationTests.cs` (Marten on PostgreSQL in the shared `[Collection(MartenCollection.Name)]`, file-system provider: copy verifies and the hot events are still there, protected stream refused, two tenants and a colliding `Guid`), edit the DI test of A3.
4. **Modify** `PublicAPI.Unshipped.txt` and the manifest (through `mechanical-fixer`).

**A4b (the periodic loop)**

5. **Create** `ArchivalBackgroundService.cs` (`BackgroundService`, `PeriodicTimer(ArchivalInterval, timeProvider)`, scope per iteration through `IServiceScopeFactory`, per-iteration catch, lock outcome per row C6) and `ArchivalCandidateQuery.cs` (internal: streams whose newest event is older than `HotRetention` and whose aggregate type is in the `AllowStreamType<T>()` allow-list of Design Choice 9; every other type is protected). **Modify** `ServiceCollectionExtensions.cs` (the service as a hosted service, only when `Enabled`) and `Encina.Marten.Archival.csproj` (`PackageReference` `Microsoft.Extensions.Hosting.Abstractions`).
6. Tests: new `ArchivalBackgroundServiceTests.cs` (fake `TimeProvider`, contention, a `Left`, an exception in an iteration, cancellation) and `tests/Encina.IntegrationTests/Marten/Archival/ArchivalBackgroundServiceIntegrationTests.cs` (one real tick selects only the allow-listed old stream; until A4c lands the loop copies and verifies but retires nothing and writes no marker, so each tick re-selects the same candidates, which is idempotent per row C7); edit `ArchivalGuardTests.cs` (constructor and arguments of the service, a null `TimeProvider` accepted) and the DI test.
7. **Modify** `PublicAPI.Unshipped.txt` and the manifest (through `mechanical-fixer`).

**A4c (retirement, marker, restore; blocked on Design Choices 6, 10 and 11 and on A5a)**

8. **Create** `StreamRetirementSql.cs` (internal; the Encina-owned raw SQL component of Design Choice 10 A, or the flag update under B: retire the exact verified events, read and re-insert the raw stored payload column for the ciphertext-preserving export and import of row C11). Every statement is parameterized (stream id, tenant, version bounds, event ids); no string concatenation of a stream id or tenant. **Modify** `IArchivalManager.cs` and `MartenArchivalManager.cs` (the restore method; after the verified copy the archive method writes the whole-stream marker and then retires, in this order: copy, verify, audit, marker, retirement under the version re-check of row C7; it returns a `Left` for a stream whose type is not guarded by `ArchivedStreamGuard<T>`).
9. Tests: new `tests/Encina.IntegrationTests/Marten/Archival/StreamRetirementIntegrationTests.cs` (retirement removes only the verified events, the forced-interleaving append survives and the run fails, a statement never receives an unparameterized stream id) and `ArchivalRestoreIntegrationTests.cs` (archive then restore equals the original before and after the subject key is shredded, byte for byte on the stored payloads); edit `MartenArchivalManagerTests.cs` (retirement ordering, a `Left` from the audit store or the marker deletes nothing).
10. **Modify** `PublicAPI.Unshipped.txt` and the manifest (through `mechanical-fixer`).

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT:
Issue #327 plan docs/plans/event-archival-compaction-implementation-plan-327.md, phase 4, one pull request per brief (A4a, A4b, A4c). A1-A3 merged; #2667 (lock Either contract) merged or the PR targets the shape on main. A4c also needs A5a merged and the maintainer's answers to Design Choices 6, 10 and 11.

TASK:
1. A4a: IArchivalManager, MartenArchivalManager (copy to cold, verify, audit; deletes nothing), ArchivalStartupValidator. A4b: ArchivalBackgroundService, ArchivalCandidateQuery. A4c: StreamRetirementSql, the marker, retirement and restore.
2. Unit, guard and integration tests.

KEY RULES:
- Order is write, read back and compare, audit, marker, retire; never claim atomicity with the database; a Left from the provider, lock or audit store fails the operation and deletes nothing.
- Raw SQL (A4c) is parameterized; the retirement removes only the verified events under the version re-check.
- The service never lets an exception escape an iteration; only the stopping token ends the loop; scoped services come from IServiceScopeFactory, never injected into the singleton service.
- Missing tenant in a multi-tenant application is a Left (manual API) or a counted skip (background); never invent the tenant default.
- Time only from TimeProvider.

REFERENCE FILES:
- src/Encina.Audit.Marten/MartenOperationAuditRetentionService.cs, src/Encina.DistributedLock/IDistributedLockProvider.cs
- docs/architecture/adr/052-distributed-lock-failure-contract.md
```

</details>

### Phase 5: The Archived-Stream Guard and Compaction (pull requests A5a and A5b; A5a is delivered before A4c)

<details>
<summary>Tasks</summary>

**A5a (the guard; delivered before A4c)**

1. **Create** `ArchivedStreamGuard.cs` (generic class `ArchivedStreamGuard<T>`, decorator of `IAggregateRepository<T>`: before it accepts either `LoadAsync` overload it asks `GetArchiveStatusAsync` and answers `marten.archival.stream_archived` for `WholeStream`, whatever the inner result (a snapshot-backed load can succeed on a stale snapshot); `None` and `Prefix` (a prefix-compacted stream stays loadable) pass the inner result through unchanged, and a `Left` from the provider is returned, not hidden; an integration case uses a snapshot older than the archived stream's last event; `SaveAsync`, `CreateAsync` and both `LoadAsync` overloads delegate to the inner repository).
   Registration mechanism (Microsoft DI cannot decorate an open generic and the project has no Scrutor): `IAggregateRepository<>` is registered as an open generic with `TryAddScoped` (`src/Encina.Marten/ServiceCollectionExtensions.cs` line 52) and per aggregate by `AddAggregateRepository<T>` (`TryAddScoped`, line 143) or `AddSnapshotableAggregate<T>` (`AddScoped`, line 372, which appends and so wins when it runs later). The guard is therefore an explicit per-aggregate call `AddArchivedStreamGuard<TAggregate>()` (it calls the shared helper `src/Encina.Marten/AggregateRepositoryDecoration.cs`, in `Encina.Marten` so that #328 and #697 can use it too) that removes the existing closed `IAggregateRepository<TAggregate>` descriptor, if any, and registers a factory that builds the inner repository through `ActivatorUtilities`, then wraps it. The inner repository is built from the removed descriptor's implementation type, or `MartenAggregateRepository<TAggregate>` when only the open generic exists; a closed factory or instance descriptor cannot be classified at registration time, so the helper records every decorator it registers in a marker registry and the startup check fails, naming the aggregate, for a closed factory or instance descriptor that was not registered through the helper (an application registration), because the inner repository cannot be built from it (Design Choice 11 A, the shared rule of this plan, #328's `BiTemporalWriteGuard<T>` and #697's cache decorator). Every decorator implements `IAggregateRepositoryDecorator<T>` (new files `src/Encina.Marten/IAggregateRepositoryDecorator.cs`, one property `Inner`, and `src/Encina.Marten/AggregateRepositoryDecoration.cs`; the first of the three plans to merge adds them, the others reuse them), so the startup check is "the resolved instance is the guard or wraps it" by walking `Inner`, and two guards on one aggregate both pass. Because a later `AddSnapshotableAggregate<T>` or `AddAggregateRepository<T>` call would re-register the repository and bypass the guard, `ArchivedStreamGuardStartupCheck.cs` (a hosted check) resolves `IAggregateRepository<T>` for every guarded `T` and fails startup (a `Left`, not a silent bypass) when the guard is not in the chain. A type that is not guarded is not archivable: the same check fails startup for any `AllowStreamType<T>()` without the guard (fail closed), which is why A5a precedes A4c.
2. **Modify** `ServiceCollectionExtensions.cs` (`AddArchivedStreamGuard<T>()`), the two manifests (`Encina.Marten.Archival.json` and `Encina.Marten.json` for the new interface file) and `PublicAPI.Unshipped.txt` (through `mechanical-fixer`).
3. Tests: new `ArchivedStreamGuardTests.cs` (unit, substituted repository: for `WholeStream` a success and a not-found are both converted to `stream_archived`; `None` and `Prefix` pass the inner result through unchanged; a `Left` from the provider is returned, not hidden; `SaveAsync` and `CreateAsync` delegate; the category of `stream_archived` is asserted), new `ArchivedStreamGuardStartupCheckTests.cs` (guard bypassed by a later registration fails, an allow-listed type without the guard fails, an application factory descriptor not registered through the helper fails, two decorators implementing `IAggregateRepositoryDecorator<T>` both pass in either order), new `tests/Encina.GuardTests/Marten/Archival/ArchivedStreamGuardGuardTests.cs` (constructor and argument checks of `ArchivedStreamGuard<T>`: null inner repository, provider and options), new `tests/Encina.IntegrationTests/Marten/Archival/ArchivedStreamGuardIntegrationTests.cs` (a snapshot older than the archived stream's last event still answers `stream_archived`), edit the DI test (`AddArchivedStreamGuard<T>()` in both registration orders against `AddAggregateRepository<T>` and `AddSnapshotableAggregate<T>`, built with `ValidateOnBuild` and `ValidateScopes`: guard after, guard before (startup check fails), the application's own repository registration kept as the inner one).

**A5b (compaction; waits for Design Choice 6)**

4. **Create** `StreamCompactor.cs` (internal; the mechanism of Design Choice 6; archive-then-truncate per Design Choice 1; runs under the lock of row C6; refuses a stream type that is protected or, under mechanism B, lacks either an `ISnapshotStore<T>` or snapshot-aware loading) and `CompactionStartupValidator.cs` (`IValidateOptions<CompactionOptions>` plus a hosted check that every compacted aggregate type has what its mechanism needs: a cold provider, the guard of A5a, and under B a snapshot store and a resolved `IAggregateRepository<T>` that is `SnapshotAwareAggregateRepository<T>` (`AddSnapshotableAggregate<T>`), so global snapshots with a plain repository are rejected before truncation, with a test). **Modify** `ServiceCollectionExtensions.cs` (compaction registration), the manifest and `PublicAPI.Unshipped.txt` (through `mechanical-fixer`).
5. Tests: new `StreamCompactorTests.cs`, `CompactionStartupValidatorTests.cs` (missing cold provider, missing snapshot store under mechanism B, plain repository under B, guard missing), new `tests/Encina.GuardTests/Marten/Archival/CompactionGuardTests.cs` (constructor and argument checks of `StreamCompactor`: null repository, provider and options; a null `TimeProvider` accepted with a valid-result test), new `tests/Encina.IntegrationTests/Marten/Archival/CompactionIntegrationTests.cs` (aggregate state equals before and after, restore returns the original events, a failing cold write deletes nothing, protected stream refused), new `tests/Encina.PropertyTests/Marten/Archival/CompactionStatePropertyTests.cs` (for random event sequences the folded state before compaction equals the state after), edit the DI test (compaction registration).

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT:
Issue #327 plan docs/plans/event-archival-compaction-implementation-plan-327.md, phase 5, one pull request per brief. A5a needs A1-A4b merged and the maintainer's answer to Design Choice 11 (A4c follows it); A5b needs A1-A5a and A4c merged and the answer to Design Choice 6 recorded.

TASK:
1. A5a: ArchivedStreamGuard decorator, its startup check, the decoration helper and IAggregateRepositoryDecorator<T> (Design Choice 11). A5b: StreamCompactor (mechanism per Design Choice 6) and CompactionStartupValidator.
2. Unit, guard, integration and property tests proving state before equals state after.

KEY RULES:
- Compaction never runs without a cold provider (Design Choice 1 A) and never on a protected stream type.
- A load of an archived stream is marten.archival.stream_archived (FailedPrecondition); never return a partial aggregate; the decorator checks the authoritative archive status before accepting any load and stays loadable for prefix-compacted streams.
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
2. **Modify** `src/Encina/Diagnostics/EventIdRanges.cs` (field `MartenArchival = (12600, 12649)`), `src/Encina/PublicAPI.Unshipped.txt` (one line, through `mechanical-fixer`), `docs/engineering/eventid-block-registry.md` (a `Block | Area | Owner | Status` row and a `Name | Block | Area | Zone` row), `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`Encina.Marten.Archival` maps to `MartenArchival`), `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs` (`AddSource` and `AddMeter` lines, only if the #314 pull request has not already added `Encina.Marten`), the manager, the service and the compactor (spans, counters, logs), `.github/coverage-manifest/Encina.Marten.Archival.json` (and `Encina.json` only if a row is added; the constants-only change keeps its unit 95 target).
3. Tests: new `tests/Encina.UnitTests/Marten/Archival/ArchivalDiagnosticsTests.cs` (a listener sees the span and instruments; no tag carries a stream id or tenant id unless multi-tenancy is on); run `EventIdRegistryAgreementTests` and `EncinaEventIdAllocationTests`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT:
Issue #327 plan docs/plans/event-archival-compaction-implementation-plan-327.md, phase 6. A1-A5b (including A4a to A4c) merged.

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

1. **Create** `BlobStoreArchivalProvider.cs` (`public sealed class : IArchivalProvider` over `IBlobStore` of #1239: object name from `ArchivalKeyBuilder`, the tenant partition and encryption decorators of #1239 apply, `CheckHealthAsync` is a probe built on the planned `IBlobStore` operations, because that contract (Put, Get, GetInfo, Delete, Exists, List) has no health method: it calls `ExistsAsync` on a reserved probe name under the default partition, where `Right(false)` is healthy and a `Left` is unhealthy) and `ArchivalHealthCheck.cs` (`EncinaHealthCheck` with `DefaultName` and static `Tags`, scoped resolution through `IServiceProvider.CreateScope()`, calls `CheckHealthAsync`).
2. **Modify** `ServiceCollectionExtensions.cs` (`AddBlobStoreArchival()` and the health check registration), `Encina.Marten.Archival.csproj` (`ProjectReference` to `Encina.Storage`), the manifest and `PublicAPI.Unshipped.txt` (through `mechanical-fixer`).
3. Tests: new `BlobStoreArchivalProviderTests.cs` (unit, with `FakeBlobStore` of `Encina.Testing.Fakes`), new `tests/Encina.IntegrationTests/Marten/Archival/BlobStoreArchivalProviderIntegrationTests.cs` (`[Collection("Cloud-Azurite")]` and `[Collection("Cloud-LocalStack")]` through the Azure Blob and S3 providers of #1239 on `AzuriteFixture` and `LocalStackFixture`), new `ArchivalHealthCheckTests.cs`, new `tests/Encina.GuardTests/Marten/Archival/BlobStoreArchivalGuardTests.cs` (constructor and argument checks of `BlobStoreArchivalProvider` and `ArchivalHealthCheck`, which reach their guard targets); edit the contract test (adds the blob provider) and the DI test.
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

1. Through `docs-writer`: `docs/features/event-archival-compaction.md` (when to archive, when to compact, the restore procedure, the cold-tier key, protected streams, what is not atomic), `src/Encina.Marten.Archival/README.md`, `docs/INVENTORY.md`, `ROADMAP.md` line for #327, and the ADR for Design Choices 1, 2, 6, 10 and 11 in `docs/architecture/adr/` (the number is assigned when the ADR pull request opens) with its `docs/architecture/adr/index.md` entry and INVENTORY row.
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
| A3 | 3 | 0 | 6 | 0 | 1 | 1 | 11 | ~1,250 |
| A4a | 3 (`IArchivalManager.cs`, `MartenArchivalManager.cs`, `ArchivalStartupValidator.cs`) | 2 (`ServiceCollectionExtensions.cs`, csproj) | 4 (`MartenArchivalManagerTests`, `ArchivalStartupValidatorTests`, `ArchivalGuardTests`, `MartenArchivalIntegrationTests`) | 1 (DI test) | 1 | 1 | 12 | ~900 |
| A4b | 2 (`ArchivalBackgroundService.cs`, `ArchivalCandidateQuery.cs`) | 2 (`ServiceCollectionExtensions.cs`, csproj) | 2 (`ArchivalBackgroundServiceTests`, `ArchivalBackgroundServiceIntegrationTests`) | 2 (`ArchivalGuardTests`, DI test) | 1 | 1 | 10 | ~700 |
| A5a | 4 (`ArchivedStreamGuard.cs`, `ArchivedStreamGuardStartupCheck.cs`, `Encina.Marten/AggregateRepositoryDecoration.cs`, `Encina.Marten/IAggregateRepositoryDecorator.cs`) | 1 (`ServiceCollectionExtensions.cs`) | 4 (`ArchivedStreamGuardTests`, `ArchivedStreamGuardStartupCheckTests`, `ArchivedStreamGuardGuardTests`, `ArchivedStreamGuardIntegrationTests`) | 1 (DI test) | 2 (`Encina.Marten.Archival.json`, `Encina.Marten.json`) | 1 | 13 | ~800 |
| A4c | 1 (`StreamRetirementSql.cs`) | 2 (`IArchivalManager.cs`, `MartenArchivalManager.cs`) | 2 (`StreamRetirementIntegrationTests`, `ArchivalRestoreIntegrationTests`) | 1 (`MartenArchivalManagerTests`) | 1 | 1 | 8 | ~800 |
| A5b | 2 (`StreamCompactor.cs`, `CompactionStartupValidator.cs`) | 1 (`ServiceCollectionExtensions.cs`) | 5 (`StreamCompactorTests`, `CompactionStartupValidatorTests`, `CompactionGuardTests`, `CompactionIntegrationTests`, `CompactionStatePropertyTests`) | 1 (DI test) | 1 | 1 | 11 | ~900 |
| A6 | 2 | 6 (`EventIdRanges.cs`, `PublicAPI.Unshipped.txt` of `Encina`, OpenTelemetry registration, manager, service, compactor) | 1 | 1 (`EncinaEventIdAllocationTests.cs`) | 1 (`Encina.Marten.Archival.json`; `Encina.json` only if a row is added, its target stays unit 95) | 1 (registry) | 12 | ~900 |
| A7 | 2 | 2 | 4 | 2 (contract, DI) | 1 | 1 | 12 | ~1,000 |
| A8 | 0 | 0 | 0 | 0 | 0 | 7 (guide, README, INVENTORY, ROADMAP, ADR, ADR index entry, fragment) | 7 | ~550 |
| **Total** | **26** | **16** | **33** | **14** | **11** | **19** | **119** | **~8,850** |

Column check: 26 + 16 + 33 + 14 + 11 + 19 = 119 = 10 + 13 + 11 + 12 + 10 + 13 + 8 + 11 + 12 + 12 + 7 (A1, A2, A3, A4a, A4b, A5a, A4c, A5b, A6, A7, A8); lines 150 + 900 + 1,250 + 900 + 700 + 800 + 800 + 900 + 900 + 1,000 + 550 = 8,850. The A4c count is the retirement component `StreamRetirementSql.cs` (one new src file), the two manager files it edits, two integration test files, the edited manager test, the manifest and `PublicAPI.Unshipped.txt`. Interface changes: none to existing interfaces (`IAggregateRepository` is decorated, not changed), so there are no implementers or test doubles to update; `IArchivalProvider` has two implementers in this plan (file system, blob store) and no fake of its own; `new FileSystemArchivalProvider(` and `new MartenArchivalManager(` sites exist only in the plan's own tests. `Encina.Marten` gains one new file under Design Choice 11 A (`IAggregateRepositoryDecorator<T>`) and no existing constructor changes; `MartenAggregateRepository<T>` and `SnapshotAwareAggregateRepository<T>` are not edited here (the interface is implemented by the guards, and #328 and #697 add it to their own decorators). The orchestrator recounts with a grep on the branch when it writes each brief.

Per-file coverage targets (percent of coverable lines; the baseline of existing files is read from `.github/coverage-manifest/*.json` on `origin/main` `e6d03e23d` and a target is never lowered; the new rows are added in the pull request that creates the file and the PR reports the measured per-file coverage against these; guard tests reach constructor and argument checks only, so guard targets are 15 to 30, chosen for that reason and not measured):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Archival/IArchivalProvider.cs`, `IArchivalManager.cs` | 0 | 0 | 0 | 0 | 0 | Interfaces with no executable code; behavior is covered through the implementations |
| `Archival/ArchivalModels.cs` | 80 | 30 | 0 | 0 | 0 | Positional records execute no code for the other three; only `ArchivedEvent` has a compact constructor with null checks (reached by `ArchivedEventGuardTests`), so the guard target is modest; property access by unit |
| `Archival/ArchivalOptions.cs`, `CompactionOptions.cs` | 95 | 0 | 0 | 0 | 0 | Table-driven range and default checks; no reference-type parameter validated |
| `Archival/ArchivalErrorCodes.cs` | 0 | 0 | 0 | 0 | 0 | Constants only; exercised through every failure test |
| `Archival/ArchivalKeyBuilder.cs` | 95 | 0 | 0 | 90 | 0 | Pure encoding branches (unit) plus the injectivity and round-trip invariants (property) |
| `Archival/FileSystemArchivalProvider.cs` | 90 | 20 | 70 | 60 | 0 | Real temporary directory in unit tests; guard covers constructor and argument checks; contract runs the shared assertions; property runs the round trip |
| `Archival/MartenArchivalManager.cs` | 85 | 20 | 0 | 0 | 75 | Failure ordering and gate branches by unit with a substituted store; integration drives archive and restore on real Marten |
| `Archival/ArchivalBackgroundService.cs` | 90 | 15 | 0 | 0 | 40 | Loop, lock outcomes and the per-iteration catch with a fake clock; integration reaches one real tick |
| `Archival/ArchivalCandidateQuery.cs` | 50 | 0 | 0 | 0 | 80 | The Marten LINQ runs only against a real store (integration); unit covers the protected-type filter |
| `Archival/StreamCompactor.cs` | 85 | 20 | 0 | 70 | 75 | Branches by unit; the state-equality invariant by property; the real delete by integration |
| `Archival/ArchivedStreamGuard.cs` | 95 | 25 | 0 | 0 | 60 | Small decorator, every branch by unit (A5a); one integration case on a real archived stream with a stale snapshot |
| `Archival/CompactionStartupValidator.cs` | 90 | 0 | 0 | 0 | 0 | Validation branches by `CompactionStartupValidatorTests` (A5b); no guard test: it validates options and the service provider, no reference parameter is checked |
| `Archival/ArchivalStartupValidator.cs` | 90 | 0 | 0 | 0 | 0 | Validation branches by `ArchivalStartupValidatorTests` (A4a); same reason for no guard target |
| `Archival/ArchivedStreamGuardStartupCheck.cs` | 90 | 0 | 0 | 0 | 0 | Bypass, missing guard, factory descriptor and chain-walk branches by `ArchivedStreamGuardStartupCheckTests` (A5a); it takes the service provider and options only, so guard tests cannot reach more |
| `Encina.Marten/AggregateRepositoryDecoration.cs` (new, `Encina.Marten.json`) | 90 | 15 | 0 | 0 | 0 | Shared static helper (descriptor removal, factory build, marker registry) in `Encina.Marten` so #328 and #697 can use it; branches by the DI test and the startup check tests; guard target 15 because the null `IServiceCollection` argument is reachable through `ArchivedStreamGuardGuardTests` |
| `Encina.Marten/IAggregateRepositoryDecorator.cs` (new, `Encina.Marten.json`) | 0 | 0 | 0 | 0 | 0 | One interface property, no executable code; exercised through the guard and the startup check |
| `Archival/StreamRetirementSql.cs` | 40 | 15 | 0 | 0 | 85 | The SQL runs only against a real PostgreSQL (integration: retirement, forced interleaving, ciphertext-preserving export and import); unit covers the statement builders and the parameter handling; guard covers the constructor and argument checks |
| `Archival/FileSystemArchivalOptions.cs` | 90 | 0 | 0 | 0 | 0 | One `RootPath` property and its validation by `FileSystemArchivalProviderTests` (A3); no reference parameter is validated, so no guard target |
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
You are implementing issue #327 - event archival and stream compaction for Encina.Marten - in eleven small pull requests
(A1, A2, A3, A4a, A4b, A5a, A4c, A5b, A6, A7, A8), in this order. Plan: docs/plans/event-archival-compaction-implementation-plan-327.md.

PROJECT CONTEXT:
- Encina .NET 10 / C# 14, pre-1.0, no [Obsolete], no compatibility layers. Edit with Edit/Write only; PublicAPI lines, manifests and
  changelog through mechanical-fixer; the guide, README and ADR through docs-writer.
- Marten 9.38.0 on PostgreSQL (ADR-027, Marten only). The new package is Encina.Marten.Archival; Encina.Marten gains only IAggregateRepositoryDecorator<T> (A5a, Design Choice 11 A).
- Do not implement stream splitting or a Google Cloud Storage tier (see the plan's Design Choice 7 and Summary).

IMPLEMENTATION OVERVIEW:
1. A1 package skeleton and the compaction probe; A2 contracts, options, error codes, tenant-qualified key.
2. A3 FileSystemArchivalProvider and registration; A4a IArchivalManager and MartenArchivalManager (copy, verify, lock, audit; deletes nothing); A4b ArchivalBackgroundService and ArchivalCandidateQuery.
3. A5a ArchivedStreamGuard and its startup check (before any retirement); A4c retirement, marker and restore; A5b compaction; A6 diagnostics, ArchivalLog, EventId range 12600-12649 (ids 12600-12611).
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
| `IDistributedLockProvider` with the ADR-052 `Either` shape | #2667 open | A4a targets the shape on main when it starts and follows #2667 |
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

1. Link this plan from #327 and ask the maintainer to answer Design Choices 1 to 7, 10 and 11 when work starts; the issue's D1 to D3 are Design Choices 1 to 3, and Design Choices 4 to 7, 10 and 11 are this plan's own Dilemmas (6 and 10 are answered together with the A1 probe result; 11 is shared with #328 and #697, so its answer is one answer for the three plans).
2. Implement A1, A2, A3, A4a, A4b, A5a, A4c, A5b, A6 in order (A7 after #1239's storage pull requests, A8 last); A5a precedes A4c so no stream is retired before the guard exists.
3. Maintainer action: amend the issue's package list (`Encina.Archival.Azure` and `Encina.Archival.AWS`, `options.Archival.*` on `AddEncinaMarten`) to the outcome of Design Choices 4 and 5 and drop the `Encina.EventStoreDB` entry (ADR-027); this plan never comments on an issue.
