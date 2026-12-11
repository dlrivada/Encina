# Implementation Plan: Cross-Service Trace Context Propagation

> **Issue**: [#265](https://github.com/dlrivada/Encina/issues/265)
> **Type**: Feature (observability)
> **Complexity**: Medium (nine pull requests, last in a chain of open issues)
> **Estimated Scope**: about 50 files, 1,800 lines
> **Milestone**: v0.19.0

## Summary

Issue #265 asks for W3C `traceparent` and `tracestate` to cross service boundaries. Sibling plans own most of it, but not all. This plan builds the seams nobody owns, proves the whole chain (request, outbox row, processor, transport publish, broker, consumer) and documents the carriers. Closing #265 as covered by #132 and #725 alone is not viable while the seams are open.

**Verified on `origin/main` (2026-12-10)**: `src/` contains no `traceparent`, `TextMapPropagator` or `DistributedContextPropagator` use. Nothing in this chain works yet.

### Unowned seams

| Seam | Why nobody owns it |
|---|---|
| The stored row carries the trace | #1164 `:22` leaves the two envelope fields to #176; #176 leaves "envelope fields" to #1164; #132 assigns them to #176. #176 says #1164's pull request calls `MessageTraceCapture`, which #1164's plan never names, and #176 phase 1 needs the #1164 envelope first |
| The processor restores it | #176 consumes `restoredContext.TraceContext` "that #1164 restores"; #1164 restores identity, tenant, correlation and causation only |
| The processor span covers the transport branch | #176 wraps `encina.Publish`; #2385 turns that call into a route branch; neither names the other's change |
| Inbound context of RabbitMQ, Kafka, NATS, AzureServiceBus, AmazonSQS | #725 hands the consumer side to #1609; #1609 lists metadata propagation, `traceparent` included, under "Not covered here" |

**Provider category**: transport (Phase 3: the five publish-only packages). No database provider code changes: the envelope is one opaque JSON string that #1164 adds to the 10 providers, so the two fields need no column, script or SELECT change.

**Affected packages**: `Encina.Messaging`, `Encina.RabbitMQ`, `Encina.Kafka`, `Encina.NATS`, `Encina.AzureServiceBus`, `Encina.AmazonSQS`, tests, one guide page.

### Owners of the other items

| Item | Owner (plan under `docs/plans/`) |
|---|---|
| `IContextPropagator`, `TraceContextConsumer` | #132 (`trace-context-propagation-implementation-plan-132.md`) |
| `RequestTraceContext` on `IRequestContext` | #186 (`request-context-trace-context-implementation-plan-186.md`) |
| Envelope column and identity restore on the 10 providers | #1164 (`background-request-context-implementation-plan-1164.md`) |
| `MessageTraceCapture`, `MessagingTraceDispatch`, processor consumer span | #176 (`messaging-trace-restore-implementation-plan-176.md`) |
| Outbound injection on the transports; inbound on MQTT, Redis.PubSub, InMemory | #725 (`transport-opentelemetry-implementation-plan-725.md`) |
| Outbox to broker route | #2385 (`outbox-transport-publisher-implementation-plan-2385.md`) |
| Constants, tenant tag | #177, #2676 |
| Subscriptions and dead letter of the publish-only transports | #1609 (not their trace context) |
| Carrier guidance per transport | This plan, Phase 5 |

The trace restore of saga steps, delayed retry and dead letter replay is left by #176 to an issue file (`trace-restore-saga-retry-replay.md`); no such issue was found on GitHub by title search. It is outside the transport acceptance of #265.

### How the context travels, per transport

| Transport | Carrier | Outbound | Inbound |
|---|---|---|---|
| RabbitMQ | `BasicProperties.Headers` | #725 | Phase 3 |
| Kafka | Record headers (`byte[]`) | #725 | Phase 3 |
| AzureServiceBus | Application properties | #725 | Phase 3 |
| AmazonSQS | Message attributes | #725 | Phase 3 |
| NATS | Message headers | #725 | Phase 3 |
| MQTT | User properties | #725 | #725 |
| Redis.PubSub | `RedisMessageWrapper<TMessage>` JSON fields | #725 | #725 |
| InMemory | In process, with the queued item | #725 | #725 |
| gRPC, GraphQL | HTTP headers | ASP.NET Core | ASP.NET Core; #725 adds a child span |
| GoogleCloudPubSub, AmazonEventBridge, Pulsar, Redis.Streams, ActiveMQ, Dapr (planned) | Attributes, properties, stream fields or CloudEvents attributes | Plans of #237 to #242 | Same plans |

The six planned transports carry the trace with their own instrumentation, each behind its own pending Dilemma about sharing #725's design.

## Design Choices

<details>
<summary><strong>1. Who builds the store-side seams (envelope fields, capture call, restore, transport branch)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) This plan (Phases 1 and 2)** | Written once, against the merged shapes of #1164, #176 and #2385, and proven by Phase 4 | #265 gains production code that reads like #176's title |
| **B) Amend the #176 plan to own them** | One issue owns "capture and restore" | #176's phases and its `restoredContext` premise must be rewritten, and it still needs #2385 for the branch |

**Chosen Option**: A (recommended, pending the maintainer)

### Rationale

#265 is the issue whose acceptance needs the chain to work. B wins if the maintainer wants every store-side trace change under one issue; then Phases 1 and 2 move to #176 unchanged.

**Class**: Dilemma

</details>

<details>
<summary><strong>2. Inbound context of the five publish-only transports</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One public extraction method per package over the native message type; the application consumes with the native client and applies `TraceContextConsumer` (Phase 3)** | All 10 transports can honour [ADR-054](../architecture/adr/054-observability-conventions-and-trace-propagation.md) D2 now; #1609's subscriptions call the same methods | Public API before Encina has a consumer in those packages |
| **B) Extend #1609 (or a follow-up) with trace extraction; #265 stays open until it ships** | No API without a built-in caller | The criterion "all 10 transports" waits for a large open item that excludes it today |

**Chosen Option**: A (recommended, pending the maintainer)

### Rationale

Applications of these five consume with the native client, so the method has a caller. B wins if the maintainer wants no inbound surface until Encina subscriptions exist.

**Class**: Dilemma

</details>

<details>
<summary><strong>3. Breadth of the chain proof</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One database provider (ADO.NET PostgreSQL), Redis.PubSub (built-in consumer) and RabbitMQ (native consumer)** | Covers both consumer shapes; per-provider and per-transport behaviour is proven by #1164 and #725 | A seam bug in another adapter or store is not caught here |
| **B) Every outbox adapter of #2385 and all 10 database providers** | Full matrix | Repeats the matrices of #1164, #725 and #2385; several containers and two emulators |

**Chosen Option**: A (recommended, pending the maintainer)

### Rationale

The seams are shared code, so one representative per shape exercises them. B wins if the maintainer wants release evidence per broker.

**Class**: Dilemma

</details>

<details>
<summary><strong>4. How the processor gets the stored trace</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `MessageContextEnvelope.ParseTrace(string?)`, internal, never fails, called before the span starts** | No change to `IRequestContext` or its implementers; the context built inside the span already snapshots `Activity.Current` (#186) | The envelope is parsed twice per message |
| **B) A new member that sets the trace on the restored context** | One parse | New public surface only for this |

**Chosen Option**: A

### Rationale

#186 fills `TraceContext` from `Activity.Current`, so a span started around the restore gives the right value with no new member.

**Class**: Trivial

**Settled by**: the #186 plan (`TraceContext` snapshots `Activity.Current`); `AGENTS.md` section 3 (every line serves a current purpose)

</details>

<details>
<summary><strong>5. Baggage and personal data</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Store and carry only `traceparent` and `tracestate`; the chain test sets a personal-looking baggage item and asserts it is absent from row, wire and span tags** | Checks data minimisation at the real boundary | One more test |
| **B) Rely on the unit tests of #132** | No cost | They cannot see a store or SDK adding baggage |

**Chosen Option**: A

### Rationale

Baggage can carry personal data. Neither the values nor the headers are ever logged.

**Class**: Settled

**Settled by**: [ADR-054](../architecture/adr/054-observability-conventions-and-trace-propagation.md) D4 (no baggage propagation or persistence); `AGENTS.md` section 3

</details>

<details>
<summary><strong>6. Trace of a recoverability dead letter</strong></summary>

### Options Considered

A recoverability dead letter has no source row. The #1164 plan serializes `FailedMessage.Originator` into its envelope without calling `MessageContextCapture`, and `Originator` (`PersistedRequestIdentity`) holds no trace.

| Option | Pros | Cons |
|--------|------|------|
| **A) Recoverability dead letters carry no trace; the Phase 1 goal excludes them, and the gap joins the delayed retry and replay restore that #176 leaves to an issue file** | No change to the recoverability types of #1164; the delayed retry path restores no trace to capture today | An operator cannot follow such a dead letter back to its trace |
| **B) Keep a `RequestTraceContext` beside `Originator` in `RecoverabilityContext`, `FailedMessage` and `SerializableRecoverabilityContext`, and pass it to `Serialize` in `AddFromFailedMessageAsync` and in the `DeadLetterContext` of `DelayedRetryProcessor.CaptureDeadLetterAsync`** | Every dead letter row holds the originating trace, including after delayed retries | More public members and files than Phase 1, in code #1164 changes |

**Chosen Option**: A (recommended, pending the maintainer)

### Rationale

#265 accepts on the transport chain, which does not pass through a recoverability dead letter. B wins if dead letters must be traceable in the first release.

**Class**: Dilemma

</details>

## Implementation Phases

Order: Phases 1 to 3 are independent of each other; 4 needs all three; 5 needs 3 and 4.

### Phase 1: Envelope fields and capture call (pull request 1)

> **Goal**: an outbox, inbox or scheduled row, and a dead letter row that is added directly or copied from a source row, holds the writer's trace. A recoverability dead letter does not (Design Choice 6). Needs #1164 (envelope and writers), #176 phase 1, #186.

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `src/Encina.Messaging/ContextPropagation/MessageContextEnvelope.cs`: optional JSON properties `traceParent` and `traceState`; `Serialize(PersistedRequestIdentity identity, RequestTraceContext trace = default)`; `static RequestTraceContext ParseTrace(string? envelope)` (null, unreadable or invalid gives `RequestTraceContext.None` through `RequestTraceContext.TryParse`; never throws). Identity `Parse` is unchanged.
2. **Modify** `ContextPropagation/MessageContextCapture.cs`: pass `MessageTraceCapture.Capture(context)` to `Serialize`; with no ambient context use `RequestTraceContext.FromActivity(Activity.Current)`. The writers of #1164 that capture the ambient context call this one function, so they do not change; dead letters copied from a source row keep that row's envelope and its trace. The recoverability dead letter writer serializes `FailedMessage.Originator` instead and passes no trace (Design Choice 6).
3. **Modify** `.github/coverage-manifest/Encina.Messaging.json`; changelog `265-trace-in-message-envelope.added.md` (through `mechanical-fixer`).
4. Tests: `tests/Encina.UnitTests/Messaging/ContextPropagation/MessageContextEnvelopeTests.cs` (round trip, absent, invalid, no `baggage` property), a new `MessageContextCaptureTests.cs` beside it, `tests/Encina.PropertyTests/Messaging/ContextPropagation/MessageContextEnvelopeProperties.cs`, `tests/Encina.GuardTests/Messaging/ContextPropagation/MessageContextGuardTests.cs` (`ParseTrace(null)` returns `None`). 8 files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina (.NET 10, pre-1.0), issue #265, plan docs/plans/distributed-trace-propagation-implementation-plan-265.md.
#1164, #176 phase 1 and #186 are merged. ADR-054 D1: the trace lives in the envelope; D4: no baggage.
Recoverability dead letters carry no trace (Design Choice 6, unless the maintainer chose B).
TASK: Add the two trace properties and ParseTrace to MessageContextEnvelope and call MessageTraceCapture from
MessageContextCapture, with the tests, manifest and changelog of Phase 1.
KEY RULES: No new column, interface member or EventId. A bad stored value never throws. Never log stored values.
REFERENCE FILES: src/Encina.Messaging/ContextPropagation/, Diagnostics/MessageTraceCapture.cs, ADR-054
```

</details>

### Phase 2: Restore and the transport branch (pull request 2)

> **Goal**: the processor span starts from the stored trace and covers both dispatch branches. Needs Phase 1, #176 phase 2, #1164's outbox and scheduled dispatch, #2385's processor change.

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `src/Encina.Messaging/Outbox/OutboxProcessorBase.cs`: pass `MessageContextEnvelope.ParseTrace(message.ContextEnvelope)` to `MessagingTraceDispatch.StartConsumer(..., TraceDispatchKind.Publish, ...)`, with the `using` span around the whole dispatch (the restore and both the in-process and transport branches of #2385).
2. **Modify** `src/Encina.Messaging/Scheduling/ScheduledMessageProcessor.cs` the same way (`Scheduled`).
3. With no listener on the source, `StartConsumer` returns null and no `traceparent` is forwarded ([ADR-054](../architecture/adr/054-observability-conventions-and-trace-propagation.md) settled point 7).
4. **Modify** `src/Encina.Messaging/Diagnostics/MessagingTraceDispatch.cs`: when the stored context is valid, set the returned span's `TraceStateString` to its `TraceState`. The `ActivityLink` alone does not carry `tracestate` to the new trace, and with no ambient parent the span has none, so the injectors, which read `Activity.Current`, would drop it. Child spans such as the publish span inherit the value.
5. **Modify** `.github/coverage-manifest/Encina.Messaging.json`; changelog `265-trace-restore-from-envelope.added.md` (`mechanical-fixer`).
6. Tests: `tests/Encina.UnitTests/Messaging/Outbox/OutboxTraceRestoreTests.cs` (a stored trace gives a linked span; with no ambient parent, the fake transport publisher sees that span as `Activity.Current`, with the stored `tracestate`), `tests/Encina.UnitTests/Messaging/Scheduling/ScheduledTraceRestoreTests.cs`. 7 files.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Issue #265 plan, phase 2. Phase 1, #176 phase 2, #1164 and #2385's OutboxProcessorBase change are merged.
TASK: Feed the processor spans from MessageContextEnvelope.ParseTrace and keep the span open around every branch.
KEY RULES: A Left from the transport still fails the delivery. ADR-054 D2: new trace with a link. The consumer
span gets the stored tracestate as its TraceStateString (set in MessagingTraceDispatch). CRAP 10 or less.
REFERENCE FILES: src/Encina.Messaging/Outbox/OutboxProcessorBase.cs, Scheduling/ScheduledMessageProcessor.cs,
Diagnostics/MessagingTraceDispatch.cs,
docs/plans/outbox-transport-publisher-implementation-plan-2385.md
```

</details>

### Phase 3: Inbound extraction for the publish-only transports (pull requests 3 to 7, one package each)

> **Goal**: a native consumer of each broker reads the context in one call. Needs #132, #186, #725's outbound for the same package. Dropped under Design Choice 2 B.

<details>
<summary><strong>Tasks</strong></summary>

Each method has the shape `public static RequestTraceContext ExtractTraceContext(this <native> message, IContextPropagator propagator)` and delegates to `IContextPropagator.Extract` with a getter. A null message or propagator throws; absent or invalid headers give `RequestTraceContext.None`. NATS is the one exception to the null-argument guard rule: its first argument is `NatsHeaders?`, where null means a message without headers, so it returns `None` and only a null propagator throws. The application passes the result to `TraceContextConsumer.StartConsumer` with the dispatch kind.

| PR | New file | Native type | Note |
|---|---|---|---|
| 3 | `src/Encina.RabbitMQ/RabbitMQTraceContextExtensions.cs` | `IReadOnlyBasicProperties` | Header values arrive as `byte[]` |
| 4 | `src/Encina.Kafka/KafkaTraceContextExtensions.cs` | `Confluent.Kafka.Headers` | Last value wins |
| 5 | `src/Encina.NATS/NATSTraceContextExtensions.cs` | `NatsHeaders?` | Null headers are valid and give `None` |
| 6 | `src/Encina.AzureServiceBus/AzureServiceBusTraceContextExtensions.cs` | `ServiceBusReceivedMessage` | Application properties |
| 7 | `src/Encina.AmazonSQS/AmazonSQSTraceContextExtensions.cs` | `Amazon.SQS.Model.Message` | XML docs: the receive request must ask for both names, and SNS delivery needs raw message delivery |

Each pull request: the file, `.github/coverage-manifest/Encina.<T>.json`, changelog `265-<t>-trace-extraction.added.md`, and `<T>TraceContextExtensionsTests.cs` (UnitTests), `<T>TraceContextExtensionsGuardTests.cs` (GuardTests: both nulls plus a valid call; for NATS, null headers return `None` without throwing and a null propagator throws, with null and with non-null headers), `<T>TraceContextExtensionsContractTests.cs` (ContractTests: reads the carrier the publisher of #725 writes). These packages have no PublicAPI files. 6 files each; #725 adds the ContractTests project references.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Issue #265 plan, phase 3, one package per pull request. #132, #186 and #725's outbound are merged.
TASK: Add ExtractTraceContext for the package's native received type, with unit, guard and contract tests.
KEY RULES: Header names come from TraceContextHeaders of #132. No baggage. Nothing is logged. Null arguments throw,
except NATS headers: null NatsHeaders? gives None (a null propagator still throws).
REFERENCE FILES: src/Encina/Tracing/IContextPropagator.cs, the package's publisher, the plan of #725
```

</details>

### Phase 4: Chain proof (pull request 8)

> **Goal**: a trace started by one service is reachable from the consumer span of another, with no baggage.

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `tests/Encina.IntegrationTests/Observability/Tracing/CrossServiceTraceHarness.cs`: producer host (ADO.NET PostgreSQL outbox, an integration event, the #2385 route and adapter) and an `ActivityListener` for `Encina*` and the test's source with a `TaskCompletionSource` per awaited span, filtered by the test's trace ids.
2. **Create** `CrossServiceTracePropagationIntegrationTests.cs` beside it: `[Collection("ADO-PostgreSQL")]`, `[Trait("Category", "Integration")]`, `[Trait("Database", "PostgreSQL")]`, `IClassFixture<RedisFixture>` (the one in `tests/Encina.TestInfrastructure/Fixtures/`), `IClassFixture<RabbitMqFixture>`, `ClearAllDataAsync()` in `InitializeAsync()`. The consumer is created under `ExecutionContext.SuppressFlow()`, so only broker bytes carry context. Tests:
   - `OutboxPublish_ThroughRedis_ConsumerSpanLinksBackToTheRequestTrace`: the row holds the request trace; the processor span is a new trace linked to it; publish is its child; the consumer span links to publish.
   - `OutboxPublish_ThroughRabbitMq_NativeConsumerLinksToThePublishSpan`: raw client read, `ExtractTraceContext`, `TraceContextConsumer`.
   - `OutboxPublish_WithTraceState_PreservesItOnTheWire`: the `tracestate` set on the request span reaches the broker header although the processor has no ambient parent (Phase 2, task 4).
   - `OutboxPublish_WithoutActiveSpan_DeliversWithoutFailure`.
   - `OutboxPublish_WithBaggageOnRequestSpan_NeverReachesRowBrokerOrSpanTags`.
3. **Create** `tests/Encina.LoadTests/Observability/CrossServiceTracePropagation.md` and `tests/Encina.BenchmarkTests/Observability/CrossServiceTracePropagation.md` (`## Status: Not Implemented`: broker and database round trips dominate).
4. No `csproj` change; no changelog (tests only). 4 files. No `Thread.Sleep`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Issue #265 plan, phase 4. Phases 1 to 3 (RabbitMQ), #725 (RabbitMQ, Redis.PubSub) and #2385 (both) are merged.
TASK: Add the harness, the five tests and the two justification files.
KEY RULES: No src/ change. A failing seam of this plan goes back to its phase, a sibling's to its issue. Use the real
registration methods. Never log header values.
REFERENCE FILES: tests/Encina.IntegrationTests/ADO/Collections.cs, tests/Encina.TestInfrastructure/Fixtures/, ADR-054
```

</details>

### Phase 5: Carrier guidance (pull request 9)

> **Goal**: the guidance #265 lists in its Documentation section exists.

<details>
<summary><strong>Tasks</strong></summary>

1. `docs-writer` creates `docs/en/guides/TRACE_PROPAGATION.md` (how-to): the carrier table with the shipped names, how a native consumer of the five uses `ExtractTraceContext` and the D2 rule, what the stores keep, and that baggage is not propagated. The observability guide of #906 links it.
2. Comment on #265 with the owner table and the test names; the maintainer closes it. 1 file.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: Issue #265 plan, phase 5. Phases 3 and 4 are merged.
TASK: Write the trace propagation how-to with the encina-docs skill.
KEY RULES: Every identifier exists in src/. No hand-typed figures. Link ADR-054.
REFERENCE FILES: docs/plans/distributed-trace-propagation-implementation-plan-265.md, .claude/skills/encina-docs/SKILL.md
```

</details>

## Research

### Relevant Standards & Specifications

| Standard | Content | Use |
|---|---|---|
| W3C Trace Context | `traceparent`, `tracestate` | Stored and wire values |
| [ADR-054](../architecture/adr/054-observability-conventions-and-trace-propagation.md) D1, D2, D4, D5 | Envelope storage, child or link rule, no baggage, release scope | Design and assertions |
| GDPR Art. 5(1)(c), Art. 25 | Data minimisation | Two fields only |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|---|---|---|
| Envelope, capture, restorer (after #1164) | `src/Encina.Messaging/ContextPropagation/` | Phase 1 |
| `OutboxProcessorBase`, `ScheduledMessageProcessor` | `src/Encina.Messaging` | Phase 2 |
| `IContextPropagator`, `TraceContextConsumer` (after #132) | `src/Encina/Tracing/` | Phase 3 |
| `ADO-PostgreSQL` collection, `RedisFixture`, `RabbitMqFixture` | `tests/Encina.IntegrationTests/ADO/Collections.cs`, `tests/Encina.TestInfrastructure/Fixtures/` | Phase 4 |

### Event ID Allocation

| Package | Range | Notes |
|---|---|---|
| None | None | No new `[LoggerMessage]`; Phase 2 keeps #176's 2977 and 2978 |

### Estimated File Count

| Category | Files | Notes |
|---|---|---|
| Phases 1 and 2 | 15 | 8 and 7 |
| Phase 3 | 30 | 5 pull requests of 6 |
| Phases 4 and 5 | 5 | Tests, justifications, guide |
| **Total** | **50** | Each pull request under 15 files and 1500 lines |

### Coverage targets

Manifest entries are written in the same pull request. Existing targets and those set by #1164 and #176 are kept, never lowered.

| File | Unit | Guard | Contract | Property | Integration | Reason for each 0 |
|---|---|---|---|---|---|---|
| `ContextPropagation/MessageContextEnvelope.cs` | 100 | 50 | 0 | 90 | 0 | Internal type, no contract; no I/O (store tests are #1164's) |
| `ContextPropagation/MessageContextCapture.cs` | 100 | 30 | 0 | 0 | 0 | As above; no invariant beyond the envelope's |
| `Outbox/OutboxProcessorBase.cs` | 88 | 20 | 0 | 0 | 70 | No new interface or invariant |
| `Scheduling/ScheduledMessageProcessor.cs` | 85 | 15 | 0 | 0 | 70 | As above |
| `Diagnostics/MessagingTraceDispatch.cs` | 95 | 0 | 0 | 0 | 70 | Targets of #176 kept (internal type, no guard or contract surface, no invariant); integration is reached by the `tracestate` test of Phase 4 |
| Each `*TraceContextExtensions.cs` (5) | 100 | 90 | 80 | 0 | 0 | No invariant beyond #132's round trip; the same pull request needs no broker (Phase 4 exercises RabbitMQ) |

## Combined AI Agent Prompts

<details>
<summary><strong>Complete implementation prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina is a pre-1.0 .NET 10 library; rules in AGENTS.md. ADR-054 governs trace propagation.
IMPLEMENTATION OVERVIEW: Issue #265: store the trace in the #1164 envelope, restore it around every processor
dispatch, add native-message extraction for the five publish-only transports, prove the chain over Redis.PubSub and
RabbitMQ with the ADO.NET PostgreSQL outbox, and write the carrier how-to. Sibling plans own the rest.
KEY PATTERNS: Telemetry never fails a message; a Left still fails the delivery. Only traceparent and tracestate, never
baggage, never logged. A missing sibling piece is reported to its owning issue.
REFERENCE FILES: docs/plans/distributed-trace-propagation-implementation-plan-265.md and the plans it names.
```

</details>

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Trace context is per message |
| 2 | OpenTelemetry | ✅ | The subject of Phases 1 to 4 |
| 3 | Structured Logging | ❌ | No new events; #176's reason-code logs remain |
| 4 | Health Checks | ❌ | No new dependency; transport health checks are #263 |
| 5 | Validation | ✅ | Stored and inbound values are parsed defensively (Phases 1 and 3) |
| 6 | Resilience | ❌ | No new external call |
| 7 | Distributed Locks | ❌ | No shared state |
| 8 | Transactions | ❌ | The trace is part of the row #1164's writers already persist atomically |
| 9 | Idempotency | ❌ | A trace is not a deduplication key |
| 10 | Multi-Tenancy | ⏭️ | Tenant span tag is #2676, applied by #725 phase 5 |
| 11 | Module Isolation | ❌ | No module scoping of trace context; persisted module identity is #2442 |
| 12 | Audit Trail | ❌ | Tracing is not an audited operation |

## Prerequisites & Dependencies

All open on 2026-12-10: #177, #186 and #132; #1164; #176; #725; #2385. Each phase names what it needs. #1609 is not a prerequisite.

**Start gate**: on the branch, check the member names this plan assumes (`MessageContextEnvelope`, `MessageContextCapture`, `MessageTraceCapture`, `MessagingTraceDispatch`, `ContextEnvelope`, `IContextPropagator`). If a sibling shipped a seam of the Summary itself, drop that task here. If a sibling's own piece is missing, comment on its issue or open a `[BUG]` and stop (`AGENTS.md` section 11).

## Next Steps

1. When the plan merges, comment on #176, #1609 and #2385 with the seam table, so no sibling pull request assumes another one covers it.
2. The maintainer answers Design Choices 1, 2, 3 and 6 when work on #265 starts.
3. Implement Phases 1 to 5; Phase 5 closes #265.
