# Implementation Plan: Message Deduplication (Transport-level)

> **Issue**: [#254](https://github.com/dlrivada/Encina/issues/254)
> **Type**: Feature (transport integration; Enterprise Integration Patterns, Idempotent Receiver)
> **Related**: #124 (Inbox deduplication strategies, plan merged), #390, #355, #695, #255, #760 (tenant in the inbox), #2401 and #3452 (inbox claim), #243 (shared integration diagnostics), ADR-001, ADR-021, ADR-048, ADR-054
> **Complexity**: Medium (little code per transport; the design weight is what a broker can and cannot guarantee)
> **Estimated Scope**: ~500 lines of production code + ~1000 lines of tests, in eight pull requests of at most 15 files

## Summary

### What exists today (read on 2026-12-10, `main` `0d0e213da`)

- **Inbox** (`src/Encina.Messaging/Inbox/`) is consumer-side. `InboxPipelineBehavior` handles `IIdempotentRequest`, keys on `IRequestContext.IdempotencyKey`, and `InboxOrchestrator` looks the row up, inserts it (`InboxMessages.MessageId` is the primary key) and caches the response; `MessagePurgeService` deletes expired processed rows.
- **Publishers** stamp a message id, but a caller that passes none gets a new GUID per call, so an application retry is not recognised: SQS (`MessageDeduplicationId` on `SendToFifoQueueAsync`, explicit id else caller id; no content hash), Azure Service Bus (`ServiceBusMessage.MessageId` on `SendToQueueAsync`, `PublishToTopicAsync`, `ScheduleAsync`; no batch method), NATS (`Nats-Msg-Id`), Kafka (`MessageId` header; `EnableIdempotence` defaults to `true`), RabbitMQ (`BasicProperties.MessageId`), MQTT (`MessageId` user property).
- `EncinaAmazonSQSOptions.UseFifoQueues` and `UseContentBasedDeduplication` are declared and read by no code.
- `IDeduplicationConfig`, `IDeduplicatedMessage` and `DeduplicationIdStrategy` do not exist. gRPC and GraphQL are inbound request adapters; they publish nothing to a broker.

### What this adds beyond the Inbox

The Inbox acts after delivery, in the consumer. This feature stops the **broker** keeping a second copy of the same publish, through a deterministic deduplication id that SQS FIFO, Azure Service Bus duplicate detection and NATS JetStream honour inside their windows. The Inbox remains the consumer-side fallback, with limits that Design Choices 1 and 9 state. This plan adds no store (Design Choice 1).

### What this plan delivers

- Namespace `Encina.Messaging.Deduplication` (in `Encina.Messaging`): `DeduplicationIdStrategy`, `IDeduplicatedMessage`, `IDeduplicationConfig`, `TransportDeduplicationIdGenerator`, `TransportDeduplicationGuard`, error codes, logs and telemetry.
- Opt-in wiring in `Encina.AmazonSQS`, `Encina.AzureServiceBus` and `Encina.NATS`; a visible response (Design Choice 11) wherever an id would otherwise be dropped; Inbox fallback shown by an integration test.
- Provider category: messaging transports. No database schema, no new store, no publisher interface change.

## Design Choices

<details>
<summary><strong>1. Where deduplication state lives, and what is added beyond the Inbox</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) No new store: the broker's state for SQS FIFO, ASB and NATS; the existing Inbox as database fallback** | No duplicate of `IInboxStore`; nothing for the 10 database providers | The Inbox is not an atomic claim: a redelivery that overlaps a running first delivery runs the handler again (#2401); its rows are keyed by id alone, not tenant (#760) |
| **B) A new `ITransportDeduplicationStore` on the 10 database providers (insert before publish)** | Producer-side dedup for every transport; the insert is a claim | Duplicates the Inbox; a write per publish; the mark and the publish are not atomic |

### Chosen Option: **A - No new store** (recommended, pending the maintainer)

### Rationale

- A wins while native broker windows plus the Inbox are enough; B wins for a RabbitMQ or MQTT producer that retries across restarts and whose consumer is not Encina. B must insert a unique key `(TenantId, Transport, Destination, DeduplicationId)` (never check-then-insert), expire rows by `TimeProvider` and purge them, scope by tenant, fail closed, cover all 10 providers and have its own plan.
- What the Inbox gives under A: a redelivery **after** the first delivery was processed returns the cached response without running the handler; a concurrent first insert fails on the primary key; a store failure fails the request. What it does not give: a redelivery while the first is still running re-runs the handler (SQS visibility timeout, ASB lock expiry; #2401, #3452), and two tenants with the same id share a row, so the second receives the first's response (#760; Design Choice 12).

**Class:** Dilemma
</details>
<details>
<summary><strong>2. Configuration shape</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IDeduplicationConfig`, implemented by the options of the three supporting transports** | One vocabulary and one generator; no option that does nothing | Broker limits live in each options validator |
| **B) Separate per-transport option sets** | Exposes each broker's real limits | Three shapes for one idea |

### Chosen Option: **A - Shared interface** (recommended, pending the maintainer)

### Rationale

- A wins for applications using more than one broker and matches the acceptance criterion; B wins if broker-specific settings grow.

**Class:** Dilemma
</details>
<details>
<summary><strong>3. A <code>DeduplicationWindow</code> the broker cannot honour</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Fail startup: SQS accepts `null` or exactly 5 minutes; ASB and NATS only `null` (the window is set on the queue or stream)** | No false guarantee | The setting is almost informational |
| **B) Log a warning and ignore it** | One configuration across brokers | An operator may believe a window applies |

### Chosen Option: **A - Fail startup** (recommended, pending the maintainer)

### Rationale

- A wins because a wrong window silently permits duplicates; B wins for a shared configuration file reused by brokers with different limits.

**Class:** Dilemma
</details>
<details>
<summary><strong>4. Default <code>IdStrategy</code></strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `MessageId`** | Matches today's SQS and NATS behaviour | A resend of the same content with new ids is not caught |
| **B) `ContentHash`** | Catches resends | Two identical business messages (two equal payments) are dropped |

### Chosen Option: **A - `MessageId`** (recommended, pending the maintainer)

### Rationale

- A wins because dropping a legitimate message is worse than keeping a duplicate; B wins when producers cannot keep a stable id.

**Class:** Dilemma
</details>
<details>
<summary><strong>5. Content hash input and tenant</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) SHA-256 over length-prefixed (tenant, message type full name, body); with no tenant, `ContentHash` returns `Left` unless `AllowUntenantedContentHash` is set** | Tenants' identical payloads never collapse; fails closed | Single-tenant applications opt out once |
| **B) Hash the body, with the tenant only when present** | No opt-out | A publisher with no tenant context merges tenants on a shared queue and loses messages |

### Chosen Option: **A - Tenant required unless opted out** (recommended, pending the maintainer)

### Rationale

- A wins in a multi-tenant system (a collision is lost data); B wins for a single-tenant application that wants zero configuration. The hash is 64 hex characters, within the SQS and ASB 128 limit.

**Class:** Dilemma
</details>
<details>
<summary><strong>6. <code>MessageId</code> strategy with no stable id</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) With dedup enabled, no explicit id, no `IDeduplicatedMessage` and no `messageId` returns `Left`** | No silent non-deduplication | Callers must pass an id |
| **B) Generate a GUID as today and log a warning (14453)** | No caller change | That publish is not deduplicated |

### Chosen Option: **A - Fail** (recommended, pending the maintainer)

### Rationale

- A wins for an opt-in guarantee; B wins when only the outbox needs dedup and other callers share the publisher. Precedence under every option: explicit `deduplicationId`, then `IDeduplicatedMessage.DeduplicationId`, then the strategy; `Custom` requires `IDeduplicatedMessage`.

**Class:** Dilemma
</details>
<details>
<summary><strong>7. Broker message id versus deduplication id (ASB, NATS)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The deduplication id becomes the broker `MessageId` / `Nats-Msg-Id`; the caller id travels in an `EncinaMessageId` property** | The broker can dedupe; the caller id stays readable | A consumer reading the broker id sees a different value |
| **B) Keep the broker id; only the `MessageId` strategy on ASB and NATS** | Ids never change | `ContentHash`, `Custom` and Design Choice 12 B do not work on two brokers |

### Chosen Option: **A - Replace the broker id** (recommended, pending the maintainer)

### Rationale

- These brokers dedupe only on their message id; B wins if consumers depend on the broker id being the outbox message id.

**Class:** Dilemma
</details>
<details>
<summary><strong>8. Relation to #124, #390, #355 and #695</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Producer and broker side only; #124's hasher is not reused** | No ordering constraint | Two hashers |
| **B) Wait for #124 and reuse its `IContentHasher`** | One hashing rule | Blocks this feature; #124 hashes the request object, not the transport body |

### Chosen Option: **A - Independent** (recommended, pending the maintainer)

### Rationale

- A wins because the broker compares serialized bytes; B wins if the maintainer wants the same id on both sides. #390, #355 and #695 are inbox or cache work and are not touched.

**Class:** Dilemma
</details>
<details>
<summary><strong>9. Inbox fallback integration</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Documentation plus a test: the consumer copies the published id into `IRequestContext.IdempotencyKey` of an `IIdempotentRequest`** | Works today; no new consumer abstraction | Application code does the mapping; the limits of Design Choice 1 apply |
| **B) Ship consumer adapters per transport** | No mapping code | Most transports have no Encina consumer; much larger than this issue |

### Chosen Option: **A - Documented and tested mapping** (recommended, pending the maintainer)

### Rationale

- A wins while Encina transports are mostly publish-only; B wins once they gain consumers (a separate issue). The guide states: sequential redelivery only; overlap re-runs the handler (#2401); the key is not tenant-scoped (#760).

**Class:** Dilemma
</details>
<details>
<summary><strong>10. Rules that hold under every option</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A `Left` from the generator reaches the caller and nothing is sent; every `AddEncina<Transport>` registers what it resolves (`ValidateOnBuild`), and a second call with different dedup settings throws; telemetry carries no `EncinaError.Message`, ids or content** | Complies; nothing silent | A misconfiguration is loud |
| **B) Swallow a generator `Left` and publish** | Availability | A guarantee disappears silently |

### Chosen Option: **A - No silent loss**

### Rationale

- Which conditions yield a `Left` or a warning belongs to Design Choices 3, 5, 6 and 11. No background work and no dead-letter path, so no `DeadLetterSourcePatterns` constant.

**Class:** Settled
**Settled by:** `Left` reaches the caller: ADR-001 and `AGENTS.md` section 3 (errors never swallowed); registration: `AGENTS.md` section 3 (registration completeness); conflicting second call throws: the `AddEncinaServiceIdentity` convention (`src/Encina/Identity/RequestIdentityServiceCollectionExtensions.cs`, a different declaration under the same name fails startup); telemetry: `AGENTS.md` section 3 (`EncinaError.Message`) and ADR-054 (no baggage, no data-bearing keys)
</details>
<details>
<summary><strong>11. An id on a path or transport that cannot apply it</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Left encina.transport_dedup.unsupported` and a warning (14453)** | The caller cannot believe it is deduplicated | A type published on several transports fails on the unsupported ones |
| **B) Publish and warn (14453), stamping the id in the message id field where one exists** | Multi-transport types keep working; a consumer Inbox can use the id | Relies on someone reading the log |

### Chosen Option: **A - Refuse** (recommended, pending the maintainer)

### Rationale

- Covered paths: SQS standard `SendToQueueAsync`, SNS `PublishToTopicAsync`, `SendBatchAsync`, core NATS `PublishAsync` and `RequestAsync` (dedup enabled, or the message is `IDeduplicatedMessage`); `IDeduplicatedMessage` on a transport with dedup disabled; and `IDeduplicatedMessage` on Kafka, RabbitMQ, MQTT, Redis.PubSub and InMemory publishers. A wins for an opt-in guarantee; B wins when one message type fans out to several brokers.
- Limit under both: an ASB queue or topic without duplicate detection ignores `MessageId`, and the client cannot check it without management rights; enabling dedup on ASB logs a warning (14454) saying so.

**Class:** Dilemma
</details>
<details>
<summary><strong>12. Tenant scoping of caller-supplied ids</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Use the caller's id as is; the application must scope it by tenant (documented)** | Ids equal what consumers already see | Two tenants reusing an id lose a message at the broker, or share an inbox row (#760) |
| **B) With a tenant present, the generator sends SHA-256 of (tenant, id); with none, the id as is** | Tenants cannot collide at broker or inbox | The broker id differs from the caller id (Design Choice 7 A keeps it readable) |

### Chosen Option: **B - Tenant-scoped when a tenant exists** (recommended, pending the maintainer)

### Rationale

- B wins because a cross-tenant collision drops data; A wins when consumers must match ids one to one. Under A, `ContentHash` ids still include the tenant (Design Choice 5).

**Class:** Dilemma
</details>

## Implementation Phases

### Delivery order and size

| PR | Phase | Content | Files |
|----|-------|---------|-------|
| D1 | 1 | Log, EventIds, justification files | 10 |
| D2 | 1 | Contracts, generator, guard, Inbox fallback test | 14 |
| D3 | 2 | Remove the unread SQS options | 6 |
| D4 | 2 | Amazon SQS | 15 |
| D5 | 2 | Azure Service Bus | 14 |
| D6 | 2 | NATS | 15 |
| D7 | 2 | Refusal sweep over five publishers (declared identical sweep) | 13 |
| D8 | 3 | Documentation | 6 |

D1 needs #243 PR T2 merged. D4 follows D3; D5, D6 and D7 are independent after D2.

### Phase 1: Logging, Contracts and Generator (D1, D2)

<details>
<summary><strong>Tasks</strong></summary>

1. **D1**: `src/Encina.Messaging/Diagnostics/TransportDeduplicationLog.cs` (`[LoggerMessage]`: 14450 id stamped, 14451 generation failed with error code, 14452 broker duplicate, 14453 id not applied, 14454 broker setting unverified; no ids, content or tenant). Register `MessagingTransportDeduplication = (14450, 14499)`.
2. D1 files: that log; `src/Encina/Diagnostics/EventIdRanges.cs`; `src/Encina/PublicAPI.Unshipped.txt`; `docs/engineering/eventid-block-registry.md`; `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`; `.github/coverage-manifest/Encina.Messaging.json` and `Encina.json`; `tests/Encina.UnitTests/Messaging/Deduplication/TransportDeduplicationLogTests.cs`; `TransportDeduplication.md` justification under `tests/Encina.LoadTests/Messaging/Deduplication/` and `tests/Encina.BenchmarkTests/Messaging/Deduplication/` (stateless).
3. **D2** in `src/Encina.Messaging/Deduplication/`: `DeduplicationIdStrategy.cs` (`MessageId, ContentHash, Custom`); `IDeduplicatedMessage.cs` (`string DeduplicationId`); `IDeduplicationConfig.cs` (`EnableDeduplication`, `TimeSpan? DeduplicationWindow`, `IdStrategy`, `AllowUntenantedContentHash`); `TransportDeduplicationIdGenerator.cs` (constructor `(IRequestContextAccessor, ILogger<...>)`; `Either<EncinaError, Option<string>> Resolve(IDeduplicationConfig config, object message, ReadOnlySpan<byte> body, string? explicitId, string? messageId, string transport)`, `None` when disabled and the message carries no id; `RecordBrokerDuplicate`, `RecordUnverifiedBrokerSetting`; ids over 128 characters or not printable ASCII are `Left`); `TransportDeduplicationGuard.cs` (static `Option<EncinaError> Refuse(object message, bool dedupEnabled, string transport, ILogger logger)`); `TransportDeduplicationErrorCodes.cs` (`missing_id`, `tenant_required`, `custom_id_missing`, `invalid_id`, `unsupported`, prefix `encina.transport_dedup.`). Counter `encina.integration.operations`, pattern `transport_dedup`.
4. D2 other files: `PublicAPI.Unshipped.txt`, manifest `Encina.Messaging.json`, `changelog.d/254-transport-deduplication.added.md`, tests `TransportDeduplicationIdGeneratorTests.cs` (unit), `...GuardTests.cs`, `...ContractTests.cs`, `...PropertyTests.cs` (same inputs same hash; any tenant, type or body change differs), and `tests/Encina.IntegrationTests/Messaging/Deduplication/TransportDeduplicationInboxFallbackTests.cs` (`[Collection("ADO-PostgreSQL")]`, `ClearAllDataAsync`: a `Resolve` result used as `IdempotencyKey` runs the handler once for two sequential deliveries; a failing inbox store returns `Left`).

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina (.NET 10), issue #254, plan docs/plans/message-deduplication-implementation-plan-254.md. #243 T2 merged. Apply the maintainer's answers to Design Choices 1-7, 11, 12 first.
TASK: D1 (log, EventIds 14450-14499, justifications), then D2 (contracts, generator, guard, tests including the Inbox fallback integration test).
KEY RULES: ADR-021, re-check the range; Either<EncinaError, T>; length-prefixed hash segments; no ids, content or tenant in logs or tags; shared collection fixture.
REFERENCE FILES: src/Encina.Messaging/Diagnostics/, src/Encina/Abstractions/IRequestContextAccessor.cs, tests/Encina.IntegrationTests/Messaging/InboxPipelineScenario.cs.
```

</details>

### Phase 2: Transport Implementations (D3 to D7)

<details>
<summary><strong>Tasks</strong></summary>

Common to D4-D6: options implement `IDeduplicationConfig` (default disabled); the extension method calls `AddEncinaRequestIdentity()`, `TryAddSingleton<TransportDeduplicationIdGenerator>()`, validates the window and rejects a second call with different settings; the publisher takes the generator in its constructor; a DI test with `ValidateOnBuild` and `ValidateScopes`; an unchanged ordinary publish when disabled.

1. **D3 `Encina.AmazonSQS`** (6 files): remove `UseFifoQueues` and `UseContentBasedDeduplication` (`AGENTS.md` section 3): `EncinaAmazonSQSOptions.cs`, `PublicAPI.Unshipped.txt`, `EncinaAmazonSQSOptionsTests.cs`, `ServiceCollectionExtensionsTests.cs` (unit), `AmazonSQSGuardTests.cs`, changelog.
2. **D4 `Encina.AmazonSQS`** (15): `AmazonSQSMessagePublisher.cs`, `EncinaAmazonSQSOptions.cs`, `EncinaAmazonSQSOptionsValidator.cs`, `ServiceCollectionExtensions.cs`, `PublicAPI.Unshipped.txt`, `Encina.AmazonSQS.json`; tests `AmazonSQSGuardTests.cs`, `AmazonSQSPublisherContractTests.cs`, `AmazonSQSMessagePublisherBatchTests.cs`, `AmazonSQSMessagePublisherTests.cs`, `AmazonSQSPublisherMessageIdTests.cs`, `EncinaAmazonSQSOptionsValidatorTests.cs`, new `AmazonSQSDeduplicationTests.cs` (including the DI test), `AmazonSQSPublisherIntegrationTests.cs` (two sends with one id deliver once); changelog. FIFO send stamps; the other paths follow Design Choice 11.
3. **D5 `Encina.AzureServiceBus`** (14): `AzureServiceBusMessagePublisher.cs`, `EncinaAzureServiceBusOptions.cs`, new `EncinaAzureServiceBusOptionsValidator.cs`, `ServiceCollectionExtensions.cs`, `PublicAPI.Unshipped.txt`, manifest; tests `AzureServiceBusGuardTests.cs`, `AzureServiceBusPublisherContractTests.cs`, `AzureServiceBusErrorCategoryTests.cs`, `AzureServiceBusPublisherMessageIdTests.cs`, `AzureServiceBusMessagePublisherTests.cs`, new `AzureServiceBusDeduplicationTests.cs` (validator, DI, ids), `AzureServiceBusPublisherIntegrationTests.cs` (or `AzureServiceBusDeduplication.md` if the emulator lacks detection); changelog. `SendToQueueAsync`, `PublishToTopicAsync` and `ScheduleAsync` set `MessageId`.
4. **D6 `Encina.NATS`** (15): `NATSMessagePublisher.cs`, `EncinaNATSOptions.cs`, `EncinaNATSOptionsValidator.cs`, `ServiceCollectionExtensions.cs`, `PublicAPI.Unshipped.txt`, manifest; tests `NATSGuardTests.cs`, `NATSMessagePublisherRequestAsyncTests.cs`, `NATSMessagePublisherRequestPathsTests.cs`, `NATSMessagePublisherTests.cs`, `NATSPublisherMessageIdTests.cs`, `EncinaNATSOptionsValidatorTests.cs`, new `NATSDeduplicationTests.cs`, `NATSJetStreamDeduplicationIntegrationTests.cs`; changelog. `JetStreamPublishAsync` stamps and records `PubAck.Duplicate`; core publish and request follow Design Choice 11.
5. **D7 sweep** (13): `TransportDeduplicationGuard.Refuse` (Design Choice 11) at the start of `ProduceAsync`, `ProduceBatchAsync` and `ProduceWithHeadersAsync` (`KafkaMessagePublisher.cs`); `PublishAsync`, `SendToQueueAsync` and `RequestAsync` (`RabbitMQMessagePublisher.cs`); `PublishAsync` (`MQTTMessagePublisher.cs`, `RedisPubSubMessagePublisher.cs`); `PublishAsync` and `EnqueueAsync` (`InMemoryMessageBus.cs`); one new `*DeduplicationRefusalTests.cs` unit file per package; changelog; `Encina.Redis.PubSub.csproj` and `Encina.InMemory.csproj` add a `ProjectReference` to `Encina.Messaging` (they reference only `Encina` today).

gRPC and GraphQL publish nothing. Kafka's `EnableIdempotence` (issue criterion) is existing behaviour: the default is asserted in `EncinaKafkaOptionsTests.cs` and `ServiceCollectionExtensionsTests.cs` (Kafka), and `ServiceCollectionExtensions.cs` copies it to `ProducerConfig`; it covers only the producer's internal retries in a session, which no test can force. Planned transports (GoogleCloudPubSub, AmazonEventBridge, Pulsar, Redis.Streams, ActiveMQ, Dapr): each of their issues states its behaviour; not verified here.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #254 plan, phase 2, one pull request per row D3-D7. D2 merged.
TASK: do the PR named in the brief with exactly its listed files.
KEY RULES: at most 15 files; never drop an id without signal; fail closed; register every dependency (ValidateOnBuild); never log ids or content; verify broker behaviour against the emulator.
REFERENCE FILES: src/Encina.AmazonSQS/ServiceCollectionExtensions.cs, EncinaAmazonSQSOptionsValidator.cs, src/Encina.NATS/NATSMessagePublisher.cs, tests/Encina.IntegrationTests/MessageBrokers/.
```

</details>

### Phase 3: Documentation and Finalization (D8)

<details>
<summary><strong>Tasks</strong></summary>

1. Through `docs-writer`: `docs/features/message-deduplication.md` (strategies, per-transport table, windows, ASB entity setting, the Inbox limits of Design Choices 1 and 9), new `README.md` for `Encina.AmazonSQS`, `Encina.AzureServiceBus` and `Encina.NATS`, `docs/INVENTORY.md`, `ROADMAP.md`.
2. XML docs with examples; zero warnings; each flag reaches the per-file targets. No ADR unless Design Choice 1 or 7 is answered differently.

</details>
<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #254 plan, phase 3. D1-D7 merged.
TASK: ask docs-writer for the guide, READMEs, INVENTORY and ROADMAP lines; run build and tests; report per-file coverage.
KEY RULES: no hand-typed coverage figures (covref markers); state what each broker does not guarantee.
REFERENCE FILES: docs/features/, .claude/skills/encina-docs/SKILL.md.
```

</details>

## Research

### Relevant Standards & Specifications

| Source | Provision | Use in this feature |
|--------|-----------|---------------------|
| Enterprise Integration Patterns, Idempotent Receiver | A receiver that tolerates duplicate delivery | Inbox fallback |
| Amazon SQS FIFO | `MessageDeduplicationId`, fixed 5-minute interval, at most 128 characters | SQS wiring and validation |
| Azure Service Bus duplicate detection | `MessageId` compared inside the entity's history window, when enabled | ASB wiring |
| NATS JetStream | `Nats-Msg-Id` inside the stream's `Duplicates` window; the ack reports a duplicate | NATS wiring and metric |
| `AGENTS.md` sections 3, 5, 6; ADR-021 | Rules | All phases |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IRequestContextAccessor`, `AddEncinaRequestIdentity` | `src/Encina/Identity/`, `src/Encina/Abstractions/` | Tenant for ids |
| Transport publishers and options | `src/Encina.{AmazonSQS,AzureServiceBus,NATS,Kafka,RabbitMQ,MQTT,Redis.PubSub,InMemory}/` | Wiring and refusal |
| `InboxPipelineBehavior`, `IInboxStore` | `src/Encina.Messaging/Inbox/` | Fallback |
| `IntegrationPatternMetrics` | `src/Encina.Messaging/Diagnostics/` (created by #243) | Counter |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Messaging` | `MessagingTransportDeduplication` = **14450-14499** (14450-14454 used) | 14000-14399 claimed by #124, #126, #243-#246, 14400-14449 by #250; on 2026-12-10 nothing in `EventIdRanges.cs`, the registry, `docs/plans` or open PR diffs claims 14450-14499; re-check before D1 |

### Estimated File Count

| PR | src and PublicAPI | Tests | Manifest | Other | Files |
|----|-------------------|-------|----------|-------|-------|
| D1 | 3 | 2 | 2 | 3 (registry, 2 justifications) | 10 |
| D2 | 7 | 5 | 1 | 1 (changelog) | 14 |
| D3 | 2 | 3 | 0 | 1 | 6 |
| D4 | 5 | 8 | 1 | 1 | 15 |
| D5 | 5 | 7 | 1 | 1 | 14 |
| D6 | 5 | 8 | 1 | 1 | 15 |
| D7 | 5 | 5 | 0 | 3 (changelog, 2 csproj) | 13 |
| D8 | 0 | 0 | 0 | 6 (docs) | 6 |

Per-file targets for new files (percent; precedents in `Encina.Messaging.json` and `Encina.AmazonSQS.json`):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|------|-------|----------|----------|-------------|---------------|
| `TransportDeduplicationIdGenerator.cs` | 95 | 40 | 40 | 70 | 40 | Rules unit tested; guard covers constructor and arguments; the D2 fallback test calls `Resolve` |
| `TransportDeduplicationGuard.cs` | 95 | 50 | 0 | 0 | 0 | Two branches unit tested; guard covers arguments; no interface; integration through transports is not required |
| `EncinaAzureServiceBusOptionsValidator.cs` | 95 | 0 | 0 | 0 | 85 | Same as the SQS validator; guard 0 because internal |
| Enum, interfaces, error codes, log | 0 | 0 | 0 | 0 | 0 | No executable code or source-generated delegates |

Changed files keep their targets, which never go down: SQS publisher 95/10/75/85 (unit/guard/contract/integration), validator integration 85, extensions integration 55; ASB publisher 90/15/90/90, options integration 85, extensions unit 95, guard 95, integration 90; NATS publisher unit 95, guard 15, integration 30, extensions unit 85, guard 55; D7 publishers: Kafka unit 95, guard 15; RabbitMQ unit 95, guard 20; MQTT unit 85, guard 10; Redis.PubSub unit 70, guard 20, integration 85; InMemory unit 80. Each changed method stays at CRAP 10 or below.

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```text
You are implementing issue #254 (transport-level deduplication) in pull requests D1 to D8 of docs/plans/message-deduplication-implementation-plan-254.md, after #243 T2.
PROJECT CONTEXT: Encina, .NET 10, pre-1.0. Transports are mostly publish-only; the Inbox is a consumer-side fallback that does not stop overlapping redeliveries (#2401) and is not tenant-keyed (#760). Edit with Edit/Write only; PublicAPI, manifests, changelog through mechanical-fixer; docs through docs-writer.
IMPLEMENTATION OVERVIEW: D1 log and EventIds. D2 contracts, generator, guard. D3 remove unread SQS options. D4 SQS. D5 Service Bus. D6 NATS. D7 refusal sweep. D8 docs. No new store.
KEY PATTERNS: Either<EncinaError, T>; opt-in; explicit id, then IDeduplicatedMessage, then strategy; tenant in ids; never drop an id silently; unsupported window fails startup; conflicting registration throws; DI tests with ValidateOnBuild; no ids, content or tenant in telemetry. Confirm Design Choices 1-9, 11, 12 first.
REFERENCE FILES: src/Encina.AmazonSQS/, src/Encina.AzureServiceBus/, src/Encina.NATS/, src/Encina.Messaging/Inbox/, src/Encina.Messaging/Diagnostics/.
```

</details>

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ N/A | No reads; a cache-backed inbox check is #695 |
| 2 | OpenTelemetry | ✅ Phases 1, 2 | Shared counter, pattern `transport_dedup`; publisher spans are #725 |
| 3 | Structured Logging | ✅ Phases 1, 2 | EventIds 14450-14454 |
| 4 | Health Checks | ❌ N/A | Existing broker health checks cover the dependency |
| 5 | Validation | ✅ Phase 2 | Options window, id length and characters |
| 6 | Resilience | ❌ N/A | No new external call; stable ids make caller retries safe |
| 7 | Distributed Locks | ❌ N/A | No shared state in Encina |
| 8 | Transactions | ❌ N/A | A publish cannot join a database transaction; the outbox covers that |
| 9 | Idempotency | ✅ Phases 1, 2 | This is the feature; the Inbox claim gap is #2401/#3452 |
| 10 | Multi-Tenancy | ✅ Phase 1 | Tenant in ids (Design Choices 5 and 12); inbox key is #760 |
| 11 | Module Isolation | ❌ N/A | A module-specific id is the application's `IDeduplicatedMessage` |
| 12 | Audit Trail | ❌ N/A | No state change; duplicates are counted |

## Prerequisites & Dependencies

| Prerequisite | Status | Notes |
|--------------|--------|-------|
| #243 PR T2 (shared diagnostics) | Planned | Required before D1 |
| #2401 / #3452 / #760 | Open | Not blockers; the guide states the limits until they merge |
| SNS FIFO topic publishing | Not supported today | Follow-up issue to open when D4 starts |

## Next Steps

1. Link this plan from #254 and ask the maintainer to answer Design Choices 1 to 9, 11 and 12 when work starts.
2. Merge #243 T2, then D1 to D8 in the order above.
3. Maintainer action: update the issue's cross-cutting marks to the matrix above (this plan never comments on an issue).
