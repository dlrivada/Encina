# Implementation Plan: `Encina.Messaging` application idempotency keys for scheduled messages, and an honest delivery guarantee

> **Issue**: [#148](https://github.com/dlrivada/Encina/issues/148)
> **Type**: Feature
> **Verified against**: origin/main `736681995` (2026-12-08); the repository targets `net11.0` (`Directory.Build.props`)
> **Complexity**: High (6 phases, a column on all 10 database providers, 14 pull requests)
> **Estimated Scope**: ~400-500 lines of production code + ~1,200-1,500 lines of tests
> **Prerequisites**: [#735](https://github.com/dlrivada/Encina/issues/735) (dispatch carries a key) and [#1222](https://github.com/dlrivada/Encina/issues/1222) (`ScheduleOptions`, key upsert), both planned, neither implemented

## Summary
### What "exactly-once" can mean (read first)
| Claim | Can Encina give it? | Why |
|-------|--------------------|-----|
| Exactly-once **delivery or execution** of a handler | No | A crash after the side effect and before the record is written redelivers the message |
| Exactly-once **effect** on data in the same database as the deduplication record | Yes, with conditions | The inbox processed mark commits in the business transaction (ADR-048): only for requests that run inside the Transaction pattern |
| The same, with **concurrent** redeliveries | Not today | ADR-048: concurrent redeliveries are not serialized; [#2401](https://github.com/dlrivada/Encina/issues/2401) |
| Exactly-once effect on an **external system** (payment, e-mail) | No | Encina can only pass a stable key to a provider that deduplicates by it |

### What the other plans already cover
- [#1222](https://github.com/dlrivada/Encina/issues/1222): `ScheduleKey` (upsert, cancel, reschedule by key). It stops a retried **scheduling call** from creating a second row.
- [#735](https://github.com/dlrivada/Encina/issues/735): every dispatch carries `"{Id}:{ScheduledAtUtc.Ticks}"` as `IRequestContext.IdempotencyKey`, a startup check, redispatch detection; at-least-once with consumer-side deduplication.
- [#124](https://github.com/dlrivada/Encina/issues/124) (plan open in PR #4925): inbox deduplication strategies. [#2401](https://github.com/dlrivada/Encina/issues/2401): atomic claim.

### What is left, and what this plan adds
Today `IScheduledMessage` has no idempotency key. #735's key identifies a **row's occurrence**, so two rows scheduled for the same business operation (`payment-{orderId}` scheduled by two paths) are two operations to every consumer. This plan adds an optional application-supplied `IdempotencyKey`, persisted on all 10 providers, that replaces the row identity in the dispatch key, and it makes the guarantee explicit. No processed-key store is added under the recommendations (Design Choice 1).

Affected packages: `Encina.Messaging`, the six ADO.NET and Dapper packages, `Encina.EntityFrameworkCore`, `Encina.MongoDB`, `Encina.Testing.Fakes`, `Encina.Testing.Bogus`, `Encina.Testing.FsCheck`, `Encina` (EventId range). Provider category: Database (10); Scheduling (built-in).

## Design Choices
<details>
<summary><strong>1. Where processed keys are recorded</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) Reuse the consumer-side records (inbox or cache idempotency), as the #735 plan proposes** | No new store on 10 providers; the processed mark can commit with the business effect | A handler not marked for deduplication can run twice |
| **B) A new `IProcessedIdempotencyKeyStore` checked by the scheduler** | Covers unmarked handlers | A new table and store on 10 providers; a record written before dispatch loses the message on a crash, one written after leaves the same window; it does not commit with the handler's transaction |
### Chosen Option: **A — reuse** (recommended, pending the maintainer)
### Rationale
- A wins when the handlers that matter are marked `IIdempotentRequest` or `IDistributedIdempotentRequest`. B wins when unmarked handlers must be protected against sequential redelivery. This is the #735 plan's Design Choice 1; one answer covers both. If B is chosen, this plan is revised before work starts.

**Class:** Dilemma
</details>
<details>
<summary><strong>2. What the application's key means</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) Execution time: the key replaces the row id in the dispatch key; both rows are stored and dispatched, the consumer deduplicates** | Protects against crash redelivery and double scheduling; no unique index | The second row runs through the scheduler and appears processed |
| **B) Scheduling time: a unique index rejects a second row with the same key** | No duplicate row | Overlaps #1222's `ScheduleKey`; does nothing about redelivery; needs a binary collation on the new column |
| **C) Both** | Covers both | Two meanings behind one property |
### Chosen Option: **A — execution time** (recommended, pending the maintainer)
### Rationale
- A wins against redelivery, which #1222 does not address. B wins when callers need a refusal at scheduling time. C wins only if one name must satisfy both of the issue's wordings ("rejected" and "same execution"). Design Choices 3, 6 and 9 to 13 concern the dispatch key and are moot under B.

**Class:** Dilemma
</details>
<details>
<summary><strong>3. Scope of the application's key inside the consumer's records</strong></summary>

The inbox table's only key is `MessageId`, with no request type, source or tenant ([#3437](https://github.com/dlrivada/Encina/issues/3437)). An inbound client key is copied verbatim into that space (`HttpContextInboundRequestExtensions`, then `InboxPipelineBehavior`).

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) `sched:{hash(request type name)}:{encoded key}` (plus `:{ticks}` when recurring)** | Two command types never share a record by accident | The type name is public, so a client **can** compute the value and pre-claim it (Design Choice 12); a scheduled and an HTTP execution of one operation do not deduplicate against each other; renaming the type changes the key |
| **B) The application's key without namespace (plus `:{ticks}`)** | Deduplicates across entry points that use the same key | Collisions across request types return the wrong cached response; any client that knows or guesses the business key pre-claims it |
### Chosen Option: **A — namespaced** (recommended, pending the maintainer)
### Rationale
- A wins for keys chosen per operation (`payment-{orderId}` used by two commands). B wins when the scheduled run and a manual run of one command are one operation. Neither namespace is a security boundary. With A the type name is the stored `RequestType` (the registry name once [#1221](https://github.com/dlrivada/Encina/issues/1221) is in).

**Class:** Dilemma
</details>
<details>
<summary><strong>4. How long a key protects</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) The consumer's retention (`InboxOptions.MessageRetentionPeriod`, 30 days by default)** | One retention, one purge | A job scheduled further apart than the retention is not deduplicated |
| **B) `SchedulingOptions.IdempotencyKeyRetention` (the issue's 7 days)** | Per-purpose retention | Needs the consumer to accept a retention per call, or the store of Design Choice 1 B |
### Chosen Option: **A — consumer retention** (recommended, pending the maintainer)
### Rationale
- A wins while no new store exists. B wins with a new store or when scheduled keys must be purged sooner. The documentation states that protection ends at purge.

**Class:** Dilemma
</details>
<details>
<summary><strong>5. Wording of the guarantee in public documentation</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) "At-least-once with consumer-side deduplication", never "exactly-once"** | True in every configuration | Differs from the issue title and from the `AGENTS.md` wording for the Inbox |
| **B) "Effectively-once" with the conditions of the table above** | Names what marked, transactional handlers get | A reader can skip the conditions |
| **C) "Exactly-once processing" with conditions, as `AGENTS.md` section 3 words the Inbox** | Matches existing text | Contradicts ADR-048's limits unless every condition is repeated |
### Chosen Option: **A — at-least-once with deduplication** (recommended, pending the maintainer)
### Rationale
- A wins for an audience that will act on the word; B wins if the transactional case should be named; C wins if the pattern's established name is kept. Under A or B, PR P14 corrects the "exactly-once" XML remarks and the pull request proposes the `AGENTS.md` line to the maintainer.

**Class:** Dilemma
</details>
<details>
<summary><strong>6. Recurring messages: one key per occurrence</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) `ScheduledAtUtc.Ticks` is appended for a recurring message** | Each occurrence runs; its redeliveries share a key | Two series with one key deduplicate only on equal instants |
| **B) One key per series** | Simple | Only the first occurrence ever has effect |
### Chosen Option: **A — per occurrence**
### Rationale
- `RescheduleRecurringMessageAsync` reuses the row, so under B every later occurrence would be answered from the first one's record. Moot under Design Choice 2 B.

**Class:** Settled

**Settled by:** AGENTS.md section 3 (errors are never reported as success; scheduling covers recurring messages) and the same reasoning as the settled Design Choice 2 of the [#735](https://github.com/dlrivada/Encina/issues/735) plan
</details>

<details>
<summary><strong>7. Optional key, persisted on every provider</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) Nullable column on all 10 providers; null keeps #735's key** | Opt-in; same behavior for others | Schema change on 10 providers |
| **B) Only some providers, or a key held in memory** | Less work | The key is lost at restart or on a provider |
### Chosen Option: **A — nullable column everywhere**
### Rationale
- A pending dispatch outlives the process, so the key is stored with the row.

**Class:** Settled

**Settled by:** AGENTS.md section 5 (all 10 database providers) and section 3 (features are optional)
</details>

<details>
<summary><strong>8. Key length</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) 1 to 190 characters, not whitespace-only, no control characters; column 190** | Even an unencoded composition (`sched:`, 32-character hash, key, ticks, two separators: 249) fits the inbox `MessageId` of 255 | Longer natural keys must be hashed by the caller |
| **B) Unlimited** | No rule | Fails later at the inbox insert on SQL Server and MySQL when the key is not encoded |
### Chosen Option: **A — at most 190**
### Rationale
- `MessageId` is `NVARCHAR(255)` on SQL Server and `VARCHAR(255)` on MySQL. The bound holds under every answer to Design Choices 3 and 9; an invalid key returns `Left(scheduling.invalid_idempotency_key)`.

**Class:** Trivial

**Settled by:** AGENTS.md section 3 (validation returns `Either` with detailed errors) and the `MessageId` column of `src/Encina.ADO.SqlServer/Scripts/002_CreateInboxMessagesTable.sql`
</details>

<details>
<summary><strong>9. Case sensitivity of keys across providers</strong></summary>

The inbox `MessageId` has no binary collation on SQL Server or MySQL, so `payment-A` and `payment-a` would be one operation there and two on PostgreSQL and MongoDB.

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) Put the lower-case hex SHA-256 of the key into the composed value** | Same behavior on 10 providers with no inbox schema change; fixed length | The inbox row no longer shows the business key |
| **B) A binary collation on the inbox `MessageId` (SQL Server, MySQL), as #1222 does for `ScheduleKey`** | Readable | Schema change affecting every inbox user, outside this feature |
| **C) Document the difference** | No work | The same program behaves differently per provider |
### Chosen Option: **A — encode the key** (recommended, pending the maintainer)
### Rationale
- A wins when keys need not be read in the table. B wins when operators search the inbox by business key. C wins only if every application normalizes case itself. PR P12 tests a case-variant pair on all 10 providers.

**Class:** Dilemma
</details>

<details>
<summary><strong>10. A key on a request that no consumer deduplicates</strong></summary>

The #735 startup check is per host, not per request type.

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) Refuse at scheduling time unless the request is `IIdempotentRequest` or the application declares the type as deduplicated** | No key that silently does nothing | `Encina.Messaging` cannot see `IDistributedIdempotentRequest` (it lives in `Encina.Caching`), so cache users need the extra declaration |
| **B) Accept and log a warning once per type** | No new seam | The warning also fires for cache-marked requests and can be ignored |
| **C) Document only** | No work | The caller believes the operation is protected |
### Chosen Option: **B — accept and warn** (recommended, pending the maintainer)
### Rationale
- A wins when a silent no-op is unacceptable (payments). B wins while the warning is enough. C wins only for expert users.

**Class:** Dilemma
</details>

<details>
<summary><strong>11. The same key with a different payload</strong></summary>

The consumer answers from the first record, so the second row is marked processed without running.

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) The key is the caller's statement of identity: no fingerprint; documented** | No schema change | A reused key with other data is silently not executed |
| **B) The consumer stores a payload fingerprint and returns a `Left` on mismatch** | The mistake is visible and retried or dead-lettered | An inbox column on 10 providers; the cache side is [#3438](https://github.com/dlrivada/Encina/issues/3438) |
| **C) Include a payload hash in the composed value** | No schema change; different data runs | Payloads carrying timestamps or ids never deduplicate |
### Chosen Option: **A — caller identity** (recommended, pending the maintainer)
### Rationale
- A wins when keys are derived from the business operation. B wins where a changed amount under one key must be detected (comparable product: Stripe idempotent requests reject changed parameters). C wins for stable payloads.

**Class:** Dilemma
</details>

<details>
<summary><strong>12. Keeping inbound clients out of the <code>sched:</code> key space</strong></summary>

A client that sends the computed value as `X-Idempotency-Key` to a marked endpoint pre-claims the record; the scheduled run is then answered from it and reported processed without running.

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) [#3437](https://github.com/dlrivada/Encina/issues/3437) is a hard prerequisite of PR P10, and its fix must separate keys by source** | One fix for every collision of this kind | The feature waits; if that fix does not scope by source, B is needed anyway |
| **B) Reject a client key that starts with `sched:` wherever an inbound context is built** | Independent of #3437 | Every inbound adapter must apply it, including application code that sets the key |
| **C) Document the risk** | No work | Work can be reported done without running |
### Chosen Option: **A — block on #3437 with source scoping** (recommended, pending the maintainer)
### Rationale
- A wins when #3437 lands first. B wins when this feature must ship first. C wins only when no endpoint accepts client keys.

**Class:** Dilemma
</details>

<details>
<summary><strong>13. Multi-tenancy without a tenant in the consumer's key</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) Deny at run time: with `MultiTenancyMarker` registered, a schedule call with a key returns a `Left` while rows and consumer keys carry no tenant, and a keyed row without a tenant fails its dispatch** | No cross-tenant answer is possible | Multi-tenant hosts cannot use keys until #739 and #3437 |
| **B) Release ordering only (ship after #739 and #3437)** | Less code | Nothing stops a host or a missing tenant at run time: tenant B is answered from tenant A's record |
### Chosen Option: **A — runtime denial**
### Rationale
- The refusal narrows to "no tenant resolved" once [#739](https://github.com/dlrivada/Encina/issues/739) stores the tenant and #3437 composes it; there is no opt-out. It concerns application keys only and leaves the #735 plan's open tenant question untouched.

**Class:** Settled

**Settled by:** AGENTS.md section 3 (compliance and security gates fail closed when the tenant is missing)
</details>

## Implementation Phases
### Phase 1: Persist the key, ADO.NET and Dapper (PR P1 to P6)
<details>
<summary><strong>Tasks</strong></summary>

One pull request per package, ADO.NET before Dapper for the same database. Each changes:

1. `Scripts/004_CreateScheduledMessagesTable.sql` and the table in `Scripts/000_CreateAllTables.sql`: `IdempotencyKey` `NVARCHAR(190)` / `VARCHAR(190)` NULL (edited in place).
2. `Scheduling/ScheduledMessage.cs`: `public string? IdempotencyKey { get; set; }` (concrete member only).
3. `ScheduledMessageStoreADO.cs` or `ScheduledMessageStoreDapper.cs`: the column in the `INSERT`; **in #1222's `UpsertByKeyAsync` SQL** (`MERGE` update and insert branches, `ON CONFLICT DO UPDATE`, `ON DUPLICATE KEY UPDATE`); **PostgreSQL** also in the explicit `SELECT` list of `GetDueMessagesAsync` (SqlServer and MySQL use `SELECT *`); ADO.NET also reads it in `MapToScheduledMessage`.
4. `tests/Encina.TestInfrastructure/Schemas/{Database}Schema.cs` (ADO.NET pull requests), the database's block of `AdoSchemaBuilder.cs` or `DapperSchemaBuilder.cs`, a round-trip and upsert integration test, `PublicAPI.Unshipped.txt`, manifest.

Factories are unchanged: the property is assigned after `Create`, as #1222 recommends for `ScheduleKey` (if that plan changes the factory signature instead, follow it).
</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina pre-1.0, net11.0, no migrations. Issue #148; #1222's key upsert is already in the stores.
TASK: Column, model property, INSERT, upsert SQL, SELECT list (PostgreSQL) and mapper for ONE package per pull request.
KEY RULES: nullable column; async database calls with CancellationToken; shared [Collection] fixtures; at most 15 files.
REFERENCE FILES: src/Encina.ADO.PostgreSQL/Scheduling/ScheduledMessageStoreADO.cs,
src/Encina.Dapper.PostgreSQL/Scheduling/ScheduledMessageStoreDapper.cs, tests/Encina.TestInfrastructure/Schemas/PostgreSqlSchema.cs
```
</details>

### Phase 2: EF Core and MongoDB (PR P7)
<details>
<summary><strong>Tasks</strong></summary>

1. `EntityFrameworkCore/Scheduling/ScheduledMessage.cs`, `ScheduledMessageConfiguration.cs` (max length 190) and `ScheduledMessageStoreEF.cs` (copy the key in `UpsertByKeyAsync`).
2. `MongoDB/Scheduling/ScheduledMessage.cs` (`[BsonElement("idempotencyKey")]`) and `ScheduledMessageStoreMongoDB.cs` (`$set` in the upsert).
3. Round-trip and upsert integration tests (EF Core ×3 through the shared base, MongoDB), PublicAPI ×2, manifests ×2 (13 files).
</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #148 Phase 2.
TASK: Add the property to the EF Core and MongoDB models and to both key upserts.
KEY RULES: shared collections EFCore-SqlServer, EFCore-PostgreSQL, EFCore-MySQL and the MongoDB collection.
REFERENCE FILES: src/Encina.EntityFrameworkCore/Scheduling/ScheduledMessageStoreEF.cs, src/Encina.MongoDB/Scheduling/ScheduledMessageStoreMongoDB.cs
```
</details>

### Phase 3: Interface member and the other implementers (PR P8)
<details>
<summary><strong>Tasks</strong></summary>

1. `Scheduling/IScheduledMessage.cs`: `string? IdempotencyKey { get; set; }` with XML docs stating scope and guarantee.
2. Same pull request: `Testing.Fakes/Models/FakeScheduledMessage.cs`; `Testing.Fakes/Stores/FakeScheduledMessageStore.cs` (its `AddAsync` copies fields one by one, and its `UpsertByKeyAsync` from #1222 must copy the key too); the nested fake of `Testing.Bogus/ScheduledMessageFaker.cs`; `ArbitraryScheduledMessage` in `Testing.FsCheck/ArbitraryMessages.cs`; the two benchmark `BenchmarkEntityFactory.cs`.
3. Contract test, PublicAPI and manifests (about 14 files).
</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #148 Phase 3; the 8 provider classes already have the property.
TASK: Add the interface member and update every other implementer so the pull request builds alone.
KEY RULES: grep for ": IScheduledMessage" first; both copy paths of the fake store include the key.
REFERENCE FILES: src/Encina.Testing.Fakes/Stores/FakeScheduledMessageStore.cs
```
</details>

### Phase 4: Observability, dispatch key and API (PR P9, P10, P11)
<details>
<summary><strong>Tasks</strong></summary>

1. **P9**: register `MessagingScheduledKeys = (14150, 14199)`; `Diagnostics/ScheduledKeyLog.cs`: 14150 key refused (Warning, error code), 14151 dispatch used an application key (Debug, message id), 14152 key on a request with no inbox marker (Warning, type name; Design Choice 10 B); `Diagnostics/ScheduledKeyMetrics.cs`: counter `encina.messaging.scheduling.keyed_dispatches` (tenant tag only with multi-tenancy, ADR-054 D4). Registry row, PublicAPI, `AssemblyRanges`, manifests, tests (9 files).
2. **P10** (after Design Choice 12 is satisfied): `ScheduledDispatchKey.Compose` (from #735) gains `(requestType, applicationKey)` per Design Choices 3, 6 and 9; without a key, #735's value is unchanged. `ScheduledMessageProcessor` passes the stored values and denies a keyed row without a tenant under multi-tenancy (Design Choice 13): the dispatch fails with a `Left` (retry, dead letter), never marked processed. Unit and property tests, manifest (7 files).
3. **P11**: `ScheduleOptions.cs`, `RecurringOptions.cs`: `string? IdempotencyKey`; `ScheduleIdempotencyKeyValidator.cs` (internal); in `SchedulerOrchestrator.cs` the codes `scheduling.invalid_idempotency_key` (`Validation`) and `scheduling.idempotency_key_requires_tenant` (`InvalidRequest`, ADR-062), validation, the tenant refusal, the warning, assignment after `Create`. PublicAPI, manifest, unit and guard tests (11 files).

The API comes last so no stored key is ever ignored by dispatch.
</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: issue #148 Phase 4; #735 PR A and #1222 P12 are merged. Check 14150-14199 is free. Ask the open Dilemmas first.
TASK: P9 observability, P10 dispatch key and tenant denial, P11 scheduling API, in that order.
KEY RULES: Either<EncinaError,T>; fail closed on a missing tenant; the key is never in logs, tags or error messages;
a store Left fails the operation; CRAP <= 10; at most 15 files per pull request.
REFERENCE FILES: src/Encina.Messaging/Scheduling/SchedulerOrchestrator.cs, src/Encina.Messaging/Scheduling/ScheduledMessageProcessor.cs,
src/Encina/Abstractions/MultiTenancyMarker.cs, docs/plans/scheduled-dispatch-idempotency-implementation-plan-735.md
```
</details>

### Phase 5: Testing (with each PR; scenario in PR P12)
<details>
<summary><strong>Tasks</strong></summary>

1. Unit: composition (with and without key, recurring, two request types, case variants), validator, orchestrator, processor, tenant refusals.
2. Property: any valid key and instant give a value of at most 255 characters; equal inputs give equal values.
3. P12 scenario `ScheduledApplicationKeyScenario` on 10 providers (shared `[Collection]` fixtures, `ClearAllDataAsync` in `InitializeAsync`): two rows with one key and an inbox-marked command run the handler once, sequentially; a case-variant pair runs twice; two occurrences of a recurring message run twice. Concurrent redelivery is #2401's test. 10 provider files, scenario, harness, manifest (13 files).
4. Load and benchmark `.md` justifications (in P13).

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|-----:|------:|---------:|---------:|------------:|---------------|
| `ScheduledMessageStoreADO.cs` (×3) | 0 | 10 | 0 | 0 | 90 | Existing targets |
| `ScheduledMessageStoreDapper.cs` (×3) | 0 | 9 | 0 | 0 | 90 | Existing targets |
| `ScheduledMessageStoreEF.cs` | 0 | 0 | 0 | 0 | 90 | Integration-only file today; set from the upsert tests (confirm baseline) |
| `ScheduledMessageStoreMongoDB.cs` | 92 | 10 | 0 | 0 | 95 | Existing targets |
| `ScheduledMessage.cs` (×8), `FakeScheduledMessage.cs` | 100 | 0 | 0 | 0 | 0 | One auto property, no parameters |
| `ScheduledMessageConfiguration.cs` | 100 | 0 | 0 | 0 | 90 | Model building and EF integration tests |
| `FakeScheduledMessageStore.cs` | 95 | 40 | 60 | 0 | 0 | No target today; drivable in memory, confirm baseline |
| `ScheduledMessageFaker.cs` | 95 | 28 | 0 | 0 | 0 | Existing targets |
| `ArbitraryMessages.cs` | 90 | 0 | 0 | 0 | 0 | Generators exercised by unit tests; confirm baseline |
| `IScheduledMessage.cs` | 0 | 0 | 0 | 0 | 0 | Interface, no code |
| `Scheduling/ScheduleOptions.cs`, `RecurringOptions.cs` | 100 | 0 | 0 | 0 | 0 | Records without checks |
| `Scheduling/ScheduleIdempotencyKeyValidator.cs` | 100 | 0 | 0 | 90 | 0 | Internal without `InternalsVisibleTo` for guard tests |
| `Scheduling/SchedulerOrchestrator.cs` (holds the error codes) | 90 | 30 | 0 | 0 | 60 | Existing unit and guard; integration from the scenario |
| `Scheduling/ScheduledMessageProcessor.cs` | 80 | 50 | 0 | 0 | 60 | The #735 plan's targets |
| `Scheduling/ScheduledDispatchKey.cs` | 100 | 0 | 0 | 90 | 70 | #735 targets; composition is a property |
| `Diagnostics/ScheduledKeyLog.cs`, `ScheduledKeyMetrics.cs` | 90 | 0 | 0 | 0 | 0 | Internal, fake logger and `MeterListener` |

`EventIdRanges.cs` keeps its current targets. Integration targets that need the scenario enter the manifests with P12.
</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: issue #148 Phase 5; tests execute real package code.
TASK: Write the unit, property, contract and 10-provider scenario tests.
KEY RULES: FakeTimeProvider; no Thread.Sleep; targets never go down; manifest targets with justifications.
REFERENCE FILES: tests/Encina.IntegrationTests/Messaging/InboxPipelineScenario.cs, .github/coverage-manifest/Encina.Messaging.json
```
</details>

### Phase 6: Documentation (PR P13, P14)
<details>
<summary><strong>Tasks</strong></summary>

1. **P13**: the scheduling guide (the "exactly-once" table; choosing a key; `ScheduleKey` versus `IdempotencyKey`; retention; the same key with other data; unmarked requests; a cached handler `Left` ([#3441](https://github.com/dlrivada/Encina/issues/3441)) blocking later rows), ADR, changelog fragment, README, `docs/INVENTORY.md`, `ROADMAP.md`, 2 justification files (8 files).
2. The guide also states: a dead-letter replay and a delayed retry dispatch **without** the key (`IEncina.Send` with no context), so an inbox-marked request is refused with `inbox.missing_message_id` and a cache-marked one with `idempotency.missing_key`; such a scheduled command is not replayable today.
3. **P14**: XML remarks of `InboxPipelineBehavior`, `InboxOrchestrator`, `DistributedIdempotencyPipelineBehavior` per Design Choice 5 (3 files).
4. Build with 0 warnings; flags at target; CRAP table.
</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: issue #148 Phase 6; follow the encina-docs skill.
TASK: Guide, ADR, changelog, INVENTORY, README, XML wording.
KEY RULES: never promise exactly-once execution; verify the replay behaviour before documenting it; English only.
REFERENCE FILES: docs/architecture/adr/048-inbox-record-vs-business-transaction.md, src/Encina.Messaging/DeadLetter/DeadLetterManager.cs
```
</details>

## Research
### Relevant Standards & Specifications
| Standard | Requirement | How this feature meets it |
|----------|-------------|---------------------------|
| SPEC-000 DEC-009; SPEC-002 issue table | #148 in 1.0; minimal slice is P-20 (#1222) | This plan is the remainder |
| ADR-048 | Atomic processed mark only inside a transaction; concurrent redeliveries not serialized | The guarantee table |
| ADR-050 (Scheduling row) | Idempotent dispatch required | Satisfied by #735 |
| ADR-021, ADR-062 | Registered EventIds; error categories | 14150-14199 |
| Caller-supplied idempotency keys (comparable products: Stripe, AWS Powertools Idempotency) | Key and bounded retention | `ScheduleOptions.IdempotencyKey` |

### Existing Encina Infrastructure to Leverage
| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `ScheduledDispatchKey` (#735), `ScheduleOptions` and key upsert (#1222) | planned | Extended |
| `InboxPipelineBehavior`, `InboxOrchestrator` | `src/Encina.Messaging/Inbox/` | Deduplicate by the dispatch key |
| `DistributedIdempotencyPipelineBehavior` | `src/Encina.Caching/Behaviors/` | Cache-side consumer |
| `MultiTenancyMarker` | `src/Encina/Abstractions/` | Runtime denial |
| 8 scheduled stores, 6 script sets, EF configuration, Mongo document | providers | Column |

### Event ID Allocation
| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | `MessagingScheduledKeys` = **14150-14199** (14150-14152 used) | 14000-14099 claimed by the #124 and #126 plans, 14100-14149 by the #134 plan; no claim of 14150 or above found in `EventIdRanges.cs`, the block registry, `docs/plans` or open PR diffs on 2026-12-08 |

### Estimated File Count
| Category | Files | Notes |
|----------|-------|-------|
| Provider source and scripts | 29 | 6 packages × (model, store, 2 scripts), EF 3, Mongo 2 |
| Messaging and testing packages | 13 | interface, options, validator, orchestrator, key, processor, log, metrics, EventIdRanges, fakes, Bogus, FsCheck, XML remarks |
| Test infrastructure and tests | 36 | schemas, benchmark builders, round trips, unit, property, contract, scenario, justifications |
| Metadata and documentation | 30 | PublicAPI, manifests, registry, changelog, guide, ADR, INVENTORY, README, ROADMAP |
| **Total** | **~108** | Fourteen pull requests |

### Pull request split
Each builds alone, at most 15 files and 1,500 lines; counts include tests, manifests and PublicAPI.

| PR | Content | Files |
|----|---------|------:|
| P1-P6 | One ADO.NET or Dapper package each, upsert included | 8 to 9 |
| P7 | EF Core and MongoDB, upsert included | 13 |
| P8 | Interface member, fakes (upsert included), Bogus, FsCheck, benchmarks | 14 |
| P9 | EventId range, log, counter | 9 |
| P10 | Dispatch key composition and tenant denial | 7 |
| P11 | Scheduling API and validation | 11 |
| P12 | 10-provider scenario | 13 |
| P13 | Documentation and justifications | 8 |
| P14 | XML remarks | 3 |

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
Encina is pre-1.0, net11.0, C# 14, nullable enabled, no compatibility layers or migrations. Issue #148 builds on #735
(dispatch key) and #1222 (ScheduleOptions, key upsert); both merged first.

IMPLEMENTATION OVERVIEW:
1. Nullable IdempotencyKey column and property on 10 providers, upserts included, one pull request per package.
2. IScheduledMessage member with every implementer.
3. Observability, then the namespaced per-occurrence dispatch key with tenant denial, then ScheduleOptions.IdempotencyKey
   with validation (1..190).
4. 10-provider scenario; guide stating what exactly-once can and cannot mean.

KEY PATTERNS:
- Ask the maintainer Dilemmas 1 to 5 and 9 to 12 first (13 is settled). At-least-once execution; never claim exactly-once.
- Fail closed without a tenant; never log the key; a Left is never swallowed; CRAP <= 10.

REFERENCE FILES:
docs/plans/scheduled-dispatch-idempotency-implementation-plan-735.md,
docs/plans/scheduling-schedule-key-implementation-plan-1222.md, src/Encina.Messaging/Scheduling/,
docs/architecture/adr/048-inbox-record-vs-business-transaction.md
```
</details>

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | The cache-side consumer already exists |
| 2 | OpenTelemetry | ✅ | Counter of keyed dispatches (P9) |
| 3 | Structured Logging | ✅ | EventIds 14150-14152, never the key |
| 4 | Health Checks | ❌ | No new dependency |
| 5 | Validation | ✅ | Key validated at scheduling time (Design Choice 8) |
| 6 | Resilience | ❌ | Retry policy unchanged |
| 7 | Distributed Locks | ❌ | Concurrent dispatch belongs to [#1251](https://github.com/dlrivada/Encina/issues/1251) and [#716](https://github.com/dlrivada/Encina/issues/716) |
| 8 | Transactions | ❌ | The atomic processed mark is ADR-048's, unchanged |
| 9 | Idempotency | ✅ | This feature |
| 10 | Multi-Tenancy | ✅ | Runtime denial until rows and consumer keys carry the tenant (Design Choice 13; P10, P11) |
| 11 | Module Isolation | ⏭️ | `ModuleId` in messaging stays with [#747](https://github.com/dlrivada/Encina/issues/747) |
| 12 | Audit Trail | ❌ | A deduplicated dispatch changes no compliance state |

## Prerequisites & Dependencies

| Issue | Relation | Notes |
|-------|----------|-------|
| [#735](https://github.com/dlrivada/Encina/issues/735) | Blocks P10 | Dispatch context and `ScheduledDispatchKey` |
| [#1222](https://github.com/dlrivada/Encina/issues/1222) | Blocks P1 | Same stores, scripts and upserts; its options carry the new property |
| [#3437](https://github.com/dlrivada/Encina/issues/3437) | Blocks P10 under Design Choice 12 A | Source and tenant in the inbox key |
| [#739](https://github.com/dlrivada/Encina/issues/739), [#2452](https://github.com/dlrivada/Encina/issues/2452) | Lift the tenant refusal | Tenant on rows and in the cache key |
| [#2401](https://github.com/dlrivada/Encina/issues/2401), [#3441](https://github.com/dlrivada/Encina/issues/3441) | Limit the guarantee | Concurrent redeliveries; cached transient `Left` |
| [#124](https://github.com/dlrivada/Encina/issues/124) | Related (PR #4925) | Inbox key sources and windows |

## Next Steps

1. At pick-up, confirm #1222 and #735 are merged; ask the maintainer Dilemmas 1 to 5 and 9 to 12, record the answers in `## Maintainer Decisions`, run `check-plan.ps1` without `-Draft`.
2. Re-grep `IScheduledMessage` implementers, every `SELECT` column list and every upsert statement before P1.
3. Re-check 14150-14199 before P9.
