# Implementation Plan: Cross-Service Trace Context Propagation

> **Issue**: [#265](https://github.com/dlrivada/Encina/issues/265)
> **Type**: Feature (observability, verification only)
> **Complexity**: Low (one pull request, no `src/` change)
> **Estimated Scope**: 4 files, about 550 lines
> **Milestone**: v0.19.0

---

## Summary

Issue #265 asks for W3C `traceparent` and `tracestate` to cross service boundaries. Every production piece already has an owner, and the issue says no package is changed by the issue itself. This plan delivers the one thing no sibling plan owns: **a proof that a trace survives the whole chain** (request, outbox row, processor, transport publish, broker, consumer) and that no baggage leaves the process on the way. It then lets the maintainer close #265.

**Verified on `origin/main` (2026-12-10)**: `src/` contains no `traceparent`, `ActivityContext` (other than the unrelated Blazor `CircuitInboundActivityContext`), `TextMapPropagator` or `DistributedContextPropagator` use. Nothing in this chain works yet.

**Provider category**: none for this plan. The chain it observes spans the database category (the stored trace, owned by #1164 and #176) and the transport category (owned by #725 and #2385).

**Affected packages**: none (`tests/Encina.IntegrationTests`, `tests/Encina.LoadTests`, `tests/Encina.BenchmarkTests`).

### Owners of the issue's items

| Item | Owner (plan under `docs/plans/`) |
|---|---|
| `IContextPropagator`, `TraceContextConsumer` | #132 (`trace-context-propagation-implementation-plan-132.md`) |
| `RequestTraceContext` on `IRequestContext` | #186 (`request-context-trace-context-implementation-plan-186.md`) |
| Persisted envelope on the 10 database providers | #1164 (`background-request-context-implementation-plan-1164.md`) |
| Capture of the trace, restore in the outbox and scheduled processors | #176 (`messaging-trace-restore-implementation-plan-176.md`) |
| Inject and extract on the transports, spans, instruments | #725 (`transport-opentelemetry-implementation-plan-725.md`) |
| Outbox to broker route | #2385 (`outbox-transport-publisher-implementation-plan-2385.md`) |
| Constants, tenant tag | #177, #2676 |
| Consumers of the five publish-only transports | #1609 |

### How the context travels, per transport

All entries are delivered by the owners above; this plan adds no carrier.

| Transport | Carrier | Outbound | Inbound |
|---|---|---|---|
| RabbitMQ | `BasicProperties.Headers` | #725 | #1609 |
| Kafka | Record headers (`byte[]`) | #725 | #1609 |
| AzureServiceBus | Application properties | #725 | #1609 |
| AmazonSQS | Message attributes | #725 | #1609 |
| NATS | Message headers | #725 | #1609 |
| MQTT | User properties | #725 | #725 |
| Redis.PubSub | `RedisMessageWrapper<TMessage>` JSON fields | #725 | #725 |
| InMemory | In process, with the queued item | #725 | #725 |
| gRPC, GraphQL | HTTP headers | ASP.NET Core | ASP.NET Core; #725 adds a child span |
| GoogleCloudPubSub, AmazonEventBridge, Pulsar, Redis.Streams, ActiveMQ, Dapr (planned) | Message attributes, properties, stream fields or CloudEvents attributes | Plans of #237, #238, #239, #240, #241, #242 | Same plans |

The plans of the six planned transports carry the trace with their own instrumentation, each behind its own pending Dilemma about sharing #725's design. This plan neither depends on that answer nor drives those transports.

---

## Design Choices

<details>
<summary><strong>1. What #265 still delivers</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One test pull request that proves the whole chain, then close the issue** | The issue's title ("cross-service") is proven by an executed test; each sibling proves only its own hop | One more pull request, last in a chain of seven open issues |
| **B) No code: close #265 once #132 and #725 are merged (the maintainer action in the #132 plan)** | Zero cost | #132 and #725 do not drive the outbox, the processor and a consumer together; a broken seam between them goes unnoticed |

**Chosen Option**: A (recommended, pending the maintainer)

### Rationale

#176 tests its processors with unit tests, #725 tests each transport's own publish and delivery, and #2385 tests that a message reaches the broker without looking at its trace. No plan asserts that the trace id written by the request is reachable from the span of the consumer. B wins if the maintainer prefers that the last of those plans carry this assertion instead.

**Class**: Dilemma

</details>

<details>
<summary><strong>2. Breadth of the chain proof</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One database provider (ADO.NET PostgreSQL), Redis.PubSub (has a consumer) and RabbitMQ (publish-only)** | Covers both consumer situations; per-provider and per-transport behaviour is already proven by #1164 and #725 | A seam bug that only appears in another adapter or store is not caught here |
| **B) Every outbox adapter of #2385 and all 10 database providers** | Full matrix | Repeats the matrices of #1164, #725 and #2385; about 80 combinations, several containers and two emulators |

**Chosen Option**: A (recommended, pending the maintainer)

### Rationale

The seam under test (processor span, publish injection, delivery extraction) is shared code, so one representative per shape exercises it. B wins if the maintainer wants a release evidence record per broker.

**Class**: Dilemma

</details>

<details>
<summary><strong>3. How two services are simulated, and which fixtures are used</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One test process; the consumer subscription is created under `ExecutionContext.SuppressFlow()`, so only the broker bytes carry the context; `[Collection("ADO-PostgreSQL")]` plus class fixtures for Redis and RabbitMQ** | Deterministic; reuses the shared database container | Does not prove two operating-system processes |
| **B) Two hosted processes** | Closer to production | Process management in the test, slow and flaky |
| **C) A new collection that owns all three fixtures** | One attribute | Starts a second PostgreSQL container |

**Chosen Option**: A

### Rationale

`Activity.Current` is the only way a context could leak between the two sides, and suppressing the flow removes it. `AGENTS.md` section 9 forbids `IClassFixture` for database fixtures only, and PostgreSQL stays in its shared collection.

**Class**: Trivial

**Settled by**: `AGENTS.md` section 9 (integration test fixtures, deterministic tests)

</details>

<details>
<summary><strong>4. Baggage and personal data</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The test sets a baggage item that looks like personal data on the producer span and asserts it is absent from the broker message, the stored outbox row and every captured span tag** | Guards the data-minimisation rule at the real boundary | One more test |
| **B) Rely on the unit tests of #132** | No cost | They cannot see a transport SDK or a store adding baggage on its own |

**Chosen Option**: A

### Rationale

Baggage can carry personal data, so Encina neither propagates nor persists it. The proof reads the real wire bytes. The test never writes the item to a log.

**Class**: Settled

**Settled by**: ADR-054 D4 (no baggage propagation or persistence); `AGENTS.md` section 3

</details>

<details>
<summary><strong>5. What happens when the chain test finds a missing piece</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Stop; open a `[BUG]` or comment on the owning issue; fix it there with its regression test** | Ownership and per-pull-request limits hold | #265 waits |
| **B) Fix it inside the #265 pull request** | One round trip | Production code in a test-only pull request, with no manifest targets planned |

**Chosen Option**: A

### Rationale

The seams belong to #176, #725 and #2385. One known risk is listed under Prerequisites: the wiring of #176's capture into #1164's envelope builder.

**Class**: Trivial

**Settled by**: `AGENTS.md` section 11 (one issue is one pull request; an identified problem gets an issue)

</details>

---

## Implementation Phases

### Phase 1: Chain proof and justification files (one pull request)

> **Goal**: a trace started by one service is reachable from the consumer span of another, through the outbox and a real broker, with no baggage.

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `tests/Encina.IntegrationTests/Observability/Tracing/CrossServiceTraceHarness.cs`: builds the producer host (`AddEncina*` with the ADO.NET PostgreSQL outbox, an integration event, and the #2385 route and adapter of one transport), an `ActivityListener` for `Encina*` sources plus the test's own source that records stopped spans and completes a `TaskCompletionSource` per awaited span, and a helper that reads the outbox row. Spans are filtered by the test's trace ids because listeners are process-wide.
2. **Create** `tests/Encina.IntegrationTests/Observability/Tracing/CrossServiceTracePropagationIntegrationTests.cs`: `[Collection("ADO-PostgreSQL")]`, `[Trait("Category", "Integration")]`, `[Trait("Database", "PostgreSQL")]`, `IClassFixture<RedisFixture>`, `IClassFixture<RabbitMqFixture>`, `ClearAllDataAsync()` in `InitializeAsync()`. Tests:
   - `OutboxPublish_ThroughRedis_ConsumerSpanLinksBackToTheRequestTrace`: request span R writes the row; the processor span is in a new trace T and links to a span of R's trace; the publish span is in T; the consumer span is in a third trace and links to the publish span (ADR-054 D2).
   - `OutboxPublish_ThroughRabbitMq_BrokerMessageCarriesThePublishSpanContext`: a raw client reads the message; header `traceparent` equals the publish span's context.
   - `OutboxPublish_WithTraceState_PreservesItOnTheWire`: a `tracestate` set on R arrives unchanged.
   - `OutboxPublish_WithoutActiveSpan_DeliversWithoutFailure`: no listener-visible request span; the message is delivered and marked processed.
   - `OutboxPublish_WithBaggageOnRequestSpan_NeverReachesRowBrokerOrSpanTags` (Design Choice 4), run on both transports.
3. **Create** `tests/Encina.LoadTests/Observability/CrossServiceTracePropagation.md` (`# LoadTests - Cross-Service Trace Propagation`, `## Status: Not Implemented`): no code of its own; broker and database round trips dominate; hot paths belong to #132 and #725.
4. **Create** `tests/Encina.BenchmarkTests/Observability/CrossServiceTracePropagation.md` (same format).
5. No `csproj` change (`Encina.IntegrationTests` already references `Encina.Messaging`, `Encina.ADO.PostgreSQL`, `Encina.RabbitMQ` and `Encina.Redis.PubSub`). No changelog fragment: tests only, nothing user-visible (the covering issues ship theirs).
6. After merge: comment on #265 with the owner table and the test names, then the maintainer closes it.

Waiting rules: no `Thread.Sleep`; await the span completion sources with a timeout token.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT:
Encina (.NET 10, C# 14, pre-1.0). Issue #265, plan docs/plans/distributed-trace-propagation-implementation-plan-265.md.
#186, #132, #1164, #176 (both phases), #725 (core helper, RabbitMQ, Redis.PubSub) and #2385 (core, RabbitMQ and
Redis.PubSub adapters) are merged. ADR-054: W3C traceparent and tracestate; a published or batch consumer span is a
new trace with a link; no baggage.

TASK:
1. Check the start gate in "Prerequisites & Dependencies"; stop and report if it fails.
2. Add the harness and the integration tests listed in Phase 1 (names verbatim).
3. Add the LoadTests and BenchmarkTests justification files.
4. Run: dotnet test tests\Encina.IntegrationTests --filter "FullyQualifiedName~CrossServiceTracePropagation"

KEY RULES:
- No src/ change. A failing seam is reported to the owning issue, never patched or worked around in the test.
- Use the real registration methods of the merged packages; never a hand-built substitute for a processor or adapter.
- Only broker bytes may carry context between producer and consumer (ExecutionContext.SuppressFlow on subscribe).
- Never log header values or baggage. No Thread.Sleep. ADO-PostgreSQL stays a collection fixture.

REFERENCE FILES:
- docs/architecture/adr/054-observability-conventions-and-trace-propagation.md
- tests/Encina.TestInfrastructure/Fixtures/RedisFixture.cs, RabbitMqFixture.cs, PostgreSqlFixture.cs
- tests/Encina.IntegrationTests/ADO/Collections.cs
- plans of #1164, #176, #725, #2385
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Content | Use |
|---|---|---|
| W3C Trace Context | `traceparent`, `tracestate` | Values asserted on the wire |
| ADR-054 D1, D2, D4, D5 | Envelope storage, child or link rule, no baggage, release scope | Expected span topology and negative assertions |
| OpenTelemetry messaging conventions | Producer and consumer spans | Names are owned by #177 and #725; the tests match on trace and span ids, not on names |
| GDPR Art. 5(1)(c), Art. 25 | Data minimisation | Baggage assertion |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|---|---|---|
| `PostgreSqlFixture` and the `ADO-PostgreSQL` collection | `tests/Encina.TestInfrastructure`, `tests/Encina.IntegrationTests/ADO/Collections.cs` | Outbox store |
| `RedisFixture`, `RabbitMqFixture` | `tests/Encina.TestInfrastructure/Fixtures/` | Real brokers |
| `OutboxProcessorBase` | `src/Encina.Messaging` | Drives the dispatch (after #176 and #2385) |
| `RedisPubSubMessagePublisher`, `RabbitMQMessagePublisher` | transport packages | Publish and subscribe (after #725) |

### Event ID Allocation

| Package | Range | Notes |
|---|---|---|
| None | None | No production code and no `[LoggerMessage]`; no range is registered or consumed |

### Estimated File Count

| Category | Files | Notes |
|---|---|---|
| Integration tests | 2 | About 450 lines |
| Justification files | 2 | About 80 lines |
| **Total** | **4** | Under the 15-file and 1500-line limits |

### Coverage targets

No file under `src/` is created or modified, so no manifest entry in `.github/coverage-manifest/` is added, changed or lowered, and no per-file per-flag figure applies. The per-file targets of the code the chain executes belong to the plans of #176, #725 and #2385. Unit, guard, contract and property tests are not added: there is no new method, interface or logic here, and the owners test their own.

---

## Combined AI Agent Prompts

<details>
<summary><strong>Complete implementation prompt for all phases</strong></summary>

```text
PROJECT CONTEXT:
Encina is a pre-1.0 .NET 10 library; rules in AGENTS.md. ADR-054 governs trace propagation.

IMPLEMENTATION OVERVIEW:
Issue #265, one test-only pull request: prove that a trace crosses request, outbox row, processor, transport,
broker and consumer, over Redis.PubSub and RabbitMQ with the ADO.NET PostgreSQL outbox, and that baggage never
leaves the process. Add LoadTests and BenchmarkTests justification files. Requires #186, #132, #1164, #176, #725
and #2385 merged.

KEY PATTERNS:
- Shared ADO-PostgreSQL collection; class fixtures only for non-database brokers.
- ActivityListener filtered by the test's trace ids; TaskCompletionSource instead of sleeps.
- Only broker bytes carry context between the two sides.
- A missing seam is reported to its owning issue.

REFERENCE FILES:
docs/plans/distributed-trace-propagation-implementation-plan-265.md and the plans it names.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Trace context is per request; nothing to cache |
| 2 | OpenTelemetry | ✅ | The subject of the Phase 1 proof; spans themselves are delivered by #132, #176, #725 |
| 3 | Structured Logging | ❌ | No production code; trace ids in log scopes follow `Activity` and belong to the covering issues |
| 4 | Health Checks | ❌ | No new dependency; transport health checks are #263 |
| 5 | Validation | ❌ | Parsing an inbound `traceparent` is #132's; no input surface here |
| 6 | Resilience | ❌ | Tracing is best effort and adds no external call |
| 7 | Distributed Locks | ❌ | No shared state |
| 8 | Transactions | ❌ | The trace is written with the outbox row inside #1164's envelope write |
| 9 | Idempotency | ❌ | A trace is not a deduplication key |
| 10 | Multi-Tenancy | ⏭️ | Tenant span tag is #2676, applied to transports by #725 phase 5 |
| 11 | Module Isolation | ❌ | No module scoping of trace context; persisted module identity is #2442 |
| 12 | Audit Trail | ❌ | Tracing is not an audited operation |

---

## Prerequisites & Dependencies

All open on 2026-12-10, in this order: #177, #186 and #132; #1164; #176; #725 (core helper, RabbitMQ and Redis.PubSub pull requests); #2385 (core, RabbitMQ and Redis.PubSub adapters). This plan is last.

**Start gate** (run on the branch before writing tests):

1. #1164's envelope must carry the trace. Its plan says `traceparent` and `tracestate` are added by #176's own plan, while the #176 plan says the call to its capture function is part of #1164's pull request. Check that an outbox row written inside an activity holds that activity's `traceparent`. If it does not, comment on #176 and #1164 and stop (Design Choice 5).
2. `OutboxProcessorBase` starts the linked consumer span (#176 phase 2) on the same path that calls the transport adapter of #2385.
3. The Redis.PubSub delivery of #725 reads the wrapper fields and creates a linked span for a published message.

---

## Next Steps

1. Maintainer answers Design Choices 1 and 2 when work on #265 starts. If 1 is answered B, only the closing comment remains.
2. Check the start gate, then implement Phase 1 in one pull request that closes #265.
