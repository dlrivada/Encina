# Implementation Plan: persist the request context with background messages and rebuild it on dispatch (#1164)

> **Issue**: [#1164](https://github.com/dlrivada/Encina/issues/1164)
> **Type**: Feature (SPEC-002 REQ-015, AC-015, P-50, DEC-011; delivers #737, #739 and #760; tracked by #1186)
> **Complexity**: High (10 database providers, 4 persisted message shapes, 36 pull requests of at most 15 files and 1500 changed lines)
> **Related plans** (cited by issue number): #737, #739 and #760 (tenant column per table), #1220 and #735 (dispatch idempotency), #175 (causation rule and messaging span tags), #176, #132 and #186 (trace context), #2442 (module on the persisted identity), #747 and #761 (module columns), #1200 (purge), #645 (shard-aware outbox and inbox, open PR #4787), #642 (tenant-aware shard routing, open PR #4786)
> **Decision register**: 14 choices; 7 are Dilemmas, marked "(recommended, pending the maintainer)". None is decided here.

---

## Summary

A message written under a user and a tenant must be dispatched later, on any host, with a request context that names the same user and tenant, so that audit, tenant filters, consent checks and read audit see them. Encina already has the restore side: `IRequestContextScopeFactory.RunRestoredAsync` (`src/Encina/Identity/RequestContextScopeFactory.Restore.cs`), `PersistedRequestIdentity` and `RequestIdentity.ToPersisted`. Nothing persists the identity and no dispatcher calls the restore: `RunRestoredAsync` has no production caller.

What this plan adds:

1. A `ContextEnvelope` string column on the outbox, inbox, scheduled message and dead letter rows, on the 10 database providers. Delayed retries carry it inside their existing `ContextContent` JSON.
2. Writers that capture the ambient identity into the envelope.
3. Processors that restore it with `RunRestoredAsync` and dispatch through `Send`/`Publish(request, context, ct)`.
4. The same for CDC, Hangfire, Quartz and (gated on #3368) gRPC.

**What is stored** (data minimisation, SPEC-002 REQ-015): identity kind, actor id (user id or declared service name), tenant id (location per Design Choice 3), correlation id, causation id. **Never** roles, permissions, claims, tokens, idempotency keys or request metadata. The module (#2442) and `traceparent`/`tracestate` (#176, ADR-054 D1) are added to the same envelope by their own plans.

**Retention and protection**: the envelope lives and dies with its row: the processed-message purge (#1200, SPEC-002 REQ-018, 30 days by default), inbox expiry (`InboxOptions.MessageRetentionPeriod`) and dead letter expiry (`ExpiresAtUtc`). Pending and dead-lettered rows keep it until processed or deleted. The actor id is a direct identifier: it never reaches logs, tags or error messages (`PersistedRequestIdentity.ToString` prints the kind only). Protection at rest is Design Choice 13. Erasure of the actor id on a data subject request is not part of this plan (see Next Steps).

**Estimated scope**: about 2,300 production lines, 5,000 test lines, 700 documentation lines; about 330 file touches in 36 pull requests.

**Affected packages**: `Encina` (EventId registry only), `Encina.Messaging`, the six ADO.NET and Dapper packages, `Encina.EntityFrameworkCore`, `Encina.MongoDB`, `Encina.Testing.Fakes`, `Encina.Testing.Bogus`, `Encina.Testing.FsCheck`, `Encina.Cdc`, `Encina.Hangfire`, `Encina.Quartz`, `Encina.gRPC`.

**Provider category**: Database (10): ADO.NET, Dapper and EF Core on SQL Server, PostgreSQL and MySQL, plus MongoDB. EF Core MySQL integration tests stay skipped as the existing suite skips them (Pomelo without EF Core 10).

**Facts that shape the plan** (verified in `src/`):

- **The inbox never re-dispatches.** There is no inbox processor; `InboxPipelineBehavior` runs inside the caller's own request. The inbox row gets the envelope as a record of who caused it; nothing restores from it.
- **A restored user has no roles and no permissions**, so role- or permission-gated handlers deny on background dispatch. A restored service takes its authority from the catalog. This is the existing rule of #1705 and must be documented.
- **`RunRestoredAsync` refuses inside a user's flow** (`CheckChain` in `RequestContextScopeFactory.cs`). Hosted processors have a clean flow; a dead letter replay started from an operator's request does not (Design Choice 10).
- **A built-in service identity (`encina.` prefix) cannot be restored** (`ActorProblem` rejects `IsBuiltIn`), so a message written by an Encina built-in job would never dispatch (Design Choice 9).
- `IDelayedRetryStore` has no provider implementation in `src/`; only the JSON content changes.

---

## Design Choices

<details>
<summary><strong>1. What the envelope contains</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Exactly `PersistedRequestIdentity` (kind, actor id, tenant, correlation id, causation id), extended only by the plans that own other fields** | The restore API already consumes it; minimal personal data | A handler that needs request metadata or roles does not get them |
| **B) Serialize the whole `IRequestContext` (claims, metadata, idempotency key)** | Handlers see everything | Stores claims and caller keys; a row becomes a source of authority |

### Chosen Option: **A — the persisted identity only**

### Rationale

The issue names "never an idempotency key or secrets", and `PersistedRequestIdentity` states that roles, permissions and the principal are never persisted because a stored row is never a source of authority. B breaks both.

**Class:** Settled
**Settled by:** SPEC-002 REQ-015, the issue's acceptance criterion and `src/Encina/Identity/PersistedRequestIdentity.cs` (#1705 identity design).

</details>

<details>
<summary><strong>2. How the envelope is stored</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One nullable string column `ContextEnvelope` holding JSON; `Encina.Messaging` serializes it, stores persist it as an opaque string** | One schema change; trace and module fields fit later without a column; identical on the 10 providers | Fields inside it are not queryable by SQL |
| **B) One column per field** | Queryable | Rejected by ADR-054 for the trace fields; a second schema change per new field |

### Chosen Option: **A — one JSON column**

### Rationale

ADR-054 D1 puts the trace inside "the request-context envelope" and rejects dedicated columns. Following the convention of `IOutboxMessage.Content` (serialized by `Encina.Messaging`, opaque to the store), providers differ only in column type. The column is nullable so that every pull request of the split builds and runs alone; a null value is refused at dispatch (Design Choice 6).

**Class:** Settled
**Settled by:** ADR-054 D1 and its consequences ("Trace context is not queryable by SQL without parsing the envelope column"), `AGENTS.md` section 3 (provider coherence).

</details>

<details>
<summary><strong>3. Where the tenant lives (Dilemma D1)</strong></summary>

The plans of #737 (its decision D4) and #739 (its decision D5) add a typed, indexed `TenantId` column and leave this open. It is one decision for both; #760 adds the same column to the inbox.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The typed `TenantId` column is the only copy; the envelope has no tenant and the dispatcher builds `PersistedRequestIdentity` with the column value** | One value that the index, the tenant query and the dispatch read; they cannot disagree | The envelope is not self-contained |
| **B) The envelope carries the tenant and the column is a copy** | The envelope alone rebuilds the context, also where there is no column (CDC row payload, job argument) | Two values for one fact; needs a mismatch rule (`encina.tenancy.tenant_mismatch`) |

### Chosen Option: **A — the column is the source** (recommended, pending the maintainer)

### Rationale

A wins for the outbox, scheduled and inbox rows, where the column exists. B wins if the envelope must travel outside the row; the delayed retry JSON and the dead letter row already have their own tenant (`DeadLetterMessages.TenantId`), and CDC rows carry every column. This plan's code reads the tenant through one function (`MessageContextEnvelope.Compose`), so only that function differs. Under A the #737, #739 and #760 provider pull requests must be merged before the dispatch pull requests.

**Class:** Dilemma

</details>

<details>
<summary><strong>4. The inbox `Metadata` column (Dilemma D2)</strong></summary>

Relational inbox rows already store `InboxMetadata` (correlation id, user id, tenant id, timestamp) as JSON in `Metadata`; MongoDB has no such field. No code in `src/` reads the stored column back (the factories write it).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Replace the stored `Metadata` column with `ContextEnvelope`; `InboxMetadata` stays only as the in-memory factory argument** | The user id is stored once; one shape on the 10 providers, MongoDB included | Edits the inbox entity, factory and script of every provider; the received timestamp is read from `ReceivedAtUtc` |
| **B) Keep `Metadata` and add `ContextEnvelope`** | No removal; an application that reads the column in its own SQL keeps it | The same user id and correlation id stored twice; MongoDB differs from the others |

### Chosen Option: **A — replace** (recommended, pending the maintainer)

### Rationale

A wins when personal data should be stored once and the providers should match. B wins if operators query `Metadata` directly today and the maintainer wants to keep that.

**Class:** Dilemma

</details>

<details>
<summary><strong>5. How a dispatcher rebuilds the context</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IRequestContextScopeFactory.RunRestoredAsync(persisted, PersistedIdentitySource.Internal, work)`, one scope per message, then `Send`/`Publish(request, context.WithIdempotencyKey(key), ct)`** | The only sanctioned way to bind a stored identity; the scope ends the identity when the message ends | One DI-free async scope per message |
| **B) Build a `RequestContext` by hand and pass it to the explicit overload** | Shorter | An unissued authenticated context is refused with `ScopeConflict` |

### Chosen Option: **A — restored scope plus explicit overload**

### Rationale

`IEncina`'s remarks say deferred dispatch restores the originator with `RunRestoredAsync` and that an explicit context needs a live, issued identity. Rows of Encina's own tables are inside the trust boundary, so the source is `Internal` (`PersistedIdentitySource` documentation names outbox, scheduled messages and saga state).

**Class:** Settled
**Settled by:** `src/Encina/Abstractions/IEncina.cs` remarks of `Send(request, context, ct)`, #1705, and the maintainer comment of 2026-10-17 on #1164 ("rebuilt through the explicit overloads").

</details>

<details>
<summary><strong>6. A missing or invalid envelope</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The message fails: a `Left` with `encina.identity.invalid_persisted_identity` follows the path's existing retry then dead letter rules** | Fails closed and is visible | A corrupted row needs operator action |
| **B) Dispatch as anonymous or with a default tenant** | The message goes through | A tenant-scoped job could touch another tenant's data; an error is swallowed |

### Chosen Option: **A — fail the message**

### Rationale

Rows written with no caller are not "missing": the writer stores an `Anonymous` envelope. Only a null, unparsable or refused envelope fails. Only the error code is stored and logged. There is no migration of old rows (pre-1.0).

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (gates fail closed; a `Left` in background infrastructure fails the operation; `EncinaError.Message` never logged or stored) and the `RunRestoredAsync` remarks ("the dispatcher fails the message by its retry or dead-letter rules").

</details>

<details>
<summary><strong>7. The idempotency key of a background dispatch</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Per path, from a stable id of the unit of work: outbox = message id (`"D"`); scheduled = the occurrence key #735 defines; delayed retry = the original request's key when it had one, else the recoverability chain id; dead letter replay = `SourceMessageId`** | A retry keeps the key, so inbox and idempotency behaviours deduplicate; recurring occurrences stay distinct | Four sources to document |
| **B) Message id on every path** | One rule | A recurring message would be deduplicated after its first run; a delayed retry would lose the caller's key |

### Chosen Option: **A — stable id of the unit of work**

### Rationale

REQ-015 requires behaviours to see the idempotency key of the request. The key is never persisted in the envelope: it is derived from ids the row already has, or read from the recoverability content that already stores it.

**Class:** Settled
**Settled by:** SPEC-002 REQ-015 and REQ-031 and the maintainer comment of 2026-10-17 on #1164 ("message id as idempotency key"); B contradicts REQ-015 for delayed retries.

</details>

<details>
<summary><strong>8. Where the envelope is captured</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The writer (orchestrator or `OutboxWriter`) reads `IRequestContextAccessor` and sets `ContextEnvelope` after the factory creates the message** | No factory signature change on 10 providers; one capture point per writer | Each writer must remember it (covered by tests per writer) |
| **B) A new factory parameter** | The compiler enforces it | Changes every factory and every test stub |

### Chosen Option: **A — capture in the writer**

### Rationale

`DeadLetterOrchestrator` already takes a required `IRequestContextAccessor` and reads the ambient tenant. The writers follow it with a required constructor argument. The message properties are settable.

**Class:** Trivial
**Settled by:** the convention of `src/Encina.Messaging/DeadLetter/DeadLetterOrchestrator.cs` (required `IRequestContextAccessor`), `AGENTS.md` section 3 (registration completeness).

</details>

<details>
<summary><strong>9. A message written under a built-in service identity (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Capture records `Anonymous` (same tenant, correlation, causation) for an `encina.` identity and logs it** | The message dispatches; no change to the identity rules | Audit loses that a built-in job caused it |
| **B) The write returns `Left`** | Nothing is mis-attributed | Breaks any built-in flow that writes messages |
| **C) Amend #1705 so a built-in identity can be restored from an internal row** | Full attribution | Anyone with write access to the table can claim a built-in identity |

### Chosen Option: **A — record anonymous** (recommended, pending the maintainer)

### Rationale

A wins when built-in jobs only publish notifications whose handlers need no authority. B wins if no built-in job should ever publish. C wins if attribution of built-in actions in downstream audit outweighs the added trust in the table.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. Dead letter replay started from an operator's request (Dilemma D4)</strong></summary>

`RunRestoredAsync` refuses every call inside a flow that runs for a user, and the explicit overload refuses an identity that is not that user's. An operator endpoint calling `DeadLetterManager.ReplayAsync` is such a flow.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ReplayAsync` from a user flow marks the message for a background replay worker, which restores the originator from a clean flow** | No new identity API; the identity rules stay | Replay becomes asynchronous; needs a new store query and a hosted service |
| **B) A new internal factory member that permits a restore over a user flow, logging the operator** | Replay stays synchronous | Amends #1705: an operator request can run as a stored service identity with its catalog authority |
| **C) Replay runs as the operator; the stored envelope is only logged** | Smallest change | Reopens the 2026-10-17 settlement that replay restores the stored context |

### Chosen Option: **A — background replay** (recommended, pending the maintainer)

### Rationale

A wins when the identity guard must keep no exception. B wins when operators need the replay result in the same call. C wins if a replay is considered the operator's action. Replay from a non-user flow (a job) restores directly under any option. Suppressing the execution context to escape the guard is not an option: it bypasses a security gate (`AGENTS.md` section 3).

**Class:** Dilemma

</details>

<details>
<summary><strong>11. CDC change events with no originator (Dilemma D5)</strong></summary>

`OutboxCdcHandler` reads Encina's own outbox row, so it restores from the row's envelope (Design Choice 5). A change event from any other table (`CdcMessagingBridge`) has no actor: `ChangeMetadata` carries only position, capture time, transaction, database and schema.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Restore with `PersistedIdentitySource.External`: anonymous, inbound origin, tenant from `CdcMessagingOptions` per table when configured, else none** | The tenant comes from trusted configuration, never from the row; unconfigured stays fail-closed | Handlers that need a caller deny |
| **B) Run as a declared service identity per CDC processor** | Permission-gated handlers can run | A database change gains the authority of a service |

### Chosen Option: **A — external restore with a configured tenant** (recommended, pending the maintainer)

### Rationale

A wins when change data is treated as outside the trust boundary. B wins when CDC handlers are the application's own system work and need permissions. The correlation id is new per event.

**Class:** Dilemma

</details>

<details>
<summary><strong>12. How Hangfire and Quartz jobs carry the context (Dilemma D6)</strong></summary>

The helpers are extension methods on `IBackgroundJobClient`, `IRecurringJobManager` and `IScheduler`, with no injected accessor.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The helpers take the caller's `IRequestContext`; its persisted identity becomes a job argument (Hangfire) or a `JobDataMap` entry (Quartz); the adapters restore it** | Explicit; no global filters; recurring jobs get a service context opened with `RunAsServiceAsync` | Every caller passes a context |
| **B) A Hangfire client filter and a Quartz listener capture the ambient context; adapters read it** | Callers unchanged, also for jobs enqueued without the helpers | Global registration; a missing registration silently loses the context; Hangfire adapters need `PerformContext` |

### Chosen Option: **A — explicit parameter** (recommended, pending the maintainer)

### Rationale

A wins when a forgotten context must be a compile error. B wins when applications enqueue through their own wrappers. Under both, the identity is stored in the scheduler's own storage, outside Encina's purge: the documentation says so.

**Class:** Dilemma

</details>

<details>
<summary><strong>13. Protection of the actor id at rest (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Plaintext column, protected by database access control and bounded by retention** | Readable by CDC and operators; same as the tenant column and today's inbox `Metadata` | A database reader sees user ids |
| **B) Encrypt the envelope with the message serializer's provider when message encryption is configured** | A database reader cannot read user ids | Key handling on every dispatch; a lost key dead letters every pending message |

### Chosen Option: **A — plaintext** (recommended, pending the maintainer)

### Rationale

A wins for operability and when the database is already protected as a whole. B wins for deployments whose threat model includes readers of the message tables (health data, SPEC-002 reference application).

**Class:** Dilemma

</details>

<details>
<summary><strong>14. Provider scope</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) All 10 database providers** | Complies; AC-015 asks for a test on each | 17 provider pull requests |
| **B) EF Core first** | Fewer files | The other providers would drop the context |

### Chosen Option: **A — all 10**

### Rationale

Every store change is provider-dependent.

**Class:** Settled
**Settled by:** `AGENTS.md` section 5 and SPEC-002 AC-015.

</details>

---

## Implementation Phases

Order: Phase 1, then Phase 2 (any order inside it), Phase 3, Phase 4, Phase 5, Phase 6, then testing and documentation. Every pull request builds alone and has at most 15 files (files named below) and 1500 changed lines. The #737, #739 and #760 pull requests edit the same entity, script and store files: whichever lands first, the other rebases.

### Phase 1: Messaging core (pull request 1)

<details>
<summary>Tasks</summary>

1. `src/Encina.Messaging/ContextPropagation/MessageContextEnvelope.cs` (internal static): `string Serialize(PersistedRequestIdentity identity)`; `Either<EncinaError, PersistedRequestIdentity> Parse(string? envelope, string? columnTenantId)`; `Compose` applies Design Choice 3. A null or unparsable value is `Left` with `RequestIdentityErrorCodes.InvalidPersistedIdentity`, category `Internal` (ADR-062). JSON properties `kind`, `actorId`, `tenantId` (Design Choice 3 B only), `correlationId`, `causationId`. The namespace is `Encina.Messaging.ContextPropagation` (a `RequestContext` segment would collide with the type).
2. `ContextPropagation/MessageContextCapture.cs` (internal): `string Capture(IRequestContextAccessor accessor, TimeProvider timeProvider)`: `RequestIdentity.ToPersisted(tenantId, correlationId, causationId)`; no ambient context gives an `Anonymous` envelope with `RequestContext.Create(timeProvider).CorrelationId`; Design Choice 9 for the `encina.` prefix.
3. `ContextPropagation/MessageContextRestorer.cs` (internal sealed): constructor `(IRequestContextScopeFactory scopes, ILogger<MessageContextRestorer> logger, MessageContextMetrics metrics)`; `Task<Either<EncinaError, Unit>> RunAsync(string sourcePattern, Guid? messageId, string? envelope, string? columnTenantId, string idempotencyKey, Func<IRequestContext, CancellationToken, Task<Either<EncinaError, Unit>>> work, CancellationToken cancellationToken)`; calls `RunRestoredAsync(identity, PersistedIdentitySource.Internal, (ctx, ct) => work(ctx.WithIdempotencyKey(idempotencyKey), ct), ...)`.
4. `ContextPropagation/MessageContextMetrics.cs`: `Meter` `Encina.Messaging`, counter `encina.messaging.context.restores` with `source_pattern`, `outcome`, and the tenant tag only when multi-tenancy is on (ADR-054 D4).
5. `Diagnostics/MessageContextLog.cs` (`[LoggerMessage]`): 13300 envelope missing or unreadable (Warning), 13301 restore refused (Warning, error code), 13302 built-in identity recorded as anonymous (Information; only under Design Choice 9 A, so the ids stay gapless under every option). No actor id, no `EncinaError.Message`.
6. `src/Encina/Diagnostics/EventIdRanges.cs`: `MessagingContext = (13300, 13349)`; `src/Encina/PublicAPI.Unshipped.txt`; `docs/engineering/eventid-block-registry.md`; `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`.
7. `.github/coverage-manifest/Encina.Messaging.json`.
8. Tests: `tests/Encina.UnitTests/Messaging/ContextPropagation/MessageContextEnvelopeTests.cs`, `MessageContextRestorerTests.cs` (real `RequestContextScopeFactory` from `AddEncina`), `tests/Encina.GuardTests/Messaging/ContextPropagation/MessageContextGuardTests.cs`, `tests/Encina.PropertyTests/Messaging/ContextPropagation/MessageContextEnvelopeProperties.cs`.

Files: 14.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina has PersistedRequestIdentity and IRequestContextScopeFactory.RunRestoredAsync (src/Encina/Identity/)
with no production caller. Issue #1164, plan docs/plans/background-request-context-implementation-plan-1164.md.
TASK: Add the envelope codec, the capture helper, the restorer, its metrics and logs, and register EventIds
13300-13349 (the 12200-12999 tail is fully claimed by plans, and 13000-13299 by open plan PRs).
KEY RULES: .NET 10, nullable, ROP; fail closed on a null or bad envelope; never log the actor id or
EncinaError.Message; ids packed 13300, 13301, 13302; re-read the EventId block registry, docs/plans and open PR diffs first.
REFERENCE FILES: src/Encina/Identity/RequestContextScopeFactory.Restore.cs, PersistedRequestIdentity.cs,
src/Encina.Messaging/DeadLetter/DeadLetterOrchestrator.cs, src/Encina/Diagnostics/EventIdRanges.cs.
```

</details>

### Phase 2: Persistence on the 10 providers (pull requests 2 to 19)

> Entities, scripts and stores gain the column before any interface changes, so each pull request builds alone (the order #737 recommends).

<details>
<summary>Tasks</summary>

1. **PRs 2 to 13**, two per package of `Encina.{ADO|Dapper}.{SqlServer|PostgreSQL|MySQL}`:
   - Part A (outbox, inbox): `Outbox/OutboxMessage.cs`, `Inbox/InboxMessage.cs`, `Inbox/InboxMessageFactory.cs` (Design Choice 4), `Outbox/OutboxStore{ADO|Dapper}.cs`, `Inbox/InboxStore{ADO|Dapper}.cs`, `Scripts/001_CreateOutboxMessagesTable.sql`, `Scripts/002_CreateInboxMessagesTable.sql`, `PublicAPI.Unshipped.txt`, the manifest, a changelog fragment, `tests/Encina.IntegrationTests/{ADO|Dapper}/{Db}/Outbox/OutboxStore*Tests.cs` and `Inbox/InboxStore*Tests.cs`, and in the ADO part A of each database `tests/Encina.TestInfrastructure/Schemas/{Db}Schema.cs`. At most 13 files.
   - Part B (scheduled, dead letter): `Scheduling/ScheduledMessage.cs`, `DeadLetter/DeadLetterMessage.cs`, `Scheduling/ScheduledMessageStore*.cs`, `DeadLetter/DeadLetterStore*.cs`, `Scripts/004_CreateScheduledMessagesTable.sql`, `Scripts/029_CreateDeadLetterMessagesTable.sql`, `PublicAPI.Unshipped.txt`, the manifest, a changelog fragment and the two integration test files. 11 files.
   - Column type: `NVARCHAR(MAX)` (SQL Server), `TEXT` (PostgreSQL, MySQL), `NULL`.
2. **PR 14** (`Encina.EntityFrameworkCore`, outbox, scheduled, dead letter): the three entities, their three `*Configuration.cs`, `PublicAPI.Unshipped.txt`, manifest, changelog, `tests/Encina.IntegrationTests/Infrastructure/EntityFrameworkCore/{SqlServer|PostgreSQL|MySQL}/ContextEnvelopeEF*Tests.cs`. 12 files.
3. **PR 15** (EF Core inbox): `Inbox/InboxMessage.cs`, `InboxMessageConfiguration.cs`, `InboxMessageFactory.cs`, PublicAPI, manifest, changelog and the three inbox test files. 9 files.
4. **PR 16** (`Encina.MongoDB`): the four document classes, `OutboxStoreMongoDB.cs` and `ScheduledMessageStoreMongoDB.cs` (both copy fields into a new document), `DeadLetterStoreMongoDB.cs`, PublicAPI, manifest, changelog, four integration test files in `tests/Encina.IntegrationTests/Infrastructure/MongoDB/Stores/`. 14 files.
5. **PR 17** `Encina.Testing.Fakes` (four models, stores that copy fields); **PR 18** `Encina.Testing.Bogus` fakers and `Encina.Testing.FsCheck/ArbitraryMessages.cs`; **PR 19** the test doubles in `tests/` that implement the four message interfaces (a declared identical sweep). Each at most 15 files.

All integration test classes use the shared collections (`ADO-*`, `Dapper-*`, `EFCore-*`, `MongoDB`) with `ClearAllDataAsync` in `InitializeAsync`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Issue #1164 plan, Phase 2. Phase 1 merged. IOutboxMessage, IInboxMessage, IScheduledMessage and
IDeadLetterMessage are NOT changed yet.
TASK: In ONE package per pull request, add string? ContextEnvelope to the concrete message classes, the column
to the scripts or entity configuration, and write and read it in every INSERT, SELECT mapping and copy.
Remove the stored inbox Metadata column only if Design Choice 4 A was chosen.
KEY RULES: identical behavior across providers, only SQL dialect differs; async with CancellationToken; no
migration scripts; integration tests with shared [Collection] fixtures round-trip the value and a null.
REFERENCE FILES: src/Encina.ADO.SqlServer/Outbox/OutboxStoreADO.cs (manual mapping),
src/Encina.MongoDB/Outbox/OutboxStoreMongoDB.cs (document copy), tests/Encina.TestInfrastructure/Schemas/.
```

</details>

### Phase 3: Interfaces and writers (pull requests 20 to 25)

<details>
<summary>Tasks</summary>

1. **PR 20**: `string? ContextEnvelope { get; set; }` on `IOutboxMessage`, `IInboxMessage`, `IScheduledMessage`, `IDeadLetterMessage`; PublicAPI, manifest, changelog. 7 files.
2. **PR 21** (outbox): `OutboxOrchestrator` and `OutboxWriter` take `IRequestContextAccessor` and set the envelope; `MessagingServiceCollectionExtensions.cs`; PublicAPI; manifest; changelog; the test files that construct them (sweep of constructor sites). At most 15 files.
3. **PR 22** (scheduling): the same for `SchedulerOrchestrator` (both `Create` sites). At most 15 files.
4. **PR 23** (inbox): `InboxOrchestrator` takes the accessor and sets the envelope on new rows. At most 15 files.
5. **PR 24** (recoverability): `RecoverabilityContext` gains `PersistedRequestIdentity? Originator { get; init; }`, `FailedMessage` the same; `RecoverabilityPipelineBehavior` sets it from the context; `DelayedRetryScheduler.SerializeContext` writes it into `SerializableRecoverabilityContext`; PublicAPI, manifest, changelog, tests. At most 12 files.
6. **PR 25** (dead letter): `DeadLetterData` (`IDeadLetterMessageFactory.cs`) and `DeadLetterContext` gain `string? ContextEnvelope`; `DeadLetterOrchestrator` writes it; source captures (`OutboxBatchProcessor`, `SchedulerOrchestrator`, `InboxOrchestrator`, `DeadLetterSourceCapture`) copy the **source row's** envelope and tenant, not the processor's ambient context. At most 14 files.

Each registration pull request adds a DI test that builds the provider with `ValidateOnBuild` and `ValidateScopes`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Issue #1164 plan, Phase 3. Phases 1 and 2 merged.
TASK: Add ContextEnvelope to the four interfaces, then make every writer capture it with
MessageContextCapture, one pull request per writer family.
KEY RULES: capture from the ambient IRequestContextAccessor; a dead letter copies the source row's
envelope; no idempotency key, role or claim in the envelope; DI test with ValidateOnBuild.
REFERENCE FILES: src/Encina.Messaging/Outbox/OutboxOrchestrator.cs, OutboxWriter.cs,
Scheduling/SchedulerOrchestrator.cs, Inbox/InboxOrchestrator.cs, Recoverability/, DeadLetter/.
```

</details>

### Phase 4: Dispatch in Encina.Messaging (pull requests 26 to 29)

<details>
<summary>Tasks</summary>

1. **PR 26** (outbox): `OutboxProcessorBase.PublishAsync` runs through `MessageContextRestorer` and calls `encina.Publish(notification, context, ct)`, key = `message.Id.ToString("D")`; the restorer is registered in `MessagingServiceCollectionExtensions.cs`; DI test; manifest; changelog. #1220 Phase 2 adds its marker to the same context. `OutboxOrchestrator.ProcessPendingMessagesAsync` takes a caller callback; its XML documentation states the caller must restore. At most 10 files.
2. **PR 27** (scheduled; needs #735's dispatcher change, which passes an `IRequestContext` to `IScheduledMessageDispatcher.DispatchAsync`): `ScheduledMessageProcessor` wraps each dispatch in the restorer and passes the restored context with #735's occurrence key. At most 8 files.
3. **PR 28** (delayed retry): `DelayedRetryProcessor.DispatchRequestAsync` restores from the stored originator, key per Design Choice 7; `RuntimeTypeRequestDispatcher` gains a context overload; at most 9 files.
4. **PR 29** (dead letter replay, shape per Design Choice 10): `DeadLetterManager.ReplayRequestAsync` restores from the dead letter's envelope and tenant; option A adds the replay worker and its store query and then needs its own provider pull requests before it can start.

Existing outcome handling is unchanged: a restore `Left` is a failed delivery with its error code.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Issue #1164 plan, Phase 4. Writers (Phase 3) merged, so rows carry envelopes.
TASK: Restore the context around each background dispatch and use the explicit Send/Publish overloads.
KEY RULES: one restored scope per message; Left fails the message through the existing retry and dead letter
path; only error codes stored or logged; hosted loops keep their per-iteration catch.
REFERENCE FILES: src/Encina.Messaging/Outbox/OutboxProcessorBase.cs, Scheduling/ScheduledMessageProcessor.cs,
Recoverability/DelayedRetryProcessor.cs, DeadLetter/DeadLetterManager.cs.
```

</details>

### Phase 5: CDC, job adapters and gRPC (pull requests 30 to 33)

<details>
<summary>Tasks</summary>

1. **PR 30** (`Encina.Cdc`): `OutboxCdcHandler` restores from the row's `ContextEnvelope`/`contextEnvelope` (and tenant property) and publishes with the context; `CdcMessagingBridge` follows Design Choice 11 with a per-table tenant on `CdcMessagingOptions`; PublicAPI, manifest, changelog, tests. At most 9 files.
2. **PR 31** (`Encina.Hangfire`) and **PR 32** (`Encina.Quartz`): per Design Choice 12; `ServiceCollectionExtensions.cs`, the two adapters or jobs, `QuartzConstants.cs`, PublicAPI, manifest, changelog, tests. At most 10 files each.
3. **PR 33** (`Encina.gRPC`), **gated on the #3368 result** (maintainer comment on #1164): if host middleware already carries identity and tenant into the bridge, the pull request adds only the proving tests; if not, `GrpcEncinaService` opens one `RunInboundAsync` scope per call from the call headers. The shape of the headers parameter is taken from the spike, and this task is amended then.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Issue #1164 plan, Phase 5. Phases 1 to 4 merged. Check #3368 before touching gRPC.
TASK: Restore or build the request context for CDC, Hangfire, Quartz and gRPC as Design Choices 11 and 12 say.
KEY RULES: a CDC change is never trusted for actor or tenant; recurring jobs run as a declared service;
no GraphQL change.
REFERENCE FILES: src/Encina.Cdc/Messaging/, src/Encina.Hangfire/, src/Encina.Quartz/,
src/Encina.gRPC/GrpcMediatorService.cs.
```

</details>

### Phase 6: Cross-Cutting Integration and Testing (pull requests 34 and 35)

<details>
<summary>Tasks</summary>

1. Each earlier pull request carries its unit, guard, contract and property tests and manifest entries.
2. **PR 34**: AC-015 end-to-end for the six ADO.NET and Dapper providers (`tests/Encina.IntegrationTests/{ADO|Dapper}/{Db}/ContextPropagationTests.cs` and one shared scenario helper): store a notification as user U under tenant T, dispatch from the processor in a fresh scope, assert that the handler and the audit behaviour see U and T; the same for a scheduled message; the inbox row records U and T; and a row of tenant A is never dispatched as tenant B. 7 files.
3. **PR 35**: the same for the three EF Core providers and MongoDB (4 test files and the helper). 5 files.
4. Load and benchmark: justification files (`tests/Encina.LoadTests/Messaging/ContextPropagation.md`, `tests/Encina.BenchmarkTests/Messaging/ContextPropagation.md`): one JSON serialization per write and one scope per dispatch.

**Coverage targets** (current manifest numbers; reached by the tests of the same pull request; guard tests only in `Encina.GuardTests`):

| File | Targets (unit / guard / other) | Justification |
|------|-------------------------------|---------------|
| `ContextPropagation/MessageContextEnvelope.cs` | unit 100, guard 60, property 90 | New; round trip and bad input |
| `ContextPropagation/MessageContextCapture.cs` | unit 100, guard 80 | New; every capture branch |
| `ContextPropagation/MessageContextRestorer.cs` | unit 95, guard 60 | New; guard reaches the argument checks and the bad-envelope path |
| `ContextPropagation/MessageContextMetrics.cs` | unit 95, guard 40 | Counter recording |
| `Outbox/OutboxStoreADO.cs` (SqlServer, MySQL) | integration 92, guard 7 | Round trip |
| `Outbox/OutboxStoreADO.cs` (PostgreSQL) | integration 92, guard 9 | Round trip |
| `Outbox/OutboxStoreDapper.cs` | integration 92, guard 10 | Round trip |
| `Inbox/InboxStoreADO.cs` / `InboxStoreDapper.cs` | integration 95, guard 7 / integration 95, unit 17, guard 13 | Round trip |
| `Scheduling/ScheduledMessageStore{ADO|Dapper}.cs` | integration 90, guard 10 (ADO) or 9 (Dapper) | Round trip |
| `DeadLetter/DeadLetterStore*.cs` (ADO, Dapper) | unit 95 (PostgreSQL 100), guard 8, integration 92 | Round trip |
| `DeadLetter/DeadLetterMessage.cs` (all) | unit 100, guard 75, integration 90 | Auto-property |
| Other provider entity, factory and `*Configuration.cs` files with no targets today | integration 80, guard 0 | New targets; plain data and mapping, no validated parameters |
| `OutboxStoreEF.cs`, `InboxStoreEF.cs` | not changed | Mapping only changes in the configurations |
| `OutboxStoreMongoDB.cs` | unit 100, guard 10, contract 80, property 0, integration 92 | Copy of one field |
| `ScheduledMessageStoreMongoDB.cs`, `DeadLetterStoreMongoDB.cs` | unit 92 guard 10 integration 95; unit 100 guard 8 integration 80 | Copy of one field |
| `OutboxOrchestrator.cs` / `OutboxWriter.cs` | unit 95 guard 85 integration 85 / unit 95 guard 35 contract 95 property 95 integration 95 | Capture lines |
| `OutboxProcessorBase.cs` | unit 88, guard 20, integration 70 | Restore path |
| `OutboxBatchProcessor.cs` | unit 99, guard 15, integration 80 | Capture hand-off |
| `SchedulerOrchestrator.cs` | unit 90, guard 30 | Capture and hand-off |
| `ScheduledMessageProcessor.cs` (no targets today) | unit 85, guard 15, integration 70 | New targets |
| `InboxOrchestrator.cs` | unit 100, guard 30, integration 75 | Capture |
| `RecoverabilityContext.cs` / `FailedMessage.cs` | unit 95 contract 70 property 45 guard 45 / unit 95 guard 45 | One property |
| `RecoverabilityPipelineBehavior.cs` | unit 98, guard 5, contract 65 | One assignment |
| `DelayedRetryScheduler.cs` / `DelayedRetryProcessor.cs` | unit 100 guard 20 contract 100 / unit 95 guard 5 | Envelope and restore |
| `DeadLetterOrchestrator.cs` / `DeadLetterManager.cs` | unit 96 guard 10 integration 40 / unit 97 guard 10 integration 40 | Capture and restore |
| `DeadLetterSourceCapture.cs` | unit 97, guard 25, integration 70 | Copy |
| `MessagingServiceCollectionExtensions.cs` | unit 95, guard 60, integration 70 | Registration |
| `OutboxCdcHandler.cs` | unit 65, guard 15, integration 70 | Restore |
| `GrpcMediatorService.cs` | unit 95, guard 11 | PR 33 |
| Hangfire adapters / Quartz jobs | unit 90 / unit 90 | Restore |

A file touched by a pull request that the table does not name gets targets in that pull request, quoting what its manifest has today and what the new tests reach.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Issue #1164 plan, Phase 6. Phases 1 to 5 merged.
TASK: Prove AC-015 on the 10 providers and add the justification files.
KEY RULES: real databases through the shared [Collection] fixtures; FakeTimeProvider; no Thread.Sleep; assert
the user and tenant seen by a handler and an audit behaviour; measure per-flag coverage and compare with
the table of the plan.
REFERENCE FILES: tests/Encina.IntegrationTests/ADO/Collections.cs, Dapper/Collections.cs,
Infrastructure/EntityFrameworkCore/Collections.cs.
```

</details>

### Phase 7: Documentation & Finalization (pull request 36)

<details>
<summary>Tasks</summary>

1. `docs/features/background-request-context.md` (guide: what is stored, retention, who runs as whom, why a restored user has no roles), `docs/architecture/adr/NNN-persisted-request-context.md` (Design Choices 1 to 7 and the maintainer's answers), `docs/INVENTORY.md`, `ROADMAP.md`, release notes, the `Encina.Messaging` README.
2. XML documentation and PublicAPI lines are in each code pull request, with its changelog fragment `changelog.d/1164-<slug>.added.md` (or `.changed.md`).
3. `dotnet build --configuration Release` with 0 warnings; `dotnet test` with every flag target reached; `crap-gate` passes.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: Issue #1164 plan, Phase 7. All code merged.
TASK: Write the guide and the ADR and update inventory, roadmap and README through docs-writer.
KEY RULES: English only; every identifier verified in src; no hand-typed coverage figures.
REFERENCE FILES: docs/architecture/adr/054-observability-conventions-and-trace-propagation.md,
SPEC-002 REQ-015 and AC-015.
```

</details>

---

## Research

### Standards and specifications

| Source | Relevance |
|--------|-----------|
| SPEC-002 REQ-015, AC-015, P-50 | The requirement and its acceptance test on 10 providers |
| SPEC-002 REQ-061, AC-043 | Tenant column, no cross-tenant background cycle (#737, #739, #760) |
| SPEC-002 REQ-031 | Message id as dispatch idempotency key |
| SPEC-002 REQ-062, AC-044 | Telemetry with tenant attribute and no identifiers |
| ADR-054 D1, D4 | Trace lives in the envelope; tenant tag; no baggage |
| ADR-062 | Error categories |
| GDPR Art. 5(1)(c), Art. 25 | Data minimisation of the persisted actor |

### Existing Encina infrastructure

| Component | Location | Use |
|-----------|----------|-----|
| `IRequestContextScopeFactory.RunRestoredAsync` | `src/Encina/Identity/` | Restore |
| `PersistedRequestIdentity`, `RequestIdentity.ToPersisted` | `src/Encina/Identity/` | Envelope content |
| `IEncina.Send/Publish(request, context, ct)` | `src/Encina/Abstractions/IEncina.cs` | Dispatch |
| `AddEncina` calls `AddEncinaRequestIdentity` | `src/Encina/Core/ServiceCollectionExtensions.cs` | Registration |
| `OutboxProcessorBase`, `OutboxBatchProcessor` | `src/Encina.Messaging/Outbox/` | Outbox path |
| `SchedulerOrchestrator`, `ScheduledMessageProcessor` | `src/Encina.Messaging/Scheduling/` | Scheduled path |
| `DelayedRetryProcessor`, `DeadLetterManager` | `src/Encina.Messaging/` | Retry and replay |
| `OutboxCdcHandler`, `CdcMessagingBridge` | `src/Encina.Cdc/Messaging/` | CDC |

### Event ID allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | new `MessagingContext` 13300-13349, ids 13300-13302 | Core and messaging, current block by option A of #4790: the tail 12200-12999 first, then the next block. On 2026-12-03 the tail is fully claimed by plans on `main` (12200-12949 by feature plans, 12950-12999 by #3027). In 13000-13999, open plan PRs claim 13000-13049 (#4786), 13050-13099 (#4787), 13100-13149 (#4775), 13150-13199 (#4776) and 13200-13299 (#4799, #4800). 13300-13349 is the first slot with no claim in the registry, `docs/plans` or an open PR diff; re-check before Phase 1 |

### Estimated file count

| Category | Files |
|----------|:-----:|
| Provider entities, scripts, stores, factories | about 110 |
| `Encina.Messaging` | about 30 |
| CDC, Hangfire, Quartz, gRPC | about 12 |
| Testing packages and test doubles | about 25 |
| Tests | about 110 |
| Manifests, PublicAPI, changelog, docs | about 45 |

---

## Combined AI Agent Prompts

<details>
<summary>All phases</summary>

```text
PROJECT CONTEXT
Encina, .NET 10 / C# 14, pre-1.0 (no compatibility layers, no migrations). ROP with Either. 10 database
providers. Rules in AGENTS.md.

IMPLEMENTATION OVERVIEW
Issue #1164: persist the originator (PersistedRequestIdentity) with outbox, inbox, scheduled and dead letter
rows in a ContextEnvelope column, capture it in the writers, restore it with RunRestoredAsync around each
background dispatch, and use Send/Publish(request, context, ct). Plan:
docs/plans/background-request-context-implementation-plan-1164.md. Order: phases 1 to 7, one pull request at
most 15 files and 1500 lines, each building alone. Read the maintainer's answers to Design Choices 3, 4, 9,
10, 11, 12 and 13 before starting.

KEY PATTERNS
Fail closed on a missing or invalid envelope; never persist roles, claims or caller keys; never log the actor
id or EncinaError.Message; capture from IRequestContextAccessor; dead letters copy the source envelope; DI
tests with ValidateOnBuild; TimeProvider.

REFERENCE FILES
src/Encina/Identity/, src/Encina.Messaging/Outbox/, Scheduling/, Inbox/, Recoverability/, DeadLetter/,
src/Encina.Cdc/Messaging/, src/Encina.Hangfire/, src/Encina.Quartz/, src/Encina.gRPC/.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | No cached reads; no new lookup |
| 2 | OpenTelemetry | ✅ | Restore counter (Phase 1); trace fields are #176, span tags #175 |
| 3 | Structured Logging | ✅ | 13300-13302 |
| 4 | Health Checks | ❌ N/A | No new dependency |
| 5 | Validation | ✅ | The envelope is validated on read by the codec and `RunRestoredAsync` |
| 6 | Resilience | ❌ N/A | Existing retry and dead letter rules are reused |
| 7 | Distributed Locks | ❌ N/A | No new shared state (row claiming is #1251) |
| 8 | Transactions | ✅ | The envelope is part of the message row, written in the same transaction |
| 9 | Idempotency | ✅ | Design Choice 7 |
| 10 | Multi-Tenancy | ✅ | Design Choice 3; #737, #739, #760 columns |
| 11 | Module Isolation | ⏭️ | #747, #761 (columns), #2442 (module on the persisted identity), all open issues |
| 12 | Audit Trail | ✅ | Background actions are audited with the originator; proven by AC-015 tests |

---

## Prerequisites & Dependencies

| Item | Kind | Note |
|------|------|------|
| #737, #739, #760 | Sibling, same files | Tenant columns; under Design Choice 3 A they must merge before PR 26 and 27 |
| #735 | Required for PR 27 | The dispatcher takes an `IRequestContext` and defines the occurrence key |
| #1220 | Soft | Adds its marker to the outbox context built by PR 26 |
| #3368 | Required for PR 33 | Decides the gRPC work |
| #645 (PR #4787) and #642 (PR #4786) | Interaction | #645 binds each processor cycle to a shard and leaves the 10 stores unchanged, so the envelope columns work per shard. Both edit `OutboxProcessorBase`: rebase. The restored tenant is what #642's tenant routing reads during the dispatch. Dead letter replay across shards is not in either plan |
| #2442, #176, #175, #186, #132 | Later | Extend the same envelope or read from it; ADR-054 requires the envelope before the trace work |
| #738 | Sibling | The saga row's tenant. ADR-054 also lists the saga row for the envelope, but #1164's text does not include sagas |

## Next Steps

1. Maintainer: answer the seven Dilemmas (Design Choices 3, 4, 9, 10, 11, 12, 13) when work starts.
2. Open follow-up issues for: the envelope on saga rows and saga runners (ADR-054 D1); erasure or pseudonymisation of the actor id in pending and dead-lettered rows on a data subject request.
3. Brief pull request 1 first.
