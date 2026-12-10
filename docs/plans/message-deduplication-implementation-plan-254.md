# Implementation Plan: Message Deduplication (Transport-level)

> **Issue**: [#254](https://github.com/dlrivada/Encina/issues/254)
> **Type**: Feature (transport integration; Enterprise Integration Patterns, Idempotent Receiver)
> **Related**: #124 (Inbox deduplication strategies, plan merged), #390, #355, #695 (overlapping inbox or cache work), #255 (partitioning), #760 (tenant in the inbox), #243 (shared integration diagnostics), ADR-001, ADR-021, ADR-048, ADR-054
> **Complexity**: Medium (little code per transport; the design weight is what a broker can and cannot guarantee)
> **Estimated Scope**: ~450 lines of production code + ~900 lines of tests, in six pull requests of at most 15 files

---

## Summary

### What exists today (read on 2026-12-10, `main` `0d0e213da`)

- **Inbox** (`src/Encina.Messaging/Inbox/`) is consumer-side. `InboxPipelineBehavior` handles requests marked `IIdempotentRequest`, keys on `IRequestContext.IdempotencyKey`, `InboxOrchestrator` looks the row up and inserts it (`InboxMessages.MessageId` is the primary key) and caches the response; `MessagePurgeService` deletes expired rows. It runs after the broker has delivered and does nothing for a transport the application consumes outside the pipeline.
- **Publishers** stamp a message id on the way out, but a caller that passes none gets a new GUID per call, so an application retry is never recognised: SQS (`MessageDeduplicationId` on `SendToFifoQueueAsync`, explicit id else caller id; no content hash), Azure Service Bus (`ServiceBusMessage.MessageId`), NATS (`Nats-Msg-Id`), Kafka (`MessageId` header; `EnableIdempotence` defaults to `true`), RabbitMQ (`BasicProperties.MessageId`), MQTT (`MessageId` user property).
- `EncinaAmazonSQSOptions.UseFifoQueues` and `UseContentBasedDeduplication` are declared and read by no code.
- `IDeduplicationConfig`, `IDeduplicatedMessage` and `DeduplicationIdStrategy` do not exist. gRPC and GraphQL are request adapters; they publish nothing to a broker. ASP.NET Core reads `X-Idempotency-Key` into the request context.

### What this adds beyond the Inbox

The Inbox stops a **handler** running twice, after delivery, and needs a database write. This feature stops the **broker** keeping a second copy of the same publish, by giving every publish a deterministic deduplication id that SQS FIFO, Azure Service Bus duplicate detection and NATS JetStream honour inside their windows. It does not replace the Inbox: windows are short and four transports have none. Where the two would overlap (a store of seen ids) this plan adds no store (Design Choice 1).

### What this plan delivers

- Namespace `Encina.Messaging.Deduplication` (in `Encina.Messaging`): `DeduplicationIdStrategy`, `IDeduplicatedMessage`, `IDeduplicationConfig`, `TransportDeduplicationIdGenerator`, error codes, logs and telemetry.
- Opt-in wiring in `Encina.AmazonSQS`, `Encina.AzureServiceBus` and `Encina.NATS`; documented behaviour for the other transports; Inbox fallback shown by an integration test.
- Provider category: messaging transports. No database schema, no new store, no publisher interface change.

---

## Design Choices

<details>
<summary><strong>1. Where deduplication state lives, and what is added beyond the Inbox</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No new store: the broker's own state for SQS FIFO, ASB and NATS; the existing Inbox as the database fallback** | No duplicate of `IInboxStore`; nothing for the 10 database providers | Transports with no native support dedupe only at the consumer |
| **B) A new `ITransportDeduplicationStore` on the 10 database providers (insert before publish)** | Producer-side dedup for every transport | Duplicates the Inbox; a write per publish; the mark and the publish are not atomic |

### Chosen Option: **A - No new store** (recommended, pending the maintainer)

### Rationale

- A wins while the Inbox and native broker windows cover the cases. B wins for a RabbitMQ or MQTT producer that retries across restarts and whose consumer is not Encina. If B is chosen, the store must: write atomically by inserting a unique key `(TenantId, Transport, Destination, DeduplicationId)` (a violation means duplicate, never check-then-insert); expire rows by `ExpiresAtUtc` read from `TimeProvider` and purge them through `MessagePurgeService`; scope by tenant; and fail closed (store down returns `Left`, nothing is published). It also needs all 10 providers and its own plan.
- Under A the Inbox gives the same properties: unique `MessageId` primary key (a concurrent insert returns `Left`), purge by `MessagePurgeService`, a store failure fails the request. Tenant is not in `MessageId` (#760), so hashed ids include it (Design Choice 5).

**Class:** Dilemma

</details>
<details>
<summary><strong>2. Configuration shape</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IDeduplicationConfig`, implemented by the options of the three transports that support it (SQS, ASB, NATS)** | One vocabulary and one generator; a transport without support offers no option that does nothing | Broker limits live in each options validator |
| **B) Separate per-transport option sets** | Exposes each broker's real limits | Three shapes for one idea |

### Chosen Option: **A - Shared interface** (recommended, pending the maintainer)

### Rationale

- A wins for applications that use more than one broker and matches the acceptance criterion. B wins if broker-specific settings grow (SQS group id, ASB window set by management API).

**Class:** Dilemma

</details>
<details>
<summary><strong>3. A <code>DeduplicationWindow</code> the broker cannot honour</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Fail startup: SQS accepts `null` or exactly 5 minutes; ASB and NATS accept only `null` (the window is set on the queue or stream)** | No false guarantee | The setting is almost informational |
| **B) Log a warning and ignore it** | One configuration across brokers | An operator believes a window applies when it does not |

### Chosen Option: **A - Fail startup** (recommended, pending the maintainer)

### Rationale

- A wins because a wrong window silently permits duplicates. B wins for a shared configuration file reused by brokers with different limits.

**Class:** Dilemma

</details>
<details>
<summary><strong>4. Default <code>IdStrategy</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `MessageId`** | Matches today's SQS and NATS behaviour | A producer that resends the same content with new ids is not caught |
| **B) `ContentHash`** | Catches resends | Two identical business messages (two equal payments) are dropped |

### Chosen Option: **A - `MessageId`** (recommended, pending the maintainer)

### Rationale

- A wins because dropping a legitimate message is worse than keeping a duplicate the Inbox catches. B wins when producers cannot keep a stable id.

**Class:** Dilemma

</details>
<details>
<summary><strong>5. Content hash input and tenant</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) SHA-256 over length-prefixed (tenant, message type full name, serialized body); with no tenant, `ContentHash` returns `Left` unless `AllowUntenantedContentHash` is set** | Two tenants' identical payloads never collapse into one; fails closed | Single-tenant applications must opt out once |
| **B) Hash the body only, tenant when present** | No opt-out | A background publisher with no tenant context merges tenants on a shared queue and loses messages |

### Chosen Option: **A - Tenant required unless opted out** (recommended, pending the maintainer)

### Rationale

- A wins in any multi-tenant system (a collision is lost data). B wins for a single-tenant application that wants zero configuration. The hash is 64 hex characters, within the SQS and ASB 128-character limit.

**Class:** Dilemma

</details>
<details>
<summary><strong>6. <code>MessageId</code> strategy with no stable id</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) With dedup enabled, a publish with no explicit id, no `IDeduplicatedMessage` and no `messageId` returns `Left`** | No silent non-deduplication; the caller learns at the first publish | Callers must pass an id |
| **B) Generate a GUID as today** | No caller change | The enabled feature does nothing, silently |

### Chosen Option: **A - Fail** (recommended, pending the maintainer)

### Rationale

- A wins for an opt-in guarantee. B wins when dedup is switched on for the outbox only and other callers publish through the same publisher. Precedence under every option: explicit `deduplicationId`, then `IDeduplicatedMessage.DeduplicationId`, then the strategy. `Custom` requires `IDeduplicatedMessage`.

**Class:** Dilemma

</details>
<details>
<summary><strong>7. Broker message id versus deduplication id (ASB, NATS)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The deduplication id becomes the broker `MessageId` / `Nats-Msg-Id`; the caller id travels in an `EncinaMessageId` property** | The broker can dedupe; the caller id stays readable | A consumer that read the broker id sees a different value when `ContentHash` or `Custom` is on |
| **B) Keep the broker id; allow only the `MessageId` strategy on ASB and NATS** | Ids never change | `ContentHash` and `Custom` do not work on two of three brokers |

### Chosen Option: **A - Replace the broker id** (recommended, pending the maintainer)

### Rationale

- These brokers dedupe only on their message id. B wins if consumers depend on the broker id being the outbox message id.

**Class:** Dilemma

</details>
<details>
<summary><strong>8. Relation to #124, #390, #355 and #695</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) This issue stays producer and broker side; content hashing of the stored inbox record (#124) is not reused** | Independent, no ordering constraint | Two hashers (a broker body hash and #124's canonical writer) |
| **B) Wait for #124 and reuse its `IContentHasher`** | One hashing rule | Blocks this feature; #124 hashes the request object, not the transport body |

### Chosen Option: **A - Independent** (recommended, pending the maintainer)

### Rationale

- A wins because the broker compares bytes that are already serialized. B wins if the maintainer wants the same id on both sides so the Inbox and the broker agree. #390, #355 and #695 are inbox or cache work and are not touched.

**Class:** Dilemma

</details>
<details>
<summary><strong>9. Inbox fallback integration</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Documentation plus an integration test: the consumer copies the published deduplication id into `IRequestContext.IdempotencyKey` of an `IIdempotentRequest`** | Works today; no new consumer abstraction | The mapping is the application's code |
| **B) Ship consumer adapters per transport that do the mapping** | No application code | Most transports have no Encina consumer; much larger than this issue |

### Chosen Option: **A - Documented and tested mapping** (recommended, pending the maintainer)

### Rationale

- A wins while Encina transports are mostly publish-only. B wins once the transports gain consumers; that is a separate issue.

**Class:** Dilemma

</details>
<details>
<summary><strong>10. Failure, registration and telemetry rules</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Fail closed and quiet: invalid options throw at startup (eager and `ValidateOnStart`); id generation failure is `Left` and nothing is published; a second `AddEncina<Transport>` with a different dedup setting throws; telemetry carries transport, strategy and outcome only** | Complies; no silent pass | A misconfiguration blocks publishing |
| **B) Publish without an id when generation fails** | Availability | A guarantee silently disappears |

### Chosen Option: **A - Fail closed**

### Rationale

- The rules require it; the feature adds no background work and no dead-letter path, so no `DeadLetterSourcePatterns` constant is added.

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (errors never swallowed; no message content in logs or tags; registration completeness), ADR-001, ADR-054

</details>

## Implementation Phases

### Delivery order and size

| PR | Phase | Content | Files |
|----|-------|---------|-------|
| D1 | 1 | Log class and EventIds | 8 |
| D2 | 2 | Contracts, generator, justifications | 14 |
| D3 | 3 | Amazon SQS | 15 |
| D4 | 3 | Azure Service Bus | 14 |
| D5 | 3 | NATS | 13 |
| D6 | 4 | Inbox fallback test and documentation | 7 |

D1 needs #243 PR T2 merged (shared source and counter). D3 to D5 are independent of each other.

### Phase 1: Logging and EventIds (D1)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.Messaging/Diagnostics/TransportDeduplicationLog.cs` (`internal static partial`, `[LoggerMessage]`): 14450 deduplication id stamped (Debug: transport, strategy), 14451 id generation failed (Error: transport, error code), 14452 broker reported a duplicate (Information: transport). No ids, content or tenant.
2. **Modify** `src/Encina/Diagnostics/EventIdRanges.cs` (`MessagingTransportDeduplication = (14450, 14499)`), `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md`, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`.
3. Manifests `Encina.Messaging.json` and `Encina.json`; unit test `tests/Encina.UnitTests/Messaging/Deduplication/TransportDeduplicationLogTests.cs`.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina (.NET 10). Issue #254, plan docs/plans/message-deduplication-implementation-plan-254.md, phase 1. #243 T2 is merged.
TASK: add TransportDeduplicationLog (14450-14452) and register MessagingTransportDeduplication (14450-14499).
KEY RULES: ADR-021; re-check the registry, docs/plans and open PRs for the range (14000-14449 are claimed by #124, #126, #243-#246 and #250); no ids or content in logs.
REFERENCE FILES: src/Encina.Messaging/Diagnostics/, src/Encina/Diagnostics/EventIdRanges.cs.
```

</details>

### Phase 2: Contracts and Generator (D2)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** in `src/Encina.Messaging/Deduplication/`:
   - `DeduplicationIdStrategy.cs`: `enum DeduplicationIdStrategy { MessageId, ContentHash, Custom }`.
   - `IDeduplicatedMessage.cs`: `string DeduplicationId { get; }`.
   - `IDeduplicationConfig.cs`: `bool EnableDeduplication`, `TimeSpan? DeduplicationWindow`, `DeduplicationIdStrategy IdStrategy`, `bool AllowUntenantedContentHash`.
   - `TransportDeduplicationIdGenerator.cs`: `public sealed class`, constructor `(IRequestContextAccessor contextAccessor, ILogger<TransportDeduplicationIdGenerator> logger)`; `Either<EncinaError, Option<string>> Resolve(IDeduplicationConfig config, object message, ReadOnlySpan<byte> body, string? explicitId, string? messageId, string transport)` (`None` when disabled, so publishers keep today's behaviour) and `void RecordBrokerDuplicate(string transport)`. Ids longer than 128 characters or outside printable ASCII return `Left`.
   - `TransportDeduplicationErrorCodes.cs`: `encina.transport_dedup.missing_id`, `tenant_required`, `custom_id_missing`, `invalid_id`.
2. Telemetry: shared `encina.integration.operations` counter, pattern `transport_dedup`, outcome `stamped`, `failed` or `broker_duplicate`.
3. `PublicAPI.Unshipped.txt`, manifest `Encina.Messaging.json`, `changelog.d/254-transport-deduplication.added.md` through `mechanical-fixer`.
4. Tests in `.../Messaging/Deduplication/`: unit (every strategy, precedence, disabled, tenant rules, invalid ids, counter outcomes with no content), guard (constructor, `Resolve` and `RecordBrokerDuplicate` null and blank arguments), contract (a real `IDeduplicatedMessage` and `IDeduplicationConfig`), property (same inputs give the same hash; any change of tenant, type or body changes it).
5. Justification files `tests/Encina.LoadTests/Messaging/Deduplication/TransportDeduplication.md` and `tests/Encina.BenchmarkTests/Messaging/Deduplication/TransportDeduplication.md` (stateless, no shared mutable state; one SHA-256 per publish only when `ContentHash` is on).

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #254 plan, phase 2. Phase 1 merged. Apply the maintainer's answers to Design Choices 1 to 7 first.
TASK: the enum, the two interfaces, the generator, error codes, unit, guard, contract and property tests, and the two justification files.
KEY RULES: Either<EncinaError, T>; fail closed; length-prefixed hash segments; no ids, content or tenant in logs or tags.
REFERENCE FILES: src/Encina/Abstractions/IRequestContextAccessor.cs, src/Encina.AmazonSQS/AmazonSQSMessagePublisher.cs, docs/plans/message-filter-implementation-plan-250.md.
```

</details>

### Phase 3: Transport Implementations (D3, D4, D5)

<details>
<summary><strong>Tasks</strong></summary>

Common to each transport package: the options class implements `IDeduplicationConfig` (default disabled); the `ServiceCollectionExtensions` method calls `AddEncinaRequestIdentity()`, `TryAddSingleton<TransportDeduplicationIdGenerator>()`, validates the window (Design Choice 3) in the options validator (created where the package has none) and rejects a second call with different dedup settings; the publisher takes the generator as a required constructor parameter; `PublicAPI.Unshipped.txt`, manifest and one `changelog.d/254-<transport>-deduplication.added.md`. A DI test builds the provider with `ValidateOnBuild` and `ValidateScopes`. A `Left` from the generator is returned and nothing is sent. `SQS`, `ASB` and `NATS` publish interfaces do not change.

1. **D3 `Encina.AmazonSQS`**: `SendToFifoQueueAsync` stamps `MessageDeduplicationId` from the generator; standard queues, `PublishToTopicAsync` (SNS FIFO topics are not supported today; open a follow-up issue) and `SendBatchAsync` carry no broker id and are documented. Remove the unread `UseFifoQueues` and `UseContentBasedDeduplication` (`AGENTS.md` section 3; content-based deduplication is an AWS queue attribute), and edit the options, extension and guard tests that name them. Files: 3 src + PublicAPI + manifest + changelog, tests: guard, contract, 3 publisher unit files, extensions, options, new `AmazonSQSDeduplicationTests.cs`, new LocalStack integration test (two sends with one id deliver once).
2. **D4 `Encina.AzureServiceBus`**: every publish method with a `messageId` and every batch method sets `MessageId` (Design Choice 7); with the `MessageId` strategy a batch has no id, so it returns `Left` when dedup is on. Files: 3 src + PublicAPI + manifest + changelog, tests: guard, contract, error category, message id, publisher unit files, new unit file, integration test if the Service Bus emulator fixture supports duplicate detection (otherwise a justification file).
3. **D5 `Encina.NATS`**: `PublishAsync` and `JetStreamPublishAsync` set `Nats-Msg-Id`; a `PubAck.Duplicate` calls `RecordBrokerDuplicate`; core NATS has no window and is documented; request/reply is unchanged. Files: 3 src + PublicAPI + manifest + changelog, tests: guard, 4 publisher unit files, existing JetStream deduplication integration test, new unit file.

Transports without producer-side deduplication get no code (documented in D6): Kafka (`EnableIdempotence` covers only the producer's internal retries within a session, not an application resend), RabbitMQ, Redis.PubSub (fire and forget), MQTT (QoS 2 covers one publish exchange, not a retry), InMemory, gRPC and GraphQL (no broker; use the Inbox). Planned transports (GoogleCloudPubSub, AmazonEventBridge, Pulsar, Redis.Streams, ActiveMQ, Dapr) do not exist yet: each of their feature issues states its native behaviour and, if it has one, implements `IDeduplicationConfig`; not verified here.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #254 plan, phase 3, one pull request per transport. Phase 2 merged.
TASK: wire TransportDeduplicationIdGenerator into the package named in the brief, with options, validation, registration, DI and integration tests.
KEY RULES: at most 15 files; disabled by default means byte-identical publishes; fail closed; register every dependency (ValidateOnBuild); never log ids or content; verify the broker behaviour against the emulator.
REFERENCE FILES: src/Encina.AmazonSQS/ServiceCollectionExtensions.cs, EncinaAmazonSQSOptionsValidator.cs, src/Encina.NATS/NATSMessagePublisher.cs, tests/Encina.IntegrationTests/MessageBrokers/NATS/NATSJetStreamDeduplicationIntegrationTests.cs.
```

</details>

### Phase 4: Inbox Fallback, Documentation and Finalization (D6)

<details>
<summary><strong>Tasks</strong></summary>

0. **Create** `tests/Encina.IntegrationTests/Messaging/Deduplication/TransportDeduplicationInboxFallbackTests.cs` (`[Collection("ADO-PostgreSQL")]`, `ClearAllDataAsync` in `InitializeAsync`): a published id used as `IdempotencyKey` of an `IIdempotentRequest` runs the handler once for two deliveries; a failing inbox store returns `Left`. The D3 to D5 tests already assert that counter and log events carry no ids, content or tenant.
1. Through `docs-writer`: `docs/features/message-deduplication.md` (strategies, per-transport table, windows, Inbox fallback), new `README.md` for `Encina.AmazonSQS`, `Encina.AzureServiceBus` and `Encina.NATS`, `docs/INVENTORY.md`, `ROADMAP.md`.
2. XML docs with examples; `dotnet build --configuration Release` with zero warnings; each flag reaches the per-file targets. No ADR unless Design Choice 1 or 7 is answered differently.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: issue #254 plan, phase 4. D3 to D5 merged.
TASK: the Inbox fallback integration test; ask docs-writer for the guide, READMEs, INVENTORY and ROADMAP lines; run build and tests; report per-file coverage.
KEY RULES: shared collection fixture; no hand-typed coverage figures (covref markers); state what each broker does not guarantee.
REFERENCE FILES: tests/Encina.IntegrationTests/Messaging/InboxPipelineScenario.cs, docs/features/, .claude/skills/encina-docs/SKILL.md.
```

</details>

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| Enterprise Integration Patterns, Idempotent Receiver | A receiver that tolerates duplicate delivery | Inbox fallback |
| Amazon SQS FIFO | `MessageDeduplicationId`, fixed 5-minute interval, at most 128 characters | SQS wiring and validation |
| Azure Service Bus duplicate detection | `MessageId` compared inside the entity's configured history window | ASB wiring; the window is entity configuration |
| NATS JetStream | `Nats-Msg-Id` inside the stream's `Duplicates` window; the publish ack reports a duplicate | NATS wiring and metric |
| `AGENTS.md` sections 3, 5, 6; ADR-021 | Rules | All phases |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IRequestContextAccessor`, `AddEncinaRequestIdentity` | `src/Encina/Identity/`, `src/Encina/Abstractions/` | Tenant for the hash |
| Transport publishers and options | `src/Encina.AmazonSQS/`, `src/Encina.AzureServiceBus/`, `src/Encina.NATS/` | Wiring points |
| `InboxPipelineBehavior`, `IInboxStore` | `src/Encina.Messaging/Inbox/` | Fallback |
| `IntegrationPatternMetrics` | `src/Encina.Messaging/Diagnostics/` (created by #243) | Counter |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | `MessagingTransportDeduplication` = **14450-14499** (14450-14452 used) | 14000-14399 are claimed by #124, #126 and #243 to #246, 14400-14449 by #250; on 2026-12-10 `EventIdRanges.cs`, the block registry, `docs/plans` and the open PR diffs claim nothing in 14450-14499 (14600-14649 is mentioned as free by the open plan PR #5019); re-check before D1 |

### Estimated File Count

| PR | New src | Changed src | Tests | Manifest | Other | Files |
|----|---------|-------------|-------|----------|-------|-------|
| D1 | 1 | 2 | 2 | 2 | 1 (registry) | 8 |
| D2 | 5 | 1 (PublicAPI) | 4 | 1 | 3 (2 justifications, changelog) | 14 |
| D3 | 0 | 4 | 9 | 1 | 1 (changelog) | 15 |
| D4 | 0 | 4 | 7 | 1 | 1 (changelog) + 1 integration or justification | 14 |
| D5 | 0 | 4 | 7 | 1 | 1 (changelog) | 13 |
| D6 | 0 | 0 | 1 | 0 | 6 (docs) | 7 |

If a validator class is added to ASB, D4 reaches 15; nothing else may be added without splitting.

Per-file targets for new files (percent, from `.github/coverage-manifest/Encina.Messaging.json`):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `Deduplication/TransportDeduplicationIdGenerator.cs` | 95 | 40 | 40 | 70 | 40 | Every rule unit tested; guard covers the constructor and arguments; properties cover the hash; the fallback test runs it |
| `Deduplication/DeduplicationIdStrategy.cs`, `IDeduplicatedMessage.cs`, `IDeduplicationConfig.cs`, `TransportDeduplicationErrorCodes.cs` | 0 | 0 | 0 | 0 | 0 | Enum, interfaces and constants, no executable code |
| `Diagnostics/TransportDeduplicationLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated delegates, no logic |

Changed files keep their existing targets (they never go down): `AmazonSQSMessagePublisher.cs` unit 95, guard 10, contract 75, integration 85; `AzureServiceBusMessagePublisher.cs` unit 90, guard 15, contract 90, integration 90; `NATSMessagePublisher.cs` unit 95, guard 15, integration 30; the extension files keep their targets (ASB unit 95, guard 95; NATS unit 85, guard 55). Every changed method stays at CRAP 10 or below: id resolution lives in the generator, not in each publish method.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #254 (transport-level message deduplication) in pull requests D1 to D6, plan docs/plans/message-deduplication-implementation-plan-254.md, after #243 T2.

PROJECT CONTEXT:
Encina, .NET 10, pre-1.0. Transports are mostly publish-only; the Inbox deduplicates handlers after delivery. Edit with Edit/Write only; PublicAPI, manifests and changelog through mechanical-fixer; docs through docs-writer.

IMPLEMENTATION OVERVIEW:
D1 log and EventIds 14450-14499. D2 contracts and generator. D3 SQS. D4 Service Bus. D5 NATS. D6 Inbox fallback test and docs. No new store, no schema change.

KEY PATTERNS:
Either<EncinaError, T>; opt-in, disabled keeps today's behaviour; explicit id, then IDeduplicatedMessage, then strategy; tenant in the content hash; unsupported window fails startup; conflicting duplicate registration throws; DI tests with ValidateOnBuild and ValidateScopes; no ids, content or tenant in telemetry. Confirm Design Choices 1 to 9 first.
REFERENCE FILES:
src/Encina.AmazonSQS/, src/Encina.AzureServiceBus/, src/Encina.NATS/, src/Encina.Messaging/Inbox/, src/Encina.Messaging/Diagnostics/, docs/plans/message-filter-implementation-plan-250.md.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | No reads; a cache-backed inbox check is #695 |
| 2 | OpenTelemetry | ✅ Phases 2, 3 | Shared counter, pattern `transport_dedup`; publisher spans are the transports' own work (#725) |
| 3 | Structured Logging | ✅ Phases 1, 2, 3 | EventIds 14450-14452 |
| 4 | Health Checks | ❌ N/A | The existing broker health checks cover the dependency |
| 5 | Validation | ✅ Phase 3 | Options and id length and characters; payload validation is not part of this feature |
| 6 | Resilience | ❌ N/A | No new external call; the stable id makes the caller's retries safe |
| 7 | Distributed Locks | ❌ N/A | No shared state in Encina |
| 8 | Transactions | ❌ N/A | A publish cannot join a database transaction; the outbox covers that |
| 9 | Idempotency | ✅ Phases 2, 3, 4 | This is the feature; the Inbox remains the consumer guarantee |
| 10 | Multi-Tenancy | ✅ Phase 2 | Tenant is part of the content hash and required by default (Design Choice 5) |
| 11 | Module Isolation | ❌ N/A | A module-specific id is the application's `IDeduplicatedMessage`; no module data is stored |
| 12 | Audit Trail | ❌ N/A | No state change; duplicates are counted |

---

## Prerequisites & Dependencies

| Prerequisite | Status | Notes |
|--------------|--------|-------|
| #243 PR T2 (shared diagnostics) | Planned | Required before D1 |
| SNS FIFO topic publishing | Not supported today | Follow-up issue to open when D3 starts |

---

## Next Steps

1. Link this plan from #254 and ask the maintainer to answer Design Choices 1 to 9 when work starts.
2. Merge #243 T2, then D1, D2, D3 to D5 in any order, D6 last.
3. Maintainer action: update the issue's cross-cutting marks to the matrix above (this plan never comments on an issue).
