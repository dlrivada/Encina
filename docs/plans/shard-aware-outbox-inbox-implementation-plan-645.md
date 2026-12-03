# Implementation Plan: Shard-Aware Outbox and Inbox

> **Issue**: [#645](https://github.com/dlrivada/Encina/issues/645)
> **Type**: Feature
> **Complexity**: High (10 database providers, 17 pull requests)
> **Estimated Scope**: ~1,400 lines of production code + ~4,500 lines of tests, in pull requests of at most 15 files and 1500 lines
> **Related plans** (cited by issue number): #642 (tenant-aware shard routing, merges first for the tenant resolver), #713 (processor lock), #1251 (row claiming), #737 and #760 (tenant column on outbox and inbox rows), #643 (per-shard resilience)

---

## Summary

Make the outbox and inbox work when the application database is sharded: the outbox row and the inbox row live on the same shard as the entities the request changes, in the same local transaction, and the background processors work through every shard.

**What the code does today (`origin/main` `11eac770c`).**

- `IOutboxStore` and `IInboxStore` (`Encina.Messaging`) have no shard concept. Their 10 provider implementations use the scope's `IDbConnection` (ADO.NET, Dapper), `DbContext` (EF Core) or `IMongoClient` database (MongoDB), and share the scope's transaction through `IDbTransactionAccessor` or the MongoDB session accessor.
- `Encina.Send` and `Stream` create a new DI scope per dispatch (`src/Encina/Dispatchers/Encina.RequestDispatcher.cs`, `src/Encina/Core/StreamDispatcher.cs`) after the request context becomes ambient. `TransactionalOutboxPipelineBehavior<,>` and `InboxPipelineBehavior<,>` take their stores from that scope.
- `OutboxProcessorBase` resolves one store per cycle through the virtual `ResolveOutboxStore`; `MessagePurgeService` and `DeadLetterCleanupProcessor` likewise work on one database.
- Sharding offers `IShardRouter`, `IShardTopologyProvider`, `ShardTopology` and per-provider factories. Nothing binds a request's connection to a shard, and the sharded repositories open their own connections, so entity change and outbox row cannot be atomic today.

**Corrections to the issue text.** The matrix has 10 providers, not 13. #284 and #285 are the bulk operations and soft delete issues, not outbox and inbox. `IInboxStore` has no `HasBeenProcessedAsync`; `InboxOptions` has `MessageRetentionPeriod`, not `DeduplicationWindow`. `AddEncinaSharding<T>` returns `IServiceCollection`, so the `.WithShardedOutbox()` chain cannot exist.

**Not in scope**: scheduled messages and delayed retries per shard (the combination is refused at startup); cross-shard transactions; moving inbox or outbox rows during resharding or tenant promotion (the #642 migrator owns the copy); CDC-based publishing (#646, done).

**Affected packages**: `Encina`, `Encina.Messaging`, `Encina.AspNetCore`, `Encina.Tenancy`, `Encina.ADO.*` (3), `Encina.Dapper.*` (3), `Encina.EntityFrameworkCore`, `Encina.MongoDB`.

**Provider category**: Database (10): ADO.NET x3, Dapper x3, EF Core x3, MongoDB.

---

## Design Choices

<details>
<summary><strong>1. How the messaging stores become shard-aware (Dilemma D1)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Bind the dispatch scope to a shard: the scope's connection, `DbContext` or MongoDB database is the shard's; the 10 existing stores and transaction accessors are used unchanged** | Entity, outbox row and inbox row share one connection and one transaction; no new store classes; `IOutboxStore` and `IInboxStore` are unchanged | The application's data access in a request must use the scoped connection or `DbContext` to be atomic |
| **B) `IShardedOutboxStore` and `IShardedInboxStore` with a `shardId` parameter, 20 new store classes (the issue's shape)** | Explicit shard in every call | Does not by itself put the application's writes in the same transaction; every orchestrator and behavior must learn the shard; 10 providers times two stores |
| **C) One central outbox database** | No change | Loses atomicity with the shard's entity changes; the issue rejects it |

### Chosen Option: **A — a shard-bound scope** (recommended, pending the maintainer)

### Rationale

- A wins when at-least-once delivery per shard is the goal, which is the issue's reason. B wins when one request must write messages for several shards, which no local transaction can make atomic. C is not valid.
- The rest of this plan assumes A. Under B the phases 3 to 8 are replaced and the plan is rewritten before the brief.
- Under A, a scope with no shard gets a connection, context or database that can never open: behaviors resolve their stores when the pipeline is built, so DI resolution cannot be the place that fails. The first use returns `Left` with `encina.sharding.shard_not_bound`.

Mechanism under A (it meets Design Choice 8 and does not exist under another option):

- ADO.NET and Dapper: `AddEncina{ADO|Dapper}ShardedMessaging` calls the existing `Add...(Func<IServiceProvider, IDbConnection>, configure)` overload with a factory that returns the current shard's unopened connection, so `ModuleAwareConnectionFactory` wraps it as today. It throws if an `IDbConnection` is already registered. The startup check resolves the connection in a scope with no shard, calls open on it and requires the `shard_not_bound` failure, which catches a later registration. It does not compare types: in `DevelopmentValidationOnly` mode the module factory returns a `SchemaValidatingConnection` around the unbound one.
- EF Core: `AddEncinaEFCoreShardedMessaging<TContext>(Action<IServiceProvider, DbContextOptionsBuilder, string> configure)` registers `TContext` with `AddDbContext`, passing the shard's connection string, so the application's interceptors and Encina's stay. It throws if `TContext` is already registered.
- MongoDB: a scoped `IMongoDatabaseContext { IMongoClient Client; string DatabaseName; }`, `TryAdd` default from the client and `DatabaseName`, which the sharded registration `Replace`s, so either order works. Replacing the store interface descriptors would not do: the stores are registered by implementation type, and repositories, unit of work and sessions would stay on the default database. Every store, session accessor, unit of work, repository, bulk and module-aware factory reads the context.
- MongoDB constructors: the context is an **optional trailing parameter** (`IMongoDatabaseContext? databaseContext = null`) after the existing ones. When it is null the class builds the default from the client and options it already receives, so existing test and benchmark constructions compile unchanged. DI always passes the registered context; the DI test of pull request 14 proves that every store resolves the replaced one.
- The unbound MongoDB context throws on first use, so stores return `Left`. `MongoDbIndexCreator` creates the indexes (including the unique dead letter source index) in every shard database.

</details>

<details>
<summary><strong>2. Who decides the shard of a dispatch (Dilemma D2)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) An ambient `ICurrentShard` that the dispatcher binds from the `IRequestShardResolver`s (the request implements `IShardable` and the router maps its key; with #642, also the ambient tenant); when no resolver applies, the shard a caller entered is used** | Commands route themselves; entry points (consumers, jobs) can still be explicit | A small hook in the two dispatchers |
| **B) Only the explicit scope: `using (currentShard.Enter(id))` around every call** | No dispatcher change | Every call site must remember it; forgetting it is only found at run time |

### Chosen Option: **A — resolver plus explicit scope** (recommended, pending the maintainer)

### Rationale

- A wins for HTTP and message handlers where the command carries the key. B wins when the application wants no implicit routing.
- A resolver answers with a shard, with "not applicable" (a request that is not `IShardable`; a dispatch with no tenant) or with a `Left` (unknown tenant, unavailable map, router failure), which fails the dispatch. "Not applicable" never fails, so requests that touch no database still run.
- Order: every resolver is asked; two shards that differ are `encina.sharding.shard_resolution_conflict` (`Forbidden`, ADR-062 R6: a tenant or scope conflict). If none applies, the dispatch uses the ambient shard (entered explicitly or by the enclosing work). A resolver's answer wins over an explicit entry outside a request, because the key says where the data lives; Design Choice 4 governs the inside of a request.
- The resolver reads only `IShardable`; the issue's `Metadata["shardKey"]` is expressed by a consumer's command implementing `IShardable`.

</details>

<details>
<summary><strong>3. No shard bound</strong></summary>

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (fail closed when context is missing; a `Left` from a store fails the operation)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Deny: no default shard; a database use without a shard fails** | Nothing is written to a wrong database; requests that touch no database still run | The error surfaces at the first use |
| **B) A default shard** | Never fails | Messages and entities of one tenant can land on another shard |

### Chosen Option: **A — deny, never a default shard**

### Rationale

- The rule holds whatever D1 decides. The code is `encina.sharding.shard_not_bound` (`InvalidRequest`, ADR-062 R3: the shard key is missing); it carries no connection string.

</details>

<details>
<summary><strong>4. A nested dispatch that resolves another shard (Dilemma D3)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Left` `encina.sharding.cross_shard_dispatch` (`Conflict`, ADR-062 R2: invalid for the work in progress) when a dispatch nested inside a `Send` or `Stream` lands on another shard** | No silent partial commit across two databases | A command handler cannot send a command to another shard; it publishes through the outbox, and the delivery handler sends it |
| **B) Allow it: the nested scope uses its own connection and transaction** | Flexible, for example cross-shard reads | The inner shard commits even when the outer transaction rolls back |

### Chosen Option: **A — refuse inside a request** (recommended, pending the maintainer)

### Rationale

- A wins when handlers write; B wins when nested dispatches are mostly queries.
- Under A the binder keeps, apart from `ICurrentShard`, the shard of the `Send` or `Stream` in progress. Every dispatch nested in it must end up on that shard, whether it came from a resolver or from `ICurrentShard.Enter` called inside the handler, so an explicit entry cannot bypass the rule.
- A notification delivery is not a request: the outbox processor enters shard A and publishes, and a delivery handler may send a command for shard B, which runs in its own scope and transaction. This is what makes the A workaround real.
- A handler that creates its own DI scope and uses a database directly is outside dispatch and outside this rule; the documentation says so.

</details>

<details>
<summary><strong>5. How the processors cover the shards (Dilemma D4)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One independent loop per shard of the topology inside the one hosted service, with `MaxConcurrentShards` limiting how many run a cycle at once (1 is the multiplexed mode) and `ShardCycleTimeout` cancelling a cycle that runs too long** | A stalled shard holds a slot only until its timeout; both strategies of the issue with one number | More concurrent database connections |
| **B) One loop that visits the shards in turn** | Simplest, lowest load | A stalled shard delays every shard |
| **C) One hosted service per shard** | Isolation | The topology is known at registration only; a new shard needs a restart |

### Chosen Option: **A — per-shard loops with a concurrency limit** (recommended, pending the maintainer)

### Rationale

- A wins on the issue's acceptance criterion "a shard-1 stall does not affect shard-2". B wins for a few shards and a strict connection budget. C wins only with a fixed topology.
- Independence is bounded, not absolute: with as many stalled shards as slots, the others wait up to `ShardCycleTimeout`. A cycle cancelled by its timeout (not by host stop) is a failed cycle; stores honor the token.
- Each loop reads `IShardTopologyProvider.GetTopology().AllShardIds`. A shard marked inactive receives no new routing but is still drained, so its pending rows are published; the health check reports it. A failure is caught per iteration and logged by code.
- Each cycle creates its DI scope inside `ICurrentShard.Enter(shardId)`, so all eight provider processors work through `OutboxProcessorBase` with no edit.
- With #713, the lock name carries the shard id; whichever merges second adds the suffix. A single-writer guarantee across replicas is #713 and #1251, not this plan.

</details>

<details>
<summary><strong>6. Per-shard settings and checks the issue lists (Dilemma D5)</strong></summary>

**Class:** Dilemma

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The existing `OutboxOptions` and `InboxOptions` apply to every shard; add only the two shard options of Design Choice 5; the existing health checks run once per shard; no lag, stall or inbox duplicate-rate check** | No configuration nobody asked to tune yet; existing validation and checks are reused | No different batch size or retry policy per shard |
| **B) Per-shard overrides of batch size, interval and retries, plus lag, stall and duplicate-rate checks** | Everything the issue sketches | Large option surface and three more checks without a consumer |

### Chosen Option: **A — one option set, existing checks per shard** (recommended, pending the maintainer)

### Rationale

- A wins while shards are homogeneous; B wins when one shard needs its own pace.
- No existing health check is dropped. `PerShardHealthCheck` (`Encina.Messaging`) runs a given check inside a scope of each shard and reports the worst result with shard ids and counts only; it wraps `OutboxHealthCheck`, `InboxHealthCheck`, `SagaHealthCheck` (through the `Encina.AspNetCore` builder methods), the provider connectivity checks of ADO.NET, Dapper and EF Core, and a `PerShardDatabaseHealthMonitor` wraps their `IDatabaseHealthMonitor`. The MongoDB checks ping the singleton client and stay as they are; per-shard reachability remains the sharded health monitor's.

</details>

<details>
<summary><strong>7. Messaging patterns that are not shard-aware yet</strong></summary>

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (errors are never swallowed in background infrastructure; fail closed on missing context)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Refuse the combinations that cannot work: a registered `IScheduledMessageStore` (scheduling and delayed retries), the audit retention and break-the-glass purge hosted services, read/write separation, and database-per-tenant registrations (for example `AddEncinaADOWithTenancy`)** | No background processor silently runs unbound or on a central database | Those features wait for follow-up work |
| **B) Register and let them fail at run time** | Nothing refused | Every cycle fails and scheduled work never runs |

### Chosen Option: **A — refuse at startup**

### Rationale

- Dead letter capture happens in the shard-bound scope, so dead letters are per shard; `DeadLetterCleanupProcessor` joins the shard loop. Operator reads and requeues (`DeadLetterManager`, `OutboxOrchestrator.RequeueExhaustedAsync`) act on the shard the caller entered, which the documentation states.
- Module isolation is not refused: it keeps working (Design Choice 8).
- Follow-up issue for sharded scheduling is opened with this plan's first pull request.

</details>

<details>
<summary><strong>8. Sharding keeps module isolation and never silently falls back to a central or default database</strong></summary>

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (fail closed; registration completeness) and section 6 (module isolation is a cross-cutting function every feature is checked against)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Module isolation keeps working, and a registration that would drop it or send data to a central or default database is impossible or fails at registration or startup, on every provider** | No silent loss of a boundary or of data placement | Some registration orders are refused |
| **B) Let sharding replace the existing registrations and accept what they lose** | Smaller | Module validation disappears and rows can reach the default database with no error |

### Chosen Option: **A — keep isolation, never fall back silently**

### Rationale

- The rule holds under every option of Dilemma D1; how it is met depends on D1 (the mechanism under option A is described in Design Choice 1).
- On every provider a test writes without a bound shard and asserts that nothing reaches the central or default database.

</details>

---

## Implementation Phases

Seventeen pull requests. Order: Phases 1, 2, 3, then 4 to 8 in any order (the three MongoDB pull requests of Phase 7 in order), then 9, 10 and 11. Phase 8 (tenant resolver) also needs #642 pull requests 1 to 3. Every pull request builds alone.

### Phase 1: Shard scope and dispatcher binding (pull request 1)

<details>
<summary>Tasks</summary>

In `Encina`, namespace `Encina.Sharding.Scoping`:

1. `ICurrentShard { string? ShardId { get; } IDisposable Enter(string shardId); }` and `CurrentShard` (`AsyncLocal`, restores the previous value).
2. `IRequestShardResolver { Either<EncinaError, Option<string>> Resolve(object request, IRequestContext context); }` (`None` is "not applicable") and `ShardableRequestShardResolver` (`IShardable` plus `IShardRouter`).
3. Internal `RequestShardBinder`: applies Design Choices 2 and 4, holding the in-progress request's shard in its own `AsyncLocal`; called by `Encina.RequestDispatcher.cs` right after the scope is created and before the handler is resolved. With nothing registered it does nothing. The notification dispatcher is not changed.
4. `StreamDispatcher.cs` is an async iterator, where a value entered inside does not survive `yield`: the binder re-enters the shard around every `MoveNextAsync` and disposal, as `AmbientRequestContext.Flow` does for the request context.
5. `ShardingErrorCodes`: `ShardNotBound`, `CrossShardDispatch`, `ShardResolutionConflict`.
6. `AddEncinaShardScoping()` registration with a startup check that an `IShardRouter` is registered and that only one `ShardTopology` is registered (several `AddEncinaSharding<T>` calls would make binding and processor loops disagree), `PublicAPI.Unshipped.txt`, `Encina.json`, unit tests (binder, resolver, nested dispatch, delivery handler sending to another shard, a nested send from the second stream item), guard tests, changelog `645-shard-aware-messaging.added.md`. 14 files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT
Issue #645, plan docs/plans/shard-aware-outbox-inbox-implementation-plan-645.md. Each dispatch creates its own DI scope.
TASK
Add the shard scope, the resolver and the dispatcher binding of Phase 1.
KEY RULES
Opt-in: without AddEncinaShardScoping the dispatchers behave exactly as before. A binding failure returns Left, never throws.
AsyncLocal restored on dispose. CRAP <= 10 on changed methods.
REFERENCE FILES
src/Encina/Dispatchers/Encina.RequestDispatcher.cs, src/Encina/Core/StreamDispatcher.cs, src/Encina/Sharding/ShardKeyExtractor.cs
```

</details>

### Phase 2: Unbound connection, telemetry and EventIds (pull request 2)

<details>
<summary>Tasks</summary>

1. `Encina/Sharding/Scoping/UnboundShardDbConnection : DbConnection` (open and begin-transaction throw with `ShardNotBound`).
2. EventId range `MessagingSharded = (13050, 13099)`, both registry tables, `EncinaEventIdAllocationTests`.
3. `Encina.Messaging/Diagnostics/ShardedMessagingLog.cs` (ids 13050-13054: shard loop started, shard cycle failed, shard removed, startup combination refused, purge failed for a shard).
4. `OutboxProcessorMetrics`: the batch records take an optional shard id, emitted as the tag name of `ActivityTagNames.ShardId`.
5. PublicAPI (two packages), manifests, unit and guard tests. 12 files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT
Plan #645, Phase 1 merged.
TASK
Add the unbound connection, the log class and the metric tag.
KEY RULES
Re-read docs/engineering/eventid-block-registry.md first; if 13050 was taken use the next free 50 slot and say so. Never log connection strings or EncinaError.Message.
REFERENCE FILES
src/Encina/Diagnostics/EventIdRanges.cs, src/Encina.Messaging/Diagnostics/OutboxProcessorMetrics.cs
```

</details>

### Phase 3: Processors, purge and health per shard (pull requests 3 and 4)

<details>
<summary>Tasks</summary>

Pull request 3:

1. `Encina.Messaging/Sharding/ShardedProcessingOptions` (`MaxConcurrentShards`, default 4, at least 1; `ShardCycleTimeout`, default 1 minute, positive) and internal `ShardLoopRunner` (one loop per shard of `AllShardIds`, `TimeProvider`, per-iteration catch, semaphore, linked timeout token).
2. `AddEncinaShardedMessaging(Action<ShardedProcessingOptions>?)` (neutral registration, calls `AddEncinaShardScoping`) and `ShardedMessagingStartupCheck : IHostedService` (Design Choices 7 and 8; also fails when no provider binding or no `IShardTopologyProvider` is registered).
3. `OutboxProcessorBase`: when `ShardLoopRunner` is registered, run one cycle per shard inside `ICurrentShard.Enter`; otherwise unchanged.
4. PublicAPI, manifest, unit, property (every shard is visited; while fewer shards than the limit are stalled the others progress; a stalled cycle releases its slot at the timeout, with `FakeTimeProvider`), DI and guard tests, and an integration class in `[Collection("Sharding-ADO-PostgreSQL")]` that binds the scoped connection by hand and drains two shards. 12 files.

Pull request 4:

1. `MessagePurgeService` and `DeadLetterCleanupProcessor` use the runner.
2. `Encina.Messaging/Sharding/PerShardHealthCheck` and `PerShardDatabaseHealthMonitor`; `Encina.AspNetCore/Health/HealthCheckBuilderExtensions.cs` wraps the outbox, inbox and saga checks when sharded messaging is registered.
3. PublicAPI, manifests (`Encina.Messaging`, `Encina.AspNetCore`), unit and guard tests, and an integration case purging expired inbox rows and checking health on two shards. 13 files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT
Plan #645, Phases 1 and 2 merged. ResolveOutboxStore is already virtual.
TASK
Make the outbox processor, purge, dead letter cleanup and the existing health checks work per shard, as two pull requests.
KEY RULES
A Left from a store fails that shard's cycle visibly and never reports success. Cancellation propagates. No Thread.Sleep in tests.
REFERENCE FILES
src/Encina.Messaging/Outbox/OutboxProcessorBase.cs, Purge/MessagePurgeService.cs, DeadLetter/DeadLetterCleanupProcessor.cs, Health/OutboxHealthCheck.cs
```

</details>

### Phase 4: ADO.NET shard-bound connection (pull requests 5, 6, 7)

<details>
<summary>Tasks</summary>

Per package (`Encina.ADO.SqlServer`, `PostgreSQL`, `MySQL`):

1. `Sharding/ShardedMessagingServiceCollectionExtensions.AddEncinaADOShardedMessaging(configure, shardOptions)` (Design Choices 1 and 8): calls `AddEncinaADO` with a factory returning an unopened connection from `ShardTopology.GetConnectionString(currentShard.ShardId)`, or `UnboundShardDbConnection`; wraps the provider health check and monitor per shard; calls `AddEncinaShardedMessaging`; throws on an existing `IDbConnection` registration. It never opens synchronously.
2. PublicAPI, manifest, unit, guard, DI test (`ValidateOnBuild`, `ValidateScopes`; a registration before and after is rejected; module isolation on keeps the wrapper), integration class in `[Collection("Sharding-ADO-{Db}")]`: entity and outbox row commit together on one shard, roll back together, the inbox deduplicates on its shard, the processor drains every shard, the health check is healthy; changelog. 8 files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT
Plan #645. The existing ADO stores and DbTransactionAccessor use the scoped IDbConnection.
TASK
Register the shard-bound connection for one database.
KEY RULES
No .GetAwaiter().GetResult(); stores open the connection themselves. Shared fixtures only; ClearAllDataAsync in InitializeAsync.
REFERENCE FILES
src/Encina.ADO.SqlServer/ServiceCollectionExtensions.cs, Sharding/ShardedConnectionFactory.cs
tests/Encina.IntegrationTests/Sharding/Collections.cs
```

</details>

### Phase 5: Dapper (pull requests 8, 9, 10)

<details>
<summary>Tasks</summary>

Same shape as Phase 4 in `Encina.Dapper.{Db}`: `AddEncinaDapperShardedMessaging`, tests in `Sharding-Dapper-{Db}`. 8 files each.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT
Plan #645; Phase 4 is the model.
TASK
Add the Dapper registration for one database.
KEY RULES
Same behavior as ADO.NET; the Dapper stores are not edited.
REFERENCE FILES
src/Encina.Dapper.SqlServer/Sharding/ShardingServiceCollectionExtensions.cs
```

</details>

### Phase 6: EF Core (pull request 11)

<details>
<summary>Tasks</summary>

1. `Sharding/ShardedMessagingServiceCollectionExtensions.AddEncinaEFCoreShardedMessaging<TContext>(configure)` (Design Choices 1 and 8): `AddDbContext<TContext>` with the current shard's connection string, `TryAdd` of `DbContext`, the health check and monitor wrapped per shard; interceptors added by the application or by Encina keep working (a test with an interceptor).
2. `Sharding/UnboundShardConnectionInterceptor : DbConnectionInterceptor`: with no shard, the context fails with `ShardNotBound` before any connection opens.
3. PublicAPI, manifest, three integration classes (`Sharding-EFCore-SqlServer`, `-PostgreSQL`, `-MySQL`), unit, guard, DI test, changelog. 11 files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT
Plan #645. OutboxStoreEF and DbContextTransactionAccessor take the scoped DbContext.
TASK
Bind the scoped context to the current shard.
KEY RULES
One implementation for the three databases. The unbound case never opens a connection.
REFERENCE FILES
src/Encina.EntityFrameworkCore/Sharding/ShardingServiceCollectionExtensions.cs, Outbox/OutboxProcessor.cs, ServiceCollectionExtensions.cs
```

</details>

### Phase 7: MongoDB (pull requests 12, 13 and 14)

<details>
<summary>Tasks</summary>

All constructor changes add the optional trailing `IMongoDatabaseContext? databaseContext = null` of Design Choice 1, so no existing test or benchmark has to change.

Pull request 12 (12 files): `IMongoDatabaseContext.cs` (interface and default), `OutboxStoreMongoDB.cs`, `InboxStoreMongoDB.cs`, `SagaStoreMongoDB.cs`, `DeadLetterStoreMongoDB.cs`, `MongoSessionAccessor.cs`, `UnitOfWorkMongoDB.cs`, `ServiceCollectionExtensions.cs` (repositories, bulk operations, `TryAdd` of the default context), `PublicAPI.Unshipped.txt`, `Encina.MongoDB.json`, `MongoDatabaseContextTests.cs`, changelog. Behavior is unchanged without sharding.

Pull request 13 (10 files): `AuditLogStoreMongoDB.cs`, `OperationAuditStoreMongoDB.cs`, `ReadAuditStoreMongoDB.cs`, `TokenMappingStoreMongoDB.cs`, `PolicyStoreMongo.cs`, `ModuleAwareMongoCollectionFactory.cs`, `PublicAPI.Unshipped.txt`, `Encina.MongoDB.json`, `MongoDatabaseContextStoreTests.cs`, `MongoDatabaseContextStoreGuardTests.cs`. `ScheduledMessageStoreMongoDB` is refused by Design Choice 7. The worker re-greps `IMongoClient` constructors; a store registered by `AddEncinaMongoDB` that this list misses is added while the pull request stays at most 15 files, and otherwise gets its own pull request.

Pull request 14 (11 files):

1. `Sharding/ShardedMessagingServiceCollectionExtensions.AddEncinaMongoDBShardedMessaging()`: `Replace`s the context with the current shard's client and database (one cached client per shard), refuses native `mongos` mode and read/write separation, calls `AddEncinaShardedMessaging`.
2. `MongoDbIndexCreator` creates the indexes in every shard database.
3. `tests/Encina.TestInfrastructure/Fixtures/Sharding/ShardedMongoDbReplicaSetFixture.cs` (one `mongo:7` replica set, three shard databases) and a `Sharding-MongoDB-ReplicaSet` collection in `tests/Encina.IntegrationTests/Sharding/Collections.cs`; the existing `ShardedMongoDbFixture` is a standalone server and cannot run transactions.
4. PublicAPI, manifest, unit, guard, integration (`[Collection("Sharding-MongoDB-ReplicaSet")]`: atomic commit and rollback, per-shard indexes, nothing written to the default database), DI test (both orders), changelog.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT
Plan #645. The MongoDB stores take an IMongoClient and database name in their constructors.
TASK
Introduce IMongoDatabaseContext in all stores as an optional trailing constructor parameter, then bind it to the current shard (three pull requests).
KEY RULES
No row may reach the default database when sharding is on. No client per request: cache one per shard and dispose with the provider.
REFERENCE FILES
src/Encina.MongoDB/Sharding/ShardedMongoCollectionFactory.cs, Outbox/OutboxStoreMongoDB.cs, MongoDbIndexCreator.cs, ServiceCollectionExtensions.cs
```

</details>

### Phase 8: Tenant resolver (pull request 15, after #642)

<details>
<summary>Tasks</summary>

1. `Encina.Tenancy/Sharding/TenantRequestShardResolver : IRequestShardResolver` over `ITenantShardRouter` and `context.TenantId`; no tenant is "not applicable"; a router `Left` is returned unchanged.
2. Registration, PublicAPI, manifest, unit, guard, changelog. 7 files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 8</summary>

```text
CONTEXT
Plan #645; #642 pull requests 1 to 3 are merged.
TASK
Add the tenant-based shard resolver.
KEY RULES
No tenant: not applicable, so non-database requests run; any database use then fails unbound. Never a default shard.
REFERENCE FILES
src/Encina.Tenancy/Sharding/ (from #642), src/Encina/Sharding/Scoping/
```

</details>

### Phase 9: Cross-cutting verification (part of pull requests 3 to 15)

<details>
<summary>Tasks</summary>

1. Telemetry: shard id tag on the outbox instruments and spans; the tenant tag stays as ADR-054 D4 defines.
2. Multi-tenancy: a tenant resolver (Phase 8) and the #737/#760 columns work unchanged on each shard.
3. Idempotency: the integration classes prove one delivery per shard for the same message id.
4. Module isolation: the ADO.NET, Dapper, EF Core and MongoDB binding tests run with it enabled. Audit trail: unchanged behavior.

</details>

<details>
<summary>Prompt for AI Agents — Phase 9</summary>

```text
CONTEXT
Plan #645 matrix.
TASK
Check each integration marked in the matrix against the merged code.
KEY RULES
A missing item is a defect of its phase, fixed there, not a new feature.
REFERENCE FILES
This plan, section Cross-Cutting Integration Matrix
```

</details>

### Phase 10: Load and benchmark (pull request 16)

<details>
<summary>Tasks</summary>

1. `tests/Encina.LoadTests`: 10 shards, 1000 messages each, one shard slow: the others drain.
2. `tests/Encina.BenchmarkTests`: dispatch with and without shard binding. 3 files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 10</summary>

```text
CONTEXT
Plan #645; production code merged.
TASK
Add the load test and benchmark.
KEY RULES
In-memory fakes with FakeTimeProvider for the slow shard; BenchmarkSwitcher; outputs under artifacts/.
REFERENCE FILES
tests/Encina.LoadTests, tests/Encina.BenchmarkTests
```

</details>

### Phase 11: Documentation (pull request 17)

<details>
<summary>Tasks</summary>

1. `docs/features/shard-aware-outbox-inbox.md` (Mermaid flow, what is atomic, operator actions per shard, resharding warning for inbox deduplication), `Encina.Messaging` README, `docs/INVENTORY.md`; written by `docs-writer`.
2. ADR for the shard-bound scope; number assigned when the ADR pull request opens.
3. Build and test verification: 0 warnings; every flag reaches its manifest target.

</details>

<details>
<summary>Prompt for AI Agents — Phase 11</summary>

```text
CONTEXT
Plan #645; feature merged.
TASK
Document it with the encina-docs skill.
KEY RULES
One Diataxis quadrant per page, verified identifiers, no hand-typed figures, no emojis.
REFERENCE FILES
.claude/skills/encina-docs/SKILL.md
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | Relevance |
|--------|-----------|
| Transactional outbox and idempotent receiver (Enterprise Integration Patterns) | Row and state change in one local transaction per database |
| ADR-048, ADR-050, ADR-052, ADR-054, ADR-062 | Inbox transaction boundary, module requirements, lock contract, telemetry, error categories |
| `AGENTS.md` sections 3, 5, 6, 7 | Fail closed, providers, cross-cutting check, EventIds |
| NServiceBus, MassTransit, Debezium (named in the issue) | Outbox per database, captured or processed per instance |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `IOutboxStore`, `IInboxStore` and the 10 implementations | `Encina.Messaging`, providers | Used unchanged |
| `OutboxProcessorBase.ResolveOutboxStore`, `OutboxBatchProcessor` | `Encina.Messaging` | Per-shard cycles |
| `IDbTransactionAccessor`, `ITransactionLeaseSource` | `Encina.Messaging/Transactions` | One transaction per shard |
| `ShardTopology`, `IShardTopologyProvider`, `IShardRouter`, `IShardable` | `Encina/Sharding` | Shard list, routing, request key |
| `ShardTopology.GetConnectionString`, the `Func<IServiceProvider, IDbConnection>` overload of `AddEncinaADO` and its Dapper twin, `ShardedMongoCollectionFactory` | core and providers | Binding; the Mongo factory shows how a client per shard is cached |
| `PerShardHealthCheck` inputs: `OutboxHealthCheck`, `InboxHealthCheck`, `SagaHealthCheck`, `IDatabaseHealthMonitor` | `Encina.Messaging`, providers | Wrapped per shard |
| `Sharding-*` test collections | `tests/Encina.IntegrationTests/Sharding/Collections.cs` | Real shards |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | new `MessagingSharded` 13050-13099 | Core and messaging area. Under the #4790 rule the 12000-12999 tail is filled first; every 50-id slot from 12200 to 12999 is claimed by a plan on `main`; 13000-13049 is `TenancySharding` (#642), so 13050 is the first free slot. No other claim in the registry, `src/`, `docs/plans` or open pull request diffs on 2026-12-03; re-check before registering |

### Estimated File Count

| Pull request | Files | Names |
|--------------|-------|-------|
| 1 shard scope | 14 | `ICurrentShard.cs`, `CurrentShard.cs`, `IRequestShardResolver.cs`, `ShardableRequestShardResolver.cs`, `RequestShardBinder.cs`, `ShardScopingServiceCollectionExtensions.cs`, `ShardingErrorCodes.cs`, `Encina.RequestDispatcher.cs`, `StreamDispatcher.cs`, PublicAPI, `Encina.json`, unit tests, guard tests, changelog |
| 2 unbound and telemetry | 12 | The files of Phase 2 |
| 3 processor fan-out | 12 | `ShardedProcessingOptions.cs`, `ShardLoopRunner.cs`, `ShardedMessagingServiceCollectionExtensions.cs`, `ShardedMessagingStartupCheck.cs`, `OutboxProcessorBase.cs`, PublicAPI, manifest, unit, property, DI, guard, integration |
| 4 purge and health | 13 | The files of Phase 3, pull request 4 |
| 5-10 ADO.NET and Dapper | 8 each | Registration, PublicAPI, manifest, unit, guard, DI, integration, changelog |
| 11 EF Core | 11 | The files of Phase 6 |
| 12, 13, 14 MongoDB | 12, 10, 11 | Phase 7 lists |
| 15, 16, 17 | 7, 3, 4 | Tenant resolver, load and benchmark, documentation |

### Coverage targets (per file, set in the same pull request)

| File | unit | guard | integration | Justification (manifest numbers on `11eac770c`) |
|------|------|-------|-------------|---------------------------------------------------|
| `Encina/Sharding/Scoping/*` (binder, resolver, current shard) | 98 | 30 | 0 | As `HashShardRouter` (98 / 30); no external dependency, so no integration target |
| `UnboundShardDbConnection.cs` | 90 | 10 | 0 | Members that only throw; guard reaches the constructor |
| `Dispatchers/Encina.RequestDispatcher.cs` (modified) | 90 | 20 | 0 | No per-file entry; `Encina.NotificationDispatcher.cs` is unit 90; guard is the package target 20 |
| `Core/StreamDispatcher.cs` (modified) | 100 | 60 | 0 | Unchanged numbers of its entry (100 / 60, contract 76) |
| `OutboxProcessorBase.cs` (modified) | 88 | 20 | 70 | Same numbers as its entry (88 / 20 / 70) |
| `MessagePurgeService.cs`, `DeadLetterCleanupProcessor.cs` (modified) | 85, 92 | 15, 14 | 75, 0 | Entries: purge unit 85 and integration 75 (guard 15 is added, its constructor checks three arguments); cleanup unit 92 and guard 14, with no database path of its own to prove in integration |
| `OutboxProcessorMetrics.cs` (modified) | 90 | 0 | 0 | Entry is unit 90; no guard clauses |
| `ShardLoopRunner.cs`, options, startup check, `PerShardHealthCheck.cs`, `PerShardDatabaseHealthMonitor.cs` | 95 | 20 | 0 | Pure logic with fakes; package guard target 20 |
| `ShardScopingServiceCollectionExtensions.cs` | 95 | 40 | 0 | Registration and startup check; guard reaches the argument checks |
| `ShardingErrorCodes.cs` (modified) | 70 | 0 | 0 | No per-file entry; constants only, entry added with unit 70 (package target) |
| `EventIdRanges.cs` (modified) | 95 | 0 | 0 | Its entry is unit 95; constants only |
| `HealthCheckBuilderExtensions.cs` (modified) | 80 | 20 | 0 | New sharded branch covered by unit tests; guard reaches the builder argument checks |
| `OutboxStoreMongoDB.cs`, `InboxStoreMongoDB.cs` (modified) | 100, 92 | 10, 10 | 92, 95 | The numbers of their entries |
| `SagaStoreMongoDB.cs`, `DeadLetterStoreMongoDB.cs`, `MongoSessionAccessor.cs` (modified) | 92, 100, 95 | 12, 8, 2 | 95, 80, 75 | The numbers of their entries |
| Mongo `ServiceCollectionExtensions.cs`, `MongoDbIndexCreator.cs` (modified) | 55, 80 | 2, 10 | 20, 0 | The numbers of their entries; the integration class of pull request 14 only adds coverage |
| `IMongoDatabaseContext.cs` and default | 100 | 10 | 50 | New, two members |
| `UnitOfWorkMongoDB.cs` (modified) | 85 | 10 | 85 | The numbers of its entry |
| `AuditLogStoreMongoDB.cs` (modified) | 30 | 10 | 0 | Its entry has only integration 0; the new constructor branch gets the package targets (unit 30, guard 10) |
| `OperationAuditStoreMongoDB.cs`, `ReadAuditStoreMongoDB.cs` (modified) | 30, 30 | 10, 10 | 80, 85 | Entry integration numbers; unit and guard at the package targets, reached by the pull request 13 tests |
| `TokenMappingStoreMongoDB.cs` (modified) | 35 | 27 | 40 | The numbers of its entry |
| `PolicyStoreMongo.cs`, `ModuleAwareMongoCollectionFactory.cs` (modified) | 30, 30 | 10, 10 | 30, 30 | No per-file entry; the package targets (unit 30, guard 10, integration 30) |
| `ShardedMessagingLog.cs` | 0 | 0 | 0 | Generated logger code |
| Provider `ShardedMessagingServiceCollectionExtensions.cs` (ADO, Dapper) | 90 | 40 | 70 | New file proven end to end; existing provider `ServiceCollectionExtensions.cs` files are unit 52-60 |
| EF Core registration and interceptor | 90 | 40 | 70 | Same shape |
| MongoDB registration | 85 | 30 | 65 | As `ShardedMongoCollectionFactory` (55 / 30 / 65), unit raised because the factory lambdas run without a server |
| `TenantRequestShardResolver.cs` | 100 | 40 | 0 | Two collaborators, both mockable |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT
Encina: .NET 10 mediator and data library, pre-1.0, ROP, 10 database providers, messaging patterns optional.

IMPLEMENTATION OVERVIEW
Issue #645, plan docs/plans/shard-aware-outbox-inbox-implementation-plan-645.md. A dispatch scope is bound to a shard; the existing
outbox and inbox stores work on that shard unchanged; processors, purge, dead letter cleanup and the existing health checks cover every
shard; module isolation keeps working. Seventeen pull requests in the order of the plan; the tenant resolver needs #642.

KEY PATTERNS
Opt-in; fail closed without a shard; no synchronous open; per-iteration catch in background loops; EventIds 13050-13099 registered first;
shared Sharding-* fixtures; per-file coverage targets from the plan; guard tests in Encina.GuardTests.
Maintainer Dilemmas D1 to D5 must be answered before the worker brief.

REFERENCE FILES
src/Encina/Dispatchers/, src/Encina/Sharding/, src/Encina.Messaging/Outbox/, provider Sharding folders
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Write path; no read worth caching |
| 2 | OpenTelemetry | ✅ | Shard id tag on outbox instruments (Phase 2) |
| 3 | Structured Logging | ✅ | `ShardedMessagingLog`, range 13050-13099 |
| 4 | Health Checks | ✅ | The existing checks run per shard through `PerShardHealthCheck`; shard reachability stays with the sharded database health monitor |
| 5 | Validation | ✅ | Options validation and the startup check |
| 6 | Resilience | ⏭️ | Per-shard circuit breakers are #643 (open); retries per message are unchanged |
| 7 | Distributed Locks | ⏭️ | #713 and #714 (open) own the processor and inbox locks; the name gains the shard id |
| 8 | Transactions | ✅ | One local transaction per shard through the existing accessors |
| 9 | Idempotency | ✅ | The inbox deduplicates on the shard of the message |
| 10 | Multi-Tenancy | ✅ | Tenant resolver (Phase 8) over #642 |
| 11 | Module Isolation | ✅ | The binding sits under the module-aware connection, context and collection factories (Design Choices 1 and 8) |
| 12 | Audit Trail | ❌ | No configuration or data change that is not already audited by its own pattern |

---

## Prerequisites & Dependencies

- #642 pull requests 1 to 3 before Phase 8 only; the rest of this plan does not need #642. #642 needs nothing from this plan.
- Advisable, not required: #2667 and #713 (processor locks), #737 and #760 (tenant columns), #2401 (concurrent inbox delivery).
- Follow-up to open with pull request 1: sharded scheduling and delayed retries.

---

## Next Steps

1. Maintainer answers Dilemmas D1 to D5 when work on #645 starts; add `## Maintainer Decisions`.
2. Adversarial review sets the `Verified` lines of the Settled choices.
3. Brief one worker per pull request, in the order of Implementation Phases.
