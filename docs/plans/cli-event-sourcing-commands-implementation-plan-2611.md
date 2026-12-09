# Implementation Plan: `Encina.Cli` event sourcing commands (`projections rebuild`, `stream show`)

> **Issue**: [#2611](https://github.com/dlrivada/Encina/issues/2611) (parent EPIC [#2614](https://github.com/dlrivada/Encina/issues/2614))
> **Type**: Feature
> **Complexity**: Medium (5 PRs, no new package)
> **Estimated Scope**: about 2,700 changed lines (about 900 production, 1,800 tests and docs)
> **Decided by**: [ADR-058](../architecture/adr/058-encina-cli-command-architecture.md) (D2, D6, D7, D8, D10, D13 to D19, D27, D32)
> **Depends on**: #2983 (command host and contract; its plan is merged on `main`, cited here as "the #2983 contract"; only its Dilemmas are pending the maintainer)
> **Related**: #329 plan (local event stream explorer, on `main`), #324 plan (blue-green projection rebuild, on `main`), #2972 (administration surface)
> **Code read**: `origin/main` at `87acef00d`

---

## Summary

Two commands for Marten, the primary event store (`AGENTS.md` section 5), contributed by `Encina.Marten` itself:

| Command | `CommandName` segments | Contract interface | Notes |
|---|---|---|---|
| `encina projections rebuild <name>` | `["projections","rebuild"]` | `IEncinaMutatingCommand` | Dry-run by default; resolves `<name>` to a read model type and calls `IProjectionManager.RebuildAsync<TReadModel>` |
| `encina stream show <id>` | `["stream","show"]` | `IEncinaQueryCommand` | Metadata of the events of one stream; no payload by default |

The issue body writes names as `("rebuild", "projections")`; the #2983 contract (`CommandName(IReadOnlyList<string> Segments)`, group first) is used here. None of the contract types exist in `src/` today; `Encina.Cli` has only `new`, `generate` and `add`, uses `System.CommandLine` and references no Encina package.

**Provider category**: event sourcing (Marten primary; EventStoreDB is future, `AGENTS.md` section 5), not the 10-database rule. **Affected packages**: `Encina.Marten` (new references to `Encina.Cli.Abstractions` and `Encina.DistributedLock`), `Encina` (EventId range, PublicAPI).

### What the code says today (verified on `origin/main`)

| Fact | Where | Consequence |
|---|---|---|
| `IProjectionManager.RebuildAsync<TReadModel>(ct)` and `RebuildAsync<TReadModel>(RebuildOptions, ct)` are generic over `TReadModel : class, IReadModel`; no member takes a name | `src/Encina.Marten/Projections/IProjectionManager.cs:57,68` | The command resolves the name to a `Type` and invokes the generic method (cached `MakeGenericMethod`) |
| `ProjectionRegistry` is a sealed class (no interface) with `GetAllProjections()`; each `ProjectionRegistration` exposes `ProjectionType`, `ReadModelType`, `ProjectionName` | `Projections/ProjectionRegistry.cs:98,107` | Name resolution reads the registry |
| `ProjectionRegistration.ProjectionName` is `projectionType.Name` (CLR type name); `IProjection<T>.ProjectionName` is never read; `GetAllStatusesAsync` keys use the same registration name | `ProjectionRegistry.cs:~135`, `MartenProjectionManager.cs:347` | Choice 8: `<name>` is the registration name; two projections with the same simple name are ambiguous |
| `RebuildOptions.DeleteExisting` defaults to true: the rebuild is in place | `IProjectionManager.cs:153` | Dilemma D3 |
| `MartenProjectionManager` is a singleton holding `_statuses` in memory | `ServiceCollectionExtensions.cs:186` | A rebuild run in a command process is invisible to the status of a running application; the output says so |
| `IEventMetadataQuery` has no "list a stream by id" member; `EventQueryOptions.StreamId` only filters inside correlation and causation queries | `IEventMetadataQuery.cs:30`, `EventQueryOptions` | `stream show` needs a new reader (phase 2) |
| `EventWithMetadata` carries `Data` (the payload), `Headers` (including `TenantId`), ids, version, sequence, timestamp | `IEventMetadataQuery.cs:178` | A metadata-only view must not expose `Data` |
| `EventReadScope.SuppressDecryption()` makes reads return stored tokens without fetching subject keys | `src/Encina.Marten/EventReadScope.cs:25` | The metadata view reads under this scope; a payload view would not |
| `IDistributedLockProvider` is not used anywhere in `src/Encina.Marten*`; it lives in `src/Encina.DistributedLock/` | `grep` | Dilemma D5; the #324 plan adds the same reference |
| Encina.Marten does not use Marten multi-tenancy; `TenantId` is only copied into event headers (`EventMetadataOptions.CaptureTenantId`) | `EventMetadataEnrichmentService.cs:101` | Dilemmas D6 and D7 |
| No integration test rebuilds a projection against PostgreSQL | `tests/Encina.IntegrationTests` | Phase 4 adds the first one |

### Rules already settled (not asked again)

| Rule | Source |
|---|---|
| In-app execution as a child process in command mode; processors and hosted services do not run | ADR-058 D2, D6 |
| Module contributes commands from its own `AddEncina*`; only registered modules contribute | ADR-058 D7, D8 |
| Mutating commands: dry-run by default, explicit confirmation; audit written ahead and awaited | ADR-058 D10, D15 to D17 |
| Fail closed on a missing tenant or principal | ADR-058 D13, `AGENTS.md` section 3 |
| Error rendering: code only, never `EncinaError.Message` | `AGENTS.md` section 3 |
| `AllowRemote` defaults to false | maintainer decision D7 on #2972 |
| Store: Marten only | `AGENTS.md` section 5, ADR-027 |
| Foreground execution: the command process ends with the command, so the rebuild is awaited | ADR-058 D2, D6 |

### Error codes (all new, `ErrorCategory` per ADR-062)

| Code | Category | When |
|---|---|---|
| `cli.marten.projection_not_found` | `Internal` | No registered projection has that name: a projection is a configuration and topology entry, which ADR-062 R1 classes `Internal` (`NotFound` is for a runtime entity addressed by a caller id) |
| `cli.marten.projection_ambiguous` | `Conflict` | Two registrations share the simple type name |
| `cli.marten.projection_has_no_events` | `Conflict` | The projection handles no event type, so a rebuild would only empty its read model |
| `cli.marten.lock_required` | `Internal` | Dilemma D5 option (a): no `IDistributedLockProvider` registered, a missing registration (a configuration fault, not a missing request input; no `FailedPrecondition` before #3420, ADR-062) |
| `cli.marten.lock_unavailable` | `Conflict` | Another rebuild holds the lock |
| `cli.marten.stream_not_found` | `NotFound` | The stream has no events |
| `cli.marten.stream_tenant_denied` | `Forbidden` | Dilemma D6: a stream whose events carry another or no tenant |
| `cli.marten.stream_id_invalid` | `Validation` | The id is neither a GUID nor an accepted string key |

Projection errors of Marten (`ProjectionErrorCodes`) pass through; a `Left` is rendered by the host as its code.

---

## Design Choices

Choices 1 to 5 are the issue's Dilemmas D1 to D5 (same numbers); 6 and 7 are Dilemmas raised by this plan; 8 to 12 are Settled or Trivial. The phases are written for the recommended options. Every Dilemma is answered by the maintainer when work starts.

<details>
<summary><strong>1. (D1) The `projections` group shared with the #329 plan</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| A) The #329 plan renames its local group | This issue keeps `projections rebuild`; in-app operations are primary | A change to a merged plan |
| B) This issue uses another group name | The #329 plan is unchanged | Two groups for one subject |
| C) `projections status` becomes an in-app command in the same group | One group behind the application's gates | Changes #329 choice 1 (it reads the store directly) |
| **D) Forwarding is decided per full command name** | Both keep their names | One group name has local and in-app commands; the #2983 plan recommends exactly this (its choice 21, option C) |

### Chosen Option: **D (recommended, pending the maintainer)**

### Rationale

- D is the recommendation of the #2983 plan, whose forwarder reserves exact local paths and forwards `projections rebuild`; it wins when both commands are wanted under one name. A wins when in-app operations should be the only path, B when #329 must stay as merged, C when no direct store access is wanted at all. The answer is recorded in both plans and in the #2983 plan (choice 21).

**Class:** Dilemma

</details>

<details>
<summary><strong>2. (D2) `stream show` against the local `events` commands of #329</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Keep both: `events` for development with store credentials, `stream show` for audited in-app access** | Two audiences served; #329 unchanged | Two ways to read a stream; two reader types (the public `IEventStreamMetadataReader` here, the internal `IEventStreamReader` of the #329 plan in `Encina.Cli`, named differently on purpose) |
| B) Drop `stream show` in favour of #329 | One command | No application audit or tenant gate |
| C) Make the #329 commands in-app and drop direct access | One audited path | Needs the application's configuration; rewrites #329 |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when developers need quick local access and operators need audited access. B wins for a small team without operators. C wins when a store credential on a workstation is unacceptable.

**Class:** Dilemma

</details>

<details>
<summary><strong>3. (D3) Which rebuild `projections rebuild` runs</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The in-place `IProjectionManager.RebuildAsync`** | Exists today; no dependency | The read model is incomplete during the rebuild (`DeleteExisting` is true by default) |
| B) The blue-green `IProjectionRebuildManager` of the #324 plan | No downtime | Depends on #324, which is only a plan |
| C) Both, selected by an option | Operator choice | Larger command; the B path cannot be tested until #324 lands |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins now; B or C win once #324 lands (the #324 plan defers its CLI command to this issue, so a follow-up adds `--blue-green`). The dry-run plan prints the projection name, the read model type, `DeleteExisting` (true: the read model is emptied before the replay) and the number of event types the projection handles, so the operator sees that the read model is rebuilt in place. The command is not marked `Irreversible`: a projection is derived from the events and a rebuild is repeatable by design; a read model with no event source would be emptied for good, which is why a projection that handles no event type is refused (`cli.marten.projection_has_no_events`). If the maintainer prefers `Irreversible = true` for every rebuild, that is a descriptor change only.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. (D4) What `stream show` prints per event</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Metadata only: event type, version, sequence, timestamp, event id, correlation and causation ids, tenant** | No body in output (the #2983 rule); never reads decrypted data | Weak for incident debugging |
| B) Payload on an explicit option, recorded in the read audit | Strong for debugging | Needs an exception to the no-body rule (a `Sensitive` `CommandDocument` written to `--out`); crypto-shredded fields show a placeholder; decrypted personal data lands in a file |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins by default. B wins when an operator must see why a projection failed. Under A the reader runs inside `EventReadScope.SuppressDecryption()`, so no subject key is fetched; under B the command marks the document `ReadsPersonalData` and writes read audit.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. (D5) `projections rebuild` when no `IDistributedLockProvider` is registered</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Refuse (fail closed): `cli.marten.lock_required`** | Safe with several nodes; same key `projection-rebuild:{name}` as the #324 plan, so both rebuild kinds exclude each other | A single-node development setup must register `Encina.DistributedLock.InMemory` |
| B) Proceed with a logged warning | Wins for a single node and development | Two concurrent rebuilds can corrupt a read model |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins with several nodes (the reference application may run more than one); B wins for development. The lock is held for the whole rebuild; `IDistributedLockProvider` has `ExtendAsync` (`IDistributedLockProvider.cs:121`) and the command renews it on a timer that never throws (`AGENTS.md` section 3). The #324 plan decides its own rule for blue-green.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. (D6) Tenant gate of `stream show`</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Tenant` when multi-tenancy is registered: deny a stream whose first event (`GetStreamTenantAsync`, independent of the page) or any buffered entry of the returned page carries another tenant or no `TenantId` header (fail closed, no row emitted); `None` when multi-tenancy is not registered** | Fail closed; no cross-tenant read | Streams created before multi-tenancy was enabled are unreadable through the command |
| B) Always `Tenant` | Uniform | Requires `--tenant` where the application has none |
| C) Always `None` | Simplest | Any permitted operator reads any tenant's stream |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins when the application mixes tenanted and untenanted deployments (the descriptor factory decides from the registrations); B wins for a library that is always tenanted; C wins for a single-tenant tool. The header check compares the whole tenant string ordinally; the reserved segment `default` is not a tenant id.

**Class:** Dilemma

</details>

<details>
<summary><strong>7. (D7) Tenancy of `projections rebuild`</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Platform` when multi-tenancy is registered (platform permission and `--reason`), `None` otherwise** | A rebuild rewrites the read models of every tenant, so it needs the platform scope | An operator of one tenant cannot rebuild |
| B) `Tenant` | Smallest blast radius on paper | Projections have no tenant handling (no Marten tenancy is used), so the rebuild would still touch every tenant's data |
| C) Always `None` | Simplest | No platform permission for an all-tenant write |

### Chosen Option: **A (recommended, pending the maintainer)**

### Rationale

- A wins because the rebuild cannot be limited to one tenant today; B would be a false limit. C wins for single-tenant applications (A already degrades to `None` there).

**Class:** Dilemma

</details>

<details>
<summary><strong>8. What `<name>` of `projections rebuild` matches</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ProjectionRegistration.ProjectionName` (the projection class name)** | The name already shown by `GetAllStatusesAsync`; needs no instance | Two projections with the same simple name are ambiguous (`cli.marten.projection_ambiguous`) |
| B) `IProjection<T>.ProjectionName` | An author-chosen name | Never read today; needs an instance of each projection |

### Chosen Option: **A**

### Rationale

- Follows the existing key convention of the manager's status table; the plan does not change `ProjectionRegistry`.

**Class:** Trivial
**Settled by:** `src/Encina.Marten/Projections/MartenProjectionManager.cs:347` (status keyed by registration name); `ProjectionRegistry.cs` (`ProjectionName` = `projectionType.Name`)

</details>

<details>
<summary><strong>9. Where the commands live and register</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) In `Encina.Marten`, registered inside `AddEncinaMarten`** | Only applications with Marten registered get them | `Encina.Marten` references `Encina.Cli.Abstractions` (contract only, no command-line library) |
| B) In `Encina.Cli` | No Marten dependency in the library | The tool would load the application's Marten types; contradicts the in-app model |

### Chosen Option: **A**

### Rationale

- Only A is the module contribution of ADR-058 D7 and D8.

**Class:** Settled
**Settled by:** ADR-058 D7 and D8

</details>

<details>
<summary><strong>10. EventId placement</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) New range `CliEventSourcing` 70300-70349 in the Testing and tooling area** | Next free packed slot after #2983 (70100-70149) and the plans of #2608 to #2610 (70150-70299) | A new range to register |
| B) The existing `Marten` range 11350-11549 | No new range | Its extent is allocated by function; the commands belong to the CLI family |

### Chosen Option: **A**

### Rationale

- Re-check `docs/plans` and the open `docs/plan-*` heads before phase 1. Ids are packed from 70300 (70300 command started, 70301 refused by code, 70302 rebuild finished with count, 70303 lock renewal failed, 70304 stream read).

**Class:** Trivial
**Settled by:** `AGENTS.md` section 7

</details>

<details>
<summary><strong>11. Permission names</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One closed permission per command shaped like `CommandPermissions.PlatformOperator`: `encina.marten.projections.rebuild` and `encina.marten.stream.show`** | The contract requires a closed per-command value and rejects a blank one | None |
| B) One shared permission | Fewer values | The contract is per command |

### Chosen Option: **A**

### Rationale

- A worker does not invent the strings. (Pointer only: Dilemma D7 decides whether the rebuild additionally needs `CommandPermissions.PlatformOperator`; this row does not depend on it.)

**Class:** Trivial
**Settled by:** the #2983 plan, "The shared command contract" (closed per-command permission; `CommandPermissions.PlatformOperator`)

</details>

<details>
<summary><strong>12. Lock lease and renewal of the rebuild</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `MartenCliOptions.RebuildLockLease` (public option), the lock taken with that lease, renewed at half the lease through `ExtendAsync`; a failed renewal cancels the rebuild** | A held lock never outlives a dead process; a lost lock stops the work (fail closed) | The default is 5 minutes (renewed every 2.5 minutes), part of the public option and stated in the README |
| B) A fixed long lease, no renewal | Simplest | A crashed command blocks rebuilds for the whole lease |

### Chosen Option: **A**

### Rationale

- The provider contract offers a lease on acquire and an extension (`IDistributedLockProvider.cs:77-121`); the timer callback never throws (`AGENTS.md` section 3). The key `projection-rebuild:{name}` is shared with the #324 plan on purpose, so a command rebuild and a blue-green rebuild exclude each other.

**Class:** Trivial
**Settled by:** `src/Encina.DistributedLock/IDistributedLockProvider.cs:77` (acquire with expiry) and `:121` (`ExtendAsync`); `AGENTS.md` section 3 (timer callbacks never throw)

</details>

---

## Implementation Phases

Five pull requests, in order: 1, 2, 3, 4, 5. PR 3 (and the running of the commands) needs #2983 phases 1 and 2 merged; PRs 1 and 2 do not (the reader has no contract dependency and can merge before the contract). Running the commands needs #2983 phases 7a and 7c. Command classes are `internal sealed`; the reader types and `MartenCliOptions` are public. The test projects already reference `Encina.Marten`, so `Encina.Cli.Abstractions` reaches them transitively and no test csproj is edited. Existing `Encina.Marten` files that PRs edit (`ServiceCollectionExtensions.cs`, `Encina.Marten.csproj`) keep their manifest targets (package: unit 38, guard 7, contract 8, integration 65; the file has no row of its own, so the package target applies) and nothing is lowered.

### Phase 1: EventId range (PR 1)

> **Size**: 3 files, about 60 lines. The merge order of the first PR of the five CLI plans is in Prerequisites.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina/Diagnostics/EventIdRanges.cs` (`CliEventSourcing = (70300, 70349)`), `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md` (through `docs-writer`). The `AssemblyRanges` entry (`Encina.Marten` also maps the new range) is added in PR 3 with the first `[LoggerMessage]`, because `AssemblyRanges_HasNoStaleEntries` fails for a mapped range without EventIds.
2. No per-file target change; `EventIdRanges.cs` keeps its manifest entry in `Encina.json` (unit 95).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina, issue #2611, plan docs/plans/cli-event-sourcing-commands-implementation-plan-2611.md, choice 10.
TASK: Register EventIdRanges.CliEventSourcing 70300-70349 following the AGENTS.md section 7 workflow.
KEY RULES: re-check claims in docs/plans and open docs/plan-* heads first; PublicAPI and registry rows through mechanical-fixer and docs-writer; run the allocation and registry-agreement tests.
REFERENCE FILES: src/Encina/Diagnostics/EventIdRanges.cs; docs/engineering/eventid-block-registry.md.
```

</details>

### Phase 2: Stream reader (PR 2)

> **Size**: 12 files (4 sources, registration edit, PublicAPI, manifest, 4 test classes, changelog), about 750 lines. No contract dependency: it can merge before #2983. The name `IEventStreamMetadataReader` differs on purpose from the internal `IEventStreamReader` of the #329 plan (`Encina.Cli`, a different shape: list, show, stats); the relation is recorded in Dilemma D2.

<details>
<summary><strong>Tasks</strong></summary>

1. `src/Encina.Marten/Streams/IEventStreamMetadataReader.cs` (public: `ValueTask<Either<EncinaError, EventStreamPage>> ReadAsync(string streamId, EventStreamQuery query, CancellationToken ct)` and `ValueTask<Either<EncinaError, string?>> GetStreamTenantAsync(string streamId, CancellationToken ct)`, which returns the `TenantId` header of the first event (version 1), independent of any page), `Streams/EventStreamEntry.cs` (public records `EventStreamEntry(long Version, long Sequence, string EventTypeName, DateTimeOffset Timestamp, Guid EventId, string? CorrelationId, string? CausationId, string? TenantId)`, `EventStreamPage`, `EventStreamQuery(int Skip, int Take)` with `Take` capped at 1000 like `MartenEventMetadataQuery` (the cap of `EventQueryOptions.Take`, `src/Encina.Marten/MartenEventMetadataQuery.cs:24`)), `Streams/MartenEventStreamMetadataReader.cs` (internal: opens a lightweight session, reads under `EventReadScope.SuppressDecryption()`, maps through `EventStreamEntryMapper`; never copies `Data`), `Streams/EventStreamEntryMapper.cs` (internal static, pure).
2. `ServiceCollectionExtensions.cs` (`AddEncinaMarten`: `TryAddScoped<IEventStreamMetadataReader, MartenEventStreamMetadataReader>()`), `PublicAPI.Unshipped.txt`, manifest `.github/coverage-manifest/Encina.Marten.json`.
3. Tests: `tests/Encina.UnitTests/Marten/Streams/EventStreamEntryMapperTests.cs` (headers present, absent, tenant missing, `Data` never mapped), `tests/Encina.GuardTests/Marten/Streams/EventStreamMetadataReaderGuardTests.cs` (null and blank stream id, negative skip, take out of range, null session factory), `tests/Encina.ContractTests/Marten/Streams/EventStreamMetadataReaderContractTests.cs` (the registered reader is resolvable under `ValidateOnBuild`), integration `tests/Encina.IntegrationTests/Infrastructure/Marten/Streams/MartenEventStreamMetadataReaderIntegrationTests.cs` (`[Collection(MartenCollection.Name)]`: unknown stream, paging, headers, crypto-shredded event returns metadata without a key fetch). Changelog fragment `changelog.d/2611-marten-event-stream-reader.added.md`.

| File | unit | guard | contract | integration | Justification |
|------|------|-------|----------|-------------|---------------|
| `Streams/IEventStreamMetadataReader.cs` | 0 | 0 | 0 | 0 | Interface with no executable code. |
| `Streams/EventStreamEntry.cs` | 80 | 40 | 0 | 0 | Records; guard by `EventStreamMetadataReaderGuardTests` (the checked query constructor); no non-BCL interface. |
| `Streams/MartenEventStreamMetadataReader.cs` | 0 | 30 | 40 | 80 | Marten's session cannot be mocked faithfully; `MartenEventStreamMetadataReaderIntegrationTests` drives it on PostgreSQL; unit is 0 for that reason; guard by `EventStreamMetadataReaderGuardTests` (constructor and argument checks); contract by `EventStreamMetadataReaderContractTests`. |
| `Streams/EventStreamEntryMapper.cs` | 95 | 25 | 0 | 0 | Pure mapping; guard by `EventStreamMetadataReaderGuardTests` (null events). |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Encina, issue #2611, plan phase 2, choice 4 (option A).
TASK: Add a metadata-only event stream reader to Encina.Marten with unit, guard, contract and integration tests.
KEY RULES: never expose EventWithMetadata.Data or any payload; read under EventReadScope.SuppressDecryption(); Either, CancellationToken; XML docs; PublicAPI and manifest through mechanical-fixer; shared [Collection] fixture; CRAP <= 10; at most 15 files.
REFERENCE FILES: src/Encina.Marten/IEventMetadataQuery.cs; src/Encina.Marten/EventReadScope.cs; src/Encina.Marten/MartenEventMetadataQuery.cs; tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs.
```

</details>

### Phase 3: The two commands (PR 3)

> **Size**: 15 files (csproj, 5 sources, registration edit, PublicAPI, manifest, `EncinaEventIdAllocationTests.cs` edit, 4 test classes, changelog), about 1,300 lines. The five sources are the two commands, the descriptors file (which also holds `MartenCliOptions`), the errors and the log messages; no test csproj is edited (transitive reference).

<details>
<summary><strong>Tasks</strong></summary>

1. `Encina.Marten.csproj`: references to `Encina.Cli.Abstractions` and `Encina.DistributedLock` (the #324 plan adds the same reference; whichever lands second drops the duplicate line).
2. `Cli/StreamShowCommand.cs` (query; the tenant gate of choice 6 decides from `IEventStreamMetadataReader.GetStreamTenantAsync` (the first event, independent of the page) and then checks every entry of the page, buffered, **before any row is emitted**: one entry with another or no tenant denies the whole command with `cli.marten.stream_tenant_denied`; rows: version, sequence, event type, timestamp, ids), `Cli/ProjectionRebuildCommand.cs` (mutating; `PlanAsync` resolves the name (choice 8), prints `DeleteExisting` (true: the read model is emptied before the replay) and the number of event types the projection handles, refuses a projection that handles none with `cli.marten.projection_has_no_events`, returns `AffectedCount = 1`, `AffectedIds = [name]`; `ExecuteAsync` takes the lock `projection-rebuild:{name}` (choice 5) with the lease and renewal of choice 12, runs `RebuildAsync` through a cached generic delegate with `RebuildOptions` defaults, renews the lock on a `TimeProvider` timer whose callback never throws and whose failure cancels the rebuild, returns the processed event count), `Cli/MartenCliDescriptors.cs` (internal descriptors for both commands: `Module = "Encina.Marten"`, closed permissions `encina.marten.projections.rebuild` and `encina.marten.stream.show` (choice 11), tenancy factories of choices 6 and 7, `Category = CommandCategories.EventSourcing`; and the public `MartenCliOptions` with `RebuildLockLease`), `Cli/MartenCliErrors.cs`, `Diagnostics/MartenCliLogMessages.cs` (70300 to 70304).
3. `ServiceCollectionExtensions.cs` (`AddEncinaMarten`: both `AddEncinaCommand<T>` calls and `MartenCliOptions`), `PublicAPI.Unshipped.txt` (`MartenCliOptions` members), manifest, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`AssemblyRanges`: `Encina.Marten` also maps `CliEventSourcing`).
4. Tests: `tests/Encina.UnitTests/Marten/Cli/StreamShowCommandTests.cs` (including a stream whose first event has tenant A and a later event tenant B or none: denied with no rows), `ProjectionRebuildCommandTests.cs` (NSubstitute `IProjectionManager` and `IDistributedLockProvider`; fake clock for renewal; renewal failure cancels), `tests/Encina.GuardTests/Marten/Cli/MartenCliGuardTests.cs`, `tests/Encina.ContractTests/Marten/Cli/MartenCommandContractTests.cs` (registration with `EnableEncinaCommands` under `ValidateOnBuild` and `ValidateScopes`; descriptors). Changelog fragment `changelog.d/2611-marten-cli-commands.added.md`.

| File | unit | guard | contract | Justification |
|------|------|-------|----------|---------------|
| `Cli/StreamShowCommand.cs` | 90 | 25 | 40 | Tenant allow, deny, mixed tenants, header missing, empty stream; guard by `MartenCliGuardTests` (null invocation, null reader). |
| `Cli/ProjectionRebuildCommand.cs` | 85 | 25 | 40 | Not found, ambiguous, no handled events, lock refused, lock contention, renewal failure, success; the reflection call is a cached delegate tested with a fake manager; guard by `MartenCliGuardTests` (null invocation, null plan, null services). |
| `Cli/MartenCliDescriptors.cs` | 90 | 20 | 40 | Factories evaluated with and without multi-tenancy registered; the options class holds a plain property; guard by `MartenCliGuardTests` (null options, non-positive lease). |
| `Cli/MartenCliErrors.cs` | 90 | 30 | 0 | Internal factories, no interface; guard by `MartenCliGuardTests` (blank values). |
| `Diagnostics/MartenCliLogMessages.cs` | 70 | 20 | 0 | Source-generated; EventIds asserted; guard by `MartenCliGuardTests` (null logger). |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Encina, issue #2611, plan phase 3, choices 1 to 9; phase 2 merged; #2983 phases 1 and 2 merged.
TASK: Add stream show and projections rebuild to Encina.Marten with their descriptors, registration and tests.
KEY RULES: apply the maintainer's answers first; error codes only in output and logs; fail closed on tenant and lock; the renewal timer callback never throws; TimeProvider; no IServiceProvider injected into singletons (resolve the scoped lock provider inside the command); CRAP <= 10; at most 15 files and 1500 lines.
REFERENCE FILES: src/Encina.Marten/Projections/IProjectionManager.cs; Projections/ProjectionRegistry.cs; src/Encina.DistributedLock/IDistributedLockProvider.cs; the #2983 plan section "The shared command contract".
```

</details>

### Phase 4: Real PostgreSQL tests (PR 4)

> **Size**: 4 files, about 450 lines. Tests only.

<details>
<summary><strong>Tasks</strong></summary>

1. `tests/Encina.IntegrationTests/Infrastructure/Marten/Projections/ProjectionRebuildCommandIntegrationTests.cs` (the first integration rebuild test: append events, corrupt the read model, run the command, assert the read model equals the replay; lock contention with `InMemoryDistributedLockProvider`), `tests/Encina.IntegrationTests/Infrastructure/Marten/Streams/StreamShowCommandIntegrationTests.cs` (tenant header match, mismatch, absent), both under `[Collection(MartenCollection.Name)]`.
2. `tests/Encina.PropertyTests/Marten/Cli/ProjectionRebuildProperties.cs` (rebuilding twice gives the same read model for any generated event sequence; this is the "rebuild ordering" case of the issue's conditional property row).
3. The manifest gains integration targets for the two commands.

| File | integration | property | Justification |
|------|-------------|----------|---------------|
| `Cli/ProjectionRebuildCommand.cs` | 75 | 40 | The integration test runs the real manager on PostgreSQL; the property test proves idempotence through the same class. |
| `Cli/StreamShowCommand.cs` | 75 | 0 | Integration only (named: `StreamShowCommandIntegrationTests.*`); no invariant that a generator adds value to. |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Encina, issue #2611, plan phase 4; PR 3 merged.
TASK: Add PostgreSQL integration tests and the FsCheck idempotence property for the two commands.
KEY RULES: shared [Collection] fixture, never IClassFixture; ClearAllDataAsync in InitializeAsync; tests execute real command code; Encina.Testing.Shouldly assertions.
REFERENCE FILES: tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/MartenFixture.cs; tests/Encina.UnitTests/Marten/Projections/MartenProjectionManagerTests.cs.
```

</details>

### Phase 5: Documentation (PR 5)

> **Size**: about 5 files, about 350 lines.

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: `docs/features/cli-event-sourcing-commands.md` (both commands, the in-place rebuild warning, the lock rule, what `stream show` never prints), `src/Encina.Marten/README.md`, `docs/INVENTORY.md`.
2. Load and benchmark justification `.md` files (one-shot operator commands). Verify the build with zero warnings and every flag at its target.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: Encina, issue #2611, plan phase 5; PRs 1 to 4 merged.
TASK: Document the two commands for operators.
KEY RULES: one Diataxis quadrant per page; identifiers verified in src/; no hand-typed coverage figures.
REFERENCE FILES: this plan; ADR-058; .claude/skills/encina-docs/SKILL.md.
```

</details>

---

## Research

### Standards and specifications

| Standard | Relevance |
|----------|-----------|
| GDPR Art. 5(1)(f), 17, 32 | No payload in output; crypto-shredded data stays unreadable |
| Marten projection rebuild and `projections` commands | The behaviour users expect |
| ADR-052 (distributed locks), ADR-054 (telemetry tags) | Lock rule; tenant tag only when multi-tenancy is on |

### Existing infrastructure to leverage

| Component | Location | Use |
|-----------|----------|-----|
| `IProjectionManager`, `RebuildOptions`, `ProjectionRegistry` | `src/Encina.Marten/Projections/` | Rebuild |
| `EventReadScope`, `EventWithMetadata` | `src/Encina.Marten/` | Metadata-only reads |
| `IDistributedLockProvider` | `src/Encina.DistributedLock/` | Rebuild lock |
| `MartenFixture`, `MartenCollection` | `tests/Encina.IntegrationTests/Infrastructure/Marten/Fixtures/` | Integration tests |
| Command contract and host | #2983 plan (merged; its Dilemmas pending) | Registration, gates, audit |

### Event ID allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Marten` (`CliEventSourcing`, new) | 70300-70349 | Registered in phase 1, ids packed from 70300 |

### Estimated file count

| Category | Files |
|----------|-------|
| Production source, new | 9 |
| Production source, edited | 4 |
| PublicAPI, manifests | 5 |
| Tests | 12 |
| Documentation and changelog | 8 |

---

## Combined AI Agent Prompts

<details>
<summary><strong>All phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10, C# 14, nullable, pre-1.0, Either-based errors. Issue #2611 adds projections rebuild and stream show to Encina.Marten on the #2983 command contract.
IMPLEMENTATION OVERVIEW: 1 EventId range 70300-70349; 2 metadata-only IEventStreamMetadataReader; 3 the two commands with descriptors and registration; 4 PostgreSQL integration and property tests; 5 documentation.
KEY PATTERNS: apply the maintainer's answers first; rebuild is dry-run by default, locked, in place; stream show never prints a payload and never fetches subject keys; fail closed on tenant and lock; codes only in output and logs; each PR at most 15 files and 1500 lines with its own tests; PublicAPI, manifests and changelog through mechanical-fixer, documentation through docs-writer.
REFERENCE FILES: docs/plans/cli-event-sourcing-commands-implementation-plan-2611.md; src/Encina.Marten/; docs/architecture/adr/058-encina-cli-command-architecture.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | Operator reads must be fresh. |
| 2 | OpenTelemetry | ✅ | The #2983 host owns span `encina.cli.command` and counter `encina.cli.command.executions`; the reader adds no meter; the tenant tag only when multi-tenancy is enabled (ADR-054 D4). |
| 3 | Structured Logging | ✅ | `MartenCliLogMessages`, EventIds 70300 to 70304; no payload, no `EncinaError.Message`. |
| 4 | Health Checks | ❌ N/A | No dependency owned. |
| 5 | Validation | ✅ | Stream id and projection name validated with the codes above on top of the host's schema. |
| 6 | Resilience | ✅ | Store calls honour the host's cancellation token; the lock renewal never throws. |
| 7 | Distributed Locks | ✅ | `projection-rebuild:{name}` (Dilemma D5). |
| 8 | Transactions | ❌ N/A | A rebuild is a projection operation, not a business transaction. |
| 9 | Idempotency | ❌ N/A | A rebuild is repeatable by design (property test of phase 4). |
| 10 | Multi-Tenancy | ✅ | Dilemmas D6 and D7; reserved tenant `default` refused by the host. |
| 11 | Module Isolation | ✅ | Commands exist only with `AddEncinaMarten` registered. |
| 12 | Audit Trail | ✅ | Host-written write-ahead operation audit for the rebuild; `stream show` writes read audit only if D4 option B is chosen. |

---

## Prerequisites & Dependencies

| Item | State | Effect |
|------|-------|--------|
| #2605 and ADR-058 | Closed, accepted | Architecture |
| #2983 | Open; plan merged, its Dilemmas pending | Phases 1 and 2 gate PR 3 (PRs 1 and 2 do not need it); its choice 21 is Dilemma D1 here |
| Merge order of the first PR of the five CLI plans (all edit `EventIdRanges.cs`, the `Encina` PublicAPI file and `eventid-block-registry.md`) | #2608, #2609, #2610, #2611, #2612 | The order of their slots (70150, 70200, 70250, 70300, 70350), so the registry stays packed; each later PR rebases on the earlier one's lines |
| #329 plan | On `main` | Local `events` and `projections status` groups (Dilemmas D1, D2) |
| #324 plan | On `main`, not implemented | Blue-green rebuild (Dilemma D3); the same `Encina.DistributedLock` reference |
| #3420 | Open | `FailedPrecondition` category not used until it lands |

**Risks**: `ProjectionRegistration.ProjectionName` collisions; the in-memory status of a running application does not see a command-process rebuild; reading streams created before tenancy was enabled (Dilemma D6).

## Next Steps

1. The maintainer answers the Dilemmas (choices 1 to 7) when work starts; the answer to choice 1 is recorded in the #2983 plan too.
2. Re-check the EventId claim before phase 1.
3. After #324 lands, open the `--blue-green` follow-up (Dilemma D3).
